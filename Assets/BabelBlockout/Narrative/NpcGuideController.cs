using UnityEngine;
namespace BabelBlockout.Narrative
{
    public sealed class NpcGuideController : MonoBehaviour
    {
        public Transform viewer, visual, leftArm, rightArm, pointTarget;
        public Transform[] route;
        // Optional cutout joints. Existing actors and all public movement/gesture entry points still work.
        public Transform body, head, mouth, leftWing, rightWing, leftLeg, rightLeg;
        public Transform leftForearm, rightForearm, leftHand, rightHand, eyes;
        Vector3 eyeScale;
        public NpcGesture Gesture { get; private set; }
        public bool Walking { get; private set; }
        public float walkSpeed = .85f, turnSpeed = 80;
        int waypoint;
        Vector3 baseVisual, baseBody, mouthScale;
        Quaternion visualRest, leftRest, rightRest;
        Transform[] joints;
        Quaternion[] rests;
        Vector3 rightAim;
        void Awake()
        {
            if(eyes!=null)eyeScale=eyes.localScale;
            ApplyCutoutArmDepths();
            if(visual!=null){baseVisual=visual.localPosition;visualRest=visual.localRotation;}
            leftRest=leftArm!=null?leftArm.localRotation:Quaternion.identity;
            rightRest=rightArm!=null?rightArm.localRotation:Quaternion.identity;
            if(body!=null)baseBody=body.localPosition;
            if(mouth!=null)mouthScale=mouth.localScale;
            joints=new[]{head,leftWing,rightWing,leftLeg,rightLeg,leftForearm,rightForearm,leftHand,rightHand};
            rests=new Quaternion[joints.Length];for(int i=0;i<joints.Length;i++)rests[i]=joints[i]!=null?joints[i].localRotation:Quaternion.identity;
            rightAim=rightArm!=null&&rightHand!=null?rightArm.InverseTransformVector(rightHand.position-rightArm.position):Vector3.down;
        }
        // Also updates village rigs saved by earlier installer versions when entering Play Mode.
        public void ApplyCutoutArmDepths()
        {
            if (body == null || leftForearm == null || rightForearm == null) return;
            // LookRotation(actor - viewer) points +Z away from the player. Artwork faces local -Z.
            // Move the shoulder pivots so their complete child chains stay beyond every body layer.
            SetArmForward(leftArm, .060f);
            SetArmForward(rightArm, .070f);
            SetPaperDepth(leftArm, .002f);
            SetPaperDepth(rightArm, .002f);
            SetPaperDepth(leftForearm, .003f);
            SetPaperDepth(rightForearm, .003f);
            SetPaperDepth(leftHand, .004f);
            SetPaperDepth(rightHand, .004f);
        }

        static void SetArmForward(Transform arm, float distance)
        {
            if (arm == null) return;
            var position = arm.localPosition;
            position.z = -distance;
            arm.localPosition = position;
        }

