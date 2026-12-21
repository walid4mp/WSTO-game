using System.Collections.Generic;
using UnityEngine;
using WSTO.Logic;

namespace WSTO
{
    /// <summary>
    /// A bird in the world: identity, brain (human or bot), physics motor, procedural animator,
    /// respawning and funny reactions. Used by every game mode.
    /// </summary>
    public class BirdAgent : MonoBehaviour
    {
        public static readonly List<BirdAgent> All = new List<BirdAgent>();
        public const int BirdLayer = 2; // Ignore Raycast: keeps birds out of ground / camera casts

        public int Id;
        public string DisplayName;
        public bool IsBot;
        public bool IsLocalPlayer;
        public int Team = -1;
        public BirdDefinition Definition;
        public IBirdBrain Brain;
        public BirdMotor Motor { get; private set; }
        public BirdAnimator Anim { get; private set; }
        public BirdRig Rig { get; private set; }
        public BirdInput LastInput { get; private set; }

        public Vector3 RespawnPoint;
        public Quaternion RespawnRotation = Quaternion.identity;
        public float KillY = -6f;
        public bool ControlEnabled = true;
        public bool Frozen;              // e.g. countdown
        public bool Hidden;              // hide & seek
        public bool Eliminated;
        public int Falls;
        public int Score;
        public float Speed01 => Motor == null ? 0 : Mathf.Clamp01(Motor.PlanarVelocity.magnitude / Motor.runSpeed);

        public event System.Action<BirdAgent> FellOff;
        public event System.Action<BirdAgent, BirdAgent> Tackled; // (tackler, victim)

        float landPoseTimer, respawnTimer, emoteCooldown, airborneWhistleCooldown;
        bool falling;
        CapsuleCollider capsule;

        public static BirdAgent Spawn(Transform parent, BirdDefinition def, string hat, string eyes, string neck, Vector3 pos, Quaternion rot, string name, bool isBot)
        {
            var go = new GameObject("Bird_" + name);
            go.layer = BirdLayer;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var agent = go.AddComponent<BirdAgent>();
            agent.Setup(def, hat, eyes, neck, name, isBot);
            agent.RespawnPoint = pos;
            agent.RespawnRotation = rot;
            return agent;
        }

