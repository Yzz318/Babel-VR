using TMPro;
using UnityEngine;
namespace BabelBlockout.Narrative
{
    public sealed class LavaPractice : MonoBehaviour
    {
        public LavaTrialFlight flight;
        public TMP_Text instruction;
        bool jumped;
        void Update()
        {
            if(flight==null||PortalSceneTransition.IsActive||flight.IsResetting)return;
            // Events from the actual flight controller, never a timer that grants success.
            if(flight.JumpCount>0){jumped=true;TrialProgress.CompleteTutorial("a1-jump");}
            if(jumped&&flight.IsGliding)TrialProgress.CompleteTutorial("a1-glide");
            instruction.text=TrialProgress.TutorialDone("a1-glide")?"READY  |  follow the nine pillars\nTap A / Space to jump. Hold to glide.":flight.ResetCount>=3?"Hold A / Space while falling to glide (0.55 s).\nTry a jump on this safe floor first.":jumped?"GOOD  |  now hold A / Space during a jump\nGlide briefly, then land on this safe floor.":"PRACTICE ON THIS SAFE FLOOR\nTap A / Space for a short jump.\nThen hold for a brief glide.";
        }
    }
}
