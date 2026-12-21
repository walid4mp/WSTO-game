using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WSTO.Logic;
using WSTO.Net;

namespace WSTO
{
    /// <summary>
    /// In-match HUD: touch controls, timer/status, announcements, nameplates (YOU / BOT tags),
    /// race progress, interact prompt, blindfold, emote wheel, party chat and pause menu.
    /// </summary>
    public class HudScreen : UIScreen
    {
        GameModeBase mode;
        Text timer, status, topLeft, announce, prompt;
        Image promptBg, blindfold, progressTrack;
        RectTransform progressPlayer;
        readonly List<RectTransform> progressDots = new List<RectTransform>();
        RectTransform nameLayer, emotePanel, chatPanel, pausePanel, chatList;
        ScrollRect chatScroll;
        float announceUntil, announceStart;
        bool announceBig;
        readonly Dictionary<BirdAgent, Text> plates = new Dictionary<BirdAgent, Text>();
        bool sneakToggle;
        Text sneakLabel;

        public void Bind(GameModeBase m)
        {
            mode = m;
            // The screen may have been built before the mode was known: rebuild controls that depend on it.
            if (Root != null) { var parent = (RectTransform)Root.parent; Destroy(); Create(parent); }
        }

        protected override void Build(RectTransform root)
        {
            plates.Clear();
            progressDots.Clear();

            // Camera drag covers the screen behind all controls.
            var drag = UIKit.Panel(root, new Color(0, 0, 0, 0), null, "CameraDrag");
            drag.sprite = null; drag.rectTransform.Stretch();
            drag.gameObject.AddComponent<CameraDragArea>();

            nameLayer = UIKit.Rect("Nameplates", root).Stretch();

            // Left joystick zone (lower-left 45% of the screen). Joystick stays on the left in RTL too:
            // thumb ergonomics do not depend on reading direction.
            var joyArea = UIKit.Panel(root, new Color(0, 0, 0, 0), null, "JoystickArea");
            joyArea.sprite = null;
            joyArea.rectTransform.anchorMin = Vector2.zero; joyArea.rectTransform.anchorMax = new Vector2(0.42f, 0.62f);
            joyArea.rectTransform.offsetMin = joyArea.rectTransform.offsetMax = Vector2.zero;
            var ring = UIKit.Panel(joyArea.rectTransform, new Color(1, 1, 1, 0.16f), UIKit.Circle, "Ring");
            ring.raycastTarget = false;
            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = Vector2.zero;
            ring.rectTransform.sizeDelta = new Vector2(300, 300);
            ring.rectTransform.anchoredPosition = new Vector2(260, 250);
            var knob = UIKit.Panel(ring.rectTransform, new Color(1, 1, 1, 0.55f), UIKit.Circle, "Knob");
            knob.raycastTarget = false;
            knob.rectTransform.PlaceFixed(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130, 130));
            var joy = joyArea.gameObject.AddComponent<VirtualJoystick>();
            joy.ring = ring.rectTransform; joy.knob = knob.rectTransform;
            joy.enabled = false; joy.enabled = true;

            // Right-hand buttons.
            var br = new Vector2(1, 0);
            HoldButton.Make(root, "▲", Palette.Gold, br, new Vector2(-190, 200), 230, () => { PlayerControls.PressJump(); PlayerControls.TouchJumpHeld = true; Haptics.Tap(); }, () => PlayerControls.TouchJumpHeld = false, 80);
            HoldButton.Make(root, "»", Palette.Turquoise, br, new Vector2(-400, 130), 160, () => { PlayerControls.PressDive(); Haptics.Tap(); }, null, 60);
            if (mode != null && mode.ActionLabel != null)
                HoldButton.Make(root, mode.ActionLabel, Palette.Pink, br, new Vector2(-360, 340), 150, () => { PlayerControls.PressAction(); Haptics.Tap(); }, null, 60);
            if (mode != null && mode.ShowSneak)
            {
                var sb = HoldButton.Make(root, "○", Palette.Violet, br, new Vector2(-170, 440), 130, ToggleSneak, null, 50);
                sneakLabel = sb.GetComponentInChildren<Text>();
            }

            // Top bar: pause, emote, chat.
            var tl = new Vector2(0, 1);
            HoldButton.Make(root, "II", UIKit.PanelColor, tl, new Vector2(90, -80), 110, OpenPause, null, 40).GetComponentInChildren<Text>().color = Palette.Cloud;
            HoldButton.Make(root, "☺", Palette.Cloud, new Vector2(1, 1), new Vector2(-90, -80), 110, ToggleEmotes, null, 52);
            HoldButton.Make(root, "…", Palette.Cloud, new Vector2(1, 1), new Vector2(-220, -80), 110, ToggleChat, null, 52);

