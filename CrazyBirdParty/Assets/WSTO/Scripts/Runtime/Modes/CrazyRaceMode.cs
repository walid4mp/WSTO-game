using System.Collections.Generic;
using UnityEngine;
using WSTO.Logic;

namespace WSTO
{
    /// <summary>Mode A: obstacle race across Crazy Island. First to the finish wins.</summary>
    public class CrazyRaceMode : GameModeBase
    {
        public override GameModeId Id => GameModeId.CrazyRace;
        public override MusicTrack Music => MusicTrack.Race;
        public const float TimeLimit = 210f;
        const float AfterPlayerFinish = 9f;

        RaceTrack track;
        readonly Dictionary<BirdAgent, RacerProgress> progress = new Dictionary<BirdAgent, RacerProgress>();
        readonly Dictionary<BirdAgent, int> checkpoint = new Dictionary<BirdAgent, int>();
        int finishedCount;
        float playerFinishedAt = -1f;

        public RaceTrack Track => track;

        protected override void BuildWorld(Transform root)
        {
            track = RaceCourseBuilder.Build(root);
            foreach (var cp in track.checkpoints) if (cp.zone != null) cp.zone.Entered += OnCheckpoint;
            track.finish.Entered += OnFinishLine;
        }

        protected override void SpawnAll(Transform root)
        {
            var members = Setup.members;
            // the human starts in the middle of the grid; bots fill around
            int spawnIdx = 0;
            var order = new List<int> { 1, 2, 0, 3, 5, 6, 4, 7 };
            foreach (var m in members)
            {
                Vector3 pos = track.spawns[order[spawnIdx % order.Count] % track.spawns.Count];
                spawnIdx++;
                IBirdBrain brain = m.isLocal ? (IBirdBrain)new PlayerBrain() : new RaceBotBrain(track, Random.Range(0.3f, 0.85f));
                var b = SpawnMember(m, pos, Quaternion.identity, brain);
                b.KillY = track.killY;
                b.RespawnPoint = pos;
                b.FellOff += OnFellOff;
                progress[b] = new RacerProgress { racerId = b.Id, name = b.DisplayName, isBot = b.IsBot };
                checkpoint[b] = 0;
            }
        }

        protected override void OnBegin()
        {
            Hud.SetStatus(Loc.T("mode.race"));
        }

        void OnCheckpoint(TriggerZone zone, BirdAgent bird)
        {
            if (!checkpoint.TryGetValue(bird, out int cur) || zone.index <= cur) return;
            checkpoint[bird] = zone.index;
            var cp = track.checkpoints[zone.index];
            bird.RespawnPoint = cp.respawn;
            if (bird.IsLocalPlayer)
            {
                Hud.Announce(Loc.T("hud.checkpoint"), Palette.Turquoise, 1f, false);
                AudioManager.Play(Sfx.Checkpoint);
                FX.Sparks(bird.transform.position + Vector3.up, Palette.Gold, 14);
            }
        }

        void OnFellOff(BirdAgent bird)
        {
            if (bird.Brain is RaceBotBrain rb) rb.ResetTo(track.checkpoints[checkpoint[bird]].waypointIndex);
            if (bird.IsLocalPlayer) bird.Anim.FlashExpression(Expression.Sad, 1.5f);
        }

        void OnFinishLine(TriggerZone zone, BirdAgent bird)
        {
            if (State != Phase.Playing || !progress.TryGetValue(bird, out var p) || p.finished) return;
            p.finished = true;
            p.finishTime = Clock;
            finishedCount++;
            FX.Confetti(bird.transform.position + Vector3.up * 2f, 40);
            AudioManager.Play3D(Sfx.Cheer, bird.transform.position, 1f, bird.Definition.voicePitch);
            if (bird.IsBot && bird.Brain is RaceBotBrain) bird.Brain = new PodiumBrain(track.podium + Random.insideUnitSphere * 3f);
            if (bird.IsLocalPlayer)
            {
                playerFinishedAt = Clock;
                Hud.Announce(Loc.T("hud.finished") + "  #" + finishedCount, Palette.Gold, 2f);
                AudioManager.Play(Sfx.Win, 0.7f);
                bird.ControlEnabled = true;
            }
        }

        protected override void Tick(float dt)
        {
            if (State != Phase.Playing) return;
            foreach (var kv in progress)
            {
                var b = kv.Key; var p = kv.Value;
                if (b == null || p.finished) continue;
                int cp = checkpoint[b];
                p.checkpoint = cp;
                Vector3 next = cp + 1 < track.checkpoints.Count ? track.checkpoints[cp + 1].respawn : track.finishPoint;
                p.distanceToNext = Mathf.Max(0f, next.z - b.transform.position.z);
            }
            if (Player != null)
            {
                int pos = RaceStandings.PlacementOf(progress.Values, Player.Id);
                Hud.SetTopLeft(Loc.T("hud.pos") + "  " + pos + "/" + progress.Count);
                Hud.SetTimer(RaceStandings.FormatTime(Clock));
            }

            bool everyone = finishedCount >= progress.Count;
            bool playerDoneLongEnough = playerFinishedAt >= 0 && Clock - playerFinishedAt > AfterPlayerFinish;
            if (everyone || playerDoneLongEnough || Clock > TimeLimit) EndRace();
        }

        public override float Progress01(BirdAgent b)
        {
            if (!progress.TryGetValue(b, out var p)) return 0;
            if (p.finished) return 1f;
            return Mathf.Clamp01(b.transform.position.z / Mathf.Max(1f, track.Length));
        }

        void EndRace()
        {
            var sorted = RaceStandings.Sort(progress.Values);
            var rows = new List<ResultRow>();
            int playerPlace = 0;
            foreach (var p in sorted)
            {
                BirdAgent bird = null;
                foreach (var kv in progress) if (kv.Value == p) bird = kv.Key;
                int place = rows.Count + 1;
                if (bird == Player) playerPlace = place;
                rows.Add(new ResultRow
                {
                    name = p.name, birdId = bird != null ? bird.Definition.id : "", isBot = p.isBot, isLocal = bird == Player,
                    placement = place, detail = p.finished ? RaceStandings.FormatTime(p.finishTime) : Loc.T("results.dnf"),
                });
            }
            var mine = Player != null ? progress[Player] : null;
            var outcome = new MatchOutcome
            {
                mode = GameModeId.CrazyRace, placement = playerPlace, playerCount = progress.Count,
                won = playerPlace == 1 && mine != null && mine.finished, finished = mine != null && mine.finished,
                falls = Player != null ? Player.Falls : 0, durationSeconds = mine != null && mine.finished ? mine.finishTime : Clock,
            };
            Finish(outcome, rows);
        }
    }

    /// <summary>After finishing, bots stroll to the podium area and celebrate.</summary>
    public class PodiumBrain : IBirdBrain
    {
        readonly Vector3 target;
        bool celebrated;
        public PodiumBrain(Vector3 target) { this.target = new Vector3(target.x, 0, target.z); }
        public BirdInput Think(BirdAgent self, float dt)
        {
            Vector3 d = target - self.transform.position; d.y = 0;
            if (d.magnitude > 1f) return new BirdInput { move = d.normalized * 0.6f };
            if (!celebrated) celebrated = self.TryEmote(Random.value < 0.5f ? Emote.Victory : Emote.DanceSpin);
            return default;
        }
    }
}
