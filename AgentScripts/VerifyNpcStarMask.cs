using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BabelBlockout;
using BabelBlockout.Narrative;
using UnityEngine;

// Isolated vocabulary checks. Run through the CLI in Play Mode; no scene writes.
public static class VerifyNpcStarMask
{
    const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    public static string Main()
    {
        Check(Application.isPlaying, "Play Mode required");
        var type = typeof(TrialProgress);
        var sets = new[] { "fragments", "tutorials", "dialogue" }
            .ToDictionary(name => name, name => ((HashSet<string>)type.GetField(name, StaticPrivate).GetValue(null)).ToArray());
        var fields = new[] { "<TruthRevealed>k__BackingField", "<ExitKey>k__BackingField", "<GameCompleted>k__BackingField", "<WorldReunited>k__BackingField", "ProgressChanged", "FragmentCollected" }
            .ToDictionary(name => name, name => type.GetField(name, StaticPrivate).GetValue(null));
        var cache = typeof(NarrativeStory).GetField("cached", StaticPrivate);
        var previousStory = cache.GetValue(null);
        var reset = type.GetMethod("ResetSession", StaticPrivate);
        var collect = type.GetMethod("TryCollectFragment", StaticPrivate);
        const string sentence = "You come home. You help. <b>Door</b>\nDon't!";
        var samples = new List<string>();
        try
        {
            // Reset also detaches live scene listeners, so injected prerequisites cannot move the guide.
            reset.Invoke(null, null);
            var story = NarrativeStory.Load();
            string[] expected = {
                "*** **** ****. *** ****. <b>****</b>\n*****!",
                "YOU COME ****. YOU ****. <b>****</b>\n*****!",
                "YOU COME ****. YOU HELP. <b>DOOR</b>\n*****!",
                "YOU COME HOME. YOU HELP. <b>DOOR</b>\n*****!",
                "YOU COME HOME. YOU HELP. <b>DOOR</b>\nDON'T!"
            };
            string[] fragments = { TrialProgress.PoolFragment, TrialProgress.A1Fragment, TrialProgress.A2Fragment, TrialProgress.A3Fragment };
            for (int stage = 0; stage < expected.Length; stage++)
            {
                string actual = story.Render(sentence);
                Check(actual == expected[stage], "Unexpected star mask at language stage " + stage + ": " + actual);
                Check(actual == story.Render(sentence), "Mask must remain stable across refreshes");
                samples.Add(actual);
                if (stage < fragments.Length)
                    Check((bool)collect.Invoke(null, new object[] { fragments[stage] }), "Fragment prerequisite rejected");
            }
            Check(TrialProgress.TowerFragmentsRestored&&!TrialProgress.LanguageRestored, "Four fragments unlock tower before final language restoration");
            foreach (var line in story.lines)
                Check(!story.Render(line.text).Contains("*"), "Restored dialogue remains masked: " + line.id);
            return Newtonsoft.Json.JsonConvert.SerializeObject(new {
                passed = true,
                mode = "Editor Play Mode; isolated fragment prerequisites, original session state/listeners restored",
                checks = new[] { "five vocabulary stages", "one star per unknown character", "contractions", "punctuation/newlines/rich text preserved", "stable repeated words", "all story lines restored" },
                samples
            });
        }
        finally
        {
            reset.Invoke(null, null);
            foreach (var entry in sets)
            {
                var set = (HashSet<string>)type.GetField(entry.Key, StaticPrivate).GetValue(null);
                foreach (var value in entry.Value) set.Add(value);
            }
            foreach (var entry in fields) type.GetField(entry.Key, StaticPrivate).SetValue(null, entry.Value);
            cache.SetValue(null, previousStory);
        }
    }
}
