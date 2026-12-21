using System.Collections.Generic;
using UnityEngine;
using WSTO.Logic;

namespace WSTO
{
    /// <summary>Mode B: one seeker, everyone else hides in bushes, hay and crates.</summary>
    public class HideAndSeekMode : GameModeBase
    {
        public override GameModeId Id => GameModeId.HideAndSeek;
        public override MusicTrack Music => MusicTrack.Tension;
        public override bool ShowSneak => !playerIsSeeker;
        public override string ActionLabel => playerIsSeeker ? "♦" : null;

        public const float HideTime = 15f, SeekTime = 90f;
        static int matchCounter;

        HideSeekLayout L;
        BirdAgent seeker;
        bool playerIsSeeker;
        bool seeking;
        float phaseTimer;
        readonly HashSet<BirdAgent> found = new HashSet<BirdAgent>();
        readonly Dictionary<BirdAgent, float> foundAt = new Dictionary<BirdAgent, float>();
        Vector3 jail = new Vector3(0, 1.0f, 0);

        protected override void BuildWorld(Transform root)
        {
            L = ArenaBuilders.BuildHideSeek(root);
            playerIsSeeker = matchCounter++ % 3 == 2; // every third round the player seeks
        }

        protected override void SpawnAll(Transform root)
        {
            int seekerIndex = -1;
            if (!playerIsSeeker)
            {
                for (int i = 0; i < Setup.members.Count; i++) if (Setup.members[i].isBot) { seekerIndex = i; break; }
                if (seekerIndex < 0) playerIsSeeker = true;
            }
            int s = 0;
            for (int i = 0; i < Setup.members.Count; i++)
            {
                var m = Setup.members[i];
                bool isSeeker = playerIsSeeker ? m.isLocal : i == seekerIndex;
                Vector3 pos = isSeeker ? L.seekerSpawn : L.spawns[s++ % L.spawns.Count];
                IBirdBrain brain = m.isLocal ? (IBirdBrain)new PlayerBrain()
                    : isSeeker ? new SeekerBotBrain(L, Random.Range(0.4f, 0.8f), Huntable)
                    : new HiderBotBrain(L, Random.Range(0.3f, 0.9f));
                var b = SpawnMember(m, pos, Facing(pos, Vector3.zero), brain);
                b.KillY = L.killY; b.RespawnPoint = pos;
                if (isSeeker) seeker = b;
            }
        }

        bool Huntable(BirdAgent b) => b != null && b != seeker && !found.Contains(b);

        protected override void OnPlay()
        {
            phaseTimer = HideTime;
            seeking = false;
            seeker.Frozen = true;
            seeker.Anim.PlayEmote(Emote.Cry, 0f); // covering eyes and counting (very dramatically)
            Hud.Announce(Loc.T(playerIsSeeker ? "hud.you_seek" : "hud.you_hide"), Palette.Gold, 2f);
            Hud.SetStatus(Loc.T("hud.hide_now"));
            if (playerIsSeeker) Hud.SetBlindfold(true);
        }

