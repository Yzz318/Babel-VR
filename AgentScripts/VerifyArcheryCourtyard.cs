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
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Object = UnityEngine.Object;

public static class VerifyArcheryCourtyard
{
    const string SceneName = "04_Archery_Trial";
    const int RoundCount = 3;
    const int TargetsPerRound = 5;
    const int TotalTargets = RoundCount * TargetsPerRound;
    const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
    const string CaptureFolder = "Design/Babel_Blockout/ArcheryTrial/ArcBridge";
    static ArcheryBow Bow => Object.FindAnyObjectByType<ArcheryBow>();
    static float ShotSpeed => Bow.MaximumArrowSpeed;
    static Vector3 ShotGravity => Bow.ArrowGravity;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly FieldInfo ArrowFlightTime = typeof(ArcheryArrow).GetField("flightTime", PrivateInstance);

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
            var bridge = Object.FindAnyObjectByType<ArcheryCourtyardBridge>();
            Require(reward != null && reward.controller == trial && reward.viewer != null && reward.pickupFloor != null &&
                reward.rewardVisual != null && reward.sealedCage != null && reward.returnPortal != null && bridge != null,
                "The courtyard reward, bridge and return portal must be wired.");
            body = reward.viewer.GetComponentInParent<CharacterController>();
            Require(body != null, "The reward viewer must belong to the actual player CharacterController.");
            initialPosition = body.transform.position;
            await WaitFor(() => body.enabled && !PortalSceneTransition.IsActive, 8f, "player ready after arrival");
            initialPosition = body.transform.position;
            Require(!TrialProgress.HasA2Fragment, "Start a new Play Mode session before verifying the uncollected A2 reward.");
            startedVerification = true;
            if (!alreadyHadA1)
                Require((bool)ProgressMethod("TryCollectA1Fragment").Invoke(null, null), "A1 prerequisite setup failed.");

            trial.RestartTrial();
            RequireHiddenBridge(bridge);
            steps.Add(new { check = "The bridge begins fully hidden with no active bridge colliders" });
            await VerifyBowInputs(trial, steps);
            await VerifyDesktopAim(trial, steps);
            await CaptureArrowArc(trial);
            await VerifyRetry(trial, steps);
            await CheckLockedReward(reward, body, initialPosition);
            steps.Add(new { check = "Standing at the monument before completion leaves the fragment sealed and the return portal locked" });

            var motionOrigins = InRound(trial, 2).ToDictionary(board => board, board => board.transform.localPosition.x);
            for (int round = 0; round < RoundCount; round++)
                await PlayRound(trial, round, steps, motionOrigins);

            Require(trial.IsComplete && trial.CompletedTargets == TotalTargets && trial.TargetHits == TotalTargets,
                "The complete courtyard must record exactly 15 accepted impacts.");
            await CheckBridgeReveal(reward, bridge, steps);
            await CheckSideWalkway(body, initialPosition, steps);
            await PressRetry(trial);
            await WaitFor(() => !bridge.IsWalkable, 2f, "bridge closure after retry before pickup");
            RequireReset(trial);
            RequireHiddenBridge(bridge);
            Require(reward.sealedCage.activeInHierarchy && !TrialProgress.HasA2Fragment, "Retry must reseal the uncollected fragment.");
            steps.Add(new { check = "Keyboard R after the bridge reveal and before pickup hides the bridge, removes all bridge colliders and reseals the fragment" });

            for (int round = 0; round < RoundCount; round++)
                await PlayRound(trial, round, null, motionOrigins);
            await CheckCompletedReward(reward, bridge, body, initialPosition, steps);
            var finalState = State(trial);
            await VerifyRevisit(bridge, steps);
            var report = new
            {
                passed = true,
                scene = SceneManager.GetActiveScene().path,
                source = "Editor Play Mode with flying projectiles, simulated bow and desktop input, and the scene CharacterController",
                preparedA1Prerequisite = !alreadyHadA1,
                framesAdvanced = Time.frameCount - startFrame,
                state = finalState,
                arrow = new { minimumSpeed = Bow.MinimumArrowSpeed, maximumSpeed = ShotSpeed, gravityScale = Bow.GravityScale },
                screenshots = new[] { "ArrowMidFlight.png", "BridgeMidReveal.png", "BridgeFinished.png" }
                    .Select(name => CaptureFolder + "/" + name),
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
            if (startedVerification && Application.isPlaying)
            {
                ProgressMethod("ResetSession").Invoke(null, null);
                if (alreadyHadA1)
                    ProgressMethod("TryCollectA1Fragment").Invoke(null, null);
            }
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
        Require(trial.roundCaption != null && trial.roundCaption.font == trial.statusText.font && trial.litBoardMaterial != null &&
            trial.litBoardMaterial.IsKeywordEnabled("_EMISSION"), "The world-space Inter caption and emissive frame material must be assigned.");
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

        ArcheryArrow pending = null;
        await PressRetry(trial, async () =>
        {
            var next = InRound(trial, 1).First(target => target.glyph == trial.RequiredGlyph);
            pending = Shoot(trial, FaceCenter(next)).arrow;
            var start = pending.transform.position;
            await WaitFor(() => pending != null && pending.IsInFlight &&
                Vector3.Distance(start, pending.transform.position) > .06f, 2f, "an arrow in flight before retry");
        });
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
        steps.Add(new { check = "Keyboard R during round two restores all 15 boards and glyphs, restarts round one, and removes all arrows", state = State(trial) });
    }

