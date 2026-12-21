using System;
using System.Collections.Generic;
using UnityEngine;

namespace WSTO
{
    static class Kinematic
    {
        public static Rigidbody Make(GameObject go)
        {
            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            return rb;
        }
    }

    /// <summary>Kinematic platform moving back and forth between two points with a smooth ease.</summary>
    public class MovingPlatform : MonoBehaviour, IMovingSurface
    {
        public Vector3 pointA, pointB;
        public float period = 4f;
        public float phase;
        Rigidbody rb;
        Vector3 velocity;

        void Awake() { rb = Kinematic.Make(gameObject); }

        void FixedUpdate()
        {
            float t = (Time.time / period + phase) * Mathf.PI * 2f;
            float k = 0.5f - 0.5f * Mathf.Cos(t);
            Vector3 p = Vector3.Lerp(pointA, pointB, k);
            velocity = (p - rb.position) / Time.fixedDeltaTime;
            rb.MovePosition(p);
        }

        public Vector3 VelocityAt(Vector3 worldPoint) => new Vector3(velocity.x, 0, velocity.z);
    }

    /// <summary>Constant rotation about a local axis. Birds standing on it are carried along.</summary>
    public class Rotator : MonoBehaviour, IMovingSurface
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 60f;
        Rigidbody rb;
        Quaternion baseRot;
        float angle;

        void Awake() { rb = Kinematic.Make(gameObject); baseRot = transform.rotation; }

        void FixedUpdate()
        {
            angle += degreesPerSecond * Time.fixedDeltaTime;
            rb.MoveRotation(baseRot * Quaternion.AngleAxis(angle, axis));
        }

