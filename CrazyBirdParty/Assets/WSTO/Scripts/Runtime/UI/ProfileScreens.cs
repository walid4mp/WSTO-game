using UnityEngine;
using UnityEngine.UI;
using WSTO.Logic;

namespace WSTO
{
    public class ProfileScreen : UIScreen
    {
        protected override void Build(RectTransform root)
        {
            var p = App.Instance.Profile;
            Backdrop(root);
            Header(root, "profile.title");

            var left = UIKit.Shadowed(root, UIKit.PanelColor, "Stats");
            left.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(60, -60), new Vector2(760, 760), new Vector2(0, 0.5f));
            var col = UIKit.Column(left.rectTransform, 12);
            ((RectTransform)col.transform).Stretch(36, 30, 36, 30);
            UIKit.Label(col.transform, p.playerName, 54, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).Size(80);
            UIKit.Label(col.transform, Loc.T("common.level") + " " + p.level + "  ·  " + p.coins + " " + Loc.T("common.coins"), 34, Palette.Cloud).Size(56);
            UIKit.ProgressBar(col.transform, p.xpIntoLevel / (float)ProgressionRules.XpToNextLevel(p.level), Palette.Turquoise, out _).Size(22);
            UIKit.Label(col.transform, Loc.T("profile.stats"), 38, Palette.Turquoise, TextAnchor.MiddleLeft, FontStyle.Bold).Size(64);
            Stat(col.transform, "stat.matches", p.stats.matchesPlayed.ToString());
            Stat(col.transform, "stat.wins", p.stats.wins.ToString());
            Stat(col.transform, "stat.finishes", p.stats.raceFinishes.ToString());
            Stat(col.transform, "stat.falls", p.stats.falls.ToString());
            Stat(col.transform, "stat.pranks", p.stats.pranksLanded.ToString());
            Stat(col.transform, "stat.best", p.stats.bestRaceTime > 0 ? RaceStandings.FormatTime(p.stats.bestRaceTime) : "-");

