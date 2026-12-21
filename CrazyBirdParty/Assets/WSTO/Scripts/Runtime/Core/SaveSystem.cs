using System;
using System.IO;
using UnityEngine;
using WSTO.Logic;

namespace WSTO
{
    /// <summary>Local JSON persistence for the offline profile. Online progress must be server-owned.</summary>
    public static class SaveSystem
    {
        static string PathFor(string name) => System.IO.Path.Combine(Application.persistentDataPath, name);
        const string ProfileFile = "wsto_profile.json";

        public static PlayerProfileData LoadProfile()
        {
            try
            {
                string p = PathFor(ProfileFile);
                if (File.Exists(p))
                {
                    var data = JsonUtility.FromJson<PlayerProfileData>(File.ReadAllText(p));
                    if (data != null) return Sanitize(data);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WSTO] Profile load failed, starting fresh: " + e.Message);
            }
            return PlayerProfileData.CreateDefault("Bird" + UnityEngine.Random.Range(100, 999));
        }

        public static void SaveProfile(PlayerProfileData data)
        {
            try
            {
                string p = PathFor(ProfileFile);
                string tmp = p + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data));
                if (File.Exists(p)) File.Delete(p);
                File.Move(tmp, p);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WSTO] Profile save failed: " + e.Message);
            }
        }

        static PlayerProfileData Sanitize(PlayerProfileData d)
        {
            if (d.stats == null) d.stats = new PlayerStats();
            if (d.ownedCosmetics == null) d.ownedCosmetics = new System.Collections.Generic.List<string>();
            if (d.achievements == null) d.achievements = new System.Collections.Generic.List<string>();
            if (d.claimedAchievements == null) d.claimedAchievements = new System.Collections.Generic.List<string>();
            if (d.missions == null) d.missions = new System.Collections.Generic.List<MissionState>();
            if (d.blockedPlayers == null) d.blockedPlayers = new System.Collections.Generic.List<string>();
            if (d.mutedPlayers == null) d.mutedPlayers = new System.Collections.Generic.List<string>();
            if (d.level < 1) d.level = 1;
            if (d.coins < 0) d.coins = 0;
            if (string.IsNullOrEmpty(d.playerName)) d.playerName = "Bird";
            if (Roster.GetBird(d.selectedBird).id != d.selectedBird) d.selectedBird = Roster.DefaultBirdId;
            return d;
        }
    }

    [Serializable]
    public class GameConfig
    {
        /// <summary>Base URL of the WHSTO API (no trailing slash). Empty = no server.</summary>
        public string apiBaseUrl = "";
        /// <summary>Real-time online matches. Must stay false until a realtime game server exists.</summary>
        public bool onlineMultiplayerEnabled = false;
        /// <summary>Voice rooms (LiveKit via WHSTO API). Requires backend endpoint + credentials.</summary>
        public bool voiceEnabled = false;
        public int maxPlayersPerMatch = 8;

        public static GameConfig Load()
        {
            var ta = Resources.Load<TextAsset>("wsto_config");
            if (ta == null) return new GameConfig();
            try { return JsonUtility.FromJson<GameConfig>(ta.text) ?? new GameConfig(); }
            catch (Exception e) { Debug.LogWarning("[WSTO] Bad wsto_config.json: " + e.Message); return new GameConfig(); }
        }
    }
}
