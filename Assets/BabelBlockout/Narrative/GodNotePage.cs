using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;

namespace BabelBlockout.Narrative
{
    // The elders' notes as one object the player receives, carries and offers:
    // NPC2 holds them out from its side, they settle in the player's left hand to be read
    // (raise the hand to bring them closer, hold left grip to enlarge), stay folded in that hand
    // while travelling, and fly to God when offered. One instance per scene, driven by DialoguePresenter.
    public sealed class GodNotePage : MonoBehaviour
    {
        enum State { Hidden, Reading, Carried, Offering }
        const float ReadWidth = .42f, ZoomWidth = .72f, CarryWidth = .12f, CanvasWidth = 1000f;
        const float HandOverSeconds = .7f, OfferSeconds = 1.2f;

        static GodNotePage instance;
        // Set once the notes are handed to God; cleared when a new game drops the notes.
        public static bool Offered { get; private set; }

        RawImage paper;
        TextMeshProUGUI caption;
        GameObject captionBar;
        State state;
        int page = -1, readFrame = -1;
        float moveTime, moveSeconds;
        Vector3 fromPosition, fromScale;
        Quaternion fromRotation;
        Transform offerTarget, leftHand, eye;
        Texture2D carryTexture;
        bool handedOver;

        public static GodNotePage Get(TMP_FontAsset font)
        {
            if (instance == null) instance = Create(font);
            return instance;
        }

        static GodNotePage Create(TMP_FontAsset font)
        {
            var root = new GameObject("Elders' notes", typeof(Canvas), typeof(GodNotePage));
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(CanvasWidth, 707);
            rect.localScale = Vector3.one * (ReadWidth / CanvasWidth);

            var reader = root.GetComponent<GodNotePage>();
            reader.paper = root.AddComponent<RawImage>();
            reader.paper.raycastTarget = false;
            var strip = new GameObject("Caption", typeof(RectTransform), typeof(Image));
            reader.captionBar = strip;
            var bar = (RectTransform)strip.transform;
            bar.SetParent(rect, false);
            bar.anchorMin = new Vector2(0, 0);
            bar.anchorMax = new Vector2(1, 0);
            bar.pivot = new Vector2(.5f, 1);
            bar.sizeDelta = new Vector2(0, 150);
            bar.anchoredPosition = Vector2.zero;
            var backing = strip.GetComponent<Image>();
            backing.color = new Color(.14f, .10f, .07f);
            backing.raycastTarget = false;
            var label = new GameObject("Page text", typeof(RectTransform), typeof(TextMeshProUGUI));
            reader.caption = label.GetComponent<TextMeshProUGUI>();
            var textRect = reader.caption.rectTransform;
            textRect.SetParent(bar, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(24, 6);
            textRect.offsetMax = new Vector2(-24, -6);
            reader.caption.font = font;
            reader.caption.fontSize = 30;
            reader.caption.enableAutoSizing = true;
            reader.caption.fontSizeMin = 18;
            reader.caption.fontSizeMax = 32;
            reader.caption.alignment = TextAlignmentOptions.Center;
            reader.caption.raycastTarget = false;
            root.SetActive(false);
            return reader;
        }

        // Called every frame by the presenter that is showing a notes page.
        public void Read(Transform speaker, int index, string line, Texture2D texture, bool fromSpeaker)
        {
            if (!FindRig()) return;
            readFrame = Time.frameCount;
            if (index == 0 && texture != null) carryTexture = texture;
            if (state != State.Reading)
            {
                if (!handedOver && fromSpeaker && speaker != null)
                {
                    // NPC2 holds the pages out from its side before they reach the hand.
                    var side = speaker.position + Vector3.up * 1.1f + Flat(eye.position - speaker.position) * .25f
                        + Vector3.Cross(Vector3.up, Flat(eye.position - speaker.position)) * -.35f;
                    transform.SetPositionAndRotation(side, Quaternion.LookRotation(Flat(side - eye.position)));
                    transform.localScale = Vector3.one * (CarryWidth / CanvasWidth);
                }
                handedOver = true;
                BeginMove(HandOverSeconds);
                gameObject.SetActive(true);
                state = State.Reading;
                page = -1;
            }
            if (page != index)
            {
                page = index;
                paper.texture = texture;
                caption.text = line + "\n" + (index + 1) + " / 2   |   TRIGGER: next page   ·   LEFT GRIP: enlarge";
            }
            captionBar.SetActive(true);
        }

        // Sends the notes from the hand to God; they vanish on arrival.
        public void Offer(Transform target)
        {
            if (!FindRig()) return;
            Offered = true;
            offerTarget = target;
            if (!gameObject.activeSelf) { PlaceCarried(); gameObject.SetActive(true); }
            captionBar.SetActive(false);
            state = State.Offering;
            BeginMove(OfferSeconds);
        }

        void BeginMove(float seconds)
        {
            fromPosition = transform.position;
            fromRotation = transform.rotation;
            fromScale = transform.localScale;
            moveTime = 0;
            moveSeconds = seconds;
        }

        void LateUpdate()
        {
            if (!TrialProgress.HasGodNotes) Offered = false;
            if (!FindRig()) { gameObject.SetActive(false); return; }
            if (state == State.Reading && readFrame < Time.frameCount)
            {
                // Reading ended (page turned past the last one, or the speaker went out of range): fold into the hand.
                state = State.Carried;
                captionBar.SetActive(false);
                if (carryTexture != null) paper.texture = carryTexture;
                BeginMove(.4f);
            }
            moveTime += Time.deltaTime;
            float blend = moveSeconds > 0 ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(moveTime / moveSeconds)) : 1;
            switch (state)
            {
                case State.Reading:
                    ReadingPose(out var p, out var r, out var w);
                    Blend(p, r, w, blend);
                    break;
                case State.Carried:
                    CarriedPose(out p, out r, out w);
                    Blend(p, r, w, blend);
                    break;
                case State.Offering:
                    var target = offerTarget != null ? offerTarget.position + Vector3.up * 1.4f : transform.position;
                    Blend(target, Quaternion.LookRotation(Flat(target - eye.position)), .02f, blend);
                    if (blend >= 1) { state = State.Hidden; gameObject.SetActive(false); }
                    break;
            }
        }

