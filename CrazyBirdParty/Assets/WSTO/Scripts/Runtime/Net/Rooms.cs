using System;
using System.Collections.Generic;
using WSTO.Logic;

namespace WSTO.Net
{
    public class RoomMember
    {
        public string id;
        public string name;
        public string birdId;
        public bool isBot;
        public bool isLocal;
        public bool ready;
        public int team = -1;
    }

    public class RoomState
    {
        public string code;
        public bool isPrivate;
        public bool isOnline;          // false = local room on this device
        public GameModeId mode = GameModeId.CrazyRace;
        public int maxPlayers = 8;
        public readonly List<RoomMember> members = new List<RoomMember>();
        public RoomMember Local => members.Find(m => m.isLocal);
        public int BotCount => members.FindAll(m => m.isBot).Count;
        public bool AllReady => members.TrueForAll(m => m.ready || m.isBot);
    }

    public enum SessionStatus { Offline, Connecting, Connected, Failed }

    /// <summary>
    /// Transport-agnostic room/matchmaking interface. The prototype ships with <see cref="OfflineSession"/>.
    /// A real implementation (e.g. Socket.IO to the WHSTO API, or a dedicated game server) must implement
    /// this and be validated with real devices before being enabled.
    /// </summary>
    public interface INetworkSession
    {
        SessionStatus Status { get; }
        bool SupportsOnlinePlay { get; }
        RoomState Room { get; }
        event Action<RoomState> RoomChanged;
        event Action<string> Error;

        RoomState CreateRoom(GameModeId mode, bool isPrivate, RoomMember local);
        void JoinRoom(string code, RoomMember local, Action<bool, string> done);
        void QuickMatch(GameModeId mode, RoomMember local, int targetPlayers, Action<RoomState> done);
        void LeaveRoom();
        void SetReady(bool ready);
        void SetMode(GameModeId mode);
        bool AddBot();
        bool RemoveBot();
    }

    /// <summary>
    /// Local, single-device session. Rooms exist only on this phone and are filled with bots that
    /// are always shown as bots. Never presents bots as real people.
    /// </summary>
    public class OfflineSession : INetworkSession
    {
        readonly Random rng = new Random();
        public SessionStatus Status => SessionStatus.Offline;
        public bool SupportsOnlinePlay => false;
        public RoomState Room { get; private set; }
        public event Action<RoomState> RoomChanged;
#pragma warning disable 0067
        public event Action<string> Error;
#pragma warning restore 0067

        static readonly string[] Suffix = { "Jr", "XL", "2000", "Pro", "Mini", "Max", "Boop", "Zoom" };

        public RoomState CreateRoom(GameModeId mode, bool isPrivate, RoomMember local)
        {
            Room = new RoomState { code = RoomCode.Generate(rng), isPrivate = isPrivate, isOnline = false, mode = mode };
            local.isLocal = true; local.ready = false;
            Room.members.Add(local);
            RoomChanged?.Invoke(Room);
            return Room;
        }

        public void JoinRoom(string code, RoomMember local, Action<bool, string> done)
        {
            // Joining someone else's room is impossible without a server.
            done?.Invoke(false, "join.offline");
        }

        public void QuickMatch(GameModeId mode, RoomMember local, int targetPlayers, Action<RoomState> done)
        {
            CreateRoom(mode, false, local);
            while (Room.members.Count < targetPlayers && AddBot()) { }
            local.ready = true;
            RoomChanged?.Invoke(Room);
            done?.Invoke(Room);
        }

        public void LeaveRoom() { Room = null; RoomChanged?.Invoke(null); }

        public void SetReady(bool ready)
        {
            if (Room?.Local == null) return;
            Room.Local.ready = ready;
            RoomChanged?.Invoke(Room);
        }

        public void SetMode(GameModeId mode)
        {
            if (Room == null) return;
            Room.mode = mode;
            RoomChanged?.Invoke(Room);
        }

        public bool AddBot()
        {
            if (Room == null || Room.members.Count >= Room.maxPlayers) return false;
            var used = new HashSet<string>();
            foreach (var m in Room.members) used.Add(m.birdId);
            BirdDefinition bird = null;
            foreach (var b in Roster.Birds) if (!used.Contains(b.id)) { bird = b; break; }
            if (bird == null) bird = Roster.Birds[rng.Next(Roster.Birds.Count)];
            string name = bird.displayName + " " + Suffix[rng.Next(Suffix.Length)];
            Room.members.Add(new RoomMember { id = "bot-" + Guid.NewGuid().ToString("N").Substring(0, 6), name = name, birdId = bird.id, isBot = true, ready = true });
            RoomChanged?.Invoke(Room);
            return true;
        }

        public bool RemoveBot()
        {
            if (Room == null) return false;
            int idx = Room.members.FindLastIndex(m => m.isBot);
            if (idx < 0) return false;
            Room.members.RemoveAt(idx);
            RoomChanged?.Invoke(Room);
            return true;
        }
    }
}
