using UnityEngine;

namespace BabelBlockout.Boss
{
    public sealed class BossCorridorGuard : MonoBehaviour
    {
        public BossPaperVisual paper;
        public Transform patrolStart, patrolEnd;
        public float patrolSpeed = .65f, pursuitSpeed = 1.15f, sightRange = 3.8f;
        bool towardEnd, returning;

        public void ResetPatrol()
        {
            transform.position = patrolStart.position;
            towardEnd = true;
            returning = paper.chasing = paper.alert = false;
        }

        // Check the paper body's clearance as well as its sight line. The route back
        // to the patrol start stays clear even if the player ducks behind a shelf.
        static bool Clear(Vector3 from, Vector3 to, Transform rig)
        {
            var delta = to - from;
            if (!Physics.CapsuleCast(from + Vector3.up * .38f, from + Vector3.up * 1.42f,
                .22f, delta.normalized, out var hit, delta.magnitude, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return true;
            return hit.transform.IsChildOf(rig);
        }

        public bool Advance(Vector3 feet, Transform rig, float catchRadius)
        {
            var here = transform.position;
            var target = new Vector3(feet.x, here.y, feet.z);
            float distance = Vector3.Distance(here, target);
            bool visible = Mathf.Abs(feet.y - here.y) < .65f && distance <= sightRange &&
                Vector3.Distance(target, patrolStart.position) <= sightRange +
                    Vector3.Distance(patrolStart.position, patrolEnd.position) &&
                Clear(here, target, rig) && Clear(patrolStart.position, target, rig);
            Vector3 next;
            if (visible)
            {
                if (distance <= catchRadius) return true;
                returning = true;
                next = Vector3.MoveTowards(here, target, pursuitSpeed * Time.deltaTime);
                if (!Clear(patrolStart.position, next, rig)) next = here;
            }
            else
            {
                var waypoint = returning || !towardEnd ? patrolStart : patrolEnd;
                next = Vector3.MoveTowards(here, waypoint.position, patrolSpeed * Time.deltaTime);
                if (next == waypoint.position)
                {
                    towardEnd = waypoint == patrolStart;
                    returning = false;
                }
            }
            transform.position = next;
            paper.chasing = paper.alert = visible;
            return false;
        }
    }
}
