using System;
using System.Collections.Generic;
using UnityEngine;

namespace BabelBlockout
{
    // One session, shared by every scene. Only qualified pickup controllers may write it.
    public static class TrialProgress
    {
        public const string PoolFragment = "Pool_01", A1Fragment = "A1_01", A2Fragment = "A2_01", A3Fragment = "A3_01", BossFragment = "Boss_01";
        public const string A1ReturnArrivalId = "A1Return", A2ReturnArrivalId = "A2Return", A3ReturnArrivalId = "A3Return";
        public const string MuseumReturnArrivalId = "MuseumReturn";
        static readonly HashSet<string> fragments = new HashSet<string>(StringComparer.Ordinal);
        static readonly HashSet<string> tutorials = new HashSet<string>(), dialogue = new HashSet<string>();
        public static event Action ProgressChanged;
        public static event Action<string> FragmentCollected;
        public static bool HasPoolFragment => HasFragment(PoolFragment);
        public static bool HasA1Fragment => HasFragment(A1Fragment);
        public static bool HasA2Fragment => HasFragment(A2Fragment);
        public static bool HasA3Fragment => HasFragment(A3Fragment);
        public static bool HasBossFragment => HasFragment(BossFragment);
        public static bool TowerFragmentsRestored => HasPoolFragment && HasA1Fragment && HasA2Fragment && HasA3Fragment;
        public static bool HasGodNotes { get; private set; }
        public static bool WorldReunited { get; private set; }
        public static bool IsA1Complete => HasA1Fragment;
        public static bool TruthRevealed { get; private set; }
        public static bool ExitKey { get; private set; }
        public static bool GameCompleted { get; private set; }
        public static int FragmentCount => fragments.Count;
        public static bool LanguageRestored {
            get { var required = Narrative.NarrativeStory.Load().requiredFragments; if (required == null || required.Length == 0) return false; foreach (var id in required) if (!HasFragment(id)) return false; return true; }
        }
        public static int LanguageLevel => LanguageRestored ? 5 : TowerFragmentsRestored ? 4 : HasPoolFragment && HasA1Fragment && HasA2Fragment ? 3 : HasPoolFragment && HasA1Fragment ? 2 : HasPoolFragment ? 1 : 0;
        public static bool HasFragment(string id) => id != null && fragments.Contains(id);
        public static bool TutorialDone(string id) => tutorials.Contains(id);
        public static bool DialogueSeen(string id) => dialogue.Contains(id);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetSession()
        {
            fragments.Clear(); tutorials.Clear(); dialogue.Clear();
            HasGodNotes = TruthRevealed = ExitKey = GameCompleted = WorldReunited = false;
            ProgressChanged = null; FragmentCollected = null;
            Narrative.NarrativeStory.ResetCache();
        }
        internal static bool TryCollectFragment(string id)
        {
            if (!Application.isPlaying || GameCompleted || string.IsNullOrEmpty(id)) return false;
            if (id != PoolFragment && id != A1Fragment && id != A2Fragment && id != A3Fragment && id != BossFragment &&
                System.Array.IndexOf(Narrative.NarrativeStory.Load().requiredFragments, id) < 0) return false;
            if (!fragments.Add(id)) return false;
            FragmentCollected?.Invoke(id); ProgressChanged?.Invoke(); return true;
        }
        internal static bool TryCollectA1Fragment() => TryCollectFragment(A1Fragment);
        internal static bool TryCollectA2Fragment() => TryCollectFragment(A2Fragment);
        internal static void CompleteTutorial(string id) { if (Application.isPlaying) tutorials.Add(id); }
        internal static void MarkDialogueSeen(string id) { if (Application.isPlaying) dialogue.Add(id); }
        internal static void ReceiveGodNotes()
        {
            if (!Application.isPlaying || !HasA3Fragment || HasGodNotes) return;
            HasGodNotes = true;
            ProgressChanged?.Invoke();
        }
        internal static bool RevealTruth()
        {
            if (!Application.isPlaying || !TowerFragmentsRestored || TruthRevealed) return false;
            TruthRevealed = true; ProgressChanged?.Invoke(); return true;
        }
        internal static bool CollectExitKey()
        {
            if (!Application.isPlaying || !TowerFragmentsRestored || !TruthRevealed || ExitKey) return false;
            ExitKey = true; ProgressChanged?.Invoke(); return true;
        }
        internal static bool ReuniteWorld()
        {
            if (!Application.isPlaying || !LanguageRestored || !HasGodNotes || !TruthRevealed || WorldReunited) return false;
            WorldReunited=true; ProgressChanged?.Invoke(); return true;
        }
        internal static void CompleteGame()
        {
            if (!Application.isPlaying || !ExitKey || !TruthRevealed || GameCompleted) return;
            GameCompleted = true; ProgressChanged?.Invoke();
        }
        public static bool CanEnterTrial(int index)
        {
            if (GameCompleted) return false;
            if (index == 0) return HasPoolFragment && !HasA1Fragment;
            if (index == 1) return HasPoolFragment && HasA1Fragment && !HasA2Fragment;
            if (index == 2) return HasPoolFragment && HasA1Fragment && HasA2Fragment && !HasA3Fragment;
            return false;
        }
    }
}
