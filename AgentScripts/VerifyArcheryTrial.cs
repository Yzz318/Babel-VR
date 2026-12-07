using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ArcheryTrial;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class VerifyArcheryTrial
{
    const string SceneName = "04_Archery_Trial";
    const int MaximumActiveArrows = 24;
    const float ShotSpeed = 20f;

    public static async Task<object> Main()
    {
        var steps = new List<object>();
        int firstFrame = Time.frameCount;
        ArcheryTrialController trial = null;
        try
        {
            trial = FindTrial();
            var targets = trial.targets;
            Require(targets != null && targets.Length == 3, "The trial must have three targets.");
            foreach (var target in targets)
            {
                Require(target != null && Array.Exists(target.GetComponentsInChildren<Collider>(),
                    collider => collider.enabled && !collider.isTrigger), "Each target needs a solid collider.");
            }
            Require(trial.shootingOrigin != null && trial.door != null && trial.reward != null,
                "The shooting origin, door, and reward must be assigned.");
            Require(trial.doorOpenOffset.sqrMagnitude > .04f, "The door needs a visible opening offset.");

            trial.RestartTrial();
            var closedDoor = trial.door.localPosition;
            var openDoor = closedDoor + trial.doorOpenOffset;
            await WaitFor(() => CountArrows() == 0, 2, "initial arrow cleanup");
            RequireReset(trial, closedDoor);

            var origin = trial.shootingOrigin.position;
            var floorPoint = Vector3.Lerp(origin, Face(targets[0]).position, .58f);
            floorPoint.y = -.25f;
            await ShootAndSettle(trial, origin, floorPoint);
            RequireStats(trial, shots: 1, hits: 0, bullseyes: 0, progress: 0);
            steps.Add(new { check = "A miss hits the environment", state = State(trial) });

            await ShootAndSettle(trial, origin, AimAt(targets[1], -.065f, 0f));
            RequireStats(trial, shots: 2, hits: 1, bullseyes: 1, progress: 0);
            RequireLocked(trial, closedDoor);
            steps.Add(new { check = "An out-of-order bullseye counts as a hit", state = State(trial) });

            await ShootAndSettle(trial, origin, AimAt(targets[0], .30f, 0f));
            RequireStats(trial, shots: 3, hits: 2, bullseyes: 1, progress: 1);
            steps.Add(new { check = "A ring hit advances the sequence", state = State(trial) });
            await ShootAndSettle(trial, origin, AimAt(targets[0], 0f, .06f));
            RequireStats(trial, shots: 4, hits: 3, bullseyes: 2, progress: 1);
            RequireLocked(trial, closedDoor);
            steps.Add(new { check = "A duplicate bullseye leaves progress at one", state = State(trial) });

            await ShootAndSettle(trial, origin, AimAt(targets[1], .065f, 0f));
            RequireStats(trial, shots: 5, hits: 4, bullseyes: 3, progress: 2);
            RequireLocked(trial, closedDoor);
            await ShootAndSettle(trial, origin, AimAt(targets[2], 0f, .04f));
            RequireStats(trial, shots: 6, hits: 5, bullseyes: 4, progress: 3);
            await WaitFor(() => trial.IsComplete && trial.reward.activeInHierarchy &&
                Vector3.Distance(trial.door.localPosition, openDoor) < .02f, 4, "door opening and reward");
            Require(Mathf.Abs(trial.Accuracy - 5f / 6f) < .001f, "Six shots and five hits yield 83.3% accuracy.");
            steps.Add(new { check = "Three ordered targets open the door and reveal the reward", state = State(trial) });

            trial.RestartTrial();
            await WaitFor(() => CountArrows() == 0, 2, "completed trial arrow cleanup");
            RequireReset(trial, closedDoor);

            const float slowShotSpeed = 11f;
            var retryAim = AimAt(targets[0], 0f, .04f);
            var airborne = Launch(trial, origin, retryAim, slowShotSpeed);
            var launchPosition = airborne.transform.position;
            await WaitFor(() => airborne != null && airborne.IsInFlight &&
                Vector3.Distance(airborne.transform.position, launchPosition) > .05f, 2, "in-flight retry setup");
            trial.RestartTrial();
            await WaitFor(() => airborne == null && CountArrows() == 0, 2, "in-flight arrow removed on retry");
            float impactDeadline = Time.fixedTime + .8f;
            await WaitFor(() => Time.fixedTime >= impactDeadline, 3, "old arrow flight window");
            RequireReset(trial, closedDoor);
            steps.Add(new { check = "Retry cancels a flying arrow and resets the door and statistics", state = State(trial) });

            await ShootAndSettle(trial, origin, retryAim, slowShotSpeed);
            RequireStats(trial, shots: 1, hits: 1, bullseyes: 1, progress: 1);
            steps.Add(new { check = "The same shot scores in the new attempt", state = State(trial) });

            trial.RestartTrial();
            await WaitFor(() => CountArrows() == 0, 2, "pre-volley arrow cleanup");
            const int volleySize = MaximumActiveArrows * 2;
            for (int i = 0; i < volleySize; i++)
                trial.LaunchArrow(origin, Vector3.up, ShotSpeed);
            int volleyFrame = Time.frameCount;
            await WaitFor(() => Time.frameCount > volleyFrame, 2, "volley updates");
            int activeArrows = CountArrows();
            Require(activeArrows == MaximumActiveArrows,
                $"A {volleySize}-shot volley should retain {MaximumActiveArrows} arrows. Found {activeArrows}.");
            steps.Add(new { check = "Active arrow cap", attemptedShots = volleySize, activeArrows });

            trial.RestartTrial();
            await WaitFor(() => CountArrows() == 0, 2, "final arrow cleanup");
            RequireReset(trial, closedDoor);
            steps.Add(new { check = "Trial clean after verification", state = State(trial) });

            var report = new
            {
                passed = true,
                scene = SceneManager.GetActiveScene().path,
                source = "Editor Play Mode with simulated projectile collisions",
                framesAdvanced = Time.frameCount - firstFrame,
                questHardwareTested = false,
                steps
            };
            WriteReport(report);
            return report;
        }
        catch (Exception exception)
        {
            var report = new
            {
                passed = false,
                scene = SceneManager.GetActiveScene().path,
                error = exception.Message,
                framesAdvanced = Time.frameCount - firstFrame,
                state = trial == null ? null : State(trial),
                steps
            };
            WriteReport(report);
            if (trial != null)
                trial.RestartTrial();
            throw;
        }
    }

    public static async Task<object> VerifyDesktop()
    {
        const string reportName = "DesktopVerification.json";
        int firstFrame = Time.frameCount;
        ArcheryTrialController trial = null;
        ArcheryBow bow = null;
        EditorWindow gameView = null;
        var previousWindow = EditorWindow.focusedWindow;
        var previousMouse = Mouse.current;
        var previousKeyboard = Keyboard.current;
        Mouse mouse = null;
        Keyboard keyboard = null;
        Action selectTestDevices = null;
        try
        {
            trial = FindTrial();
            bow = Object.FindAnyObjectByType<ArcheryBow>();
            Require(bow != null && bow.PlayerCamera != null, "The desktop bow needs a player camera.");
            var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView") ??
                Type.GetType("UnityEditor.GameView,UnityEditor");
            Require(gameViewType != null, "The Unity Game View type was not found.");
            gameView = EditorWindow.GetWindow(gameViewType);
            gameView.Focus();
            await WaitFor(() => EditorWindow.focusedWindow == gameView && Application.isFocused,
                3, "Game View focus");
            await WaitFor(() => !bow.IsUsingXR && bow.IsInShootingZone, 3, "desktop player in the shooting zone");

            var aim = bow.PlayerCamera.WorldToScreenPoint(AimAt(trial.targets[0], 0f, .08f));
            Require(aim.z > 0f && bow.PlayerCamera.pixelRect.Contains(aim),
                "The first target must be visible from the desktop start.");
            var mouseAtTarget = new MouseState { position = aim };

            mouse = InputSystem.AddDevice<Mouse>();
            keyboard = InputSystem.AddDevice<Keyboard>();
            // Native input can make a real device current again before the bow reads the controls.
            selectTestDevices = () =>
            {
                mouse.MakeCurrent();
                keyboard.MakeCurrent();
            };
            selectTestDevices();
            InputSystem.onAfterUpdate += selectTestDevices;

            trial.RestartTrial();
            var closedDoor = trial.door.localPosition;
            InputSystem.QueueStateEvent(mouse, mouseAtTarget);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            int neutralFrame = Time.frameCount;
            await WaitFor(() => Time.frameCount >= neutralFrame + 2 && CountArrows() == 0, 2, "neutral desktop input");

            InputSystem.QueueStateEvent(mouse, mouseAtTarget.WithButton(MouseButton.Left));
            await WaitFor(() => Mouse.current == mouse && mouse.leftButton.isPressed, 2, "test mouse press");
            await WaitFor(() => bow.DrawAmount >= .9f, 3, "left mouse hold draws the bow");
            Require(trial.ShotsFired == 0, "Holding the bow must not launch an arrow.");
            float chargedAmount = bow.DrawAmount;
            InputSystem.QueueStateEvent(mouse, mouseAtTarget);
            await WaitFor(() => trial.ShotsFired == 1, 2, "left mouse release fires an arrow");
            await WaitFor(() => trial.TargetHits == 1, 2, "desktop arrow hits the first target");
            Require(trial.CompletedTargets == 1 && bow.DrawAmount == 0f, "The desktop shot advances the first target.");
            var shotState = State(trial);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            await WaitFor(() => trial.ShotsFired == 0 && CountArrows() == 0, 2, "R resets the trial");
            RequireReset(trial, closedDoor);
            var report = new
            {
                passed = true,
                scene = SceneManager.GetActiveScene().path,
                source = "Editor Play Mode Game View with synthetic mouse and keyboard input",
                framesAdvanced = Time.frameCount - firstFrame,
                chargedAmount,
                shot = shotState,
                reset = State(trial),
                questHardwareTested = false
            };
            WriteReport(report, reportName);
            return report;
        }
        catch (Exception exception)
        {
            var report = new
            {
                passed = false,
                scene = SceneManager.GetActiveScene().path,
                error = exception.Message,
                framesAdvanced = Time.frameCount - firstFrame,
                applicationFocused = Application.isFocused,
                focusedWindow = EditorWindow.focusedWindow == null ? null : EditorWindow.focusedWindow.GetType().Name,
                testMouseCurrent = mouse != null && Mouse.current == mouse,
                testMousePressed = mouse != null && mouse.leftButton.isPressed,
                testMousePosition = mouse == null ? null : mouse.position.ReadValue().ToString("F2"),
                drawAmount = bow == null ? (float?)null : bow.DrawAmount,
                state = trial == null ? null : State(trial)
            };
            WriteReport(report, reportName);
            throw;
        }
        finally
        {
            if (selectTestDevices != null)
                InputSystem.onAfterUpdate -= selectTestDevices;
            if (mouse != null && mouse.added)
                InputSystem.RemoveDevice(mouse);
            if (keyboard != null && keyboard.added)
                InputSystem.RemoveDevice(keyboard);
            if (previousMouse != null && previousMouse.added)
                previousMouse.MakeCurrent();
            if (previousKeyboard != null && previousKeyboard.added)
                previousKeyboard.MakeCurrent();
            if (trial != null)
                trial.RestartTrial();
            if (previousWindow != null && previousWindow != gameView)
                previousWindow.Focus();
        }
    }

    static ArcheryTrialController FindTrial()
    {
        Require(Application.isPlaying && SceneManager.GetActiveScene().name == SceneName,
            $"Start Play Mode in {SceneName}.");
        var trial = Object.FindAnyObjectByType<ArcheryTrialController>();
        Require(trial != null, "No active archery trial controller was found.");
        return trial;
    }

    static Transform Face(ArcheryTarget target)
    {
        return target.face != null ? target.face : target.transform;
    }

    static Vector3 AimAt(ArcheryTarget target, float x, float y)
    {
        return Face(target).TransformPoint(new Vector3(x, y, 0f));
    }

    static ArcheryArrow Launch(ArcheryTrialController trial, Vector3 origin, Vector3 point, float speed)
    {
        // Solve the constant-gravity trajectory for the shorter of the two possible flight times.
        var displacement = point - origin;
        var gravity = Physics.gravity;
        float speedTerm = speed * speed + Vector3.Dot(displacement, gravity);
        float discriminant = speedTerm * speedTerm - gravity.sqrMagnitude * displacement.sqrMagnitude;
        Require(discriminant >= 0f && speedTerm > 0f, $"A shot at {point} is out of range.");
        float timeSquared = 2f * displacement.sqrMagnitude / (speedTerm + Mathf.Sqrt(discriminant));
        var direction = (displacement - .5f * gravity * timeSquared).normalized;
        var arrow = trial.LaunchArrow(origin, direction, speed);
        Require(arrow != null && arrow.IsInFlight, "A valid shot should launch an active arrow.");
        return arrow;
    }

    static async Task ShootAndSettle(ArcheryTrialController trial, Vector3 origin, Vector3 point, float speed = ShotSpeed)
    {
        var arrow = Launch(trial, origin, point, speed);
        await WaitFor(() => arrow != null && !arrow.IsInFlight, 3, $"arrow impact when aiming at {point.ToString("F3")}");
    }

    static int CountArrows()
    {
        return Object.FindObjectsByType<ArcheryArrow>().Length;
    }

    static void RequireReset(ArcheryTrialController trial, Vector3 closedDoor)
    {
        RequireStats(trial, shots: 0, hits: 0, bullseyes: 0, progress: 0);
        Require(trial.Accuracy == 0f, "Reset accuracy must be zero.");
        RequireLocked(trial, closedDoor);
    }

    static void RequireLocked(ArcheryTrialController trial, Vector3 closedDoor)
    {
        Require(!trial.IsComplete && !trial.reward.activeInHierarchy &&
            Vector3.Distance(trial.door.localPosition, closedDoor) < .01f, "Door and reward should be locked.");
    }

    static void RequireStats(ArcheryTrialController trial, int shots, int hits, int bullseyes, int progress)
    {
        Require(trial.ShotsFired == shots && trial.TargetHits == hits &&
            trial.Bullseyes == bullseyes && trial.CompletedTargets == progress,
            $"Expected shots/hits/bullseyes/progress {shots}/{hits}/{bullseyes}/{progress}, " +
            $"got {trial.ShotsFired}/{trial.TargetHits}/{trial.Bullseyes}/{trial.CompletedTargets}.");
    }

    static object State(ArcheryTrialController trial)
    {
        return new
        {
            trial.ShotsFired,
            trial.TargetHits,
            trial.Bullseyes,
            trial.CompletedTargets,
            trial.Accuracy,
            trial.IsComplete,
            rewardVisible = trial.reward != null && trial.reward.activeInHierarchy,
            doorPosition = trial.door == null ? null : trial.door.localPosition.ToString("F3"),
            activeArrows = CountArrows()
        };
    }

    static async Task WaitFor(Func<bool> condition, float timeoutSeconds, string check)
    {
        int firstFrame = Time.frameCount;
        float deadline = Time.realtimeSinceStartup + timeoutSeconds;
        var wallClock = System.Diagnostics.Stopwatch.StartNew();
        while (!condition() && Time.realtimeSinceStartup < deadline && wallClock.Elapsed.TotalSeconds < timeoutSeconds + 2)
            await Task.Delay(15);
        Require(condition(), $"Timed out waiting for {check} after {Time.frameCount - firstFrame} frames.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    static void WriteReport(object report, string fileName = "Verification.json")
    {
        string directory = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Design", "Babel_Blockout", "ArcheryTrial");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, fileName), JsonConvert.SerializeObject(report, Formatting.Indented));
    }
}
