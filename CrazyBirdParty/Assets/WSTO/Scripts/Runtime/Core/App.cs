using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WSTO.Logic;
using WSTO.Net;

namespace WSTO
{
    /// <summary>
    /// Application root. Created automatically after the first scene loads, so the game runs from an
    /// empty scene. Owns services (profile, session, chat, voice, API client) and the high-level flow:
    /// splash -> menu -> match -> results.
    /// </summary>
    public class App : MonoBehaviour
    {
        public static App Instance { get; private set; }

        public PlayerProfileData Profile { get; private set; }
        public GameConfig Config { get; private set; }
        public INetworkSession Session { get; private set; }
        public LocalChatService Chat { get; private set; }
        public IVoiceService Voice { get; private set; }
        public WhstoApiClient Api { get; private set; }

        public GameModeBase CurrentMode { get; private set; }
        public MatchSetup LastSetup { get; private set; }
        public RewardGrant LastReward { get; private set; }
        public MatchOutcome LastOutcome { get; private set; }
        public List<ResultRow> LastRows { get; private set; }
        public BirdAgent PreviewBird { get; private set; }

        Transform worldRoot;
        Vector3 menuPodium;
        bool loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("[WSTO App]");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = true;

            Profile = SaveSystem.LoadProfile();
            Missions.Ensure(Profile, TodayKey());
            Config = GameConfig.Load();
            Session = new OfflineSession();
            Chat = new LocalChatService();
            Voice = new UnavailableVoiceService();
            Api = new WhstoApiClient(Config.apiBaseUrl);

            // Any camera / listener left in the boot scene is replaced by ours.
            foreach (var c in FindObjectsOfType<Camera>()) c.gameObject.SetActive(false);
            ThirdPersonCamera.Create();
            AudioManager.Create();
            FX.Create();
            UIRoot.Create();

            Loc.SetLanguage(Profile.language);
            QualityManager.Apply(Profile.quality);
            ApplyVolumes();

            UIRoot.Instance.Show<SplashScreen>(true);
        }


        public static string TodayKey() => DateTime.Now.ToString("yyyy-MM-dd");

        public void ApplyVolumes()
        {
            if (AudioManager.Instance) AudioManager.Instance.SetVolumes(Profile.musicVolume, Profile.sfxVolume);
            Voice.SetPlayerVolume(Profile.voiceVolume);
        }

        public void SaveProfile() => SaveSystem.SaveProfile(Profile);

        void OnApplicationPause(bool paused) { if (paused && Profile != null) SaveProfile(); }
        void OnApplicationQuit() { if (Profile != null) SaveProfile(); }

        // ------------------------------------------------------------------ world management
        void ClearWorld()
        {
            Time.timeScale = 1f;
            if (CurrentMode != null) { Destroy(CurrentMode); CurrentMode = null; }
            if (worldRoot != null) Destroy(worldRoot.gameObject);
            BirdAgent.All.Clear();
            InteractZone.Active.Clear();
            PreviewBird = null;
            worldRoot = new GameObject("World").transform;
            PlayerControls.Reset();
        }

        public RoomMember LocalMember() => new RoomMember
        {
            id = "local",
            name = string.IsNullOrEmpty(Profile.playerName) ? "Bird" : Profile.playerName,
            birdId = Profile.selectedBird,
            isLocal = true,
            ready = true,
        };

        // ------------------------------------------------------------------ menu
        public void EnterMenu()
        {
            ClearWorld();
            Session.LeaveRoom();
            menuPodium = ArenaBuilders.BuildMenuStage(worldRoot);
            SpawnPreview();
            var cam = ThirdPersonCamera.Instance;
            cam.Target = null;
            cam.ShowcaseCenter = menuPodium + new Vector3(0, 1.0f, 0);
            cam.ShowcaseDistance = 6.2f;
            cam.Pitch = 10f;
            cam.Showcase = true;
            AudioManager.PlayMusic(MusicTrack.Menu);
            UIRoot.Instance.Show<MainMenuScreen>(true);
        }

        void SpawnPreview()
        {
            if (PreviewBird != null) Destroy(PreviewBird.gameObject);
            var def = Roster.GetBird(Profile.selectedBird);
            PreviewBird = BirdAgent.Spawn(worldRoot, def, Profile.hat, Profile.eyes, Profile.neck, menuPodium + Vector3.up * 0.2f, Quaternion.Euler(0, 180, 0), Profile.playerName, false);
            PreviewBird.Brain = new IdleBrain();
            PreviewBird.KillY = -20f;
            PreviewBird.RespawnPoint = menuPodium + Vector3.up * 0.2f;
            PreviewBird.RespawnRotation = Quaternion.Euler(0, 180, 0);
            PreviewBird.TryEmote(Emote.Wave);
        }

