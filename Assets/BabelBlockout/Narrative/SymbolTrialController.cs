using TMPro;
using UnityEngine;
namespace BabelBlockout.Narrative
{
    public sealed class SymbolTrialController : MonoBehaviour
    {
        public TMP_Text instruction;
        public Renderer[] lamps;
        public Material waiting, lit;
        public AudioSource correctSound, wrongSound;
        public FragmentPickup reward;
        public TrialDoorPortal returnPortal;
        public Transform viewer;
        public int Step { get; private set; }
        public int Mistakes { get; private set; }
        public bool IsComplete => Step==3;
        public bool DemonstrationDone => TrialProgress.TutorialDone("symbol-pair");
        static readonly int[] order={1,0,2}; // water=0, light=1, door=2
        float errorUntil;
        void Start()=>Refresh();
        public void Water()=>Choose(0);
        public void Light()=>Choose(1);
        public void Door()=>Choose(2);
        void Choose(int symbol)
        {
            if(!Application.isPlaying||PortalSceneTransition.IsActive||IsComplete)return;
            if(!TrialProgress.HasA2Fragment){instruction.text="Return to the courtyard. Find the VOICE fragment first.";return;}
            if(!DemonstrationDone){
                if(symbol!=0){Wrong();return;}
                TrialProgress.CompleteTutorial("symbol-pair");if(correctSound!=null)correctSound.Play();Refresh();return;
            }
            if(symbol!=order[Step]){Wrong();return;}
            Step++;if(correctSound!=null)correctSound.Play();Refresh();
        }
        void Wrong(){Mistakes++;errorUntil=Time.time+1.3f;if(wrongSound!=null)wrongSound.Play();Refresh();}
        void Refresh()
        {
            for(int i=0;i<lamps.Length;i++)lamps[i].sharedMaterial=i<Step?lit:waiting;
            instruction.text=IsComplete?"THE SEAL IS OPEN\nFollow the path. Collect the fragment.":!DemonstrationDone?"PAIR THE WORD WITH ITS SIGN\nExample: WATER = three waves\nSelect WATER once to learn.":Time.time<errorUntil?"TRY AGAIN  |  progress kept\nNext: "+new[]{"LIGHT","WATER","DOOR"}[Step]:"LIGHT > WATER > DOOR\nNext: "+new[]{"LIGHT","WATER","DOOR"}[Step]+"  |  "+Step+" / 3";
            if(reward!=null)reward.SendMessage("Refresh",SendMessageOptions.DontRequireReceiver);
        }
        void Update()
        {
            if(errorUntil>0&&Time.time>=errorUntil){errorUntil=0;Refresh();}
            returnPortal.SetState(TrialProgress.HasA3Fragment,false);
            if(!PortalSceneTransition.IsActive&&viewer!=null&&returnPortal.ObserveViewer(viewer.position))returnPortal.TryTravel(viewer);
        }
    }
}
