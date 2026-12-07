using TMPro;
using UnityEngine;
namespace BabelBlockout.Narrative
{
    public sealed class NarrativeDirector : MonoBehaviour
    {
        public Transform viewer, poolTarget, towerTarget;
        public NpcGuideController actor;
        public DialoguePresenter dialogue;
        public TrialPortalSequence trials;
        public TMP_Text objective;
        public AudioSource hintSound, fragmentSound;
        public GameObject targetBeacon;
        public float repeatAt=10, pulseAt=20, textAt=35;
        public float IdleSeconds {get;private set;}
        public int HintLevel {get;private set;}
        public Transform CurrentTarget {get;private set;}
        int stage=-1;
        bool greeted;
        float closest=float.PositiveInfinity;
        Vector3 beaconScale;
        void Awake(){beaconScale=targetBeacon.transform.localScale;if(objective!=null)objective.gameObject.SetActive(false);Refresh();}
        void OnEnable(){TrialProgress.ProgressChanged+=Refresh;TrialProgress.FragmentCollected+=Collected;}
        void OnDisable(){TrialProgress.ProgressChanged-=Refresh;TrialProgress.FragmentCollected-=Collected;}
        void Collected(string id){if(fragmentSound!=null)fragmentSound.Play();IdleSeconds=0;HintLevel=0;closest=float.PositiveInfinity;}
        void Refresh()
        {
            int next=Mathf.Min(4,TrialProgress.LanguageLevel);
            CurrentTarget=next==0?poolTarget:next<4?trials.portals[next-1].transform:towerTarget;
            actor.pointTarget=CurrentTarget;
            objective.text=next==0?"FOLLOW THE PAPER GUIDE":next<4?"WORDS RESTORED  "+next+" / 4\nFind the glowing "+new[]{"A1","A2","A3"}[next-1]+" door":TrialProgress.TruthRevealed?"ENTER THE TOWER\nHide. Find the key. Reach the frame.":"LANGUAGE RESTORED\nTalk to the guide. NEXT or SKIP STORY.";
            if(stage!=next){stage=next;IdleSeconds=0;HintLevel=0;closest=float.PositiveInfinity;
                if(!dialogue.scriptInstalled || dialogue.LegacyRequested){if(next==0)dialogue.Show("comfort");else if(next<4)dialogue.Show(next==1?"pool":next==2?"a1":"a2");else dialogue.BeginTruth();}
                if(next>0)actor.StopWalking();
            }
            if(dialogue.scriptInstalled&&!dialogue.LegacyRequested){
                targetBeacon.SetActive(next<4&&!TrialProgress.GameCompleted);
                targetBeacon.transform.position=(next==0?actor.transform:CurrentTarget).position+Vector3.up*(next==0?.45f:1.4f);
                if(next==4)objective.text=TrialProgress.WorldReunited?"REUNION  |  SPEAK TO THE OLD FLY":!TrialProgress.HasGodNotes?"FOUR SHARDS  |  GET THE ELDERS’ NOTES FROM THE TALL FLY":TrialProgress.TruthRevealed?"FOUR SHARDS  |  ENTER THE TOWER":"FOUR SHARDS  |  HEAR THE OLD FLY'S STORY";
            }
            if(TrialProgress.TruthRevealed)actor.SetGesture(NpcGesture.Point);
        }
        public void Replay()
        {
            if(PortalSceneTransition.IsActive)return;
            if(dialogue.speaker!=towerTarget||viewer==null||Vector3.Distance(viewer.position,towerTarget.position)>=dialogue.distance)dialogue.RestoreSpeaker();
            PlayCurrentDialogue();
            IdleSeconds=0;HintLevel=0;
        }
        public void ReplayAtTower()
        {
            if(!TrialProgress.TowerFragmentsRestored)return;
            if(PortalSceneTransition.IsActive)return;
            dialogue.UseSpeaker(towerTarget);PlayCurrentDialogue();IdleSeconds=0;HintLevel=0;
        }
        void PlayCurrentDialogue()
        {
            if(stage==4)dialogue.BeginTruth();else if(stage==0)dialogue.Show("comfort");else dialogue.ShowComfortThen(stage==1?"pool":stage==2?"a1":"a2");
        }
        void Update()
        {
            if(viewer==null||PortalSceneTransition.IsActive||Time.timeScale<=0||(dialogue.scriptInstalled&&!dialogue.LegacyRequested))return;
            if(!greeted&&stage==0){var d=actor.transform.position-viewer.position;d.y=0;
                if(d.magnitude<7&&Vector3.Dot(viewer.forward,d.normalized)>.3f){greeted=true;actor.SetGesture(NpcGesture.Wave);TrialProgress.CompleteTutorial("meet-guide");}}
            if(greeted&&stage==0&&dialogue.readingSeconds<=0&&!actor.Walking){actor.WalkToPool();actor.pointTarget=poolTarget;}
            var target=CurrentTarget.position;
            targetBeacon.SetActive(stage<4||!TrialProgress.TruthRevealed);
            targetBeacon.transform.position=target+Vector3.up*(stage==0?.45f:1.4f);
            if(stage==4&&TrialProgress.TruthRevealed){IdleSeconds=0;HintLevel=0;targetBeacon.transform.localScale=beaconScale;if(dialogue.readingSeconds<=0)actor.SetGesture(NpcGesture.Point);return;}
            float distance=Vector3.Distance(viewer.position,target);
            if(distance<closest-.5f){closest=distance;IdleSeconds=0;HintLevel=0;}
            if(!Application.isFocused)return;
            if(!dialogue.IsReading)IdleSeconds+=Time.deltaTime;
            int level=IdleSeconds>=textAt?3:IdleSeconds>=pulseAt?2:IdleSeconds>=repeatAt?1:0;
            if(level>HintLevel){HintLevel=level;actor.SetGesture(NpcGesture.Point);if(level==2&&hintSound!=null)hintSound.Play();
                if(level==3)objective.text=stage==0?"<>  COME CLOSER TO THE POOL\nWalk on the path. No jump needed.":stage<4?"<>  FOLLOW THE GLOWING "+new[]{"A1","A2","A3"}[stage-1]+" DOOR":"<>  REPLAY THE STORY AT THE TOWER TABLET";}
            targetBeacon.transform.localScale=beaconScale*(HintLevel>=2?1+.14f*Mathf.Sin(Time.time*2):1);
            if(!actor.Walking&&dialogue.readingSeconds<=0)actor.SetGesture(TrialProgress.TruthRevealed?NpcGesture.Point:stage==3?NpcGesture.Worried:NpcGesture.Point);
        }
    }
}
