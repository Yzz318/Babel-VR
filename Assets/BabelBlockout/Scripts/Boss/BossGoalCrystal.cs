using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace BabelBlockout.Boss
{
    public sealed class BossGoalCrystal : XRGrabInteractable
    {
        public Transform viewer;
        public float reach = 1.6f;

        public override bool IsSelectableBy(IXRSelectInteractor interactor)
        {
            return base.IsSelectableBy(interactor) && viewer &&
                Vector3.Distance(viewer.position, transform.position) <= reach;
        }
    }
}
