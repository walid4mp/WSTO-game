using UnityEngine;
using WSTO.Logic;

namespace WSTO
{
    /// <summary>Mode D: social lobby. Walk around, dance, bounce, kick the ball, and enter portals.</summary>
    public class PartyRoomMode : GameModeBase
    {
        public override GameModeId Id => GameModeId.PartyRoom;
        public override MusicTrack Music => MusicTrack.Lobby;
        public override bool HasCountdown => false;
        public override string ActionLabel => "♦";

        PartyRoomLayout L;
        float battleTimer, eventTimer = 40f;
        int musicIndex;
        bool leaving;
        static readonly MusicTrack[] Tracks = { MusicTrack.Lobby, MusicTrack.Menu, MusicTrack.Prank, MusicTrack.Race };

        protected override void BuildWorld(Transform root)
        {
            L = ArenaBuilders.BuildPartyRoom(root);
            foreach (var kv in L.portals)
            {
                var mode = kv.Key;
                kv.Value.OnEnter = b => EnterPortal(mode);
            }
            L.jukebox.OnInteract = b =>
            {
                musicIndex = (musicIndex + 1) % Tracks.Length;
                AudioManager.PlayMusic(Tracks[musicIndex]);
                FX.Sparks(L.jukebox.transform.position + Vector3.up * 2f, Palette.Turquoise, 20);
                Hud.Announce("♪", Palette.Turquoise, 0.8f, false);
            };
            L.wardrobe.OnInteract = b => App.Instance.OpenWardrobe(Player);
            L.confettiButton.OnInteract = b =>
            {
                FX.Confetti(L.confettiButton.transform.position + Vector3.up * 2f, 120);
                AudioManager.Play3D(Sfx.Honk, L.confettiButton.transform.position);
                foreach (var bird in Birds) if (bird.IsBot && Random.value < 0.7f) bird.TryEmote(Random.value < 0.5f ? Emote.Laugh : Emote.Surprised);
            };
        }

        protected override void SpawnAll(Transform root)
        {
            int botIdx = 0;
            foreach (var m in Setup.members)
            {
                if (m.isLocal)
                {
                    var p = SpawnMember(m, L.spawn, Quaternion.Euler(0, 180, 0), new PlayerBrain());
                    p.KillY = L.killY; p.RespawnPoint = L.spawn;
                }
                else
                {
                    var pos = L.botSpawns[botIdx++ % L.botSpawns.Count];
                    var b = SpawnMember(m, pos, Quaternion.Euler(0, Random.Range(0, 360f), 0), new LobbyBotBrain(L));
                    b.KillY = L.killY; b.RespawnPoint = pos;
                }
            }
        }

        protected override void OnPlay()
        {
            Hud.SetStatus(Loc.T("hud.portal_hint"));
            Hud.SetTimer("");
            Hud.SetTopLeft(Loc.T("mode.partyroom"));
        }

        void EnterPortal(GameModeId mode)
        {
            if (leaving) return;
            leaving = true;
            AudioManager.Play(Sfx.Whoosh);
            FX.Sparks(Player.transform.position + Vector3.up, Palette.Gold, 30);
            var setup = Setup.Clone();
            setup.mode = mode;
            CoroutineHost.Delay(0.4f, () => App.Instance.StartMatch(setup));
        }

        protected override void OnAction(BirdAgent who)
        {
            if (who != Player) return;
            // honk + playful shove for birds right in front of you
            AudioManager.Play3D(Sfx.Honk, who.transform.position, 0.8f, who.Definition.voicePitch);
            foreach (var b in Birds)
            {
                if (b == who) continue;
                Vector3 d = b.transform.position - who.transform.position; d.y = 0;
                if (d.magnitude < 2.2f && Vector3.Dot(d.normalized, who.transform.forward) > 0.3f)
                {
                    b.Knock(d.normalized * 5f + Vector3.up * 4f, 0.6f);
                    CoroutineHost.Delay(0.9f, () => { if (b) b.TryEmote(Random.value < 0.5f ? Emote.Angry : Emote.Laugh); });
                }
            }
            if (L.beachBall != null)
            {
                Vector3 d = L.beachBall.position - who.transform.position;
                if (d.magnitude < 2.6f) L.beachBall.AddForce((d.normalized + Vector3.up * 0.8f) * 6f, ForceMode.VelocityChange);
            }
        }

        protected override void Tick(float dt)
        {
            if (Player == null) return;
            // dive into the beach ball to kick it
            if (L.beachBall != null && Player.Motor.Diving)
            {
                Vector3 d = L.beachBall.position - Player.transform.position;
                if (d.magnitude < 2f) L.beachBall.AddForce((d.normalized + Vector3.up * 0.6f) * 8f, ForceMode.VelocityChange);
            }
            if (L.beachBall != null && L.beachBall.position.y < -5f) { L.beachBall.position = new Vector3(0, 4, 6); L.beachBall.velocity = Vector3.zero; }

            var zone = InteractZone.ForPlayer(Player);
            Hud.SetInteractPrompt(zone != null ? Loc.T("common.select") : null);

            // dance battle: the player dances on the floor with bots around
            bool playerDancing = Player.Anim.CurrentEmote >= Emote.DanceWaddle && Player.Anim.CurrentEmote <= Emote.DanceHop;
            if (playerDancing && L.danceFloor.Contains(Player.transform.position))
            {
                battleTimer += dt;
                if (battleTimer > 3f)
                {
                    battleTimer = -6f;
                    Hud.Announce(Loc.T("hud.dance_battle"), Palette.Pink, 1.4f, false);
                    FX.Hearts(Player.transform.position + Vector3.up * 2f, 8);
                    AudioManager.Play(Sfx.Cheer, 0.7f);
                }
            }
            else if (battleTimer > 0) battleTimer = 0;

            eventTimer -= dt;
            if (eventTimer <= 0)
            {
                eventTimer = Random.Range(35f, 60f);
                Hud.Announce(Loc.T("hud.event"), Palette.Gold, 1.2f, false);
                FX.Confetti(new Vector3(0, 10, 0), 150);
                foreach (var b in Birds) if (b.IsBot) b.TryEmote((Emote)Random.Range((int)Emote.DanceWaddle, (int)Emote.DanceHop + 1));
            }
        }
    }
}
