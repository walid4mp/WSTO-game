using System.Collections.Generic;
using UnityEngine;
using WSTO.Logic;

namespace WSTO
{
    public enum PrankItem { None, Pie, Banana, Whoopee, Confetti }

    /// <summary>Mode C: two teams, harmless prank items, crazy random events. Most pranks wins.</summary>
    public class PrankWarMode : GameModeBase
    {
        public override GameModeId Id => GameModeId.PrankWar;
        public override MusicTrack Music => MusicTrack.Prank;
        public override string ActionLabel => "♦";
        public const float MatchTime = 120f;

        PrankArenaLayout L;
        readonly Dictionary<BirdAgent, PrankItem> items = new Dictionary<BirdAgent, PrankItem>();
        readonly Dictionary<BirdAgent, int> pranks = new Dictionary<BirdAgent, int>();
        readonly List<GameObject> boxes = new List<GameObject>();
        readonly List<float> boxRespawn = new List<float>();
        readonly List<(Rigidbody rb, BirdAgent owner, PrankItem item, float until)> projectiles = new List<(Rigidbody, BirdAgent, PrankItem, float)>();
        readonly List<(GameObject go, float until)> temp = new List<(GameObject, float)>();
        readonly Dictionary<BirdAgent, float> confusedUntil = new Dictionary<BirdAgent, float>();
        readonly Dictionary<BirdAgent, GameObject> pieFace = new Dictionary<BirdAgent, GameObject>();
        int[] teamScore = new int[2];
        float eventTimer = 18f, eventEnds = -1f;
        string activeEvent;
        Transform dyn;

        public static float RangeOf(PrankItem i)
        {
            switch (i)
            {
                case PrankItem.Pie: return 9f;
                case PrankItem.Confetti: return 7f;
                case PrankItem.Whoopee: return 2.6f;
                case PrankItem.Banana: return 4f;
                default: return 0f;
            }
        }

        public PrankItem ItemOf(BirdAgent b) => items.TryGetValue(b, out var i) ? i : PrankItem.None;

        public Vector3? NearestBox(Vector3 p)
        {
            GameObject best = null; float bd = float.MaxValue;
            foreach (var b in boxes) if (b.activeSelf) { float d = (b.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; best = b; } }
            return best != null ? best.transform.position : (Vector3?)null;
        }

        public BirdAgent NearestEnemy(BirdAgent self)
        {
            BirdAgent best = null; float bd = float.MaxValue;
            foreach (var b in Birds) if (b != null && b.Team != self.Team) { float d = (b.transform.position - self.transform.position).sqrMagnitude; if (d < bd) { bd = d; best = b; } }
            return best;
        }

        protected override void BuildWorld(Transform root)
        {
            L = ArenaBuilders.BuildPrankArena(root);
            dyn = new GameObject("PrankDynamic").transform;
            dyn.SetParent(root, false);
            foreach (var p in L.boxSpots)
            {
                var box = MakeBox(p);
                boxes.Add(box);
                boxRespawn.Add(0f);
            }
        }

        GameObject MakeBox(Vector3 p)
        {
            var box = Shapes.Box("PrankBox", dyn, p, Vector3.one * 0.9f, Palette.Violet, false);
            Shapes.Box("RibbonA", box.transform, Vector3.zero, new Vector3(1.02f, 1.02f, 0.2f), Palette.Gold, false);
            Shapes.Box("RibbonB", box.transform, Vector3.zero, new Vector3(0.2f, 1.02f, 1.02f), Palette.Gold, false);
            Label3D.Make(box.transform, new Vector3(0, 1.1f, 0), "?", Palette.Gold, 0.9f);
            var bob = box.AddComponent<Bobber>(); bob.amplitude = 0.2f; bob.spin = 90f;
            return box;
        }

