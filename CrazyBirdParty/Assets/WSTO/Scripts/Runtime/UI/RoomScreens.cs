using UnityEngine;
using UnityEngine.UI;
using WSTO.Logic;
using WSTO.Net;

namespace WSTO
{
    /// <summary>
    /// Private room. Offline, the room lives on this device only: the host adds bots (marked BOT),
    /// picks a mode, readies up and starts. The code is shown so the flow matches the future online one.
    /// </summary>
    public class RoomScreen : UIScreen
    {
        float countdown = -1f;
        Text countdownLabel;

        public void Open(bool createNew)
        {
            var app = App.Instance;
            if (createNew || app.Session.Room == null || !app.Session.Room.isPrivate)
            {
                var local = app.LocalMember();
                app.Session.CreateRoom(GameModeId.CrazyRace, true, local);
                app.Session.AddBot(); app.Session.AddBot(); app.Session.AddBot();
            }
            countdown = -1f;
            Rebuild();
        }

        protected override void Build(RectTransform root)
        {
            var app = App.Instance;
            var room = app.Session.Room;
            Backdrop(root);
            Header(root, "room.title");
            if (room == null) return;

            // Code card
            var codeCard = UIKit.Shadowed(root, UIKit.PanelColor, "Code");
            codeCard.rectTransform.Place(new Vector2(0, 1), new Vector2(60, -190), new Vector2(700, 300), new Vector2(0, 1));
            UIKit.Label(codeCard.rectTransform, Loc.T("room.code"), 32, UIKit.TextDim).rectTransform.PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(640, 50), new Vector2(0.5f, 1));
            UIKit.Label(codeCard.rectTransform, room.code, 96, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.PlaceFixed(new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(640, 120));
            var note = UIKit.Label(codeCard.rectTransform, Loc.T("room.local_note"), 24, UIKit.TextDim);
            note.rectTransform.PlaceFixed(new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(660, 70), new Vector2(0.5f, 0));

            // Mode picker
            var modeCard = UIKit.Shadowed(root, UIKit.PanelColor, "Mode");
            modeCard.rectTransform.Place(new Vector2(0, 1), new Vector2(60, -510), new Vector2(700, 200), new Vector2(0, 1));
            UIKit.Label(modeCard.rectTransform, Loc.T("room.mode"), 30, UIKit.TextDim).rectTransform.PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(640, 46), new Vector2(0.5f, 1));
            var mb = UIKit.Button(modeCard.rectTransform, "◄  " + Loc.T(ModeSelectScreen.ModeKey(room.mode)) + "  ►", () =>
            {
                var next = (GameModeId)(((int)room.mode + 1) % 3); // race, hide & seek, prank war
                app.Session.SetMode(next);
                Rebuild();
            }, ButtonStyle.Secondary, 40);
            ((RectTransform)mb.transform).PlaceFixed(new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(640, 100), new Vector2(0.5f, 0));

            // Members
            var memCard = UIKit.Shadowed(root, UIKit.PanelColor, "Members");
            memCard.rectTransform.Place(new Vector2(1, 1), new Vector2(-60, -190), new Vector2(900, 640), new Vector2(1, 1));
            UIKit.Label(memCard.rectTransform, room.members.Count + " / " + room.maxPlayers, 32, UIKit.TextDim, TextAnchor.MiddleRight).rectTransform
                .PlaceFixed(new Vector2(1, 1), new Vector2(-30, -14), new Vector2(300, 50), new Vector2(1, 1));
            var grid = UIKit.Rect("Grid", memCard.rectTransform); grid.Stretch(24, 74, 24, 140);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(415, 92); g.spacing = new Vector2(16, 14);
            foreach (var m in room.members)
            {
                var def = Roster.GetBird(m.birdId);
                var slot = UIKit.Panel(grid, m.isLocal ? Palette.Violet : UIKit.PanelLight, UIKit.RoundedSmall, "Member");
                var dot = UIKit.Panel(slot.rectTransform, Palette.Hex(def.bodyHex), UIKit.Circle, "Dot");
                dot.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(62, 62), new Vector2(0, 0.5f));
                string tag = m.isBot ? " [" + Loc.Raw("common.bot") + "]" : m.isLocal ? " [" + Loc.Raw("common.you") + "]" : "";
                UIKit.Label(slot.rectTransform, Loc.Display(m.name + tag), 26, Palette.Cloud, TextAnchor.MiddleLeft).rectTransform.Stretch(88, 4, 60, 4);
                UIKit.Label(slot.rectTransform, m.ready || m.isBot ? "√" : "…", 34, m.ready || m.isBot ? Palette.Leaf : UIKit.TextDim).rectTransform
                    .Place(new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(50, 60), new Vector2(1, 0.5f));
            }
            var botRow = UIKit.Row(memCard.rectTransform, 16);
            ((RectTransform)botRow.transform).Stretch(24, 520, 24, 24);
            UIKit.Button(botRow.transform, Loc.T("room.remove_bot"), () => { if (app.Session.RemoveBot()) Rebuild(); }, ButtonStyle.Dark, 34);
            UIKit.Button(botRow.transform, Loc.T("room.add_bot"), () => { if (app.Session.AddBot()) Rebuild(); }, ButtonStyle.Secondary, 34);

