using Ludo.Logic;
using Ludo.Logic.Audio;
using Ludo.Logic.Geometry;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ludo.Presentation
{
    /// <summary>Entry point. Builds camera, light, input, UI and the 3D scene at runtime so ANY scene (even an empty one) runs the game.</summary>
    public sealed class GameApp : MonoBehaviour
    {
        Camera cam;
        Light sun;
        CameraRig rig;
        HudUI ui;
        BoardView board;
        DiceView dice;
        AmbientMotes motes;
        AudioManager audio;
        EmoteSystem emotes;
        Fx fx;
        CelebrationDirector director;
        TurnIndicator turn;
        MatchController match;
        SaveData save;
        DiceStats stats;
        float saveAt = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindFirstObjectByType<GameApp>() != null) return;
            new GameObject("GameApp").AddComponent<GameApp>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void Start()
        {
            save = SaveStore.Load();
            save.Theme = Mathf.Clamp(save.Theme, 0, Themes.All.Length - 1);
            stats = new DiceStats(save.Lifetime); // session counters start at zero on every launch
            Haptics.Enabled = save.Haptics;
            MotionSettings.Reduce = save.ReduceMotion;

            SetupCamera();
            SetupLight();
            SetupEventSystem();

            ui = HudUI.Create(new UiContext { Save = save, Dice = stats });
            ui.StartRequested = StartNew;
            ui.ResumeRequested = Resume;
            ui.RematchRequested = Rematch;
            ui.QuitToMenuRequested = ShowMenu;
            ui.ResetStatsRequested = SaveNow;
            ui.SettingChanged = OnSettingChanged;

            board = new GameObject("Board").AddComponent<BoardView>();
            board.Build(new[] { true, true, true, true }, null, save.Theme); // menu backdrop
            dice = new GameObject("Dice").AddComponent<DiceView>();
            dice.Build();
            motes = new GameObject("Motes").AddComponent<AmbientMotes>();
            motes.Build();
            turn = TurnIndicator.Create(board.transform.parent);

            audio = gameObject.AddComponent<AudioManager>();
            StartCoroutine(audio.Build(save.MusicVolume, save.SfxVolume));
            ui.SetClickSound(() => audio.Play(Sfx.Click));
            fx = new GameObject("Fx").AddComponent<Fx>();
            emotes = new GameObject("Emotes").AddComponent<EmoteSystem>();
            emotes.Build(cam, audio);
            var icons = new Sprite[Emotes.Count];
            for (int i = 0; i < icons.Length; i++) icons[i] = emotes.Icon((EmoteId)i);
            ui.SetEmoteIcons(icons);
            director = gameObject.AddComponent<CelebrationDirector>();
            director.Init(board, rig, fx, audio, emotes, ui);
            match = gameObject.AddComponent<MatchController>();

            ApplyTheme();
            ShowMenu();
        }

        void Update()
        {
            // Sliders fire many changes per second; write the file once they settle.
            if (saveAt >= 0f && Time.unscaledTime >= saveAt) SaveNow();
        }

        void OnApplicationPause(bool paused) { if (paused && save != null) SaveNow(); }

        void OnApplicationQuit() { if (save != null) SaveNow(); }

        void SaveNow()
        {
            saveAt = -1f;
            SaveStore.Save(save);
        }

        // ------------------------------------------------------------------ settings

        void OnSettingChanged(SettingKind kind)
        {
            switch (kind)
            {
                case SettingKind.Music: audio.SetMusicVolume(save.MusicVolume); break;
                case SettingKind.Sfx: audio.SetSfxVolume(save.SfxVolume); break;
                case SettingKind.Haptics: Haptics.Enabled = save.Haptics; Haptics.Play(HapticKind.Thud); break;
                case SettingKind.ReduceMotion: MotionSettings.Reduce = save.ReduceMotion; break;
                case SettingKind.Theme: board.ApplyTheme(save.Theme); ApplyTheme(); break;
                case SettingKind.Rules: break; // applies to the next new match
            }
            saveAt = Time.unscaledTime + 0.4f;
        }

        void ApplyTheme()
        {
            var theme = Themes.All[save.Theme];
            cam.backgroundColor = MeshConvert.ToColor(theme.Background);
            sun.color = MeshConvert.ToColor(theme.Light);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = MeshConvert.ToColor(theme.Ambient);
            dice.ApplyTheme(theme);
            motes.ApplyTheme(theme);
        }

        // ------------------------------------------------------------------ flow

        void ShowMenu()
        {
            match.Stop();
            director.Clear();
            turn.Hide();
            rig.Overview();
            dice.Hide();
            board.Build(new[] { true, true, true, true }, null, save.Theme);
            ui.ShowMainMenu(CanResume());
        }

        bool CanResume() => save.HasMatch && save.Match != null && LudoGame.TryRestore(save.Match, out _);

        void StartNew(MatchSetup setup)
        {
            if (!setup.IsValid(out _)) return;

            save.MatchSetup = setup.Clone();
            save.SeatKinds = setup.SeatKinds();
            save.BotLevels = (int[])setup.BotLevels.Clone();
            Launch(new LudoGame(setup.ToConfig(save.Rules)));
        }

        void Resume()
        {
            if (!LudoGame.TryRestore(save.Match, out LudoGame game)) { ShowMenu(); return; }
            Launch(game);
        }

        /// <summary>Same seats, same bot levels, fresh game (and the rules currently selected in Settings).</summary>
        void Rematch() => StartNew(save.MatchSetup.Clone());

        void Launch(LudoGame game)
        {
            var session = new GameSession(game, new DiceService(stats));
            save.HasMatch = true;
            save.Match = game.ToSnapshot();
            SaveNow();
            match.Begin(session, stats, save, board, dice, rig, ui, audio, emotes, director, fx, turn);
        }

        // ------------------------------------------------------------------ scene setup

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            rig = cam.gameObject.GetComponent<CameraRig>();
            if (rig == null) rig = cam.gameObject.AddComponent<CameraRig>();
            rig.Attach(cam);

            // 3D picking for the pawns (the UI uses the GraphicRaycaster on the canvas).
            if (cam.GetComponent<PhysicsRaycaster>() == null) cam.gameObject.AddComponent<PhysicsRaycaster>();
        }

        void SetupLight()
        {
            // Remove the template scene's lights so the theme controls the look.
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) l.gameObject.SetActive(false);

            var go = new GameObject("Sun");
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.05f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.4f;
            go.transform.rotation = Quaternion.Euler(52f, -28f, 0f); // from the upper-left, toward the camera side
        }

        void SetupEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Debug.LogError("Needs Project Settings > Player > Active Input Handling = 'Both' (or 'Input Manager (Old)'). " +
                           "Taps will not work with the new Input System only.");
#endif
            go.AddComponent<StandaloneInputModule>();
        }
    }
}
