using UnityEngine;

namespace BabelBlockout.LavaBody
{
    // Preserve onboarding gates using real flight events; the old A/Space panel is scene-disabled.
    [RequireComponent(typeof(LavaTrialFlight))]
    public sealed class LavaBodyPractice : MonoBehaviour
    {
        LavaTrialFlight flight;
        void Awake() => flight = GetComponent<LavaTrialFlight>();
        void Update()
        {
            if (PortalSceneTransition.IsActive || flight.IsResetting) return;
            if (flight.JumpCount > 0) TrialProgress.CompleteTutorial("a1-jump");
            if (flight.JumpCount > 0 && flight.IsGliding) TrialProgress.CompleteTutorial("a1-glide");
        }
    }
}
