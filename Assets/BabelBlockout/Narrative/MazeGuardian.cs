using System.Collections.Generic;
using TMPro;
using UnityEngine;
namespace BabelBlockout.Narrative
{
    public enum GuardianState { Patrol, Suspicious, Chase, Search, Return }
    // A small authored corridor graph avoids introducing a package or runtime bake.
    // Every graph edge and final steering segment is checked against solid geometry.
    public sealed class MazeGuardian : MonoBehaviour
    {
        public Transform viewer, eye;
        public Transform[] nodes, patrol;
        public BoxCollider[] sanctuaries;
        public MazeCheckpoint checkpoint;
        public TMP_Text warning;
        public LineRenderer sightOutline;
        public LayerMask solidMask=1<<0;
        [Range(1,15)] public float sightDistance=7;
        [Range(10,160)] public float fieldOfView=70;
        public float suspicionSeconds=1.1f, searchSeconds=3, patrolSpeed=.85f, chaseSpeed=1.65f, catchDistance=.72f;
        public GuardianState State {get;private set;}
        public bool SeesPlayer {get;private set;}
        public int CatchCount {get;private set;}
        List<int>[] links;
        readonly List<int> path=new List<int>();
        int patrolIndex,pathIndex;
        float stateTime, lostSight, repath;
        Vector3 lastSeen,start;
        Quaternion startRotation;
        void Awake()
        {
            start=transform.position;startRotation=transform.rotation;links=new List<int>[nodes.Length];
            for(int i=0;i<nodes.Length;i++){links[i]=new List<int>();for(int j=0;j<nodes.Length;j++)if(i!=j&&Vector3.Distance(nodes[i].position,nodes[j].position)<3.1f&&Clear(nodes[i].position,nodes[j].position))links[i].Add(j);}
        }
        bool Safe(Vector3 point){foreach(var safe in sanctuaries)if(safe.bounds.Contains(point))return true;return false;}
        bool Clear(Vector3 a,Vector3 b){var d=b-a;return d.sqrMagnitude<.001f||!Physics.SphereCast(a+Vector3.up,.32f,d.normalized,out _,d.magnitude,solidMask,QueryTriggerInteraction.Ignore);}
        public bool CanSee(Vector3 point)
        {
            if(Safe(point))return false;var delta=point-eye.position;
            if(delta.magnitude>sightDistance||Vector3.Angle(transform.forward,delta)>fieldOfView*.5f)return false;
            if(Physics.Linecast(eye.position,point,out var hit,solidMask,QueryTriggerInteraction.Ignore))return viewer!=null&&(hit.transform==viewer||hit.transform.IsChildOf(viewer.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>().transform));
            return true;
        }
        void SetState(GuardianState state){State=state;stateTime=0;path.Clear();repath=0;}
        public void ResetPatrol(){transform.SetPositionAndRotation(start,startRotation);patrolIndex=0;SeesPlayer=false;lostSight=0;SetState(GuardianState.Patrol);}
        void Update()
        {
            if(viewer==null||PortalSceneTransition.IsActive||checkpoint.IsResetting||Time.timeScale<=0)return;
            float dt=Time.deltaTime;stateTime+=dt;repath-=dt;SeesPlayer=CanSee(viewer.position);
            if(SeesPlayer){lastSeen=viewer.position;lastSeen.y=transform.position.y;lostSight=0;}else lostSight+=dt;
            if(State==GuardianState.Patrol||State==GuardianState.Return){if(SeesPlayer)SetState(GuardianState.Suspicious);else MoveTo(patrol[patrolIndex].position,patrolSpeed);if(Vector3.Distance(transform.position,patrol[patrolIndex].position)<.15f){patrolIndex=(patrolIndex+1)%patrol.Length;if(State==GuardianState.Return)SetState(GuardianState.Patrol);}}
            else if(State==GuardianState.Suspicious){Face(lastSeen,dt);if(!SeesPlayer&&lostSight>.4f)SetState(GuardianState.Search);else if(stateTime>=suspicionSeconds)SetState(GuardianState.Chase);}
            else if(State==GuardianState.Chase){MoveTo(lastSeen,chaseSpeed);if(!SeesPlayer&&lostSight>1.15f)SetState(GuardianState.Search);
                var d=viewer.position-transform.position;d.y=0;if(SeesPlayer&&d.magnitude<catchDistance&&!Safe(viewer.position)){CatchCount++;checkpoint.Caught();}}
            else if(State==GuardianState.Search){MoveTo(lastSeen,patrolSpeed);if(SeesPlayer)SetState(GuardianState.Suspicious);else if(stateTime>searchSeconds)SetState(GuardianState.Return);}
            string message=checkpoint.IsResetting?"CAUGHT  |  returning to shelter":State==GuardianState.Suspicious?"!  WATCHED  |  MOVE BEHIND STONE":State==GuardianState.Chase?"!!  CHASE  |  BREAK LINE OF SIGHT":State==GuardianState.Search?"?  SEARCHING  |  STAY BEHIND COVER":"GUARDIAN PATROL  |  WAIT, THEN MOVE";
            if(warning.text!=message)warning.text=message;
            warning.color=State==GuardianState.Chase?new Color(1,.65f,.35f):Color.white;
            warning.transform.position=transform.position+Vector3.up*2.7f;
            var away=warning.transform.position-viewer.position;away.y=0;if(away.sqrMagnitude>.01f)warning.transform.rotation=Quaternion.LookRotation(away);
            DrawSight();
        }
        void Face(Vector3 point,float dt){var d=point-transform.position;d.y=0;if(d.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(d),100*dt);}
        int Nearest(Vector3 p,bool requireClear){int best=-1;float dist=float.PositiveInfinity;for(int i=0;i<nodes.Length;i++){float d=(nodes[i].position-p).sqrMagnitude;if(d<dist&&(!requireClear||Clear(p,nodes[i].position))){best=i;dist=d;}}return best;}
        void Route(Vector3 target)
        {
            path.Clear();pathIndex=0;int from=Nearest(transform.position,true),to=Nearest(target,true);if(from<0||to<0)return;
            var previous=new int[nodes.Length];for(int i=0;i<previous.Length;i++)previous[i]=-2;
            var queue=new Queue<int>();queue.Enqueue(from);previous[from]=-1;
            while(queue.Count>0){int n=queue.Dequeue();if(n==to)break;foreach(int next in links[n])if(previous[next]==-2){previous[next]=n;queue.Enqueue(next);}}
            if(previous[to]==-2)return;for(int n=to;n>=0;n=previous[n])path.Insert(0,n);
        }
        void MoveTo(Vector3 target,float speed)
        {
            target.y=transform.position.y;Vector3 goal=target;
            if(!Clear(transform.position,target)){
                if(repath<=0||path.Count==0){Route(target);repath=.5f;}
                while(pathIndex<path.Count&&Vector3.Distance(transform.position,nodes[path[pathIndex]].position)<.10f)pathIndex++;
                if(pathIndex>=path.Count)return;goal=nodes[path[pathIndex]].position;
            }
            Face(goal,Time.deltaTime);var delta=goal-transform.position;delta.y=0;float step=Mathf.Min(delta.magnitude,speed*Time.deltaTime);
            if(delta.sqrMagnitude>.001f&&Clear(transform.position,transform.position+delta.normalized*(step+.02f)))transform.position+=delta.normalized*step;
        }
        void DrawSight()
        {
            if(sightOutline==null)return;const int segments=12;sightOutline.positionCount=segments+3;
            sightOutline.SetPosition(0,transform.position+Vector3.up*.06f);
            for(int i=0;i<=segments;i++){
                var dir=Quaternion.Euler(0,-fieldOfView/2+fieldOfView*i/segments,0)*transform.forward;
                float distance=sightDistance;if(Physics.Raycast(eye.position,dir,out var hit,distance,solidMask,QueryTriggerInteraction.Ignore))distance=hit.distance;
                sightOutline.SetPosition(i+1,transform.position+Vector3.up*.06f+dir*distance);
            }
            sightOutline.SetPosition(segments+2,transform.position+Vector3.up*.06f);
        }
    }
}