        /// <summary>Rebuilds the menu preview bird after a bird change.</summary>
        public void RefreshPreview()
        {
            if (PreviewBird == null || CurrentMode != null) return;
            SpawnPreview();
        }

        /// <summary>Re-applies the profile's cosmetics to a bird already in the world.</summary>
        public void ApplyLook(BirdAgent b)
        {
            if (b == null) return;
            b.ApplyCosmetics(Profile.hat, Profile.eyes, Profile.neck);
            FX.Sparks(b.transform.position + Vector3.up, Palette.Gold, 10);
        }

        /// <summary>Bird the wardrobe is editing: the menu preview, or the player in the Party Room.</summary>
        public BirdAgent WardrobeTarget => CurrentMode != null ? CurrentMode.Player : PreviewBird;

        public void OpenWardrobe(BirdAgent player)
        {
            PlayerControls.Reset();
            UIRoot.Instance.Show<CustomizeScreen>();
        }

        // ------------------------------------------------------------------ matches
        public void QuickPlay(GameModeId mode)
        {
            UIRoot.Instance.Show<MatchmakingScreen>().Begin(mode);
        }

        public void StartPartyRoom()
        {
            Session.QuickMatch(GameModeId.PartyRoom, LocalMember(), 6, room => StartMatch(SetupFrom(room)));
        }

        public static MatchSetup SetupFrom(RoomState room)
        {
            var s = new MatchSetup { mode = room.mode, roomCode = room.code, privateRoom = room.isPrivate };
            s.members.AddRange(room.members);
            return s;
        }

        public void StartMatch(MatchSetup setup)
        {
            if (loading) return;
            StartCoroutine(StartMatchRoutine(setup));
        }

        IEnumerator StartMatchRoutine(MatchSetup setup)
        {
            loading = true;
            Time.timeScale = 1f;
            LastSetup = setup.Clone();
            var ls = UIRoot.Instance.Show<LoadingScreen>(true);
            ls.SetMode(setup.mode);
            yield return null;
            yield return null;
            ClearWorld();
            yield return null;
            GameModeBase mode;
            switch (setup.mode)
            {
                case GameModeId.HideAndSeek: mode = worldRoot.gameObject.AddComponent<HideAndSeekMode>(); break;
                case GameModeId.PrankWar: mode = worldRoot.gameObject.AddComponent<PrankWarMode>(); break;
                case GameModeId.PartyRoom: mode = worldRoot.gameObject.AddComponent<PartyRoomMode>(); break;
                default: mode = worldRoot.gameObject.AddComponent<CrazyRaceMode>(); break;
            }
            CurrentMode = mode;
            try { mode.Begin(setup, worldRoot); }
            catch (Exception e)
            {
                Debug.LogException(e);
                loading = false;
                UIRoot.Instance.Toast("Error: " + e.Message, 4f, Palette.Coral);
                EnterMenu();
                yield break;
            }
            Chat.System(Loc.Raw(setup.mode == GameModeId.PartyRoom ? "hud.portal_hint" : "chat.local_note"));
            loading = false;
        }

        public void FinishMatch(GameModeBase mode, MatchOutcome outcome, List<ResultRow> rows)
        {
            LastOutcome = outcome;
            LastRows = rows;
            // Offline: rewards are computed and stored locally. Online play must move this server-side
            // (see docs/BACKEND_INTEGRATION.md) so clients cannot grant themselves rewards.
            LastReward = ProfileOps.ApplyMatch(Profile, outcome);
            SaveProfile();
            UIRoot.Instance.Show<ResultsScreen>(true);
        }

        public void RestartMatch()
        {
            if (LastSetup != null) StartMatch(LastSetup.Clone());
            else EnterMenu();
        }

        public void PlayAgain()
        {
            if (LastSetup == null) { EnterMenu(); return; }
            var s = LastSetup.Clone();
            if (s.privateRoom) { StartMatch(s); return; }
            QuickPlay(s.mode);
        }

        public void QuitToMenu()
        {
            Time.timeScale = 1f;
            EnterMenu();
        }
    }
}
