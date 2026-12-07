using System.Collections;
using BabelBlockout.Boss;
using UnityEngine;
using UnityEngine.SceneManagement;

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
            ScriptSpeaker.Tall=>TrialProgress.HasA3Fragment?"tallEnglish":"tallUnknown",
            _=>"god"
        };
        void Awake(){if(role==ScriptSpeaker.Museum)museum=this;}
        public static bool EnsureMuseumNarration()
        {
            if(museum==null||TrialProgress.GameCompleted||TrialProgress.DialogueSeen("script:museum:done"))return false;
            if(!museum.presenter.ScriptRunning)museum.Replay();
            return true;
        }
        void Start(){if(role==ScriptSpeaker.God&&TrialProgress.HasBossFragment&&!TrialProgress.WorldReunited)BeginGod();}
        void OnEnable(){presenter.ScriptCompleted+=Completed;}
        void OnDisable(){presenter.ScriptCompleted-=Completed;}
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
                if(farewellStand!=null)transform.position=farewellStand.position;
                farewellPlaced=true;presenter.RestoreSpeaker();presenter.LegacyRequestedReset();
            }
            if(presenter.LegacyRequested)return; // Existing hint API can be exercised independently.
            if(role==ScriptSpeaker.OldFly&&TrialProgress.TowerFragmentsRestored&&TrialProgress.DialogueSeen("script:oldEnglish:done"))TrialProgress.RevealTruth();
            bool near=role==ScriptSpeaker.Arrival||Vector3.Distance(viewer.position,trigger!=null?trigger.position:transform.position)<triggerDistance;
            string section=SelectedSection;
            bool oneShot=role==ScriptSpeaker.Museum||role==ScriptSpeaker.Arrival;
            if(near&&!presenter.ScriptRunning&&(!inRange||lastSection!=section)&&(!oneShot||!TrialProgress.DialogueSeen("script:"+section+":done")))Replay();
            inRange=near;
        }
        public void Replay()
        {
            if(PortalSceneTransition.IsActive||giving)return;
            lastSection=SelectedSection;presenter.BeginScript(book,lastSection);
        }
        public void ReplayAtTower()
        {
            if(!TrialProgress.TowerFragmentsRestored||PortalSceneTransition.IsActive||replayStand==null)return;
            presenter.UseSpeaker(replayStand);lastSection="oldEnglish";presenter.BeginScript(book,lastSection);
        }
        public void OnBossVictory()
        {
            if(role!=ScriptSpeaker.God||boss==null||boss.Phase!=BossPhase.Defeated||!TrialProgress.TowerFragmentsRestored||!TrialProgress.TruthRevealed)return;
            if(TrialProgress.WorldReunited||(presenter.ScriptRunning&&presenter.ScriptSection=="god"))return;
            TrialProgress.TryCollectFragment(TrialProgress.BossFragment);
            BeginGod();
        }
        void BeginGod()
        {
            if(presence!=null)presence.SetActive(true);
            if(boss!=null)boss.enabled=false;
            if(victoryGates!=null)foreach(var gate in victoryGates)if(gate!=null)gate.enabled=false;
            presenter.BeginScript(book,"god");
        }
        void Completed(string section)
        {
            if(section=="oldUnknown"){
                StartCoroutine(GiveCrystal());
            }
            else if(section=="oldEnglish"){
                if(TrialProgress.TowerFragmentsRestored)TrialProgress.RevealTruth();
            }
            else if(section=="god"){
                if(!TrialProgress.ReuniteWorld())return;
                Travel("Assets/Scenes/02_Village_Blockout.unity","BossReturn");
            }
            else if(section=="farewell"){
                TrialProgress.CollectExitKey();TrialProgress.CompleteGame();
                Travel("Assets/Scenes/01_Museum_FinalRender.unity",TrialProgress.MuseumReturnArrivalId);
            }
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
