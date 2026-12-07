using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

namespace BabelBlockout.PaperHands
{
    [DisallowMultipleComponent]
    public sealed class PaperJarGrabTransformer : XRBaseGrabTransformer
    {
        public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase,
            ref Pose targetPose, ref Vector3 localScale)
        {
            if (grabInteractable.interactorsSelecting.Count == 0)
                return;

            PaperHandPose hand = grabInteractable.interactorsSelecting[0].transform.GetComponentInParent<PaperHandPose>();
            if (!hand || !hand.JarGrip)
                return;

            // The marker is calibrated to the test jar's origin and oriented across the fingers.
            // XRI eases to this target, applies the rigidbody pose, and handles release.
            Transform grip = hand.JarGrip;
            targetPose = new Pose(grip.position, grip.rotation);
        }
    }
}
