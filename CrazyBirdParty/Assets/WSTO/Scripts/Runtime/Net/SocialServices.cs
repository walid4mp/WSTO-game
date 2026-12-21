using System;
using System.Collections.Generic;
using UnityEngine;
using WSTO.Logic;

namespace WSTO.Net
{
    public class ChatMessage
    {
        public string senderId;
        public string senderName;
        public bool fromBot;
        public bool system;
        public string text;
        public float time;
    }

    public interface IChatService
    {
        bool IsOnline { get; }
        IReadOnlyList<ChatMessage> History { get; }
        event Action<ChatMessage> Received;
        bool Send(string text);
    }

    /// <summary>
    /// Local party chat. In offline mode only bots "read" it (they answer with canned lines and are
    /// clearly marked BOT). Applies length limits, profanity masking, flood control, mute and block.
    /// </summary>
    public class LocalChatService : IChatService
    {
        readonly List<ChatMessage> history = new List<ChatMessage>();
        readonly ChatModeration.RateLimiter limiter = new ChatModeration.RateLimiter(5, 10);
        public bool IsOnline => false;
        public IReadOnlyList<ChatMessage> History => history;
        public event Action<ChatMessage> Received;
        static readonly string[] BotLines = { "haha!", "nice one", "wheee!", "who pushed me?!", "dance battle!", "catch me!", "oops", "GG!", "lol" };

        public bool Send(string text)
        {
            text = ChatModeration.Sanitize(text);
            if (string.IsNullOrEmpty(text)) return false;
            if (!limiter.Allow(Time.unscaledTime)) return false;
            var p = App.Instance.Profile;
            Push(new ChatMessage { senderId = "local", senderName = p.playerName, text = text, time = Time.unscaledTime });
            // a random bot replies after a moment (offline only, clearly a bot)
            var bots = BirdAgent.All.FindAll(b => b.IsBot);
            if (bots.Count > 0 && UnityEngine.Random.value < 0.7f)
            {
                var bot = bots[UnityEngine.Random.Range(0, bots.Count)];
                CoroutineHost.Delay(UnityEngine.Random.Range(0.8f, 2f), () =>
                {
                    if (bot == null) return;
                    Push(new ChatMessage { senderId = "bot", senderName = bot.DisplayName, fromBot = true, text = BotLines[UnityEngine.Random.Range(0, BotLines.Length)], time = Time.unscaledTime });
                    bot.TryEmote(Emote.Laugh);
                });
            }
            return true;
        }

        public void System(string text) => Push(new ChatMessage { system = true, senderName = "", text = text, time = Time.unscaledTime });

        void Push(ChatMessage m)
        {
            var p = App.Instance.Profile;
            if (!m.system && (p.blockedPlayers.Contains(m.senderName) || p.mutedPlayers.Contains(m.senderName))) return;
            history.Add(m);
            if (history.Count > 60) history.RemoveAt(0);
            Received?.Invoke(m);
        }
    }

    public enum VoiceState { Unavailable, Disconnected, Connecting, Connected }

    public interface IVoiceService
    {
        VoiceState State { get; }
        bool MicMuted { get; set; }
        void SetPlayerVolume(float v);
        string UnavailableReason { get; }
    }

    /// <summary>
    /// Voice is not available in this build. The WHSTO API already issues LiveKit tokens for its voice
    /// rooms; wiring a LiveKit Unity SDK here requires the SDK package, a game-room token endpoint and
    /// device testing (see docs/MULTIPLAYER_SETUP.md).
    /// </summary>
    public class UnavailableVoiceService : IVoiceService
    {
        public VoiceState State => VoiceState.Unavailable;
        public bool MicMuted { get; set; } = true;
        public void SetPlayerVolume(float v) { }
        public string UnavailableReason => "voice_not_configured";
    }

    [Serializable]
    public class PlayerReport
    {
        public string reportedName;
        public string reason;
        public string context;
        public string createdAt;
    }

    [Serializable]
    class ReportQueue { public List<PlayerReport> items = new List<PlayerReport>(); }

    /// <summary>Stores reports locally until an online moderation endpoint is configured.</summary>
    public static class Moderation
    {
        const string Key = "wsto_report_queue";

        public static void Report(string name, string reason, string context)
        {
            var q = Load();
            q.items.Add(new PlayerReport { reportedName = name, reason = reason, context = ChatModeration.Sanitize(context), createdAt = DateTime.UtcNow.ToString("o") });
            if (q.items.Count > 50) q.items.RemoveAt(0);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(q));
            PlayerPrefs.Save();
        }

        public static int Pending => Load().items.Count;

        static ReportQueue Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return new ReportQueue();
            try { return JsonUtility.FromJson<ReportQueue>(json) ?? new ReportQueue(); } catch { return new ReportQueue(); }
        }

        public static void Block(string name)
        {
            var p = App.Instance.Profile;
            if (!p.blockedPlayers.Contains(name)) p.blockedPlayers.Add(name);
            App.Instance.SaveProfile();
        }

        public static void Unblock(string name)
        {
            App.Instance.Profile.blockedPlayers.Remove(name);
            App.Instance.SaveProfile();
        }

        public static void ToggleMute(string name)
        {
            var p = App.Instance.Profile;
            if (p.mutedPlayers.Contains(name)) p.mutedPlayers.Remove(name); else p.mutedPlayers.Add(name);
            App.Instance.SaveProfile();
        }
    }
}
