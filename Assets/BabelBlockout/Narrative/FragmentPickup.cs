using TMPro;
using UnityEngine;
namespace BabelBlockout.Narrative
{
    public enum PickupKind { Pool, Symbol, ExitKey }
    public sealed class FragmentPickup : MonoBehaviour
    {
        public PickupKind kind;
        public Transform viewer, visual;
        public Collider[] safeFloors;
        public GameObject cage;
        public TMP_Text prompt;
        public SymbolTrialController puzzle;
        public OfferingPuzzle offering;
        public bool symbolReadyOnApproach;
        public AudioSource sound;
        public float radius=1.4f;
        public bool Collected => kind==PickupKind.Pool?TrialProgress.HasPoolFragment:kind==PickupKind.Symbol?TrialProgress.HasA3Fragment:TrialProgress.ExitKey;
        public bool Ready => kind==PickupKind.Pool || (kind==PickupKind.Symbol
            ? symbolReadyOnApproach || (puzzle!=null && puzzle.IsComplete) || (offering!=null && offering.IsComplete)
            : TrialProgress.TruthRevealed);
        Vector3 rest;
        void Awake(){rest=visual.localPosition;}
        void OnEnable()=>TrialProgress.ProgressChanged+=Refresh;
        void OnDisable()=>TrialProgress.ProgressChanged-=Refresh;
        void Start()=>Refresh();
        void Refresh(){visual.gameObject.SetActive(!Collected);if(cage!=null)cage.SetActive(!Ready&&!Collected);if(prompt!=null)prompt.text=Collected?(kind==PickupKind.ExitKey?"KEY FOUND  |  reach the frame":"WORDS RESTORED") : Ready?(kind==PickupKind.ExitKey?"KEY  |  come closer":"FRAGMENT  |  come closer"):offering!=null?"SEALED  |  MAKE THE FOUR OFFERINGS":"SEALED  |  LIGHT > WATER > DOOR";}
        public bool IsSafelyWithinReach()
        {
            if(viewer==null)return false;var body=viewer.GetComponentInParent<CharacterController>();
            if(body==null||!body.enabled)return false;
            var offset=viewer.position-transform.position;offset.y=0;if(offset.sqrMagnitude>radius*radius)return false;
            var probe=new Ray(new Vector3(viewer.position.x,body.bounds.min.y+.22f,viewer.position.z),Vector3.down);
            foreach(var floor in safeFloors)if(floor!=null&&floor.Raycast(probe,out _,.42f))return true;
            return false;
        }
        void Update()
        {
            if(PortalSceneTransition.IsActive||Time.timeScale<=0)return;
            if(!Collected){visual.localPosition=rest+Vector3.up*(Mathf.Sin(Time.time*2.2f)*.045f);visual.Rotate(0,25*Time.deltaTime,0,Space.World);}
            if(Collected||!Ready||!IsSafelyWithinReach())return;
            bool added=kind==PickupKind.ExitKey?TrialProgress.CollectExitKey():TrialProgress.TryCollectFragment(kind==PickupKind.Pool?TrialProgress.PoolFragment:TrialProgress.A3Fragment);
            if(added){Refresh();if(sound!=null)sound.Play();}
        }
    }
}
