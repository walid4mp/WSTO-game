using UnityEngine;

namespace WSTO
{
    /// <summary>One frame of control intent, produced by a human or a bot brain.</summary>
    public struct BirdInput
    {
        public Vector3 move;     // world-space desired direction, magnitude 0..1
        public bool jump;        // pressed this frame
        public bool jumpHeld;
        public bool dive;        // pressed this frame
        public bool action;      // pressed this frame (prank / tag / interact)
        public bool sneak;       // held
    }

    public interface IBirdBrain
    {
        BirdInput Think(BirdAgent self, float dt);
    }

    /// <summary>Anything a bird can stand on that moves (platforms, rotators, conveyors).</summary>
    public interface IMovingSurface
    {
        Vector3 VelocityAt(Vector3 worldPoint);
    }

    /// <summary>Optional surface properties read from the ground collider.</summary>
    public class SurfaceTraits : MonoBehaviour
    {
        public float friction = 1f;     // < 1 = slippery
        public float bounce = 0f;       // > 0 = trampoline launch speed
        public Vector3 push;            // constant world push (conveyor)
        public float speedBoost = 0f;   // > 0 = boost pad
    }

    /// <summary>
    /// Rigidbody character controller tuned for funny, forgiving party-game movement.
    /// The body never rotates physically (so birds cannot get stuck on their side); tumbles are visual.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class BirdMotor : MonoBehaviour
    {
        public float runSpeed = 6.8f;
        public float sneakSpeed = 2.6f;
        public float groundAccel = 55f;
        public float airAccel = 20f;
        public float jumpSpeed = 9.6f;
        public float extraGravity = 16f;
        public float diveForward = 10f;
        public float diveUp = 3.5f;
        public float coyoteTime = 0.12f;
        public float jumpBuffer = 0.15f;
        public float maxFallSpeed = 30f;
        public float speedMultiplier = 1f;
        public bool controlsReversed;

        public Rigidbody Body { get; private set; }
        public bool Grounded { get; private set; }
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public Collider GroundCollider { get; private set; }
        public bool Diving { get; private set; }
        public bool Tumbling => tumbleTimer > 0f;
        public float AirTime { get; private set; }
        public Vector3 PlanarVelocity { get { var v = Body.velocity; v.y = 0; return v; } }
        public float LastLandImpact { get; private set; }
        public event System.Action<float> Landed;
        public event System.Action Jumped;
        public event System.Action Bounced;

        float lastGroundedTime = -10f, lastJumpPressed = -10f, diveTimer, tumbleTimer, slowTimer, slowFactor = 1f, boostTimer;
        Vector3 platformVel;
        float radius = 0.4f;
        bool wasGrounded;
        float bounceCooldown;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.constraints = RigidbodyConstraints.FreezeRotation;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Body.mass = 1f;
            Body.drag = 0f;
            Body.angularDrag = 0f;
            Body.useGravity = true;
        }

        public void SetRadius(float r) => radius = r;

        public void Knockback(Vector3 impulse, float tumbleSeconds)
        {
            Body.velocity = new Vector3(Body.velocity.x * 0.3f, Mathf.Max(0, Body.velocity.y), Body.velocity.z * 0.3f) + impulse;
            tumbleTimer = Mathf.Max(tumbleTimer, tumbleSeconds);
            Diving = false;
            Grounded = false;
        }

