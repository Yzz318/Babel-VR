using UnityEngine;
using UnityEngine.InputSystem;

namespace BabelBlockout
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class MuseumFlythrough : MonoBehaviour
    {
        public Camera viewCamera;
        public float movementSpeed = 3f;
        public float lookSensitivity = 0.12f;
        public Vector3 spawnPosition = new Vector3(0f, 1.65f, -4.2f);
        public Vector3 spawnEulerAngles = Vector3.zero;
        CharacterController body;
        float yaw;
        float pitch;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            pitch = spawnEulerAngles.x;
            if(viewCamera!=null)viewCamera.transform.localRotation=Quaternion.Euler(pitch,0f,0f);
        }

        void Update()
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys == null || viewCamera == null) return;

            // Hold right mouse to look; free the pointer when inspecting the Editor.
            bool looking = mouse != null && mouse.rightButton.isPressed;
            Cursor.lockState = looking ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !looking;
            if (looking)
            {
                Vector2 delta = mouse.delta.ReadValue() * lookSensitivity;
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            float x = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1f : 0f)
                    - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1f : 0f);
            float z = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1f : 0f)
                    - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1f : 0f);
            float y = (keys.eKey.isPressed ? 1f : 0f) - (keys.qKey.isPressed ? 1f : 0f);
            Vector3 motion = transform.right * x + transform.forward * z + Vector3.up * y;
            float speed = movementSpeed * (keys.leftShiftKey.isPressed ? 1.7f : 1f);
            body.Move(Vector3.ClampMagnitude(motion, 1f) * speed * Time.deltaTime);

            if (keys.rKey.wasPressedThisFrame)
            {
                body.enabled = false;
                transform.SetPositionAndRotation(spawnPosition, Quaternion.Euler(0f,spawnEulerAngles.y,0f));
                body.enabled = true;
                yaw = spawnEulerAngles.y;
                pitch = spawnEulerAngles.x;
                viewCamera.transform.localRotation = Quaternion.Euler(pitch,0f,0f);
            }
        }

        void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
