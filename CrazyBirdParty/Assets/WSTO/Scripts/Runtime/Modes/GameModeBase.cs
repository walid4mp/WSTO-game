using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WSTO.Logic;
using WSTO.Net;

namespace WSTO
{
    public class MatchSetup
    {
        public GameModeId mode;
        public List<RoomMember> members = new List<RoomMember>();
        public string roomCode;
        public bool privateRoom;

        public MatchSetup Clone()
        {
            var c = new MatchSetup { mode = mode, roomCode = roomCode, privateRoom = privateRoom };
            c.members.AddRange(members);
            return c;
        }
    }

    public class ResultRow
    {
        public string name;
        public string birdId;
        public bool isBot, isLocal;
        public int placement;
        public string detail;
        public int team = -1;
    }

    public abstract class GameModeBase : MonoBehaviour
    {
        public enum Phase { Intro, Countdown, Playing, Finished }

        public MatchSetup Setup { get; private set; }
        public BirdAgent Player { get; protected set; }
        public readonly List<BirdAgent> Birds = new List<BirdAgent>();
        public Phase State { get; protected set; } = Phase.Intro;
        public float Clock { get; protected set; }
        public abstract GameModeId Id { get; }
        public virtual MusicTrack Music => MusicTrack.Race;
        public virtual bool HasCountdown => true;
        public HudScreen Hud { get; private set; }
        protected Transform WorldRoot;
        int nextId;

        public void Begin(MatchSetup setup, Transform root)
        {
            Setup = setup;
            WorldRoot = root;
            BirdAgent.All.Clear();
            BuildWorld(root);
            SpawnAll(root);
            if (Player != null)
            {
                Player.IsLocalPlayer = true;
                ThirdPersonCamera.Instance.Showcase = false;
                ThirdPersonCamera.Instance.SnapBehind(Player.transform);
                ThirdPersonCamera.Instance.Sensitivity = App.Instance.Profile.cameraSensitivity;
            }
            Hud = UIRoot.Instance.Show<HudScreen>(true);
            Hud.Bind(this);
            PlayerControls.Reset();
            AudioManager.PlayMusic(Music);
            OnBegin();
            if (HasCountdown) StartCoroutine(Countdown());
            else { State = Phase.Playing; OnPlay(); }
        }

        protected abstract void BuildWorld(Transform root);
        protected abstract void SpawnAll(Transform root);
        protected virtual void OnBegin() { }
        protected virtual void OnPlay() { }
        protected virtual void Tick(float dt) { }
        /// <summary>Called when a bird presses the action button (player via HUD, bots via their brain).</summary>
        protected virtual void OnAction(BirdAgent who) { }
        public virtual string ActionLabel => null;
        public virtual bool ShowSneak => false;
        public virtual float Progress01(BirdAgent b) => -1f;
        public virtual bool ShowNameplate(BirdAgent b) => true;

        protected BirdAgent SpawnMember(RoomMember m, Vector3 pos, Quaternion rot, IBirdBrain brain)
        {
            var def = Roster.GetBird(m.birdId);
            var p = App.Instance.Profile;
            string hat = m.isLocal ? p.hat : "", eyes = m.isLocal ? p.eyes : "", neck = m.isLocal ? p.neck : "";
            var b = BirdAgent.Spawn(WorldRoot, def, hat, eyes, neck, pos, rot, m.name, m.isBot);
            b.Id = nextId++;
            b.Brain = brain;
            b.Team = m.team;
            b.IsLocalPlayer = m.isLocal;
            Birds.Add(b);
            if (m.isLocal) Player = b;
            return b;
        }

        IEnumerator Countdown()
        {
            State = Phase.Countdown;
            foreach (var b in Birds) b.Frozen = true;
            yield return new WaitForSeconds(0.8f);
            for (int i = 3; i >= 1; i--)
            {
                Hud.Announce(i.ToString(), Palette.Gold, 0.8f);
                AudioManager.Play(Sfx.Countdown);
                yield return new WaitForSeconds(0.9f);
            }
            Hud.Announce(Loc.T("hud.go"), Palette.Turquoise, 1f);
            AudioManager.Play(Sfx.Go);
            foreach (var b in Birds) b.Frozen = false;
            State = Phase.Playing;
            OnPlay();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (State == Phase.Playing) Clock += dt;
            PlayerControls.PollKeyboard();

            if (State == Phase.Playing)
            {
                if (Player != null && PlayerControls.ConsumeAction())
                {
                    var zone = InteractZone.ForPlayer(Player);
                    if (zone != null) zone.OnInteract(Player);
                    else OnAction(Player);
                }
                foreach (var b in Birds) if (b != null && b.IsBot && b.LastInput.action && !b.Frozen) OnAction(b);
            }
            else PlayerControls.ConsumeAction();
            Tick(dt);
        }

        /// <summary>Ends the match and hands results to the app.</summary>
        protected void Finish(MatchOutcome outcome, List<ResultRow> rows)
        {
            if (State == Phase.Finished) return;
            State = Phase.Finished;
            foreach (var b in Birds) if (b != null) { b.ControlEnabled = false; b.Hidden = false; }
            StartCoroutine(FinishRoutine(outcome, rows));
        }

        IEnumerator FinishRoutine(MatchOutcome outcome, List<ResultRow> rows)
        {
            // Winners celebrate, everyone else is dramatically sad. Then the results screen.
            foreach (var b in Birds)
            {
                if (b == null) continue;
                var row = rows.Find(r => r.name == b.DisplayName);
                bool good = row != null && (row.placement == 1 || (row.team >= 0 && outcome.won == (row.team == (Player != null ? Player.Team : -1))));
                b.Anim.PlayEmote(good ? Emote.Victory : (Random.value < 0.5f ? Emote.Defeat : Emote.Cry), 0f);
            }
            AudioManager.Play(outcome.won ? Sfx.Win : Sfx.Lose);
            Hud.Announce(outcome.won ? Loc.T("results.win") : Loc.T("results.lose"), outcome.won ? Palette.Gold : Palette.Pink, 2.2f);
            if (Player != null) { ThirdPersonCamera.Instance.ShowcaseCenter = Player.transform.position + Vector3.up * 1.2f; ThirdPersonCamera.Instance.ShowcaseDistance = 5.5f; ThirdPersonCamera.Instance.Pitch = 12f; ThirdPersonCamera.Instance.Showcase = true; }
            yield return new WaitForSeconds(2.6f);
            App.Instance.FinishMatch(this, outcome, rows);
        }

        public virtual void OnPlayerEmote(Emote e)
        {
            if (Player == null) return;
            if (Player.TryEmote(e))
            {
                var p = App.Instance.Profile;
                p.stats.emotesUsed++;
                Missions.Report(p, MissionKinds.Emote);
                if (e >= Emote.DanceWaddle && e <= Emote.DanceHop) { p.stats.dancesDone++; Missions.Report(p, MissionKinds.Dance); }
            }
        }

        protected static Quaternion Facing(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from; d.y = 0;
            return d.sqrMagnitude < 0.001f ? Quaternion.identity : Quaternion.LookRotation(d);
        }

        protected virtual void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}
