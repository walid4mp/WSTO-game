using System;
using System.Collections.Generic;

namespace WSTO.Logic
{
    [Serializable]
    public class PlayerStats
    {
        public int matchesPlayed;
        public int wins;
        public int raceFinishes;
        public int falls;
        public int pranksLanded;
        public int seekersFound;
        public int emotesUsed;
        public int dancesDone;
        public float bestRaceTime;   // 0 = none yet
    }

    [Serializable]
    public class MissionState
    {
        public string id;
        public string kind;      // see MissionKinds
        public int target;
        public int progress;
        public int rewardCoins;
        public int rewardXp;
        public bool claimed;
        public bool Complete => progress >= target;
    }

    [Serializable]
    public class PlayerProfileData
    {
        public int version = 1;
        public string playerName = "";
        public int level = 1;
        public int xpIntoLevel;
        public int coins;
        public string selectedBird = Roster.DefaultBirdId;
        public string hat = "";        // empty = use bird default
        public string eyes = "";
        public string neck = "";
        public List<string> ownedCosmetics = new List<string>();
        public List<string> achievements = new List<string>();
        public List<string> claimedAchievements = new List<string>();
        public PlayerStats stats = new PlayerStats();
        public string missionsDate = "";
        public List<MissionState> missions = new List<MissionState>();
        public List<string> blockedPlayers = new List<string>();
        public List<string> mutedPlayers = new List<string>();

        // settings
        public float musicVolume = 0.7f;
        public float sfxVolume = 0.9f;
        public float voiceVolume = 0.8f;
        public int quality = -1;       // -1 = auto
        public string language = "en";
        public bool vibration = true;
        public float cameraSensitivity = 1f;

        public static PlayerProfileData CreateDefault(string name)
        {
            return new PlayerProfileData { playerName = string.IsNullOrEmpty(name) ? "Player" : name };
        }

        public bool IsUnlocked(CosmeticItem item)
        {
            if (item == null) return false;
            if (item.id.StartsWith("none", StringComparison.Ordinal)) return true;
            if (ownedCosmetics.Contains(item.id)) return true;
            return item.coinPrice == 0 && level >= item.unlockLevel;
        }

        public bool IsUnlocked(BirdDefinition bird) => bird != null && level >= bird.unlockLevel;
        public bool IsUnlocked(EmoteDefinition emote) => emote != null && level >= emote.unlockLevel;
    }

    public static class MissionKinds
    {
        public const string PlayMatches = "play_matches";
        public const string FinishRaces = "finish_races";
        public const string Win = "win";
        public const string Fall = "fall";
        public const string Emote = "emote";
        public const string Prank = "prank";
        public const string Dance = "dance";
        public static readonly string[] All = { PlayMatches, FinishRaces, Win, Fall, Emote, Prank, Dance };
    }

    public static class Missions
    {
        /// <summary>Deterministic daily missions for a given date key (yyyy-MM-dd).</summary>
        public static List<MissionState> GenerateDaily(string dateKey)
        {
            int seed = 17;
            foreach (char c in dateKey ?? "") seed = seed * 31 + c;
            var rng = new Random(seed);
            var kinds = new List<string>(MissionKinds.All);
            var list = new List<MissionState>();
            for (int i = 0; i < 3 && kinds.Count > 0; i++)
            {
                int k = rng.Next(kinds.Count);
                string kind = kinds[k];
                kinds.RemoveAt(k);
                int target;
                switch (kind)
                {
                    case MissionKinds.Win: target = 1; break;
                    case MissionKinds.Fall: target = 5 + rng.Next(6); break;
                    case MissionKinds.Emote: target = 5 + rng.Next(5); break;
                    case MissionKinds.Prank: target = 3 + rng.Next(5); break;
                    case MissionKinds.Dance: target = 2 + rng.Next(3); break;
                    default: target = 2 + rng.Next(3); break;
                }
                list.Add(new MissionState { id = dateKey + ":" + kind, kind = kind, target = target, rewardCoins = 25 + target * 5, rewardXp = 40 + target * 5 });
            }
            return list;
        }

        public static void Ensure(PlayerProfileData p, string dateKey)
        {
            if (p.missionsDate != dateKey || p.missions == null || p.missions.Count == 0)
            {
                p.missionsDate = dateKey;
                p.missions = GenerateDaily(dateKey);
            }
        }

        public static void Report(PlayerProfileData p, string kind, int amount = 1)
        {
            if (p?.missions == null) return;
            foreach (var m in p.missions)
                if (m.kind == kind && !m.claimed && m.progress < m.target)
                    m.progress = Math.Min(m.target, m.progress + amount);
        }

