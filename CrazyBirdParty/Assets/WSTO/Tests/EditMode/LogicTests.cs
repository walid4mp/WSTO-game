using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using WSTO.Logic;

namespace WSTO.Tests
{
    public class ProgressionTests
    {
        [Test]
        public void XpCurveGrows()
        {
            Assert.AreEqual(100, ProgressionRules.XpToNextLevel(1));
            Assert.Greater(ProgressionRules.XpToNextLevel(10), ProgressionRules.XpToNextLevel(9));
            Assert.AreEqual(100, ProgressionRules.XpToNextLevel(0));
        }

        [Test]
        public void ApplyXpLevelsUpAndKeepsRemainder()
        {
            int level = 1, xp = 0;
            int gained = ProgressionRules.ApplyXp(ref level, ref xp, 250); // 100 (L1) + 142 (L2) = 242
            Assert.AreEqual(2, gained);
            Assert.AreEqual(3, level);
            Assert.AreEqual(8, xp);
        }

        [Test]
        public void ApplyXpIgnoresNegativeAndCapsAtMax()
        {
            int level = 1, xp = 0;
            Assert.AreEqual(0, ProgressionRules.ApplyXp(ref level, ref xp, -500));
            Assert.AreEqual(1, level);
            ProgressionRules.ApplyXp(ref level, ref xp, int.MaxValue / 2);
            Assert.AreEqual(ProgressionRules.MaxLevel, level);
            Assert.AreEqual(0, xp);
        }

        [Test]
        public void RewardsAreClampedAndWinnerGetsMore()
        {
            var win = ProgressionRules.ComputeMatchReward(new MatchOutcome { mode = GameModeId.CrazyRace, placement = 1, playerCount = 8, won = true, finished = true, knockouts = 99 });
            var last = ProgressionRules.ComputeMatchReward(new MatchOutcome { mode = GameModeId.CrazyRace, placement = 8, playerCount = 8, finished = false });
            Assert.LessOrEqual(win.xp, ProgressionRules.MaxXpPerMatch);
            Assert.LessOrEqual(win.coins, ProgressionRules.MaxCoinsPerMatch);
            Assert.Greater(win.xp, last.xp);
            Assert.Greater(last.xp, 0, "Losing still rewards something");
            Assert.AreEqual(0, ProgressionRules.ComputeMatchReward(null).xp);
        }

        [Test]
        public void FallsAreNeverPunished()
        {
            var a = ProgressionRules.ComputeMatchReward(new MatchOutcome { mode = GameModeId.CrazyRace, placement = 3, playerCount = 6, falls = 0 });
            var b = ProgressionRules.ComputeMatchReward(new MatchOutcome { mode = GameModeId.CrazyRace, placement = 3, playerCount = 6, falls = 40 });
            Assert.AreEqual(a.xp, b.xp);
            Assert.AreEqual(a.coins, b.coins);
        }
    }

    public class RoomCodeTests
    {
        [Test]
        public void GeneratedCodesAreValid()
        {
            var rng = new Random(1);
            for (int i = 0; i < 500; i++)
            {
                string c = RoomCode.Generate(rng);
                Assert.AreEqual(RoomCode.Length, c.Length);
                Assert.IsTrue(RoomCode.IsValid(c), c);
            }
        }

        [Test]
        public void NormalizeHandlesSpacingAndCase()
        {
            Assert.AreEqual("ABC234", RoomCode.Normalize(" abc-234 "));
            Assert.IsNull(RoomCode.Normalize("ABC10O"), "ambiguous characters are rejected");
            Assert.IsNull(RoomCode.Normalize("ABC"));
            Assert.IsNull(RoomCode.Normalize(null));
            Assert.IsNull(RoomCode.Normalize("ABCDEFG"));
        }
    }

    public class RosterTests
    {
        [Test]
        public void AtLeastSixOriginalBirdsWithUniqueIds()
        {
            Assert.GreaterOrEqual(Roster.Birds.Count, 6);
            Assert.AreEqual(Roster.Birds.Count, Roster.Birds.Select(b => b.id).Distinct().Count());
            Assert.AreEqual("kiro", Roster.DefaultBirdId);
            Assert.IsNotNull(Roster.GetBird("kiro"));
            Assert.AreEqual(Roster.DefaultBirdId, Roster.GetBird("does-not-exist").id, "unknown ids fall back to Kiro");
        }