    static async Task PressRetry(ArcheryTrialController trial, Func<Task> beforePress = null)
    {
        var bow = Object.FindAnyObjectByType<ArcheryBow>();
        var previousKeyboard = Keyboard.current;
        await WaitFor(() => Application.isFocused && !bow.IsUsingXR && bow.IsInShootingZone,
            4f, "focused desktop player at the shooting platform");

        var keyboard = InputSystem.AddDevice<Keyboard>();
        Action selectKeyboard = () => keyboard.MakeCurrent();
        InputSystem.onAfterUpdate += selectKeyboard;
        try
        {
            selectKeyboard();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await AdvanceFrames(3);

            if (beforePress != null)
                await beforePress();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            await WaitFor(() => trial.CurrentRound == 0 && trial.ShotsFired == 0, 3f, "keyboard R resets the trial");
        }
        finally
        {
            InputSystem.onAfterUpdate -= selectKeyboard;
            InputSystem.RemoveDevice(keyboard);
            if (previousKeyboard != null && previousKeyboard.added)
                previousKeyboard.MakeCurrent();
        }
    }

    static async Task VerifyBowInputs(ArcheryTrialController trial, List<object> steps)
    {
        var bow = Object.FindAnyObjectByType<ArcheryBow>();
        Require(bow != null && bow.TrajectoryLine != null && !bow.TrajectoryLine.enabled && !bow.ShowTrajectoryInAllRounds,
            "The trajectory must be assigned, hidden at rest, and limited to round one by default.");

        float worstDeviation = 0f;
        foreach (bool leftHolds in new[] { true, false })
        {
            using var input = new SimulatedBow(bow, leftHolds);
            input.Grab();
            input.Draw();
            var line = bow.TrajectoryLine;
            Require(line.enabled && line.positionCount >= 2, "A round-one VR draw must show the trajectory.");
            float speed = Mathf.Lerp(bow.MinimumArrowSpeed, bow.MaximumArrowSpeed, bow.DrawAmount);
            Vector3 direction = bow.BowVisual.forward;
            Vector3 origin = bow.StringRestPoint.position + direction * (bow.PreviewArrowLength - bow.DrawAmount * bow.FullPullDistance);
            const float sampleTime = .04f;
            Vector3 expected = origin + direction * (speed * sampleTime) + bow.ArrowGravity * (.5f * sampleTime * sampleTime);
            Require(Vector3.Distance(line.GetPosition(0), origin) < .001f && Vector3.Distance(line.GetPosition(1), expected) < .001f,
                "The guide must use the release origin, draw-scaled launch speed and scaled arrow gravity.");

            input.CancelTracking();
            Require(!line.enabled && bow.DrawAmount == 0f, "Loss of draw-hand tracking must cancel the draw and hide the guide.");
            input.Draw();
            var positions = new Vector3[line.positionCount];
            line.GetPositions(positions);
            int shots = trial.ShotsFired;
            input.ReleaseArrow();
            Require(trial.ShotsFired == shots + 1 && !line.enabled, "Releasing the opposite trigger must fire one arrow and hide the guide.");
            input.ReturnBow();
            var flying = Arrows().Single(arrow => arrow.IsInFlight);
            await WaitFor(() => flying && (float)ArrowFlightTime.GetValue(flying) >= .11f, 2f, "the live arrow advances along the guide");
            float elapsed = (float)ArrowFlightTime.GetValue(flying);
            float sample = elapsed / sampleTime;
            int segment = Mathf.FloorToInt(sample);
            Require(flying.IsInFlight && segment + 1 < positions.Length, "Flight comparison needs two nearby guide samples.");
            float deviation = Vector3.Distance(flying.transform.position,
                Vector3.Lerp(positions[segment], positions[segment + 1], sample - segment));
            worstDeviation = Mathf.Max(worstDeviation, deviation);
            Require(deviation < .004f, $"Live flight differs from the guide by {deviation:F4} m.");
            Vector3 velocity = direction * speed + bow.ArrowGravity * elapsed;
            Require(Vector3.Angle(flying.transform.forward, velocity) < .15f, "The arrow nose must follow its live velocity.");
            trial.RestartTrial();
        }

        const float range = 8f;
        float halfSpeed = Mathf.Lerp(bow.MinimumArrowSpeed, ShotSpeed, .5f);
        float Drop(float speed) => -.5f * ShotGravity.y * Mathf.Pow(range / speed, 2f);
        Require(Drop(halfSpeed) - Drop(ShotSpeed) > .6f, "Half draw must visibly drop sooner than full draw.");
        steps.Add(new { check = "Either hand can hold and shoot. The live arrow tracks the preview and turns with its velocity.",
            worstDeviationMetres = worstDeviation, horizontalRangeMetres = range,
            halfDrawDropMetres = Drop(halfSpeed), fullDrawDropMetres = Drop(ShotSpeed) });
    }

