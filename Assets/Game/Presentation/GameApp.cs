using Ludo.Logic;
using Ludo.Logic.Bots;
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
        MatchController match;
        SaveData save;
        DiceStats stats;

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

            SetupCamera();
            SetupLight();
            SetupEventSystem();

            ui = HudUI.Create();
            ui.StartPressed = StartNew;
            ui.ResumePressed = Resume;
            ui.DiceStatsPressed = () => ui.ShowDiceStats(MatchController.DescribeStats(stats));
            ui.ClosePanelPressed = () => ui.HideOverlays();
            ui.MenuPressed = ShowMenu;
            ui.ThemeChanged = SetTheme;
            ui.SetTheme(save.Theme);

            board = new GameObject("Board").AddComponent<BoardView>();
            board.Build(new[] { true, true, true, true }, null, save.Theme); // menu backdrop
            dice = new GameObject("Dice").AddComponent<DiceView>();
            dice.Build();
            motes = new GameObject("Motes").AddComponent<AmbientMotes>();
            motes.Build();
            match = gameObject.AddComponent<MatchController>();

            ApplyTheme();
            ShowMenu();

            if (ToonMaterials.UsingFallback)
                ui.SetStatus("Toon shader failed to compile - flat fallback in use. See Console.");
        }

        // ------------------------------------------------------------------ flow

        void ShowMenu()
        {
            match.Stop();
            rig.Overview();
            ui.HideOverlays();
            ui.ShowRoll(false);
            ui.SetSkipOverlay(false);
            if (!ToonMaterials.UsingFallback) ui.SetStatus("");
            ui.SetDice(0);
            dice.Hide();
            board.Build(new[] { true, true, true, true }, null, save.Theme);
            ui.ShowMenu(true, CanResume());
        }

        bool CanResume() => save.HasMatch && save.Match != null && LudoGame.TryRestore(save.Match, out _);

        void SetTheme(int index)
        {
            save.Theme = index;
            board.ApplyTheme(index);
            ApplyTheme();
            SaveStore.Save(save);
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

        void StartNew(int players, int mode, int level)
        {
            var config = MatchConfig.ForPlayerCount(players);
            var game = new LudoGame(config);

            for (int s = 0; s < Board.SeatCount; s++)
            {
                bool bot = mode == 0 && config.ActiveSeats[s] && s != 0;
                save.SeatKinds[s] = bot ? 1 : 0;
                save.BotLevels[s] = level;
            }
            Launch(game);
        }

        void Resume()
        {
            if (!LudoGame.TryRestore(save.Match, out LudoGame game)) { ShowMenu(); return; }
            Launch(game);
        }

        void Launch(LudoGame game)
        {
            ui.ShowMenu(false, false);
            ui.HideOverlays();
            var session = new GameSession(game, new DiceService(stats));
            save.HasMatch = true;
            save.Match = game.ToSnapshot();
            SaveStore.Save(save);
            match.Begin(session, stats, save, board, dice, rig, ui);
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
