using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

public static class VRControlsUIBuilder
{
    const string AssetDirectory = "Assets/BabelBlockout/UI/";
    const string FontAssetPath = "Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular SDF.asset";
    const string PaperPath = AssetDirectory + "Guide Notebook Paper.png";
    const string ControllerPath = AssetDirectory + "Quest Touch Plus Paper.png";

    static readonly Color Ink = new Color32(39, 49, 37, 255);
    static readonly Color Ochre = new Color32(98, 42, 21, 255);
    static readonly Color ButtonInk = new Color32(251, 237, 206, 255);

    public readonly struct ControllerAnchors
    {
        public readonly Vector2 Stick;
        public readonly Vector2 Primary;
        public readonly Vector2 Grip;

        public ControllerAnchors(Vector2 stick, Vector2 primary, Vector2 grip)
        {
            Stick = stick;
            Primary = primary;
            Grip = grip;
        }
    }

    public static RectTransform PrepareBoard(Transform parent, string name, Vector3 worldPosition,
        Quaternion worldRotation, float widthMeters, Vector2 size)
    {
        RequireAsset<TMP_FontAsset>(FontAssetPath);
        RequireAsset<Texture2D>(ControllerPath);
        var paper = RequireAsset<Texture2D>(PaperPath);

        var previous = parent.Find(name);
        var board = previous as RectTransform;
        if (previous == null)
        {
            var canvas = new GameObject(name, typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            board = (RectTransform)canvas.transform;
            board.SetParent(parent, false);
        }
        else if (board == null || board.GetComponent<Canvas>()?.renderMode != RenderMode.WorldSpace)
        {
            throw new InvalidOperationException($"'{name}' must be a World Space canvas.");
        }

        // Preserve the scene's Canvas while replacing the guide's artwork and text.
        for (int i = board.childCount - 1; i >= 0; --i)
            UnityEngine.Object.DestroyImmediate(board.GetChild(i).gameObject);

        board.SetPositionAndRotation(worldPosition, worldRotation);
        board.localScale = Vector3.one * (widthMeters / size.x);
        board.sizeDelta = size;
        var backing = Child<UnityEngine.UI.RawImage>(board, "Notebook Paper", new Rect(Vector2.zero, size));
        backing.texture = paper;
        backing.raycastTarget = false;
        return board;
    }

    public static ControllerAnchors DrawController(RectTransform parent, string name, Rect rect, bool right)
    {
        string hand = right ? "Right" : "Left";
        var drawing = Child<UnityEngine.UI.RawImage>(parent, name, rect);
        drawing.texture = RequireAsset<Texture2D>(ControllerPath);
        drawing.uvRect = right ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 0f, -1f, 1f);
        drawing.raycastTarget = false;

        Vector2 Project(float x, float y) => new Vector2(
            rect.x + rect.width * (right ? x : 1f - x),
            rect.y + rect.height * y);

        void Button(string legend, float x, float y)
        {
            Vector2 center = Project(x, y);
            float buttonSize = rect.width * .11f;
            var labelRect = new Rect(center.x - buttonSize / 2f, center.y - buttonSize / 2f, buttonSize, buttonSize);
            Text(parent, $"{hand} {legend} Button", labelRect, legend, buttonSize * .64f,
                alignment: TextAlignmentOptions.Center).color = ButtonInk;
        }

        const float primaryX = .524f;
        const float primaryY = .260f;
        Button(right ? "A" : "X", primaryX, primaryY);
        Button(right ? "B" : "Y", .352f, .196f);
        return new ControllerAnchors(Project(.502f, .117f), Project(primaryX, primaryY), Project(.563f, .558f));
    }

    public static TextMeshProUGUI Text(RectTransform parent, string name, Rect rect, string text, float size,
        bool highlight = false, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var font = RequireAsset<TMP_FontAsset>(FontAssetPath);
        var missing = text.Where(ch => !char.IsWhiteSpace(ch) && !font.HasCharacter((int)ch))
            .Distinct().ToArray();
        if (missing.Length > 0)
            throw new InvalidOperationException($"Inter-Regular SDF is missing: {new string(missing)}");

        var label = Child<TextMeshProUGUI>(parent, name, rect);
        label.font = font;
        label.fontSharedMaterial = font.material;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = highlight ? FontStyles.Bold : FontStyles.Normal;
        label.color = highlight ? Ochre : Ink;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.richText = false;
        label.raycastTarget = false;
        return label;
    }

    public static void Line(RectTransform parent, params Vector2[] points)
    {
        const float thickness = 3f;
        for (int i = 1; i < points.Length; ++i)
        {
            Vector2 start = points[i - 1];
            Vector2 direction = points[i] - start;
            var segment = Fill(parent, "Callout Line",
                new Rect(start.x, start.y - thickness / 2f, direction.magnitude, thickness), Ochre);
            segment.pivot = new Vector2(0f, .5f);
            segment.anchoredPosition = new Vector2(start.x, -start.y);
            segment.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
    }

    public static void Dot(RectTransform parent, Vector2 point)
    {
        const float size = 7f;
        var dot = Fill(parent, "Callout Marker", new Rect(point.x, point.y, size, size), Ochre);
        dot.pivot = new Vector2(.5f, .5f);
        dot.anchoredPosition = new Vector2(point.x, -point.y);
        dot.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    static T RequireAsset<T>(string path) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
            throw new InvalidOperationException($"Guide asset missing: {path}");
        return asset;
    }

    static RectTransform Fill(RectTransform parent, string name, Rect bounds, Color color)
    {
        var image = Child<UnityEngine.UI.Image>(parent, name, bounds);
        image.color = color;
        image.raycastTarget = false;
        return image.rectTransform;
    }

    static T Child<T>(RectTransform parent, string name, Rect bounds) where T : Component
    {
        var child = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
        rect.sizeDelta = bounds.size;
        return child.AddComponent<T>();
    }
}
