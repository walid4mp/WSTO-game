using System.Collections.Generic;
using UnityEngine;

namespace WSTO
{
    /// <summary>Shared helpers for bot brains (obstacle sensing, stuck detection, personality).</summary>
    public abstract class BotBrainBase : IBirdBrain
    {
        protected float skill;           // 0 = clumsy, 1 = sharp
        protected float reaction;        // seconds of hesitation
        protected float stuckTimer, stuckCheckTimer;
        protected Vector3 lastPos;
        protected float jumpCooldown;
        protected float chaosTimer;

        protected BotBrainBase(float skill)
        {
            this.skill = Mathf.Clamp01(skill);
            reaction = Mathf.Lerp(0.35f, 0.08f, this.skill);
            chaosTimer = Random.Range(3f, 8f);
        }

        public abstract BirdInput Think(BirdAgent self, float dt);

        protected static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        protected static Vector3 Toward(BirdAgent self, Vector3 target, float slowRadius = 0.6f)
        {
            Vector3 d = Flat(target - self.transform.position);
            float m = d.magnitude;
            if (m < 0.05f) return Vector3.zero;
            return d / m * Mathf.Clamp01(m / slowRadius);
        }

        /// <summary>True if a bumper / obstacle is just ahead at body height.</summary>
        protected static bool ObstacleAhead(BirdAgent self, Vector3 dir, float dist = 2.2f)
        {
            if (dir.sqrMagnitude < 0.01f) return false;
            Vector3 o = self.transform.position + Vector3.up * 0.55f;
            if (Physics.SphereCast(o, 0.3f, dir.normalized, out var hit, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<Bumper>() != null || hit.normal.y < 0.4f;
            return false;
        }

        /// <summary>True if there is no ground a little ahead (gap or edge).</summary>
        protected static bool GapAhead(BirdAgent self, Vector3 dir, float dist = 1.4f)
        {
            if (dir.sqrMagnitude < 0.01f) return false;
            Vector3 o = self.transform.position + dir.normalized * dist + Vector3.up * 0.5f;
            return !Physics.Raycast(o, Vector3.down, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        protected bool UpdateStuck(BirdAgent self, float dt, bool wantsToMove)
        {
            stuckCheckTimer += dt;
            if (stuckCheckTimer >= 1f)
            {
                stuckCheckTimer = 0;
                if (wantsToMove && (self.transform.position - lastPos).sqrMagnitude < 0.25f) stuckTimer += 1f; else stuckTimer = 0;
                lastPos = self.transform.position;
            }
            return stuckTimer >= 2f;
        }
    }

    /// <summary>Follows the race waypoints, times jumps onto moving platforms, bounces on mushrooms.</summary>
    public class RaceBotBrain : BotBrainBase
    {
        readonly RaceTrack track;
        int index;
        float lateral;
        float hesitate;
        public int WaypointIndex => index;

        public RaceBotBrain(RaceTrack track, float skill) : base(skill)
        {
            this.track = track;
            PickLateral();
        }

        public void ResetTo(int wp) { index = Mathf.Clamp(wp, 0, track.waypoints.Count - 1); stuckTimer = 0; PickLateral(); }

        void PickLateral()
        {
            var wp = track.waypoints[Mathf.Clamp(index, 0, track.waypoints.Count - 1)];
            lateral = Random.Range(-wp.lateral, wp.lateral);
        }

        public override BirdInput Think(BirdAgent self, float dt)
        {
            var input = new BirdInput { jumpHeld = true };
            if (index >= track.waypoints.Count) { input.move = Toward(self, track.podium); return input; }
            if (jumpCooldown > 0) jumpCooldown -= dt;
            var wp = track.waypoints[index];
            Vector3 pos = self.transform.position;
            var motor = self.Motor;

            // fell below a section with a retry point (e.g. missed a mushroom)
            if (wp.retryIndex >= 0 && motor.Grounded && pos.y < wp.pos.y - 2.5f && index != wp.retryIndex) { ResetTo(wp.retryIndex); return input; }

            switch (wp.kind)
            {
                case WaypointKind.Run:
                {
                    Vector3 target = wp.pos + new Vector3(lateral, 0, 0);
                    input.move = Toward(self, target, 0.3f);
                    if (pos.z > wp.pos.z - 1f && Mathf.Abs(pos.y - wp.pos.y) < 3f) Advance();
                    break;
                }
                case WaypointKind.Bounce:
                {
                    input.move = Toward(self, wp.pos, 0.2f);
                    float d = Flat(wp.pos - pos).magnitude;
                    if (motor.Grounded && d < 2.4f && pos.y < wp.pos.y - 0.2f && jumpCooldown <= 0) { input.jump = true; jumpCooldown = 0.4f; }
                    if (pos.y > wp.pos.y + 1.2f || (pos.z > wp.pos.z + 0.5f && pos.y > wp.pos.y - 0.5f)) Advance();
                    break;
                }
                case WaypointKind.Platform:
                {
                    Vector3 target = wp.platform != null ? wp.platform.position : wp.pos;
                    bool onTarget = wp.platform != null ? motor.GroundCollider != null && motor.GroundCollider.transform == wp.platform : pos.z > wp.pos.z - 2f && motor.Grounded;
                    if (onTarget)
                    {
                        input.move = Toward(self, new Vector3(target.x, pos.y, target.z), 0.8f) * 0.6f;
                        if (wp.platform == null || Flat(target - pos).magnitude < 1.2f) Advance();
                        break;
                    }
                    if (motor.Grounded)
                    {
                        float stopZ = wp.waitZ - 0.9f;
                        Vector3 dir = new Vector3(Mathf.Clamp(target.x - pos.x, -1f, 1f), 0, pos.z < stopZ ? 1f : 0f);
                        input.move = dir.sqrMagnitude > 1f ? dir.normalized : dir;
                        bool aligned = wp.platform == null || Mathf.Abs(target.x - pos.x) < Mathf.Lerp(0.9f, 1.4f, skill);
                        if (pos.z >= stopZ - 0.4f && aligned)
                        {
                            hesitate += dt;
                            if (hesitate > reaction && jumpCooldown <= 0)
                            {
                                input.jump = true; jumpCooldown = 0.6f; hesitate = 0;
                                input.move = Toward(self, target, 0.1f);
                            }
                        }
                    }
                    else input.move = Toward(self, target, 0.2f); // steer in the air
                    break;
                }
            }

            // generic reactions
            if (motor.Grounded && jumpCooldown <= 0 && wp.kind == WaypointKind.Run)
            {
                if (ObstacleAhead(self, input.move) && Random.value < Mathf.Lerp(0.04f, 0.2f, skill)) { input.jump = true; jumpCooldown = 0.5f; }
                else if (GapAhead(self, input.move, 1.1f)) { input.jump = true; jumpCooldown = 0.5f; }
            }
            // a little chaos: random dives keep bots funny and beatable
            chaosTimer -= dt;
            if (chaosTimer <= 0f)
            {
                chaosTimer = Random.Range(4f, 10f);
                if (motor.Grounded && wp.kind == WaypointKind.Run && !GapAhead(self, input.move, 3f)) input.dive = Random.value < 0.6f;
            }
            if (UpdateStuck(self, dt, input.move.sqrMagnitude > 0.1f))
            {
                input.jump = true;
                if (stuckTimer > 6f) { self.Respawn(); stuckTimer = 0; }
            }
            return input;
        }

        void Advance()
        {
            index++;
            PickLateral();
            hesitate = 0;
        }
    }

    /// <summary>Hangs out in the party room: wanders, dances, bounces and reacts to the player.</summary>
    public class LobbyBotBrain : BotBrainBase
    {
        readonly PartyRoomLayout layout;
        Vector3 target;
        float stateTimer;
        bool dancing;

        public LobbyBotBrain(PartyRoomLayout layout) : base(Random.value)
        {
            this.layout = layout;
            target = Rand.Pick(layout.wanderPoints);
            stateTimer = Random.Range(2f, 6f);
        }

        public override BirdInput Think(BirdAgent self, float dt)
        {
            var input = new BirdInput { jumpHeld = true };
            stateTimer -= dt;
            if (jumpCooldown > 0) jumpCooldown -= dt;

            // join a dance battle if the player is dancing nearby
            BirdAgent player = null;
            foreach (var b in BirdAgent.All) if (b.IsLocalPlayer) { player = b; break; }
            if (player != null && player.Anim.CurrentEmote >= Emote.DanceWaddle && player.Anim.CurrentEmote <= Emote.DanceHop
                && (player.transform.position - self.transform.position).sqrMagnitude < 64f && !dancing)
            {
                dancing = self.TryEmote((Emote)Random.Range((int)Emote.DanceWaddle, (int)Emote.DanceHop + 1));
                stateTimer = Random.Range(3f, 6f);
                self.Anim.LookTarget = player.Rig.head.position;
            }

            if (dancing)
            {
                if (stateTimer <= 0f || self.Anim.CurrentEmote == Emote.None) { dancing = false; self.Anim.StopEmote(); NewTarget(); }
                return input;
            }

            input.move = Toward(self, target, 1f) * 0.75f;
            if (Flat(target - self.transform.position).magnitude < 1.2f || stateTimer <= 0f)
            {
                // arrived: maybe dance, maybe emote, maybe just pick a new spot
                if (layout.danceFloor.Contains(self.transform.position) && Random.value < 0.7f)
                {
                    dancing = self.TryEmote((Emote)Random.Range((int)Emote.DanceWaddle, (int)Emote.DanceHop + 1));
                    stateTimer = Random.Range(4f, 9f);
                }
                else
                {
                    if (Random.value < 0.4f) self.TryEmote((Emote)Random.Range((int)Emote.Wave, (int)Emote.Surprised + 1));
                    NewTarget();
                }
            }
            if (self.Motor.Grounded && jumpCooldown <= 0 && Random.value < 0.004f) { input.jump = true; jumpCooldown = 1f; }
            if (UpdateStuck(self, dt, input.move.sqrMagnitude > 0.1f)) { input.jump = true; NewTarget(); }
            return input;
        }

        void NewTarget()
        {
            target = Rand.Pick(layout.wanderPoints) + new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-2f, 2f));
            stateTimer = Random.Range(5f, 10f);
        }
    }

    /// <summary>Hider: runs to a free hiding spot during the countdown and keeps still (mostly).</summary>
    public class HiderBotBrain : BotBrainBase
    {
        readonly HideSeekLayout layout;
        HideSpot spot;
        float fidget;
        public bool Found;

        public HiderBotBrain(HideSeekLayout layout, float skill) : base(skill) { this.layout = layout; fidget = Random.Range(8f, 20f); }

        public override BirdInput Think(BirdAgent self, float dt)
        {
            var input = new BirdInput { jumpHeld = true };
            if (Found) return input;
            if (spot == null) spot = PickSpot(self);
            Vector3 d = Flat(spot.Center - self.transform.position);
            if (d.magnitude > 0.5f)
            {
                input.move = Toward(self, spot.Center, 0.4f);
                input.sneak = d.magnitude < 3f;
                if (UpdateStuck(self, dt, true)) { input.jump = true; if (stuckTimer > 4f) { spot = PickSpot(self); stuckTimer = 0; } }
            }
            else
            {
                input.sneak = true;
                // nervous birds sometimes can't help peeking out
                fidget -= dt * (1f + self.Definition.idleJitter * 2f) * (1.2f - skill);
                if (fidget <= 0f)
                {
                    fidget = Random.Range(10f, 25f);
                    if (Random.value < 0.35f) spot = PickSpot(self);
                }
            }
            return input;
        }

        HideSpot PickSpot(BirdAgent self)
        {
            HideSpot best = null; float bestScore = float.MaxValue;
            foreach (var s in layout.spots)
            {
                int others = 0;
                foreach (var b in s.inside) if (b != self) others++;
                float score = others * 50f + Random.Range(0f, 30f);
                if (score < bestScore) { bestScore = score; best = s; }
            }
            return best;
        }
    }

    /// <summary>Seeker: patrols hiding spots, chases visible birds, and tags (action) when close.</summary>
    public class SeekerBotBrain : BotBrainBase
    {
        readonly HideSeekLayout layout;
        readonly System.Func<BirdAgent, bool> isHuntable;
        Vector3 target;
        BirdAgent chasing;
        float searchTimer;

        public SeekerBotBrain(HideSeekLayout layout, float skill, System.Func<BirdAgent, bool> isHuntable) : base(skill)
        {
            this.layout = layout; this.isHuntable = isHuntable;
            target = Rand.Pick(layout.spots).Center;
        }

        public override BirdInput Think(BirdAgent self, float dt)
        {
            var input = new BirdInput { jumpHeld = true };
            Vector3 eye = self.transform.position + Vector3.up * 1.1f;

            if (chasing == null || !isHuntable(chasing))
            {
                chasing = null;
                foreach (var b in BirdAgent.All)
                {
                    if (b == self || !isHuntable(b) || b.Hidden) continue;
                    Vector3 to = b.transform.position + Vector3.up * 0.6f - eye;
                    if (to.magnitude > 14f) continue;
                    if (Vector3.Dot(self.transform.forward, to.normalized) < -0.2f) continue;
                    if (!Physics.Raycast(eye, to.normalized, to.magnitude - 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { chasing = b; break; }
                }
            }

            if (chasing != null)
            {
                input.move = Toward(self, chasing.transform.position, 0.1f);
                float d = Flat(chasing.transform.position - self.transform.position).magnitude;
                if (d < 2f) input.action = true;
                else if (d < 5f && self.Motor.Grounded && Random.value < 0.02f * (1 + skill)) input.dive = true;
            }
            else
            {
                input.move = Toward(self, target, 0.5f) * 0.85f;
                if (Flat(target - self.transform.position).magnitude < 1.8f)
                {
                    searchTimer += dt;
                    input.action = searchTimer > 0.3f && searchTimer < 0.5f; // peck the bush
                    if (searchTimer > 1.1f)
                    {
                        searchTimer = 0;
                        target = Random.value < 0.75f ? Rand.Pick(layout.spots).Center : Rand.Pick(layout.patrol);
                    }
                }
            }
            if (UpdateStuck(self, dt, input.move.sqrMagnitude > 0.1f)) { input.jump = true; target = Rand.Pick(layout.patrol); }
            return input;
        }
    }

    /// <summary>Prank War bot: grabs prank boxes and uses them on the other team.</summary>
    public class PrankBotBrain : BotBrainBase
    {
        readonly PrankWarMode mode;
        Vector3 wander;
        float wanderTimer;

        public PrankBotBrain(PrankWarMode mode, float skill) : base(skill) { this.mode = mode; }

        public override BirdInput Think(BirdAgent self, float dt)
        {
            var input = new BirdInput { jumpHeld = true };
            var item = mode.ItemOf(self);
            if (item == PrankItem.None)
            {
                var box = mode.NearestBox(self.transform.position);
                if (box.HasValue) input.move = Toward(self, box.Value, 0.2f);
                else Wander(self, dt, ref input);
            }
            else
            {
                var enemy = mode.NearestEnemy(self);
                if (enemy != null)
                {
                    float d = Flat(enemy.transform.position - self.transform.position).magnitude;
                    float range = PrankWarMode.RangeOf(item);
                    input.move = d > range * 0.7f ? Toward(self, enemy.transform.position, 0.3f) : Vector3.zero;
                    if (d < range && Random.value < Mathf.Lerp(0.05f, 0.25f, skill)) input.action = true;
                    if (input.move == Vector3.zero) input.move = Toward(self, enemy.transform.position, 0.1f) * 0.15f; // turn to face
                }
                else Wander(self, dt, ref input);
            }
            if (jumpCooldown > 0) jumpCooldown -= dt;
            if (self.Motor.Grounded && jumpCooldown <= 0 && ObstacleAhead(self, input.move, 1.2f)) { input.jump = true; jumpCooldown = 0.6f; }
            if (UpdateStuck(self, dt, input.move.sqrMagnitude > 0.1f)) input.jump = true;
            return input;
        }

        void Wander(BirdAgent self, float dt, ref BirdInput input)
        {
            wanderTimer -= dt;
            if (wanderTimer <= 0f) { wanderTimer = Random.Range(2f, 4f); wander = new Vector3(Random.Range(-15f, 15f), 0, Random.Range(-11f, 11f)); }
            input.move = Toward(self, wander, 1f) * 0.8f;
        }
    }

    /// <summary>Does nothing: used for frozen or eliminated birds.</summary>
    public class IdleBrain : IBirdBrain
    {
        public BirdInput Think(BirdAgent self, float dt) => default;
    }
}
