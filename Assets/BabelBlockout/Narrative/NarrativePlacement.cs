using TMPro;using UnityEngine;
namespace BabelBlockout.Narrative
{
    [DefaultExecutionOrder(-60)]
    public sealed class NarrativePlacement : MonoBehaviour
    {
        public NpcGuideController actor;
        public DialoguePresenter dialogue;
        public TMP_Text objective;
        public Transform afterA1,afterA2,afterA3;
        void Awake()
        {
            Transform point=TrialProgress.HasA3Fragment?afterA3:TrialProgress.HasA2Fragment?afterA2:TrialProgress.HasA1Fragment?afterA1:null;
            if(point==null)return;
            actor.transform.position=point.position;
            actor.StopWalking();
            if(objective!=null)objective.transform.position=point.position+Vector3.up*2.95f;
            var away=point.position-dialogue.viewer.position;away.y=0;if(away.sqrMagnitude>.01f){actor.transform.rotation=Quaternion.LookRotation(away);if(objective!=null)objective.transform.rotation=actor.transform.rotation;}
        }
    }
}
