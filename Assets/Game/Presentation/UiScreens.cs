using System;
using System.Collections.Generic;
using Ludo.Logic;
using Ludo.Logic.Data;
using Ludo.Logic.Geometry;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo.Presentation
{
    public enum ScreenId { MainMenu, Setup, Settings, Stats, Fairness, Pause, Report, Profile, History }

    public enum SettingKind { Music, Sfx, Haptics, ReduceMotion, Theme, Rules, Graphics, PerfOverlay, CameraFocus, Profile }

    /// <summary>What the screens read and edit. The app persists it and applies the side effects.</summary>
    public sealed class UiContext
    {
        public SaveData Save;
        public DiceStats Dice;
    }

    public abstract class UiScreen
    {
        public RectTransform Root;
        protected HudUI Hud;
        protected UiKit Kit;
        protected UiContext Ctx;

        public void Build(HudUI hud, Transform parent)
        {
            Hud = hud; Kit = hud.Kit; Ctx = hud.Context;
            Root = BuildRoot(parent);
            Root.gameObject.SetActive(false);
        }

        protected abstract RectTransform BuildRoot(Transform parent);
        public virtual void OnShow() { }
    }

    // ====================================================================== main menu

    public sealed class MainMenuScreen : UiScreen
    {
        Button resume, profileButton;
        Image avatar;
        Text profileName;
        readonly List<(RectTransform rt, float height, float gap, Func<bool> visible)> items = new List<(RectTransform, float, float, Func<bool>)>();
        public bool CanResume;

        protected override RectTransform BuildRoot(Transform parent)
        {
            var root = Kit.Rect("MainMenu", parent);
            Flow.StretchTo(root);
            Kit.GradientBackground(root);

            // profile pill, top-left: avatar + name; tap to edit
            profileButton = Kit.Button(root, "", UiTheme.Panel, () => Hud.Open(ScreenId.Profile), 34);
            var prt = profileButton.GetComponent<RectTransform>();
            prt.anchorMin = prt.anchorMax = new Vector2(0f, 1f);
            prt.pivot = new Vector2(0f, 1f);
            prt.offsetMin = new Vector2(30f, -170f); prt.offsetMax = new Vector2(560f, -40f);
            profileButton.GetComponentInChildren<Text>().gameObject.SetActive(false);
            var av = Kit.Rect("Avatar", prt);
            av.anchorMin = av.anchorMax = new Vector2(0f, 0.5f); av.pivot = new Vector2(0f, 0.5f);
            av.sizeDelta = new Vector2(96f, 96f); av.anchoredPosition = new Vector2(18f, 0f);
            var disc = av.gameObject.AddComponent<Image>(); disc.sprite = Kit.Disc; disc.color = Color.white; disc.raycastTarget = false;
            avatar = Kit.Icon(av, 0, 64f);
            avatar.rectTransform.anchorMin = avatar.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            avatar.rectTransform.anchoredPosition = Vector2.zero;
            profileName = Kit.Label(prt, "", 40, UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            profileName.rectTransform.offsetMin = new Vector2(130f, 0f); profileName.rectTransform.offsetMax = new Vector2(-70f, 0f);
            var edit = Kit.Label(prt, "edit", 28, UiTheme.TextDim, TextAnchor.MiddleRight);
            edit.rectTransform.offsetMin = new Vector2(0f, 0f); edit.rectTransform.offsetMax = new Vector2(-24f, 0f);

            // logo: the four seat shapes in their colours, then the title
            var logo = Kit.Rect("Logo", root);
            for (int s = 0; s < Board.SeatCount; s++)
            {
                var part = Flow.Part(logo, s, Board.SeatCount, 10f);
                var icon = Kit.Icon(part, s, 110f);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                icon.rectTransform.anchoredPosition = Vector2.zero;
                var sh = icon.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.35f); sh.effectDistance = new Vector2(0f, -7f);
            }
            Item(root, logo, 130, 10, () => true);
            Item(root, Kit.Label(root, GameInfo.Title.ToUpperInvariant(), 118, UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform, 150, 0, () => true);
            Item(root, Kit.Label(root, GameInfo.Tagline, 40, UiTheme.TextDim).rectTransform, 56, 14, () => true);
            Item(root, Kit.Label(root, "Offline. No ads. No accounts.", 28, UiTheme.TextDim).rectTransform, 44, 50, () => true);

            Item(root, Kit.Label(root, "Graphics fallback active: toon shader failed to compile (see Console).", 28, UiTheme.Bad).rectTransform, 50, 10, () => ToonMaterials.UsingFallback);

            resume = Kit.Button(root, "Resume match", UiTheme.Blue, () => Hud.RequestResume(), 56);
            Item(root, resume.GetComponent<RectTransform>(), 160, 30, () => CanResume);
            Item(root, Kit.Button(root, "Play vs Bots", UiTheme.Good, () => Hud.OpenSetup(SetupMode.VsBots), 62).GetComponent<RectTransform>(), 190, 30, () => true);
            Item(root, Kit.Button(root, "Pass & Play", UiTheme.Orange, () => Hud.OpenSetup(SetupMode.PassAndPlay), 62).GetComponent<RectTransform>(), 190, 46, () => true);

            var row = Kit.Rect("Row", root);
            Kit.Button(Flow.Part(row, 0, 3), "Stats", UiTheme.PanelHi, () => Hud.Open(ScreenId.Stats), 38).GetComponent<RectTransform>().StretchFill();
            Kit.Button(Flow.Part(row, 1, 3), "History", UiTheme.PanelHi, () => Hud.Open(ScreenId.History), 38).GetComponent<RectTransform>().StretchFill();
            Kit.Button(Flow.Part(row, 2, 3), "Fair dice", UiTheme.PanelHi, () => Hud.Open(ScreenId.Fairness), 38).GetComponent<RectTransform>().StretchFill();
            Item(root, row, 130, 28, () => true);
            Item(root, Kit.Button(root, "Settings", UiTheme.PanelHi, () => Hud.Open(ScreenId.Settings), 42).GetComponent<RectTransform>(), 120, 0, () => true);
            return root;
        }

        void Item(RectTransform root, RectTransform rt, float h, float gap, Func<bool> visible) => items.Add((rt, h, gap, visible));

        public override void OnShow()
        {
            var profile = Ctx.Save.Profile;
            profileName.text = profile.Name;
            avatar.sprite = Kit.Shapes[profile.Avatar];
            avatar.color = GameStyle.SeatColors[profile.Avatar];

            var flow = new Flow(Root, -190f, 60f);
            foreach (var it in items)
            {
                bool show = it.visible();
                it.rt.gameObject.SetActive(show);
                if (show) flow.Add(it.rt, it.height, it.gap);
            }
        }
    }

    // ====================================================================== profile (local, no account)

    public sealed class ProfileScreen : UiScreen
    {
        Text nameLabel, hint;
        Image avatarIcon;

        protected override RectTransform BuildRoot(Transform parent)
        {
            var root = Kit.ScreenRoot(parent, "Profile", "Your profile", () => Hud.Back(), out Flow flow);
            flow.Skip(30);

            var stage = Kit.Rect("Stage", root);
            flow.Add(stage, 300, 30);
            var disc = Kit.Rect("Disc", stage);
            disc.anchorMin = disc.anchorMax = new Vector2(0.5f, 0.5f);
            disc.sizeDelta = new Vector2(270f, 270f);
            var d = disc.gameObject.AddComponent<Image>(); d.sprite = Kit.Disc; d.color = Color.white; d.raycastTarget = false;
            var ds = disc.gameObject.AddComponent<Shadow>(); ds.effectColor = new Color(0, 0, 0, 0.35f); ds.effectDistance = new Vector2(0f, -10f);
            avatarIcon = Kit.Icon(disc, 0, 180f);
            avatarIcon.rectTransform.anchorMin = avatarIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            avatarIcon.rectTransform.anchoredPosition = Vector2.zero;

            Stepper(root, flow, "Avatar", out _, d1 => { Ctx.Save.Profile.StepAvatar(d1); Changed(); });
            Stepper(root, flow, "Name", out nameLabel, d1 => { Ctx.Save.Profile.StepName(d1); Changed(); });

            hint = Kit.Label(root, "Your name and avatar are saved only on this phone. There are no accounts and no servers.", 30, UiTheme.TextDim);
            flow.Add(hint.rectTransform, 100, 30);
            flow.Add(Kit.Button(root, "Done", UiTheme.Good, () => Hud.Back(), 52).GetComponent<RectTransform>(), 150, 0);
            return root;
        }

        void Stepper(RectTransform root, Flow flow, string caption, out Text value, Action<int> step)
        {
            var card = Kit.Box(root, caption + "Card", UiTheme.Panel).rectTransform;
            flow.Add(card, 170, 24);
            var cap = Kit.Label(card, caption, 28, UiTheme.TextDim, TextAnchor.UpperCenter);
            cap.rectTransform.offsetMin = new Vector2(0f, 0f); cap.rectTransform.offsetMax = new Vector2(0f, -10f);

            var left = Kit.Button(card, "<", UiTheme.PanelHi, () => step(-1), 60);
            var lr = left.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0f, 0f); lr.anchorMax = new Vector2(0.22f, 0.78f); lr.offsetMin = new Vector2(16f, 14f); lr.offsetMax = new Vector2(0f, 0f);
            var right = Kit.Button(card, ">", UiTheme.PanelHi, () => step(1), 60);
            var rr = right.GetComponent<RectTransform>();
            rr.anchorMin = new Vector2(0.78f, 0f); rr.anchorMax = new Vector2(1f, 0.78f); rr.offsetMin = new Vector2(0f, 14f); rr.offsetMax = new Vector2(-16f, 0f);

            value = Kit.Label(card, "", 56, UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            value.rectTransform.anchorMin = new Vector2(0.22f, 0f); value.rectTransform.anchorMax = new Vector2(0.78f, 0.78f);
            value.rectTransform.offsetMin = value.rectTransform.offsetMax = Vector2.zero;
        }

        void Changed()
        {
            Ctx.Save.Profile.Normalize();
            Hud.Changed(SettingKind.Profile);
            Refresh();
        }

        void Refresh()
        {
            var p = Ctx.Save.Profile;
            nameLabel.text = p.Name;
            avatarIcon.sprite = Kit.Shapes[p.Avatar];
            avatarIcon.color = GameStyle.SeatColors[p.Avatar];
        }

        public override void OnShow() => Refresh();
    }

    // ====================================================================== match history (local)

    public sealed class HistoryScreen : UiScreen
    {
        const int Rows = 8;
        readonly Image[] icons = new Image[Rows];
        readonly Text[] titles = new Text[Rows], details = new Text[Rows];
        readonly RectTransform[] rows = new RectTransform[Rows];
        Text empty;

        protected override RectTransform BuildRoot(Transform parent)
        {
            var root = Kit.ScreenRoot(parent, "History", "Match history", () => Hud.Back(), out Flow flow);
            empty = Kit.Label(root, "No matches yet.\nFinish a game and it will show up here.", 40, UiTheme.TextDim);
            flow.Add(empty.rectTransform, 220, 10);

            for (int i = 0; i < Rows; i++)
            {
                var card = Kit.Box(root, "Row" + i, UiTheme.Panel).rectTransform;
                flow.Add(card, 150, 16);
                rows[i] = card;

                var icon = Kit.Icon(card, 0, 84f);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.pivot = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(26f, 0f);
                icons[i] = icon;

                var t = Kit.Label(card, "", 38, UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                t.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                t.rectTransform.offsetMin = new Vector2(140f, 0f); t.rectTransform.offsetMax = new Vector2(-20f, -8f);
                titles[i] = t;
                var d = Kit.Label(card, "", 28, UiTheme.TextDim, TextAnchor.UpperLeft);
                d.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                d.rectTransform.offsetMin = new Vector2(140f, 8f); d.rectTransform.offsetMax = new Vector2(-20f, 0f);
                details[i] = d;
            }
            return root;
        }

        public override void OnShow()
        {
            var entries = Ctx.Save.History.Entries;
            long now = DateTime.UtcNow.Ticks;
            empty.gameObject.SetActive(entries.Count == 0);
            for (int i = 0; i < Rows; i++)
            {
                bool has = i < entries.Count;
                rows[i].gameObject.SetActive(has);
                if (!has) continue;
                var r = entries[i];
                int winner = Mathf.Max(0, r.WinnerSeat);
                icons[i].sprite = Kit.Shapes[winner];
                icons[i].color = GameStyle.SeatColors[winner];
                titles[i].text = MatchHistory.ModeName(r);
                details[i].text = MatchHistory.Detail(r, Ctx.Save.Profile.Name, now);
            }
        }
    }

    // ====================================================================== match setup

    public sealed class SetupScreen : UiScreen
    {
        Text title, problem, rulesLine;
        Button start;
        readonly Button[] seatButtons = new Button[Board.SeatCount];

        MatchSetup Setup => Ctx.Save.Setup;

        protected override RectTransform BuildRoot(Transform parent)
        {
            var root = Kit.ScreenRoot(parent, "Setup", "Match setup", () => Hud.Back(), out Flow flow);
            title = root.Find("TitleBar/Title").GetComponent<Text>();

            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                int s = seat;
                var card = Kit.Box(root, "Seat" + seat, UiTheme.Panel).rectTransform;
                flow.Add(card, 190, 22);

                var icon = Kit.Icon(card, seat, 84f);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.pivot = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(34f, 0f);

                var name = Kit.Label(card, GameStyle.SeatNames[seat], 40, UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                name.rectTransform.anchorMin = new Vector2(0f, 0f); name.rectTransform.anchorMax = new Vector2(0.52f, 1f);
                name.rectTransform.offsetMin = new Vector2(150f, 0f); name.rectTransform.offsetMax = Vector2.zero;

                var b = Kit.Button(card, "", UiTheme.PanelHi, () => { Setup.Cycle(s); Refresh(); }, 40);
                var brt = b.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.52f, 0.12f); brt.anchorMax = new Vector2(0.97f, 0.88f);
                brt.offsetMin = brt.offsetMax = Vector2.zero;
                seatButtons[seat] = b;
            }

            problem = Kit.Label(root, "", 38, UiTheme.Bad);
            flow.Add(problem.rectTransform, 80, 6);
            rulesLine = Kit.Label(root, "", 34, UiTheme.TextDim);
            flow.Add(rulesLine.rectTransform, 60, 20);

            start = Kit.Button(root, "START MATCH", UiTheme.Accent, () => Hud.RequestStart(Setup.Clone()), 56, UiTheme.AccentDark);
            flow.Add(start.GetComponent<RectTransform>(), 170, 0);
            return root;
        }

        public override void OnShow() => Refresh();

        void Refresh()
        {
            title.text = Setup.ModeValue == SetupMode.VsBots ? "Play vs Bots" : "Pass & Play";
            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                var b = seatButtons[seat];
                UiKit.SetText(b, Setup.Describe(seat));
                b.interactable = !Setup.IsLocked(seat);
                var role = Setup.RoleOf(seat);
                b.GetComponent<Image>().color = role == SeatRole.Empty ? UiTheme.PanelHi : role == SeatRole.Human ? new Color32(60, 110, 200, 255) : new Color32(120, 80, 170, 255);
            }

            bool ok = Setup.IsValid(out string reason);
            problem.text = ok ? "" : reason;
            start.interactable = ok;
            start.GetComponent<Image>().color = ok ? UiTheme.Accent : UiTheme.PanelHi;

            int changed = Ctx.Save.Rules.CountChangedFromClassic();
            rulesLine.text = changed == 0 ? "Classic rules (change in Settings)" : $"Custom rules: {changed} changed (Settings)";
        }
    }

    // ====================================================================== settings

    public sealed class SettingsScreen : UiScreen
    {
        readonly RectTransform[] pages = new RectTransform[4];
        SegmentedView tabs;
        Text musicLabel, sfxLabel;
        Slider musicSlider, sfxSlider;
        SwitchView haptics, reduce;
        readonly List<SwitchView> ruleSwitches = new List<SwitchView>();
        readonly List<Button> themeButtons = new List<Button>();

        protected override RectTransform BuildRoot(Transform parent)
        {
            var root = Kit.ScreenRoot(parent, "Settings", "Settings", () => Hud.Back(), out Flow top);

            var tabRow = Kit.Rect("Tabs", root);
            top.Add(tabRow, 100, 20);
            tabs = new SegmentedView(Kit, tabRow, new[] { "Sound", "Rules", "Board", "Advanced" }, 0, ShowPage);

            for (int i = 0; i < pages.Length; i++)
            {
                pages[i] = Kit.Rect("Page" + i, root);
                pages[i].anchorMin = Vector2.zero; pages[i].anchorMax = Vector2.one;
                pages[i].offsetMin = Vector2.zero; pages[i].offsetMax = new Vector2(0f, top.Y);
            }
            BuildSound(pages[0]);
            BuildRules(pages[1]);
            BuildBoardPage(pages[2]);
            BuildAdvanced(pages[3]);
            return root;
        }

        // A labelled card: title (+ optional subtitle) on the left, a free area on the right.
        RectTransform Card(Transform page, Flow flow, string title, string subtitle, float height, out RectTransform right, float rightWidth)
        {
            var card = Kit.Box(page, "Card", UiTheme.Panel).rectTransform;
            flow.Add(card, height, 16);

            var t = Kit.Label(card, title, 40, UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.rectTransform.anchorMin = new Vector2(0f, string.IsNullOrEmpty(subtitle) ? 0f : 0.42f);
            t.rectTransform.anchorMax = new Vector2(1f, 1f);
            t.rectTransform.offsetMin = new Vector2(30f, 0f);
            t.rectTransform.offsetMax = new Vector2(-(rightWidth + 50f), -6f);

            if (!string.IsNullOrEmpty(subtitle))
            {
                var s = Kit.Label(card, subtitle, 28, UiTheme.TextDim, TextAnchor.UpperLeft);
                s.rectTransform.anchorMin = new Vector2(0f, 0f); s.rectTransform.anchorMax = new Vector2(1f, 0.46f);
                s.rectTransform.offsetMin = new Vector2(30f, 6f);
                s.rectTransform.offsetMax = new Vector2(-(rightWidth + 50f), 0f);
            }

            right = Kit.Rect("Right", card);
            right.anchorMin = new Vector2(1f, 0.5f); right.anchorMax = new Vector2(1f, 0.5f);
            right.pivot = new Vector2(1f, 0.5f);
            right.sizeDelta = new Vector2(rightWidth, height - 30f);
            right.anchoredPosition = new Vector2(-30f, 0f);
            return card;
        }

        void BuildSound(RectTransform page)
        {
            var save = Ctx.Save;
            var flow = new Flow(page, -10f, 40f);

            Card(page, flow, "Music", "", 150, out var mr, 560);
            musicLabel = Kit.Label(mr, "", 34, UiTheme.TextDim, TextAnchor.UpperRight);
            musicLabel.rectTransform.anchorMin = new Vector2(0f, 0.65f); musicLabel.rectTransform.anchorMax = Vector2.one;
            musicLabel.rectTransform.offsetMin = musicLabel.rectTransform.offsetMax = Vector2.zero;
            musicSlider = Kit.MakeSlider(mr, save.MusicVolume, v => { save.MusicVolume = v; Hud.Changed(SettingKind.Music); Refresh(); });
            SliderBelowLabel(musicSlider);

            Card(page, flow, "Sound effects", "", 150, out var sr, 560);
            sfxLabel = Kit.Label(sr, "", 34, UiTheme.TextDim, TextAnchor.UpperRight);
            sfxLabel.rectTransform.anchorMin = new Vector2(0f, 0.65f); sfxLabel.rectTransform.anchorMax = Vector2.one;
            sfxLabel.rectTransform.offsetMin = sfxLabel.rectTransform.offsetMax = Vector2.zero;
            sfxSlider = Kit.MakeSlider(sr, save.SfxVolume, v => { save.SfxVolume = v; Hud.Changed(SettingKind.Sfx); Refresh(); });
            SliderBelowLabel(sfxSlider);

            Card(page, flow, "Vibration", "Haptics on roll, capture and win", 150, out var hr, 150);
            haptics = Kit.Switch(hr, save.Haptics, on => { save.Haptics = on; Hud.Changed(SettingKind.Haptics); });
            CenterRight(haptics.Button.GetComponent<RectTransform>());

            Card(page, flow, "Reduce motion", "No shake, slow-motion, particles or bobbing", 150, out var rr, 150);
            reduce = Kit.Switch(rr, save.ReduceMotion, on => { save.ReduceMotion = on; Hud.Changed(SettingKind.ReduceMotion); });
            CenterRight(reduce.Button.GetComponent<RectTransform>());
        }

        static void SliderBelowLabel(Slider s)
        {
            var rt = s.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0.65f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void CenterRight(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
        }

        void BuildRules(RectTransform page)
        {
            var rules = Ctx.Save.Rules;
            var flow = new Flow(page, -10f, 40f);

            void AddRule(string title, string sub, Func<bool> get, Action<bool> set)
            {
                Card(page, flow, title, sub, 142, out var r, 150);
                var sw = Kit.Switch(r, get(), on => { set(on); Hud.Changed(SettingKind.Rules); });
                CenterRight(sw.Button.GetComponent<RectTransform>());
                ruleSwitches.Add(sw);
                ruleGetters.Add(get);
            }

            AddRule("Extra roll on a 6", "A six earns another roll", () => rules.ExtraRollOnSix, v => rules.ExtraRollOnSix = v);
            AddRule("Three sixes lose the turn", "The third six in a row is forfeited", () => rules.ThreeSixesForfeit, v => rules.ThreeSixesForfeit = v);
            AddRule("Extra roll on capture", "Sending a rival home earns another roll", () => rules.ExtraRollOnCapture, v => rules.ExtraRollOnCapture = v);
            AddRule("Safe squares", "Start and star squares cannot be captured on", () => rules.SafeSquares, v => rules.SafeSquares = v);
            AddRule("Extra roll on reaching home", "Getting a token home earns another roll", () => rules.ExtraRollOnHome, v => rules.ExtraRollOnHome = v);
            AddRule("Auto-move", "Play automatically when there is only one choice", () => rules.AutoMoveSingle, v => rules.AutoMoveSingle = v);

            var reset = Kit.Button(page, "Reset to classic rules", UiTheme.PanelHi, () =>
            {
                Ctx.Save.Rules.ResetToClassic();
                SyncRuleSwitches();
                Hud.Changed(SettingKind.Rules);
            }, 40);
            flow.Add(reset.GetComponent<RectTransform>(), 110, 14);
            var note = Kit.Label(page, "Rule changes apply to the next new match. A match in progress keeps its own rules.", 28, UiTheme.TextDim);
            flow.Add(note.rectTransform, 80, 0);
        }

        readonly List<Func<bool>> ruleGetters = new List<Func<bool>>();

        void SyncRuleSwitches()
        {
            for (int i = 0; i < ruleSwitches.Count; i++) ruleSwitches[i].Set(ruleGetters[i](), false);
        }

        void BuildBoardPage(RectTransform page)
        {
            var flow = new Flow(page, -10f, 40f);
            for (int i = 0; i < Themes.All.Length; i++)
            {
                int index = i;
                var theme = Themes.All[i];
                var b = Kit.Button(page, theme.Name, UiTheme.PanelHi, () => { Ctx.Save.Theme = index; Hud.Changed(SettingKind.Theme); RefreshThemes(); }, 48);
                flow.Add(b.GetComponent<RectTransform>(), 170, 22);
                themeButtons.Add(b);

                var sw = Kit.Box(b.transform, "Swatch", MeshConvert.ToColor(theme.Slab));
                sw.rectTransform.anchorMin = new Vector2(0.78f, 0.15f); sw.rectTransform.anchorMax = new Vector2(0.96f, 0.85f);
                sw.rectTransform.offsetMin = sw.rectTransform.offsetMax = Vector2.zero;
                var sw2 = Kit.Box(sw.transform, "Inner", MeshConvert.ToColor(theme.RingCell));
                sw2.rectTransform.anchorMin = new Vector2(0.2f, 0.2f); sw2.rectTransform.anchorMax = new Vector2(0.8f, 0.8f);
                sw2.rectTransform.offsetMin = sw2.rectTransform.offsetMax = Vector2.zero;
            }
        }

        SegmentedView graphicsTabs, cameraTabs;
        SwitchView overlaySwitch;
        Text graphicsNote;

        void BuildAdvanced(RectTransform page)
        {
            var save = Ctx.Save;
            var flow = new Flow(page, -10f, 40f);

            Card(page, flow, "Graphics", "Low: no shadows or ambient motes, half the particles", 150, out _, 0);
            var row = Kit.Rect("GraphicsRow", page);
            flow.Add(row, 100, 8);
            graphicsTabs = new SegmentedView(Kit, row, new[] { "Auto", "High", "Low" }, save.Graphics, i =>
            {
                save.Graphics = i;
                if (i != 0) save.AutoDowngraded = false;   // choosing a level overrides the automatic reduction
                Hud.Changed(SettingKind.Graphics);
                RefreshGraphicsNote();
            });
            graphicsNote = Kit.Label(page, "", 28, UiTheme.TextDim);
            flow.Add(graphicsNote.rectTransform, 80, 18);

            Card(page, flow, "Camera focus", "Gentle keeps the whole board in view. Zoom is closer but crops the far side.", 150, out _, 0);
            var camRow = Kit.Rect("CameraRow", page);
            flow.Add(camRow, 100, 18);
            cameraTabs = new SegmentedView(Kit, camRow, new[] { "Off", "Gentle", "Zoom" }, save.CameraFocus, i => { save.CameraFocus = i; Hud.Changed(SettingKind.CameraFocus); });

            Card(page, flow, "Performance overlay", "Shows live fps, slowest frames, GC count and memory", 150, out var pr, 150);
            overlaySwitch = Kit.Switch(pr, save.PerfOverlay, on => { save.PerfOverlay = on; Hud.Changed(SettingKind.PerfOverlay); });
            CenterRight(overlaySwitch.Button.GetComponent<RectTransform>());

            var bench = Kit.Button(page, "Run 3-minute benchmark", UiTheme.Accent, () => Hud.RequestBenchmark(), 42, UiTheme.AccentDark);
            flow.Add(bench.GetComponent<RectTransform>(), 120, 14);
            var report = Kit.Button(page, "Show performance report", UiTheme.PanelHi, () => Hud.RequestReport(), 40);
            flow.Add(report.GetComponent<RectTransform>(), 110, 14);
            var note = Kit.Label(page, "The benchmark plays four Hard bots against each other. It does not touch your saved match, stats or dice history.", 28, UiTheme.TextDim);
            flow.Add(note.rectTransform, 90, 0);
        }

        void RefreshGraphicsNote()
        {
            var save = Ctx.Save;
            string n = "Using: " + Hud.ResolvedGraphics;
            if (save.Graphics == 0 && save.AutoDowngraded) n += " (Auto lowered it after sustained slowness; pick High to override)";
            else if (save.Graphics == 0) n += " (chosen automatically from this device)";
            graphicsNote.text = n;
        }

        void RefreshThemes()
        {
            for (int i = 0; i < themeButtons.Count; i++)
            {
                bool sel = i == Ctx.Save.Theme;
                themeButtons[i].GetComponent<Image>().color = sel ? UiTheme.Accent : UiTheme.PanelHi;
                themeButtons[i].GetComponentInChildren<Text>().color = sel ? UiTheme.AccentDark : UiTheme.Text;
            }
        }

        void ShowPage(int index)
        {
            for (int i = 0; i < pages.Length; i++) pages[i].gameObject.SetActive(i == index);
        }

        void Refresh()
        {
            musicLabel.text = Mathf.RoundToInt(Ctx.Save.MusicVolume * 100f) + "%";
            sfxLabel.text = Mathf.RoundToInt(Ctx.Save.SfxVolume * 100f) + "%";
        }

        public override void OnShow()
        {
            var save = Ctx.Save;
            musicSlider.SetValueWithoutNotify(save.MusicVolume);
            sfxSlider.SetValueWithoutNotify(save.SfxVolume);
            haptics.Set(save.Haptics, false);
            reduce.Set(save.ReduceMotion, false);
            SyncRuleSwitches();
            RefreshThemes();
            graphicsTabs.Select(save.Graphics);
            cameraTabs.Select(save.CameraFocus);
            overlaySwitch.Set(save.PerfOverlay, false);
            RefreshGraphicsNote();
            Refresh();
            tabs.Select(0);
            ShowPage(0);
        }
    }

    // ====================================================================== stats

    public sealed class StatsScreen : UiScreen
    {
        Text matches, captures;
        readonly Image[] winBars = new Image[Board.SeatCount], capBars = new Image[Board.SeatCount];
        readonly Text[] winText = new Text[Board.SeatCount], capText = new Text[Board.SeatCount];
        Button reset;
        bool armed;

        protected override RectTransform BuildRoot(Transform parent)
        {
            var root = Kit.ScreenRoot(parent, "Stats", "Statistics", () => Hud.Back(), out Flow flow);

            var big = Kit.Rect("Big", root);
            flow.Add(big, 220, 30);
            matches = BigNumber(Flow.Part(big, 0, 2), "Matches played");
            captures = BigNumber(Flow.Part(big, 1, 2), "Captures");

            flow.Add(Kit.Label(root, "Wins by colour", 40, UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform, 60, 6);
            for (int s = 0; s < Board.SeatCount; s++) BarRow(flow, root, s, out winBars[s], out winText[s]);
            flow.Skip(20);
            flow.Add(Kit.Label(root, "Captures by colour", 40, UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform, 60, 6);
            for (int s = 0; s < Board.SeatCount; s++) BarRow(flow, root, s, out capBars[s], out capText[s]);
            flow.Skip(30);

            var row = Kit.Rect("Row", root);
            flow.Add(row, 130, 0);
            Kit.Button(Flow.Part(row, 0, 2), "Dice fairness", UiTheme.PanelHi, () => Hud.Open(ScreenId.Fairness), 40).GetComponent<RectTransform>().StretchFill();
            reset = Kit.Button(Flow.Part(row, 1, 2), "Reset stats", UiTheme.PanelHi, OnReset, 40);
            reset.GetComponent<RectTransform>().StretchFill();
            return root;
        }

        Text BigNumber(RectTransform part, string caption)
        {
            var card = Kit.Box(part, "Card", UiTheme.Panel).rectTransform;
            Flow.StretchTo(card);
            var n = Kit.Label(card, "0", 100, UiTheme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            n.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            var c = Kit.Label(card, caption, 34, UiTheme.TextDim);
            c.rectTransform.anchorMax = new Vector2(1f, 0.35f);
            return n;
        }

        void BarRow(Flow flow, RectTransform parent, int seat, out Image fill, out Text value)
        {
            var row = Kit.Rect("BarRow", parent);
            flow.Add(row, 78, 8);
            var icon = Kit.Icon(row, seat, 56f);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(4f, 0f);

            var track = Kit.Box(row, "Track", UiTheme.Panel);
            track.rectTransform.anchorMin = new Vector2(0f, 0.2f); track.rectTransform.anchorMax = new Vector2(1f, 0.8f);
            track.rectTransform.offsetMin = new Vector2(90f, 0f); track.rectTransform.offsetMax = new Vector2(-130f, 0f);

            fill = Kit.Box(track.transform, "Fill", GameStyle.SeatColors[seat]);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0.02f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            value = Kit.Label(row, "0", 40, UiTheme.Text, TextAnchor.MiddleRight, FontStyle.Bold);
            value.rectTransform.anchorMin = new Vector2(1f, 0f); value.rectTransform.anchorMax = new Vector2(1f, 1f);
            value.rectTransform.pivot = new Vector2(1f, 0.5f);
            value.rectTransform.sizeDelta = new Vector2(120f, 0f);
            value.rectTransform.anchoredPosition = Vector2.zero;
        }

        static void Fill(Image bar, int value, int max)
        {
            float f = max <= 0 ? 0f : value / (float)max;
            bar.rectTransform.anchorMax = new Vector2(Mathf.Max(0.02f, f), 1f);
        }

        void OnReset()
        {
            if (!armed)
            {
                armed = true;
                UiKit.SetText(reset, "Tap again to confirm");
                reset.GetComponent<Image>().color = UiTheme.Bad;
                return;
            }
            Ctx.Save.Stats.Reset();
            Hud.RequestResetStats();
            Disarm();
            OnShow();
        }

        void Disarm()
        {
            armed = false;
            UiKit.SetText(reset, "Reset stats");
            reset.GetComponent<Image>().color = UiTheme.PanelHi;
        }

        public override void OnShow()
        {
            Disarm();
            var st = Ctx.Save.Stats;
            st.Normalize();
            matches.text = st.MatchesPlayed.ToString();
            captures.text = st.TotalCaptures.ToString();
            int maxWin = 0, maxCap = 0;
            for (int s = 0; s < Board.SeatCount; s++) { maxWin = Mathf.Max(maxWin, st.WinsBySeat[s]); maxCap = Mathf.Max(maxCap, st.CapturesBySeat[s]); }
            for (int s = 0; s < Board.SeatCount; s++)
            {
                Fill(winBars[s], st.WinsBySeat[s], maxWin); winText[s].text = st.WinsBySeat[s].ToString();
                Fill(capBars[s], st.CapturesBySeat[s], maxCap); capText[s].text = st.CapturesBySeat[s].ToString();
            }
        }
    }

    // ====================================================================== dice fairness

    public sealed class FairnessScreen : UiScreen
    {
        readonly Image[] bars = new Image[6];
        readonly Text[] values = new Text[6];
        readonly Text[] gaps = new Text[Board.SeatCount];
        Text total, verdict;
        SegmentedView tabs;
        bool lifetime;

        protected override RectTransform BuildRoot(Transform parent)
        {
            var root = Kit.ScreenRoot(parent, "Fairness", "Dice fairness", () => Hud.Back(), out Flow flow);

            var tabRow = Kit.Rect("Tabs", root);
            flow.Add(tabRow, 96, 16);
            tabs = new SegmentedView(Kit, tabRow, new[] { "This session", "Lifetime" }, 0, i => { lifetime = i == 1; OnShow(); });

            total = Kit.Label(root, "", 42, UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            flow.Add(total.rectTransform, 64, 8);

            for (int face = 1; face <= 6; face++)
            {
                var row = Kit.Rect("Face" + face, root);
                flow.Add(row, 76, 8);
                var num = Kit.Label(row, face.ToString(), 46, UiTheme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
                num.rectTransform.anchorMax = new Vector2(0f, 1f);
                num.rectTransform.sizeDelta = new Vector2(70f, 0f);
                num.rectTransform.pivot = new Vector2(0f, 0.5f);
                num.rectTransform.anchoredPosition = Vector2.zero;

                var track = Kit.Box(row, "Track", UiTheme.Panel);
                track.rectTransform.anchorMin = new Vector2(0f, 0.15f); track.rectTransform.anchorMax = new Vector2(1f, 0.85f);
                track.rectTransform.offsetMin = new Vector2(80f, 0f); track.rectTransform.offsetMax = new Vector2(-250f, 0f);

                var fill = Kit.Box(track.transform, "Fill", UiTheme.Accent);
                fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0.01f, 1f);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                bars[face - 1] = fill;

                // the "fair" marker: where 1/6 of all rolls would end the bar
                var tick = Kit.Box(track.transform, "Fair", Color.white);
                tick.rectTransform.anchorMin = new Vector2(FairnessReport.ExpectedBar, -0.12f);
                tick.rectTransform.anchorMax = new Vector2(FairnessReport.ExpectedBar, 1.12f);
                tick.rectTransform.offsetMin = new Vector2(-2f, 0f); tick.rectTransform.offsetMax = new Vector2(2f, 0f);

                var v = Kit.Label(row, "", 32, UiTheme.Text, TextAnchor.MiddleRight);
                v.rectTransform.anchorMin = new Vector2(1f, 0f); v.rectTransform.anchorMax = new Vector2(1f, 1f);
                v.rectTransform.pivot = new Vector2(1f, 0.5f);
                v.rectTransform.sizeDelta = new Vector2(240f, 0f);
                v.rectTransform.anchoredPosition = Vector2.zero;
                values[face - 1] = v;
            }

            flow.Skip(6);
            verdict = Kit.Label(root, "", 32, UiTheme.TextDim);
            flow.Add(verdict.rectTransform, 120, 10);

            flow.Add(Kit.Label(root, "Longest run without a six", 38, UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform, 56, 4);
            var gapRow = Kit.Rect("Gaps", root);
            flow.Add(gapRow, 96, 14);
            for (int s = 0; s < Board.SeatCount; s++)
            {
                var part = Flow.Part(gapRow, s, Board.SeatCount, 10);
                var card = Kit.Box(part, "Card", UiTheme.Panel).rectTransform;
                Flow.StretchTo(card);
                var icon = Kit.Icon(card, s, 46f);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.pivot = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(10f, 0f);
                var g = Kit.Label(card, "0", 44, UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
                g.rectTransform.offsetMin = new Vector2(60f, 0f);
                gaps[s] = g;
            }

            var explain = Kit.Label(root, FairnessReport.Explainer, 36, UiTheme.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            flow.Add(explain.rectTransform, 100, 6);
            var how = Kit.Label(root, "One dice serves every player, human or bot, using the device's cryptographic random generator. The result is drawn before the dice animation starts.", 26, UiTheme.TextDim);
            flow.Add(how.rectTransform, 100, 0);
            return root;
        }

        public override void OnShow()
        {
            var report = FairnessReport.Build(lifetime ? Ctx.Dice.Lifetime : Ctx.Dice.Session);
            total.text = report.TotalRolls + (report.TotalRolls == 1 ? " roll" : " rolls");
            for (int i = 0; i < 6; i++)
            {
                var row = report.Rows[i];
                bars[i].rectTransform.anchorMax = new Vector2(Mathf.Max(0.01f, row.Bar), 1f);
                values[i].text = row.Percent.ToString("0.0") + "%  (" + row.Count + ")";
            }
            verdict.text = report.Verdict;
            for (int s = 0; s < Board.SeatCount; s++) gaps[s].text = report.LongestSixGap[s].ToString();
        }
    }

    // ====================================================================== pause

    public sealed class PauseScreen : UiScreen
    {
        protected override RectTransform BuildRoot(Transform parent)
        {
            var root = Kit.Rect("Pause", parent);
            Flow.StretchTo(root);
            var scrim = root.gameObject.AddComponent<Image>();
            scrim.color = UiTheme.Scrim;

            var card = Kit.Box(root, "Card", UiTheme.Panel).rectTransform;
            card.anchorMin = new Vector2(0.05f, 0.25f); card.anchorMax = new Vector2(0.95f, 0.78f);
            card.offsetMin = card.offsetMax = Vector2.zero;

            var flow = new Flow(card, -30f, 40f);
            flow.Add(Kit.Label(card, "Paused", 64, UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform, 90, 20);
            flow.Add(Kit.Button(card, "Resume", UiTheme.Accent, () => Hud.Back(), 48, UiTheme.AccentDark).GetComponent<RectTransform>(), 120, 18);
            var row = Kit.Rect("Row", card);
            flow.Add(row, 110, 18);
            Kit.Button(Flow.Part(row, 0, 2), "Settings", UiTheme.PanelHi, () => Hud.Open(ScreenId.Settings), 40).GetComponent<RectTransform>().StretchFill();
            Kit.Button(Flow.Part(row, 1, 2), "Dice fairness", UiTheme.PanelHi, () => Hud.Open(ScreenId.Fairness), 40).GetComponent<RectTransform>().StretchFill();
            flow.Add(Kit.Button(card, "Quit to menu", UiTheme.Bad, () => Hud.RequestQuitToMenu(), 44).GetComponent<RectTransform>(), 110, 10);
            flow.Add(Kit.Label(card, "Your match is saved automatically.", 30, UiTheme.TextDim).rectTransform, 50, 0);
            return root;
        }
    }


    // ====================================================================== performance report

    public sealed class ReportScreen : UiScreen
    {
        Text body;

        protected override RectTransform BuildRoot(Transform parent)
        {
            var root = Kit.ScreenRoot(parent, "Report", "Performance report", () => Hud.Back(), out Flow flow);
            body = Kit.Label(root, "", 30, UiTheme.Text, TextAnchor.UpperLeft);
            flow.Add(body.rectTransform, 1150, 20);
            flow.Add(Kit.Label(root, "Also written to perf_report.txt and to the Android log (adb logcat -s Unity).", 26, UiTheme.TextDim).rectTransform, 70, 0);
            return root;
        }

        public void SetText(string text) => body.text = text;
    }

    static class RectExtensions
    {
        public static void StretchFill(this RectTransform rt) => Flow.StretchTo(rt);
    }
}
