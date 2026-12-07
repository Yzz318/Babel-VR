using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace BabelBlockout.PaperHands
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(XRInteractionUpdateOrder.k_InteractionManager - 1)]
    public sealed class PaperHandPose : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
    {
        [System.Serializable]
        struct Finger
        {
            public Transform proximal;
            public Transform middle;
            public Transform tip;
            public Quaternion proximalRest;
            public Quaternion middleRest;
            public Quaternion tipRest;
            public Vector3 freeCurl;
            public Vector3 jarCurl;

            public Finger(Transform proximal, Transform middle, Transform tip, Vector3 freeCurl, Vector3 jarCurl)
            {
                this.proximal = proximal;
                this.middle = middle;
                this.tip = tip;
                proximalRest = proximal.localRotation;
                middleRest = middle.localRotation;
                tipRest = tip.localRotation;
                this.freeCurl = freeCurl;
                this.jarCurl = jarCurl;
            }

            public void SetCurl(float grip, bool holdingJar)
            {
                // The official rig's bind pose is already relaxed. Local +X flexes
                // both hands' joints toward the palm, including the opposed thumb.
                Vector3 angles = holdingJar ? jarCurl : freeCurl * grip;
                proximal.localRotation = proximalRest * Quaternion.AngleAxis(angles.x, Vector3.right);
                middle.localRotation = middleRest * Quaternion.AngleAxis(angles.y, Vector3.right);
                tip.localRotation = tipRest * Quaternion.AngleAxis(angles.z, Vector3.right);
            }
        }

        [SerializeField] NearFarInteractor grabInteractor;
        [SerializeField] Transform handVisual;
        [SerializeField] Transform palm;
        [SerializeField] Transform jarGrip;
        [SerializeField] XRPokeInteractor pokeInteractor;
        [SerializeField] XRRayInteractor teleportInteractor;
        [SerializeField] InputActionReference teleportAim;
        [SerializeField] Finger[] fingers;

        public const float GrabRadius = 0.055f;
        const float OpenFingerLimit = 0.3f;

        public float GripAmount => Mathf.Clamp01(grabInteractor.selectInput.ReadValue());
        public Transform JarGrip => jarGrip;
        public bool CanPoke => !IsHoldingJar() && GripAmount <= OpenFingerLimit;
        bool IXRHoverFilter.canProcess => isActiveAndEnabled;
        bool IXRSelectFilter.canProcess => isActiveAndEnabled;

        public void Configure(Transform hand, NearFarInteractor grab, XRPokeInteractor poke,
            XRRayInteractor teleport, InputActionReference aim)
        {
            grabInteractor = grab;
            handVisual = hand;
            palm = hand.Find("Palm");
            jarGrip = hand.Find("Jar Grip");
            pokeInteractor = poke;
            teleportInteractor = teleport;
            teleportAim = aim;
            bool leftHand = FindJoint(hand, "ThumbMetacarpal").name.StartsWith("L_");
            // Calibrated against the rendered official skin and the test jar surface.
            // Negative values partly extend the already-flexed bind pose around this wide jar.
            fingers = new[]
            {
                MakeFinger(hand, "Index", new Vector3(45f, 50f, 30f), new Vector3(-10f, 12f, 20f)),
                MakeFinger(hand, "Middle", new Vector3(43f, 48f, 30f), new Vector3(-12f, 10f, 13f)),
                MakeFinger(hand, "Ring", new Vector3(46f, 42f, 25f), new Vector3(-8f, -10f, 30f)),
                MakeFinger(hand, "Little", new Vector3(50f, 35f, 25f), new Vector3(-8f, -12f, 28f)),
                MakeFinger(hand, "Thumb", new Vector3(25f, 35f, 30f), new Vector3(45f, 25f, leftHand ? 3f : 2f)),
            };
        }

        static Finger MakeFinger(Transform hand, string digit, Vector3 freeCurl, Vector3 jarCurl)
        {
            bool thumb = digit == "Thumb";
            return new Finger(FindJoint(hand, digit + (thumb ? "Metacarpal" : "Proximal")),
                FindJoint(hand, digit + (thumb ? "Proximal" : "Intermediate")),
                FindJoint(hand, digit + "Distal"), freeCurl, jarCurl);
        }

        public static Transform FindJoint(Transform hand, string joint)
        {
            foreach (Transform candidate in hand.GetComponentsInChildren<Transform>(true))
                if (candidate.name == "L_" + joint || candidate.name == "R_" + joint)
                    return candidate;

            throw new System.InvalidOperationException("Official hand is missing joint " + joint);
        }

        public bool PalmOverlaps(Collider target)
        {
            Vector3 point = palm.position;
            return (point - target.ClosestPoint(point)).sqrMagnitude <= GrabRadius * GrabRadius;
        }

        // The side grip cancels the active teleport aim. A fresh grip can grab after aim ends.
        public bool CanStartGrab => !teleportInteractor.isActiveAndEnabled &&
            (teleportAim.action == null || teleportAim.action.ReadValue<Vector2>() == Vector2.zero);

        void OnEnable()
        {
            if (!grabInteractor || !pokeInteractor || fingers == null)
                return;

            grabInteractor.selectEntered.AddListener(OnSelectionChanged);
            grabInteractor.selectExited.AddListener(OnSelectionChanged);
            pokeInteractor.hoverFilters.Add(this);
            pokeInteractor.selectFilters.Add(this);
            RefreshPose();
        }

        void OnDisable()
        {
            if (!grabInteractor || !pokeInteractor || fingers == null)
                return;

            grabInteractor.selectEntered.RemoveListener(OnSelectionChanged);
            grabInteractor.selectExited.RemoveListener(OnSelectionChanged);
            pokeInteractor.hoverFilters.Remove(this);
            pokeInteractor.selectFilters.Remove(this);

            foreach (Finger finger in fingers)
                finger.SetCurl(0f, false);
        }

        // Hand orientation is inherited directly from the tracked controller.
        // No camera-facing correction is applied, in Update or before rendering.
        void Update() => RefreshPose();

        void OnSelectionChanged(SelectEnterEventArgs args) => RefreshPose();

        void OnSelectionChanged(SelectExitEventArgs args) => RefreshPose();

        void RefreshPose()
        {
            if (!grabInteractor || fingers == null)
                return;

            float grip = GripAmount;
            bool holdingJar = IsHoldingJar();
            foreach (Finger finger in fingers)
                finger.SetCurl(grip, holdingJar);
        }

        bool IsHoldingJar()
        {
            foreach (IXRSelectInteractable selected in grabInteractor.interactablesSelected)
                if (selected is PaperHandsTestProp)
                    return true;

            return false;
        }

        bool IXRHoverFilter.Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) => CanPoke;

        bool IXRSelectFilter.Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => CanPoke;
    }
}
