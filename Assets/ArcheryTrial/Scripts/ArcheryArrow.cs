using UnityEngine;

namespace ArcheryTrial
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10)]
    public sealed class ArcheryArrow : MonoBehaviour
    {
        internal const float TipRadius = 0.014f;
        private const float EmbedDepth = 0.045f;
        private const float FlightTimeout = 8f;

        private ArcheryTrialController controller;
        private int runGeneration;
        private int collisionMask;
        private Vector3 velocity;
        private Vector3 gravity;
        private float flightTime;

        public bool IsInFlight { get; private set; }

        internal void Launch(ArcheryTrialController owner, int generation, Vector3 initialVelocity,
            Vector3 flightGravity, LayerMask mask, Material material, Mesh visualMesh, Material visualMaterial)
        {
            controller = owner;
            runGeneration = generation;
            collisionMask = mask;
            velocity = initialVelocity;
            gravity = flightGravity;
            transform.rotation = Quaternion.LookRotation(velocity);
            IsInFlight = true;

            if (visualMesh && visualMaterial)
            {
                gameObject.AddComponent<MeshFilter>().sharedMesh = visualMesh;
                var renderer = gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = visualMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return;
            }

            AddVisual(PrimitiveType.Cylinder, "Shaft", new Vector3(0f, 0f, -0.32f),
                Quaternion.Euler(90f, 0f, 0f), new Vector3(0.017f, 0.29f, 0.017f), material);
            AddVisual(PrimitiveType.Sphere, "Tip", new Vector3(0f, 0f, -0.025f),
                Quaternion.identity, new Vector3(0.028f, 0.028f, 0.05f), material);
            AddVisual(PrimitiveType.Cube, "Fletching", new Vector3(0f, 0f, -0.56f),
                Quaternion.identity, new Vector3(0.006f, 0.062f, 0.10f), material);
        }

        internal void Remove()
        {
            IsInFlight = false;
            if (gameObject.activeInHierarchy)
                gameObject.SetActive(false);
            Destroy(gameObject);
        }

        internal static Vector3 FlightOffset(Vector3 initialVelocity, Vector3 gravity, float seconds) =>
            initialVelocity * seconds + gravity * (0.5f * seconds * seconds);

        internal static bool TryLowArc(Vector3 displacement, float speed, Vector3 gravity, out Vector3 direction)
        {
            direction = displacement.normalized;
            float speedTerm = speed * speed + Vector3.Dot(displacement, gravity);
            float discriminant = speedTerm * speedTerm - gravity.sqrMagnitude * displacement.sqrMagnitude;
            if (discriminant < 0f || speedTerm <= 0f || direction == Vector3.zero)
                return false;

            float timeSquared = 2f * displacement.sqrMagnitude / (speedTerm + Mathf.Sqrt(discriminant));
            direction = (displacement - .5f * gravity * timeSquared).normalized;
            return true;
        }

        private void FixedUpdate()
        {
            if (!IsInFlight)
                return;

            float step = Time.fixedDeltaTime;
            Vector3 stepOffset = FlightOffset(velocity, gravity, step);
            float distance = stepOffset.magnitude;
            if (distance > 0f)
            {
                Vector3 direction = stepOffset / distance;
                if (Physics.SphereCast(transform.position, TipRadius, direction, out RaycastHit hit,
                        distance, collisionMask, QueryTriggerInteraction.Ignore))
                {
                    Stick(hit, direction);
                    return;
                }

                transform.position += stepOffset;
            }

            velocity += gravity * step;
            if (velocity.sqrMagnitude > 0.000001f)
                transform.rotation = Quaternion.LookRotation(velocity);
            flightTime += step;
            if (flightTime >= FlightTimeout)
                Remove();
        }

        private void Stick(RaycastHit hit, Vector3 direction)
        {
            IsInFlight = false;
            transform.SetPositionAndRotation(hit.point + direction * EmbedDepth, Quaternion.LookRotation(direction));

            ArcheryTarget target = hit.collider.GetComponentInParent<ArcheryTarget>();
            Transform door = controller.door;
            if (target && controller.useCourtyardRounds)
            {
                controller.RegisterImpact(runGeneration, target, hit.point, direction);
                Remove();
                return;
            }

            if (target)
                transform.SetParent(target.transform, true);
            else if (door && hit.collider.transform.IsChildOf(door))
                transform.SetParent(door, true);

            controller.RegisterImpact(runGeneration, target, hit.point, direction);
        }

        private void AddVisual(PrimitiveType shape, string partName, Vector3 localPosition,
            Quaternion localRotation, Vector3 localScale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = partName;
            part.transform.SetParent(transform, false);
            part.transform.SetLocalPositionAndRotation(localPosition, localRotation);
            part.transform.localScale = localScale;

            Collider partCollider = part.GetComponent<Collider>();
            partCollider.enabled = false;
            Destroy(partCollider);
            if (material)
                part.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
