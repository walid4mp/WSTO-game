using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WSTO
{
    /// <summary>Shared state written by on-screen controls / keyboard and read by the player's brain.</summary>
    public static class PlayerControls
    {
        public static Vector2 Stick;
        public static bool TouchJumpHeld, TouchSneak;
        static bool keyJump, keySneak;
        public static bool JumpHeld => TouchJumpHeld || keyJump;
        public static bool SneakHeld => TouchSneak || keySneak;
        static bool jumpPressed, divePressed, actionPressed;

        public static void PressJump() { jumpPressed = true; }
        public static void PressDive() { divePressed = true; }
        public static void PressAction() { actionPressed = true; }

        public static bool ConsumeJump() { bool v = jumpPressed; jumpPressed = false; return v; }
        public static bool ConsumeDive() { bool v = divePressed; divePressed = false; return v; }
        public static bool ConsumeAction() { bool v = actionPressed; actionPressed = false; return v; }

        public static void Reset() { Stick = Vector2.zero; TouchJumpHeld = TouchSneak = keyJump = keySneak = jumpPressed = divePressed = actionPressed = false; }

        /// <summary>Keyboard support for editor / desktop testing.</summary>
        public static void PollKeyboard()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            Vector2 k = Vector2.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) k.y += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) k.y -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) k.x += 1;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) k.x -= 1;
            if (k != Vector2.zero) Stick = Vector2.ClampMagnitude(k, 1f);
            else if (keyboardDriving) Stick = Vector2.zero;
            keyboardDriving = k != Vector2.zero;
            if (Input.GetKeyDown(KeyCode.Space)) PressJump();
            keyJump = Input.GetKey(KeyCode.Space);
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.F)) PressDive();
            if (Input.GetKeyDown(KeyCode.E)) PressAction();
            keySneak = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
#endif
        }
#if UNITY_EDITOR || UNITY_STANDALONE
        static bool keyboardDriving;
#endif
    }

    /// <summary>The local human player's brain: converts stick/buttons to camera-relative movement.</summary>
    public class PlayerBrain : IBirdBrain
    {
        public BirdInput Think(BirdAgent self, float dt)
        {
            var cam = ThirdPersonCamera.Instance;
            Vector2 s = PlayerControls.Stick;
            Vector3 move = cam != null ? cam.PlanarRight * s.x + cam.PlanarForward * s.y : new Vector3(s.x, 0, s.y);
            return new BirdInput
            {
                move = Vector3.ClampMagnitude(move, 1f),
                jump = PlayerControls.ConsumeJump(),
                jumpHeld = PlayerControls.JumpHeld,
                dive = PlayerControls.ConsumeDive(),
                action = false, // actions are handled by the game mode (needs context)
                sneak = PlayerControls.SneakHeld,
            };
        }
    }

    /// <summary>Floating virtual joystick: appears where the left thumb touches.</summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob, ring;
        public float radius = 140f;
        Vector2 home;
        int pointer = -100;
        RectTransform area;

        void Awake() { area = (RectTransform)transform; home = ring.anchoredPosition; }

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != -100) return;
            pointer = e.pointerId;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var local);
            ring.anchoredPosition = LocalToAnchored(local);
            Set(e);
        }

        Vector2 LocalToAnchored(Vector2 local)
        {
            // ring is anchored at the area's bottom-left corner
            return local - area.rect.min;
        }

        public void OnDrag(PointerEventData e) { if (e.pointerId == pointer) Set(e); }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            pointer = -100;
            PlayerControls.Stick = Vector2.zero;
            knob.anchoredPosition = Vector2.zero;
            ring.anchoredPosition = home;
        }

        void Set(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(ring, e.position, e.pressEventCamera, out var local);
            Vector2 v = Vector2.ClampMagnitude(local, radius);
            knob.anchoredPosition = v;
            Vector2 stick = v / radius;
            PlayerControls.Stick = stick.magnitude < 0.12f ? Vector2.zero : stick;
        }

        void OnDisable() { if (pointer != -100) { pointer = -100; PlayerControls.Stick = Vector2.zero; } }
    }

    /// <summary>Right side drag area that rotates the camera.</summary>
    public class CameraDragArea : MonoBehaviour, IDragHandler
    {
        public void OnDrag(PointerEventData e)
        {
            if (ThirdPersonCamera.Instance != null) ThirdPersonCamera.Instance.AddLook(e.delta);
        }
    }

    /// <summary>Round action button that fires on press (not release) for responsive play.</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public System.Action onDown, onUp;
        bool held;
        Vector3 baseScale = Vector3.one;
        void Awake() { baseScale = transform.localScale; }
        public void OnPointerDown(PointerEventData e) { held = true; transform.localScale = baseScale * 0.9f; onDown?.Invoke(); }
        public void OnPointerUp(PointerEventData e) { Release(); }
        public void OnPointerExit(PointerEventData e) { if (held) Release(); }
        void Release() { held = false; transform.localScale = baseScale; onUp?.Invoke(); }
        void OnDisable() { if (held) Release(); }

        public static HoldButton Make(Transform parent, string label, Color color, Vector2 anchor, Vector2 pos, float size, System.Action down, System.Action up = null, int fontSize = 44)
        {
            var img = UIKit.Panel(parent, color, UIKit.Circle, "Btn_" + label);
            img.rectTransform.PlaceFixed(anchor, pos, new Vector2(size, size), new Vector2(0.5f, 0.5f));
            var ring = UIKit.Panel(img.rectTransform, new Color(1, 1, 1, 0.25f), UIKit.Circle, "Ring");
            ring.rectTransform.Stretch(-8, -8, -8, -8); ring.raycastTarget = false;
            ring.transform.SetAsFirstSibling();
            var t = UIKit.Label(img.rectTransform, label, fontSize, Palette.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Stretch(6, 6, 6, 6);
            var hb = img.gameObject.AddComponent<HoldButton>();
            hb.onDown = down; hb.onUp = up;
            return hb;
        }
    }
}
