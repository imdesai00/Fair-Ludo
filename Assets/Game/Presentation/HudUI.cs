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
        public Action<int> ThemeChanged;
        public Action<int, int, int> StartPressed; // players, mode (0 = vs bots, 1 = pass&play), bot level

        Font font;
        RectTransform safe;
        Text status, dice, diceStatsText, resultsText, modeLabel, playersLabel, levelLabel, themeLabel;
        GameObject rollButton, skipOverlay, menuPanel, dicePanel, resultsPanel, resumeButton;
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

            // Panels must be above the skip layer so they stay clickable.
            menuPanel.transform.SetAsLastSibling();
            dicePanel.transform.SetAsLastSibling();
            resultsPanel.transform.SetAsLastSibling();
        }

        void BuildMenu()
        {
            menuPanel = Panel("MenuPanel", new Color(0.08f, 0.09f, 0.12f, 0.97f));
            var title = NewText("Title", menuPanel.transform, "[YOUR NAME]\nprovably fair Ludo", 64, TextAnchor.MiddleCenter);
            Anchor(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -420), new Vector2(0, -120));

            float y = -480;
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
            resultsPanel = Panel("ResultsPanel", new Color(0.08f, 0.09f, 0.12f, 0.97f));
            resultsText = NewText("Text", resultsPanel.transform, "", 56, TextAnchor.MiddleCenter);
            Anchor(resultsText.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(40, 400), new Vector2(-40, -200));
            var again = NewButton("Menu", resultsPanel.transform, "Main menu", new Color(0.8f, 0.4f, 0.05f), () => MenuPressed?.Invoke(), out _);
            Anchor(again, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-300, 120), new Vector2(300, 300));
            resultsPanel.SetActive(false);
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
            Anchor(rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-400, y - 150), new Vector2(400, y));
            y -= 175;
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
