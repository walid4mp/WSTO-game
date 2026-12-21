using UnityEngine;

namespace WSTO
{
    public enum BirdPose { Idle, Walk, Run, Jump, Fall, Land, Sneak, Dive, Tumble, Emote, Hidden, Swim }

    public enum Expression { Neutral, Happy, Sad, Angry, Surprised, Dizzy, Sleepy, Laugh }

    public enum Emote
    {
        None, Wave, Laugh, Cry, Angry, Surprised, DanceWaddle, DanceSpin, DanceFlap, DanceHop, Victory, Defeat, PrankHit
    }

    /// <summary>
    /// Fully procedural animation for the generated bird rig: locomotion, jumps, falls, squash and
    /// stretch, emotes, dances and facial expressions. No animation clips are required.
    /// </summary>
    public class BirdAnimator : MonoBehaviour
    {
        public BirdRig Rig { get; private set; }
        public BirdPose Pose = BirdPose.Idle;
        public float Speed01;            // 0..1 horizontal speed
        public float VerticalVelocity;
        public Expression BaseExpression = Expression.Neutral;
        public Emote CurrentEmote { get; private set; }
        public float EmoteTime { get; private set; }
        public bool EmoteLooping { get; private set; }
        public Vector3 LookTarget;       // world point the eyes follow (zero = forward)

        float t, walkPhase, blinkTimer = 2f, blink, squash = 1f, squashVel, landTimer, tumbleSpin, emoteLength;
        Expression expr, emoteExpr;
        bool hasEmoteExpr;
        float exprOverrideUntil;
        Expression exprOverride;
        float jitter;
        float fxTimer;

        public void Init(BirdRig rig)
        {
            Rig = rig;
            jitter = rig.def.idleJitter;
            t = Random.value * 10f;
        }

        public void PlayEmote(Emote e, float duration = -1f)
        {
            CurrentEmote = e;
            EmoteTime = 0f;
            EmoteLooping = duration == 0f;
            emoteLength = duration > 0 ? duration : DefaultLength(e);
            hasEmoteExpr = true;
            switch (e)
            {
                case Emote.Laugh: emoteExpr = Expression.Laugh; break;
                case Emote.Cry: emoteExpr = Expression.Sad; break;
                case Emote.Angry: emoteExpr = Expression.Angry; break;
                case Emote.Surprised: emoteExpr = Expression.Surprised; break;
                case Emote.Defeat: emoteExpr = Expression.Dizzy; break;
                case Emote.PrankHit: emoteExpr = Expression.Dizzy; break;
                case Emote.Victory: emoteExpr = Expression.Happy; break;
                default: emoteExpr = Expression.Happy; break;
            }
        }

        public void StopEmote() { CurrentEmote = Emote.None; hasEmoteExpr = false; }

        public void FlashExpression(Expression e, float seconds) { exprOverride = e; exprOverrideUntil = Time.time + seconds; }

        public void TriggerLand(float impact)
        {
            squashVel -= Mathf.Clamp(impact * 0.08f, 0.5f, 3.5f);
            landTimer = 0.25f;
        }

        public void TriggerJump() { squashVel += 2.5f; }

        static float DefaultLength(Emote e)
        {
            switch (e)
            {
                case Emote.Wave: return 1.6f;
                case Emote.Laugh: return 2.2f;
                case Emote.Cry: return 2.6f;
                case Emote.Angry: return 1.8f;
                case Emote.Surprised: return 1.2f;
                case Emote.Victory: return 3f;
                case Emote.Defeat: return 3f;
                case Emote.PrankHit: return 1.4f;
                default: return 4f; // dances
            }
        }

