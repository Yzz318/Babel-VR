using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace LightGarden
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public sealed class ZoneVisitor : MonoBehaviour
    {
        public Camera overviewCamera;
        public Camera xrCamera;
        public Transform avatarVisual;
        public Vector3 outsidePosition = new Vector3(0, 0.95f, 8.7f);
        public Vector3 insidePosition = new Vector3(0, 0.95f, 14.0f);
        public bool DemoRunning { get; private set; }
        public float DemoTime { get; private set; }
        public float speed = 2.8f;
        [HideInInspector] public bool useXRSimulation;
        Rigidbody body;
        bool desktop;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            desktop = !XRSettings.isDeviceActive && !useXRSimulation;
            overviewCamera.gameObject.SetActive(desktop);
            avatarVisual.gameObject.SetActive(desktop);
            GetComponent<Collider>().enabled = desktop;
            if (desktop && xrCamera != null) xrCamera.enabled = false;
        }

        public void BeginDemo()
        {
            if (!desktop) return;
            body.position = outsidePosition;
            DemoTime = 0;
            DemoRunning = true;
        }

        void Update()
        {
            if (desktop && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) BeginDemo();
        }

        void FixedUpdate()
        {
            if (!desktop) return;
            if (DemoRunning)
            {
                DemoTime += Time.fixedDeltaTime;
                float amount = DemoTime < 2 ? 0 : DemoTime < 6 ? Mathf.SmoothStep(0, 1, (DemoTime - 2) / 4)
                    : DemoTime < 9 ? 1 : DemoTime < 13 ? Mathf.SmoothStep(1, 0, (DemoTime - 9) / 4) : 0;
                Vector3 next = Vector3.Lerp(outsidePosition, insidePosition, amount);
                body.MovePosition(next);
                if (DemoTime >= 15) DemoRunning = false;
                return;
            }
            var kb = Keyboard.current;
            if (kb == null) return;
            Vector3 move = new Vector3((kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0), 0,
                (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0));
            Vector3 target = body.position + move.normalized * (speed * Time.fixedDeltaTime);
            target.x = Mathf.Clamp(target.x, -2.5f, 2.5f);
            target.z = Mathf.Clamp(target.z, 7.5f, 17.3f);
            body.MovePosition(target);
        }
    }
}