        protected override void Tick(float dt)
        {
            if (State != Phase.Playing) return;
            phaseTimer -= dt;
            Hud.SetTimer(RaceStandings.FormatTime(Mathf.Max(0, phaseTimer)));
            int left = 0; foreach (var b in Birds) if (Huntable(b)) left++;
            Hud.SetTopLeft(Loc.T("hud.hidden") + ": " + left);

            // hidden = inside a spot and keeping still or sneaking
            foreach (var b in Birds)
            {
                if (b == seeker || found.Contains(b)) { b.Hidden = false; continue; }
                bool inSpot = false;
                foreach (var spot in L.spots) if (spot.inside.Contains(b)) { inSpot = true; break; }
                bool still = b.Speed01 < 0.15f || b.LastInput.sneak;
                b.Hidden = inSpot && still && b.Motor.Grounded;
            }
            if (Player != null && Player != seeker) Hud.SetStatus(Player.Hidden ? Loc.T("hud.hidden") : (seeking ? "" : Loc.T("hud.hide_now")));

            if (!seeking && phaseTimer <= 0f)
            {
                seeking = true;
                phaseTimer = SeekTime;
                seeker.Frozen = false;
                seeker.Anim.StopEmote();
                seeker.TryEmote(Emote.Angry);
                Hud.SetBlindfold(false);
                Hud.Announce(Loc.T("hud.seek_now"), Palette.Coral, 2f, false);
                AudioManager.Play(Sfx.Go);
            }
            else if (seeking && (phaseTimer <= 0f || left == 0)) EndRound(left);

            // found birds sit by the fountain and sulk
            foreach (var kv in foundAt)
                if (kv.Key != null && Time.time - kv.Value > 1.2f && !kv.Key.Frozen)
                {
                    kv.Key.Motor.Teleport(jail + Rand.OnCircle(3.8f) + Vector3.up * 0.3f, Quaternion.identity);
                    kv.Key.Frozen = true;
                    kv.Key.Anim.PlayEmote(Emote.Cry, 0f);
                }
            if (Player != null && found.Contains(Player) && ThirdPersonCamera.Instance.Target != seeker.transform)
                ThirdPersonCamera.Instance.Target = seeker.transform; // spectate the seeker
        }

        protected override void OnAction(BirdAgent who)
        {
            if (!seeking || who != seeker) return;
            who.TryEmote(Emote.Surprised);
            BirdAgent best = null; float bestD = 2.3f;
            foreach (var b in Birds)
            {
                if (!Huntable(b)) continue;
                float d = Vector3.Distance(b.transform.position, who.transform.position);
                if (d < bestD) { bestD = d; best = b; }
            }
            foreach (var spot in L.spots) if (Vector3.Distance(spot.Center, who.transform.position) < 2.6f) spot.Rustle();
            if (best == null) return;
            found.Add(best);
            foundAt[best] = Time.time;
            best.Hidden = false;
            if (best.Brain is HiderBotBrain hb) hb.Found = true;
            best.Knock((best.transform.position - who.transform.position).normalized * 3f + Vector3.up * 6f, 0.8f);
            best.Anim.FlashExpression(Expression.Surprised, 1.5f);
            AudioManager.Play3D(Sfx.Tag, best.transform.position);
            AudioManager.Play3D(Sfx.Squawk, best.transform.position, 1f, best.Definition.voicePitch * 1.2f);
            FX.Stars(best.transform.position + Vector3.up * 1.5f, 10);
            if (who == Player || best == Player) Hud.Announce(Loc.T("hud.found") + " " + best.DisplayName, Palette.Coral, 1.2f, false);
        }

        void EndRound(int survivors)
        {
            bool seekerWins = survivors == 0;
            var rows = new List<ResultRow>();
            rows.Add(new ResultRow { name = seeker.DisplayName, birdId = seeker.Definition.id, isBot = seeker.IsBot, isLocal = seeker == Player, placement = seekerWins ? 1 : 2, detail = "♦ " + found.Count });
            foreach (var b in Birds)
            {
                if (b == seeker) continue;
                bool survived = !found.Contains(b);
                rows.Add(new ResultRow { name = b.DisplayName, birdId = b.Definition.id, isBot = b.IsBot, isLocal = b == Player, placement = survived ? 1 : 2, detail = survived ? Loc.T("hud.hidden") : Loc.T("hud.found") });
            }
            rows.Sort((a, c) => a.placement.CompareTo(c.placement));
            bool playerWon = Player == seeker ? seekerWins : (Player != null && !found.Contains(Player));
            var outcome = new MatchOutcome
            {
                mode = GameModeId.HideAndSeek, placement = playerWon ? 1 : 2, playerCount = 2, won = playerWon, finished = true,
                knockouts = Player == seeker ? found.Count : 0, falls = Player != null ? Player.Falls : 0, durationSeconds = Clock,
            };
            Hud.SetBlindfold(false);
            Finish(outcome, rows);
        }

        public override bool ShowNameplate(BirdAgent b) => b == Player || !b.Hidden;
    }
}