        static void SetPaperDepth(Transform joint, float halfThickness)
        {
            if (joint == null) return;
            foreach (Transform child in joint)
            {
                if (!child.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
                float meshDepth = filter.sharedMesh.bounds.extents.z;
                if (meshDepth <= 0) continue;
                var scale = child.localScale;
                scale.z = halfThickness / meshDepth;
                child.localScale = scale;
            }
        }
        public void SetGesture(NpcGesture gesture)=>Gesture=gesture;
        public void WalkToPool(){if(!Walking&&waypoint==0)Walking=true;}
        public void StopWalking(){Walking=false;}

        // Leading: walk a path at the player's own speed, waiting whenever they fall behind.
        public const float LeadWaitDistance=4f;
        Vector3[] lead;
        int leadIndex;
        float leadSpeed;
        public bool Leading=>lead!=null;
        public void Lead(Vector3[] path,Transform door,float speed)
        {
            if(path==null||path.Length==0)return;
            lead=path;leadIndex=0;leadSpeed=Mathf.Max(.5f,speed);Walking=false;wandering=false;
            if(door!=null)pointTarget=door;
        }
        public void PlaceAt(Vector3 position)
        {
            lead=null;Walking=false;wandering=false;
            position.y=GroundY(position,position.y);
            transform.position=position;
            if(viewer!=null)FaceViewer(true);
        }
        float GroundY(Vector3 at,float fallback)
        {
            float best=float.PositiveInfinity,y=fallback;
            foreach(var hit in Physics.RaycastAll(at+Vector3.up*1.5f,Vector3.down,6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                if(hit.transform.IsChildOf(transform)||hit.collider is CharacterController)continue;
                if(hit.distance<best){best=hit.distance;y=hit.point.y+.06f;}
            }
            return y;
        }
        bool StepLead()
        {
            var target=lead[leadIndex];var delta=target-transform.position;delta.y=0;
            if(delta.magnitude<.1f){
                if(++leadIndex>=lead.Length){lead=null;Gesture=NpcGesture.Point;return false;}
                return true;
            }
            var behind=viewer.position-transform.position;behind.y=0;
            if(behind.magnitude>LeadWaitDistance)return false;
            var next=transform.position+delta.normalized*Mathf.Min(delta.magnitude,leadSpeed*Time.deltaTime);
            next.y=GroundY(next,transform.position.y);
            transform.position=next;
            return true;
        }
        // Wandering: an NPC with nothing to say strolls around its spot, stopping for a nearby player or while talking.
        public float wanderRadius=5f, wanderCloseDistance=2.5f;
        bool wandering;
        Vector3 home, wanderTarget;
        float wanderPause;
        public bool Wandering=>wandering;
        public void Wander()
        {
            if(lead!=null)return;
            wandering=true;Walking=false;home=wanderTarget=transform.position;wanderPause=Random.Range(.5f,2.5f);
        }
        public void StopWander(){wandering=false;}
        void PickWanderTarget()
        {
            for(int i=0;i<8;i++){
                var offset=Random.insideUnitCircle*wanderRadius;
                var point=home+new Vector3(offset.x,0,offset.y);
                float y=GroundY(point,float.NaN);
                if(float.IsNaN(y)||Mathf.Abs(y-home.y)>.4f)continue;
                point.y=y;wanderTarget=point;return;
            }
            wanderPause=Random.Range(1f,2f);
        }
        bool StepWander()
        {
            var toPlayer=viewer.position-transform.position;toPlayer.y=0;
            if(Gesture==NpcGesture.Speak||toPlayer.magnitude<wanderCloseDistance)return false;
            if(wanderPause>0){wanderPause-=Time.deltaTime;if(wanderPause<=0)PickWanderTarget();return false;}
            var delta=wanderTarget-transform.position;delta.y=0;
            if(delta.magnitude<.1f){wanderPause=Random.Range(2f,5f);return false;}
            if(Physics.SphereCast(transform.position+Vector3.up*.9f,.2f,delta.normalized,out _,.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){wanderPause=Random.Range(.5f,1.5f);wanderTarget=transform.position;return false;}
            var next=transform.position+delta.normalized*Mathf.Min(delta.magnitude,walkSpeed*Time.deltaTime);
            float y=GroundY(next,transform.position.y);
            if(Mathf.Abs(y-home.y)>.4f){wanderPause=1f;wanderTarget=transform.position;return false;}
            next.y=y;transform.position=next;return true;
        }
        void Update()
        {
            if(viewer==null||Time.timeScale<=0)return;
            if(PortalSceneTransition.IsActive){
                // The arrival rig is repositioned under the fade, after scene Awake.
                FaceViewer(true);
                return;
            }
            if(lead!=null){
                bool moving=StepLead();
                FaceViewer(body!=null);
                Animate(moving?NpcGesture.ShortWalk:lead!=null?NpcGesture.Wave:Gesture);
                return;
            }
            if(wandering&&!Walking){
                bool strolling=StepWander();
                FaceViewer(body!=null);
                Animate(strolling?NpcGesture.ShortWalk:Gesture==NpcGesture.Point?NpcGesture.Idle:Gesture);
                return;
            }
            var playerOffset=viewer.position-transform.position;playerOffset.y=0;
            bool blocked=false;
            if(Walking&&route!=null&&waypoint<route.Length){
                var delta=route[waypoint].position-transform.position;delta.y=0;
                if(delta.magnitude<.08f){waypoint++;if(waypoint==route.Length){Walking=false;Gesture=NpcGesture.Wave;}}
                else if(playerOffset.sqrMagnitude>1.21f && !Physics.SphereCast(transform.position+Vector3.up*.9f,.2f,delta.normalized,out _,.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    transform.position+=delta.normalized*Mathf.Min(delta.magnitude,walkSpeed*Time.deltaTime);
                else blocked=true;
            }
            FaceViewer(body!=null);
            Animate(blocked?NpcGesture.Point:Walking?NpcGesture.ShortWalk:Gesture);
        }
        void FaceViewer(bool immediate)
        {
            var away=transform.position-viewer.position;away.y=0;
            if(away.sqrMagnitude>.000001f){
                var facing=Quaternion.LookRotation(away);
                transform.rotation=immediate?facing:Quaternion.RotateTowards(transform.rotation,facing,turnSpeed*Time.deltaTime);
            }
        }
        void Joint(int index,float z,float blend,float x=0,float y=0)
        {
            if(joints[index]!=null)joints[index].localRotation=Quaternion.Slerp(joints[index].localRotation,rests[index]*Quaternion.Euler(x,y,z),blend);
        }
        void Animate(NpcGesture state)
        {
            float t=Time.time, blend=1-Mathf.Exp(-10*Time.deltaTime), stride=Mathf.Sin(t*5);
            bool cutout=body!=null, walk=state==NpcGesture.ShortWalk, talk=state==NpcGesture.Speak;
            float bounce=walk?Mathf.Abs(stride)*.035f:state==NpcGesture.Celebrate?Mathf.Abs(Mathf.Sin(t*3))*.055f:0;
            float tilt=state==NpcGesture.Worried?9:talk?Mathf.Sin(t*3)*2:0;
            if(visual!=null){visual.localPosition=Vector3.Lerp(visual.localPosition,baseVisual+Vector3.up*bounce,blend);visual.localRotation=Quaternion.Slerp(visual.localRotation,visualRest*Quaternion.Euler(0,0,cutout?0:tilt),blend);}
            if(body!=null)body.localPosition=Vector3.Lerp(body.localPosition,baseBody+Vector3.up*(Mathf.Sin(t*1.7f)*.004f),blend);
            float left=0,right=0,elbow=0,wrist=0;
            if(state==NpcGesture.Wave||state==NpcGesture.Farewell){right=(cutout?-110:135)+Mathf.Sin(t*4)*15;elbow=-18+Mathf.Sin(t*4+1)*12;wrist=Mathf.Sin(t*7)*16;}
            else if(state==NpcGesture.Celebrate){left=cutout?115:-120;right=cutout?-115:120;elbow=-8+Mathf.Sin(t*6)*8;wrist=Mathf.Sin(t*6)*10;}
            else if(state==NpcGesture.Worried){right=cutout?-20:65;elbow=-20;}
            else if(walk){left=stride*15;right=-stride*15;elbow=Mathf.Sin(t*5+1)*8;}
            Quaternion rightPose=rightRest*Quaternion.Euler(0,0,right);
            if(state==NpcGesture.Point&&pointTarget!=null&&rightArm!=null){
                // Aim the entire chain, compensating for the artwork's diagonal rest arm and parent scale.
                var d=rightArm.parent.InverseTransformVector(pointTarget.position-rightArm.position);d.z=0;
                var aim=rightRest*rightAim;aim.z=0;
                if(d.sqrMagnitude>.01f&&aim.sqrMagnitude>.0001f)rightPose=Quaternion.AngleAxis(Mathf.Atan2(aim.x*d.y-aim.y*d.x,Vector3.Dot(aim,d))*Mathf.Rad2Deg,Vector3.forward)*rightRest;
            }
            if(leftArm!=null)leftArm.localRotation=Quaternion.Slerp(leftArm.localRotation,leftRest*Quaternion.Euler(0,0,left),blend);
            if(rightArm!=null)rightArm.localRotation=Quaternion.Slerp(rightArm.localRotation,rightPose,blend);
            Joint(0,state==NpcGesture.Worried?12:talk?Mathf.Sin(t*5)*3:Mathf.Sin(t*1.4f)*1.2f,blend);
            float flap=state==NpcGesture.Celebrate?Mathf.Sin(t*8)*16:Mathf.Sin(t*2)*2;
            Joint(1,flap,blend);Joint(2,-flap,blend);
            Joint(3,walk?stride*19:0,blend);Joint(4,walk?-stride*19:0,blend);
            Joint(5,state==NpcGesture.Celebrate?-elbow:walk?-elbow:0,blend);Joint(6,elbow,blend);
            Joint(7,state==NpcGesture.Celebrate?-wrist:0,blend);Joint(8,wrist,blend);
            if(eyes!=null){float phase=Mathf.Repeat(t+(gameObject.GetHashCode()&1023)*.013f,4.2f);float openness=phase<.14f?Mathf.Max(.08f,Mathf.Abs(phase-.07f)/.07f):1;eyes.localScale=Vector3.Scale(eyeScale,new Vector3(1,openness,1));}
            if(mouth!=null){float opening=talk?.65f+(.5f+.5f*Mathf.Sin(t*13))*.65f:1;mouth.localScale=Vector3.Lerp(mouth.localScale,Vector3.Scale(mouthScale,new Vector3(1,opening,1)),blend);}
        }
    }
}