        protected override void SpawnAll(Transform root)
        {
            int blue = 0, gold = 0, i = 0;
            foreach (var m in Setup.members)
            {
                int team = m.isLocal ? 0 : (i % 2 == 0 ? 1 : 0);
                if (!m.isLocal) i++;
                // keep teams balanced
                if (team == 0 && blue > gold + 1) team = 1;
                if (team == 1 && gold > blue + 1) team = 0;
                m.team = team;
                Vector3 pos = team == 0 ? L.blueSpawns[blue++ % L.blueSpawns.Count] : L.goldSpawns[gold++ % L.goldSpawns.Count];
                IBirdBrain brain = m.isLocal ? (IBirdBrain)new PlayerBrain() : new PrankBotBrain(this, Random.Range(0.3f, 0.85f));
                var b = SpawnMember(m, pos, Facing(pos, Vector3.zero), brain);
                b.Team = team;
                b.KillY = L.killY; b.RespawnPoint = pos;
                items[b] = PrankItem.None;
                pranks[b] = 0;
                // team colour ring on the feet
                Shapes.Part("TeamRing", b.Rig.visual, Shapes.Torus, Mat.Lit(team == 0 ? Palette.TeamBlue : Palette.TeamGold, 0.5f, 0.4f), new Vector3(0, 0.05f, 0), new Vector3(1.3f, 0.6f, 1.3f), null, false).layer = BirdAgent.BirdLayer;
            }
        }

        protected override void OnPlay()
        {
            Hud.SetStatus(Loc.T("hud.pickup"));
        }

        protected override void Tick(float dt)
        {
            if (State != Phase.Playing) return;
            float left = MatchTime - Clock;
            Hud.SetTimer(RaceStandings.FormatTime(Mathf.Max(0, left)));
            Hud.SetTopLeft(Loc.T("hud.team_blue") + " " + teamScore[0] + "  -  " + teamScore[1] + " " + Loc.T("hud.team_gold"));
            if (Player != null)
            {
                var it = ItemOf(Player);
                Hud.SetStatus(it == PrankItem.None ? Loc.T("hud.pickup") : Loc.T("prank." + it.ToString().ToLowerInvariant()));
            }

            // pickups
            for (int i = 0; i < boxes.Count; i++)
            {
                var box = boxes[i];
                if (!box.activeSelf)
                {
                    boxRespawn[i] -= dt;
                    if (boxRespawn[i] <= 0) { box.SetActive(true); FX.Puff(box.transform.position, 6); }
                    continue;
                }
                foreach (var b in Birds)
                {
                    if (b == null || ItemOf(b) != PrankItem.None) continue;
                    if ((b.transform.position + Vector3.up * 0.6f - box.transform.position).sqrMagnitude < 1.8f)
                    {
                        var item = (PrankItem)Random.Range(1, 5);
                        items[b] = item;
                        box.SetActive(false);
                        boxRespawn[i] = 6f;
                        AudioManager.Play3D(Sfx.Coin, box.transform.position);
                        FX.Sparks(box.transform.position, Palette.Gold, 12);
                        if (b == Player) Hud.Announce(Loc.T("prank." + item.ToString().ToLowerInvariant()), Palette.Gold, 0.9f, false);
                        break;
                    }
                }
            }

            // projectiles (pies and confetti bombs)
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var pr = projectiles[i];
                if (pr.rb == null) { projectiles.RemoveAt(i); continue; }
                bool explode = Time.time > pr.until || pr.rb.position.y < 0.15f;
                BirdAgent hit = null;
                foreach (var b in Birds)
                {
                    if (b == null || b == pr.owner || b.Team == pr.owner.Team) continue;
                    if ((b.transform.position + Vector3.up * 0.7f - pr.rb.position).sqrMagnitude < 1.2f) { hit = b; explode = true; break; }
                }
                if (!explode) continue;
                Vector3 at = pr.rb.position;
                Destroy(pr.rb.gameObject);
                projectiles.RemoveAt(i);
                if (pr.item == PrankItem.Pie)
                {
                    FX.Puff(at, 10, 0.8f);
                    AudioManager.Play3D(Sfx.Splat, at);
                    if (hit != null) { PieFace(hit); Score(pr.owner, hit); }
                }
                else
                {
                    FX.Confetti(at, 60);
                    AudioManager.Play3D(Sfx.Pop, at, 1f, 0.8f);
                    foreach (var b in Birds)
                        if (b != null && b.Team != pr.owner.Team && (b.transform.position - at).sqrMagnitude < 16f) { Confuse(b, 3f); Score(pr.owner, b); }
                }
            }

