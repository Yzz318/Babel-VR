using TMPro;
using UnityEngine;
namespace BabelBlockout.Narrative
{
    [RequireComponent(typeof(TrialDoorPortal))]
    public sealed class NarrativeGateController : MonoBehaviour
    {
        public Transform viewer;
        public TMP_Text sign;
        TrialDoorPortal portal;
        void Awake()=>portal=GetComponent<TrialDoorPortal>();
        void Update()
        {
            bool allow=NarrativeAccess.Allows(portal.requiredGate);portal.SetState(allow,false);
            if (sign != null)
            {
                string text = portal.requiredGate switch
                {
                    NarrativeGate.Tower => allow ? "TOWER  |  ENTER THE UPPER CHAMBER" : TrialProgress.TowerFragmentsRestored && !TrialProgress.HasGodNotes ? "TOWER SEALED\nAsk the tall fly for the elders’ notes." : "TOWER SEALED\nRestore four fragments. Hear the truth.",
                    NarrativeGate.A3Return => allow ? "RETURN TO THE COURTYARD" : "COLLECT THE FRAGMENT TO RETURN",
                    NarrativeGate.None => "RETURN TO THE COURTYARD",
                    _ => allow ? "KEY FOUND  |  HOME" : "LOCKED  |  FIND THE KEY"
                };
                if (sign.text != text) sign.text = text;
            }
            if(viewer!=null&&!PortalSceneTransition.IsActive&&portal.ObserveViewer(viewer.position))portal.TryTravel(viewer);
        }
    }
}
