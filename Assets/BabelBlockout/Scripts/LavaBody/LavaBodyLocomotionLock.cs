using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

namespace BabelBlockout.LavaBody
{
    [DefaultExecutionOrder(-29998)]
    [DisallowMultipleComponent]
    public sealed class LavaBodyLocomotionLock : MonoBehaviour
    {
        readonly Dictionary<Behaviour, bool> saved = new Dictionary<Behaviour, bool>();
        readonly HashSet<Behaviour> released = new HashSet<Behaviour>();
        // Lets the thumbstick walk again (e.g. on the goal platform); teleport and grab stay locked.
        public void SetWalkAllowed(bool allowed)
        {
            foreach (var pair in saved)
            {
                if (!pair.Key || !(pair.Key is ContinuousMoveProvider || pair.Key is EditorSimulatorWalking)) continue;
                // Force on: the saved state can be "off" if the lock started during a scene-arrival fade.
                if (allowed) { released.Add(pair.Key); pair.Key.enabled = true; }
                else { released.Remove(pair.Key); pair.Key.enabled = false; }
            }
        }
        void OnEnable()
        {
            foreach (var p in GetComponentsInChildren<LocomotionProvider>(true))
                if (p is not SnapTurnProvider && p is not ContinuousTurnProvider) Lock(p);
            var walking = GetComponent<EditorSimulatorWalking>();
            if (walking) Lock(walking);
        }
        void Lock(Behaviour b) { saved[b] = b.enabled; b.enabled = false; }
        void LateUpdate()
        {
            // Enforce only this rig, including providers enabled by controller mode managers.
            foreach (var pair in saved) if (pair.Key && pair.Key.enabled && !released.Contains(pair.Key)) pair.Key.enabled = false;
        }
        void OnDisable() { foreach (var p in saved) if (p.Key) p.Key.enabled = p.Value; saved.Clear(); released.Clear(); }
    }
}
