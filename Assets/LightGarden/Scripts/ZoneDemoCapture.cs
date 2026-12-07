using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LightGarden
{
    public sealed class ZoneDemoCapture : MonoBehaviour
    {
        public ZoneVisitor visitor;
        public LightZone zone;
        public Camera recordingCamera;
        public bool IsRecording { get; private set; }
        public int CapturedFrames { get; private set; }
        public string OutputDirectory { get; private set; }
        int previousCaptureRate;
        RenderTexture target;
        Texture2D pixels;
        RenderTexture previousTarget;
        float previousAspect;
        Camera activeCamera;
        bool xrDemo;
        readonly StringBuilder frameStates = new StringBuilder();

        public void StartRecording(string directory)
        {
            if (IsRecording) return;
            StartCoroutine(Record(directory));
        }

        IEnumerator Record(string directory)
        {
            var preview = GetComponent<QuestPreviewMode>();
            xrDemo = preview != null && preview.SimulationActive;
            activeCamera = xrDemo ? preview.xrOrigin.Camera : recordingCamera;
            OutputDirectory = directory;
            Directory.CreateDirectory(directory);
            IsRecording = true;
            CapturedFrames = 0;
            previousCaptureRate = Time.captureFramerate;
            Time.captureFramerate = 24;
            previousTarget = activeCamera.targetTexture;
            previousAspect = activeCamera.aspect;
            target = new RenderTexture(1280, 720, 24);
            pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            activeCamera.aspect = 1280f / 720;
            frameStates.Clear();
            frameStates.AppendLine("frame,time,occupied,eyeZ");
            if (!xrDemo) visitor.BeginDemo();
            for (int i = 0; i < 384; i++)
            {
                if (xrDemo && Keyboard.current != null)
                {
                    bool forwards = i >= 48 && i < 156 && activeCamera.transform.position.z < 12.6f;
                    bool backwards = i >= 228 && i < 336 && activeCamera.transform.position.z > 8.4f;
                    var state = forwards ? new KeyboardState(Key.W) : backwards ? new KeyboardState(Key.S) : new KeyboardState();
                    InputSystem.QueueStateEvent(Keyboard.current, state);
                }
                yield return new WaitForEndOfFrame();
                var previous = RenderTexture.active;
                activeCamera.targetTexture = target;
                activeCamera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(directory, $"frame_{i:D4}.png"), pixels.EncodeToPNG());
                activeCamera.targetTexture = previousTarget;
                RenderTexture.active = previous;
                frameStates.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{0},{1:F3},{2},{3:F3}", i, i / 24f, zone.IsOccupied ? 1 : 0, activeCamera.transform.position.z));
                CapturedFrames++;
            }
            File.WriteAllText(Path.Combine(directory, "frame-states.csv"), frameStates.ToString());
            File.WriteAllText(Path.Combine(directory, "verification.txt"),
                $"Frames: {CapturedFrames}\nFPS: 24\nEntry count: {zone.EntryCount}\nExit count: {zone.ExitCount}\nFinal occupied: {zone.IsOccupied}\n" + string.Join("\n", zone.transitions));
            Cleanup();
            Debug.Log("[LightGarden] Recording complete: " + directory);
        }

        void Cleanup()
        {
            if (!IsRecording) return;
            Time.captureFramerate = previousCaptureRate;
            if (xrDemo && Keyboard.current != null) InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            activeCamera.targetTexture = previousTarget;
            activeCamera.aspect = previousAspect;
            if (target != null) { target.Release(); Destroy(target); }
            if (pixels != null) Destroy(pixels);
            IsRecording = false;
        }

        void OnDisable() { StopAllCoroutines(); Cleanup(); }
    }
}