        [Test]
        public void EveryReferencedCosmeticExists()
        {
            foreach (var b in Roster.Birds)
                foreach (var id in new[] { b.defaultHat, b.defaultEyes, b.defaultNeck })
                    if (!string.IsNullOrEmpty(id)) Assert.IsNotNull(Roster.GetCosmetic(id), b.id + " -> " + id);
        }

        [Test]
        public void NothingCostsRealMoney()
        {
            // Soft currency only: prices are coins earned in play and at most a few matches' worth.
            foreach (var c in Roster.Cosmetics) Assert.LessOrEqual(c.coinPrice, 1000, c.id);
        }
    }

    public class LocalizationTests
    {
        [Test]
        public void EveryKeyHasThreeNonEmptyTranslations()
        {
            foreach (var kv in StringTable.Entries)
            {
                Assert.AreEqual(3, kv.Value.Length, kv.Key);
                foreach (var s in kv.Value) Assert.IsFalse(string.IsNullOrWhiteSpace(s), kv.Key);
            }
        }

        [Test]
        public void KeysUsedByDataExist()
        {
            var keys = new List<string>();
            foreach (var b in Roster.Birds) { keys.Add(b.titleKey); keys.Add(b.personalityKey); }
            foreach (var c in Roster.Cosmetics) keys.Add(c.nameKey);
            foreach (var e in Roster.Emotes) keys.Add(e.nameKey);
            foreach (var a in Achievements.All) keys.Add(a.nameKey);
            foreach (var k in MissionKinds.All) keys.Add("mission." + k);
            foreach (var l in StringTable.Languages) keys.Add("lang." + l);
            foreach (var k in keys) Assert.IsTrue(StringTable.Entries.ContainsKey(k), "missing key " + k);
        }

        [Test]
        public void FormatPlaceholdersMatchAcrossLanguages()
        {
            foreach (var kv in StringTable.Entries)
            {
                bool en = kv.Value[0].Contains("{0}");
                Assert.AreEqual(en, kv.Value[1].Contains("{0}"), kv.Key + " fr");
                Assert.AreEqual(en, kv.Value[2].Contains("{0}"), kv.Key + " ar");
            }
        }

        [Test]
        public void FallsBackToEnglishThenKey()
        {
            Assert.AreEqual(StringTable.Get("common.ok", "en"), StringTable.Get("common.ok", "xx"));
            Assert.AreEqual("no.such.key", StringTable.Get("no.such.key", "fr"));
            Assert.IsTrue(StringTable.IsRtl("ar"));
            Assert.IsFalse(StringTable.IsRtl("fr"));
        }
    }

    public class ArabicShaperTests
    {
        [Test]
        public void ShapesJoiningLettersIntoPresentationForms()
        {
            // "سلام": seen initial, lam-alef ligature, meem isolated
            string shaped = ArabicShaper.Shape("سلام");
            Assert.AreEqual('\uFEB3', shaped[0]);   // seen initial
            Assert.IsTrue(shaped.Contains('\uFEFC') || shaped.Contains('\uFEFB'), "lam-alef ligature");
            Assert.AreEqual('\uFEE1', shaped[shaped.Length - 1]); // meem isolated
        }

        [Test]
        public void VisualOrderReversesArabicButKeepsLatinRuns()
        {
            string v = ArabicShaper.ToVisual("مرحبا WSTO");
            StringAssert.Contains("WSTO", v, "Latin run must stay readable left-to-right");
            Assert.IsTrue(ArabicShaper.ContainsArabic(v));
            Assert.AreEqual("hello", ArabicShaper.ToVisual("hello"));
        }
    }

    public class ProfileTests
    {
        [Test]
        public void DailyMissionsAreDeterministicAndDistinct()
        {
            var a = Missions.GenerateDaily("2026-12-21");
            var b = Missions.GenerateDaily("2026-12-21");
            Assert.AreEqual(3, a.Count);
            CollectionAssert.AreEqual(a.Select(m => m.id).ToList(), b.Select(m => m.id).ToList());
            Assert.AreEqual(3, a.Select(m => m.kind).Distinct().Count());
        }

