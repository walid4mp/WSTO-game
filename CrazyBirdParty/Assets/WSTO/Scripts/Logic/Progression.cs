using System;
using System.Collections.Generic;

namespace WSTO.Logic
{
    public enum GameModeId { CrazyRace = 0, HideAndSeek = 1, PrankWar = 2, PartyRoom = 3 }

    /// <summary>Outcome of one match for the local player, before rewards are applied.</summary>
    [Serializable]
    public class MatchOutcome
    {
        public GameModeId mode;
        public int placement;      // 1 = first. 0 = not ranked (party room)
        public int playerCount;
        public bool won;
        public bool finished;      // reached the finish / survived the round
        public int knockouts;      // pranks landed, seekers found, etc.
        public int falls;
        public float durationSeconds;
    }

    [Serializable]
    public class RewardGrant
    {
        public int xp;
        public int coins;
        public int levelsGained;
        public List<string> unlockedAchievements = new List<string>();
        public List<string> completedMissions = new List<string>();
    }

    /// <summary>
    /// Pure, deterministic reward and levelling rules. When online multiplayer is enabled these
    /// rules must run on the server; the client copy is only used for offline play and previews.
    /// </summary>
    public static class ProgressionRules
    {
        public const int MaxLevel = 100;
        public const int MaxXpPerMatch = 400;
        public const int MaxCoinsPerMatch = 150;

        /// <summary>XP needed to go from <paramref name="level"/> to level+1.</summary>
        public static int XpToNextLevel(int level)
        {
            if (level < 1) level = 1;
            return 100 + (level - 1) * 40 + (level - 1) * (level - 1) * 2;
        }

        public static RewardGrant ComputeMatchReward(MatchOutcome o)
        {
            var g = new RewardGrant();
            if (o == null) return g;
            int players = Math.Max(1, o.playerCount);
            int baseXp = o.mode == GameModeId.PartyRoom ? 20 : 50;
            int placementBonus = 0;
            if (o.placement > 0)
            {
                // Linear bonus: first place gets the most, last place still gets something.
                float t = players <= 1 ? 1f : 1f - (o.placement - 1) / (float)(players - 1);
                placementBonus = (int)Math.Round(100 * t);
            }
            int finishBonus = o.finished ? 30 : 0;
            int winBonus = o.won ? 60 : 0;
            int actionBonus = Math.Min(o.knockouts, 10) * 8;
            int fallTax = 0; // falling is funny, never punished

            g.xp = Clamp(baseXp + placementBonus + finishBonus + winBonus + actionBonus - fallTax, 0, MaxXpPerMatch);
            g.coins = Clamp(10 + placementBonus / 4 + (o.won ? 40 : 0) + Math.Min(o.knockouts, 10) * 3, 0, MaxCoinsPerMatch);
            return g;
        }

        /// <summary>Adds XP and returns the number of levels gained.</summary>
        public static int ApplyXp(ref int level, ref int xpIntoLevel, int xp)
        {
            if (level < 1) level = 1;
            if (xp < 0) xp = 0;
            int gained = 0;
            xpIntoLevel += xp;
            while (level < MaxLevel && xpIntoLevel >= XpToNextLevel(level))
            {
                xpIntoLevel -= XpToNextLevel(level);
                level++;
                gained++;
            }
            if (level >= MaxLevel) { level = MaxLevel; xpIntoLevel = 0; }
            return gained;
        }

        public static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);
    }
}
