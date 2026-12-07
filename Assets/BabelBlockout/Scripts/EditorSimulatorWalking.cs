using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

namespace BabelBlockout
{
    // Run before the simulator (-29991) so FPS translation cannot move the HMD
    // independently of the rig's CharacterController.
    [DefaultExecutionOrder(-30000)]
    public sealed class EditorSimulatorWalking : MonoBehaviour
    {
        XRInteractionSimulator simulator;
        ContinuousMoveProvider move;
        XRInputValueReader<Vector2> originalInput;
        readonly XRInputValueReader<Vector2> walkingInput = new XRInputValueReader<Vector2>("Simulator walking");
        float translationMultiplier;
        bool routing;

        void Awake()
        {
            if (!Application.isEditor)
            {
                enabled = false;
                return;
            }
            move = GetComponentInChildren<ContinuousMoveProvider>(true);
            walkingInput.inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue;
        }

        void Update()
        {
            if (move == null) return;
            if (simulator == null) simulator = FindAnyObjectByType<XRInteractionSimulator>();
            if (simulator == null || !simulator.isActiveAndEnabled) return;

            // The portal owns the translation multiplier during its fade and
            // release-to-resume gate. Do not acquire or restore it in that time.
            if (PortalSceneTransition.IsActive)
            {
                walkingInput.manualValue = Vector2.zero;
                return;
            }

            if (!simulator.currentState.manipulatingFPS)
            {
                RestoreInput();
                return;
            }

            if (!routing)
            {
                originalInput = move.leftHandMoveInput;
                translationMultiplier = simulator.bodyTranslateMultiplier;
                move.leftHandMoveInput = walkingInput;
                routing = true;
            }
            simulator.bodyTranslateMultiplier = 0f;

            // The existing move provider supplies head-relative walking,
            // gravity and collision/step handling through XRBodyTransformer.
            // Q/E remain device-height controls outside FPS walking mode.
            walkingInput.manualValue = move.isActiveAndEnabled
                ? Vector2.ClampMagnitude(new Vector2(simulator.translateXInput.ReadValue(), simulator.translateZInput.ReadValue()), 1f)
                : Vector2.zero;
        }

        public float GetTranslationMultiplier(XRInteractionSimulator source)
        {
            return routing && simulator == source ? translationMultiplier : source.bodyTranslateMultiplier;
        }

        void OnDisable() => RestoreInput();

        void RestoreInput()
        {
            if (!routing) return;
            walkingInput.manualValue = Vector2.zero;
            if (move != null && move.leftHandMoveInput == walkingInput)
                move.leftHandMoveInput = originalInput;
            if (simulator != null)
                simulator.bodyTranslateMultiplier = translationMultiplier;
            routing = false;
        }
    }
}
