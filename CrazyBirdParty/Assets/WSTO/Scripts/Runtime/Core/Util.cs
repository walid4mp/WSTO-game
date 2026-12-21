using System;
using System.Collections.Generic;
using UnityEngine;

namespace WSTO
{
    public static class Palette
    {
        public static readonly Color Midnight = Hex("#252C49");
        public static readonly Color Violet = Hex("#7357C8");
        public static readonly Color Turquoise = Hex("#39B9AE");
        public static readonly Color Gold = Hex("#D9AC55");
        public static readonly Color Ink = Hex("#151A2E");
        public static readonly Color Cloud = Hex("#F4F1FF");
        public static readonly Color Pink = Hex("#FF7BAC");
        public static readonly Color Coral = Hex("#FF6F59");
        public static readonly Color Leaf = Hex("#5BC35B");
        public static readonly Color Sand = Hex("#F2D59A");
        public static readonly Color Sea = Hex("#2EC4D6");
        public static readonly Color Sky = Hex("#8FD3FF");
        public static readonly Color TeamBlue = Hex("#3A7BE0");
        public static readonly Color TeamGold = Hex("#F2B035");

        static readonly Dictionary<string, Color> cache = new Dictionary<string, Color>();

        public static Color Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.magenta;
            if (cache.TryGetValue(hex, out var c)) return c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
            cache[hex] = c;
            return c;
        }

        public static Color WithAlpha(this Color c, float a) { c.a = a; return c; }
        public static Color Lighten(Color c, float t) => Color.Lerp(c, Color.white, t);
        public static Color Darken(Color c, float t) => Color.Lerp(c, Color.black, t);
    }

    /// <summary>Simple GameObject pool keyed by prefab factory.</summary>
    public class GameObjectPool
    {
        readonly Func<GameObject> factory;
        readonly Stack<GameObject> free = new Stack<GameObject>();
        readonly Transform parent;

        public GameObjectPool(Func<GameObject> factory, Transform parent)
        {
            this.factory = factory;
            this.parent = parent;
        }

        public GameObject Get(Vector3 pos, Quaternion rot)
        {
            GameObject go = null;
            while (free.Count > 0 && go == null) go = free.Pop();
            if (go == null) { go = factory(); go.transform.SetParent(parent, false); }
            go.transform.SetPositionAndRotation(pos, rot);
            go.SetActive(true);
            return go;
        }

        public void Release(GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            free.Push(go);
        }
    }

    public static class Haptics
    {
        public static void Tap()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (App.Instance != null && App.Instance.Profile.vibration) Handheld.Vibrate();
#endif
        }
    }

    public static class Rand
    {
        public static T Pick<T>(IList<T> list) => list[UnityEngine.Random.Range(0, list.Count)];
        public static bool Chance(float p) => UnityEngine.Random.value < p;
        public static Vector3 OnCircle(float r) { float a = UnityEngine.Random.value * Mathf.PI * 2f; return new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); }
    }

    /// <summary>Runs coroutines and delayed calls from non-MonoBehaviour code.</summary>
    public class CoroutineHost : MonoBehaviour
    {
        static CoroutineHost inst;
        public static CoroutineHost Instance
        {
            get
            {
                if (inst == null)
                {
                    var go = new GameObject("[CoroutineHost]");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    inst = go.AddComponent<CoroutineHost>();
                }
                return inst;
            }
        }

        public static Coroutine Run(System.Collections.IEnumerator e) => Instance.StartCoroutine(e);

        public static void Delay(float seconds, Action a, bool unscaled = false) => Instance.StartCoroutine(DelayRoutine(seconds, a, unscaled));

        static System.Collections.IEnumerator DelayRoutine(float s, Action a, bool unscaled)
        {
            if (unscaled) yield return new WaitForSecondsRealtime(s); else yield return new WaitForSeconds(s);
            a?.Invoke();
        }
    }
}
