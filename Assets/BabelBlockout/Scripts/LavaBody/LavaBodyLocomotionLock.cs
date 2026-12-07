using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace BabelBlockout.LavaBody
{
    [DefaultExecutionOrder(-29998)]
    [DisallowMultipleComponent]
    public sealed class LavaBodyLocomotionLock : MonoBehaviour
    {
        readonly Dictionary<Behaviour, bool> saved = new Dictionary<Behaviour, bool>();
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
            foreach (var pair in saved) if (pair.Key && pair.Key.enabled) pair.Key.enabled = false;
        }
        void OnDisable() { foreach (var p in saved) if (p.Key) p.Key.enabled = p.Value; saved.Clear(); }
    }
}
