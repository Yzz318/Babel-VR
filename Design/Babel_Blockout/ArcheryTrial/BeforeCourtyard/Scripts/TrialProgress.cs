using UnityEngine;

namespace BabelBlockout
{
    public static class TrialProgress
    {
        public const string A1ReturnArrivalId = "A1Return";
        public static bool HasA1Fragment { get; private set; }
        public static bool IsA1Complete => HasA1Fragment;

        // Also runs when the Editor enters Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() => HasA1Fragment = false;

        internal static bool TryCollectA1Fragment()
        {
            if (!Application.isPlaying || HasA1Fragment) return false;
            HasA1Fragment = true;
            return true;
        }
    }
}
