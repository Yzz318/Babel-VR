using UnityEngine;

namespace BabelBlockout.LavaBody
{
    // Body-only course: once the player lands on the goal platform, the thumbstick walks again.
    // A fall-reset returns the player to the entry and restores body-only controls.
    [RequireComponent(typeof(LavaTrialFlight))]
    public sealed class LavaBodyGoalWalk : MonoBehaviour
    {
        public LavaTrialGoal goal;
        LavaTrialFlight flight;
        LavaBodyLocomotionLock locomotionLock;
        public bool Released { get; private set; }

        void Awake()
        {
            flight = GetComponent<LavaTrialFlight>();
            locomotionLock = GetComponent<LavaBodyLocomotionLock>();
            if (!goal) goal = Object.FindAnyObjectByType<LavaTrialGoal>();
        }

        void Update()
        {
            if (!goal || !goal.goalPlatform) return;
            if (!Released && !flight.IsResetting && flight.IsGrounded && flight.GroundCollider == goal.goalPlatform) Set(true);
            else if (Released && flight.IsResetting) Set(false);
        }

        void Set(bool walk)
        {
            Released = walk;
            flight.BodyWalkEnabled = walk;
            if (locomotionLock) locomotionLock.SetWalkAllowed(walk);
        }

        void OnDisable() { if (Released) Set(false); }
    }
}
