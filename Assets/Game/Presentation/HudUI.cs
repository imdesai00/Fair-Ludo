using System;
using System.Collections.Generic;
using Ludo.Logic;
using Ludo.Logic.Data;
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
    /// All 2D UI: the full-screen screens (menu, setup, profile, history, settings, stats, fairness, pause), the in-game HUD
    /// and the results card. The HUD follows the usual Ludo layout: one player card in each corner of the screen, next to its
    /// corner of the board, with the dice button inside the card of whoever is about to roll.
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
        Text banner, popup;
        Button emoteButton;
        RectTransform emotePicker, skipOverlay;
        float popupTime, popupLength;
        readonly PlayerCard[] cards = new PlayerCard[Board.SeatCount];
        int rollSeat = -1;
        readonly int[] shownDice = new int[Board.SeatCount];

        // results
        RectTransform resultsRoot;
        readonly Text[] resultRows = new Text[Board.SeatCount];
        readonly Image[] resultIcons = new Image[Board.SeatCount];

        const float CardHeight = HudLayout.CardHeight;

        sealed class PlayerCard
        {
            public RectTransform Root;
            public Image Glow, Back, AvatarBack, AvatarIcon, Dice;
            public Text Name, Sub;
            public Button DiceButton;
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
            backdrop.sprite = Kit.Backdrop;
            backdrop.color = Color.white;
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
            Register(ScreenId.Profile, new ProfileScreen());
            Register(ScreenId.History, new HistoryScreen());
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

            for (int s = 0; s < Board.SeatCount; s++) cards[s] = BuildCard(s);

            // top bar: pause, a one-line banner, emotes
            var pause = Kit.Button(hudRoot, "Pause", UiTheme.PanelHi, () => Open(ScreenId.Pause), 34);
            var prt = pause.GetComponent<RectTransform>();
            prt.anchorMin = prt.anchorMax = new Vector2(0f, 1f);
            prt.pivot = new Vector2(0f, 1f);
            prt.offsetMin = new Vector2(24f, -130f); prt.offsetMax = new Vector2(214f, -24f);

            emoteButton = Kit.Button(hudRoot, "Emote", new Color32(166, 92, 230, 255), () => emotePicker.gameObject.SetActive(!emotePicker.gameObject.activeSelf), 34);
            var ert = emoteButton.GetComponent<RectTransform>();
            ert.anchorMin = ert.anchorMax = new Vector2(1f, 1f);
            ert.pivot = new Vector2(1f, 1f);
            ert.offsetMin = new Vector2(-214f, -130f); ert.offsetMax = new Vector2(-24f, -24f);
            emoteButton.gameObject.SetActive(false);

            banner = Kit.Label(hudRoot, "", 40, UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            banner.rectTransform.anchorMin = new Vector2(0f, 1f); banner.rectTransform.anchorMax = new Vector2(1f, 1f);
            banner.rectTransform.offsetMin = new Vector2(230f, -140f); banner.rectTransform.offsetMax = new Vector2(-230f, -14f);

            // Tap-to-skip layer: above the cards, below the buttons that must stay usable during animations.
            skipOverlay = Kit.Rect("SkipOverlay", hudRoot);
            Flow.StretchTo(skipOverlay);
            var img = skipOverlay.gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.001f); // must be non-zero alpha to catch raycasts
            var btn = skipOverlay.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => SkipPressed?.Invoke());
            skipOverlay.gameObject.SetActive(false);

            // pause + emote + banner must stay clickable/visible above the skip layer
            prt.SetAsLastSibling();
            ((RectTransform)emoteButton.transform).SetAsLastSibling();
            banner.rectTransform.SetAsLastSibling();

            emotePicker = Kit.Box(hudRoot, "EmotePicker", new Color(0.06f, 0.05f, 0.18f, 0.96f)).rectTransform;
            emotePicker.anchorMin = emotePicker.anchorMax = new Vector2(0.5f, 0.5f);
            emotePicker.sizeDelta = new Vector2(1020f, 440f);
            emotePicker.anchoredPosition = Vector2.zero;
            emotePicker.gameObject.SetActive(false);

            popup = Kit.Label(hudRoot, "", 150, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            popup.rectTransform.anchorMin = new Vector2(0f, 0.5f); popup.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            popup.rectTransform.offsetMin = new Vector2(0f, -150f); popup.rectTransform.offsetMax = new Vector2(0f, 150f);
            popup.gameObject.SetActive(false);

            hudRoot.gameObject.SetActive(false);
        }

        PlayerCard BuildCard(int seat)
        {
            var c = new PlayerCard();
            Color seatColor = GameStyle.SeatColors[seat];
            c.Root = Kit.Rect("Card" + seat, hudRoot);

            c.Glow = Kit.Box(c.Root, "Glow", Color.white);
            c.Glow.rectTransform.anchorMin = Vector2.zero; c.Glow.rectTransform.anchorMax = Vector2.one;
            c.Glow.rectTransform.offsetMin = new Vector2(-8f, -8f); c.Glow.rectTransform.offsetMax = new Vector2(8f, 8f);

            c.Back = Kit.Box(c.Root, "Back", UiTheme.Darker(seatColor, 0.18f));
            Flow.StretchTo(c.Back.rectTransform);
            var sh = c.Back.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.35f);
            sh.effectDistance = new Vector2(0f, -8f);

            // avatar: a white disc carrying the seat's shape in its colour (so colour is never the only cue)
            c.AvatarBack = Kit.Rect("AvatarBack", c.Back.transform).gameObject.AddComponent<Image>();
            c.AvatarBack.sprite = Kit.Disc;
            c.AvatarBack.color = Color.white;
            c.AvatarBack.raycastTarget = false;
            var ab = c.AvatarBack.rectTransform;
            ab.anchorMin = ab.anchorMax = new Vector2(0f, 0.5f); ab.pivot = new Vector2(0f, 0.5f);
            ab.sizeDelta = new Vector2(112f, 112f); ab.anchoredPosition = new Vector2(16f, 8f);
            c.AvatarIcon = Kit.Icon(ab, seat, 76f);
            c.AvatarIcon.rectTransform.anchorMin = c.AvatarIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            c.AvatarIcon.rectTransform.anchoredPosition = Vector2.zero;

            c.Name = Kit.Label(c.Back.transform, "", 36, UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            c.Name.rectTransform.anchorMin = new Vector2(0f, 0.5f); c.Name.rectTransform.anchorMax = Vector2.one;
            c.Name.rectTransform.offsetMin = new Vector2(142f, 0f); c.Name.rectTransform.offsetMax = new Vector2(-168f, -14f);

            c.Sub = Kit.Label(c.Back.transform, "", 26, new Color(1f, 1f, 1f, 0.82f), TextAnchor.MiddleLeft);
            c.Sub.rectTransform.anchorMin = new Vector2(0f, 0.28f); c.Sub.rectTransform.anchorMax = new Vector2(1f, 0.56f);
            c.Sub.rectTransform.offsetMin = new Vector2(142f, 0f); c.Sub.rectTransform.offsetMax = new Vector2(-168f, 0f);

            for (int i = 0; i < Board.TokensPerSeat; i++)
            {
                var rt = Kit.Rect("Pip" + i, c.Back.transform);
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = Kit.Disc;
                img.raycastTarget = false;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.sizeDelta = new Vector2(26f, 26f);
                rt.anchoredPosition = new Vector2(146f + i * 36f, 18f);
                c.Pips[i] = img;
            }

            // the dice button: tap it to roll when it is your turn
            int s = seat;
            c.DiceButton = Kit.Button(c.Back.transform, "", Color.white, () => OnDiceTapped(s), 20);
            c.DiceButton.GetComponentInChildren<Text>().gameObject.SetActive(false);
            var db = c.DiceButton.GetComponent<RectTransform>();
            db.anchorMin = db.anchorMax = new Vector2(1f, 0.5f); db.pivot = new Vector2(1f, 0.5f);
            db.sizeDelta = new Vector2(140f, 140f); db.anchoredPosition = new Vector2(-16f, 4f);
            c.Dice = Kit.Rect("Face", db).gameObject.AddComponent<Image>();
            c.Dice.sprite = Kit.DiceFaces[0];
            c.Dice.raycastTarget = false;
            Flow.StretchTo(c.Dice.rectTransform);
            c.DiceButton.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.0f);   // the face sprite is the button's look
            c.DiceButton.interactable = false;

            c.Root.gameObject.SetActive(false);
            return c;
        }

        void OnDiceTapped(int seat)
        {
            if (seat == rollSeat) RollPressed?.Invoke();
        }

        /// <summary>
        /// Places the four cards just outside the board, in the screen corners matching their board corners.
        /// <paramref name="boardTop"/>/<paramref name="boardBottom"/> are the board's edges as fractions of the screen height (0 = bottom).
        /// </summary>
        public void LayoutCards(float boardTop, float boardBottom)
        {
            var safe = Screen.safeArea;
            float h = Mathf.Max(1f, safe.height);
            float ToSafe(float frac) => Mathf.Clamp01((frac * Screen.height - safe.yMin) / h);
            const float gap = HudLayout.CardGap;   // canvas units, applied as an offset from the anchor

            // seats: 0 bottom-left, 1 bottom-right, 2 top-right, 3 top-left
            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                bool top = seat >= 2, left = seat == 0 || seat == 3;
                var rt = cards[seat].Root;
                float y = top ? ToSafe(boardTop) : ToSafe(boardBottom);
                rt.anchorMin = new Vector2(left ? 0.02f : 0.51f, y);
                rt.anchorMax = new Vector2(left ? 0.49f : 0.98f, y);
                rt.pivot = new Vector2(0.5f, top ? 0f : 1f);
                rt.sizeDelta = new Vector2(0f, CardHeight);
                rt.anchoredPosition = new Vector2(0f, top ? gap : -gap);
            }
        }

        void BuildResults()
        {
            // No full-screen backdrop: the podium scene must stay visible above the card.
            resultsRoot = Kit.Rect("Results", hudRoot);
            Flow.StretchTo(resultsRoot);

            var card = Kit.Box(resultsRoot, "Card", new Color(0.09f, 0.07f, 0.28f, 0.92f), raycast: true).rectTransform; // swallows taps meant for the buttons underneath
            card.anchorMin = new Vector2(0f, 0f); card.anchorMax = new Vector2(1f, 0f);
            card.offsetMin = Vector2.zero; card.offsetMax = new Vector2(0f, 780f);

            var title = Kit.Label(card, "Results", 60, UiTheme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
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

                var t = Kit.Label(row, "", 40, UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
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
            backdrop.color = id == ScreenId.Pause ? new Color(1f, 1f, 1f, 0.9f) : Color.white;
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
            backdrop.color = top == ScreenId.Pause ? new Color(1f, 1f, 1f, 0.9f) : Color.white;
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
            if (!visible) { rollSeat = -1; emotePicker.gameObject.SetActive(false); skipOverlay.gameObject.SetActive(false); }
        }

        public void BeginMatch()
        {
            InMatch = true;
            CloseAllScreens();
            HideResults();
            ShowHud(true);
            rollSeat = -1;
            for (int s = 0; s < Board.SeatCount; s++) { shownDice[s] = 0; cards[s].Dice.sprite = Kit.DiceFaces[0]; cards[s].DiceButton.interactable = false; }
            SetStatus("");
            ShowEmoteButton(true);
        }

        /// <summary>The one-line banner at the top ("Blue's turn", "Captured!").</summary>
        public void SetStatus(string s) => banner.text = s;

        /// <summary>Shows the last roll on a seat's card (0 clears it back to the empty die).</summary>
        public void SetDice(int seat, int value)
        {
            if (seat < 0 || seat >= Board.SeatCount) return;
            shownDice[seat] = value;
            RefreshDice(seat);
        }

        /// <summary>Makes one seat's dice button live ("tap to roll"), or turns them all off.</summary>
        public void ShowRoll(bool visible, int seat = 0)
        {
            rollSeat = visible ? seat : -1;
            for (int s = 0; s < Board.SeatCount; s++) RefreshDice(s);
        }

        void RefreshDice(int seat)
        {
            var c = cards[seat];
            bool live = seat == rollSeat;
            c.DiceButton.interactable = live;
            // while it is your turn to roll, the die shows the "tap me" face; otherwise the last number it rolled
            c.Dice.sprite = Kit.DiceFaces[live ? 0 : Mathf.Clamp(shownDice[seat], 0, 6)];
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
                var cell = Kit.Box(emotePicker, "Emote" + i, new Color(1f, 1f, 1f, 0.12f), raycast: true);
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

        /// <summary>Refreshes the cards: names, whose turn, tokens home, finishing rank.</summary>
        public void UpdatePlayers(LudoGame game)
        {
            var setup = Context.Save.MatchSetup;
            string you = Context.Save.Profile.Name;
            for (int s = 0; s < Board.SeatCount; s++)
            {
                var c = cards[s];
                bool on = game.IsSeatActive(s);
                c.Root.gameObject.SetActive(on);
                if (!on) continue;

                int rank = game.GetRank(s);
                c.Name.text = PlayerNames.For(setup, s, you);
                c.Sub.text = rank > 0 ? Ordinal.Of(rank) + " place" : PlayerNames.Subtitle(setup, s);
                for (int t = 0; t < Board.TokensPerSeat; t++)
                    c.Pips[t].color = game.GetProgress(s, t) == Board.Home ? Color.white : new Color(1f, 1f, 1f, 0.28f);
                c.Active = game.Phase != GamePhase.GameOver && s == game.CurrentSeat && rank == 0;
                c.Glow.gameObject.SetActive(c.Active);
            }
        }

        public void ShowResults(LudoGame game)
        {
            var setup = Context.Save.MatchSetup;
            string you = Context.Save.Profile.Name;
            for (int i = 0; i < Board.SeatCount; i++)
            {
                bool has = i < game.FinishOrder.Count;
                resultRows[i].gameObject.SetActive(has);
                resultIcons[i].gameObject.SetActive(has);
                if (!has) continue;
                int seat = game.FinishOrder[i];
                resultIcons[i].sprite = Kit.Shapes[seat];
                resultIcons[i].color = GameStyle.SeatColors[seat];
                resultRows[i].text = $"{Ordinal.Of(i + 1)}     {PlayerNames.For(setup, seat, you)}   ({game.TokensHome(seat)}/4 home)";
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
            {
                float pulse = MotionSettings.Reduce ? 1f : 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
                foreach (var c in cards)
                {
                    if (!c.Active) continue;
                    var g = UiTheme.Accent;
                    g.a = pulse;
                    c.Glow.color = g;
                }
                if (rollSeat >= 0 && !MotionSettings.Reduce)
                    cards[rollSeat].DiceButton.transform.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(Time.unscaledTime * 7f));
                for (int s = 0; s < cards.Length; s++) if (s != rollSeat) cards[s].DiceButton.transform.localScale = Vector3.one;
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
