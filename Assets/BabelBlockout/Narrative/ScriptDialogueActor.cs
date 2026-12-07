using System.Collections;
using BabelBlockout.Boss;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

namespace BabelBlockout.Narrative
{
    public enum ScriptSpeaker { Museum, Arrival, OldFly, Short, Tall, God }

    [DefaultExecutionOrder(-10)]
    public sealed class ScriptDialogueActor : MonoBehaviour
    {
        public ScriptSpeaker role;
        public ScriptDialogueBook book;
        public DialoguePresenter presenter;
        public Transform viewer, trigger, farewellStand, replayStand;
        public GameObject presence, giftVisual;
        public FragmentPickup poolPickup; // When set, the old fly guides the player to the pool instead of handing Pool_01 over.
        public BossChaseController boss;
        public Behaviour[] victoryGates;
        public Shader fadeShader;
        public float triggerDistance=3.4f;
        public string PendingScene {get;private set;}
        public string PendingArrival {get;private set;}
        static ScriptDialogueActor museum;
        [System.NonSerialized] public bool manualSimulation;
        bool inRange, farewellPlaced, giving;
        string lastSection;
        public static bool MuseumNarrationActive => museum!=null&&museum.presenter.ScriptRunning;
        public string SelectedSection => role switch {
            ScriptSpeaker.Museum=>"museum",ScriptSpeaker.Arrival=>"arrival",
            ScriptSpeaker.OldFly=>TrialProgress.WorldReunited?"farewell":TrialProgress.HasPoolFragment?"oldEnglish":"oldUnknown",
            ScriptSpeaker.Short=>TrialProgress.HasA1Fragment?"shortEnglish":"shortUnknown",
            ScriptSpeaker.Tall=>!TrialProgress.HasA3Fragment?"tallUnknown":TrialProgress.HasGodNotes?"tallEnglish":"receiveNotes",
            _=>"god"
        };
        void Awake(){if(role==ScriptSpeaker.Museum)museum=this;}
        public static bool EnsureMuseumNarration()
        {
            if(museum==null||TrialProgress.GameCompleted||TrialProgress.DialogueSeen("script:museum:done"))return false;
            if(!museum.presenter.ScriptRunning)museum.Replay();
            return true;
        }
        void Start()
        {
            if(role==ScriptSpeaker.God&&TrialProgress.HasBossFragment&&!TrialProgress.WorldReunited)BeginGod();
            // NPC1 greets the player back from A1, NPC2 after A2 and A3. NPCs with nothing to say stroll the village.
            // NPC2 first appears after A2.
            if(role==ScriptSpeaker.Tall&&!TrialProgress.HasA2Fragment){gameObject.SetActive(false);return;}
            string meet=role==ScriptSpeaker.Short&&TrialProgress.HasA1Fragment&&!TrialProgress.HasA2Fragment&&!TrialProgress.DialogueSeen("script:shortEnglish:done")?TrialProgress.A1ReturnArrivalId
                :role==ScriptSpeaker.Tall&&!TrialProgress.HasA3Fragment&&!TrialProgress.DialogueSeen("script:tallUnknown:done")?TrialProgress.A2ReturnArrivalId
                :role==ScriptSpeaker.Tall&&TrialProgress.HasA3Fragment&&!TrialProgress.DialogueSeen("script:tallEnglish:done")?TrialProgress.A3ReturnArrivalId:null;
            if(meet!=null)MeetAtArrival(meet);
            else if(role==ScriptSpeaker.Short||role==ScriptSpeaker.Tall)presenter.actor?.Wander();
            // The old fly is busy until its story is told, and again for the reunion farewell.
            if(role==ScriptSpeaker.OldFly&&TrialProgress.HasPoolFragment&&TrialProgress.DialogueSeen("script:oldEnglish:done")&&!TrialProgress.WorldReunited)presenter.actor?.Wander();
            if(role==ScriptSpeaker.OldFly&&poolPickup!=null){
                bool pending=TrialProgress.DialogueSeen("script:oldUnknown:done")&&!TrialProgress.HasPoolFragment;
                if(pending)GuideToPool();else SetPoolPickup(false);
            }
        }
        static TrialDoorPortal Door(NarrativeGate gate)
        {
            foreach(var portal in FindObjectsByType<TrialDoorPortal>())if(portal.requiredGate==gate)return portal;
            return null;
        }
        // Beside the door on the courtyard side, clear of the threshold.
        static Vector3 DoorStand(TrialDoorPortal door)
        {
            bool tower=door.requiredGate==NarrativeGate.Tower;
            return door.transform.TransformPoint(new Vector3(tower?1.6f:1.3f,0,tower?-3f:-1.8f));
        }
        void MeetAtArrival(string arrivalId)
        {
            var guide=presenter.actor;if(guide==null)return;
            foreach(var point in FindObjectsByType<PortalArrivalPoint>()){
                if(point.arrivalId!=arrivalId)continue;
                var ahead=point.transform.forward;ahead.y=0;
                guide.PlaceAt(point.transform.position+(ahead.sqrMagnitude>.001f?ahead.normalized:Vector3.forward)*1.8f);
                return;
            }
        }
        // Walks the proven courtyard routes at the player's own walking speed.
        void LeadTo(NarrativeGate gate,params Vector3[] via)
        {
            var door=Door(gate);var guide=presenter.actor;if(door==null||guide==null)return;
            var path=new Vector3[via.Length+1];via.CopyTo(path,0);path[via.Length]=DoorStand(door);
            var move=FindAnyObjectByType<ContinuousMoveProvider>();
            guide.Lead(path,door.transform,move!=null?move.moveSpeed:2f);
        }
        void OnEnable(){presenter.ScriptCompleted+=Completed;TrialProgress.FragmentCollected+=FragmentCollected;}
        void OnDisable(){presenter.ScriptCompleted-=Completed;TrialProgress.FragmentCollected-=FragmentCollected;}
        void OnDestroy(){if(museum==this)museum=null;}
        void Update()
        {
            if(viewer==null||PortalSceneTransition.IsActive||Time.timeScale<=0||giving||manualSimulation)return;
            if(role==ScriptSpeaker.God){
                var away=transform.position-viewer.position;away.y=0;
                if(away.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(away);
                return;
            }
            if(role==ScriptSpeaker.Museum&&TrialProgress.GameCompleted)return;
            if(role!=ScriptSpeaker.Museum&&role!=ScriptSpeaker.Arrival&&!TrialProgress.DialogueSeen("script:arrival:done"))return;
            if(role==ScriptSpeaker.OldFly&&TrialProgress.WorldReunited&&!farewellPlaced){
                presenter.actor?.StopWander();
                if(farewellStand!=null)transform.position=farewellStand.position;
                farewellPlaced=true;presenter.RestoreSpeaker();presenter.LegacyRequestedReset();
            }
            if(presenter.LegacyRequested)return; // Existing hint API can be exercised independently.
            if(role==ScriptSpeaker.OldFly&&TrialProgress.TowerFragmentsRestored&&TrialProgress.DialogueSeen("script:oldEnglish:done"))TrialProgress.RevealTruth();
            bool near=role==ScriptSpeaker.Arrival||Vector3.Distance(viewer.position,trigger!=null?trigger.position:transform.position)<triggerDistance;
            string section=SelectedSection;
            // Each section plays by itself once; afterwards it only replays from the paper tab.
            if(near&&!presenter.ScriptRunning&&(!inRange||lastSection!=section)&&!TrialProgress.DialogueSeen("script:"+section+":done"))Replay();
            inRange=near;
        }
        public void Replay()
        {
            if(PortalSceneTransition.IsActive||giving)return;
            if(role==ScriptSpeaker.God)return;
            lastSection=SelectedSection;presenter.BeginScript(book,lastSection);
            // The notes are in hand as soon as the tall fly holds them out; walking off mid-page cannot lose them.
            if(lastSection=="receiveNotes")TrialProgress.ReceiveGodNotes();
        }
        public void ReplayAtTower()
        {
            if(!TrialProgress.TowerFragmentsRestored||PortalSceneTransition.IsActive||replayStand==null)return;
            presenter.UseSpeaker(replayStand);lastSection="oldEnglish";presenter.BeginScript(book,lastSection);
        }
        public void OnBossVictory()
        {
            if(role!=ScriptSpeaker.God||boss==null||boss.Phase!=BossPhase.Defeated||!TrialProgress.TowerFragmentsRestored||!TrialProgress.TruthRevealed)return;
            if(TrialProgress.WorldReunited||presenter.ScriptRunning)return;
            TrialProgress.TryCollectFragment(TrialProgress.BossFragment);
            BeginGod();
        }
        void BeginGod()
        {
            if(!TrialProgress.HasGodNotes||!TrialProgress.LanguageRestored||!TrialProgress.TruthRevealed)return;
            if(presence!=null)presence.SetActive(true);
            if(boss!=null)boss.enabled=false;
            if(victoryGates!=null)foreach(var gate in victoryGates)if(gate!=null)gate.enabled=false;
            presenter.BeginScript(book,"offerNotes");
        }
        void Completed(string section)
        {
            if(section=="oldUnknown"){
                if(poolPickup==null)StartCoroutine(GiveCrystal());
                else if(!TrialProgress.HasPoolFragment)GuideToPool();
            }
            else if(section=="oldEnglish"){
                if(TrialProgress.TowerFragmentsRestored)TrialProgress.RevealTruth();
                else if(role==ScriptSpeaker.OldFly&&TrialProgress.HasPoolFragment&&!TrialProgress.HasA1Fragment)
                    LeadTo(NarrativeGate.A1,new Vector3(-6,0,-9),new Vector3(-16,0,-10.8f));
            }
            else if(section=="shortEnglish"&&role==ScriptSpeaker.Short&&TrialProgress.HasA1Fragment&&!TrialProgress.HasA2Fragment){
                LeadTo(NarrativeGate.A2,new Vector3(-18.3f,0,.5f));
            }
            else if(section=="tallUnknown"&&role==ScriptSpeaker.Tall&&TrialProgress.HasA2Fragment&&!TrialProgress.HasA3Fragment){
                LeadTo(NarrativeGate.A3,new Vector3(-18.3f,0,12));
            }
            else if(section=="tallEnglish"&&role==ScriptSpeaker.Tall&&TrialProgress.HasA3Fragment){
                LeadTo(NarrativeGate.Tower,new Vector3(-13,0,9),new Vector3(-5,0,-.7f),new Vector3(0,0,1),new Vector3(0,7.5f,17.4f));
            }
            else if(section=="receiveNotes" && role==ScriptSpeaker.Tall){
                TrialProgress.ReceiveGodNotes();
            }
            else if(section=="offerNotes" && role==ScriptSpeaker.God){
                StartCoroutine(OfferNotesThenSpeak());
            }
            else if(section=="god" && role==ScriptSpeaker.God){
                if(!TrialProgress.ReuniteWorld())return;
                Travel("Assets/Scenes/02_Village_Blockout.unity","BossReturn");
            }
            else if(section=="farewell"){
                TrialProgress.CollectExitKey();TrialProgress.CompleteGame();
                Travel("Assets/Scenes/01_Museum_FinalRender.unity",TrialProgress.MuseumReturnArrivalId);
            }
        }
        // The carried notes leave the player's hand and fly to God before he answers.
        IEnumerator OfferNotesThenSpeak()
        {
            var notes=GodNotePage.Get(book.primaryFont);
            notes.Offer(presenter.speaker!=null?presenter.speaker:transform);
            yield return new WaitForSeconds(1.4f);
            presenter.BeginScript(book,"god");
        }
        void GuideToPool()
        {
            SetPoolPickup(true);
            var guide=presenter.actor;if(guide==null)return;
            guide.pointTarget=poolPickup.transform;guide.WalkToPool();
        }
        void SetPoolPickup(bool on)
        {
            poolPickup.enabled=on;
            if(!on&&poolPickup.visual!=null)poolPickup.visual.gameObject.SetActive(false);
            if(poolPickup.prompt!=null)poolPickup.prompt.gameObject.SetActive(on);
        }
        void FragmentCollected(string id)
        {
            if(role!=ScriptSpeaker.OldFly||poolPickup==null||id!=TrialProgress.PoolFragment||giving)return;
            if(presenter.actor!=null)presenter.actor.SetGesture(NpcGesture.Celebrate);
            lastSection="oldEnglish";presenter.BeginScript(book,lastSection);
        }
        IEnumerator GiveCrystal()
        {
            giving=true;
            if(presenter.actor!=null)presenter.actor.SetGesture(NpcGesture.Celebrate);
            if(giftVisual!=null)giftVisual.SetActive(true);
            TrialProgress.TryCollectFragment(TrialProgress.PoolFragment);
            yield return new WaitForSeconds(.65f);
            if(giftVisual!=null)giftVisual.SetActive(false);
            giving=false;lastSection="oldEnglish";presenter.BeginScript(book,lastSection);
        }
        void Travel(string scene,string arrival)
        {
            PendingScene=scene;PendingArrival=arrival;
            PortalSceneTransition.Begin(scene,viewer,fadeShader,.45f,.65f,null,arrival);
        }
    }
}