        // Shared by every presenter each frame: show the folded notes while the player carries them.
        public static void KeepCarried(TMP_FontAsset font)
        {
            if (!TrialProgress.HasGodNotes || Offered || TrialProgress.WorldReunited) return;
            var notes = Get(font);
            if (notes.state != State.Hidden || !notes.FindRig()) return;
            notes.PlaceCarried();
            notes.state = State.Carried;
            notes.captionBar.SetActive(false);
            notes.gameObject.SetActive(true);
        }

        void PlaceCarried()
        {
            if (carryTexture == null)
            {
                var book = Resources.Load<ScriptDialogueBook>("ScriptDialogueBook");
                if (book != null) carryTexture = book.diary;
            }
            if (paper.texture == null && carryTexture != null) paper.texture = carryTexture;
            CarriedPose(out var p, out var r, out var w);
            transform.SetPositionAndRotation(p, r);
            transform.localScale = Vector3.one * (w / CanvasWidth);
            BeginMove(0);
        }

        void ReadingPose(out Vector3 position, out Quaternion rotation, out float width)
        {
            bool zoom = NarrativePlayerInput.LeftGripHeld;
            // Above the left hand and tilted to the eye, so raising the hand brings the page closer.
            position = leftHand.position + Vector3.up * .12f + Flat(eye.position - leftHand.position) * -.06f;
            if (zoom) position = Vector3.Lerp(position, eye.position + eye.forward * .45f, .5f);
            rotation = Quaternion.LookRotation(position - eye.position, Vector3.up);
            width = zoom ? ZoomWidth : ReadWidth;
        }

        void CarriedPose(out Vector3 position, out Quaternion rotation, out float width)
        {
            position = leftHand.position + leftHand.up * .03f;
            rotation = leftHand.rotation * Quaternion.Euler(70, 0, 0);
            width = CarryWidth;
        }

        void Blend(Vector3 position, Quaternion rotation, float width, float t)
        {
            transform.SetPositionAndRotation(Vector3.Lerp(fromPosition, position, t), Quaternion.Slerp(fromRotation, rotation, t));
            transform.localScale = Vector3.Lerp(fromScale, Vector3.one * (width / CanvasWidth), t);
            if (t >= 1) { fromPosition = position; fromRotation = rotation; fromScale = transform.localScale; }
        }

        bool FindRig()
        {
            if (eye != null && leftHand != null && leftHand.gameObject.activeInHierarchy) return true;
            var origin = FindAnyObjectByType<XROrigin>();
            if (origin == null || origin.Camera == null) return false;
            eye = origin.Camera.transform;
            leftHand = null;
            foreach (var t in origin.GetComponentsInChildren<Transform>())
                if (t.name == "Left Controller") { leftHand = t; break; }
            if (leftHand == null)
            {
                // No tracked controller: keep a stand-in low on the left of the view.
                var stand = new GameObject("Notes left-hand stand-in").transform;
                stand.SetParent(eye, false);
                stand.localPosition = new Vector3(-.18f, -.28f, .38f);
                leftHand = stand;
            }
            return true;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > .0001f ? v.normalized : Vector3.forward; }

        void OnDestroy() { if (instance == this) instance = null; }
    }
}
