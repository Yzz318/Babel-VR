using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Unity.XR.CoreUtils;

namespace LightGarden
{
    // Run before the simulator and before ZoneVisitor selects its camera.
    [DefaultExecutionOrder(-31000)]
    public sealed class QuestPreviewMode : MonoBehaviour
    {
        public bool previewInEditor = true;
        public GameObject simulatorPrefab;
        public XROrigin xrOrigin;
        public ZoneVisitor visitor;
        public bool SimulationActive { get; private set; }

        void Awake()
        {
            if (!Application.isEditor || !previewInEditor || XRSettings.isDeviceActive || simulatorPrefab == null)
                return;

            visitor.useXRSimulation = true;
            xrOrigin.Camera.enabled = true;
            xrOrigin.CameraYOffset = 1.65f;
            xrOrigin.CameraFloorOffsetObject.transform.localPosition = new Vector3(0, 1.65f, 0);
            var instance = Instantiate(simulatorPrefab, transform);
            instance.name = "Quest Desktop Preview - XR Interaction Simulator";
            var simulator = instance.GetComponent<XRInteractionSimulator>();
            simulator.cameraTransform = xrOrigin.Camera.transform;
            SimulationActive = true;
        }

        void Start()
        {
            if (!SimulationActive) return;
            // The simulator handles sceneLoaded before Start and can recenter the
            // floor offset. Restore a standing eye height at the saved rig origin.
            xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
            xrOrigin.CameraYOffset = 1.65f;
            xrOrigin.CameraFloorOffsetObject.transform.localPosition = new Vector3(0, 1.65f, 0);
        }
    }
}