            // timed effects
            foreach (var b in Birds)
            {
                if (b == null) continue;
                bool confused = confusedUntil.TryGetValue(b, out var until) && Time.time < until;
                b.Motor.controlsReversed = confused && !b.IsBot; // bots just stumble
                if (confused && b.IsBot && Random.value < 0.02f) b.Knock(Rand.OnCircle(2f) + Vector3.up * 2f, 0.3f, false);
            }
            for (int i = temp.Count - 1; i >= 0; i--)
                if (temp[i].go == null || Time.time > temp[i].until) { if (temp[i].go) Destroy(temp[i].go); temp.RemoveAt(i); }

            UpdateEvents(dt);
            if (left <= 0) EndMatch();
        }

        protected override void OnAction(BirdAgent who)
        {
            var item = ItemOf(who);
            if (item == PrankItem.None) return;
            items[who] = PrankItem.None;
            Vector3 fwd = who.transform.forward;
            switch (item)
            {
                case PrankItem.Pie:
                case PrankItem.Confetti:
                {
                    var go = Shapes.Ball(item == PrankItem.Pie ? "Pie" : "ConfettiBomb", dyn, who.transform.position + Vector3.up * 1.1f + fwd * 0.8f, Vector3.one * (item == PrankItem.Pie ? 0.6f : 0.5f), item == PrankItem.Pie ? Palette.Cloud : Palette.Pink);
                    go.layer = BirdAgent.BirdLayer;
                    var rb = go.AddComponent<Rigidbody>();
                    rb.useGravity = true; rb.mass = 0.2f;
                    var col = go.AddComponent<SphereCollider>(); col.isTrigger = true;
                    float speed = item == PrankItem.Pie ? 15f : 9f;
                    rb.velocity = fwd * speed + Vector3.up * (item == PrankItem.Pie ? 3f : 6f) + who.Motor.PlanarVelocity * 0.5f;
                    projectiles.Add((rb, who, item, Time.time + 2.5f));
                    AudioManager.Play3D(Sfx.Whoosh, who.transform.position);
                    break;
                }
                case PrankItem.Banana:
                {
                    var peel = Shapes.Ball("Banana", dyn, who.transform.position - fwd * 1.2f + Vector3.up * 0.1f, new Vector3(0.9f, 0.18f, 0.35f), Palette.Hex("#FFE14D"));
                    var c = peel.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = new Vector3(1.4f, 4f, 2.2f);
                    var bp = peel.AddComponent<BananaPeel>(); bp.owner = who; bp.consumable = true;
                    bp.Slipped += (p, victim) => { if (victim.Team != who.Team) Score(who, victim); };
                    temp.Add((peel, Time.time + 20f));
                    AudioManager.Play3D(Sfx.Pop, who.transform.position, 0.8f, 1.4f);
                    break;
                }
                case PrankItem.Whoopee:
                {
                    AudioManager.Play3D(Sfx.Honk, who.transform.position, 1f, 0.8f);
                    FX.Puff(who.transform.position + Vector3.up * 0.5f, 16, 1.4f);
                    foreach (var b in Birds)
                    {
                        if (b == null || b.Team == who.Team) continue;
                        Vector3 d = b.transform.position - who.transform.position; d.y = 0;
                        if (d.magnitude < RangeOf(PrankItem.Whoopee) + 0.6f) { b.Knock(d.normalized * 9f + Vector3.up * 6f, 1f); Score(who, b); }
                    }
                    break;
                }
            }
        }

        void PieFace(BirdAgent b)
        {
            b.Motor.Slow(0.55f, 2.5f);
            b.Anim.FlashExpression(Expression.Surprised, 2f);
            b.Anim.PlayEmote(Emote.PrankHit);
            if (!pieFace.TryGetValue(b, out var face) || face == null)
            {
                face = Shapes.Ball("PieFace", b.Rig.head, new Vector3(0, 0, b.Def().headSize * 0.42f), new Vector3(0.55f, 0.45f, 0.18f), Palette.Cloud);
                face.layer = BirdAgent.BirdLayer;
                pieFace[b] = face;
            }
            face.SetActive(true);
            CoroutineHost.Delay(2.5f, () => { if (face) face.SetActive(false); });
        }

        void Confuse(BirdAgent b, float seconds)
        {
            confusedUntil[b] = Time.time + seconds;
            b.Anim.FlashExpression(Expression.Dizzy, seconds);
            b.Anim.PlayEmote(Emote.PrankHit, seconds);
        }

