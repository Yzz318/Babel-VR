using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace BabelBlockout.PaperHands
{
    [RequireComponent(typeof(Collider))]
    public sealed class PaperHandsTestProp : XRGrabInteractable
    {
        Collider grabCollider;

        protected override void Awake()
        {
            base.Awake();
            grabCollider = GetComponent<Collider>();
        }

        public override bool IsHoverableBy(IXRHoverInteractor interactor) =>
            TryGetPaperHand(interactor, out PaperHandPose hand) && hand.PalmOverlaps(grabCollider) &&
            base.IsHoverableBy(interactor);

        public override bool IsSelectableBy(IXRSelectInteractor interactor)
        {
            if (!TryGetPaperHand(interactor, out PaperHandPose hand) || !base.IsSelectableBy(interactor))
                return false;

            return IsSelected(interactor) || (hand.CanStartGrab && hand.PalmOverlaps(grabCollider));
        }

        static bool TryGetPaperHand(IXRInteractor interactor, out PaperHandPose hand)
        {
            hand = null;
            return interactor is NearFarInteractor nearFar &&
                (hand = nearFar.GetComponentInParent<PaperHandPose>()) != null;
        }
    }
}