        [Test]
        public void MissionProgressAndSingleClaim()
        {
            var p = PlayerProfileData.CreateDefault("T");
            Missions.Ensure(p, "2026-12-21");
            var m = p.missions[0];
            Assert.IsFalse(Missions.Claim(p, m, out _), "cannot claim incomplete");
            Missions.Report(p, m.kind, 999);
            Assert.AreEqual(m.target, m.progress, "progress is capped");
            int coins = p.coins;
            Assert.IsTrue(Missions.Claim(p, m, out _));
            Assert.AreEqual(coins + m.rewardCoins, p.coins);
            Assert.IsFalse(Missions.Claim(p, m, out _), "cannot claim twice");
        }

        [Test]
        public void ApplyMatchUpdatesStatsAndAchievements()
        {
            var p = PlayerProfileData.CreateDefault("T");
            var g = ProfileOps.ApplyMatch(p, new MatchOutcome { mode = GameModeId.CrazyRace, placement = 1, playerCount = 4, won = true, finished = true, durationSeconds = 95f, falls = 2 });
            Assert.AreEqual(1, p.stats.matchesPlayed);
            Assert.AreEqual(1, p.stats.wins);
            Assert.AreEqual(1, p.stats.raceFinishes);
            Assert.AreEqual(95f, p.stats.bestRaceTime, 0.001f);
            Assert.AreEqual(g.coins, p.coins);
            CollectionAssert.Contains(g.unlockedAchievements, "first_match");
            CollectionAssert.Contains(g.unlockedAchievements, "first_win");
            Assert.IsTrue(Achievements.Claim(p, "first_win"));
            Assert.IsFalse(Achievements.Claim(p, "first_win"));
        }

        [Test]
        public void BuyingRequiresLevelAndCoins()
        {
            var p = PlayerProfileData.CreateDefault("T");
            var crown = Roster.GetCosmetic("crown");
            Assert.IsNotNull(crown);
            p.coins = 100000;
            Assert.IsFalse(ProfileOps.TryBuy(p, crown), "level gate");
            p.level = crown.unlockLevel;
            Assert.IsTrue(ProfileOps.TryBuy(p, crown));
            Assert.IsTrue(p.IsUnlocked(crown));
            Assert.IsFalse(ProfileOps.TryBuy(p, crown), "already owned");
        }
    }

    public class StandingsAndChatTests
    {
        [Test]
        public void FinishedRacersRankByTimeThenProgress()
        {
            var r = new List<RacerProgress>
            {
                new RacerProgress { racerId = 1, checkpoint = 3, distanceToNext = 5 },
                new RacerProgress { racerId = 2, finished = true, finishTime = 80 },
                new RacerProgress { racerId = 3, finished = true, finishTime = 70 },
                new RacerProgress { racerId = 4, checkpoint = 3, distanceToNext = 2 },
                new RacerProgress { racerId = 5, checkpoint = 1, distanceToNext = 1 },
            };
            var sorted = RaceStandings.Sort(r).Select(x => x.racerId).ToArray();
            CollectionAssert.AreEqual(new[] { 3, 2, 4, 1, 5 }, sorted);
            Assert.AreEqual(1, RaceStandings.PlacementOf(r, 3));
            Assert.AreEqual("01:05.50", RaceStandings.FormatTime(65.5f));
        }

        [Test]
        public void ChatIsTrimmedLimitedAndRateLimited()
        {
            Assert.AreEqual("", ChatModeration.Sanitize("   ") ?? "");
            Assert.LessOrEqual(ChatModeration.Sanitize(new string('a', 500)).Length, ChatModeration.MaxLength);
            var rl = new ChatModeration.RateLimiter(3, 10);
            Assert.IsTrue(rl.Allow(0)); Assert.IsTrue(rl.Allow(1)); Assert.IsTrue(rl.Allow(2));
            Assert.IsFalse(rl.Allow(3));
            Assert.IsTrue(rl.Allow(12.5));
        }
    }
}