        void LateUpdate()
        {
            if (Rig == null) return;
            float dt = Time.deltaTime;
            t += dt;

            if (CurrentEmote != Emote.None)
            {
                EmoteTime += dt;
                if (!EmoteLooping && EmoteTime > emoteLength) StopEmote();
            }

            // squash & stretch spring
            float k = 120f, damp = 12f;
            squashVel += (1f - squash) * k * dt - squashVel * damp * dt;
            squash += squashVel * dt;
            squash = Mathf.Clamp(squash, 0.55f, 1.5f);
            if (landTimer > 0) landTimer -= dt;

            // expression resolution
            if (Time.time < exprOverrideUntil) expr = exprOverride;
            else if (hasEmoteExpr && CurrentEmote != Emote.None) expr = emoteExpr;
            else if (Pose == BirdPose.Tumble) expr = Expression.Dizzy;
            else if (Pose == BirdPose.Fall && VerticalVelocity < -12f) expr = Expression.Surprised;
            else expr = BaseExpression;

            ResetPose();
            switch (Pose)
            {
                case BirdPose.Idle: AnimIdle(); break;
                case BirdPose.Walk: AnimLocomotion(0.55f); break;
                case BirdPose.Run: AnimLocomotion(1f); break;
                case BirdPose.Sneak: AnimSneak(); break;
                case BirdPose.Jump: AnimAir(true); break;
                case BirdPose.Fall: AnimAir(false); break;
                case BirdPose.Land: AnimIdle(); break;
                case BirdPose.Dive: AnimDive(); break;
                case BirdPose.Tumble: AnimTumble(dt); break;
                case BirdPose.Emote: AnimEmote(); break;
                case BirdPose.Hidden: AnimHidden(); break;
                case BirdPose.Swim: AnimSwim(); break;
            }
            if (Pose != BirdPose.Tumble) tumbleSpin = Mathf.MoveTowardsAngle(tumbleSpin, 0, 720 * dt);

            // apply squash to the whole visual (volume preserving)
            float sx = 1f / Mathf.Sqrt(squash);
            Rig.visual.localScale = new Vector3(sx, squash, sx);

            AnimFace(dt);
        }

        void ResetPose()
        {
            Rig.visual.localPosition = Vector3.zero;
            Rig.visual.localRotation = Quaternion.identity;
            Rig.body.localPosition = Rig.bodyBase;
            Rig.body.localRotation = Quaternion.identity;
            Rig.head.localPosition = Rig.headBase;
            Rig.head.localRotation = Quaternion.identity;
            Rig.wingL.localRotation = Quaternion.identity;
            Rig.wingR.localRotation = Quaternion.identity;
            Rig.tail.localRotation = Quaternion.identity;
            Rig.legL.localRotation = Quaternion.identity;
            Rig.legR.localRotation = Quaternion.identity;
            Rig.legL.localPosition = Rig.legLBase;
            Rig.legR.localPosition = Rig.legRBase;
            Rig.beakLower.localRotation = Quaternion.identity;
        }

        void Wings(float l, float r, float fwd = 0f)
        {
            Rig.wingL.localRotation = Quaternion.Euler(fwd, 0, -l);
            Rig.wingR.localRotation = Quaternion.Euler(fwd, 0, r);
        }

