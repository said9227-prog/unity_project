using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TankCommander
{
    /// <summary>Code-driven uGUI helpers (canvases, safe area, buttons, sliders, labels).</summary>
    public static class UIFactory
    {
        public static readonly Color Panel = new Color(0.07f, 0.09f, 0.07f, 0.88f);
        public static readonly Color Olive = new Color(0.30f, 0.38f, 0.20f, 1f);
        public static readonly Color Sand = new Color(0.90f, 0.82f, 0.60f, 1f);
        public static readonly Color Danger = new Color(0.75f, 0.2f, 0.15f, 1f);

        static Font font;
        static Sprite circle;

        public static Font DefaultFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int s = 96;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                float r = s * 0.5f;
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float dx = x + 0.5f - r, dy = y + 0.5f - r;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01((r - 1f - d) / 1.5f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                tex.Apply(false, true);
                circle = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
                return circle;
            }
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        /// <summary>Overlay canvas scaled against a 1600x720 landscape reference.</summary>
        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            EnsureEventSystem();
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            return Rect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        public static RectTransform SafeArea(Transform canvas)
        {
            var rt = Stretch(canvas, "SafeArea");
            rt.gameObject.AddComponent<SafeAreaFitter>();
            return rt;
        }

        public static Image Fill(Transform parent, string name, Color color)
        {
            var rt = Stretch(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Image Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var rt = Rect(parent, name, anchor, anchor, position, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int fontSize, TextAnchor align, Color color)
        {
            var rt = Stretch(parent, "Label");
            return ConfigureText(rt, text, fontSize, align, color);
        }

        public static Text LabelAt(Transform parent, string text, int fontSize, TextAnchor align, Color color,
            Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rt = Rect(parent, "Text", anchor, anchor, position, size);
            return ConfigureText(rt, text, fontSize, align, color);
        }

        static Text ConfigureText(RectTransform rt, string text, int fontSize, TextAnchor align, Color color)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>Standard menu button with visible pressed/highlight colors and a click sound.</summary>
        public static Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size,
            Color color, UnityAction onClick, int fontSize)
        {
            var rt = Rect(parent, label + "Button", anchor, anchor, position, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.white;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = color;
            cb.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            cb.pressedColor = Color.Lerp(color, Color.black, 0.5f);
            cb.selectedColor = color;
            cb.disabledColor = new Color(0.3f, 0.3f, 0.3f, 0.6f);
            cb.fadeDuration = 0.04f;
            b.colors = cb;
            Label(rt, label, fontSize, TextAnchor.MiddleCenter, Color.white);
            b.onClick.AddListener(() => { ProceduralAudio.PlayClick(); if (onClick != null) onClick(); });
            return b;
        }

        public static Slider MakeSlider(Transform parent, Vector2 anchor, Vector2 position, Vector2 size,
            float min, float max, float value, UnityAction<float> onChanged)
        {
            var root = Rect(parent, "Slider", anchor, anchor, position, size);
            var slider = root.gameObject.AddComponent<Slider>();

            var bg = Rect(root, "Background", new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Vector2.zero, Vector2.zero);
            bg.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.2f);

            var fillArea = Rect(root, "Fill Area", new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Vector2.zero, Vector2.zero);
            var fill = Rect(fillArea, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.gameObject.AddComponent<Image>().color = new Color(0.55f, 0.75f, 0.3f, 1f);

            var handleArea = Rect(root, "Handle Slide Area", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = Rect(handleArea, "Handle", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(44f, 0f));
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.sprite = Circle;
            handleImg.color = Sand;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);
            return slider;
        }
    }

    /// <summary>Keeps a RectTransform inside Screen.safeArea (notches, rounded corners).</summary>
    public class SafeAreaFitter : MonoBehaviour
    {
        Rect last;
        RectTransform rt;

        void Awake()
        {
            rt = GetComponent<RectTransform>();
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != last) Apply();
        }

        void Apply()
        {
            last = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Vector2 min = last.position;
            Vector2 max = last.position + last.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