        public void Slow(float factor, float seconds) { slowFactor = factor; slowTimer = seconds; }
        public void Boost(float seconds) { boostTimer = Mathf.Max(boostTimer, seconds); }

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            Body.velocity = Vector3.zero;
            Body.position = pos;
            Body.rotation = rot;
            transform.SetPositionAndRotation(pos, rot);
            tumbleTimer = 0; diveTimer = 0; Diving = false;
        }

        public void Simulate(BirdInput input, float dt, bool allowControl)
        {
            if (bounceCooldown > 0) bounceCooldown -= dt;
            CheckGround();

            if (tumbleTimer > 0) tumbleTimer -= dt;
            if (slowTimer > 0) { slowTimer -= dt; if (slowTimer <= 0) slowFactor = 1f; }
            if (boostTimer > 0) boostTimer -= dt;

            var traits = GroundCollider != null ? GroundCollider.GetComponentInParent<SurfaceTraits>() : null;

            if (Grounded)
            {
                lastGroundedTime = Time.time;
                if (!wasGrounded)
                {
                    LastLandImpact = Mathf.Max(0f, -Body.velocity.y);
                    if (Diving) diveTimer = Mathf.Min(diveTimer, 0.35f); // belly slide a little
                    Landed?.Invoke(LastLandImpact);
                }
                AirTime = 0f;
            }
            else AirTime += dt;
            wasGrounded = Grounded;

            // trampolines
            if (traits != null && traits.bounce > 0f && Grounded && bounceCooldown <= 0f)
            {
                var v = Body.velocity; v.y = traits.bounce; Body.velocity = v;
                Grounded = false; bounceCooldown = 0.2f;
                Bounced?.Invoke();
            }
            if (traits != null && traits.speedBoost > 0f && Grounded) Boost(traits.speedBoost);

            bool control = allowControl && tumbleTimer <= 0f;
            Vector3 move = control ? input.move : Vector3.zero;
            if (controlsReversed) move = -move;
            if (move.sqrMagnitude > 1f) move.Normalize();

            if (input.jump) lastJumpPressed = Time.time;

            // dive
            if (Diving)
            {
                diveTimer -= dt;
                if (diveTimer <= 0f) Diving = false;
            }
            else if (control && input.dive)
            {
                Vector3 fwd = move.sqrMagnitude > 0.01f ? move.normalized : transform.forward;
                var v = Body.velocity;
                Vector3 planar = new Vector3(v.x, 0, v.z);
                Vector3 newPlanar = fwd * Mathf.Max(diveForward, planar.magnitude);
                Body.velocity = new Vector3(newPlanar.x, Mathf.Max(v.y * 0.5f, 0f) + diveUp, newPlanar.z);
                Diving = true; diveTimer = 0.75f;
            }

            // jump with coyote time and buffering
            if (control && !Diving && Time.time - lastJumpPressed <= jumpBuffer && Time.time - lastGroundedTime <= coyoteTime)
            {
                var v = Body.velocity;
                v.y = jumpSpeed;
                Body.velocity = v;
                lastJumpPressed = -10f; lastGroundedTime = -10f;
                Grounded = false;
                Jumped?.Invoke();
            }

            // horizontal movement
            float friction = traits != null ? traits.friction : 1f;
            float speed = (input.sneak ? sneakSpeed : runSpeed) * speedMultiplier * slowFactor * (boostTimer > 0 ? 1.45f : 1f);
            Vector3 target = move * speed;
            if (traits != null) target += traits.push;
            target += platformVel;
            Vector3 cur = Body.velocity; Vector3 planarCur = new Vector3(cur.x, 0, cur.z);
            float accel = Grounded ? groundAccel * Mathf.Lerp(0.08f, 1f, friction) : airAccel;
            if (Diving) accel = Grounded ? 6f : 2f;
            if (tumbleTimer > 0) accel = Grounded ? 8f : 0.5f;
            Vector3 targetPlanar = new Vector3(target.x, 0, target.z);
            Vector3 newPl = Vector3.MoveTowards(planarCur, targetPlanar, accel * dt);
            Body.velocity = new Vector3(newPl.x, cur.y, newPl.z);

            // better jump arc: extra gravity, shorter hops when jump released
            float g = extraGravity;
            if (Body.velocity.y > 0 && !input.jumpHeld && !Diving) g *= 1.8f;
            if (!Grounded) Body.AddForce(Vector3.down * g, ForceMode.Acceleration);
            else if (Body.velocity.y < 0) Body.AddForce(Vector3.down * 4f, ForceMode.Acceleration); // stick to slopes
            if (Body.velocity.y < -maxFallSpeed) { var v = Body.velocity; v.y = -maxFallSpeed; Body.velocity = v; }

            // face movement direction
            Vector3 face = control && move.sqrMagnitude > 0.01f ? move : (Diving ? new Vector3(Body.velocity.x, 0, Body.velocity.z) : Vector3.zero);
            if (face.sqrMagnitude > 0.01f)
            {
                var targetRot = Quaternion.LookRotation(face.normalized, Vector3.up);
                Body.MoveRotation(Quaternion.RotateTowards(Body.rotation, targetRot, 720f * dt));
            }
        }

        void CheckGround()
        {
            Vector3 origin = Body.position + Vector3.up * (radius + 0.05f);
            platformVel = Vector3.zero;
            if (Physics.SphereCast(origin, radius * 0.9f, Vector3.down, out var hit, 0.22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && Vector3.Angle(hit.normal, Vector3.up) < 55f && Body.velocity.y < 6f)
            {
                Grounded = true;
                GroundNormal = hit.normal;
                GroundCollider = hit.collider;
                var mover = hit.collider.GetComponentInParent<IMovingSurface>();
                if (mover != null) platformVel = mover.VelocityAt(hit.point);
            }
            else
            {
                Grounded = false;
                GroundNormal = Vector3.up;
                GroundCollider = null;
            }
        }
    }
}
