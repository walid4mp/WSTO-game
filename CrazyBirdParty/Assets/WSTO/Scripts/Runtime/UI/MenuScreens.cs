using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WSTO.Logic;
using WSTO.Net;

namespace WSTO
{
    public class SplashScreen : UIScreen
    {
        public override bool ShowsWorldBehind => false;
        float t;
        RectTransform logo;
        bool done;

        protected override void Build(RectTransform root)
        {
            var bg = UIKit.Panel(root, Palette.Midnight, null, "Bg"); bg.sprite = null; bg.rectTransform.Stretch();
            var glow = UIKit.Panel(root, Palette.Violet.WithAlpha(0.35f), UIKit.SoftShadow, "Glow");
            glow.rectTransform.PlaceFixed(new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(1400, 900));
            logo = UIKit.Rect("Logo", root);
            logo.PlaceFixed(new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(1600, 500));
            UIKit.Label(logo, "WSTO", 170, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                .PlaceFixed(new Vector2(0.5f, 1), Vector2.zero, new Vector2(1600, 220), new Vector2(0.5f, 1));
            UIKit.Label(logo, Loc.T("app.title"), 96, Palette.Cloud, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                .PlaceFixed(new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1600, 140));
            UIKit.Label(logo, Loc.T("app.tagline"), 44, Palette.Turquoise).rectTransform
                .PlaceFixed(new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1600, 80), new Vector2(0.5f, 0));
            UIKit.Label(root, "Prototype build · original game", 26, UIKit.TextDim).rectTransform
                .PlaceFixed(new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1200, 50), new Vector2(0.5f, 0));
        }

        public override void OnShow() { t = 0; done = false; AudioManager.Play(Sfx.Squawk, 0.8f); }

        public override void Tick(float dt)
        {
            t += dt;
            if (logo) logo.localScale = Vector3.one * (1f + Mathf.Sin(t * 3f) * 0.015f + Mathf.Max(0, 0.4f - t) * 0.6f);
            if (!done && (t > 2.2f || (t > 0.5f && Input.GetMouseButtonDown(0))))
            {
                done = true;
                App.Instance.EnterMenu();
            }
        }

