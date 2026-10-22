using System;
using UnityEngine;
using UnityEngine.EventSystems;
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
    /// Throwaway greybox UI built entirely in code (uGUI, legacy Text). Replaced by TextMeshPro + designed
    /// screens in step 7; nothing here is meant to survive.
    /// </summary>
    public sealed class HudUI : MonoBehaviour
    {
        public Action RollPressed, SkipPressed, ResumePressed, MenuPressed, DiceStatsPressed, ClosePanelPressed;
        public Action RematchPressed, SettingsPressed;
        public Action<int> ThemeChanged, EmotePicked;
        public Action<float> MusicChanged, SfxChanged;
        public Action<bool> HapticsChanged, ReduceMotionChanged;
        public Action<int, int, int> StartPressed; // players, mode (0 = vs bots, 1 = pass&play), bot level

        Font font;
        RectTransform safe;
        Text status, dice, diceStatsText, resultsText, modeLabel, playersLabel, levelLabel, themeLabel;
        GameObject rollButton, skipOverlay, menuPanel, dicePanel, resultsPanel, resumeButton, emoteButton, emotePicker, settingsPanel;
        Text popup, settingsText;
        float popupTime, popupLength;
        float musicVol, sfxVol;
        bool haptics, reduce;
        Sprite[] emoteIcons;
        Text rollLabel;

        int players = 4, mode, level = 1, theme;
        static readonly string[] ThemeNames = { "Classic Wood", "Neon Night", "Garden" };
        static readonly string[] Modes = { "Vs Bots", "Pass & Play" };
        static readonly string[] Levels = { "Easy", "Medium", "Hard" };

        public static HudUI Create()
        {
            var go = new GameObject("HudUI");
            var ui = go.AddComponent<HudUI>();
            ui.Build();
            return ui;
        }

        // ------------------------------------------------------------------ public API

        public void SetStatus(string s) => status.text = s;

        public void SetTheme(int index) { theme = index; RefreshMenuLabels(); }

        public void SetDice(int value) => dice.text = value <= 0 ? "" : value.ToString();

        public void ShowRoll(bool visible, int seat = 0)
        {
            rollButton.SetActive(visible);
            if (visible)
            {
                rollLabel.text = "ROLL\n" + GameStyle.SeatNames[seat];
                rollButton.GetComponent<Image>().color = GameStyle.SeatColors[seat];
            }
        }

        public void SetSkipOverlay(bool on) => skipOverlay.SetActive(on);

        public void ShowMenu(bool visible, bool canResume)
        {
            menuPanel.SetActive(visible);
            resumeButton.SetActive(canResume);
        }

        public void ShowDiceStats(string text)
        {
            diceStatsText.text = text;
            dicePanel.SetActive(true);
        }

        public void ShowResults(string text)
        {
            resultsText.text = text;
            resultsPanel.SetActive(true);
        }

        public void HideOverlays()
        {
            dicePanel.SetActive(false);
            resultsPanel.SetActive(false);
            settingsPanel.SetActive(false);
            emotePicker.SetActive(false);
            popup.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ construction

        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvasGo = new GameObject("Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            safe = NewRect("Safe", canvasGo.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // HUD
            status = NewText("Status", safe, "", 46, TextAnchor.UpperCenter);
            Anchor(status.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -330), new Vector2(0, -20));
            status.horizontalOverflow = HorizontalWrapMode.Wrap;

            dice = NewText("Dice", safe, "", 150, TextAnchor.MiddleCenter);
            Anchor(dice.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, 250), new Vector2(150, 430));

            var roll = NewButton("RollButton", safe, "ROLL", new Color(0.3f, 0.3f, 0.3f), () => RollPressed?.Invoke(), out rollLabel);
            Anchor(roll, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-300, 60), new Vector2(300, 240));
            rollButton = roll.gameObject;
            rollButton.SetActive(false);

            var stats = NewButton("StatsButton", safe, "Dice\nstats", new Color(0.25f, 0.25f, 0.3f), () => DiceStatsPressed?.Invoke(), out _);
            Anchor(stats, new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 60), new Vector2(240, 190));
            var menu = NewButton("MenuButton", safe, "Menu", new Color(0.25f, 0.25f, 0.3f), () => MenuPressed?.Invoke(), out _);
            Anchor(menu, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-240, 60), new Vector2(-20, 190));

            BuildMenu();
            BuildDicePanel();
            BuildResults();
            BuildSettings();
            BuildEmoteUi();
            BuildPopup();

            // Tap-to-skip layer, above the HUD and below the panels' own buttons.
            var skip = NewRect("SkipOverlay", safe);
            Stretch(skip);
            var img = skip.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0.001f); // must be non-zero alpha to catch raycasts
            var btn = skip.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => SkipPressed?.Invoke());
            skipOverlay = skip.gameObject;
            skipOverlay.SetActive(false);

            // Emote controls stay usable during animations (they sit above the skip layer); panels sit above those.
            emoteButton.transform.SetAsLastSibling();
            emotePicker.transform.SetAsLastSibling();
            menuPanel.transform.SetAsLastSibling();
            dicePanel.transform.SetAsLastSibling();
            settingsPanel.transform.SetAsLastSibling();
            resultsPanel.transform.SetAsLastSibling();
            popup.transform.SetAsLastSibling();
        }

        void BuildMenu()
        {
            menuPanel = Panel("MenuPanel", new Color(0.08f, 0.09f, 0.12f, 0.97f));
            var title = NewText("Title", menuPanel.transform, "[YOUR NAME]\nprovably fair Ludo", 64, TextAnchor.MiddleCenter);
            Anchor(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -420), new Vector2(0, -120));

            float y = -440;
            var resume = NewButton("Resume", menuPanel.transform, "Resume match", new Color(0.1f, 0.5f, 0.3f), () => ResumePressed?.Invoke(), out _);
            Row(resume, ref y); resumeButton = resume.gameObject;

            var modeBtn = NewButton("Mode", menuPanel.transform, "", new Color(0.25f, 0.25f, 0.35f), () => { mode = 1 - mode; RefreshMenuLabels(); }, out modeLabel);
            Row(modeBtn, ref y);
            var playersBtn = NewButton("Players", menuPanel.transform, "", new Color(0.25f, 0.25f, 0.35f), () => { players = players == 4 ? 2 : players + 1; RefreshMenuLabels(); }, out playersLabel);
            Row(playersBtn, ref y);
            var levelBtn = NewButton("Level", menuPanel.transform, "", new Color(0.25f, 0.25f, 0.35f), () => { level = (level + 1) % 3; RefreshMenuLabels(); }, out levelLabel);
            Row(levelBtn, ref y);

            var themeBtn = NewButton("Theme", menuPanel.transform, "", new Color(0.25f, 0.25f, 0.35f), () => { theme = (theme + 1) % ThemeNames.Length; RefreshMenuLabels(); ThemeChanged?.Invoke(theme); }, out themeLabel);
            Row(themeBtn, ref y);

            var start = NewButton("Start", menuPanel.transform, "START NEW MATCH", new Color(0.8f, 0.4f, 0.05f), () => StartPressed?.Invoke(players, mode, level), out _);
            Row(start, ref y);
            var stats = NewButton("MenuStats", menuPanel.transform, "Dice fairness", new Color(0.25f, 0.25f, 0.35f), () => DiceStatsPressed?.Invoke(), out _);
            Row(stats, ref y);
            var settingsBtn = NewButton("MenuSettings", menuPanel.transform, "Settings", new Color(0.25f, 0.25f, 0.35f), () => SettingsPressed?.Invoke(), out _);
            Row(settingsBtn, ref y);

            RefreshMenuLabels();
        }

        void RefreshMenuLabels()
        {
            modeLabel.text = "Mode: " + Modes[mode] + (mode == 0 ? "  (you = Red Circle)" : "  (humans share the phone)");
            playersLabel.text = "Players: " + players;
            levelLabel.text = "Bot level: " + Levels[level];
            themeLabel.text = "Board: " + ThemeNames[theme];
            levelLabel.transform.parent.gameObject.SetActive(mode == 0);
        }

        void BuildDicePanel()
        {
            dicePanel = Panel("DicePanel", new Color(0.08f, 0.09f, 0.12f, 0.98f));
            diceStatsText = NewText("Text", dicePanel.transform, "", 38, TextAnchor.UpperLeft);
            diceStatsText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Anchor(diceStatsText.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(40, 220), new Vector2(-40, -80));
            var close = NewButton("Close", dicePanel.transform, "Close", new Color(0.25f, 0.25f, 0.35f), () => ClosePanelPressed?.Invoke(), out _);
            Anchor(close, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-250, 60), new Vector2(250, 190));
            dicePanel.SetActive(false);
        }

        void BuildResults()
        {
            // No full-screen backdrop: the podium scene must stay visible above the card.
            var root = NewRect("ResultsPanel", safe);
            Stretch(root);
            resultsPanel = root.gameObject;

            var card = NewRect("Card", root);
            var cardImg = card.gameObject.AddComponent<Image>();
            cardImg.color = new Color(0.08f, 0.09f, 0.12f, 0.88f);
            Anchor(card, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 760));

            resultsText = NewText("Text", card, "", 50, TextAnchor.UpperCenter);
            Anchor(resultsText.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(40, 330), new Vector2(-40, -30));

            var rematch = NewButton("Rematch", card, "Rematch", new Color(0.1f, 0.5f, 0.3f), () => RematchPressed?.Invoke(), out _);
            Anchor(rematch, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(40, 90), new Vector2(-15, 280));
            var menu = NewButton("Menu", card, "Main menu", new Color(0.8f, 0.4f, 0.05f), () => MenuPressed?.Invoke(), out _);
            Anchor(menu, new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(15, 90), new Vector2(-40, 280));
            resultsPanel.SetActive(false);
        }

        // ------------------------------------------------------------------ emotes, popups, settings

        public void SetEmoteIcons(Sprite[] icons)
        {
            emoteIcons = icons;
            var grid = emotePicker.transform;
            for (int i = 0; i < icons.Length; i++)
            {
                int index = i;
                var rt = NewRect("Emote" + i, grid);
                var bg = rt.gameObject.AddComponent<Image>();
                bg.color = new Color(1f, 1f, 1f, 0.12f);
                var btn = rt.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.onClick.AddListener(() => { emotePicker.SetActive(false); EmotePicked?.Invoke(index); });
                int col = i % 5, row = i / 5;
                Anchor(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20 + col * 200, -20 - (row + 1) * 200), new Vector2(20 + col * 200 + 180, -20 - row * 200 - 20));

                var iconRt = NewRect("Icon", rt);
                var icon = iconRt.gameObject.AddComponent<Image>();
                icon.sprite = icons[i];
                icon.raycastTarget = false;
                Anchor(iconRt, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
            }
        }

        public void ShowEmoteButton(bool visible)
        {
            emoteButton.SetActive(visible);
            if (!visible) emotePicker.SetActive(false);
        }

        void BuildEmoteUi()
        {
            var btn = NewButton("EmoteButton", safe, "Emote", new Color(0.55f, 0.35f, 0.7f), () => emotePicker.SetActive(!emotePicker.activeSelf), out _);
            Anchor(btn, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-240, 205), new Vector2(-20, 335));
            emoteButton = btn.gameObject;
            emoteButton.SetActive(false);

            var picker = NewRect("EmotePicker", safe);
            var bg = picker.gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.09f, 0.12f, 0.94f);
            Anchor(picker, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-510, 350), new Vector2(510, 790));
            emotePicker = picker.gameObject;
            emotePicker.SetActive(false);
        }

        void BuildPopup()
        {
            popup = NewText("Popup", safe, "", 150, TextAnchor.MiddleCenter);
            Anchor(popup.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -150), new Vector2(0, 150));
            popup.fontStyle = FontStyle.Bold;
            popup.gameObject.SetActive(false);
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

        void Update()
        {
            if (!popup.gameObject.activeSelf) return;
            popupTime += Time.unscaledDeltaTime;
            float k = popupTime / popupLength;
            if (k >= 1f) { popup.gameObject.SetActive(false); return; }

            float pop = MotionSettings.Reduce ? 1f : (k < 0.15f ? Mathf.Lerp(0.2f, 1.25f, k / 0.15f) : k < 0.3f ? Mathf.Lerp(1.25f, 1f, (k - 0.15f) / 0.15f) : 1f);
            popup.rectTransform.localScale = Vector3.one * pop;
            var c = popup.color;
            c.a = k > 0.75f ? (1f - k) / 0.25f : 1f;
            popup.color = c;
        }

        public void SetSettings(float music, float sfx, bool hapticsOn, bool reduceMotion)
        {
            musicVol = music; sfxVol = sfx; haptics = hapticsOn; reduce = reduceMotion;
            RefreshSettings();
        }

        public void ShowSettings(bool visible) => settingsPanel.SetActive(visible);

        void BuildSettings()
        {
            settingsPanel = Panel("SettingsPanel", new Color(0.08f, 0.09f, 0.12f, 0.98f));
            var title = NewText("Title", settingsPanel.transform, "Settings", 64, TextAnchor.MiddleCenter);
            Anchor(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -260), new Vector2(0, -120));

            settingsText = NewText("Values", settingsPanel.transform, "", 46, TextAnchor.MiddleLeft);
            Anchor(settingsText.rectTransform, new Vector2(0, 1), new Vector2(0.62f, 1), new Vector2(50, -1000), new Vector2(0, -320));

            float y = -330;
            SettingsRow(ref y, "Music -", () => { musicVol = Mathf.Max(0f, Mathf.Round((musicVol - 0.1f) * 10f) / 10f); MusicChanged?.Invoke(musicVol); RefreshSettings(); },
                               "Music +", () => { musicVol = Mathf.Min(1f, Mathf.Round((musicVol + 0.1f) * 10f) / 10f); MusicChanged?.Invoke(musicVol); RefreshSettings(); });
            SettingsRow(ref y, "Sound -", () => { sfxVol = Mathf.Max(0f, Mathf.Round((sfxVol - 0.1f) * 10f) / 10f); SfxChanged?.Invoke(sfxVol); RefreshSettings(); },
                               "Sound +", () => { sfxVol = Mathf.Min(1f, Mathf.Round((sfxVol + 0.1f) * 10f) / 10f); SfxChanged?.Invoke(sfxVol); RefreshSettings(); });
            SettingsRow(ref y, "Haptics", () => { haptics = !haptics; HapticsChanged?.Invoke(haptics); RefreshSettings(); },
                               "Reduce motion", () => { reduce = !reduce; ReduceMotionChanged?.Invoke(reduce); RefreshSettings(); });

            var close = NewButton("Close", settingsPanel.transform, "Close", new Color(0.8f, 0.4f, 0.05f), () => ShowSettings(false), out _);
            Anchor(close, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-250, 60), new Vector2(250, 190));
            settingsPanel.SetActive(false);
        }

        void SettingsRow(ref float y, string leftLabel, Action left, string rightLabel, Action right)
        {
            var l = NewButton("L", settingsPanel.transform, leftLabel, new Color(0.25f, 0.25f, 0.35f), left, out _);
            Anchor(l, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-450, y - 130), new Vector2(-10, y));
            var r = NewButton("R", settingsPanel.transform, rightLabel, new Color(0.25f, 0.25f, 0.35f), right, out _);
            Anchor(r, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(10, y - 130), new Vector2(450, y));
            y -= 160;
        }

        void RefreshSettings()
        {
            settingsText.text = "";
            // shown as a footer line so the buttons keep their fixed positions
            settingsText.rectTransform.anchorMin = new Vector2(0, 0);
            settingsText.rectTransform.anchorMax = new Vector2(1, 0);
            settingsText.rectTransform.offsetMin = new Vector2(50, 230);
            settingsText.rectTransform.offsetMax = new Vector2(-50, 640);
            settingsText.alignment = TextAnchor.UpperLeft;
            settingsText.text = $"Music volume: {Mathf.RoundToInt(musicVol * 100)}%\nSound volume: {Mathf.RoundToInt(sfxVol * 100)}%\nHaptics: {(haptics ? "ON" : "OFF")}\nReduce motion: {(reduce ? "ON" : "OFF")}";
        }

        // ------------------------------------------------------------------ tiny uGUI kit

        GameObject Panel(string name, Color color)
        {
            var rt = NewRect(name, safe);
            Stretch(rt);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return rt.gameObject;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        }

        static void Row(RectTransform rt, ref float y)
        {
            Anchor(rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-400, y - 130), new Vector2(400, y));
            y -= 148;
        }

        Text NewText(string name, Transform parent, string text, int size, TextAnchor anchor)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = Color.white;
            t.raycastTarget = false;
            return t;
        }

        RectTransform NewButton(string name, Transform parent, string label, Color color, Action onClick, out Text labelText)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick());

            labelText = NewText("Label", rt, label, 42, TextAnchor.MiddleCenter);
            Stretch(labelText.rectTransform);
            return rt;
        }
    }
}
