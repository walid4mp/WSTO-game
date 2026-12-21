using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WSTO
{
    /// <summary>Base class for full-screen UI pages. Screens are rebuilt when the language changes.</summary>
    public abstract class UIScreen
    {
        public RectTransform Root { get; private set; }
        public CanvasGroup Group { get; private set; }
        public virtual bool ShowsWorldBehind => true;
        public virtual bool IsOverlay => false;

        public void Create(RectTransform parent)
        {
            Root = UIKit.Rect(GetType().Name, parent).Stretch();
            Group = Root.gameObject.AddComponent<CanvasGroup>();
            Build(Root);
        }

        public void Destroy()
        {
            if (Root != null) UnityEngine.Object.Destroy(Root.gameObject);
            Root = null;
        }

        protected abstract void Build(RectTransform root);
        public virtual void OnShow() { }
        public virtual void OnHide() { }
        public virtual void Tick(float dt) { }
        public virtual bool OnBack() { UIRoot.Instance.Back(); return true; }

        /// <summary>Standard header with back button, title and currency badge.</summary>
        protected RectTransform Header(RectTransform root, string titleKey, bool back = true)
        {
            var bar = UIKit.Rect("Header", root);
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1); bar.pivot = new Vector2(0.5f, 1);
            bar.offsetMin = new Vector2(40, -150); bar.offsetMax = new Vector2(-40, -24);
            if (back)
            {
                var b = UIKit.Button(bar, Loc.Rtl ? "→" : "←", () => OnBack(), ButtonStyle.Dark, 54, "Back");
                ((RectTransform)b.transform).Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(120, 110), new Vector2(0, 0.5f));
            }
            var t = UIKit.Label(bar, Loc.T(titleKey), 62, Palette.Cloud, TextAnchor.MiddleLeft, FontStyle.Bold, "Title");
            t.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(back ? 150 : 0, 0), new Vector2(900, 110), new Vector2(0, 0.5f));
            CurrencyBadge(bar);
            return bar;
        }

        protected static void CurrencyBadge(RectTransform parent)
        {
            var p = App.Instance.Profile;
            var badge = UIKit.Panel(parent, UIKit.PanelColor, null, "Badge");
            badge.rectTransform.Place(new Vector2(1, 0.5f), Vector2.zero, new Vector2(470, 100), new Vector2(1, 0.5f));
            var lvl = UIKit.Panel(badge.rectTransform, Palette.Violet, UIKit.Circle, "Lvl");
            lvl.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(80, 80), new Vector2(0, 0.5f));
            UIKit.Label(lvl.rectTransform, p.level.ToString(), 38, Palette.Cloud, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Stretch();
            float need = WSTO.Logic.ProgressionRules.XpToNextLevel(p.level);
            var bar = UIKit.ProgressBar(badge.rectTransform, p.xpIntoLevel / need, Palette.Turquoise, out _);
            bar.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(104, 0), new Vector2(150, 18), new Vector2(0, 0.5f));
            var coin = UIKit.Panel(badge.rectTransform, Palette.Gold, UIKit.Circle, "Coin");
            coin.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-170, 0), new Vector2(50, 50), new Vector2(1, 0.5f));
            UIKit.Label(badge.rectTransform, p.coins.ToString(), 40, Palette.Gold, TextAnchor.MiddleRight, FontStyle.Bold, "Coins")
                .rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(150, 80), new Vector2(1, 0.5f));
        }

        protected static Image Backdrop(RectTransform root, float alpha = 0.55f)
        {
            var bg = UIKit.Panel(root, new Color(0.08f, 0.07f, 0.2f, alpha), UIKit.Gradient, "Backdrop");
            bg.type = Image.Type.Simple;
            bg.rectTransform.Stretch();
            bg.color = new Color(0.08f, 0.06f, 0.22f, alpha);
            var top = UIKit.Panel(root, new Color(0.08f, 0.06f, 0.22f, alpha * 0.8f), null, "Shade");
            top.sprite = null; top.rectTransform.Stretch();
            top.color = new Color(0.08f, 0.06f, 0.22f, alpha * 0.5f);
            return bg;
        }
    }

    /// <summary>Owns the canvas, event system, screen stack, transitions, toasts and modals.</summary>
    public class UIRoot : MonoBehaviour
    {
        public static UIRoot Instance { get; private set; }
        public Canvas Canvas { get; private set; }
        public RectTransform SafeArea { get; private set; }
        RectTransform screenLayer, overlayLayer, toastLayer;
        readonly List<UIScreen> stack = new List<UIScreen>();
        readonly Dictionary<Type, UIScreen> cache = new Dictionary<Type, UIScreen>();
        Rect lastSafe;
        public UIScreen Current => stack.Count > 0 ? stack[stack.Count - 1] : null;

        public static UIRoot Create()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[UI]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<UIRoot>();
            Instance.Init();
            return Instance;
        }

        void Init()
        {
            Canvas = gameObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.65f;
            gameObject.AddComponent<GraphicRaycaster>();

            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                DontDestroyOnLoad(es);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            SafeArea = UIKit.Rect("SafeArea", transform);
            ApplySafeArea();
            screenLayer = UIKit.Rect("Screens", SafeArea).Stretch();
            overlayLayer = UIKit.Rect("Overlays", SafeArea).Stretch();
            toastLayer = UIKit.Rect("Toasts", SafeArea).Stretch();
            Loc.Changed += RebuildAll;
        }

        void ApplySafeArea()
        {
            var sa = Screen.safeArea;
            lastSafe = sa;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            SafeArea.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            SafeArea.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            SafeArea.offsetMin = SafeArea.offsetMax = Vector2.zero;
        }

        public T Get<T>() where T : UIScreen, new()
        {
            if (!cache.TryGetValue(typeof(T), out var s)) { s = new T(); cache[typeof(T)] = s; }
            return (T)s;
        }

        /// <summary>Shows a screen. If <paramref name="replace"/>, it replaces the whole stack.</summary>
        public T Show<T>(bool replace = false) where T : UIScreen, new()
        {
            var s = Get<T>();
            ShowScreen(s, replace);
            return s;
        }

        public void ShowScreen(UIScreen s, bool replace)
        {
            if (replace)
            {
                foreach (var old in stack) { old.OnHide(); old.Destroy(); }
                stack.Clear();
            }
            else if (Current != null && !s.IsOverlay)
            {
                Current.OnHide();
                Current.Destroy();
            }
            stack.Remove(s);
            stack.Add(s);
            s.Destroy();
            s.Create(s.IsOverlay ? overlayLayer : screenLayer);
            s.OnShow();
            StartCoroutine(FadeIn(s));
        }

        public void Back()
        {
            if (stack.Count <= 1) return;
            var top = Current;
            top.OnHide(); top.Destroy();
            stack.RemoveAt(stack.Count - 1);
            var under = Current;
            if (under != null && under.Root == null)
            {
                under.Create(under.IsOverlay ? overlayLayer : screenLayer);
                under.OnShow();
                StartCoroutine(FadeIn(under));
            }
        }

        public void Close(UIScreen s)
        {
            if (!stack.Contains(s)) return;
            if (s == Current) { Back(); return; }
            s.OnHide(); s.Destroy(); stack.Remove(s);
        }

        public bool IsOpen<T>() where T : UIScreen => Current is T || stack.Exists(x => x is T);

        void RebuildAll()
        {
            foreach (var s in stack)
            {
                if (s.Root == null) continue;
                s.OnHide(); s.Destroy(); s.Create(s.IsOverlay ? overlayLayer : screenLayer); s.OnShow();
            }
        }

        IEnumerator FadeIn(UIScreen s)
        {
            var g = s.Group;
            if (g == null) yield break;
            var rt = s.Root;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.22f)
            {
                if (g == null || rt == null) yield break;
                float e = 1f - (1f - t) * (1f - t);
                g.alpha = e;
                rt.localScale = Vector3.one * Mathf.Lerp(1.04f, 1f, e);
                yield return null;
            }
            if (g != null) g.alpha = 1f;
            if (rt != null) rt.localScale = Vector3.one;
        }

        void Update()
        {
            if (Screen.safeArea != lastSafe) ApplySafeArea();
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < stack.Count; i++) if (stack[i].Root != null) stack[i].Tick(dt);
            if (Input.GetKeyDown(KeyCode.Escape) && Current != null) Current.OnBack();
        }

        // ------------------------------------------------------------- toasts & modals
        public void Toast(string text, float seconds = 2.4f, Color? color = null)
        {
            var p = UIKit.Shadowed(toastLayer, color ?? UIKit.PanelColor, "Toast");
            p.raycastTarget = false;
            p.rectTransform.PlaceFixed(new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(1100, 110), new Vector2(0.5f, 1f));
            UIKit.Label(p.rectTransform, text, 38, Palette.Cloud).rectTransform.Stretch(30, 8, 30, 8);
            StartCoroutine(ToastRoutine(p.gameObject, seconds));
        }

        IEnumerator ToastRoutine(GameObject go, float seconds)
        {
            var g = go.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.2f) { if (!go) yield break; g.alpha = t; yield return null; }
            yield return new WaitForSecondsRealtime(seconds);
            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / 0.3f) { if (!go) yield break; g.alpha = t; yield return null; }
            if (go) Destroy(go);
        }

        public void Modal(string message, string okText, Action onOk, string cancelText = null, Action onCancel = null)
        {
            var blocker = UIKit.Panel(toastLayer, new Color(0, 0, 0, 0.6f), null, "ModalBlocker");
            blocker.sprite = null; blocker.rectTransform.Stretch();
            var card = UIKit.Shadowed(blocker.rectTransform, UIKit.PanelColor, "Modal");
            card.rectTransform.PlaceFixed(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 520));
            UIKit.Label(card.rectTransform, message, 42, Palette.Cloud).rectTransform.Stretch(60, 50, 60, 190);
            var row = UIKit.Row(card.rectTransform, 30);
            ((RectTransform)row.transform).Stretch(80, 360, 80, 50);
            GameObject go = blocker.gameObject;
            if (cancelText != null) UIKit.Button(row.transform, cancelText, () => { Destroy(go); onCancel?.Invoke(); }, ButtonStyle.Dark, 40);
            UIKit.Button(row.transform, okText, () => { Destroy(go); onOk?.Invoke(); }, ButtonStyle.Primary, 40);
        }
    }
}