        void Setup(BirdDefinition def, string hat, string eyes, string neck, string name, bool isBot)
        {
            Definition = def;
            DisplayName = name;
            IsBot = isBot;
            var rb = gameObject.AddComponent<Rigidbody>();
            Motor = gameObject.AddComponent<BirdMotor>();
            Rig = BirdBuilder.Build(transform, def, hat, eyes, neck);
            foreach (Transform t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BirdLayer;
            Anim = gameObject.AddComponent<BirdAnimator>();
            Anim.Init(Rig);

            capsule = gameObject.AddComponent<CapsuleCollider>();
            capsule.radius = Rig.radius;
            capsule.height = Mathf.Max(Rig.height * 0.95f, capsule.radius * 2f + 0.1f);
            capsule.center = new Vector3(0, capsule.height * 0.5f, 0);
            capsule.sharedMaterial = FrictionlessMaterial;
            Motor.SetRadius(capsule.radius);
            // Bots are slightly varied so races feel alive; humans get the standard tuning.
            if (isBot) Motor.runSpeed *= Random.Range(0.9f, 1.02f);

            Motor.Landed += OnLanded;
            Motor.Jumped += () => { Anim.TriggerJump(); AudioManager.Play3D(Sfx.Jump, transform.position, 0.8f, def.voicePitch * Random.Range(0.95f, 1.05f)); };
            Motor.Bounced += () => { Anim.TriggerJump(); AudioManager.Play3D(Sfx.Boing, transform.position, 1f, Random.Range(0.9f, 1.2f)); };
            rb.position = transform.position;
        }

        static PhysicMaterial frictionless;
        static PhysicMaterial FrictionlessMaterial
        {
            get
            {
                if (frictionless == null)
                    frictionless = new PhysicMaterial("WSTO_Bird") { dynamicFriction = 0f, staticFriction = 0f, bounciness = 0.1f, frictionCombine = PhysicMaterialCombine.Minimum, bounceCombine = PhysicMaterialCombine.Average };
                return frictionless;
            }
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void ApplyCosmetics(string hat, string eyes, string neck)
        {
            Accessories.Apply(Rig, string.IsNullOrEmpty(hat) ? Definition.defaultHat : hat,
                string.IsNullOrEmpty(eyes) ? Definition.defaultEyes : eyes,
                string.IsNullOrEmpty(neck) ? Definition.defaultNeck : neck);
            CoroutineHost.Delay(0.05f, () => { if (this) foreach (Transform t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BirdLayer; });
        }

        void FixedUpdate()
        {
            if (Eliminated) return;
            float dt = Time.fixedDeltaTime;
            BirdInput input = default;
            if (Brain != null && !Frozen) input = Brain.Think(this, dt);
            LastInput = input;

            if (respawnTimer > 0f)
            {
                respawnTimer -= dt;
                if (respawnTimer <= 0f) Respawn();
                return;
            }

            if (Frozen)
            {
                Motor.Simulate(default, dt, false);
                return;
            }

            // Moving cancels non-dance emotes; a dance keeps going until you move.
            if (Anim.CurrentEmote != Emote.None && input.move.sqrMagnitude > 0.05f) Anim.StopEmote();

            Motor.Simulate(input, dt, ControlEnabled && !Hidden);

            if (transform.position.y < KillY && !falling) FallOff();
        }

        void Update()
        {
            if (Rig == null) return;
            if (emoteCooldown > 0) emoteCooldown -= Time.deltaTime;
            if (airborneWhistleCooldown > 0) airborneWhistleCooldown -= Time.deltaTime;
            if (landPoseTimer > 0) landPoseTimer -= Time.deltaTime;
            UpdatePose();

            if (!Motor.Grounded && Motor.Body.velocity.y < -14f && airborneWhistleCooldown <= 0f && Motor.AirTime > 0.6f)
            {
                airborneWhistleCooldown = 3f;
                AudioManager.Play3D(Sfx.FallWhistle, transform.position, 0.7f, Definition.voicePitch);
            }
        }

        void UpdatePose()
        {
            var a = Anim;
            a.Speed01 = Speed01;
            a.VerticalVelocity = Motor.Body.velocity.y;
            if (falling) { a.Pose = BirdPose.Fall; return; }
            if (Hidden) { a.Pose = BirdPose.Hidden; return; }
            if (Motor.Tumbling) { a.Pose = BirdPose.Tumble; return; }
            if (Motor.Diving) { a.Pose = BirdPose.Dive; return; }
            if (!Motor.Grounded && Motor.AirTime > 0.08f) { a.Pose = Motor.Body.velocity.y > 0 ? BirdPose.Jump : BirdPose.Fall; return; }
            if (a.CurrentEmote != Emote.None) { a.Pose = BirdPose.Emote; return; }
            if (landPoseTimer > 0) { a.Pose = BirdPose.Land; return; }
            if (LastInput.sneak && Speed01 > 0.02f) { a.Pose = BirdPose.Sneak; return; }
            if (LastInput.sneak) { a.Pose = BirdPose.Sneak; return; }
            if (Speed01 > 0.6f) a.Pose = BirdPose.Run;
            else if (Speed01 > 0.08f) a.Pose = BirdPose.Walk;
            else a.Pose = BirdPose.Idle;
        }

        void OnLanded(float impact)
        {
            if (impact < 2f) return;
            Anim.TriggerLand(impact);
            landPoseTimer = 0.12f;
            if (impact > 6f)
            {
                FX.Puff(transform.position + Vector3.up * 0.05f, Mathf.Clamp((int)impact, 4, 14), 1f);
                AudioManager.Play3D(Sfx.Land, transform.position, Mathf.Clamp01(impact / 18f), Random.Range(0.9f, 1.1f));
            }
            if (impact > 20f)
            {
                Anim.FlashExpression(Expression.Dizzy, 1.2f);
                AudioManager.Play3D(Sfx.Bonk, transform.position, 0.8f, Definition.voicePitch);
            }
        }

        public bool TryEmote(Emote e)
        {
            if (emoteCooldown > 0 || falling || Hidden) return false;
            if (!Motor.Grounded) return false;
            emoteCooldown = 0.3f;
            bool dance = e == Emote.DanceFlap || e == Emote.DanceHop || e == Emote.DanceSpin || e == Emote.DanceWaddle;
            Anim.PlayEmote(e, dance ? 0f : -1f);
            switch (e)
            {
                case Emote.Laugh: AudioManager.Play3D(Sfx.Laugh, transform.position, 1f, Definition.voicePitch); break;
                case Emote.Cry: AudioManager.Play3D(Sfx.Cry, transform.position, 1f, Definition.voicePitch); break;
                case Emote.Angry: AudioManager.Play3D(Sfx.Angry, transform.position, 1f, Definition.voicePitch); break;
                case Emote.Surprised: AudioManager.Play3D(Sfx.Surprise, transform.position, 1f, Definition.voicePitch); break;
                case Emote.Wave: AudioManager.Play3D(Sfx.Chirp, transform.position, 1f, Definition.voicePitch); break;
                case Emote.Victory: AudioManager.Play3D(Sfx.Cheer, transform.position, 1f, Definition.voicePitch); break;
                default: AudioManager.Play3D(Sfx.Chirp, transform.position, 0.8f, Definition.voicePitch * 1.1f); break;
            }
            return true;
        }

        public void Knock(Vector3 impulse, float tumbleSeconds, bool funnySound = true)
        {
            if (Eliminated) return;
            Hidden = false;
            Anim.StopEmote();
            Motor.Knockback(impulse, tumbleSeconds);
            if (funnySound) AudioManager.Play3D(Sfx.Squawk, transform.position, 1f, Definition.voicePitch * Random.Range(0.9f, 1.15f));
            FX.Puff(transform.position + Vector3.up * 0.6f, 6, 0.8f);
            if (IsLocalPlayer) Haptics.Tap();
        }

        void FallOff()
        {
            falling = true;
            Falls++;
            FX.Splash(new Vector3(transform.position.x, KillY + 1.5f, transform.position.z));
            AudioManager.Play3D(Sfx.Splash, transform.position, 1f, Random.Range(0.9f, 1.1f));
            FellOff?.Invoke(this);
            respawnTimer = 1.1f;
            if (IsLocalPlayer) Haptics.Tap();
        }

        public void Respawn()
        {
            falling = false;
            respawnTimer = 0f;
            Vector3 jitter = IsBot ? new Vector3(Random.Range(-1.2f, 1.2f), 0, Random.Range(-0.6f, 0.6f)) : Vector3.zero;
            Motor.Teleport(RespawnPoint + jitter + Vector3.up * 0.6f, RespawnRotation);
            FX.Puff(RespawnPoint + Vector3.up * 0.5f, 10, 1.2f);
            Anim.FlashExpression(Expression.Surprised, 0.8f);
        }

        public void SetEliminated(bool value)
        {
            Eliminated = value;
            Motor.Body.isKinematic = value;
            gameObject.SetActive(!value);
        }

        void OnCollisionEnter(Collision c)
        {
            var other = c.collider.GetComponentInParent<BirdAgent>();
            if (other == null || other == this) return;
            // Dive tackles knock the other bird over. Harmless and hilarious.
            if (Motor.Diving && Motor.PlanarVelocity.magnitude > 5f && !other.Motor.Tumbling)
            {
                Vector3 dir = (other.transform.position - transform.position); dir.y = 0;
                other.Knock(dir.normalized * 7f + Vector3.up * 5f, 1.1f);
                Tackled?.Invoke(this, other);
                AudioManager.Play3D(Sfx.Bonk, transform.position, 1f, 1f);
            }
            else if (c.relativeVelocity.magnitude > 6f)
            {
                AudioManager.Play3D(Sfx.Bump, transform.position, 0.6f, Random.Range(0.9f, 1.2f));
            }
        }
    }
}
