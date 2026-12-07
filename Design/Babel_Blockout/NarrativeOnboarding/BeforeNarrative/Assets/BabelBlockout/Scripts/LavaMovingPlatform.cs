using UnityEngine;

namespace BabelBlockout
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    [DefaultExecutionOrder(-200)]
    public sealed class LavaMovingPlatform : MonoBehaviour
    {
        [SerializeField] private Vector3 localAmplitude;
        [SerializeField, Min(0.1f)] private float cycleSeconds = 6f;

        // Both values are in world space and describe the most recent Update.
        public Vector3 FrameDelta { get; private set; }
        public Vector3 Velocity { get; private set; }

        private Vector3 restLocalPosition;
        private Vector3 previousPosition;
        private float elapsed;

        private void Awake()
        {
            restLocalPosition = transform.localPosition;
        }

        private void OnEnable()
        {
            previousPosition = transform.position;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            float period = Mathf.Max(0.1f, cycleSeconds);
            elapsed = Mathf.Repeat(elapsed + deltaTime, period);
            float phase = Mathf.PI * 2f * elapsed / period;
            // A1 uses automatic physics transform synchronization so the player's later ground check sees this pose.
            transform.localPosition = restLocalPosition + localAmplitude * Mathf.Sin(phase);

            Vector3 position = transform.position;
            FrameDelta = position - previousPosition;
            Velocity = deltaTime > 0f ? FrameDelta / deltaTime : Vector3.zero;
            previousPosition = position;
        }

        private void OnDisable()
        {
            FrameDelta = Vector3.zero;
            Velocity = Vector3.zero;
        }
    }
}
