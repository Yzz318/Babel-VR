using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BabelBlockout.Narrative
{
    // A metre-wide world-space sheet. Its pose stays fixed while the player leans in to read.
    public sealed class GodNotePage : MonoBehaviour
    {
        RawImage paper;
        TextMeshProUGUI caption;
        int page = -1;

        public static GodNotePage Create(TMP_FontAsset font)
        {
            var root = new GameObject("Elders' notes", typeof(Canvas), typeof(GodNotePage));
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(1000, 707);
            rect.localScale = Vector3.one * .001f;

            var reader = root.GetComponent<GodNotePage>();
            reader.paper = root.AddComponent<RawImage>();
            reader.paper.raycastTarget = false;
            var strip = new GameObject("Caption", typeof(RectTransform), typeof(Image));
            var bar = (RectTransform)strip.transform;
            bar.SetParent(rect, false);
            bar.anchorMin = new Vector2(0, 0);
            bar.anchorMax = new Vector2(1, 0);
            bar.pivot = new Vector2(.5f, 1);
            bar.sizeDelta = new Vector2(0, 142);
            bar.anchoredPosition = Vector2.zero;
            var backing = strip.GetComponent<Image>();
            backing.color = new Color(.14f,.10f,.07f);
            backing.raycastTarget = false;
            var label = new GameObject("Page text", typeof(RectTransform), typeof(TextMeshProUGUI));
            reader.caption = label.GetComponent<TextMeshProUGUI>();
            var textRect = reader.caption.rectTransform;
            textRect.SetParent(bar, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(18, 5);
            textRect.offsetMax = new Vector2(-18, -5);
            reader.caption.font = font;
            reader.caption.fontSize = 30;
            reader.caption.alignment = TextAlignmentOptions.Center;
            reader.caption.raycastTarget = false;
            root.SetActive(false);
            return reader;
        }

        public void Show(Transform viewer, Transform speaker, int index, string line, Texture2D texture)
        {
            if (!gameObject.activeSelf)
            {
                var direction = Vector3.ProjectOnPlane(speaker.position - viewer.position, Vector3.up);
                if (direction.sqrMagnitude < .001f) direction = viewer.forward;
                direction.Normalize();
                transform.SetPositionAndRotation(viewer.position + direction * 1.05f,
                    Quaternion.LookRotation(direction, Vector3.up));
                gameObject.SetActive(true);
                page = -1;
            }
            if (page == index) return;
            page = index;
            paper.texture = texture;
            caption.text = line + "\n" + (index + 1) + " / 2    |    TRIGGER TO CONTINUE";
        }
    }
}
