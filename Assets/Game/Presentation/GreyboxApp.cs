using Ludo.Logic;
using Ludo.Logic.Bots;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ludo.Presentation
{
    /// <summary>Entry point. Builds camera, input, UI and board at runtime so ANY scene (even an empty one) runs the game.</summary>
    public sealed class GreyboxApp : MonoBehaviour
    {
        Camera cam;
        GreyboxUI ui;
        BoardView board;
        MatchController match;
        SaveData save;
        DiceStats stats;
        int lastW, lastH;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindFirstObjectByType<GreyboxApp>() != null) return;
            new GameObject("GreyboxApp").AddComponent<GreyboxApp>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void Start()
        {
            SetupCamera();
            SetupEventSystem();

            save = SaveStore.Load();
            stats = new DiceStats(save.Lifetime); // session counters start at zero on every launch

            ui = GreyboxUI.Create();
            ui.StartPressed = StartNew;
            ui.ResumePressed = Resume;
            ui.DiceStatsPressed = () => ui.ShowDiceStats(MatchController.DescribeStats(stats));
            ui.ClosePanelPressed = () => ui.HideOverlays();
            ui.MenuPressed = ShowMenu;

            var boardGo = new GameObject("Board");
            board = boardGo.AddComponent<BoardView>();
            match = gameObject.AddComponent<MatchController>();

            ShowMenu();
        }

        void Update()
        {
            if (cam != null && (Screen.width != lastW || Screen.height != lastH)) FitCamera();
        }

        // ------------------------------------------------------------------ flow

        void ShowMenu()
        {
            match.Stop();
            ui.HideOverlays();
            ui.ShowRoll(false);
            ui.SetSkipOverlay(false);
            ui.SetStatus("");
            ui.SetDice(0);
            ui.ShowMenu(true, CanResume());
        }

        bool CanResume() => save.HasMatch && save.Match != null && LudoGame.TryRestore(save.Match, out _);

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
            match.Begin(session, stats, save, board, ui);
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
            cam.orthographic = true;
            cam.transform.SetPositionAndRotation(new Vector3(7f, 7f, -10f), Quaternion.identity);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GreyboxStyle.Background;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            if (cam.GetComponent<UnityEngine.EventSystems.Physics2DRaycaster>() == null)
                cam.gameObject.AddComponent<UnityEngine.EventSystems.Physics2DRaycaster>();
            FitCamera();
        }

        // Board is 15.6 units wide; fit that to the screen width and leave the rest for the HUD.
        void FitCamera()
        {
            lastW = Screen.width; lastH = Screen.height;
            float aspect = Mathf.Max(0.1f, (float)Screen.width / Screen.height);
            cam.orthographicSize = Mathf.Max(7.9f / aspect, 8.5f);
        }

        void SetupEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Debug.LogError("Greybox needs Project Settings > Player > Active Input Handling = 'Both' (or 'Input Manager (Old)'). " +
                           "Taps will not work with the new Input System only.");
#endif
            go.AddComponent<StandaloneInputModule>();
        }
    }
}
