using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
namespace BabelBlockout.Narrative
{
    [CreateAssetMenu(menuName="Babel/Narrative story")]
    public sealed class NarrativeStory : ScriptableObject
    {
        [Serializable] public struct Word { public string id; public string fragment; }
        [Serializable] public struct Line { public string id; [TextArea] public string text; public NpcGesture gesture; [Min(2)] public float seconds; }
        public string[] requiredFragments = { "Pool_01", "A1_01", "A2_01", "A3_01", "Boss_01" };
        public Word[] words;
        public Line[] lines;
        static NarrativeStory cached;
        static readonly Regex tokens = new Regex(@"<[^>]+>|[A-Za-z]+(?:'[A-Za-z]+)?", RegexOptions.Compiled);
        public static NarrativeStory Load()
        {
            if (cached == null) cached = Resources.Load<NarrativeStory>("NarrativeStory");
            if (cached == null) throw new InvalidOperationException("NarrativeStory resource is missing. Run the narrative installer.");
            return cached;
        }
        internal static void ResetCache() => cached = null;
        public Line GetLine(string id) { foreach(var line in lines) if(line.id == id) return line; throw new ArgumentException("Missing dialogue: " + id); }
        public bool IsKnown(string word)
        {
            if(TrialProgress.TowerFragmentsRestored) return true;
            foreach(var entry in words) if(string.Equals(entry.id,word,StringComparison.OrdinalIgnoreCase)) return TrialProgress.HasFragment(entry.fragment);
            return false;
        }
        public string Render(string sentence) => tokens.Replace(sentence, m =>
        {
            if(m.Value[0]=='<') return m.Value;
            if(IsKnown(m.Value)) return m.Value.ToUpperInvariant();
            return new string('*', m.Value.Length);
        });
    }
    public enum NpcGesture { Idle, Wave, Point, ShortWalk, Speak, Celebrate, Worried, Farewell }
    public enum NarrativeGate { None, A1, A2, A3, Tower, Exit, A3Return }
    public static class NarrativeAccess
    {
        public static bool Allows(NarrativeGate gate)
        {
            switch(gate) {
                case NarrativeGate.A1:return TrialProgress.CanEnterTrial(0);
                case NarrativeGate.A2:return TrialProgress.CanEnterTrial(1);
                case NarrativeGate.A3:return TrialProgress.CanEnterTrial(2);
                case NarrativeGate.Tower:return TrialProgress.HasGodNotes && TrialProgress.TowerFragmentsRestored && TrialProgress.TruthRevealed && !TrialProgress.GameCompleted;
                case NarrativeGate.Exit:return TrialProgress.ExitKey && !TrialProgress.GameCompleted;
                case NarrativeGate.A3Return:return TrialProgress.HasA3Fragment;
                default:return true;
            }
        }
    }
}