        /// <summary>Claims a completed mission. Returns false if not claimable.</summary>
        public static bool Claim(PlayerProfileData p, MissionState m, out int levelsGained)
        {
            levelsGained = 0;
            if (m == null || m.claimed || !m.Complete) return false;
            m.claimed = true;
            p.coins += m.rewardCoins;
            levelsGained = ProgressionRules.ApplyXp(ref p.level, ref p.xpIntoLevel, m.rewardXp);
            return true;
        }
    }

    public class AchievementDefinition
    {
        public string id;
        public string nameKey;
        public int rewardCoins;
        public Func<PlayerProfileData, bool> condition;
    }

    public static class Achievements
    {
        public static readonly List<AchievementDefinition> All = new List<AchievementDefinition>
        {
            new AchievementDefinition { id = "first_match", nameKey = "ach.first_match", rewardCoins = 20,  condition = p => p.stats.matchesPlayed >= 1 },
            new AchievementDefinition { id = "first_win",   nameKey = "ach.first_win",   rewardCoins = 50,  condition = p => p.stats.wins >= 1 },
            new AchievementDefinition { id = "clumsy",      nameKey = "ach.clumsy",      rewardCoins = 30,  condition = p => p.stats.falls >= 25 },
            new AchievementDefinition { id = "prankster",   nameKey = "ach.prankster",   rewardCoins = 40,  condition = p => p.stats.pranksLanded >= 10 },
            new AchievementDefinition { id = "dancer",      nameKey = "ach.dancer",      rewardCoins = 30,  condition = p => p.stats.dancesDone >= 10 },
            new AchievementDefinition { id = "racer",       nameKey = "ach.racer",       rewardCoins = 60,  condition = p => p.stats.raceFinishes >= 10 },
            new AchievementDefinition { id = "level5",      nameKey = "ach.level5",      rewardCoins = 100, condition = p => p.level >= 5 },
        };

        /// <summary>Unlocks every achievement whose condition holds. Returns newly unlocked ids.</summary>
        public static List<string> Evaluate(PlayerProfileData p)
        {
            var newly = new List<string>();
            foreach (var a in All)
            {
                if (p.achievements.Contains(a.id)) continue;
                if (a.condition(p)) { p.achievements.Add(a.id); newly.Add(a.id); }
            }
            return newly;
        }

        public static bool Claim(PlayerProfileData p, string id)
        {
            if (!p.achievements.Contains(id) || p.claimedAchievements.Contains(id)) return false;
            foreach (var a in All)
                if (a.id == id) { p.claimedAchievements.Add(id); p.coins += a.rewardCoins; return true; }
            return false;
        }
    }

    public static class ProfileOps
    {
        /// <summary>Applies a match outcome locally (offline play). Returns the reward granted.</summary>
        public static RewardGrant ApplyMatch(PlayerProfileData p, MatchOutcome o)
        {
            var g = ProgressionRules.ComputeMatchReward(o);
            p.stats.matchesPlayed++;
            if (o.won) p.stats.wins++;
            p.stats.falls += o.falls;
            if (o.mode == GameModeId.CrazyRace && o.finished)
            {
                p.stats.raceFinishes++;
                if (p.stats.bestRaceTime <= 0 || o.durationSeconds < p.stats.bestRaceTime) p.stats.bestRaceTime = o.durationSeconds;
            }
            if (o.mode == GameModeId.PrankWar) p.stats.pranksLanded += o.knockouts;
            if (o.mode == GameModeId.HideAndSeek) p.stats.seekersFound += o.knockouts;

            Missions.Report(p, MissionKinds.PlayMatches);
            if (o.won) Missions.Report(p, MissionKinds.Win);
            if (o.mode == GameModeId.CrazyRace && o.finished) Missions.Report(p, MissionKinds.FinishRaces);
            if (o.falls > 0) Missions.Report(p, MissionKinds.Fall, o.falls);
            if (o.mode == GameModeId.PrankWar && o.knockouts > 0) Missions.Report(p, MissionKinds.Prank, o.knockouts);

            p.coins += g.coins;
            g.levelsGained = ProgressionRules.ApplyXp(ref p.level, ref p.xpIntoLevel, g.xp);
            foreach (var m in p.missions) if (m.Complete && !m.claimed) g.completedMissions.Add(m.id);
            g.unlockedAchievements = Achievements.Evaluate(p);
            return g;
        }

        public static bool TryBuy(PlayerProfileData p, CosmeticItem item)
        {
            if (item == null || p.IsUnlocked(item)) return false;
            if (p.level < item.unlockLevel || p.coins < item.coinPrice) return false;
            p.coins -= item.coinPrice;
            p.ownedCosmetics.Add(item.id);
            return true;
        }
    }
}
