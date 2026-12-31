using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GravityDebt.UI
{
    /// <summary>Builds every uGUI element in code, and holds the colours and generated sprites they share.</summary>
    public static class UiFactory
    {
        // Ink and paper, one dark slate for surfaces, and four signal colours.
        public static readonly Color Night = new Color(0.12f, 0.09f, 0.11f, 1f);
        public static readonly Color Slab = new Color(0.155f, 0.125f, 0.165f, 0.95f);
        /// <summary>Lighter version for the few HUD parts that need a backing.</summary>
        public static readonly Color HudSlab = new Color(0.1f, 0.08f, 0.11f, 0.5f);
        public static readonly Color Panel = new Color(0.25f, 0.205f, 0.26f, 1f);
        public static readonly Color Raised = new Color(0.37f, 0.29f, 0.35f, 1f);
        public static readonly Color Parchment = new Color(0.97f, 0.91f, 0.79f, 1f);
        public static readonly Color ParchmentInk = new Color(0.34f, 0.26f, 0.25f, 1f);
        public static readonly Color Paper = new Color(1f, 0.97f, 0.9f, 1f);
        public static readonly Color Muted = new Color(0.79f, 0.73f, 0.75f, 1f);
        public static readonly Color Ember = new Color(1f, 0.55f, 0.2f, 1f);
        public static readonly Color Mint = new Color(0.42f, 0.9f, 0.6f, 1f);
        public static readonly Color Sky = new Color(0.45f, 0.8f, 1f, 1f);
        public static readonly Color Alarm = new Color(1f, 0.4f, 0.35f, 1f);
        public static readonly Color Gold = new Color(1f, 0.81f, 0.3f, 1f);
        /// <summary>Behind full-screen pages. Light enough that the world still shows.</summary>
        public static readonly Color Backdrop = new Color(0.08f, 0.06f, 0.09f, 0.55f);

        // The type scale, in pixels at 1920x1080. Nothing is set smaller than Small.
        public const int Small = 18, Body = 22, Strong = 28, Heading = 44, Title = 64;

        static Font font;
        static Sprite fadeSprite;
        static Sprite arrowSprite;

        /// <summary>A plain, sturdy face the player's system has; no font ships with the game. Headings use its bold.</summary>
        public static Font BodyFont
        {
            get
            {
                if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Helvetica Neue", "Noto Sans", "Arial" }, 32);
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        /// <summary>Solid at the left, gone at the right. Darkens the world behind menu text without a hard edge.</summary>
        public static Sprite FadeSprite
        {
            get
            {
                if (fadeSprite == null) fadeSprite = MakeSprite("Fade", 64, Vector4.zero, (x, y) => Mathf.SmoothStep(1f, 0f, x / 63f));
                return fadeSprite;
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

        internal static Sprite MakeSprite(string name, int size, Vector4 border, System.Func<float, float, float> alpha)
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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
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

        /// <summary>A plain rectangle, for bars and backdrops.</summary>
        public static Image MakeFlat(string name, Transform parent, Color color)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static Image MakeIcon(string name, Transform parent, Sprite sprite, Color color)
        {
            Image image = MakeFlat(name, parent, color);
            image.sprite = sprite;
            image.preserveAspect = true;
            return image;
        }

        public static FacetPanel MakePanel(string name, Transform parent, PanelStyle style, Color color)
        {
            var panel = NewRect(name, parent).gameObject.AddComponent<FacetPanel>();
            panel.color = color;
            panel.raycastTarget = false;
            panel.Configure(style);
            return panel;
        }

        public static Text MakeText(string name, Transform parent, string content, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal, bool wrap = false)
        {
            var text = NewRect(name, parent).gameObject.AddComponent<Text>();
            text.font = BodyFont;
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

        /// <summary>Text too long for its box shrinks, down to a size that can still be read.</summary>
        public static Text Fit(Text text, int smallest)
        {
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(smallest, text.fontSize);
            text.resizeTextMaxSize = text.fontSize;
            return text;
        }

        /// <summary>A dark edge, for text drawn straight over the bright world.</summary>
        public static Text Outlined(Text text, float width = 2.5f)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Night.r, Night.g, Night.b, 0.92f);
            outline.effectDistance = new Vector2(width, -width);
            return text;
        }

        public static Button MakeButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            FacetPanel background = MakePanel(name, parent, PanelStyle.Block, Panel);
            Text caption = MakeText("Label", background.transform, label, Strong, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(caption.rectTransform, 8f);
            Fit(caption, Small);
            Button button = MakeClickable(background, onClick);
            background.gameObject.AddComponent<FocusStyle>().Configure(background, Panel, Ember, caption, Paper, Night, 1f);
            return button;
        }

        internal static Button MakeClickable(Graphic background, UnityEngine.Events.UnityAction onClick)
        {
            background.raycastTarget = true;
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            return button;
        }

        /// <summary>Says exactly where each direction leads; null stays put.</summary>
        internal static void Link(Selectable from, Selectable up, Selectable down, Selectable left, Selectable right)
        {
            from.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right
            };
        }

        /// <summary>A horizontal bar. Set the result's anchorMax.x to the fraction (see SetBar).</summary>
        public static Image MakeBar(string name, Transform parent, Color fillColor, out RectTransform track)
        {
            Image back = MakeFlat(name, parent, new Color(0f, 0f, 0f, 0.45f));
            track = back.rectTransform;
            Image fill = MakeFlat("Fill", back.transform, fillColor);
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
