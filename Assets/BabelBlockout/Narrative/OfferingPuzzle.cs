using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
namespace BabelBlockout.Narrative
{
    /// A3 Map2 offering puzzle: place four table items into the matching symbol stands.
    /// Each correct offering makes one more riddle line fully readable; all four unseal the A3 fragment.
    public sealed class OfferingPuzzle : MonoBehaviour
    {
        [Serializable] public struct Slot
        {
            public string label;
            public XRSocketInteractor socket;
            public XRGrabInteractable item;
            public Renderer[] glow;
        }
        public Slot[] slots;
        [TextArea] public string[] riddles;
        public TMP_Text riddleText;
        public Material idle, lit, wrong;
        public AudioSource correctSound, wrongSound;
        public FragmentPickup reward;
        public LineRenderer[] beams;
        public float hintAfter = 20f, fallReturnDelay = 3f;

        public int Solved { get; private set; }
        public int Mistakes { get; private set; }
        public bool IsComplete => Solved == slots.Length;
        public bool IsSlotSolved(int i) => done != null && done[i];
        public int HintSlot { get; private set; } = -1;

        bool[] done;
        Pose[] home;
        float[] lowSince;
        float lastProgress, wrongUntil;
        int wrongSlot = -1;
        XRInteractionManager manager;

        void Awake()
        {
            done = new bool[slots.Length];
            home = new Pose[slots.Length];
            lowSince = new float[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                var t = slots[i].item.transform;
                home[i] = new Pose(t.position, t.rotation);
                lowSince[i] = -1;
            }
        }

        void OnEnable()
        {
            foreach (var s in slots) s.socket.selectEntered.AddListener(OnPlaced);
        }
        void OnDisable()
        {
            foreach (var s in slots) if (s.socket != null) s.socket.selectEntered.RemoveListener(OnPlaced);
        }

        void Start()
        {
            manager = slots[0].socket.interactionManager;
            if (TrialProgress.HasA3Fragment)
                for (int i = 0; i < slots.Length; i++) Lock(i, slots[i].item);
            lastProgress = Time.time;
            Refresh();
        }

        int IndexOfItem(IXRSelectInteractable interactable)
        {
            for (int i = 0; i < slots.Length; i++)
                if ((IXRSelectInteractable)slots[i].item == interactable) return i;
            return -1;
        }

        void OnPlaced(SelectEnterEventArgs args)
        {
            if (!Application.isPlaying) return;
            var socket = args.interactorObject as XRSocketInteractor;
            int slot = Array.FindIndex(slots, s => s.socket == socket);
            int item = IndexOfItem(args.interactableObject);
            if (slot < 0 || done[slot]) return;
            if (item == slot)
            {
                Lock(slot, slots[item].item);
                Solved++;
                lastProgress = Time.time;
                if (correctSound != null) correctSound.Play();
                Refresh();
                return;
            }
            Mistakes++;
            wrongSlot = slot;
            wrongUntil = Time.time + 1.1f;
            if (wrongSound != null) wrongSound.Play();
            var interactable = args.interactableObject;
            // Defer: releasing inside the select-enter callback confuses the manager.
            StartCoroutine(SendHome(socket, interactable, item));
            Refresh();
        }

        System.Collections.IEnumerator SendHome(XRSocketInteractor socket, IXRSelectInteractable interactable, int item)
        {
            yield return null;
            if (manager != null && socket.hasSelection) manager.SelectExit(socket, interactable);
            if (item >= 0) ReturnHome(item);
        }

        void Lock(int i, XRGrabInteractable item)
        {
            done[i] = true;
            var socket = slots[i].socket;
            if (manager == null) manager = socket.interactionManager;
            if (manager != null && item.isSelected) manager.CancelInteractableSelection((IXRSelectInteractable)item);
            var attach = socket.attachTransform != null ? socket.attachTransform : socket.transform;
            item.enabled = false;
            var body = item.GetComponent<Rigidbody>();
            if (body != null) { body.isKinematic = true; body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
            item.transform.SetPositionAndRotation(attach.position, attach.rotation);
            socket.socketActive = false;
        }

        void ReturnHome(int i)
        {
            var item = slots[i].item;
            if (item.isSelected) return;
            var body = item.GetComponent<Rigidbody>();
            if (body != null) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
            item.transform.SetPositionAndRotation(home[i].position, home[i].rotation);
            if (body != null) { body.position = home[i].position; body.rotation = home[i].rotation; }
            lowSince[i] = -1;
        }

        public string RenderRiddles()
        {
            var story = NarrativeStory.Load();
            var lines = new string[riddles.Length];
            for (int i = 0; i < riddles.Length; i++)
                lines[i] = i <= Solved ? riddles[i].ToUpperInvariant() : story.Render(riddles[i]);
            return string.Join("\n", lines);
        }

        void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var m = done[i] ? lit : (i == wrongSlot && Time.time < wrongUntil) ? wrong : idle;
                foreach (var r in slots[i].glow) if (r != null && m != null) r.sharedMaterial = m;
            }
            if (beams != null) foreach (var b in beams) if (b != null) b.enabled = IsComplete;
            if (riddleText != null)
                riddleText.text = IsComplete ? "THE OFFERINGS ARE ACCEPTED\n" + RenderRiddles() : RenderRiddles();
            if (reward != null) reward.SendMessage("Refresh", SendMessageOptions.DontRequireReceiver);
        }

        void Update()
        {
            if (wrongSlot >= 0 && Time.time >= wrongUntil) { wrongSlot = -1; Refresh(); }
            if (PortalSceneTransition.IsActive || Time.timeScale <= 0) { lastProgress += Time.deltaTime; return; }

            for (int i = 0; i < slots.Length; i++)
            {
                if (done[i]) continue;
                var item = slots[i].item;
                bool fallen = !item.isSelected && item.transform.position.y < home[i].position.y - .35f;
                if (!fallen) { lowSince[i] = -1; continue; }
                if (lowSince[i] < 0) lowSince[i] = Time.time;
                else if (Time.time - lowSince[i] >= fallReturnDelay) ReturnHome(i);
            }

            HintSlot = -1;
            if (!IsComplete && Time.time - lastProgress >= hintAfter)
            {
                HintSlot = Array.IndexOf(done, false);
                bool on = Mathf.Repeat(Time.time, 1f) < .5f;
                foreach (var r in slots[HintSlot].glow) if (r != null) r.sharedMaterial = on ? lit : idle;
            }
        }
    }
}