        public Vector3 VelocityAt(Vector3 p)
        {
            Vector3 w = transform.TransformDirection(axis.normalized) * degreesPerSecond * Mathf.Deg2Rad;
            Vector3 v = Vector3.Cross(w, p - transform.position);
            v.y = 0;
            return v;
        }
    }

    /// <summary>Swings around its pivot like a big soft hammer.</summary>
    public class Pendulum : MonoBehaviour
    {
        public float amplitude = 60f;
        public float period = 2.6f;
        public float phase;
        public Vector3 axis = Vector3.forward;
        Rigidbody rb;
        Quaternion baseRot;

        void Awake() { rb = Kinematic.Make(gameObject); baseRot = transform.rotation; }

        void FixedUpdate()
        {
            float a = Mathf.Sin((Time.time / period + phase) * Mathf.PI * 2f) * amplitude;
            rb.MoveRotation(baseRot * Quaternion.AngleAxis(a, axis));
        }
    }

    /// <summary>Knocks birds away on contact (soft foam: funny, never harmful).</summary>
    public class Bumper : MonoBehaviour
    {
        public float force = 11f;
        public float upForce = 6f;
        public float tumble = 0.9f;
        public bool useSurfaceVelocity = true;
        float cooldown;

        void OnCollisionEnter(Collision c) => Hit(c);
        void OnCollisionStay(Collision c) => Hit(c);

        void Hit(Collision c)
        {
            if (Time.time < cooldown) return;
            var bird = c.collider.GetComponentInParent<BirdAgent>();
            if (bird == null || bird.Motor.Tumbling) return;
            Vector3 dir = bird.transform.position - transform.position;
            if (useSurfaceVelocity)
            {
                var mover = GetComponentInParent<IMovingSurface>();
                var rb = GetComponentInParent<Rigidbody>();
                Vector3 v = mover != null ? mover.VelocityAt(c.GetContact(0).point) : (rb != null ? rb.GetPointVelocity(c.GetContact(0).point) : Vector3.zero);
                if (v.sqrMagnitude > 0.5f) dir = v;
            }
            dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) dir = -c.GetContact(0).normal;
            bird.Knock(dir.normalized * force + Vector3.up * upForce, tumble);
            AudioManager.Play3D(Sfx.Boing, c.GetContact(0).point, 0.9f, UnityEngine.Random.Range(0.8f, 1.1f));
            if (bird.IsLocalPlayer && ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.Shake(0.4f);
            cooldown = Time.time + 0.15f;
        }
    }

    /// <summary>Tile that wobbles when stepped on, drops, then returns.</summary>
    public class FallingTile : MonoBehaviour
    {
        public float delay = 0.7f;
        public float respawn = 3.5f;
        Rigidbody rb;
        Vector3 home;
        Quaternion homeRot;
        float timer = -1f, fallTimer;
        bool falling;
        Transform visual;

        void Awake()
        {
            rb = Kinematic.Make(gameObject);
            home = transform.position; homeRot = transform.rotation;
            visual = transform.childCount > 0 ? transform.GetChild(0) : null;
        }

        void OnCollisionStay(Collision c)
        {
            if (falling || timer >= 0f) return;
            if (c.collider.GetComponentInParent<BirdAgent>() != null) { timer = delay; AudioManager.Play3D(Sfx.Bump, transform.position, 0.5f, 0.7f); }
        }

        void FixedUpdate()
        {
            if (timer >= 0f && !falling)
            {
                timer -= Time.fixedDeltaTime;
                rb.MovePosition(home + new Vector3(Mathf.Sin(Time.time * 60f), 0, Mathf.Cos(Time.time * 55f)) * 0.05f);
                if (timer < 0f) { falling = true; fallTimer = respawn; }
            }
            else if (falling)
            {
                fallTimer -= Time.fixedDeltaTime;
                rb.MovePosition(rb.position + Vector3.down * Mathf.Lerp(2f, 14f, 1f - fallTimer / respawn) * Time.fixedDeltaTime);
                if (fallTimer <= 0f)
                {
                    falling = false; timer = -1f;
                    rb.position = home; rb.rotation = homeRot;
                    transform.SetPositionAndRotation(home, homeRot);
                }
            }
        }
    }

    /// <summary>Trigger volume that reports birds entering it.</summary>
    public class TriggerZone : MonoBehaviour
    {
        public int index;
        public event Action<TriggerZone, BirdAgent> Entered;
        public event Action<TriggerZone, BirdAgent> Exited;

        void OnTriggerEnter(Collider other)
        {
            var bird = other.GetComponentInParent<BirdAgent>();
            if (bird != null) Entered?.Invoke(this, bird);
        }

        void OnTriggerExit(Collider other)
        {
            var bird = other.GetComponentInParent<BirdAgent>();
            if (bird != null) Exited?.Invoke(this, bird);
        }

        public static TriggerZone Make(string name, Transform parent, Vector3 pos, Vector3 size, int index = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            var z = go.AddComponent<TriggerZone>();
            z.index = index;
            return z;
        }
    }

    /// <summary>Fires soft foam balls that knock birds around. Balls are pooled.</summary>
    public class Cannon : MonoBehaviour
    {
        public float interval = 2.2f;
        public float speed = 16f;
        public float phase;
        public Color ballColor = Palette.Coral;
        GameObjectPool pool;
        float timer;
        readonly List<(GameObject go, float until)> live = new List<(GameObject, float)>();

        void Start()
        {
            timer = interval * phase;
            pool = new GameObjectPool(() =>
            {
                var b = Shapes.Ball("FoamBall", null, Vector3.zero, Vector3.one * 1.1f, ballColor, true);
                b.layer = 0;
                var rb = b.AddComponent<Rigidbody>();
                rb.mass = 0.6f; rb.drag = 0.1f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                var bump = b.AddComponent<Bumper>();
                bump.force = 9f; bump.upForce = 5f; bump.useSurfaceVelocity = true;
                return b;
            }, transform.parent);
        }

        void Update()
        {
            timer += Time.deltaTime;
            if (timer >= interval)
            {
                timer = 0f;
                var go = pool.Get(transform.position + transform.forward * 1.2f, Quaternion.identity);
                var rb = go.GetComponent<Rigidbody>();
                rb.velocity = transform.forward * speed + Vector3.up * 2f;
                rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 5f;
                live.Add((go, Time.time + 5f));
                AudioManager.Play3D(Sfx.Pop, transform.position, 0.8f, 0.6f);
                FX.Puff(transform.position + transform.forward * 1.3f, 5, 0.8f);
            }
            for (int i = live.Count - 1; i >= 0; i--)
            {
                if (live[i].go == null) { live.RemoveAt(i); continue; }
                if (Time.time > live[i].until || live[i].go.transform.position.y < -10f) { pool.Release(live[i].go); live.RemoveAt(i); }
            }
        }
    }

    /// <summary>Gentle bobbing and spinning for pickups and decorations.</summary>
    public class Bobber : MonoBehaviour
    {
        public float amplitude = 0.25f, speed = 2f, spin = 90f;
        Vector3 basePos;
        float off;
        void Start() { basePos = transform.localPosition; off = UnityEngine.Random.value * 10f; }
        void Update()
        {
            transform.localPosition = basePos + Vector3.up * Mathf.Sin((Time.time + off) * speed) * amplitude;
            if (spin != 0) transform.Rotate(0, spin * Time.deltaTime, 0, Space.World);
        }
    }

    /// <summary>Scrolls child stripes along the conveyor direction for a moving-belt look.</summary>
    public class ConveyorVisual : MonoBehaviour
    {
        public Vector3 direction = Vector3.forward;
        public float speed = 3f, length = 10f;
        readonly List<Transform> stripes = new List<Transform>();
        void Start() { foreach (Transform c in transform) stripes.Add(c); }
        void Update()
        {
            foreach (var s in stripes)
            {
                var p = s.localPosition + direction * speed * Time.deltaTime;
                float along = Vector3.Dot(p, direction);
                if (along > length * 0.5f) p -= direction * length;
                s.localPosition = p;
            }
        }
    }
}
