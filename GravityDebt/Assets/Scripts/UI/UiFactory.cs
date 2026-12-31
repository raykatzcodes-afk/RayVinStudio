using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>Builds every uGUI element in code, and holds the colours and generated sprites they share.</summary>
    public static class UiFactory
    {
        public static readonly Color Night = new Color(0.086f, 0.063f, 0.153f, 1f);
        public static readonly Color Panel = new Color(0.157f, 0.118f, 0.251f, 0.94f);
        public static readonly Color Raised = new Color(0.27f, 0.2f, 0.4f, 1f);
        public static readonly Color Paper = new Color(0.97f, 0.92f, 0.86f, 1f);
        public static readonly Color Muted = new Color(0.72f, 0.66f, 0.78f, 1f);
        public static readonly Color Ember = new Color(1f, 0.62f, 0.36f, 1f);
        public static readonly Color Mint = new Color(0.47f, 0.92f, 0.76f, 1f);
        public static readonly Color Alarm = new Color(1f, 0.36f, 0.4f, 1f);
        public static readonly Color Gold = new Color(1f, 0.83f, 0.38f, 1f);

        static Font font;
        static Sprite cutSprite;
        static Sprite arrowSprite;

        public static Font DefaultFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        /// <summary>A panel shape with two opposite corners cut off, stretched as nine slices.</summary>
        public static Sprite CutSprite
        {
            get
            {
                if (cutSprite == null)
                {
                    const int size = 48, cut = 14;
                    cutSprite = MakeSprite("CutPanel", size, new Vector4(16, 16, 16, 16), (x, y) =>
                    {
                        float topLeft = x + (size - y) - cut;
                        float bottomRight = (size - x) + y - cut;
                        return Mathf.Clamp01(Mathf.Min(topLeft, bottomRight) + 0.5f);
                    });
                }
                return cutSprite;
            }
        }

        /// <summary>A triangle pointing up.</summary>
        public static Sprite ArrowSprite
        {
            get
            {
                if (arrowSprite == null)
                {
                    const int size = 64;
                    arrowSprite = MakeSprite("Arrow", size, Vector4.zero, (x, y) =>
                    {
                        float halfWidth = (size - 4 - y) * 0.45f;
                        float notch = 14f - Mathf.Abs(x - size * 0.5f) * 0.6f;
                        return Mathf.Clamp01(Mathf.Min(halfWidth - Mathf.Abs(x - size * 0.5f), y - notch) + 0.5f);
                    });
                }
                return arrowSprite;
            }
        }

        static Sprite MakeSprite(string name, int size, Vector4 border, System.Func<float, float, float> alpha)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * alpha(x + 0.5f, y + 0.5f)));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
            sprite.name = name;
            return sprite;
        }

        /// <summary>Adds a screen-space canvas designed for 1920x1080.</summary>
        public static Canvas AddCanvas(GameObject host, int sortingOrder)
        {
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            host.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>Returns the scene's EventSystem, making one only if there is none.</summary>
        public static EventSystem EnsureEventSystem()
        {
            EventSystem system = EventSystem.current;
            if (system == null) system = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (system == null)
            {
                // Inactive while it is set up, so the module enables the default actions itself in OnEnable.
                var host = new GameObject("EventSystem");
                host.SetActive(false);
                system = host.AddComponent<EventSystem>();
                AssignActions(host.AddComponent<InputSystemUIInputModule>());
                host.SetActive(true);
                return system;
            }

            var module = system.GetComponent<InputSystemUIInputModule>();
            if (module == null && system.GetComponent<BaseInputModule>() == null)
                module = system.gameObject.AddComponent<InputSystemUIInputModule>();
            if (module != null && module.actionsAsset == null)
            {
                module.enabled = false;
                AssignActions(module);
                module.enabled = true;
            }
            return system;
        }

        static void AssignActions(InputSystemUIInputModule module)
        {
            module.AssignDefaultActions();
            module.deselectOnBackgroundClick = false;
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>Pins a rect to one point of its parent. The same point is used as anchor and pivot.</summary>
        public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static Image MakePanel(string name, Transform parent, Color color, bool cutCorners = true)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (cutCorners)
            {
                image.sprite = CutSprite;
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        public static Text MakeText(string name, Transform parent, string content, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal, bool wrap = false)
        {
            var text = NewRect(name, parent).gameObject.AddComponent<Text>();
            text.font = DefaultFont;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        public static Button MakeButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            Image background = MakePanel(name, parent, Panel);
            background.raycastTarget = true;
            Text caption = MakeText("Label", background.transform, label, 32, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(caption.rectTransform);

            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);

            var focus = background.gameObject.AddComponent<FocusStyle>();
            focus.Configure(background, Panel, Ember, caption, Paper, Night, 1.04f);
            return button;
        }

        /// <summary>A horizontal bar. Set the result's anchorMax.x to the fraction (see SetBar).</summary>
        public static Image MakeBar(string name, Transform parent, Color fillColor, out RectTransform track)
        {
            Image back = MakePanel(name, parent, new Color(0f, 0f, 0f, 0.45f), false);
            track = back.rectTransform;
            Image fill = MakePanel("Fill", back.transform, fillColor, false);
            Stretch(fill.rectTransform);
            SetBar(fill, 0f);
            return fill;
        }

        public static void SetBar(Image fill, float fraction)
        {
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }

        /// <summary>Null check that also sees destroyed Unity objects hidden behind an interface.</summary>
        internal static bool Alive(object thing)
        {
            return thing is UnityEngine.Object unityObject ? unityObject != null : thing != null;
        }
    }
}