    static async Task VerifyDesktopAim(ArcheryTrialController trial, List<object> steps)
    {
        var bow = Bow;
        var board = InRound(trial, 0).Last();
        var previous = Mouse.current;
        var mouse = InputSystem.AddDevice<Mouse>();
        Action select = () => mouse.MakeCurrent();
        InputSystem.onAfterUpdate += select;
        try
        {
            select();
            Vector2 screen = bow.PlayerCamera.WorldToScreenPoint(FaceCenter(board));
            Require(bow.PlayerCamera.pixelRect.Contains(screen), "The far board must be visible within the desktop camera.");
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            await AdvanceFrames(3);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(MouseButton.Left));
            await WaitFor(() => bow.DrawAmount >= .999f, 3f, "full desktop mouse draw");
            Require(bow.TrajectoryLine.enabled, "The first-round guide must also be visible for desktop input.");
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            await WaitFor(() => trial.ShotsFired == 1, 2f, "desktop left-button release launches the arrow");
            await WaitFor(() => board.IsRestored, 3f, "the full-draw mouse shot lands on the far board");
            Require(trial.TargetHits == 1 && trial.ShotsFired == 1, "The uncompensated mouse cursor must land one shot on the selected board.");
            steps.Add(new { check = "Desktop left-mouse draw and release at the far tablet's screen position automatically compensates for drop",
                board = board.name, targetHits = trial.TargetHits });
        }
        finally
        {
            InputSystem.onAfterUpdate -= select;
            InputSystem.RemoveDevice(mouse);
            if (previous != null && previous.added) previous.MakeCurrent();
            trial.RestartTrial();
        }
    }

    static async Task CaptureArrowArc(ArcheryTrialController trial)
    {
        var bow = Bow;
        var guide = bow.TrajectoryLine;
        using (var input = new SimulatedBow(bow, true))
        {
            input.Grab();
            input.Draw(.5f, new Vector3(.2f, .34f, 1f).normalized);
            Require(guide.enabled && guide.positionCount > 12, "The half-draw guide must show enough of the arc for capture.");
            input.ReleaseArrow();
            input.ReturnBow();
        }
        var flying = Arrows().Single(arrow => arrow.IsInFlight);
        await WaitFor(() => flying && (float)ArrowFlightTime.GetValue(flying) >= .32f, 3f, "the arrow rises along the preview");
        Require(flying.IsInFlight, "The arrow must still be flying in the capture.");
        // The live bow hides its guide on release. Restore the sampled line for this diagnostic frame.
        float width = guide.widthMultiplier;
        guide.widthMultiplier = width * .65f;
        guide.enabled = true;
        try
        {
            CaptureFrame("ArrowMidFlight.png", new Vector3(-3.2f, 2.4f, 6.4f), new Vector3(0f, 1.78f, 4.65f), 58f);
        }
        finally
        {
            guide.enabled = false;
            guide.widthMultiplier = width;
            trial.RestartTrial();
        }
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
        if (steps != null)
        {
            var reach = boards.Select(board =>
            {
                Vector3 delta = FaceCenter(board) - trial.shootingOrigin.position;
                Vector3 direction = ShotDirection(delta, ShotSpeed, out float time);
                float elevation = Mathf.Asin(direction.y) * Mathf.Rad2Deg;
                float liftAboveSight = elevation - Mathf.Asin(delta.normalized.y) * Mathf.Rad2Deg;
                Require(elevation >= -10f && elevation <= 27f, $"{board.name} needs an unreasonable {elevation:F1}° elevation.");
                float minLift = liftAboveSight, maxLift = liftAboveSight;
                if (round == 2)
                {
                    Vector3 axis = board.transform.parent.TransformVector(Vector3.right);
                    float currentOffset = board.transform.localPosition.x - motionOrigins[board];
                    foreach (int side in new[] { -1, 1 })
                    {
                        Vector3 drift = delta + axis * (side * board.movementAmplitude - currentOffset);
                        Vector3 driftDirection = ShotDirection(drift, ShotSpeed, out _);
                        float driftElevation = Mathf.Asin(driftDirection.y) * Mathf.Rad2Deg;
                        Require(driftElevation >= -10f && driftElevation <= 27f,
                            $"{board.name} reaches an unreasonable {driftElevation:F1}° elevation at the edge of its drift.");
                        float lift = driftElevation - Mathf.Asin(drift.normalized.y) * Mathf.Rad2Deg;
                        minLift = Mathf.Min(minLift, lift);
                        maxLift = Mathf.Max(maxLift, lift);
                    }
                }
                return new { board = board.name, rangeMetres = Vector3.ProjectOnPlane(delta, Vector3.up).magnitude,
                    elevationDegrees = elevation, liftAboveSightDegrees = liftAboveSight, minLift, maxLift, flightSeconds = time };
            }).ToArray();
            steps.Add(new { check = "Full-draw elevation from the shooting platform, including both extremes of round-three drift",
                round = round + 1, reach });
        }

        if (round == 1)
        {
            Require(trial.RequiredGlyph == 0, "Round two must begin with the first glyph.");
            RequireCue(trial, 0);
            if (steps != null)
            {
                RequireCaption(trial, "Match the symbol on the stele");
                var cueScale = trial.cueGlyphRoot.localScale;
                await WaitFor(() => trial.cueGlyphRoot.localScale.magnitude > cueScale.magnitude * 1.16f, 2f,
                    "the stele's glyph cue pulses at the round-two start");
                await WaitFor(() => Vector3.Distance(trial.cueGlyphRoot.localScale, cueScale) < .03f, 2f,
                    "the glyph cue returns to its baseline scale");
                VerifyTrajectoryPolicy(false);
                steps.Add(new { check = "Round two displays a world-space caption, pulses the stele cue and honors the all-rounds arc setting" });
            }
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
            RequireCaption(trial, "Only the glowing tablet counts.");
            RequireLitBoard(trial, boards);
            var moving = boards.Where(board => board.movementAmplitude > 0f && board.movementSpeed > 0f).ToArray();
            Require(moving.Length > 0, "Round three needs moving targets.");
            await WaitFor(() => moving.All(board => Vector3.Distance(positionOrigins[board], board.transform.localPosition) > .04f),
                3f, "moving targets change position");
            var travel = moving.Select(board => new
            {
                board = board.name,
                metres = Vector3.Distance(positionOrigins[board], board.transform.localPosition)
            }).ToArray();
            var litBefore = trial.LitBoard;
            var unlit = boards.First(board => board != litBefore);
            var flash = new MaterialPropertyBlock();
            var aim = await LeadBoard(trial, unlit, motionOrigins[unlit]);
            var shot = Shoot(trial, aim);
            await WaitFor(() => shot.arrow == null || !shot.arrow.IsInFlight, 3f, "unlit board projectile impact");
            unlit.feedbackRenderer.GetPropertyBlock(flash);
            var red = flash.GetColor(BaseColor);
            Require(red.r > red.g + .15f && red.r > red.b + .15f,
                "The intended unlit moving board must flash red on impact.");
            Require(trial.LitBoard == litBefore && trial.TargetHits == before && trial.CompletedTargets == before &&
                trial.RoundHits == 0 && !unlit.IsRestored, "Hitting an unlit tablet must keep the active light and all progress.");
            await WaitFor(() => !trial.roundCaption.gameObject.activeSelf, 5f, "round-three caption auto-hides");
            steps?.Add(new { check = "Round three boards drift, an unlit impact flashes red without scoring and the round caption auto-hides",
                unlit = unlit.name, lit = litBefore.name, travel, state = State(trial) });
        }

        ArcheryArrow oldArrow = null;
        var restored = new List<string>();
        for (int i = 0; i < TargetsPerRound; i++)
        {
            int required = round == 1 ? i % 3 : -1;
            Require(trial.RequiredGlyph == required, $"Unexpected glyph cue after {i} restorations in round {round + 1}.");
            RequireCue(trial, required);
            var board = round == 2 ? RequireLitBoard(trial, boards)
                : boards.Last(target => !target.IsRestored && (required < 0 || target.glyph == required));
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
                Require(trial.LitBoard != board && board.litBoardRenderer.sharedMaterial != trial.litBoardMaterial,
                    "A scored drifting board must relinquish the glow.");
            restored.Add(board.name);
        }

        float transitionStarted = Time.time;
        Require(trial.IsTransitioning && trial.CurrentRound == round && !trial.IsComplete,
            $"The fifth hit must start the delayed transition for round {round + 1}.");
        Require(trial.LaunchArrow(trial.shootingOrigin.position, Vector3.up, ShotSpeed) == null,
            "Shooting must be blocked during the round transition.");
        if (round == 0 && steps != null)
        {
            VerifyTrajectoryPolicy(true);
            steps.Add(new { check = "The arc stays hidden during a round transition with the all-rounds setting enabled" });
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
                    .5f * ShotGravity * lateImpactTime * lateImpactTime) / lateImpactTime;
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

    static (ArcheryArrow arrow, float flightTime) Shoot(ArcheryTrialController trial, Vector3 point)
    {
        Vector3 direction = ShotDirection(point - trial.shootingOrigin.position, ShotSpeed, out float time);
        return (Launch(trial, direction, ShotSpeed), time);
    }

    static Vector3 ShotDirection(Vector3 displacement, float speed, out float time)
    {
        time = BallisticTime(displacement, speed);
        return (displacement - .5f * ShotGravity * time * time).normalized;
    }

    static float BallisticTime(Vector3 displacement, float speed)
    {
        Vector3 gravity = ShotGravity;
        float speedTerm = speed * speed + Vector3.Dot(displacement, gravity);
        float discriminant = speedTerm * speedTerm - gravity.sqrMagnitude * displacement.sqrMagnitude;
        Require(discriminant >= 0f && speedTerm > 0f, $"The shot displacement {displacement:F2} is out of range at {speed} m/s.");
        return Mathf.Sqrt(2f * displacement.sqrMagnitude / (speedTerm + Mathf.Sqrt(discriminant)));
    }

    static ArcheryArrow Launch(ArcheryTrialController trial, Vector3 direction, float speed)
    {
        var arrow = trial.LaunchArrow(trial.shootingOrigin.position, direction, speed, Bow.GravityScale);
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

    static void RequireHiddenBridge(ArcheryCourtyardBridge bridge)
    {
        var guards = Object.FindObjectsByType<BoxCollider>().Where(collider => collider.name == "Pool end").ToArray();
        Require(!bridge.IsWalkable && bridge.GetComponentsInChildren<Renderer>().Length == 0 &&
            bridge.GetComponentsInChildren<Collider>().All(collider => !collider.enabled) &&
            guards.Length == 2 && guards.All(collider => collider.enabled),
            "The closed bridge must hide every fold, disable every bridge collider and keep both basin ends guarded.");
    }

    static async Task CheckBridgeReveal(ArcheryCourtyardReward reward, ArcheryCourtyardBridge bridge, List<object> steps)
    {
        await WaitFor(() => !reward.sealedCage.activeSelf && reward.rewardVisual.activeInHierarchy, 2f,
            "restored monument frees the fragment");
        Require(!TrialProgress.HasA2Fragment && !reward.returnPortal.IsLit && reward.returnPortal.sealBlocker.enabled,
            "Completing round three at the shooting position must not collect the distant fragment or open the return portal.");
        steps.Add(new { check = "The 15th hit releases the seal without collecting the distant fragment" });

        float started = Time.time;
        int foldCount = bridge.GetComponentsInChildren<Renderer>(true).Length;
        await WaitFor(() => bridge.GetComponentsInChildren<Renderer>().Length >= foldCount / 2, 3f, "half the paper folds appear");
        int midCount = bridge.GetComponentsInChildren<Renderer>().Length;
        Require(midCount < foldCount && !bridge.IsWalkable && bridge.GetComponentsInChildren<Collider>().Length == 0,
            "The animated bridge must contain both visible and hidden folds, and remain non-colliding mid-reveal.");
        CaptureFrame("BridgeMidReveal.png", new Vector3(.04f, 2.05f, -.8f), new Vector3(0f, .85f, 8.9f), 59f);
        await WaitFor(() => bridge.IsWalkable, 4f, "the unfolded bridge becomes walkable");
        float revealSeconds = Time.time - started;
        Require(bridge.GetComponentsInChildren<Renderer>().Length == foldCount &&
            bridge.GetComponentsInChildren<Collider>().Count(collider => collider.enabled) == 9 &&
            revealSeconds > 2f && revealSeconds < 3.1f, "Every fold and its deck and guard colliders must be ready in about 2–3 seconds.");
        CaptureFrame("BridgeFinished.png", new Vector3(.04f, 2.05f, -.8f), new Vector3(0f, .85f, 8.9f), 59f);
        steps.Add(new { check = "The bridge unfolds in sequence and enables its ramps, deck and guards at the end",
            visibleFoldsMidReveal = midCount, totalFolds = foldCount, revealSeconds });
    }

    static async Task CheckSideWalkway(CharacterController body, Vector3 start, List<object> steps)
    {
        const float walkwayX = 5.45f;
        const float walkwayEnd = 11.85f;
        await WalkTo(body, new Vector2(walkwayX, start.z));
        await WalkTo(body, new Vector2(walkwayX, walkwayEnd));
        await WalkTo(body, new Vector2(2.6f, walkwayEnd));
        Require(!TrialProgress.HasA2Fragment && body.bounds.min.y > -.12f, "The existing side walk must connect to the rear terrace.");
        await WalkTo(body, new Vector2(walkwayX, walkwayEnd));
        await WalkTo(body, new Vector2(walkwayX, start.z));
        await WalkTo(body, new Vector2(start.x, start.z));
        steps.Add(new { check = "The scene CharacterController walks to the rear terrace and back on the original side walkway" });
    }

    static async Task WalkTo(CharacterController body, Vector2 destination)
    {
        await WaitFor(() =>
        {
            Vector3 position = body.transform.position;
            Vector3 delta = new Vector3(destination.x - position.x, 0f, destination.y - position.z);
            if (delta.magnitude <= .035f)
                return true;
            body.Move(Vector3.ClampMagnitude(delta, .16f) + Vector3.down * .04f);
            return false;
        }, 7f, $"CharacterController reaches {destination:F2}");
    }

    static async Task CheckCompletedReward(ArcheryCourtyardReward reward, ArcheryCourtyardBridge bridge,
        CharacterController body, Vector3 startPosition, List<object> steps)
    {
        await WaitFor(() => bridge.IsWalkable, 5f, "bridge is ready after recompleting the trial");
        PlaceAtMonument(reward, body, .65f);
        await AdvanceFrames(4);
        Require(!TrialProgress.HasA2Fragment && !reward.returnPortal.IsLit,
            "Standing over the monument without approaching its floor must not collect the fragment.");
        PlaceBody(body, startPosition);
        await WalkBridgeWithKeyboard(reward, body, steps);
        Require(TrialProgress.HasA1Fragment && !reward.rewardVisual.activeSelf,
            "The real pickup must hide the A2 fragment and preserve the A1 prerequisite.");
        await WaitFor(() => !reward.returnPortal.IsOpening && !reward.returnPortal.sealBlocker.enabled,
            reward.returnPortal.awakeningDuration + 2f, "return portal awakening");
        Require(reward.returnPortal.activeEffects != null && reward.returnPortal.activeEffects.activeInHierarchy,
            "The open return portal must show its active effects.");
        steps.Add(new { check = "Approaching from the bridge onto the monument floor collects the A2 fragment and activates the return portal",
            a1 = TrialProgress.HasA1Fragment, a2 = TrialProgress.HasA2Fragment, returnPortalLit = reward.returnPortal.IsLit });
    }

    static async Task WalkBridgeWithKeyboard(ArcheryCourtyardReward reward, CharacterController body, List<object> steps)
    {
        var previous = Keyboard.current;
        var simulator = Object.FindAnyObjectByType<XRInteractionSimulator>();
        bool simulatorWasEnabled = simulator && simulator.enabled;
        // The Editor simulator also binds W to a tracked-head offset that survives scene reloads.
        if (simulatorWasEnabled) simulator.enabled = false;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        Action select = () => keyboard.MakeCurrent();
        InputSystem.onAfterUpdate += select;
        try
        {
            select();
            Vector3 start = body.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            await WaitFor(() => body.transform.position.z >= 6f, 6f, "W walks directly from the shooting platform to mid-bridge");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await AdvanceFrames(3);
            float deckHeight = body.bounds.min.y;
            Require(Mathf.Abs(body.transform.position.x) < .12f && deckHeight > .19f && deckHeight < .34f,
                "The scene player must stand on the bridge deck above the basin.");
            body.Move(Vector3.right * 2f);
            float right = body.transform.position.x;
            body.Move(Vector3.left * 3f);
            float left = body.transform.position.x;
            Require(right > .6f && right < 1.10f && left < -.6f && left > -1.10f,
                "The bridge rails must stop the actual CharacterController on both sides.");
            body.Move(Vector3.left * body.transform.position.x);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            await WaitFor(() => TrialProgress.HasA2Fragment && reward.returnPortal.IsLit, 6f, "W reaches the far ramp and picks up the fragment");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            steps.Add(new { check = "WASD movement uses the real CharacterController to cross the bridge and its ramps, with lateral motion stopped by both rails",
                walkedMetres = body.transform.position.z - start.z, deckHeightMetres = deckHeight, leftRail = left, rightRail = right });
        }
        finally
        {
            InputSystem.onAfterUpdate -= select;
            InputSystem.RemoveDevice(keyboard);
            if (previous != null && previous.added) previous.MakeCurrent();
            if (simulatorWasEnabled) simulator.enabled = true;
        }
    }

    static async Task VerifyRevisit(ArcheryCourtyardBridge previous, List<object> steps)
    {
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            $"Assets/Scenes/{SceneName}.unity", new LoadSceneParameters(LoadSceneMode.Single));
        ArcheryCourtyardBridge reloaded = null;
        await WaitFor(() =>
        {
            reloaded = Object.FindAnyObjectByType<ArcheryCourtyardBridge>();
            return reloaded && reloaded != previous;
        }, 8f, "a genuine A2 scene reload after pickup");
        Require(TrialProgress.HasA2Fragment && reloaded.IsWalkable &&
            reloaded.GetComponentsInChildren<Renderer>().Length == reloaded.GetComponentsInChildren<Renderer>(true).Length &&
            !reloaded.GetComponentInChildren<AudioSource>().isPlaying,
            "Re-entering with A2 already collected must open the bridge immediately and silently.");
        await WaitFor(() => Bow.IsInShootingZone && Bow.DesktopBody.enabled, 3f, "the returning player spawns at the shooting platform");
        steps.Add(new { check = "Reloading the A2 scene after pickup immediately restores the full bridge and colliders" });
    }

    static void CaptureFrame(string name, Vector3 position, Vector3 lookAt, float verticalFov)
    {
        const int width = 1600, height = 1000;
        var camera = Bow.PlayerCamera;
        var view = camera.transform;
        Vector3 previousPosition = view.position;
        Quaternion previousRotation = view.rotation;
        float previousFov = camera.fieldOfView;
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            view.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
            camera.fieldOfView = verticalFov;
            camera.targetTexture = target;
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            Directory.CreateDirectory(CaptureFolder);
            File.WriteAllBytes(Path.Combine(CaptureFolder, name), image.EncodeToPNG());
        }
        finally
        {
            view.SetPositionAndRotation(previousPosition, previousRotation);
            camera.fieldOfView = previousFov;
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
        }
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
        Require(trial.LitBoard == null && !trial.roundCaption.gameObject.activeSelf,
            "Retry clears the round caption and active light.");
        Require(trial.targets.All(target => !target.IsRestored && !target.IsDocked), "Retry must clear all board restoration markers.");
        for (int i = 0; i < trial.targets.Length; i++)
        {
            Require(trial.targets[i].hitCollider.enabled == (i < TargetsPerRound),
                $"Retry left an incorrect collider state on {trial.targets[i].name}.");
        }
    }

    static void RequireCaption(ArcheryTrialController trial, string caption)
    {
        Require(trial.roundCaption.gameObject.activeInHierarchy && trial.roundCaption.text.StartsWith(caption),
            "The round must open with the expected caption.");
        var camera = Object.FindAnyObjectByType<ArcheryBow>().PlayerCamera;
        Vector3 viewport = camera.WorldToViewportPoint(trial.roundCaption.transform.position);
        Require(viewport.x > .2f && viewport.x < .8f && viewport.y > .2f && viewport.y < .8f && viewport.z > 0f,
            "The instruction caption must be near the shooting platform sightline.");
    }

    static ArcheryTarget RequireLitBoard(ArcheryTrialController trial, ArcheryTarget[] boards)
    {
        var lit = boards.Where(board => board.litBoardRenderer != null &&
            board.litBoardRenderer.sharedMaterial == trial.litBoardMaterial).ToArray();
        Require(lit.Length == 1 && lit[0] == trial.LitBoard && !lit[0].IsRestored && lit[0].hitCollider.enabled &&
            lit[0].litBoardRenderer.sharedMaterial.IsKeywordEnabled("_EMISSION"),
            "Exactly one remaining moving board must be visibly lit and eligible to score.");
        return lit[0];
    }

    static void VerifyTrajectoryPolicy(bool transitioning)
    {
        var bow = Object.FindAnyObjectByType<ArcheryBow>();
        using var input = new SimulatedBow(bow, true);
        input.Grab();
        input.Draw();
        Require(!bow.TrajectoryLine.enabled, "The arc must be hidden by default outside round one or during a transition.");
        bow.ShowTrajectoryInAllRounds = true;
        input.Step();
        Require(bow.TrajectoryLine.enabled == !transitioning, "The all-rounds toggle must honor transitions.");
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
        string directory = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Design", "Babel_Blockout", "ArcheryTrial");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "CourtyardVerification.json"), JsonConvert.SerializeObject(report, Formatting.Indented));
    }

    sealed class SimulatedBow : IDisposable
    {
        readonly ArcheryBow bow;
        readonly bool leftHolds;
        readonly Transform gripHand;
        readonly Transform drawHand;
        readonly Vector3 leftPosition;
        readonly Quaternion leftRotation;
        readonly Vector3 rightPosition;
        readonly Quaternion rightRotation;
        readonly Vector3 stand;
        readonly bool allRounds;
        readonly bool wasXR;

        public SimulatedBow(ArcheryBow bow, bool leftHolds)
        {
            this.bow = bow;
            this.leftHolds = leftHolds;
            gripHand = leftHolds ? bow.LeftHand : bow.RightHand;
            drawHand = leftHolds ? bow.RightHand : bow.LeftHand;
            leftPosition = bow.LeftHand.position;
            leftRotation = bow.LeftHand.rotation;
            rightPosition = bow.RightHand.position;
            rightRotation = bow.RightHand.rotation;
            stand = (Vector3)Field("standPosition").GetValue(bow);
            allRounds = bow.ShowTrajectoryInAllRounds;
            wasXR = bow.IsUsingXR;
            Field("<IsUsingXR>k__BackingField").SetValue(bow, true);
            Invoke("ResetInput");
        }

        string Grip => leftHolds ? "leftGrip" : "rightGrip";
        string OtherGrip => leftHolds ? "rightGrip" : "leftGrip";
        string Trigger => leftHolds ? "rightTrigger" : "leftTrigger";
        string OtherTrigger => leftHolds ? "leftTrigger" : "rightTrigger";

        public void Grab()
        {
            gripHand.SetPositionAndRotation(stand + Vector3.right * .03f, Quaternion.identity);
            drawHand.SetPositionAndRotation(stand - Vector3.right * .03f, Quaternion.identity);
            Button(Grip, false);
            Button(OtherGrip, false);
            Step();
            Button(Grip, true);
            Step();
            Require(Vector3.Distance(bow.BowVisual.position, gripHand.position) < .001f,
                "The first gripping hand at the stand must claim the bow.");
            Button(OtherGrip, true);
            Button(OtherTrigger, false);
            Step();
            Button(OtherTrigger, true);
            Step();
            Require(Vector3.Distance(bow.BowVisual.position, gripHand.position) < .001f &&
                !bow.PreviewArrow.gameObject.activeSelf, "The other grip cannot steal the bow, and its holder cannot draw the string.");
            Button(OtherGrip, false);
            Button(OtherTrigger, false);
            Button(Grip, true);
            Step();
        }

        public void Draw(float amount = .75f, Vector3 direction = default)
        {
            if (direction == Vector3.zero) direction = Vector3.forward;
            drawHand.position = bow.StringRestPoint.position;
            float initialDistance = Vector3.Distance(drawHand.position, gripHand.position);
            Button(Trigger, false);
            Step();
            Button(Trigger, true);
            Step();
            drawHand.position = gripHand.position - direction * (initialDistance + bow.FullPullDistance * amount);
            Button(Trigger, true);
            Step();
            if (!bow.Controller.IsTransitioning)
                Require(Mathf.Abs(bow.DrawAmount - amount) < .03f && bow.PreviewArrow.gameObject.activeSelf,
                    "The hand opposite the bow must draw the string with its trigger.");
        }

        public void CancelTracking() => Invoke("UpdateVRBow", true, true, leftHolds, !leftHolds, false);

        public void ReleaseArrow()
        {
            Button(Trigger, false);
            Step();
        }

        public void ReturnBow()
        {
            Button(Grip, false);
            Step();
            Require(Vector3.Distance(bow.BowVisual.position, stand) < .001f, "Releasing the owning grip must return the bow to the stand.");
        }

        public void Step() => Invoke("UpdateVRBow", true, true, true, true, false);

        void Button(string name, bool held)
        {
            var field = Field(name);
            object state = field.GetValue(bow);
            state.GetType().GetMethod("Read").Invoke(state, new object[] { held });
            field.SetValue(bow, state);
        }

        static FieldInfo Field(string name) => typeof(ArcheryBow).GetField(name, PrivateInstance);

        void Invoke(string name, params object[] arguments) =>
            typeof(ArcheryBow).GetMethod(name, PrivateInstance).Invoke(bow, arguments);

        public void Dispose()
        {
            Invoke("ResetInput");
            bow.LeftHand.SetPositionAndRotation(leftPosition, leftRotation);
            bow.RightHand.SetPositionAndRotation(rightPosition, rightRotation);
            bow.ShowTrajectoryInAllRounds = allRounds;
            Field("<IsUsingXR>k__BackingField").SetValue(bow, wasXR);
        }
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