            var right = UIKit.Shadowed(root, UIKit.PanelColor, "Achievements");
            right.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-60, -60), new Vector2(760, 760), new Vector2(1, 0.5f));
            UIKit.Label(right.rectTransform, Loc.T("profile.achievements"), 38, Palette.Turquoise, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                .PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(700, 64), new Vector2(0.5f, 1));
            var host = UIKit.Rect("Host", right.rectTransform); host.Stretch(30, 100, 30, 30);
            var list = UIKit.ScrollList(host, out _, 10);
            foreach (var a in Achievements.All)
            {
                bool got = p.achievements.Contains(a.id);
                var row = UIKit.Panel(list, got ? Palette.Violet.WithAlpha(0.8f) : UIKit.PanelLight, UIKit.RoundedSmall, "Ach");
                row.Size(80);
                UIKit.Label(row.rectTransform, (got ? "● " : "× ") + Loc.T(a.nameKey), 30, got ? Palette.Gold : UIKit.TextDim, TextAnchor.MiddleLeft).rectTransform.Stretch(20, 4, 20, 4);
            }
        }

        static void Stat(Transform parent, string key, string value)
        {
            var row = UIKit.Rect("Stat", parent);
            row.Size(52);
            UIKit.Label(row, Loc.T(key), 30, UIKit.TextDim, TextAnchor.MiddleLeft).rectTransform.Stretch(0, 0, 200, 0);
            UIKit.Label(row, value, 32, Palette.Cloud, TextAnchor.MiddleRight, FontStyle.Bold).rectTransform.Stretch(400, 0, 0, 0);
        }
    }

    /// <summary>Choose your bird. The menu podium shows the selection in 3D.</summary>
    public class CharacterSelectScreen : UIScreen
    {
        string focused;

        protected override void Build(RectTransform root)
        {
            var p = App.Instance.Profile;
            if (string.IsNullOrEmpty(focused)) focused = p.selectedBird;
            Header(root, "chars.title");

            var listCard = UIKit.Shadowed(root, UIKit.PanelColor, "List");
            listCard.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(40, -60), new Vector2(520, 800), new Vector2(0, 0.5f));
            var host = UIKit.Rect("Host", listCard.rectTransform); host.Stretch(18, 18, 18, 18);
            var list = UIKit.ScrollList(host, out _, 10);
            foreach (var b in Roster.Birds)
            {
                var bird = b;
                bool unlocked = p.IsUnlocked(b);
                var btn = UIKit.Button(list, b.displayName + (unlocked ? "" : "  × " + b.unlockLevel), () => { focused = bird.id; Preview(bird); Rebuild(); },
                    bird.id == focused ? ButtonStyle.Primary : ButtonStyle.Dark, 34);
                btn.Size(96);
                var dot = UIKit.Panel(btn.transform, Palette.Hex(b.bodyHex), UIKit.Circle, "Dot");
                dot.raycastTarget = false;
                dot.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(60, 60), new Vector2(0, 0.5f));
            }

            var def = Roster.GetBird(focused);
            var info = UIKit.Shadowed(root, UIKit.PanelColor, "Info");
            info.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-40, -60), new Vector2(620, 800), new Vector2(1, 0.5f));
            var col = UIKit.Column(info.rectTransform, 16);
            ((RectTransform)col.transform).Stretch(36, 36, 36, 36);
            UIKit.Label(col.transform, def.displayName, 70, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).Size(100);
            UIKit.Label(col.transform, Loc.T(def.titleKey), 36, Palette.Turquoise, TextAnchor.MiddleCenter, FontStyle.Bold).Size(70);
            var d = UIKit.Label(col.transform, Loc.T(def.personalityKey), 30, Palette.Cloud);
            d.Size(260);
            bool isSel = p.selectedBird == def.id;
            bool ok = p.IsUnlocked(def);
            var sel = UIKit.Button(col.transform, isSel ? Loc.T("common.selected") : ok ? Loc.T("common.select") : Loc.T("common.locked") + " · " + Loc.T("common.level") + " " + def.unlockLevel, () =>
            {
                if (!ok || isSel) return;
                p.selectedBird = def.id;
                p.hat = p.eyes = p.neck = ""; // new bird wears its own signature look
                App.Instance.SaveProfile();
                App.Instance.RefreshPreview();
                AudioManager.Play(Sfx.Cheer, 0.6f);
                Rebuild();
            }, isSel ? ButtonStyle.Ghost : ok ? ButtonStyle.Primary : ButtonStyle.Dark, 42);
            sel.Size(120);
            sel.interactable = ok && !isSel;
        }

        void Preview(BirdDefinition def)
        {
            var app = App.Instance;
            if (app.PreviewBird == null) return;
            // Temporarily show the focused bird on the podium.
            string keep = app.Profile.selectedBird;
            string h = app.Profile.hat, e = app.Profile.eyes, n = app.Profile.neck;
            app.Profile.selectedBird = def.id; app.Profile.hat = app.Profile.eyes = app.Profile.neck = "";
            app.RefreshPreview();
            app.Profile.selectedBird = keep; app.Profile.hat = h; app.Profile.eyes = e; app.Profile.neck = n;
            AudioManager.Play(Sfx.Chirp, 0.7f, Random.Range(0.9f, 1.2f));
        }

        void Rebuild()
        {
            if (Root == null) return;
            var parent = (RectTransform)Root.parent; Destroy(); Create(parent);
        }

        public override void OnHide()
        {
            if (focused != App.Instance.Profile.selectedBird) App.Instance.RefreshPreview();
            focused = null;
        }
    }

    /// <summary>Wardrobe: hats, eyewear and neck items. Earned with coins / levels only (no real money).</summary>
    public class CustomizeScreen : UIScreen
    {
        CosmeticSlot slot = CosmeticSlot.Hat;

        protected override void Build(RectTransform root)
        {
            var p = App.Instance.Profile;
            Header(root, "custom.title");
            var tabs = UIKit.Row(root, 14, "Tabs");
            ((RectTransform)tabs.transform).Place(new Vector2(0, 1), new Vector2(40, -170), new Vector2(700, 90), new Vector2(0, 1));
            Tab(tabs.transform, CosmeticSlot.Hat, "custom.hat");
            Tab(tabs.transform, CosmeticSlot.Eyes, "custom.eyes");
            Tab(tabs.transform, CosmeticSlot.Neck, "custom.neck");

            var card = UIKit.Shadowed(root, UIKit.PanelColor, "Items");
            card.rectTransform.Place(new Vector2(0, 0), new Vector2(40, 40), new Vector2(700, 640), new Vector2(0, 0));
            var host = UIKit.Rect("Host", card.rectTransform); host.Stretch(18, 18, 18, 18);
            var list = UIKit.ScrollList(host, out _, 10);

            string current = slot == CosmeticSlot.Hat ? p.hat : slot == CosmeticSlot.Eyes ? p.eyes : p.neck;
            var def = UIKit.Button(list, Loc.T("custom.default"), () => Equip(""), string.IsNullOrEmpty(current) ? ButtonStyle.Primary : ButtonStyle.Dark, 32);
            def.Size(86);
            foreach (var item in Roster.Cosmetics)
            {
                if (item.slot != slot) continue;
                var it = item;
                bool owned = p.IsUnlocked(item);
                string label = Loc.T(item.nameKey);
                if (!owned)
                {
                    if (p.level < item.unlockLevel) label += "   × " + Loc.T("common.level") + " " + item.unlockLevel;
                    else if (item.coinPrice > 0) label += "   ● " + item.coinPrice;
                }
                var b = UIKit.Button(list, label, () => OnItem(it), current == item.id ? ButtonStyle.Primary : owned ? ButtonStyle.Secondary : ButtonStyle.Dark, 32);
                b.Size(86);
                var sw = UIKit.Panel(b.transform, string.IsNullOrEmpty(item.colorHex) ? UIKit.PanelLight : Palette.Hex(item.colorHex), UIKit.Circle, "Swatch");
                sw.raycastTarget = false;
                sw.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(54, 54), new Vector2(0, 0.5f));
            }
        }

        void Tab(Transform parent, CosmeticSlot s, string key)
        {
            UIKit.Button(parent, Loc.T(key), () => { slot = s; Rebuild(); }, slot == s ? ButtonStyle.Accent : ButtonStyle.Dark, 34);
        }

        void OnItem(CosmeticItem item)
        {
            var p = App.Instance.Profile;
            if (p.IsUnlocked(item)) { Equip(item.id); return; }
            if (p.level < item.unlockLevel) { UIRoot.Instance.Toast(Loc.T("common.locked") + " · " + Loc.T("common.level") + " " + item.unlockLevel); return; }
            if (p.coins < item.coinPrice) { UIRoot.Instance.Toast("● " + p.coins + " / " + item.coinPrice); return; }
            UIRoot.Instance.Modal(Loc.T("common.buy") + " " + Loc.T(item.nameKey) + "  (● " + item.coinPrice + ")", Loc.T("common.buy"), () =>
            {
                if (ProfileOps.TryBuy(p, item)) { AudioManager.Play(Sfx.Coin); Equip(item.id); }
            }, Loc.T("common.cancel"));
        }

        void Equip(string id)
        {
            var p = App.Instance.Profile;
            switch (slot)
            {
                case CosmeticSlot.Hat: p.hat = id; break;
                case CosmeticSlot.Eyes: p.eyes = id; break;
                default: p.neck = id; break;
            }
            App.Instance.SaveProfile();
            var target = App.Instance.WardrobeTarget;
            App.Instance.ApplyLook(target);
            if (target != null) target.TryEmote(Emote.Surprised);
            AudioManager.Play(Sfx.Pop);
            Rebuild();
        }

        void Rebuild()
        {
            if (Root == null) return;
            var parent = (RectTransform)Root.parent; Destroy(); Create(parent);
        }
    }

    public class RewardsScreen : UIScreen
    {
        protected override void Build(RectTransform root)
        {
            var p = App.Instance.Profile;
            Missions.Ensure(p, App.TodayKey());
            Backdrop(root);
            Header(root, "rewards.title");

            var left = UIKit.Shadowed(root, UIKit.PanelColor, "Daily");
            left.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(60, -60), new Vector2(860, 760), new Vector2(0, 0.5f));
            UIKit.Label(left.rectTransform, Loc.T("rewards.daily"), 40, Palette.Turquoise, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                .PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(800, 64), new Vector2(0.5f, 1));
            var col = UIKit.Column(left.rectTransform, 16);
            ((RectTransform)col.transform).Stretch(30, 110, 30, 30);
            foreach (var m in p.missions)
            {
                var mission = m;
                var row = UIKit.Panel(col.transform, UIKit.PanelLight, UIKit.RoundedSmall, "Mission");
                row.Size(170);
                UIKit.Label(row.rectTransform, Loc.F("mission." + m.kind, m.target), 32, Palette.Cloud, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform
                    .Place(new Vector2(0, 1), new Vector2(24, -14), new Vector2(520, 60), new Vector2(0, 1));
                UIKit.Label(row.rectTransform, "+" + m.rewardXp + " XP  ·  +" + m.rewardCoins + " ●", 28, Palette.Gold, TextAnchor.MiddleLeft).rectTransform
                    .Place(new Vector2(0, 0), new Vector2(24, 60), new Vector2(520, 50), new Vector2(0, 0));
                UIKit.ProgressBar(row.rectTransform, Mathf.Clamp01(m.progress / (float)m.target), Palette.Turquoise, out _).rectTransform
                    .Place(new Vector2(0, 0), new Vector2(24, 24), new Vector2(520, 18), new Vector2(0, 0));
                var b = UIKit.Button(row.rectTransform, m.claimed ? Loc.T("common.claimed") : Loc.T("common.claim"), () =>
                {
                    if (Missions.Claim(p, mission, out int lv))
                    {
                        AudioManager.Play(Sfx.Coin);
                        if (lv > 0) UIRoot.Instance.Toast(Loc.T("results.levelup"), 2f, Palette.Violet);
                        App.Instance.SaveProfile();
                        Rebuild();
                    }
                }, m.Complete && !m.claimed ? ButtonStyle.Primary : ButtonStyle.Dark, 32);
                ((RectTransform)b.transform).Place(new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(220, 100), new Vector2(1, 0.5f));
                b.interactable = m.Complete && !m.claimed;
            }

            var right = UIKit.Shadowed(root, UIKit.PanelColor, "Ach");
            right.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-60, -60), new Vector2(760, 760), new Vector2(1, 0.5f));
            UIKit.Label(right.rectTransform, Loc.T("rewards.achievements"), 40, Palette.Turquoise, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform
                .PlaceFixed(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(700, 64), new Vector2(0.5f, 1));
            var host = UIKit.Rect("Host", right.rectTransform); host.Stretch(24, 100, 24, 24);
            var list = UIKit.ScrollList(host, out _, 10);
            foreach (var a in Achievements.All)
            {
                var ach = a;
                bool got = p.achievements.Contains(a.id), claimed = p.claimedAchievements.Contains(a.id);
                var row = UIKit.Panel(list, got ? Palette.Violet.WithAlpha(0.7f) : UIKit.PanelLight, UIKit.RoundedSmall, "Row");
                row.Size(96);
                UIKit.Label(row.rectTransform, (got ? "● " : "× ") + Loc.T(a.nameKey), 28, got ? Palette.Cloud : UIKit.TextDim, TextAnchor.MiddleLeft).rectTransform.Stretch(20, 4, 230, 4);
                var b = UIKit.Button(row.rectTransform, claimed ? Loc.T("common.claimed") : "+" + a.rewardCoins + " ●", () =>
                {
                    if (Achievements.Claim(p, ach.id)) { AudioManager.Play(Sfx.Coin); App.Instance.SaveProfile(); Rebuild(); }
                }, got && !claimed ? ButtonStyle.Primary : ButtonStyle.Dark, 28);
                ((RectTransform)b.transform).Place(new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(200, 76), new Vector2(1, 0.5f));
                b.interactable = got && !claimed;
            }
        }

        void Rebuild()
        {
            if (Root == null) return;
            var parent = (RectTransform)Root.parent; Destroy(); Create(parent);
        }
    }
}
