using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

namespace PaperStage
{
    // A desktop art study. The original project's rendering settings are restored on exit.
    public sealed class PaperStagePreview : MonoBehaviour
    {
        public RenderPipelineAsset previewPipeline;
        public Camera previewCamera;
        public int renderedFrames { get; private set; }
        RenderPipelineAsset previousPipeline;
        bool ownsOverride;
        int requestedView;

        void OnEnable()
        {
            InputSystem.onEvent += OnInputEvent;
            previousPipeline = QualitySettings.renderPipeline;
            if (previewPipeline != null)
            {
                QualitySettings.renderPipeline = previewPipeline;
                ownsOverride = true;
            }
        }

        void OnDisable()
        {
            InputSystem.onEvent -= OnInputEvent;
            if (ownsOverride && QualitySettings.renderPipeline == previewPipeline)
                QualitySettings.renderPipeline = previousPipeline;
            ownsOverride = false;
        }

        void Update()
        {
            renderedFrames++;
            if (previewCamera == null) return;
            int view = requestedView;
            requestedView = 0;
            if (view == 1)
                SetView(new Vector3(9, 7.7f, -16), new Vector3(0, 1.0f, 1), 34);
            if (view == 2)
                SetView(new Vector3(2.8f, 3.2f, -10), new Vector3(0, 1.25f, -.6f), 32);
            if (view == 3)
                SetView(new Vector3(8, 4.8f, -6.5f), new Vector3(2.5f, 1.5f, 2), 38);
        }

        void OnInputEvent(InputEventPtr inputEvent, InputDevice device)
        {
            if (!(device is Keyboard keyboard) ||
                (!inputEvent.IsA<StateEvent>() && !inputEvent.IsA<DeltaStateEvent>())) return;
            // Queue the preset for Update so both physical and simulated short presses work.
            if (keyboard.digit1Key.ReadValueFromEvent(inputEvent) > .5f || keyboard.rKey.ReadValueFromEvent(inputEvent) > .5f)
                requestedView = 1;
            if (keyboard.digit2Key.ReadValueFromEvent(inputEvent) > .5f) requestedView = 2;
            if (keyboard.digit3Key.ReadValueFromEvent(inputEvent) > .5f) requestedView = 3;
        }

        public void SetView(Vector3 position, Vector3 target, float fieldOfView)
        {
            previewCamera.transform.position = position;
            previewCamera.transform.LookAt(target);
            previewCamera.fieldOfView = fieldOfView;
        }
    }
}