            // Ready / start
            var local = room.Local;
            bool ready = local != null && local.ready;
            var act = UIKit.Row(root, 20, "Actions");
            ((RectTransform)act.transform).Place(new Vector2(1, 0), new Vector2(-60, 40), new Vector2(900, 120), new Vector2(1, 0));
            UIKit.Button(act.transform, ready ? Loc.T("room.ready") + " √" : Loc.T("room.not_ready"), () => { app.Session.SetReady(!ready); Rebuild(); }, ready ? ButtonStyle.Accent : ButtonStyle.Dark, 38);
            var start = UIKit.Button(act.transform, Loc.T("room.start"), () =>
            {
                if (countdown < 0) { countdown = 3.99f; AudioManager.Play(Sfx.Countdown); }
            }, ButtonStyle.Primary, 46);
            start.interactable = room.AllReady && room.members.Count >= 2;

            countdownLabel = UIKit.Label(root, "", 120, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, "Countdown");
            countdownLabel.rectTransform.PlaceFixed(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 200));
            countdownLabel.raycastTarget = false;
        }

        public override void Tick(float dt)
        {
            if (countdown < 0) return;
            int before = Mathf.FloorToInt(countdown);
            countdown -= dt;
            int after = Mathf.FloorToInt(countdown);
            if (countdownLabel) countdownLabel.text = Loc.T("room.starting_in") + " " + Mathf.Max(1, Mathf.CeilToInt(countdown));
            if (after != before && after > 0) AudioManager.Play(Sfx.Countdown);
            if (countdown <= 0)
            {
                countdown = -1f;
                var room = App.Instance.Session.Room;
                if (room != null) App.Instance.StartMatch(App.SetupFrom(room));
            }
        }

        public override bool OnBack()
        {
            countdown = -1f;
            App.Instance.Session.LeaveRoom();
            UIRoot.Instance.Back();
            return true;
        }

        void Rebuild()
        {
            if (Root == null) return;
            var parent = (RectTransform)Root.parent; Destroy(); Create(parent);
        }
    }

    public class JoinRoomScreen : UIScreen
    {
        InputField input;

        protected override void Build(RectTransform root)
        {
            Backdrop(root);
            Header(root, "join.title");
            var card = UIKit.Shadowed(root, UIKit.PanelColor, "Card");
            card.rectTransform.PlaceFixed(new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(1000, 520));
            UIKit.Label(card.rectTransform, Loc.T("join.enter"), 40, Palette.Cloud).rectTransform.PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(900, 70), new Vector2(0.5f, 1));
            input = UIKit.Input(card.rectTransform, "", "ABC123", s => { }, 9);
            ((RectTransform)input.transform).PlaceFixed(new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(700, 130));
            input.characterValidation = InputField.CharacterValidation.Alphanumeric;
            if (input.textComponent) { input.textComponent.fontSize = 64; input.textComponent.alignment = TextAnchor.MiddleCenter; }
            var join = UIKit.Button(card.rectTransform, Loc.T("join.join"), Join, ButtonStyle.Primary, 46);
            ((RectTransform)join.transform).PlaceFixed(new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(460, 110), new Vector2(0.5f, 0));
        }

        void Join()
        {
            string code = RoomCode.Normalize(input != null ? input.text : "");
            if (code == null) { UIRoot.Instance.Toast(Loc.T("join.invalid"), 2f, Palette.Coral); AudioManager.Play(Sfx.Bonk); return; }
            App.Instance.Session.JoinRoom(code, App.Instance.LocalMember(), (ok, err) =>
            {
                if (ok) UIRoot.Instance.Show<RoomScreen>().Open(false);
                else UIRoot.Instance.Modal(Loc.T(err ?? "join.offline"), Loc.T("common.ok"), null);
            });
        }
    }

    public class FriendsScreen : UIScreen
    {
        protected override void Build(RectTransform root)
        {
            var p = App.Instance.Profile;
            Backdrop(root);
            Header(root, "friends.title");
            var info = UIKit.Shadowed(root, UIKit.PanelColor, "Info");
            info.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(60, -60), new Vector2(800, 700), new Vector2(0, 0.5f));
            var t = UIKit.Label(info.rectTransform, Loc.T("friends.offline"), 34, Palette.Cloud);
            t.rectTransform.Stretch(40, 40, 40, 260);
            var room = UIKit.Button(info.rectTransform, Loc.T("menu.create_room"), () => UIRoot.Instance.Show<RoomScreen>().Open(true), ButtonStyle.Secondary, 38);
            ((RectTransform)room.transform).PlaceFixed(new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(520, 110), new Vector2(0.5f, 0));

            var blocked = UIKit.Shadowed(root, UIKit.PanelColor, "Blocked");
            blocked.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-60, -60), new Vector2(800, 700), new Vector2(1, 0.5f));
            UIKit.Label(blocked.rectTransform, Loc.T("friends.blocked"), 38, Palette.Turquoise, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                .PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(740, 64), new Vector2(0.5f, 1));
            var host = UIKit.Rect("Host", blocked.rectTransform); host.Stretch(24, 100, 24, 24);
            var list = UIKit.ScrollList(host, out _, 10);
            if (p.blockedPlayers.Count == 0)
                UIKit.Label(list, Loc.T("friends.none_blocked"), 30, UIKit.TextDim).Size(80);
            foreach (var name in p.blockedPlayers.ToArray())
            {
                var n = name;
                var row = UIKit.Panel(list, UIKit.PanelLight, UIKit.RoundedSmall, "Row");
                row.Size(90);
                UIKit.Label(row.rectTransform, Loc.Display(n), 30, Palette.Cloud, TextAnchor.MiddleLeft).rectTransform.Stretch(20, 4, 260, 4);
                var b = UIKit.Button(row.rectTransform, Loc.T("friends.unblock"), () => { Moderation.Unblock(n); Rebuild(); }, ButtonStyle.Secondary, 28);
                ((RectTransform)b.transform).Place(new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(230, 72), new Vector2(1, 0.5f));
            }
        }

        void Rebuild()
        {
            if (Root == null) return;
            var parent = (RectTransform)Root.parent; Destroy(); Create(parent);
        }
    }

    public class SettingsScreen : UIScreen
    {
        Text serverStatus;

        protected override void Build(RectTransform root)
        {
            var app = App.Instance;
            var p = app.Profile;
            Backdrop(root, 0.7f);
            Header(root, "settings.title");

            var left = UIKit.Shadowed(root, UIKit.PanelColor, "Audio");
            left.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(60, -70), new Vector2(860, 800), new Vector2(0, 0.5f));
            var col = UIKit.Column(left.rectTransform, 10);
            ((RectTransform)col.transform).Stretch(36, 30, 36, 30);
            SliderRow(col.transform, Loc.T("settings.music"), p.musicVolume, v => { p.musicVolume = v; app.ApplyVolumes(); });
            SliderRow(col.transform, Loc.T("settings.sfx"), p.sfxVolume, v => { p.sfxVolume = v; app.ApplyVolumes(); });
            SliderRow(col.transform, Loc.T("settings.voice") + "  (" + Loc.T("common.unavailable") + ")", p.voiceVolume, v => { p.voiceVolume = v; app.ApplyVolumes(); });
            SliderRow(col.transform, Loc.T("settings.camera"), Mathf.InverseLerp(0.3f, 2.5f, p.cameraSensitivity), v => { p.cameraSensitivity = Mathf.Lerp(0.3f, 2.5f, v); });

            var vib = UIKit.Rect("Vibration", col.transform); vib.Size(90);
            UIKit.Label(vib, Loc.T("settings.vibration"), 32, Palette.Cloud, TextAnchor.MiddleLeft).rectTransform.Stretch(0, 0, 300, 0);
            var vb = UIKit.Button(vib, p.vibration ? Loc.T("settings.on") : Loc.T("settings.off"), () => { p.vibration = !p.vibration; Haptics.Tap(); Rebuild(); }, p.vibration ? ButtonStyle.Accent : ButtonStyle.Dark, 30);
            ((RectTransform)vb.transform).Place(new Vector2(1, 0.5f), Vector2.zero, new Vector2(260, 80), new Vector2(1, 0.5f));

            var nameRow = UIKit.Rect("Name", col.transform); nameRow.Size(100);
            UIKit.Label(nameRow, Loc.T("settings.name"), 32, Palette.Cloud, TextAnchor.MiddleLeft).rectTransform.Stretch(0, 0, 460, 0);
            var input = UIKit.Input(nameRow, p.playerName, "Name", s =>
            {
                s = ChatModeration.Sanitize(s ?? "").Trim();
                if (s.Length >= 2 && s.Length <= 16 && !s.Contains("*")) { p.playerName = s; app.SaveProfile(); }
                else UIRoot.Instance.Toast("2-16", 1.5f, Palette.Coral);
            }, 16);
            ((RectTransform)input.transform).Place(new Vector2(1, 0.5f), Vector2.zero, new Vector2(440, 86), new Vector2(1, 0.5f));

            var right = UIKit.Shadowed(root, UIKit.PanelColor, "Game");
            right.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-60, -70), new Vector2(860, 800), new Vector2(1, 0.5f));
            var rc = UIKit.Column(right.rectTransform, 12);
            ((RectTransform)rc.transform).Stretch(36, 30, 36, 30);

            UIKit.Label(rc.transform, Loc.T("settings.quality"), 32, Palette.Turquoise, TextAnchor.MiddleLeft, FontStyle.Bold).Size(56);
            var q = UIKit.Row(rc.transform, 10); q.Size(90);
            QualityButton(q.transform, -1, "quality.auto");
            QualityButton(q.transform, 0, "quality.low");
            QualityButton(q.transform, 1, "quality.medium");
            QualityButton(q.transform, 2, "quality.high");

            UIKit.Label(rc.transform, Loc.T("settings.language"), 32, Palette.Turquoise, TextAnchor.MiddleLeft, FontStyle.Bold).Size(56);
            var l = UIKit.Row(rc.transform, 10); l.Size(90);
            foreach (var lang in StringTable.Languages)
            {
                var code = lang;
                UIKit.Button(l.transform, Loc.T("lang." + code), () =>
                {
                    p.language = code; app.SaveProfile();
                    Loc.SetLanguage(code); // UIRoot rebuilds every open screen
                }, p.language == code ? ButtonStyle.Accent : ButtonStyle.Dark, 32);
            }

            UIKit.Label(rc.transform, Loc.T("settings.server"), 32, Palette.Turquoise, TextAnchor.MiddleLeft, FontStyle.Bold).Size(56);
            var srow = UIKit.Rect("Server", rc.transform); srow.Size(100);
            serverStatus = UIKit.Label(srow, app.Api.Configured ? app.Api.BaseUrl : Loc.T("server.not_configured"), 26, UIKit.TextDim, TextAnchor.MiddleLeft);
            serverStatus.rectTransform.Stretch(0, 0, 280, 0);
            var check = UIKit.Button(srow, Loc.T("settings.check"), CheckServer, ButtonStyle.Secondary, 30);
            ((RectTransform)check.transform).Place(new Vector2(1, 0.5f), Vector2.zero, new Vector2(260, 86), new Vector2(1, 0.5f));
            check.interactable = app.Api.Configured;
            UIKit.Label(rc.transform, "v" + Application.version + " · offline prototype", 24, UIKit.TextDim).Size(50);
        }

        void QualityButton(Transform parent, int preset, string key)
        {
            var p = App.Instance.Profile;
            UIKit.Button(parent, Loc.T(key), () => { p.quality = preset; QualityManager.Apply(preset); App.Instance.SaveProfile(); Rebuild(); }, p.quality == preset ? ButtonStyle.Accent : ButtonStyle.Dark, 28);
        }

        static void SliderRow(Transform parent, string label, float value, System.Action<float> onChange)
        {
            var row = UIKit.Rect("SliderRow", parent); row.Size(110);
            UIKit.Label(row, label, 30, Palette.Cloud, TextAnchor.MiddleLeft).rectTransform.Stretch(0, 0, 0, 56);
            var s = UIKit.Slider(row, value, onChange);
            ((RectTransform)s.transform).Stretch(0, 56, 0, 6);
        }

        void CheckServer()
        {
            var app = App.Instance;
            if (!app.Api.Configured) return;
            serverStatus.text = Loc.T("server.checking");
            app.StartCoroutine(app.Api.Health((ok, msg) =>
            {
                if (serverStatus == null) return;
                serverStatus.text = ok ? Loc.T("server.ok") : Loc.T("server.fail") + (string.IsNullOrEmpty(msg) ? "" : " (" + msg + ")");
                serverStatus.color = ok ? Palette.Leaf : Palette.Coral;
            }));
        }

        public override void OnHide() { App.Instance.SaveProfile(); }

        void Rebuild()
        {
            if (Root == null) return;
            var parent = (RectTransform)Root.parent; Destroy(); Create(parent);
        }
    }
}