            topLeft = UIKit.Label(root, "", 40, Palette.Cloud, TextAnchor.MiddleLeft, FontStyle.Bold, "TopLeft");
            topLeft.rectTransform.Place(tl, new Vector2(170, -80), new Vector2(760, 90), new Vector2(0, 0.5f));

            var timerBg = UIKit.Panel(root, UIKit.PanelColor, UIKit.Rounded, "TimerBg");
            timerBg.rectTransform.PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(300, 100), new Vector2(0.5f, 1));
            timer = UIKit.Label(timerBg.rectTransform, "", 52, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, "Timer");
            timer.rectTransform.Stretch();
            status = UIKit.Label(root, "", 38, Palette.Cloud, TextAnchor.MiddleCenter, FontStyle.Bold, "Status");
            status.rectTransform.PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(1300, 70), new Vector2(0.5f, 1));

            // Race progress bar along the top.
            progressTrack = UIKit.Panel(root, new Color(1, 1, 1, 0.18f), UIKit.RoundedSmall, "Progress");
            progressTrack.raycastTarget = false;
            progressTrack.rectTransform.PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -220), new Vector2(900, 16), new Vector2(0.5f, 1));
            progressTrack.gameObject.SetActive(false);

            announce = UIKit.Label(root, "", 140, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold, "Announce");
            announce.rectTransform.PlaceFixed(new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1700, 260));
            announce.raycastTarget = false;

            // Interact prompt (also tappable).
            promptBg = UIKit.Panel(root, Palette.Violet, UIKit.Rounded, "Prompt");
            promptBg.rectTransform.PlaceFixed(new Vector2(0.5f, 0), new Vector2(0, 260), new Vector2(760, 100), new Vector2(0.5f, 0));
            prompt = UIKit.Label(promptBg.rectTransform, "", 38, Palette.Cloud, TextAnchor.MiddleCenter, FontStyle.Bold);
            prompt.rectTransform.Stretch(20, 6, 20, 6);
            var pb = promptBg.gameObject.AddComponent<Button>();
            pb.onClick.AddListener(() => PlayerControls.PressAction());
            promptBg.gameObject.SetActive(false);

            blindfold = UIKit.Panel(root, new Color(0.03f, 0.03f, 0.08f, 0.97f), null, "Blindfold");
            blindfold.sprite = null; blindfold.rectTransform.Stretch(); blindfold.raycastTarget = false;
            UIKit.Label(blindfold.rectTransform, "1… 2… 3…", 80, Palette.Cloud).rectTransform.Stretch();
            blindfold.gameObject.SetActive(false);

            BuildEmotes(root);
            BuildChat(root);
            BuildPause(root);
        }

        void ToggleSneak()
        {
            sneakToggle = !sneakToggle;
            PlayerControls.TouchSneak = sneakToggle;
            if (sneakLabel) sneakLabel.color = sneakToggle ? Palette.Gold : Palette.Ink;
        }

        // ---------------------------------------------------------------- public API used by modes
        public void Announce(string text, Color color, float duration, bool big = true)
        {
            if (announce == null) return;
            announce.text = text;
            announce.color = color;
            announce.fontSize = big ? 140 : 80;
            announceBig = big;
            announceStart = Time.unscaledTime;
            announceUntil = Time.unscaledTime + duration;
        }

        public void SetStatus(string s) { if (status) status.text = s ?? ""; }
        public void SetTimer(string s) { if (timer) timer.text = s ?? ""; }
        public void SetTopLeft(string s) { if (topLeft) topLeft.text = s ?? ""; }
        public void SetBlindfold(bool on) { if (blindfold) blindfold.gameObject.SetActive(on); }

        public void SetInteractPrompt(string text)
        {
            if (promptBg == null) return;
            bool on = !string.IsNullOrEmpty(text);
            if (promptBg.gameObject.activeSelf != on) promptBg.gameObject.SetActive(on);
            if (on) prompt.text = text;
        }

        // ---------------------------------------------------------------- per-frame
        public override void Tick(float dt)
        {
            if (announce != null)
            {
                float left = announceUntil - Time.unscaledTime;
                float age = Time.unscaledTime - announceStart;
                var c = announce.color; c.a = Mathf.Clamp01(left / 0.25f);
                announce.color = c;
                float pop = announceBig ? 1f + Mathf.Max(0, 0.35f - age) * 1.4f : 1f;
                announce.rectTransform.localScale = Vector3.one * pop;
            }
            if (mode == null) return;

            // Interact prompt from nearby zones.
            var player = mode.Player;
            if (player != null)
            {
                var zone = InteractZone.ForPlayer(player);
                if (zone != null && !string.IsNullOrEmpty(zone.promptKey)) SetInteractPrompt("♦ " + Loc.T(zone.promptKey));
                else if (zone == null && promptOwnedByZone) SetInteractPrompt(null);
                promptOwnedByZone = zone != null;
            }

            UpdateProgress();
            UpdateNameplates();
            if (Input.GetKeyDown(KeyCode.Tab)) ToggleChat();
        }
        bool promptOwnedByZone;

        void UpdateProgress()
        {
            if (mode.Player == null) return;
            float p = mode.Progress01(mode.Player);
            bool show = p >= 0f;
            if (progressTrack.gameObject.activeSelf != show) progressTrack.gameObject.SetActive(show);
            if (!show) return;
            var track = progressTrack.rectTransform;
            float w = track.rect.width;
            int i = 0;
            foreach (var b in mode.Birds)
            {
                if (b == null) continue;
                bool me = b == mode.Player;
                RectTransform dot;
                if (me)
                {
                    if (progressPlayer == null)
                    {
                        var img = UIKit.Panel(track, Palette.Gold, UIKit.Circle, "Me"); img.raycastTarget = false;
                        progressPlayer = img.rectTransform;
                        progressPlayer.anchorMin = progressPlayer.anchorMax = new Vector2(0, 0.5f);
                        progressPlayer.sizeDelta = new Vector2(46, 46);
                    }
                    dot = progressPlayer;
                }
                else
                {
                    while (progressDots.Count <= i)
                    {
                        var img = UIKit.Panel(track, new Color(1, 1, 1, 0.8f), UIKit.Circle, "Dot"); img.raycastTarget = false;
                        var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 0.5f); r.sizeDelta = new Vector2(24, 24);
                        progressDots.Add(r);
                    }
                    dot = progressDots[i++];
                }
                float v = Mathf.Clamp01(mode.Progress01(b));
                float x = Loc.Rtl ? (1f - v) * w : v * w;
                dot.anchoredPosition = new Vector2(x, 0);
            }
            if (progressPlayer) progressPlayer.SetAsLastSibling();
        }

        void UpdateNameplates()
        {
            var cam = ThirdPersonCamera.Instance != null ? ThirdPersonCamera.Instance.Cam : null;
            if (cam == null) return;
            var canvasRect = (RectTransform)nameLayer;
            foreach (var b in mode.Birds)
            {
                if (b == null) continue;
                if (!plates.TryGetValue(b, out var t) || t == null)
                {
                    string tag = b.IsBot ? "  [" + Loc.T("common.bot") + "]" : (b == mode.Player ? "  [" + Loc.T("common.you") + "]" : "");
                    t = UIKit.Label(nameLayer, b.DisplayName + tag, 28, b == mode.Player ? Palette.Gold : (b.Team == 0 ? Palette.Lighten(Palette.TeamBlue, 0.4f) : b.Team == 1 ? Palette.TeamGold : Palette.Cloud), TextAnchor.MiddleCenter, FontStyle.Bold, "Plate");
                    t.raycastTarget = false;
                    t.resizeTextForBestFit = false;
                    t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    t.rectTransform.sizeDelta = new Vector2(420, 50);
                    plates[b] = t;
                }
                Vector3 world = b.transform.position + Vector3.up * 2.3f;
                Vector3 sp = cam.WorldToScreenPoint(world);
                bool visible = sp.z > 0 && sp.z < 45f && !b.Hidden && mode.ShowNameplate(b) && b.gameObject.activeInHierarchy;
                if (t.gameObject.activeSelf != visible) t.gameObject.SetActive(visible);
                if (!visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out var local);
                t.rectTransform.anchoredPosition = local;
                float s = Mathf.Clamp(14f / sp.z, 0.55f, 1.2f);
                t.rectTransform.localScale = Vector3.one * s;
            }
        }

        // ---------------------------------------------------------------- emote wheel
        void BuildEmotes(RectTransform root)
        {
            emotePanel = UIKit.Shadowed(root, UIKit.PanelColor, "Emotes").rectTransform;
            emotePanel.PlaceFixed(new Vector2(1, 1), new Vector2(-60, -160), new Vector2(760, 560), new Vector2(1, 1));
            UIKit.Label(emotePanel, Loc.T("emote.title"), 40, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                .PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(700, 60), new Vector2(0.5f, 1));
            var grid = UIKit.Rect("Grid", emotePanel);
            grid.Stretch(24, 100, 24, 24);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(226, 100); g.spacing = new Vector2(12, 12);
            g.childAlignment = TextAnchor.UpperCenter;
            var profile = App.Instance.Profile;
            foreach (var def in Roster.Emotes)
            {
                var e = EmoteFromId(def.id);
                bool unlocked = profile.IsUnlocked(def);
                string label = unlocked ? Loc.T(def.nameKey) : Loc.T("common.level") + " " + def.unlockLevel;
                var b = UIKit.Button(grid, label, () =>
                {
                    if (!unlocked) return;
                    mode?.OnPlayerEmote(e);
                    emotePanel.gameObject.SetActive(false);
                }, unlocked ? ButtonStyle.Secondary : ButtonStyle.Dark, 30);
                if (!unlocked) b.interactable = false;
            }
            emotePanel.gameObject.SetActive(false);
        }

        public static Emote EmoteFromId(string id)
        {
            switch (id)
            {
                case "wave": return Emote.Wave;
                case "laugh": return Emote.Laugh;
                case "cry": return Emote.Cry;
                case "angry": return Emote.Angry;
                case "surprised": return Emote.Surprised;
                case "dance_waddle": return Emote.DanceWaddle;
                case "dance_spin": return Emote.DanceSpin;
                case "dance_flap": return Emote.DanceFlap;
                case "dance_hop": return Emote.DanceHop;
                case "victory": return Emote.Victory;
                default: return Emote.None;
            }
        }

        void ToggleEmotes()
        {
            bool on = !emotePanel.gameObject.activeSelf;
            emotePanel.gameObject.SetActive(on);
            if (on) chatPanel.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- chat
        void BuildChat(RectTransform root)
        {
            var chat = App.Instance.Chat;
            chatPanel = UIKit.Shadowed(root, UIKit.PanelColor, "Chat").rectTransform;
            chatPanel.PlaceFixed(new Vector2(1, 1), new Vector2(-60, -160), new Vector2(820, 780), new Vector2(1, 1));
            UIKit.Label(chatPanel, Loc.T("chat.title"), 38, Palette.Gold, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform
                .PlaceFixed(new Vector2(0, 1), new Vector2(30, -18), new Vector2(420, 56), new Vector2(0, 1));
            var voice = UIKit.Label(chatPanel, "" + Loc.T("chat.voice_off"), 24, UIKit.TextDim, TextAnchor.MiddleRight);
            voice.rectTransform.PlaceFixed(new Vector2(1, 1), new Vector2(-30, -18), new Vector2(340, 56), new Vector2(1, 1));
            var note = UIKit.Label(chatPanel, Loc.T("chat.local_note"), 24, UIKit.TextDim, TextAnchor.MiddleLeft);
            note.rectTransform.PlaceFixed(new Vector2(0, 1), new Vector2(30, -74), new Vector2(760, 40), new Vector2(0, 1));

            var listHost = UIKit.Rect("ListHost", chatPanel);
            listHost.Stretch(20, 125, 20, 250);
            chatList = UIKit.ScrollList(listHost, out chatScroll, 8f);

            var quick = UIKit.Row(chatPanel, 8);
            ((RectTransform)quick.transform).Stretch(20, 540, 20, 150);
            for (int i = 1; i <= 4; i++)
            {
                string key = "chat.quick" + i;
                UIKit.Button(quick.transform, Loc.T(key), () => Send(Loc.Raw(key)), ButtonStyle.Ghost, 24);
            }
            var row = UIKit.Row(chatPanel, 10);
            ((RectTransform)row.transform).Stretch(20, 650, 20, 24);
            InputField input = null;
            input = UIKit.Input(row.transform, "", "…", s => { }, ChatModeration.MaxLength);
            input.Size(-1, -1, 3);
            UIKit.Button(row.transform, Loc.T("chat.send"), () => { if (input != null) { Send(input.text); input.text = ""; } }, ButtonStyle.Primary, 30).Size(-1, -1, 1);

            foreach (var m in chat.History) AddChatLine(m);
            chat.Received -= OnChat;
            chat.Received += OnChat;
            chatPanel.gameObject.SetActive(false);
        }

        public override void OnHide()
        {
            if (App.Instance != null && App.Instance.Chat != null) App.Instance.Chat.Received -= OnChat;
            Time.timeScale = 1f;
        }

        void Send(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (!App.Instance.Chat.Send(text)) UIRoot.Instance.Toast("…");
        }

        void OnChat(ChatMessage m)
        {
            if (chatList == null) return;
            AddChatLine(m);
            if (!chatPanel.gameObject.activeSelf && !m.system && mode != null)
            {
                // speech bubble-ish: show the latest line in the status area briefly
                UIRoot.Instance.Toast(Loc.Display(m.senderName + ": " + m.text), 1.6f);
            }
        }

        void AddChatLine(ChatMessage m)
        {
            var line = UIKit.Rect("Line", chatList);
            line.Size(54);
            string who = m.system ? "" : m.senderName + (m.fromBot ? " [" + Loc.Raw("common.bot") + "]" : "") + ": ";
            var t = UIKit.Label(line, Loc.Display(who + m.text), 28, m.system ? UIKit.TextDim : Palette.Cloud, TextAnchor.MiddleLeft);
            t.rectTransform.Stretch(8, 0, m.fromBot ? 300 : 8, 0);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 18;
            if (m.fromBot && !m.system)
            {
                string name = m.senderName;
                var act = UIKit.Row(line, 6);
                ((RectTransform)act.transform).Place(new Vector2(1, 0.5f), Vector2.zero, new Vector2(290, 50), new Vector2(1, 0.5f));
                UIKit.Button(act.transform, Loc.T("chat.mute"), () => { Moderation.ToggleMute(name); UIRoot.Instance.Toast(Loc.T("chat.mute") + ": " + name); }, ButtonStyle.Dark, 20);
                UIKit.Button(act.transform, Loc.T("chat.block"), () => { Moderation.Block(name); UIRoot.Instance.Toast(Loc.T("chat.block") + ": " + name); }, ButtonStyle.Dark, 20);
                UIKit.Button(act.transform, Loc.T("chat.report"), () => { Moderation.Report(name, "chat", m.text); UIRoot.Instance.Toast(Loc.T("chat.reported")); }, ButtonStyle.Danger, 20);
            }
            Canvas.ForceUpdateCanvases();
            if (chatScroll) chatScroll.verticalNormalizedPosition = 0f;
        }

        void ToggleChat()
        {
            bool on = !chatPanel.gameObject.activeSelf;
            chatPanel.gameObject.SetActive(on);
            if (on) emotePanel.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- pause
        void BuildPause(RectTransform root)
        {
            var blocker = UIKit.Panel(root, new Color(0.04f, 0.04f, 0.12f, 0.75f), null, "Pause");
            blocker.sprite = null; blocker.rectTransform.Stretch();
            pausePanel = blocker.rectTransform;
            var card = UIKit.Shadowed(pausePanel, UIKit.PanelColor, "Card");
            card.rectTransform.PlaceFixed(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 640));
            UIKit.Label(card.rectTransform, Loc.T("hud.paused"), 64, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                .PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(700, 90), new Vector2(0.5f, 1));
            var col = UIKit.Column(card.rectTransform, 22);
            ((RectTransform)col.transform).Stretch(80, 170, 80, 50);
            UIKit.Button(col.transform, Loc.T("hud.resume"), ClosePause, ButtonStyle.Primary, 42).Size(110);
            UIKit.Button(col.transform, Loc.T("hud.restart"), () => { ClosePause(); App.Instance.RestartMatch(); }, ButtonStyle.Secondary, 42).Size(110);
            UIKit.Button(col.transform, Loc.T("hud.quit"), () => { ClosePause(); App.Instance.QuitToMenu(); }, ButtonStyle.Danger, 42).Size(110);
            pausePanel.gameObject.SetActive(false);
        }

        void OpenPause()
        {
            pausePanel.gameObject.SetActive(true);
            pausePanel.SetAsLastSibling();
            PlayerControls.Reset();
            Time.timeScale = 0f; // offline only: there is no shared simulation to pause for others
        }

        void ClosePause()
        {
            pausePanel.gameObject.SetActive(false);
            Time.timeScale = 1f;
        }

        public override bool OnBack()
        {
            if (pausePanel != null && pausePanel.gameObject.activeSelf) ClosePause();
            else if (chatPanel != null && chatPanel.gameObject.activeSelf) chatPanel.gameObject.SetActive(false);
            else if (emotePanel != null && emotePanel.gameObject.activeSelf) emotePanel.gameObject.SetActive(false);
            else OpenPause();
            return true;
        }
    }
}