        public override bool OnBack() => true;
    }

    public class LoadingScreen : UIScreen
    {
        public override bool ShowsWorldBehind => false;
        GameModeId mode;
        Image fill;
        Text modeLabel;
        float t;

        public void SetMode(GameModeId m)
        {
            mode = m;
            if (modeLabel) modeLabel.text = Loc.T(ModeSelectScreen.ModeKey(m));
        }

        protected override void Build(RectTransform root)
        {
            var bg = UIKit.Panel(root, Palette.Midnight, null, "Bg"); bg.sprite = null; bg.rectTransform.Stretch();
            modeLabel = UIKit.Label(root, Loc.T(ModeSelectScreen.ModeKey(mode)), 90, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            modeLabel.rectTransform.PlaceFixed(new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1600, 140));
            UIKit.Label(root, Loc.T("loading.title"), 44, Palette.Cloud).rectTransform.PlaceFixed(new Vector2(0.5f, 0.48f), Vector2.zero, new Vector2(1600, 80));
            var bar = UIKit.ProgressBar(root, 0f, Palette.Turquoise, out fill);
            bar.rectTransform.PlaceFixed(new Vector2(0.5f, 0.4f), Vector2.zero, new Vector2(900, 26));
            UIKit.Label(root, Loc.T("loading.tip" + Random.Range(1, 4)), 36, UIKit.TextDim).rectTransform
                .PlaceFixed(new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(1600, 70), new Vector2(0.5f, 0));
        }

        public override void OnShow() { t = 0; }
        public override void Tick(float dt) { t += dt; if (fill) fill.fillAmount = Mathf.Clamp01(t / 0.8f); }
        public override bool OnBack() => true;
    }

    public class MainMenuScreen : UIScreen
    {
        protected override void Build(RectTransform root)
        {
            var p = App.Instance.Profile;
            var top = UIKit.Rect("Top", root);
            top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
            top.offsetMin = new Vector2(40, -150); top.offsetMax = new Vector2(-40, -24);
            var nameCard = UIKit.Button(top, p.playerName, () => UIRoot.Instance.Show<ProfileScreen>(), ButtonStyle.Dark, 40, "NameCard");
            ((RectTransform)nameCard.transform).Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(460, 110), new Vector2(0, 0.5f));
            CurrencyBadge(top);

            // Title block (left / right in RTL)
            UIKit.Label(root, Loc.T("app.title"), 84, Palette.Gold, TextAnchor.MiddleLeft, FontStyle.Bold, "Title").rectTransform
                .Place(new Vector2(0, 0.72f), new Vector2(60, 0), new Vector2(760, 200), new Vector2(0, 0.5f));
            UIKit.Label(root, Loc.T("app.tagline"), 36, Palette.Cloud, TextAnchor.MiddleLeft).rectTransform
                .Place(new Vector2(0, 0.6f), new Vector2(60, 0), new Vector2(760, 70), new Vector2(0, 0.5f));
            var badge = UIKit.Panel(root, Palette.Coral.WithAlpha(0.9f), UIKit.Rounded, "OfflineBadge");
            badge.rectTransform.Place(new Vector2(0, 0.52f), new Vector2(60, 0), new Vector2(520, 64), new Vector2(0, 0.5f));
            UIKit.Label(badge.rectTransform, Loc.T("menu.offline_badge"), 28, Palette.Cloud, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Stretch(12, 4, 12, 4);

            var left = UIKit.Column(root, 18, "LeftButtons");
            ((RectTransform)left.transform).Place(new Vector2(0, 0.28f), new Vector2(60, 0), new Vector2(520, 380), new Vector2(0, 0.5f));
            UIKit.Button(left.transform, Loc.T("menu.party"), () => App.Instance.StartPartyRoom(), ButtonStyle.Accent, 40).Size(110);
            UIKit.Button(left.transform, Loc.T("menu.create_room"), () => UIRoot.Instance.Show<RoomScreen>().Open(true), ButtonStyle.Secondary, 38).Size(110);
            UIKit.Button(left.transform, Loc.T("menu.join_room"), () => UIRoot.Instance.Show<JoinRoomScreen>(), ButtonStyle.Secondary, 38).Size(110);

            // Big play button
            var play = UIKit.Button(root, Loc.T("menu.play"), () => UIRoot.Instance.Show<ModeSelectScreen>(), ButtonStyle.Primary, 88, "Play");
            ((RectTransform)play.transform).Place(new Vector2(1, 0.3f), new Vector2(-60, 0), new Vector2(540, 220), new Vector2(1, 0.5f));
            play.gameObject.AddComponent<Pulser>().amount = 0.03f;

            // Bottom bar
            var bottom = UIKit.Row(root, 16, "BottomBar");
            var brt = (RectTransform)bottom.transform;
            brt.anchorMin = new Vector2(0, 0); brt.anchorMax = new Vector2(1, 0); brt.pivot = new Vector2(0.5f, 0);
            brt.offsetMin = new Vector2(40, 24); brt.offsetMax = new Vector2(-40, 124);
            UIKit.Button(bottom.transform, Loc.T("menu.characters"), () => UIRoot.Instance.Show<CharacterSelectScreen>(), ButtonStyle.Dark, 32);
            UIKit.Button(bottom.transform, Loc.T("menu.customize"), () => UIRoot.Instance.Show<CustomizeScreen>(), ButtonStyle.Dark, 32);
            int claimable = 0;
            foreach (var m in p.missions) if (m.Complete && !m.claimed) claimable++;
            foreach (var a in p.achievements) if (!p.claimedAchievements.Contains(a)) claimable++;
            UIKit.Button(bottom.transform, Loc.T("menu.rewards") + (claimable > 0 ? "  (" + claimable + ")" : ""), () => UIRoot.Instance.Show<RewardsScreen>(), claimable > 0 ? ButtonStyle.Accent : ButtonStyle.Dark, 32);
            UIKit.Button(bottom.transform, Loc.T("menu.friends"), () => UIRoot.Instance.Show<FriendsScreen>(), ButtonStyle.Dark, 32);
            UIKit.Button(bottom.transform, Loc.T("menu.settings"), () => UIRoot.Instance.Show<SettingsScreen>(), ButtonStyle.Dark, 32);
        }

        public override bool OnBack() => true; // root screen
    }

    public class ModeSelectScreen : UIScreen
    {
        public static string ModeKey(GameModeId m)
        {
            switch (m)
            {
                case GameModeId.HideAndSeek: return "mode.hide";
                case GameModeId.PrankWar: return "mode.prank";
                case GameModeId.PartyRoom: return "mode.partyroom";
                default: return "mode.race";
            }
        }

        public static Color ModeColor(GameModeId m)
        {
            switch (m)
            {
                case GameModeId.HideAndSeek: return Palette.Leaf;
                case GameModeId.PrankWar: return Palette.Pink;
                case GameModeId.PartyRoom: return Palette.Violet;
                default: return Palette.Turquoise;
            }
        }

        protected override void Build(RectTransform root)
        {
            Backdrop(root);
            Header(root, "mode.select");
            var row = UIKit.Row(root, 30, "Cards");
            ((RectTransform)row.transform).Stretch(60, 200, 60, 80);
            row.childForceExpandHeight = true; row.childControlHeight = true;
            foreach (var m in new[] { GameModeId.CrazyRace, GameModeId.HideAndSeek, GameModeId.PrankWar, GameModeId.PartyRoom })
            {
                var mode = m;
                var card = UIKit.Shadowed(row.transform, UIKit.PanelColor, "Card_" + m);
                var stripe = UIKit.Panel(card.rectTransform, ModeColor(m), UIKit.Rounded, "Stripe");
                stripe.rectTransform.PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(360, 200), new Vector2(0.5f, 1));
                UIKit.Label(stripe.rectTransform, Icon(m), 110, Palette.Cloud).rectTransform.Stretch();
                UIKit.Label(card.rectTransform, Loc.T(ModeKey(m)), 44, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                    .PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -240), new Vector2(380, 80), new Vector2(0.5f, 1));
                var desc = UIKit.Label(card.rectTransform, Loc.T(ModeKey(m) + ".desc"), 28, UIKit.TextDim);
                desc.rectTransform.Stretch(24, 330, 24, 150);
                desc.alignment = TextAnchor.UpperCenter;
                var btn = UIKit.Button(card.rectTransform, Loc.T("common.play"), () =>
                {
                    if (mode == GameModeId.PartyRoom) App.Instance.StartPartyRoom();
                    else App.Instance.QuickPlay(mode);
                }, ButtonStyle.Primary, 44);
                ((RectTransform)btn.transform).PlaceFixed(new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(340, 100), new Vector2(0.5f, 0));
            }
        }

        static string Icon(GameModeId m)
        {
            switch (m)
            {
                case GameModeId.HideAndSeek: return "?";
                case GameModeId.PrankWar: return "♦";
                case GameModeId.PartyRoom: return "♪";
                default: return "»";
            }
        }
    }

    /// <summary>Offline matchmaking: fills the match with bots and says so plainly.</summary>
    public class MatchmakingScreen : UIScreen
    {
        GameModeId mode;
        RoomState room;
        RectTransform list;
        int shown;
        float timer;
        bool started;

        public void Begin(GameModeId m)
        {
            mode = m;
            shown = 0; timer = 0; started = false;
            var app = App.Instance;
            app.Session.QuickMatch(m, app.LocalMember(), Mathf.Clamp(app.Config.maxPlayersPerMatch, 2, 8), r => room = r);
            if (Root != null) { var parent = (RectTransform)Root.parent; Destroy(); Create(parent); }
        }

        protected override void Build(RectTransform root)
        {
            Backdrop(root, 0.7f);
            Header(root, "mm.title");
            UIKit.Label(root, Loc.T(ModeSelectScreen.ModeKey(mode)), 64, ModeSelectScreen.ModeColor(mode), TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                .PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(1200, 90), new Vector2(0.5f, 1));
            var note = UIKit.Label(root, Loc.T("mm.offline"), 30, Palette.Cloud);
            note.rectTransform.PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -290), new Vector2(1500, 90), new Vector2(0.5f, 1));
            var grid = UIKit.Rect("Slots", root);
            grid.Stretch(160, 420, 160, 180);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(380, 110); g.spacing = new Vector2(24, 24); g.childAlignment = TextAnchor.UpperCenter;
            list = grid;
            shown = 0;
            var cancel = UIKit.Button(root, Loc.T("common.cancel"), () => OnBack(), ButtonStyle.Dark, 38);
            ((RectTransform)cancel.transform).PlaceFixed(new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(380, 100), new Vector2(0.5f, 0));
        }

        public override void Tick(float dt)
        {
            if (room == null || started) return;
            timer += dt;
            if (shown < room.members.Count && timer > 0.25f + shown * 0.3f)
            {
                var m = room.members[shown++];
                var slot = UIKit.Panel(list, m.isLocal ? Palette.Violet : UIKit.PanelColor, UIKit.Rounded, "Slot");
                var def = Roster.GetBird(m.birdId);
                var dot = UIKit.Panel(slot.rectTransform, Palette.Hex(def.bodyHex), UIKit.Circle, "Dot");
                dot.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(70, 70), new Vector2(0, 0.5f));
                string tag = m.isBot ? " [" + Loc.Raw("common.bot") + "]" : m.isLocal ? " [" + Loc.Raw("common.you") + "]" : "";
                UIKit.Label(slot.rectTransform, Loc.Display(m.name + tag), 28, Palette.Cloud, TextAnchor.MiddleLeft).rectTransform.Stretch(100, 6, 12, 6);
                AudioManager.Play(m.isLocal ? Sfx.Chirp : Sfx.Pop, 0.6f, 1f + shown * 0.05f);
            }
            if (shown >= room.members.Count && timer > 0.6f + shown * 0.3f)
            {
                started = true;
                App.Instance.StartMatch(App.SetupFrom(room));
            }
        }

        public override bool OnBack()
        {
            started = true;
            App.Instance.Session.LeaveRoom();
            UIRoot.Instance.Back();
            return true;
        }
    }

    public class ResultsScreen : UIScreen
    {
        protected override void Build(RectTransform root)
        {
            var app = App.Instance;
            var o = app.LastOutcome;
            var g = app.LastReward;
            Backdrop(root, 0.45f);
            UIKit.Label(root, o != null && o.won ? Loc.T("results.win") : Loc.T("results.title"), 84, o != null && o.won ? Palette.Gold : Palette.Cloud, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                .PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1400, 120), new Vector2(0.5f, 1));

            // Standings
            var card = UIKit.Shadowed(root, UIKit.PanelColor, "Standings");
            card.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(60, 10), new Vector2(980, 720), new Vector2(0, 0.5f));
            var listHost = UIKit.Rect("ListHost", card.rectTransform); listHost.Stretch(20, 20, 20, 20);
            var list = UIKit.ScrollList(listHost, out _, 10);
            if (app.LastRows != null)
                foreach (var r in app.LastRows)
                {
                    var row = UIKit.Panel(list, r.isLocal ? Palette.Violet.WithAlpha(0.9f) : UIKit.PanelLight, UIKit.RoundedSmall, "Row");
                    row.Size(84);
                    string place = r.placement > 0 ? "#" + r.placement : "-";
                    UIKit.Label(row.rectTransform, place, 40, r.placement == 1 ? Palette.Gold : Palette.Cloud, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                        .Place(new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(110, 80), new Vector2(0, 0.5f));
                    string tag = r.isBot ? " [" + Loc.Raw("common.bot") + "]" : r.isLocal ? " [" + Loc.Raw("common.you") + "]" : "";
                    UIKit.Label(row.rectTransform, Loc.Display(r.name + tag), 32, Palette.Cloud, TextAnchor.MiddleLeft).rectTransform
                        .Place(new Vector2(0, 0.5f), new Vector2(130, 0), new Vector2(460, 80), new Vector2(0, 0.5f));
                    UIKit.Label(row.rectTransform, r.detail ?? "", 28, UIKit.TextDim, TextAnchor.MiddleRight).rectTransform
                        .Place(new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(360, 80), new Vector2(1, 0.5f));
                }

            // Rewards
            var rew = UIKit.Shadowed(root, UIKit.PanelColor, "Rewards");
            rew.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-60, 70), new Vector2(700, 600), new Vector2(1, 0.5f));
            var col = UIKit.Column(rew.rectTransform, 14);
            ((RectTransform)col.transform).Stretch(30, 30, 30, 30);
            if (g != null)
            {
                UIKit.Label(col.transform, "+" + g.xp + " " + Loc.T("results.xp"), 54, Palette.Turquoise, TextAnchor.MiddleCenter, FontStyle.Bold).Size(80);
                UIKit.Label(col.transform, "+" + g.coins + " " + Loc.T("common.coins"), 54, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).Size(80);
                var p = app.Profile;
                UIKit.Label(col.transform, Loc.T("common.level") + " " + p.level, 36, Palette.Cloud).Size(56);
                UIKit.ProgressBar(col.transform, p.xpIntoLevel / (float)ProgressionRules.XpToNextLevel(p.level), Palette.Turquoise, out _).Size(24);
                if (g.levelsGained > 0) UIKit.Label(col.transform, Loc.T("results.levelup"), 50, Palette.Pink, TextAnchor.MiddleCenter, FontStyle.Bold).Size(70);
                foreach (var a in g.unlockedAchievements) UIKit.Label(col.transform, "● " + Loc.T("ach." + a), 30, Palette.Gold).Size(46);
                if (g.completedMissions.Count > 0) UIKit.Label(col.transform, "√ " + Loc.T("rewards.daily") + " (" + g.completedMissions.Count + ")", 30, Palette.Leaf).Size(46);
            }

            var btns = UIKit.Row(root, 20, "Buttons");
            ((RectTransform)btns.transform).Place(new Vector2(1, 0), new Vector2(-60, 40), new Vector2(1100, 110), new Vector2(1, 0));
            UIKit.Button(btns.transform, Loc.T("results.menu"), () => App.Instance.QuitToMenu(), ButtonStyle.Dark, 36);
            UIKit.Button(btns.transform, Loc.T("results.party"), () => App.Instance.StartPartyRoom(), ButtonStyle.Secondary, 36);
            UIKit.Button(btns.transform, Loc.T("results.again"), () => App.Instance.PlayAgain(), ButtonStyle.Primary, 40);
        }

        public override void OnShow()
        {
            var g = App.Instance.LastReward;
            if (g != null && g.levelsGained > 0) { AudioManager.Play(Sfx.Cheer); FX.Confetti(ThirdPersonCamera.Instance.transform.position + ThirdPersonCamera.Instance.transform.forward * 4f, 80); }
        }

        public override bool OnBack() { App.Instance.QuitToMenu(); return true; }
    }
}