        void AnimIdle()
        {
            float breathe = Mathf.Sin(t * 2.2f);
            Rig.body.localPosition = Rig.bodyBase + Vector3.up * breathe * 0.015f;
            Rig.head.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 4f, Mathf.Sin(t * 0.43f) * 22f, Mathf.Sin(t * 0.9f) * 5f);
            Rig.tail.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 3f) * 8f, 0);
            Wings(4 + breathe * 3, 4 + breathe * 3);
            if (jitter > 0)
            {
                Rig.visual.localPosition = new Vector3(Mathf.Sin(t * 47f), 0, Mathf.Cos(t * 53f)) * 0.012f * jitter;
                Rig.head.localRotation *= Quaternion.Euler(0, Mathf.Sin(t * 9f) * 25f * jitter, 0);
            }
            if (Rig.def.eyelidRest > 0.3f) Rig.head.localRotation *= Quaternion.Euler(10 + Mathf.Sin(t * 0.5f) * 8f, 0, Mathf.Sin(t * 0.35f) * 10f);
        }

        void AnimLocomotion(float intensity)
        {
            float speed = Mathf.Lerp(7f, 15f, Speed01);
            walkPhase += Time.deltaTime * speed;
            float s = Mathf.Sin(walkPhase), c = Mathf.Cos(walkPhase);
            float amp = Mathf.Lerp(0.4f, 1f, Speed01) * intensity;
            // waddle: roll side to side, bounce on each step
            Rig.visual.localRotation = Quaternion.Euler(Speed01 * 10f * intensity, 0, s * 9f * amp);
            Rig.visual.localPosition = Vector3.up * Mathf.Abs(c) * 0.08f * amp;
            Rig.legL.localRotation = Quaternion.Euler(s * 40f * amp, 0, 0);
            Rig.legR.localRotation = Quaternion.Euler(-s * 40f * amp, 0, 0);
            Rig.head.localRotation = Quaternion.Euler(-c * 6f * amp, 0, -s * 6f * amp);
            Rig.head.localPosition = Rig.headBase + Vector3.forward * Mathf.Abs(s) * 0.05f * amp;
            float flap = intensity > 0.8f ? 25f + Mathf.Sin(walkPhase * 2f) * 25f : 10f + s * 6f;
            Wings(flap, flap, -10f * amp);
            Rig.tail.localRotation = Quaternion.Euler(-10f * amp, s * 18f, 0);
        }

        void AnimSneak()
        {
            walkPhase += Time.deltaTime * Mathf.Lerp(3f, 7f, Speed01);
            float s = Mathf.Sin(walkPhase);
            Rig.visual.localPosition = Vector3.down * 0.12f;
            Rig.body.localRotation = Quaternion.Euler(18f, 0, 0);
            Rig.head.localPosition = Rig.headBase + new Vector3(0, -0.08f, 0.08f);
            Rig.head.localRotation = Quaternion.Euler(-12f, Mathf.Sin(t * 1.7f) * 35f, 0);
            Rig.legL.localRotation = Quaternion.Euler(s * 30f * Speed01 - 20f, 0, 0);
            Rig.legR.localRotation = Quaternion.Euler(-s * 30f * Speed01 - 20f, 0, 0);
            Wings(-5f, -5f, 20f);
        }

        void AnimAir(bool rising)
        {
            float flap = Mathf.Sin(t * (rising ? 20f : 28f));
            float raise = rising ? 70f : 95f;
            Wings(raise + flap * 35f, raise + flap * 35f);
            Rig.legL.localRotation = Quaternion.Euler(rising ? -25f : 20f + flap * 15f, 0, 0);
            Rig.legR.localRotation = Quaternion.Euler(rising ? -25f : 20f - flap * 15f, 0, 0);
            Rig.head.localRotation = Quaternion.Euler(rising ? -10f : 12f, 0, 0);
            Rig.tail.localRotation = Quaternion.Euler(rising ? 20f : -25f, flap * 10f, 0);
            if (!rising && VerticalVelocity < -8f)
            {
                // panicked flailing
                Rig.visual.localRotation = Quaternion.Euler(Mathf.Sin(t * 13f) * 8f, 0, Mathf.Cos(t * 11f) * 12f);
                Wings(110 + flap * 50f, 110 - flap * 50f);
            }
        }

        void AnimDive()
        {
            Rig.visual.localPosition = Vector3.up * 0.15f;
            Rig.visual.localRotation = Quaternion.Euler(75f, 0, 0);
            Wings(-15f, -15f, -30f);
            Rig.legL.localRotation = Quaternion.Euler(70f, 0, 0);
            Rig.legR.localRotation = Quaternion.Euler(70f, 0, 0);
            Rig.head.localRotation = Quaternion.Euler(-50f, 0, 0);
        }

        void AnimTumble(float dt)
        {
            tumbleSpin += dt * 900f;
            Rig.visual.localPosition = Vector3.up * Rig.bodyY;
            Rig.visual.localRotation = Quaternion.Euler(tumbleSpin, tumbleSpin * 0.37f, 0) * Quaternion.Euler(0, 0, 0);
            Rig.visual.localPosition -= Rig.visual.localRotation * (Vector3.up * Rig.bodyY);
            float f = Mathf.Sin(t * 30f);
            Wings(120 + f * 40, 120 - f * 40);
            Rig.legL.localRotation = Quaternion.Euler(f * 50f, 0, 0);
            Rig.legR.localRotation = Quaternion.Euler(-f * 50f, 0, 0);
            fxTimer -= dt;
            if (fxTimer <= 0) { fxTimer = 0.25f; FX.Stars(Rig.head.position + Vector3.up * 0.4f, 2); }
        }

        void AnimHidden()
        {
            Rig.visual.localPosition = Vector3.down * 0.35f;
            Rig.body.localRotation = Quaternion.Euler(10f, 0, 0);
            Rig.head.localPosition = Rig.headBase + Vector3.down * 0.12f;
            Rig.head.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 0.9f) * 30f, 0);
            Wings(-10f, -10f, 10f);
        }

        void AnimSwim()
        {
            float s = Mathf.Sin(t * 6f);
            Rig.visual.localPosition = Vector3.down * Rig.bodyY * 0.6f;
            Rig.visual.localRotation = Quaternion.Euler(0, 0, s * 6f);
            Wings(40 + s * 30, 40 - s * 30);
        }

        void AnimEmote()
        {
            float e = EmoteTime;
            switch (CurrentEmote)
            {
                case Emote.Wave:
                    Wings(15f, 150f + Mathf.Sin(e * 14f) * 25f);
                    Rig.head.localRotation = Quaternion.Euler(0, 0, -10f);
                    break;
                case Emote.Laugh:
                {
                    float shake = Mathf.Sin(e * 30f);
                    Rig.body.localRotation = Quaternion.Euler(-10f + shake * 6f, 0, 0);
                    Rig.head.localRotation = Quaternion.Euler(-25f + shake * 10f, 0, 0);
                    Rig.beakLower.localRotation = Quaternion.Euler(20f + shake * 15f, 0, 0);
                    Wings(30 + shake * 20f, 30 - shake * 20f, -20f);
                    Rig.visual.localPosition = Vector3.up * Mathf.Abs(shake) * 0.05f;
                    break;
                }
                case Emote.Cry:
                {
                    Rig.head.localRotation = Quaternion.Euler(25f, 0, Mathf.Sin(e * 3f) * 6f);
                    Rig.body.localRotation = Quaternion.Euler(10f, 0, 0);
                    Wings(-5f, 60f + Mathf.Sin(e * 6f) * 10f, 60f);
                    Rig.beakLower.localRotation = Quaternion.Euler(12f + Mathf.Sin(e * 18f) * 6f, 0, 0);
                    fxTimer -= Time.deltaTime;
                    if (fxTimer <= 0) { fxTimer = 0.12f; FX.Tears(Rig.eyeL.position + Rig.root.forward * 0.05f, 1); FX.Tears(Rig.eyeR.position + Rig.root.forward * 0.05f, 1); }
                    break;
                }
                case Emote.Angry:
                {
                    float stomp = Mathf.Abs(Mathf.Sin(e * 10f));
                    Rig.legL.localRotation = Quaternion.Euler(-stomp * 40f, 0, 0);
                    Rig.visual.localPosition = Vector3.up * stomp * 0.06f;
                    Rig.visual.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(e * 25f) * 4f);
                    Wings(70f + stomp * 20f, 70f + stomp * 20f, -40f);
                    Rig.beakLower.localRotation = Quaternion.Euler(stomp * 25f, 0, 0);
                    fxTimer -= Time.deltaTime;
                    if (fxTimer <= 0) { fxTimer = 0.2f; FX.Anger(Rig.head.position + Vector3.up * 0.5f); }
                    break;
                }
                case Emote.Surprised:
                {
                    float jump = e < 0.35f ? Mathf.Sin(e / 0.35f * Mathf.PI) : 0f;
                    Rig.visual.localPosition = Vector3.up * jump * 0.45f;
                    Wings(130f, 130f);
                    Rig.head.localPosition = Rig.headBase + Vector3.up * 0.1f;
                    Rig.beakLower.localRotation = Quaternion.Euler(30f, 0, 0);
                    break;
                }
                case Emote.DanceWaddle:
                {
                    float b = e * 8f;
                    Rig.visual.localRotation = Quaternion.Euler(0, Mathf.Sin(b * 0.5f) * 30f, Mathf.Sin(b) * 15f);
                    Rig.visual.localPosition = new Vector3(Mathf.Sin(b * 0.5f) * 0.1f, Mathf.Abs(Mathf.Cos(b)) * 0.1f, 0);
                    Wings(40 + Mathf.Sin(b) * 40, 40 - Mathf.Sin(b) * 40);
                    Rig.tail.localRotation = Quaternion.Euler(0, Mathf.Sin(b * 2f) * 35f, 0);
                    Rig.legL.localRotation = Quaternion.Euler(Mathf.Max(0, Mathf.Sin(b)) * -40f, 0, 0);
                    Rig.legR.localRotation = Quaternion.Euler(Mathf.Max(0, -Mathf.Sin(b)) * -40f, 0, 0);
                    break;
                }
                case Emote.DanceSpin:
                {
                    Rig.visual.localRotation = Quaternion.Euler(0, e * 540f, Mathf.Sin(e * 6f) * 8f);
                    Rig.visual.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(e * 6f)) * 0.08f;
                    Wings(90f, 90f);
                    break;
                }
                case Emote.DanceFlap:
                {
                    float f = Mathf.Sin(e * 16f);
                    Wings(80 + f * 60, 80 + f * 60);
                    Rig.head.localRotation = Quaternion.Euler(f * 12f, 0, 0);
                    Rig.body.localRotation = Quaternion.Euler(f * 6f, 0, 0);
                    Rig.visual.localPosition = Vector3.up * Mathf.Max(0, f) * 0.12f;
                    break;
                }
                case Emote.DanceHop:
                {
                    float h = Mathf.Abs(Mathf.Sin(e * 7f));
                    Rig.visual.localPosition = Vector3.up * h * 0.5f;
                    Rig.visual.localRotation = Quaternion.Euler(0, Mathf.Floor(e * 7f / Mathf.PI) % 2 == 0 ? 25f : -25f, 0);
                    Rig.legL.localRotation = Rig.legR.localRotation = Quaternion.Euler(-h * 30f, 0, 0);
                    Wings(60f + h * 50f, 60f + h * 50f);
                    break;
                }
                case Emote.Victory:
                {
                    float h = Mathf.Abs(Mathf.Sin(e * 6f));
                    Rig.visual.localPosition = Vector3.up * h * 0.35f;
                    Rig.visual.localRotation = Quaternion.Euler(0, Mathf.Sin(e * 2f) * 20f, 0);
                    Wings(150f + Mathf.Sin(e * 18f) * 20f, 150f - Mathf.Sin(e * 18f) * 20f);
                    Rig.head.localRotation = Quaternion.Euler(-20f, 0, 0);
                    Rig.beakLower.localRotation = Quaternion.Euler(18f, 0, 0);
                    fxTimer -= Time.deltaTime;
                    if (fxTimer <= 0) { fxTimer = 0.6f; FX.Confetti(Rig.head.position + Vector3.up * 0.6f, 12); }
                    break;
                }
                case Emote.Defeat:
                {
                    // dramatic slow flop onto the back, feet twitching
                    float flop = Mathf.Clamp01(e / 0.6f);
                    Rig.visual.localRotation = Quaternion.Euler(-85f * flop, 0, Mathf.Sin(e * 2f) * 5f);
                    Rig.visual.localPosition = new Vector3(0, 0.25f * flop, -0.3f * flop);
                    Rig.legL.localRotation = Quaternion.Euler(-30f + Mathf.Sin(e * 25f) * 20f, 0, 0);
                    Rig.legR.localRotation = Quaternion.Euler(-30f - Mathf.Sin(e * 21f) * 20f, 0, 0);
                    Wings(80f, 80f);
                    fxTimer -= Time.deltaTime;
                    if (fxTimer <= 0) { fxTimer = 0.4f; FX.Stars(Rig.head.position + Vector3.up * 0.3f, 2); }
                    break;
                }
                case Emote.PrankHit:
                {
                    Rig.visual.localRotation = Quaternion.Euler(0, Mathf.Sin(e * 20f) * 30f, Mathf.Sin(e * 14f) * 12f);
                    Wings(100f, 100f);
                    fxTimer -= Time.deltaTime;
                    if (fxTimer <= 0) { fxTimer = 0.3f; FX.Stars(Rig.head.position + Vector3.up * 0.35f, 2); }
                    break;
                }
                default: AnimIdle(); break;
            }
        }

        void AnimFace(float dt)
        {
            // blinking
            blinkTimer -= dt;
            if (blinkTimer <= 0) { blink = 1f; blinkTimer = Random.Range(1.8f, 4.5f); }
            blink = Mathf.MoveTowards(blink, 0f, dt * 7f);

            float lid = Mathf.Max(Rig.def.eyelidRest, blink > 0.5f ? 1f : 0f);
            float pupil = 1f, brow = 0f, browY = 0f, beakOpen = 0f, cheek = 0f;
            switch (expr)
            {
                case Expression.Happy: lid = Mathf.Max(lid * 0.6f, 0.25f); cheek = 1f; brow = -8f; break;
                case Expression.Laugh: lid = 0.6f; cheek = 1f; beakOpen = 25f; brow = -12f; break;
                case Expression.Sad: lid = Mathf.Max(lid, 0.4f); brow = 22f; pupil = 1.15f; break;
                case Expression.Angry: lid = Mathf.Max(lid, 0.35f); brow = -28f; browY = -0.03f; pupil = 0.8f; break;
                case Expression.Surprised: lid = 0f; pupil = 0.6f; browY = 0.04f; beakOpen = 25f; break;
                case Expression.Dizzy: lid = 0.2f; pupil = 0.7f + Mathf.Sin(t * 20f) * 0.2f; brow = Mathf.Sin(t * 8f) * 20f; beakOpen = 10f; break;
                case Expression.Sleepy: lid = Mathf.Max(lid, 0.7f); break;
            }
            float es = Rig.eyeSize;
            SetLid(Rig.lidL, lid, es); SetLid(Rig.lidR, lid, es);
            Rig.browL.localRotation = Quaternion.Euler(0, 0, -brow);
            Rig.browR.localRotation = Quaternion.Euler(0, 0, brow);
            Rig.browL.localPosition = new Vector3(0, es * (0.72f + browY * 10f), es * 0.2f);
            Rig.browR.localPosition = Rig.browL.localPosition;

            Vector3 look = Vector3.zero;
            if (expr == Expression.Dizzy) look = new Vector3(Mathf.Cos(t * 12f), Mathf.Sin(t * 12f), 0) * 0.12f;
            else if (LookTarget != Vector3.zero)
            {
                Vector3 local = Rig.head.InverseTransformPoint(LookTarget).normalized;
                look = new Vector3(Mathf.Clamp(local.x, -0.6f, 0.6f), Mathf.Clamp(local.y, -0.4f, 0.4f), 0) * 0.16f;
            }
            Rig.pupilL.localPosition = Rig.pupilLBase + look * es / 0.18f * 0.18f;
            Rig.pupilR.localPosition = Rig.pupilRBase + look * es / 0.18f * 0.18f;
            Vector3 ps = new Vector3(es * 0.52f, es * 0.6f, es * 0.3f) * pupil;
            Rig.pupilL.localScale = ps; Rig.pupilR.localScale = ps;

            if (beakOpen > 0f && Rig.beakLower.localRotation == Quaternion.identity)
                Rig.beakLower.localRotation = Quaternion.Euler(beakOpen * (0.7f + Mathf.Sin(t * 12f) * 0.3f), 0, 0);
            float cs = cheek * 0.09f;
            Rig.cheekL.localScale = new Vector3(cs, cs * 0.6f, cs * 0.5f);
            Rig.cheekR.localScale = Rig.cheekL.localScale;
        }

        static void SetLid(Transform lidT, float closed, float es)
        {
            closed = Mathf.Clamp01(closed);
            float h = Mathf.Max(0.02f, closed) * es * 1.08f;
            lidT.localScale = new Vector3(es * 1.08f, h, es * 1.08f);
            lidT.localPosition = new Vector3(0, (es * 1.08f - h) * 0.5f, 0.005f);
        }
    }
}
