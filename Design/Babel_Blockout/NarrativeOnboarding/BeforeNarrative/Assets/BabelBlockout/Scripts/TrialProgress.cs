using UnityEngine;

namespace BabelBlockout
{
    public static class TrialProgress
    {
        public const string A1ReturnArrivalId = "A1Return";
        public const string A2ReturnArrivalId = "A2Return";
        public static bool HasA1Fragment { get; private set; }
        public static bool HasA2Fragment { get; private set; }
        public static bool IsA1Complete => HasA1Fragment;

        // Also runs when the Editor enters Play Mode without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {
            HasA1Fragment = false;
            HasA2Fragment = false;
        }

        internal static bool TryCollectA1Fragment()
        {
            if (!Application.isPlaying || HasA1Fragment) return false;
            HasA1Fragment = true;
            return true;
        }

        internal static bool TryCollectA2Fragment()
        {
            if (!Application.isPlaying || HasA2Fragment) return false;
            HasA2Fragment = true;
            return true;
        }
    }
}
