using System;
using Ludo.Logic;
using Ludo.Logic.Art;
using Ludo.Logic.Geometry;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo.Presentation
{
    public static class UiTheme
    {
        // Backgrounds: a violet-to-indigo gradient (see UiKit.Backdrop). Panels sit on it as translucent navy cards.
        public static readonly Color BgTop = new Color32(92, 64, 214, 255);
        public static readonly Color BgBottom = new Color32(30, 22, 98, 255);
        public static readonly Color Bg = new Color32(30, 22, 98, 255);
        public static readonly Color Panel = new Color32(44, 36, 128, 235);
        public static readonly Color PanelHi = new Color32(74, 62, 172, 255);
        public static readonly Color Accent = new Color32(255, 176, 32, 255);
        public static readonly Color AccentDark = new Color32(70, 38, 0, 255);
        public static readonly Color Good = new Color32(46, 204, 113, 255);
        public static readonly Color Blue = new Color32(54, 140, 255, 255);
        public static readonly Color Orange = new Color32(255, 140, 40, 255);
        public static readonly Color Bad = new Color32(240, 84, 96, 255);
        public static readonly Color Text = new Color32(255, 255, 255, 255);
        public static readonly Color TextDim = new Color32(190, 184, 236, 255);
        public static readonly Color Scrim = new Color(0.07f, 0.05f, 0.2f, 0.93f);
        public static readonly Color Ink = new Color32(40, 36, 64, 255);

        public static Color Darker(Color c, float amount) => new Color(c.r * (1f - amount), c.g * (1f - amount), c.b * (1f - amount), c.a);
    }

    /// <summary>Stacks controls top-down inside a parent, full width, with fixed heights. No layout groups, no surprises.</summary>
    public sealed class Flow
    {
        readonly RectTransform parent;
        readonly float margin;
        float y;

        public Flow(RectTransform parent, float top, float margin)
        {
            this.parent = parent; this.margin = margin; y = top;
        }

        public float Y => y;

        public RectTransform Add(RectTransform rt, float height, float gapAfter = 24f)
        {
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(margin, y - height);
            rt.offsetMax = new Vector2(-margin, y);
            y -= height + gapAfter;
            return rt;
        }

        public void Skip(float space) => y -= space;

        public static void StretchTo(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Places part <paramref name="index"/> of <paramref name="count"/> inside a row container.</summary>
        public static RectTransform Part(RectTransform row, int index, int count, float gap = 20f)
        {
            var rt = new GameObject("Part" + index, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(row, false);
            rt.anchorMin = new Vector2(index / (float)count, 0f);
            rt.anchorMax = new Vector2((index + 1) / (float)count, 1f);
            rt.offsetMin = new Vector2(index == 0 ? 0f : gap * 0.5f, 0f);
            rt.offsetMax = new Vector2(index == count - 1 ? 0f : -gap * 0.5f, 0f);
            return rt;
        }
    }

    public sealed class SwitchView
    {
        public Button Button;
        public bool Value { get; private set; }
        public Action<bool> Changed;
        Image track, knob;

        public static SwitchView Build(UiKit kit, RectTransform rt, bool initial, Action<bool> changed)
        {
            var v = new SwitchView { Changed = changed };
            v.track = rt.gameObject.AddComponent<Image>();
            v.track.sprite = kit.Rounded;
            v.track.type = Image.Type.Sliced;
            var knobRt = kit.Rect("Knob", rt);
            v.knob = knobRt.gameObject.AddComponent<Image>();
            v.knob.sprite = kit.Disc;
            v.knob.raycastTarget = false;
            knobRt.sizeDelta = new Vector2(64f, 64f);
            v.Button = rt.gameObject.AddComponent<Button>();
            v.Button.targetGraphic = v.track;
            v.Button.onClick.AddListener(() => { kit.PlayClick(); v.Set(!v.Value, true); });
            v.Set(initial, false);
            return v;
        }

        public void Set(bool on, bool notify)
        {
            Value = on;
            track.color = on ? UiTheme.Good : new Color32(78, 84, 110, 255);
            knob.color = Color.white;
            var rt = knob.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(on ? 0.72f : 0.28f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            if (notify) Changed?.Invoke(on);
        }
    }

    public sealed class SegmentedView
    {
        readonly Button[] buttons;
        readonly Image[] images;
        public int Selected { get; private set; }

        public SegmentedView(UiKit kit, RectTransform row, string[] labels, int selected, Action<int> onSelect)
        {
            buttons = new Button[labels.Length];
            images = new Image[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var part = Flow.Part(row, i, labels.Length, 12f);
                var b = kit.Button(part, labels[i], UiTheme.PanelHi, () => { Select(index); onSelect?.Invoke(index); }, 38);
                Flow.StretchTo(b.GetComponent<RectTransform>());
                buttons[i] = b;
                images[i] = b.GetComponent<Image>();
            }
            Select(selected);
        }

        public void Select(int index)
        {
            Selected = index;
            for (int i = 0; i < images.Length; i++)
            {
                images[i].color = i == index ? UiTheme.Accent : UiTheme.PanelHi;
                buttons[i].GetComponentInChildren<Text>().color = i == index ? UiTheme.AccentDark : UiTheme.Text;
            }
        }
    }

    /// <summary>Factory for the handful of controls the screens are built from. Sprites are generated in code.</summary>
    public sealed class UiKit
    {
        public readonly Font Font;
        public readonly Sprite Rounded, Disc, Backdrop;
        public readonly Sprite[] DiceFaces = new Sprite[7];
        public readonly Sprite[] Shapes = new Sprite[Board.SeatCount];
        public Action ClickSound;

        public UiKit()
        {
            Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            const int size = 96;
            Rounded = Make(UiArt.RoundedRect(size), size, UiArt.SliceBorder);
            Disc = Make(UiArt.Disc(size), size, 0);
            for (int s = 0; s < Board.SeatCount; s++) Shapes[s] = Make(UiArt.SeatShape(s, 64), 64, 0);
            for (int v = 0; v <= 6; v++) DiceFaces[v] = Make(UiArt.DiceFace(v, 96), 96, 0);
            Backdrop = MakeGradient(MeshConvert.ToColor(new Rgba(0.36f, 0.25f, 0.84f)), MeshConvert.ToColor(new Rgba(0.12f, 0.09f, 0.38f)));
        }

        static Sprite MakeGradient(Color top, Color bottom)
        {
            const int w = 4, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.LoadRawTextureData(UiArt.VerticalGradient(w, h, new Rgba(top.r, top.g, top.b), new Rgba(bottom.r, bottom.g, bottom.b)));
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite Make(byte[] rgba, int size, float border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.LoadRawTextureData(rgba);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        public void PlayClick() => ClickSound?.Invoke();

        public RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public Image Box(Transform parent, string name, Color color, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(16, size / 2);
            t.resizeTextMaxSize = size;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            Flow.StretchTo(rt);
            if (style == FontStyle.Bold && size >= 36)
            {
                var o = rt.gameObject.AddComponent<Outline>();     // readable on any colour, and gives the text weight
                o.effectColor = new Color(0f, 0f, 0f, 0.35f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        public Button Button(Transform parent, string text, Color fill, Action onClick, int fontSize = 44, Color? textColor = null)
        {
            var img = Box(parent, "Button", fill, raycast: true);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() => { PlayClick(); onClick?.Invoke(); });
            var shadow = img.gameObject.AddComponent<Shadow>();   // the thick edge under the button: makes it look pressable
            shadow.effectColor = new Color(0f, 0f, 0f, 0.38f);
            shadow.effectDistance = new Vector2(0f, -9f);
            var label = Label(img.transform, text, fontSize, textColor ?? UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.rectTransform.offsetMin = new Vector2(12f, 4f);
            label.rectTransform.offsetMax = new Vector2(-12f, -4f);
            return b;
        }

        public static void SetText(Button b, string text) => b.GetComponentInChildren<Text>().text = text;

        public Image Icon(Transform parent, int seat, float size)
        {
            var rt = Rect("Icon", parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Shapes[seat];
            img.color = GameStyle.SeatColors[seat];
            img.raycastTarget = false;
            rt.sizeDelta = new Vector2(size, size);
            return img;
        }

        public SwitchView Switch(Transform parent, bool initial, Action<bool> changed)
        {
            var rt = Rect("Switch", parent);
            rt.sizeDelta = new Vector2(150f, 80f);
            return SwitchView.Build(this, rt, initial, changed);
        }

        public Slider MakeSlider(Transform parent, float initial, Action<float> changed)
        {
            var root = Rect("Slider", parent);
            var slider = root.gameObject.AddComponent<Slider>();

            var track = Box(root, "Track", UiTheme.PanelHi);
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.offsetMin = new Vector2(0f, -14f);
            track.rectTransform.offsetMax = new Vector2(0f, 14f);

            var fillArea = Rect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.offsetMin = new Vector2(0f, -14f);
            fillArea.offsetMax = new Vector2(0f, 14f);
            var fill = Box(fillArea, "Fill", UiTheme.Accent);

            var slide = Rect("Handle Slide Area", root);
            slide.anchorMin = Vector2.zero; slide.anchorMax = Vector2.one;
            slide.offsetMin = new Vector2(36f, 0f); slide.offsetMax = new Vector2(-36f, 0f);
            var handleRt = Rect("Handle", slide);
            var handle = handleRt.gameObject.AddComponent<Image>();
            handle.sprite = Disc;
            handle.color = Color.white;
            handleRt.sizeDelta = new Vector2(72f, 72f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handleRt;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = initial;
            slider.onValueChanged.AddListener(v => changed?.Invoke(v));
            return slider;
        }

        /// <summary>The violet gradient used behind every screen.</summary>
        public Image GradientBackground(Transform parent)
        {
            var rt = Rect("Background", parent);
            Flow.StretchTo(rt);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Backdrop;
            img.color = Color.white;
            img.raycastTarget = true;     // blocks taps from reaching the board underneath
            return img;
        }

        /// <summary>A standard full-screen screen with a gradient background, a title bar and a Back button.</summary>
        public RectTransform ScreenRoot(Transform parent, string name, string title, Action onBack, out Flow flow)
        {
            var rt = Rect(name, parent);
            Flow.StretchTo(rt);
            GradientBackground(rt);

            var bar = Rect("TitleBar", rt);
            bar.anchorMin = new Vector2(0f, 1f); bar.anchorMax = new Vector2(1f, 1f);
            bar.offsetMin = new Vector2(30f, -150f); bar.offsetMax = new Vector2(-30f, -20f);
            var back = Button(bar, "< Back", UiTheme.PanelHi, onBack, 38);
            var brt = back.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(0.3f, 1f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            var t = Label(bar, title, 56, UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.gameObject.name = "Title";
            t.rectTransform.anchorMin = new Vector2(0.3f, 0f);
            t.rectTransform.offsetMin = new Vector2(10f, 0f);

            flow = new Flow(rt, -180f, 40f);
            return rt;
        }
    }
}
