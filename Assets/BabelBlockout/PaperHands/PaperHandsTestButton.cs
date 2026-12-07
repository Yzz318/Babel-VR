using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace BabelBlockout.PaperHands
{
    public sealed class PaperHandsTestButton : XRSimpleInteractable
    {
        [SerializeField] Renderer indicator;

        public void Configure(Renderer light) => indicator = light;

        public override bool IsHoverableBy(IXRHoverInteractor interactor) =>
            interactor is XRPokeInteractor && base.IsHoverableBy(interactor);

        public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
            interactor is XRPokeInteractor && base.IsSelectableBy(interactor);

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            indicator.enabled = true;
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            indicator.enabled = isSelected;
        }
    }
}
