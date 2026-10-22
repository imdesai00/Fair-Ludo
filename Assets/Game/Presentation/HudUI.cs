using System;
using System.Collections.Generic;
using Ludo.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo.Presentation
{
    /// <summary>Keeps a panel inside the display's safe area (notches, punch-holes, gesture bars).</summary>
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect applied;
        Vector2Int screen;

        void Update()
        {
            var safe = Screen.safeArea;
            if (safe == applied && screen.x == Screen.width && screen.y == Screen.height) return;
            applied = safe;
            screen = new Vector2Int(Screen.width, Screen.height);
            if (screen.x == 0 || screen.y == 0) return;

            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            rt.anchorMax = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// All 2D UI: the full-screen screens (menu, setup, settings, stats, fairness, pause), the in-game HUD
    /// (player chips, roll, emotes, popups) and the results card. Built entirely in code.
    /// Screens edit <see cref="UiContext"/> and raise callbacks; the app persists and applies them.
    /// </summary>
    public sealed class HudUI : MonoBehaviour
    {
        // ---- callbacks to the app
        public Action RollPressed, SkipPressed, ResumeRequested, RematchRequested, QuitToMenuRequested, ResetStatsRequested;
        public Action<MatchSetup> StartRequested;
        public Action<int> EmotePicked;
        public Action<SettingKind> SettingChanged;
        public Action BenchmarkRequested, ReportRequested;
        /// <summary>The quality actually in use (set by the app; shown in Settings).</summary>
        public string ResolvedGraphics = "High";

        public UiKit Kit { get; private set; }
        public UiContext Context { get; private set; }
        public bool InMatch { get; private set; }

        /// <summary>True while any full-screen screen is open: the match loop waits instead of advancing.</summary>
        public bool Blocking => stack.Count > 0;

        public bool ResultsVisible => resultsRoot != null && resultsRoot.gameObject.activeSelf;

        RectTransform hudSafe, screensSafe, hudRoot;
        Image backdrop;
        readonly Dictionary<ScreenId, UiScreen> screens = new Dictionary<ScreenId, UiScreen>();
        readonly List<ScreenId> stack = new List<ScreenId>();
        MainMenuScreen mainMenu;
        ReportScreen reportScreen;

        // HUD
        Text status, dice, popup;
        Button rollButton, emoteButton;
        Text rollLabel;
        RectTransform emotePicker, skipOverlay;
        float popupTime, popupLength;
        readonly PlayerChip[] chips = new PlayerChip[Board.SeatCount];
        RectTransform chipsRoot;

        // results
        RectTransform resultsRoot;
        readonly Text[] resultRows = new Text[Board.SeatCount];
        readonly Image[] resultIcons = new Image[Board.SeatCount];

        sealed class PlayerChip
        {
            public RectTransform Root;
            public Image Glow, Back, Icon;
            public Text Name, Role;
            public readonly Image[] Pips = new Image[Board.TokensPerSeat];
            public bool Active;
        }

        public static HudUI Create(UiContext ctx)
        {
            var go = new GameObject("HudUI");
            var ui = go.AddComponent<HudUI>();
            ui.Context = ctx;
            ui.Kit = new UiKit();
            ui.Build();
            return ui;
        }

        public void SetClickSound(Action a) => Kit.ClickSound = a;

        // ====================================================================== build

        void Build()
        {
            var canvasGo = new GameObject("Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            hudSafe = Kit.Rect("HudSafe", canvasGo.transform);
            Flow.StretchTo(hudSafe);
            hudSafe.gameObject.AddComponent<SafeAreaFitter>();

            var back = Kit.Rect("Backdrop", canvasGo.transform);
            Flow.StretchTo(back);
            backdrop = back.gameObject.AddComponent<Image>();
            backdrop.color = UiTheme.Bg;
            backdrop.gameObject.SetActive(false);

            screensSafe = Kit.Rect("ScreensSafe", canvasGo.transform);
            Flow.StretchTo(screensSafe);
            screensSafe.gameObject.AddComponent<SafeAreaFitter>();

            BuildHud();
            BuildResults();

            mainMenu = new MainMenuScreen();
            Register(ScreenId.MainMenu, mainMenu);
            Register(ScreenId.Setup, new SetupScreen());
            Register(ScreenId.Settings, new SettingsScreen());
            Register(ScreenId.Stats, new StatsScreen());
            Register(ScreenId.Fairness, new FairnessScreen());
            Register(ScreenId.Pause, new PauseScreen());
            reportScreen = new ReportScreen();
            Register(ScreenId.Report, reportScreen);
        }

        void Register(ScreenId id, UiScreen screen)
        {
            screen.Build(this, screensSafe);
            screens[id] = screen;
        }

        void BuildHud()
        {
            hudRoot = Kit.Rect("Hud", hudSafe);
            Flow.StretchTo(hudRoot);

            chipsRoot = Kit.Rect("Chips", hudRoot);
            chipsRoot.anchorMin = new Vector2(0f, 1f); chipsRoot.anchorMax = new Vector2(1f, 1f);
            chipsRoot.offsetMin = new Vector2(16f, -190f); chipsRoot.offsetMax = new Vector2(-16f, -16f);
            for (int s = 0; s < Board.SeatCount; s++) chips[s] = BuildChip(s);

            status = Kit.Label(hudRoot, "", 40, UiTheme.Text, TextAnchor.UpperCenter);
            status.rectTransform.anchorMin = new Vector2(0f, 1f); status.rectTransform.anchorMax = new Vector2(1f, 1f);
            status.rectTransform.offsetMin = new Vector2(30f, -310f); status.rectTransform.offsetMax = new Vector2(-30f, -200f);

            dice = Kit.Label(hudRoot, "", 150, UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            dice.rectTransform.anchorMin = dice.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            dice.rectTransform.offsetMin = new Vector2(-150f, 270f); dice.rectTransform.offsetMax = new Vector2(150f, 440f);

            rollButton = Kit.Button(hudRoot, "ROLL", UiTheme.Accent, () => RollPressed?.Invoke(), 56, UiTheme.AccentDark);
            var rrt = rollButton.GetComponent<RectTransform>();
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0f);
            rrt.offsetMin = new Vector2(-300f, 70f); rrt.offsetMax = new Vector2(300f, 250f);
            rollLabel = rollButton.GetComponentInChildren<Text>();
            rollButton.gameObject.SetActive(false);

            // Tap-to-skip layer: above the HUD, below the buttons that must stay usable during animations.
            skipOverlay = Kit.Rect("SkipOverlay", hudRoot);
            Flow.StretchTo(skipOverlay);
            var img = skipOverlay.gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.001f); // must be non-zero alpha to catch raycasts
            var btn = skipOverlay.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => SkipPressed?.Invoke());
            skipOverlay.gameObject.SetActive(false);

            var pause = Kit.Button(hudRoot, "Pause", UiTheme.PanelHi, () => Open(ScreenId.Pause), 38);
            var prt = pause.GetComponent<RectTransform>();
            prt.anchorMin = prt.anchorMax = new Vector2(0f, 0f);
            prt.pivot = new Vector2(0f, 0f);
            prt.offsetMin = new Vector2(20f, 70f); prt.offsetMax = new Vector2(230f, 200f);

            emoteButton = Kit.Button(hudRoot, "Emote", new Color32(140, 90, 180, 255), () => emotePicker.gameObject.SetActive(!emotePicker.gameObject.activeSelf), 38);
            var ert = emoteButton.GetComponent<RectTransform>();
            ert.anchorMin = ert.anchorMax = new Vector2(1f, 0f);
            ert.pivot = new Vector2(1f, 0f);
            ert.offsetMin = new Vector2(-230f, 70f); ert.offsetMax = new Vector2(-20f, 200f);
            emoteButton.gameObject.SetActive(false);

            emotePicker = Kit.Box(hudRoot, "EmotePicker", new Color(0.05f, 0.06f, 0.1f, 0.94f)).rectTransform;
            emotePicker.anchorMin = emotePicker.anchorMax = new Vector2(0.5f, 0f);
            emotePicker.offsetMin = new Vector2(-510f, 220f); emotePicker.offsetMax = new Vector2(510f, 660f);
            emotePicker.gameObject.SetActive(false);

            popup = Kit.Label(hudRoot, "", 150, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            popup.rectTransform.anchorMin = new Vector2(0f, 0.5f); popup.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            popup.rectTransform.offsetMin = new Vector2(0f, -150f); popup.rectTransform.offsetMax = new Vector2(0f, 150f);
            popup.gameObject.SetActive(false);

            hudRoot.gameObject.SetActive(false);
        }

        PlayerChip BuildChip(int seat)
        {
            var c = new PlayerChip();
            c.Root = Kit.Rect("Chip" + seat, chipsRoot);

            c.Glow = Kit.Box(c.Root, "Glow", UiTheme.Accent);
            c.Glow.rectTransform.anchorMin = Vector2.zero; c.Glow.rectTransform.anchorMax = Vector2.one;
            c.Glow.rectTransform.offsetMin = new Vector2(-6f, -6f); c.Glow.rectTransform.offsetMax = new Vector2(6f, 6f);

            c.Back = Kit.Box(c.Root, "Back", UiTheme.Panel);
            Flow.StretchTo(c.Back.rectTransform);

            c.Icon = Kit.Icon(c.Back.transform, seat, 54f);
            c.Icon.rectTransform.anchorMin = c.Icon.rectTransform.anchorMax = new Vector2(0f, 1f);
            c.Icon.rectTransform.pivot = new Vector2(0f, 1f);
            c.Icon.rectTransform.anchoredPosition = new Vector2(12f, -12f);

            c.Name = Kit.Label(c.Back.transform, GameStyle.SeatNames[seat].Split(' ')[0], 34, UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            c.Name.rectTransform.anchorMin = new Vector2(0f, 0.5f); c.Name.rectTransform.anchorMax = Vector2.one;
            c.Name.rectTransform.offsetMin = new Vector2(72f, 0f); c.Name.rectTransform.offsetMax = new Vector2(-6f, -8f);

            c.Role = Kit.Label(c.Back.transform, "", 26, UiTheme.TextDim, TextAnchor.MiddleLeft);
            c.Role.rectTransform.anchorMin = new Vector2(0f, 0.28f); c.Role.rectTransform.anchorMax = new Vector2(1f, 0.55f);
            c.Role.rectTransform.offsetMin = new Vector2(72f, 0f); c.Role.rectTransform.offsetMax = new Vector2(-6f, 0f);

            for (int i = 0; i < Board.TokensPerSeat; i++)
            {
                var rt = Kit.Rect("Pip" + i, c.Back.transform);
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = Kit.Disc;
                img.raycastTarget = false;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.sizeDelta = new Vector2(24f, 24f);
                rt.anchoredPosition = new Vector2(14f + i * 32f, 10f);
                c.Pips[i] = img;
            }
            return c;
        }

        void BuildResults()
        {
            // No full-screen backdrop: the podium scene must stay visible above the card.
            resultsRoot = Kit.Rect("Results", hudRoot);
            Flow.StretchTo(resultsRoot);

            var card = Kit.Box(resultsRoot, "Card", new Color(0.06f, 0.07f, 0.11f, 0.9f), raycast: true).rectTransform; // swallows taps meant for the buttons underneath
            card.anchorMin = new Vector2(0f, 0f); card.anchorMax = new Vector2(1f, 0f);
            card.offsetMin = Vector2.zero; card.offsetMax = new Vector2(0f, 780f);

            var title = Kit.Label(card, "Results", 56, UiTheme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.offsetMin = new Vector2(0f, -110f); title.rectTransform.offsetMax = new Vector2(0f, -10f);

            for (int i = 0; i < Board.SeatCount; i++)
            {
                var row = Kit.Rect("Row" + i, card);
                row.anchorMin = new Vector2(0f, 1f); row.anchorMax = new Vector2(1f, 1f);
                row.offsetMin = new Vector2(50f, -130f - (i + 1) * 98f); row.offsetMax = new Vector2(-50f, -130f - i * 98f);

                var icon = Kit.Icon(row, 0, 62f);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.pivot = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(120f, 0f);
                resultIcons[i] = icon;

                var t = Kit.Label(row, "", 42, UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                t.rectTransform.offsetMin = new Vector2(0f, 0f);
                resultRows[i] = t;
            }

            var rematch = Kit.Button(card, "Rematch", UiTheme.Good, () => RematchRequested?.Invoke(), 48);
            var rr = rematch.GetComponent<RectTransform>();
            rr.anchorMin = new Vector2(0f, 0f); rr.anchorMax = new Vector2(0.5f, 0f);
            rr.offsetMin = new Vector2(40f, 40f); rr.offsetMax = new Vector2(-12f, 190f);
            var menu = Kit.Button(card, "Main menu", UiTheme.Accent, () => QuitToMenuRequested?.Invoke(), 48, UiTheme.AccentDark);
            var mr = menu.GetComponent<RectTransform>();
            mr.anchorMin = new Vector2(0.5f, 0f); mr.anchorMax = new Vector2(1f, 0f);
            mr.offsetMin = new Vector2(12f, 40f); mr.offsetMax = new Vector2(-40f, 190f);
            resultsRoot.gameObject.SetActive(false);
        }

        // ====================================================================== navigation

        public void ShowMainMenu(bool canResume)
        {
            stack.Clear();
            foreach (var s in screens.Values) s.Root.gameObject.SetActive(false);
            InMatch = false;
            ShowHud(false);
            HideResults();
            mainMenu.CanResume = canResume;
            Open(ScreenId.MainMenu);
        }

        public void Open(ScreenId id)
        {
            if (stack.Count > 0) screens[stack[stack.Count - 1]].Root.gameObject.SetActive(false);
            stack.Add(id);
            var screen = screens[id];
            screen.Root.gameObject.SetActive(true);
            screen.Root.SetAsLastSibling();
            screen.OnShow();
            backdrop.gameObject.SetActive(true);
            backdrop.color = id == ScreenId.Pause ? UiTheme.Scrim : UiTheme.Bg;
            emotePicker.gameObject.SetActive(false);
        }

        public void OpenSetup(SetupMode mode)
        {
            Context.Save.Setup.SwitchMode(mode);
            Open(ScreenId.Setup);
        }

        public void Back()
        {
            if (stack.Count == 0) return;
            screens[stack[stack.Count - 1]].Root.gameObject.SetActive(false);
            stack.RemoveAt(stack.Count - 1);
            if (stack.Count == 0) { backdrop.gameObject.SetActive(false); return; }

            var top = stack[stack.Count - 1];
            screens[top].Root.gameObject.SetActive(true);
            screens[top].OnShow();
            backdrop.color = top == ScreenId.Pause ? UiTheme.Scrim : UiTheme.Bg;
        }

        public void CloseAllScreens()
        {
            foreach (var s in screens.Values) s.Root.gameObject.SetActive(false);
            stack.Clear();
            backdrop.gameObject.SetActive(false);
        }

        // ---- requests raised by screens
        public void RequestResume() => ResumeRequested?.Invoke();
        public void RequestStart(MatchSetup setup) => StartRequested?.Invoke(setup);
        public void RequestQuitToMenu() => QuitToMenuRequested?.Invoke();
        public void RequestResetStats() => ResetStatsRequested?.Invoke();
        public void Changed(SettingKind kind) => SettingChanged?.Invoke(kind);
        public void RequestBenchmark() => BenchmarkRequested?.Invoke();
        public void RequestReport() => ReportRequested?.Invoke();

        public void ShowReport(string text)
        {
            reportScreen.SetText(text);
            Open(ScreenId.Report);
        }

        // ====================================================================== match HUD

        public void ShowHud(bool visible)
        {
            hudRoot.gameObject.SetActive(visible);
            if (!visible) { rollButton.gameObject.SetActive(false); emotePicker.gameObject.SetActive(false); skipOverlay.gameObject.SetActive(false); }
        }

        public void BeginMatch()
        {
            InMatch = true;
            CloseAllScreens();
            HideResults();
            ShowHud(true);
            SetStatus("");
            SetDice(0);
            ShowEmoteButton(true);
        }

        public void SetStatus(string s) => status.text = s;

        public void SetDice(int value) => dice.text = value <= 0 ? "" : value.ToString();

        public void ShowRoll(bool visible, int seat = 0)
        {
            rollButton.gameObject.SetActive(visible);
            if (!visible) return;
            rollLabel.text = "ROLL";
            rollButton.GetComponent<Image>().color = GameStyle.SeatColors[seat];
            rollLabel.color = seat == 2 ? UiTheme.AccentDark : Color.white;
        }

        public void SetSkipOverlay(bool on) => skipOverlay.gameObject.SetActive(on);

        public void ShowEmoteButton(bool visible)
        {
            emoteButton.gameObject.SetActive(visible);
            if (!visible) emotePicker.gameObject.SetActive(false);
        }

        public void SetEmoteIcons(Sprite[] icons)
        {
            for (int i = 0; i < icons.Length; i++)
            {
                int index = i;
                var cell = Kit.Box(emotePicker, "Emote" + i, new Color(1f, 1f, 1f, 0.1f), raycast: true);
                var b = cell.gameObject.AddComponent<Button>();
                b.targetGraphic = cell;
                b.onClick.AddListener(() => { Kit.PlayClick(); emotePicker.gameObject.SetActive(false); EmotePicked?.Invoke(index); });
                int col = i % 5, row = i / 5;
                var rt = cell.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(180f, 180f);
                rt.anchoredPosition = new Vector2(20f + col * 200f, -20f - row * 210f);

                var iconRt = Kit.Rect("Icon", rt);
                Flow.StretchTo(iconRt);
                iconRt.offsetMin = new Vector2(8f, 8f); iconRt.offsetMax = new Vector2(-8f, -8f);
                var icon = iconRt.gameObject.AddComponent<Image>();
                icon.sprite = icons[i];
                icon.raycastTarget = false;
            }
        }

        /// <summary>Big comic text (BONK!, 1st!). Uses unscaled time so slow-motion doesn't stretch it.</summary>
        public void Popup(string text, Color color, float seconds)
        {
            popup.text = text;
            popup.color = color;
            popupLength = Mathf.Max(0.2f, seconds);
            popupTime = 0f;
            popup.gameObject.SetActive(true);
        }

        /// <summary>Refreshes the player chips: whose turn, tokens home, finishing rank.</summary>
        public void UpdatePlayers(LudoGame game)
        {
            var setup = Context.Save.MatchSetup;
            int active = 0;
            for (int s = 0; s < Board.SeatCount; s++) if (game.IsSeatActive(s)) active++;

            int slot = 0;
            for (int s = 0; s < Board.SeatCount; s++)
            {
                var c = chips[s];
                bool on = game.IsSeatActive(s);
                c.Root.gameObject.SetActive(on);
                if (!on) continue;

                var rt = c.Root;
                rt.anchorMin = new Vector2(slot / (float)active, 0f);
                rt.anchorMax = new Vector2((slot + 1) / (float)active, 1f);
                rt.offsetMin = new Vector2(slot == 0 ? 0f : 5f, 0f);
                rt.offsetMax = new Vector2(slot == active - 1 ? 0f : -5f, 0f);
                slot++;

                int rank = game.GetRank(s);
                c.Role.text = rank > 0 ? Ordinal.Of(rank) + " place" : setup.Describe(s);
                c.Role.color = rank > 0 ? UiTheme.Accent : UiTheme.TextDim;
                for (int t = 0; t < Board.TokensPerSeat; t++)
                    c.Pips[t].color = game.GetProgress(s, t) == Board.Home ? GameStyle.SeatColors[s] : new Color32(70, 76, 100, 255);
                c.Active = game.Phase != GamePhase.GameOver && s == game.CurrentSeat && rank == 0;
                c.Glow.gameObject.SetActive(c.Active);
            }
        }

        public void ShowResults(LudoGame game)
        {
            var setup = Context.Save.MatchSetup;
            for (int i = 0; i < Board.SeatCount; i++)
            {
                bool has = i < game.FinishOrder.Count;
                resultRows[i].gameObject.SetActive(has);
                resultIcons[i].gameObject.SetActive(has);
                if (!has) continue;
                int seat = game.FinishOrder[i];
                resultIcons[i].sprite = Kit.Shapes[seat];
                resultIcons[i].color = GameStyle.SeatColors[seat];
                resultRows[i].text = $"{Ordinal.Of(i + 1)}      {GameStyle.SeatNames[seat]}  -  {setup.Describe(seat)}   ({game.TokensHome(seat)}/4 home)";
                resultRows[i].rectTransform.offsetMin = new Vector2(200f, 0f);
            }
            resultsRoot.gameObject.SetActive(true);
        }

        public void HideResults() => resultsRoot.gameObject.SetActive(false);

        // ====================================================================== per-frame

        void Update()
        {
            if (popup.gameObject.activeSelf)
            {
                popupTime += Time.unscaledDeltaTime;
                float k = popupTime / popupLength;
                if (k >= 1f) popup.gameObject.SetActive(false);
                else
                {
                    float pop = MotionSettings.Reduce ? 1f : (k < 0.15f ? Mathf.Lerp(0.2f, 1.25f, k / 0.15f) : k < 0.3f ? Mathf.Lerp(1.25f, 1f, (k - 0.15f) / 0.15f) : 1f);
                    popup.rectTransform.localScale = Vector3.one * pop;
                    var col = popup.color;
                    col.a = k > 0.75f ? (1f - k) / 0.25f : 1f;
                    popup.color = col;
                }
            }

            if (hudRoot.gameObject.activeSelf)
                foreach (var c in chips)
                {
                    if (!c.Active) continue;
                    var g = UiTheme.Accent;
                    g.a = MotionSettings.Reduce ? 1f : 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
                    c.Glow.color = g;
                }

#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) OnAndroidBack();
#endif
        }

        /// <summary>The Android back button: close the top screen, or open the pause menu during a match.</summary>
        void OnAndroidBack()
        {
            if (emotePicker.gameObject.activeSelf) { emotePicker.gameObject.SetActive(false); return; }
            if (stack.Count > 1 || (stack.Count == 1 && InMatch)) { Back(); return; }
            if (stack.Count == 0 && InMatch)
            {
                if (ResultsVisible) QuitToMenuRequested?.Invoke();
                else Open(ScreenId.Pause);
                return;
            }
            if (stack.Count == 1 && !InMatch) Application.Quit();
        }
    }
}
