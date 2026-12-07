#if UNITY_EDITOR
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace BabelBlockout
{
    // XRI instantiates its Interaction Simulator in every Editor Play Mode session. When a real
    // headset is running over Quest Link, the simulator removes the real HMD from the Input
    // System and adds simulated controllers: the view drops to the simulated head height and
    // the real left controller (whose stick EditorSimulatorWalking reroutes) stops responding.
    // Skip the simulator whenever OpenXR started a real session; keep it when no headset is on.
    static class LinkHeadsetSkipsSimulator
    {
        // XRDeviceSimulatorSettings and its toggle are internal to XRI.
        const string SettingsTypeName = "UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulatorSettings";
        static object settings;
        static PropertyInfo autoInstantiate;
        static bool suppressed;

        // XR Management initialises the loader before BeforeSceneLoad; XRI loads the
        // simulator at AfterSceneLoad, so the setting is already off when it checks.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void SuppressWhenHeadsetActive()
        {
            var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager == null || !(manager.activeLoader is OpenXRLoaderBase)) return;

            var type = typeof(XRInteractionSimulator).Assembly.GetType(SettingsTypeName);
            settings = type?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            autoInstantiate = type?.GetProperty("automaticallyInstantiateSimulatorPrefab",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (settings == null || autoInstantiate == null)
            {
                Debug.LogWarning("[Babel] XRI simulator settings not found; simulator may override the Link headset.");
                return;
            }
            if (!(bool)autoInstantiate.GetValue(settings)) return;

            autoInstantiate.SetValue(settings, false);
            suppressed = true;
            EditorApplication.playModeStateChanged += Restore;
            Debug.Log("[Babel] Real OpenXR headset active: XR Interaction Simulator skipped for this Play Mode session.");
        }

        // The settings asset lives in the project: put the value back so it is never saved off.
        static void Restore(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingPlayMode || !suppressed) return;
            EditorApplication.playModeStateChanged -= Restore;
            autoInstantiate.SetValue(settings, true);
            suppressed = false;
        }
    }
}
#endif
