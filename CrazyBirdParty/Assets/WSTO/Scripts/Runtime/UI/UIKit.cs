using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WSTO
{
    public enum ButtonStyle { Primary, Secondary, Accent, Ghost, Danger, Dark }

    /// <summary>Factory for the game's mobile UI, built entirely in code (uGUI) with procedural sprites.</summary>
    public static class UIKit
    {
        static Font latinFont, arabicFont;
        static Sprite rounded, roundedSmall, circle, gradient, softShadow;

        public static readonly Color PanelColor = new Color(0.10f, 0.11f, 0.22f, 0.92f);
        public static readonly Color PanelLight = new Color(1f, 1f, 1f, 0.08f);
        public static readonly Color TextMain = Palette.Cloud;
        public static readonly Color TextDim = new Color(0.78f, 0.78f, 0.92f, 1f);

        public static Font Font
        {
            get
            {
                if (Loc.Rtl)
                {
                    if (arabicFont == null) arabicFont = FindArabicFont();
                    if (arabicFont != null) return arabicFont;
                }
                if (latinFont == null) latinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return latinFont;
            }
        }

        static Font FindArabicFont()
        {
            try
            {
                var installed = Font.GetOSInstalledFontNames();
                string[] prefer = { "NotoNaskhArabic", "Noto Naskh Arabic", "NotoSansArabic", "Noto Sans Arabic", "DroidNaskh", "Droid Arabic Naskh", "Arial", "Tahoma", "Segoe UI" };
                foreach (var p in prefer)
                    foreach (var name in installed)
                        if (name.Replace("-Regular", "").Replace(" ", "").Equals(p.Replace(" ", ""), StringComparison.OrdinalIgnoreCase))
                            return Font.CreateDynamicFontFromOSFont(name, 32);
                foreach (var name in installed)
                    if (name.IndexOf("Arab", StringComparison.OrdinalIgnoreCase) >= 0) return Font.CreateDynamicFontFromOSFont(name, 32);
            }
            catch (Exception e) { Debug.LogWarning("[WSTO] Arabic font lookup failed: " + e.Message); }
            return null;
        }

        // ---------------------------------------------------------------- sprites
        static Sprite MakeRounded(int size, int radius, float softness = 1.5f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "WSTO_Rounded" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01((radius - d) / softness + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            float b = radius + 1;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        public static Sprite Rounded => rounded != null ? rounded : (rounded = MakeRounded(96, 34));
        public static Sprite RoundedSmall => roundedSmall != null ? roundedSmall : (roundedSmall = MakeRounded(48, 16));
        public static Sprite Circle => circle != null ? circle : (circle = MakeRounded(128, 64, 1.5f));
        public static Sprite SoftShadow => softShadow != null ? softShadow : (softShadow = MakeRounded(96, 40, 18f));

        public static Sprite Gradient
        {
            get
            {
                if (gradient != null) return gradient;
                var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "WSTO_Gradient" };
                for (int y = 0; y < 64; y++) tex.SetPixel(0, y, Color.Lerp(Color.white, new Color(1, 1, 1, 0), y / 63f));
                tex.Apply(false, true);
                gradient = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f));
                return gradient;
            }
        }

        // ---------------------------------------------------------------- layout helpers
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(this RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        /// <summary>Places a rect by anchor point (0..1) with pixel offset and size.</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            if (Loc.Rtl && anchor.x != 0.5f) { anchor.x = 1f - anchor.x; pos.x = -pos.x; if (pivot.HasValue) pivot = new Vector2(1f - pivot.Value.x, pivot.Value.y); }
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Like Place but never mirrored for RTL (game controls, symmetric layouts).</summary>
        public static RectTransform PlaceFixed(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Panel(Transform parent, Color color, Sprite sprite = null, string name = "Panel")
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite ?? Rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        public static Image Shadowed(Transform parent, Color color, string name = "Card")
        {
            var rt = Rect(name, parent);
            var sh = Rect("Shadow", rt);
            sh.Stretch(-14, -10, -14, -22);
            var shImg = sh.gameObject.AddComponent<Image>();
            shImg.sprite = SoftShadow; shImg.type = Image.Type.Sliced; shImg.color = new Color(0, 0, 0, 0.35f);
            shImg.raycastTarget = false;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Rounded; img.type = Image.Type.Sliced; img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string text, int size = 36, Color? color = null, TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal, string name = "Label")
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = Loc.Rtl ? FontStyle.Normal : style;
            t.color = color ?? TextMain;
            t.alignment = Loc.Rtl ? Mirror(align) : align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(12, size / 2);
            t.resizeTextMaxSize = size;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.35f);
            sh.effectDistance = new Vector2(0, -3);
            return t;
        }

        static TextAnchor Mirror(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
                case TextAnchor.UpperRight: return TextAnchor.UpperLeft;
                case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
                case TextAnchor.MiddleRight: return TextAnchor.MiddleLeft;
                case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
                case TextAnchor.LowerRight: return TextAnchor.LowerLeft;
                default: return a;
            }
        }

        public static Color StyleColor(ButtonStyle s)
        {
            switch (s)
            {
                case ButtonStyle.Primary: return Palette.Gold;
                case ButtonStyle.Secondary: return Palette.Violet;
                case ButtonStyle.Accent: return Palette.Turquoise;
                case ButtonStyle.Danger: return Palette.Coral;
                case ButtonStyle.Dark: return new Color(0.16f, 0.18f, 0.32f, 1f);
                default: return new Color(1, 1, 1, 0.12f);
            }
        }

        public static Button Button(Transform parent, string text, Action onClick, ButtonStyle style = ButtonStyle.Secondary, int fontSize = 40, string name = "Button")
        {
            var img = Shadowed(parent, StyleColor(style), name);
            var rt = (RectTransform)img.transform;
            var gloss = Rect("Gloss", rt);
            gloss.anchorMin = new Vector2(0, 0.5f); gloss.anchorMax = Vector2.one; gloss.offsetMin = new Vector2(6, 0); gloss.offsetMax = new Vector2(-6, -5);
            var gimg = gloss.gameObject.AddComponent<Image>();
            gimg.sprite = Rounded; gimg.type = Image.Type.Sliced; gimg.color = new Color(1, 1, 1, style == ButtonStyle.Ghost ? 0.03f : 0.16f); gimg.raycastTarget = false;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = Color.white; colors.pressedColor = new Color(0.85f, 0.85f, 0.85f); colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            btn.colors = colors;
            Color textCol = style == ButtonStyle.Primary || style == ButtonStyle.Accent ? Palette.Ink : TextMain;
            var label = Label(rt, text, fontSize, textCol, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.rectTransform.Stretch(16, 6, 16, 6);
            rt.gameObject.AddComponent<ButtonFx>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static Text ButtonLabel(Button b) => b.GetComponentInChildren<Text>();

        public static Slider Slider(Transform parent, float value, Action<float> onChange)
        {
            var rt = Rect("Slider", parent);
            var bg = Panel(rt, new Color(1, 1, 1, 0.15f), RoundedSmall, "Track");
            bg.rectTransform.anchorMin = new Vector2(0, 0.35f); bg.rectTransform.anchorMax = new Vector2(1, 0.65f);
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;
            var fillArea = Rect("FillArea", rt);
            fillArea.anchorMin = new Vector2(0, 0.35f); fillArea.anchorMax = new Vector2(1, 0.65f);
            fillArea.offsetMin = fillArea.offsetMax = Vector2.zero;
            var fill = Panel(fillArea, Palette.Turquoise, RoundedSmall, "Fill");
            fill.rectTransform.Stretch();
            var handleArea = Rect("HandleArea", rt).Stretch(20, 0, 20, 0);
            var handle = Panel(handleArea, Palette.Gold, Circle, "Handle");
            handle.rectTransform.sizeDelta = new Vector2(52, 52);
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Loc.Rtl ? UnityEngine.UI.Slider.Direction.RightToLeft : UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 1; s.value = value;
            if (onChange != null) s.onValueChanged.AddListener(v => onChange(v));
            return s;
        }

        public static InputField Input(Transform parent, string initial, string placeholder, Action<string> onEnd, int charLimit = 20)
        {
            var bg = Panel(parent, new Color(1, 1, 1, 0.12f), RoundedSmall, "Input");
            var rt = bg.rectTransform;
            var text = Label(rt, "", 34, TextMain, TextAnchor.MiddleLeft);
            text.rectTransform.Stretch(20, 4, 20, 4);
            text.resizeTextForBestFit = false;
            text.raycastTarget = false;
            var ph = Label(rt, placeholder, 30, TextDim, TextAnchor.MiddleLeft, FontStyle.Italic);
            ph.rectTransform.Stretch(20, 4, 20, 4);
            var f = rt.gameObject.AddComponent<InputField>();
            f.textComponent = text;
            f.placeholder = ph;
            f.characterLimit = charLimit;
            f.text = initial ?? "";
            if (onEnd != null) f.onEndEdit.AddListener(v => onEnd(v));
            return f;
        }

        /// <summary>Vertical scrolling list. Returns the content transform to add rows to.</summary>
        public static RectTransform ScrollList(Transform parent, out ScrollRect scroll, float spacing = 14f)
        {
            var viewport = Rect("Viewport", parent);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vimg = viewport.gameObject.AddComponent<Image>(); vimg.color = new Color(0, 0, 0, 0.001f);
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;
            vl.padding = new RectOffset(6, 6, 6, 6);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content; scroll.viewport = viewport; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30f;
            return content;
        }

        public static LayoutElement Size(this Component c, float prefHeight = -1, float prefWidth = -1, float flexWidth = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (prefHeight >= 0) { le.preferredHeight = prefHeight; le.minHeight = prefHeight; }
            if (prefWidth >= 0) { le.preferredWidth = prefWidth; le.minWidth = prefWidth; }
            if (flexWidth >= 0) le.flexibleWidth = flexWidth;
            return le;
        }

        public static HorizontalLayoutGroup Row(Transform parent, float spacing = 16f, string name = "Row")
        {
            var rt = Rect(name, parent);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childControlHeight = true; h.childControlWidth = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.reverseArrangement = Loc.Rtl;
            return h;
        }

        public static VerticalLayoutGroup Column(Transform parent, float spacing = 16f, string name = "Column")
        {
            var rt = Rect(name, parent);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childControlHeight = true; v.childControlWidth = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            v.childAlignment = TextAnchor.UpperCenter;
            return v;
        }

        public static Image ProgressBar(Transform parent, float value, Color fillColor, out Image fill)
        {
            var bg = Panel(parent, new Color(1, 1, 1, 0.14f), RoundedSmall, "Bar");
            fill = Panel(bg.rectTransform, fillColor, RoundedSmall, "Fill");
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), 1);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            if (Loc.Rtl) { fill.rectTransform.anchorMin = new Vector2(1f - Mathf.Clamp01(value), 0); fill.rectTransform.anchorMax = Vector2.one; }
            return bg;
        }
    }

    /// <summary>Press "squish" and click sound for every button.</summary>
    public class ButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Vector3 baseScale = Vector3.one;
        float target = 1f;
        void Awake() { baseScale = transform.localScale; }
        public void OnPointerDown(PointerEventData e) { target = 0.92f; AudioManager.Play(Sfx.Click, 0.6f, UnityEngine.Random.Range(0.95f, 1.1f)); }
        public void OnPointerUp(PointerEventData e) { target = 1f; }
        public void OnPointerExit(PointerEventData e) { target = 1f; }
        void Update()
        {
            float s = Mathf.Lerp(transform.localScale.x / Mathf.Max(0.0001f, baseScale.x), target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 25f));
            transform.localScale = baseScale * s;
        }
    }
}