        void Score(BirdAgent who, BirdAgent victim)
        {
            if (who == null || victim == null || who.Team == victim.Team) return;
            pranks[who] = pranks.TryGetValue(who, out var n) ? n + 1 : 1;
            if (who.Team >= 0 && who.Team < 2) teamScore[who.Team]++;
            if (who == Player) { AudioManager.Play(Sfx.Coin, 0.6f); Hud.Announce("+1", Palette.Gold, 0.6f, false); }
            if (victim == Player && ThirdPersonCamera.Instance) ThirdPersonCamera.Instance.Shake(0.5f);
            CoroutineHost.Delay(0.8f, () => { if (who) who.TryEmote(Emote.Laugh); });
        }

        void UpdateEvents(float dt)
        {
            if (activeEvent != null && Time.time > eventEnds) EndEvent();
            eventTimer -= dt;
            if (eventTimer > 0 || activeEvent != null) return;
            eventTimer = Random.Range(16f, 24f);
            string[] events = { "ducks", "wind", "slippery", "bouncy" };
            activeEvent = events[Random.Range(0, events.Length)];
            eventEnds = Time.time + 6f;
            Hud.Announce(Loc.T("event." + activeEvent), Palette.Gold, 1.6f);
            AudioManager.Play(Sfx.Whoosh, 1f, 0.7f);
            switch (activeEvent)
            {
                case "ducks":
                    for (int i = 0; i < 14; i++)
                    {
                        var duck = Shapes.Ball("RubberDuck", dyn, new Vector3(Random.Range(-18f, 18f), 14f + Random.value * 6f, Random.Range(-13f, 13f)), new Vector3(1.2f, 1f, 1.4f), Palette.Hex("#FFE14D"), true);
                        Shapes.ConePart("Beak", duck.transform, new Vector3(0, 0.1f, 0.5f), new Vector3(0.3f, 0.3f, 0.2f), Palette.Coral, Quaternion.Euler(90, 0, 0));
                        var rb = duck.AddComponent<Rigidbody>(); rb.mass = 0.3f;
                        var bump = duck.AddComponent<Bumper>(); bump.force = 5f; bump.upForce = 4f; bump.tumble = 0.6f;
                        temp.Add((duck, Time.time + 9f));
                    }
                    break;
                case "wind":
                    L.floor.push = new Vector3(Random.value < 0.5f ? -4.5f : 4.5f, 0, 0);
                    break;
                case "slippery":
                    L.floor.friction = 0.12f;
                    break;
                case "bouncy":
                    L.floor.bounce = 8f;
                    break;
            }
        }

        void EndEvent()
        {
            L.floor.push = Vector3.zero;
            L.floor.friction = 1f;
            L.floor.bounce = 0f;
            activeEvent = null;
        }

        void EndMatch()
        {
            EndEvent();
            int playerTeam = Player != null ? Player.Team : 0;
            bool won = teamScore[playerTeam] > teamScore[1 - playerTeam];
            bool draw = teamScore[0] == teamScore[1];
            var rows = new List<ResultRow>();
            foreach (var b in Birds)
            {
                bool teamWon = !draw && teamScore[b.Team] > teamScore[1 - b.Team];
                rows.Add(new ResultRow { name = b.DisplayName, birdId = b.Definition.id, isBot = b.IsBot, isLocal = b == Player, team = b.Team, placement = teamWon ? 1 : 2, detail = "♦ " + pranks[b] + "  · " + Loc.T(b.Team == 0 ? "hud.team_blue" : "hud.team_gold") });
            }
            rows.Sort((a, c) => a.placement != c.placement ? a.placement.CompareTo(c.placement) : string.CompareOrdinal(a.name, c.name));
            var outcome = new MatchOutcome
            {
                mode = GameModeId.PrankWar, placement = won ? 1 : 2, playerCount = 2, won = won, finished = true,
                knockouts = Player != null ? pranks[Player] : 0, falls = Player != null ? Player.Falls : 0, durationSeconds = Clock,
            };
            Finish(outcome, rows);
        }
    }

    static class BirdAgentExt
    {
        public static WSTO.Logic.BirdDefinition Def(this BirdAgent b) => b.Definition;
    }
}
