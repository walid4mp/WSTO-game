using UnityEngine;

namespace WSTO
{
    /// <summary>Orbiting third-person follow camera with collision, touch/mouse look and showcase modes.</summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public static ThirdPersonCamera Instance { get; private set; }
        public Camera Cam { get; private set; }

        public Transform Target;
        public float Distance = 7.5f;
        public float Height = 1.4f;
        public float Yaw;
        public float Pitch = 16f;
        public float MinPitch = -10f, MaxPitch = 65f;
        public float Sensitivity = 1f;
        public bool AutoAlign = true;      // gently rotate behind the moving bird
        public bool Showcase;              // slow orbit (menus / results)
        public Vector3 ShowcaseCenter;
        public float ShowcaseDistance = 5f;

        Vector2 pendingLook;
        float currentDistance;
        Vector3 smoothPos;
        float shake;
        float idleLookTimer;

        public static ThirdPersonCamera Create()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            DontDestroyOnLoad(go);
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 600f;
            cam.fieldOfView = 58f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Sky;
            go.AddComponent<AudioListener>();
            Instance = go.AddComponent<ThirdPersonCamera>();
            Instance.Cam = cam;
            AudioManager.SetListener(go.transform);
            return Instance;
        }

        /// <summary>Adds a look delta in screen pixels (from touch drag or mouse).</summary>
        public void AddLook(Vector2 deltaPixels)
        {
            float scale = 180f / Mathf.Max(400f, Screen.height);
            pendingLook += deltaPixels * scale * Sensitivity;
            idleLookTimer = 1.5f;
        }

        public void Shake(float amount) { shake = Mathf.Max(shake, amount); }

        public void SnapBehind(Transform t)
        {
            Target = t;
            if (t == null) return;
            Yaw = t.eulerAngles.y;
            currentDistance = Distance;
            smoothPos = t.position + Vector3.up * Height;
            UpdateTransform(1f);
        }

        /// <summary>Planar forward vector for camera-relative movement.</summary>
        public Vector3 PlanarForward => Quaternion.Euler(0, Yaw, 0) * Vector3.forward;
        public Vector3 PlanarRight => Quaternion.Euler(0, Yaw, 0) * Vector3.right;

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
#if UNITY_EDITOR || UNITY_STANDALONE
            Vector2 mp = Input.mousePosition;
#endif
            Yaw += pendingLook.x;
            Pitch = Mathf.Clamp(Pitch - pendingLook.y, MinPitch, MaxPitch);
            pendingLook = Vector2.zero;
            if (idleLookTimer > 0) idleLookTimer -= dt;

            if (Showcase)
            {
                Yaw += dt * 12f;
                var rot = Quaternion.Euler(Pitch, Yaw, 0);
                transform.position = ShowcaseCenter - rot * Vector3.forward * ShowcaseDistance;
                transform.rotation = rot;
                return;
            }
            if (Target == null) return;

            if (AutoAlign && idleLookTimer <= 0f)
            {
                var rb = Target.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    Vector3 v = rb.velocity; v.y = 0;
                    if (v.sqrMagnitude > 9f)
                    {
                        float targetYaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                        float diff = Mathf.DeltaAngle(Yaw, targetYaw);
                        if (Mathf.Abs(diff) < 120f) Yaw += diff * Mathf.Clamp01(dt * 0.9f);
                    }
                }
            }
            UpdateTransform(dt);
        }

        void UpdateTransform(float dt)
        {
            Vector3 focus = Target.position + Vector3.up * Height;
            smoothPos = Vector3.Lerp(smoothPos, focus, 1f - Mathf.Exp(-dt * 12f));
            if ((smoothPos - focus).sqrMagnitude > 100f) smoothPos = focus; // teleported

            var rot = Quaternion.Euler(Pitch, Yaw, 0);
            Vector3 back = rot * Vector3.back;
            float want = Distance;
            if (Physics.SphereCast(smoothPos, 0.3f, back, out var hit, Distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                want = Mathf.Max(1.2f, hit.distance - 0.1f);
            currentDistance = want < currentDistance ? want : Mathf.Lerp(currentDistance, want, 1f - Mathf.Exp(-dt * 4f));

            Vector3 pos = smoothPos + back * currentDistance;
            if (shake > 0)
            {
                pos += Random.insideUnitSphere * shake * 0.3f;
                shake = Mathf.MoveTowards(shake, 0, dt * 2.5f);
            }
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
