using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ArcheryTrial;
using BabelBlockout;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class VerifyNarrativeArchery
{
    const string SceneName = "04_Archery_Trial";
    const int RoundCount = 3;
    const int TargetsPerRound = 5;
    const float ShotSpeed = 28f;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    public static async Task<object> Main()
    {
        var steps = new List<object>();
        int startFrame = Time.frameCount;
        bool alreadyHadA1 = TrialProgress.HasA1Fragment;
        bool startedVerification = false;
        ArcheryTrialController trial = null;
        CharacterController body = null;
        Vector3 initialPosition = default;
        try
        {
            trial = FindTrial();
            var reward = Object.FindAnyObjectByType<ArcheryCourtyardReward>();
            Require(reward != null && reward.controller == trial && reward.viewer != null && reward.pickupFloor != null &&
                reward.rewardVisual != null && reward.sealedCage != null && reward.returnPortal != null,
                "The courtyard reward and return portal must be wired.");
            body = reward.viewer.GetComponentInParent<CharacterController>();
            Require(body != null, "The reward viewer must belong to the actual player CharacterController.");
            initialPosition = body.transform.position;
            await WaitFor(() => body.enabled && !PortalSceneTransition.IsActive, 8f, "player ready after arrival");
            initialPosition = body.transform.position;
            Require(!TrialProgress.HasA2Fragment, "Start a new Play Mode session before verifying the uncollected A2 reward.");
            startedVerification = true;
            Require(alreadyHadA1 && TrialProgress.HasPoolFragment, "Continue the actual pool/A1 session; no prerequisite injection.");

            trial.RestartTrial();
            await VerifyRetry(trial, steps);
            await CheckLockedReward(reward, body, initialPosition);
            steps.Add(new { check = "Standing at the monument before completion leaves the fragment sealed and the return portal locked" });

            var motionOrigins = InRound(trial, 2).ToDictionary(board => board, board => board.transform.localPosition.x);
            for (int round = 0; round < RoundCount; round++)
                await PlayRound(trial, round, steps, motionOrigins);

            Require(trial.IsComplete && trial.CompletedTargets == RoundCount * TargetsPerRound && trial.TargetHits == RoundCount * TargetsPerRound,
                "The complete courtyard must record exactly 15 accepted impacts.");
            await CheckCompletedReward(reward, body, steps);
            var report = new
            {
                passed = true,
                scene = SceneManager.GetActiveScene().path,
                source = "Editor Play Mode with LaunchArrow projectiles and simulated player positions at the monument",
                preparedA1Prerequisite = !alreadyHadA1,
                framesAdvanced = Time.frameCount - startFrame,
                state = State(trial),
                questHardwareTested = false,
                steps
            };
            WriteReport(report);
            return report;
        }
        catch (Exception exception)
        {
            WriteReport(new
            {
                passed = false,
                scene = SceneManager.GetActiveScene().path,
                error = exception.Message,
                framesAdvanced = Time.frameCount - startFrame,
                state = trial == null ? null : State(trial),
                steps
            });
            if (startedVerification && trial != null)
                trial.RestartTrial();
            throw;
        }
        finally
        {
            if (body != null)
                PlaceBody(body, initialPosition);
        }
    }

    public static async Task<object> VerifyReset()
    {
        var trial = FindTrial();
        var steps = new List<object>();
        trial.RestartTrial();
        try
        {
            await VerifyRetry(trial, steps);
            return new { passed = true, scene = SceneManager.GetActiveScene().path, steps };
        }
        finally
        {
            if (trial != null)
                trial.RestartTrial();
        }
    }

    static ArcheryTrialController FindTrial()
    {
        Require(Application.isPlaying && SceneManager.GetActiveScene().name == SceneName,
            $"Start Play Mode in {SceneName}.");
        var trial = Object.FindAnyObjectByType<ArcheryTrialController>();
        Require(trial != null && trial.useCourtyardRounds && trial.shootingOrigin != null,
            "An active courtyard controller and a shooting origin are required.");
        Require(trial.targets.Length == RoundCount * TargetsPerRound && trial.targets.Distinct().Count() == trial.targets.Length,
            "The courtyard must assign three groups of five distinct targets.");
        Require(trial.targets.All(target => target != null && target.face != null && target.hitCollider != null &&
            target.visual != null && target.dockingAnchor != null), "Every target needs a face, collider, visual and docking anchor.");
        Require(trial.cueGlyphs.Length == 3 && trial.cueGlyphs.All(cue => cue != null),
            "All three glyph cues must be assigned.");
        return trial;
    }

    static async Task VerifyRetry(ArcheryTrialController trial, List<object> steps)
    {
        await WaitFor(() => Arrows().Length == 0, 2f, "initial projectile cleanup");
        RequireReset(trial);
        var targets = trial.targets;
        var targetPoses = targets.Select(target => new LocalPose(target.transform)).ToArray();
        var visualPoses = targets.Select(target => new LocalPose(target.visual.transform)).ToArray();
        var originalGlyphs = targets.Select(target => target.glyph).ToArray();

        await PlayRound(trial, 0, null);
        var firstGlyph = InRound(trial, 1).First(target => target.glyph == trial.RequiredGlyph);
        await HitBoard(trial, firstGlyph);
        await WaitFor(() => firstGlyph.IsDocked, 2f, "glyph board docks before retry");
        RequireDocked(firstGlyph);
        Require(trial.CurrentRound == 1 && trial.RoundHits == 1 && trial.RequiredGlyph == 1,
            "The retry setup must have a docked board and a pending second-round glyph.");
        RequireCue(trial, 1);

        var next = InRound(trial, 1).First(target => target.glyph == trial.RequiredGlyph);
        var pending = Shoot(trial, FaceCenter(next), 18f).arrow;
        var start = pending.transform.position;
        await WaitFor(() => pending != null && pending.IsInFlight &&
            Vector3.Distance(start, pending.transform.position) > .06f, 2f, "an arrow in flight before retry");
        trial.RestartTrial();
        await WaitFor(() => pending == null && Arrows().Length == 0, 2f, "retry removes embedded and flying arrows");
        float impactWindow = Time.fixedTime + 1f;
        await WaitFor(() => Time.fixedTime >= impactWindow, 4f, "time for the removed arrow to reach the old target");
        RequireReset(trial);
        for (int i = 0; i < targets.Length; i++)
        {
            Require(targetPoses[i].Matches(targets[i].transform) && visualPoses[i].Matches(targets[i].visual.transform),
                $"Retry did not restore the authored hierarchy and pose of {targets[i].name}.");
            Require(targets[i].glyph == originalGlyphs[i], $"Retry changed the glyph of {targets[i].name}.");
        }
        steps.Add(new { check = "Retry during round two restores all 15 boards and glyphs, restarts round one, and removes all arrows", state = State(trial) });
    }

    static async Task PlayRound(ArcheryTrialController trial, int round, List<object> steps,
        IReadOnlyDictionary<ArcheryTarget, float> motionOrigins = null)
    {
        int before = trial.CompletedTargets;
        Require(trial.CurrentRound == round && trial.RoundHits == 0 && before == round * TargetsPerRound && !trial.IsTransitioning,
            $"Round {round + 1} must start with zero round hits and {round * TargetsPerRound} total hits.");
        var boards = InRound(trial, round).ToArray();
        var positionOrigins = boards.ToDictionary(board => board, board => board.transform.localPosition);
        Require(boards.All(board => board.isActiveAndEnabled && board.hitCollider.enabled && !board.IsRestored),
            $"All five boards must be hittable at the start of round {round + 1}.");

        if (round == 1)
        {
            Require(trial.RequiredGlyph == 0, "Round two must begin with the first glyph.");
            RequireCue(trial, 0);
            var decoy = boards.First(board => board.glyph != trial.RequiredGlyph);
            Require(decoy.feedbackRenderer != null, "The wrong-glyph board must have a renderer for its error flash.");
            var flash = new MaterialPropertyBlock();
            decoy.feedbackRenderer.GetPropertyBlock(flash);
            Color beforeFlash = flash.GetColor(BaseColor);
            int hits = trial.TargetHits;
            var shot = Shoot(trial, FaceCenter(decoy));
            await WaitFor(() => shot.arrow == null || !shot.arrow.IsInFlight, 3f, "wrong-glyph projectile impact");
            decoy.feedbackRenderer.GetPropertyBlock(flash);
            Color redFlash = flash.GetColor(BaseColor);
            Require(redFlash != beforeFlash && redFlash.r > redFlash.g + .15f && redFlash.r > redFlash.b + .15f,
                "The intended wrong-glyph board must flash red when the arrow hits it.");
            Require(trial.TargetHits == hits && trial.CompletedTargets == before && trial.RoundHits == 0 && !decoy.IsRestored,
                "An impact on the wrong glyph must leave both hit and restoration progress unchanged.");
            RequireCue(trial, 0);
            steps?.Add(new { check = "Wrong glyph impact flashes red and leaves the displayed cue and progress unchanged", hitGlyph = decoy.glyph, state = State(trial) });
        }

        if (round == 2)
        {
            var moving = boards.Where(board => board.movementAmplitude > 0f && board.movementSpeed > 0f).ToArray();
            Require(moving.Length > 0, "Round three needs moving targets.");
            await WaitFor(() => moving.All(board => Vector3.Distance(positionOrigins[board], board.transform.localPosition) > .04f),
                3f, "moving targets change position");
            var travel = moving.Select(board => new
            {
                board = board.name,
                metres = Vector3.Distance(positionOrigins[board], board.transform.localPosition)
            }).ToArray();
            steps?.Add(new { check = "Round three boards move during Play Mode", travel });
        }

        ArcheryArrow oldArrow = null;
        var restored = new List<string>();
        for (int i = 0; i < TargetsPerRound; i++)
        {
            int required = round == 1 ? i % 3 : -1;
            Require(trial.RequiredGlyph == required, $"Unexpected glyph cue after {i} restorations in round {round + 1}.");
            RequireCue(trial, required);
            var board = round == 2 ? trial.LitBoard
                : boards.Last(target => !target.IsRestored && (required < 0 || target.glyph == required));
            if (round == 2)
            {
                Require(board != null && !board.IsRestored && boards.Contains(board) &&
                    boards.Count(target => target.litBoardRenderer != null &&
                        target.litBoardRenderer.sharedMaterial == trial.litBoardMaterial) == 1 &&
                    board.litBoardRenderer != null && board.litBoardRenderer.sharedMaterial == trial.litBoardMaterial,
                    "Only one remaining drifting board may be lit.");
            }
            if (round == 0 && i == 0 && steps != null)
            {
                var aim = FaceCenter(board);
                var duplicate = Shoot(trial, aim);
                await HitBoard(trial, board);
                float impactWindow = Time.fixedTime + .18f;
                await WaitFor(() => Time.fixedTime >= impactWindow, 2f, "duplicate shot impact window");
                Require(trial.CompletedTargets == before + 1 && trial.TargetHits == before + 1 && trial.RoundHits == 1,
                    "Two arrows at the same stationary board must only restore one board.");
                steps.Add(new { check = "First round accepts any order and a second arrow at the same board cannot score", board = board.name,
                    duplicateSettled = duplicate.arrow == null || !duplicate.arrow.IsInFlight, state = State(trial) });
            }
            else
            {
                var nextRoundBoard = round == 0 && i == TargetsPerRound - 1 && steps != null
                    ? InRound(trial, 1).First(target => target.glyph == 0) : null;
                float motionOrigin = round == 2 ? motionOrigins[board] : 0f;
                oldArrow = await HitBoard(trial, board, motionOrigin, nextRoundBoard);
            }
            Require(trial.CompletedTargets == before + i + 1 && trial.RoundHits == i + 1 && !board.hitCollider.enabled,
                $"Round {round + 1}, hit {i + 1} must restore only {board.name} and disable its collider.");
            if (round == 2)
                Require(trial.LitBoard != board, "A valid hit must move the glow off the restored board.");
            restored.Add(board.name);
        }

        float transitionStarted = Time.time;
        Require(trial.IsTransitioning && trial.CurrentRound == round && !trial.IsComplete,
            $"The fifth hit must start the delayed transition for round {round + 1}.");
        Require(trial.LaunchArrow(trial.shootingOrigin.position, Vector3.up, ShotSpeed) == null,
            "Shooting must be blocked during the round transition.");
        if (round == 0 && steps != null)
        {
            await WaitFor(() => oldArrow == null, 2f, "previous-round arrow destroyed during transition");
            steps.Add(new { check = "A flying arrow aimed at the next round's board is destroyed when the current round ends" });
        }
        Require(Arrows().All(arrow => !arrow.IsInFlight), "The transition must cancel every flying arrow from its old round.");
        await WaitFor(() => !trial.IsTransitioning, trial.roundTransitionSeconds + 2f, $"round {round + 1} resolves");
        float transitionDuration = Time.time - transitionStarted;
        Require(transitionDuration >= trial.roundTransitionSeconds - .12f,
            $"Round {round + 1} switched early after {transitionDuration:F3}s.");
        foreach (var board in boards)
            RequireDocked(board);
        Require(trial.CompletedTargets == before + TargetsPerRound && trial.TargetHits == before + TargetsPerRound,
            "A previous-round arrow or duplicate must not affect the next stage.");
        steps?.Add(new { check = "Five boards restore and dock before the round advances", round = round + 1,
            hits = trial.CompletedTargets - before, restored, transitionDuration, state = State(trial) });
    }

    static async Task<ArcheryArrow> HitBoard(ArcheryTrialController trial, ArcheryTarget board,
        float motionOrigin = 0f, ArcheryTarget nextRoundBoard = null)
    {
        int before = trial.CompletedTargets;
        bool moving = trial.CurrentRound == 2 && board.movementAmplitude > 0f && board.movementSpeed > 0f;
        int attempts = moving ? 4 : 1;
        ArcheryArrow oldArrow = null;
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            var aim = moving ? await LeadBoard(trial, board, motionOrigin) : FaceCenter(board);
            float start = Time.fixedTime;
            var shot = Shoot(trial, aim);
            if (nextRoundBoard != null)
            {
                float launchAt = start + Mathf.Max(0f, shot.flightTime - .16f);
                await WaitFor(() => Time.fixedTime >= launchAt || !shot.arrow.IsInFlight, 3f, "time to launch a later arrow");
                Require(shot.arrow != null && shot.arrow.IsInFlight, "The earlier shot must still fly when the crossing-round shot launches.");
                const float lateImpactTime = 2.4f;
                Vector3 velocity = (FaceCenter(nextRoundBoard) - trial.shootingOrigin.position -
                    .5f * Physics.gravity * lateImpactTime * lateImpactTime) / lateImpactTime;
                oldArrow = Launch(trial, velocity.normalized, velocity.magnitude);
            }
            float deadline = start + shot.flightTime + .25f;
            await WaitFor(() => trial.CompletedTargets > before || shot.arrow == null || !shot.arrow.IsInFlight ||
                Time.fixedTime >= deadline, shot.flightTime + 3f, $"impact at {board.name}");
            if (trial.CompletedTargets > before)
            {
                Require(board.IsRestored && trial.CompletedTargets == before + 1,
                    $"The shot at {board.name} restored an unexpected board.");
                if (nextRoundBoard != null)
                    Require(oldArrow == null || !oldArrow.IsInFlight, "A late arrow continued flying once the transition began.");
                return oldArrow;
            }
        }
        throw new InvalidOperationException($"Could not restore {board.name} with {attempts} projectile shot(s) from {trial.shootingOrigin.position:F2}.");
    }

    static async Task<Vector3> LeadBoard(ArcheryTrialController trial, ArcheryTarget board, float motionOrigin)
    {
        Transform target = board.transform;
        float sampleStart = Time.fixedTime;
        float previousX = target.localPosition.x;
        await WaitFor(() => Time.fixedTime > sampleStart, 2f, "next moving-board sample");
        float currentX = target.localPosition.x;
        float sampleAngle = (Time.fixedTime - sampleStart) * board.movementSpeed;
        float sampleSine = Mathf.Sin(sampleAngle);
        // Estimate the phase from two observed positions and the authored sinusoidal motion.
        var center = FaceCenter(board);
        if (Mathf.Abs(sampleSine) < .0001f)
            return center;

        Vector3 axis = target.parent != null ? target.parent.TransformVector(Vector3.right) : Vector3.right;
        float relativeX = currentX - motionOrigin;
        float cosineComponent = (relativeX * Mathf.Cos(sampleAngle) - (previousX - motionOrigin)) / sampleSine;
        var aim = center;
        for (int i = 0; i < 4; i++)
        {
            float time = BallisticTime(aim - trial.shootingOrigin.position, ShotSpeed);
            float angle = board.movementSpeed * time;
            float lead = relativeX * (Mathf.Cos(angle) - 1f) + cosineComponent * Mathf.Sin(angle);
            aim = center + axis * lead;
        }
        return aim;
    }

    static (ArcheryArrow arrow, float flightTime) Shoot(ArcheryTrialController trial, Vector3 point, float speed = ShotSpeed)
    {
        Vector3 delta = point - trial.shootingOrigin.position;
        float time = BallisticTime(delta, speed);
        var direction = (delta - .5f * Physics.gravity * time * time).normalized;
        return (Launch(trial, direction, speed), time);
    }

    static float BallisticTime(Vector3 displacement, float speed)
    {
        Vector3 gravity = Physics.gravity;
        float speedTerm = speed * speed + Vector3.Dot(displacement, gravity);
        float discriminant = speedTerm * speedTerm - gravity.sqrMagnitude * displacement.sqrMagnitude;
        Require(discriminant >= 0f && speedTerm > 0f, $"The shot displacement {displacement:F2} is out of range at {speed} m/s.");
        return Mathf.Sqrt(2f * displacement.sqrMagnitude / (speedTerm + Mathf.Sqrt(discriminant)));
    }

    static ArcheryArrow Launch(ArcheryTrialController trial, Vector3 direction, float speed)
    {
        var arrow = trial.LaunchArrow(trial.shootingOrigin.position, direction, speed);
        Require(arrow != null && arrow.IsInFlight, "A valid shot must launch a flying arrow.");
        return arrow;
    }

    static async Task CheckLockedReward(ArcheryCourtyardReward reward, CharacterController body, Vector3 startPosition)
    {
        PlaceAtMonument(reward, body, 0f);
        await AdvanceFrames(4);
        Require(!TrialProgress.HasA2Fragment && reward.sealedCage.activeInHierarchy && !reward.returnPortal.IsLit &&
            reward.returnPortal.sealBlocker != null && reward.returnPortal.sealBlocker.enabled,
            "Reaching the monument before all 15 hits must leave the fragment and return portal sealed.");
        PlaceBody(body, startPosition);
        await AdvanceFrames(2);
    }

    static async Task CheckCompletedReward(ArcheryCourtyardReward reward, CharacterController body, List<object> steps)
    {
        await WaitFor(() => !reward.sealedCage.activeSelf && reward.rewardVisual.activeInHierarchy, 2f,
            "restored monument frees the fragment");
        Require(!TrialProgress.HasA2Fragment && !reward.returnPortal.IsLit && reward.returnPortal.sealBlocker.enabled,
            "Completing round three at the shooting position must not collect the distant fragment or open the return portal.");
        steps.Add(new { check = "The 15th hit releases the seal without collecting the distant fragment" });

        PlaceAtMonument(reward, body, .65f);
        await AdvanceFrames(4);
        Require(!TrialProgress.HasA2Fragment && !reward.returnPortal.IsLit,
            "Standing over the monument without approaching its floor must not collect the fragment.");
        PlaceAtMonument(reward, body, 0f);
        await WaitFor(() => TrialProgress.HasA2Fragment && reward.returnPortal.IsLit, 2f, "nearby fragment acquisition");
        Require(TrialProgress.HasA1Fragment && !reward.rewardVisual.activeSelf,
            "The real pickup must hide the A2 fragment and preserve the A1 prerequisite.");
        await WaitFor(() => !reward.returnPortal.IsOpening && !reward.returnPortal.sealBlocker.enabled,
            reward.returnPortal.awakeningDuration + 2f, "return portal awakening");
        Require(reward.returnPortal.activeEffects != null && reward.returnPortal.activeEffects.activeInHierarchy,
            "The open return portal must show its active effects.");
        steps.Add(new { check = "Approaching on the monument floor collects the A2 fragment and activates the return portal",
            a1 = TrialProgress.HasA1Fragment, a2 = TrialProgress.HasA2Fragment, returnPortalLit = reward.returnPortal.IsLit });
    }

    static void PlaceAtMonument(ArcheryCourtyardReward reward, CharacterController body, float heightOffset)
    {
        var monument = reward.rewardVisual.transform.position;
        var approach = reward.controller.shootingOrigin.position - monument;
        approach.y = 0f;
        Vector3 stand = monument + approach.normalized * (reward.pickupRadius * .92f);
        var from = new Vector3(stand.x, reward.pickupFloor.bounds.max.y + 1f, stand.z);
        Require(reward.pickupFloor.Raycast(new Ray(from, Vector3.down), out var floor, reward.pickupFloor.bounds.size.y + 2f),
            "The fragment must be reachable above its assigned pickup floor.");
        Vector3 delta = new Vector3(stand.x - reward.viewer.position.x, floor.point.y + .025f + heightOffset - body.bounds.min.y,
            stand.z - reward.viewer.position.z);
        PlaceBody(body, body.transform.position + delta);
    }

    static void PlaceBody(CharacterController body, Vector3 position)
    {
        bool wasEnabled = body.enabled;
        body.enabled = false;
        body.transform.position = position;
        body.enabled = wasEnabled;
        Physics.SyncTransforms();
    }

    static void RequireReset(ArcheryTrialController trial)
    {
        Require(trial.CurrentRound == 0 && trial.RoundHits == 0 && trial.CompletedTargets == 0 && trial.ShotsFired == 0 &&
            trial.TargetHits == 0 && trial.Bullseyes == 0 && !trial.IsTransitioning && !trial.IsComplete,
            "Retry must return to round one with zero statistics and progress.");
        RequireCue(trial, -1);
        Require(trial.targets.All(target => !target.IsRestored && !target.IsDocked), "Retry must clear all board restoration markers.");
        for (int i = 0; i < trial.targets.Length; i++)
        {
            Require(trial.targets[i].hitCollider.enabled == (i < TargetsPerRound),
                $"Retry left an incorrect collider state on {trial.targets[i].name}.");
        }
    }

    static void RequireCue(ArcheryTrialController trial, int glyph)
    {
        Require(trial.RequiredGlyph == glyph, $"Expected required glyph {glyph}, got {trial.RequiredGlyph}.");
        for (int i = 0; i < trial.cueGlyphs.Length; i++)
            Require(trial.cueGlyphs[i].activeInHierarchy == (i == glyph), $"Glyph cue {i} visibility does not match glyph {glyph}.");
    }

    static void RequireDocked(ArcheryTarget board)
    {
        Require(board.IsRestored && board.IsDocked && Vector3.Distance(board.visual.transform.position, board.dockingAnchor.position) < .03f,
            $"{board.name} must end on its assigned monument anchor.");
    }

    static Vector3 FaceCenter(ArcheryTarget board) => board.face.position;

    static IEnumerable<ArcheryTarget> InRound(ArcheryTrialController trial, int round) =>
        trial.targets.Skip(round * TargetsPerRound).Take(TargetsPerRound);

    static ArcheryArrow[] Arrows() => Object.FindObjectsByType<ArcheryArrow>();

    static MethodInfo ProgressMethod(string name) => typeof(TrialProgress).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException($"Required session setup method {name} is missing.");

    static Task AdvanceFrames(int count)
    {
        int targetFrame = Time.frameCount + count;
        return WaitFor(() => Time.frameCount >= targetFrame, 2f, "player loop updates");
    }

    static async Task WaitFor(Func<bool> ready, float seconds, string check)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (!ready() && clock.Elapsed.TotalSeconds < seconds)
            await Task.Delay(15);
        Require(ready(), $"Timed out waiting for {check}.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    static object State(ArcheryTrialController trial) => new
    {
        round = trial.CurrentRound + 1,
        trial.RoundHits,
        trial.RequiredGlyph,
        trial.IsTransitioning,
        trial.IsComplete,
        trial.CompletedTargets,
        trial.ShotsFired,
        trial.TargetHits,
        trial.Bullseyes,
        trial.Accuracy,
        activeArrows = Arrows().Length
    };

    static void WriteReport(object report)
    {
        string directory = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Design", "Babel_Blockout", "NarrativeOnboarding");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "M4_Archery.json"), JsonConvert.SerializeObject(report, Formatting.Indented));
    }

    readonly struct LocalPose
    {
        readonly Transform parent;
        readonly Vector3 position;
        readonly Quaternion rotation;
        readonly Vector3 scale;

        public LocalPose(Transform transform)
        {
            parent = transform.parent;
            position = transform.localPosition;
            rotation = transform.localRotation;
            scale = transform.localScale;
        }

        public bool Matches(Transform transform) => transform.parent == parent &&
            Vector3.Distance(transform.localPosition, position) < .001f &&
            Quaternion.Angle(transform.localRotation, rotation) < .1f &&
            Vector3.Distance(transform.localScale, scale) < .001f;
    }
}
