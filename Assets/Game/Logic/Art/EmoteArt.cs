using System;
using System.Collections.Generic;
using Ludo.Logic.Geometry;

namespace Ludo.Logic.Art
{
    /// <summary>
    /// The ten emotes, drawn in code: an original blob mascot, 4 animation frames each.
    /// No external art, no copied characters. Frames loop (frame 3 flows back into frame 0).
    /// </summary>
    public static class EmoteArt
    {
        static readonly Rgba Face = Rgba.FromBytes(255, 205, 64);
        static readonly Rgba FaceHot = Rgba.FromBytes(246, 96, 56);
        static readonly Rgba Edge = Rgba.FromBytes(70, 44, 34);
        static readonly Rgba Dark = Rgba.FromBytes(48, 32, 30);
        static readonly Rgba White = Rgba.White;
        static readonly Rgba Red = Rgba.FromBytes(228, 58, 70);
        static readonly Rgba Blue = Rgba.FromBytes(84, 172, 255);
        static readonly Rgba Pink = Rgba.FromBytes(255, 140, 170);
        static readonly Rgba Skin = Rgba.FromBytes(255, 210, 166);
        static readonly Rgba Gold = Rgba.FromBytes(255, 214, 70);

        /// <summary>Returns straight-alpha RGBA, size x size, bottom row first.</summary>
        public static byte[] Render(EmoteId id, int frame, int size)
        {
            if (frame < 0 || frame >= Emotes.Frames) throw new ArgumentOutOfRangeException(nameof(frame));
            var c = new PixelCanvas(size, size);
            float t = frame / (float)Emotes.Frames;
            float wob = (float)Math.Sin(2 * Math.PI * t);
            float wob2 = (float)Math.Sin(4 * Math.PI * t);

            switch (id)
            {
                case EmoteId.Laugh: Laugh(c, frame, wob, wob2); break;
                case EmoteId.Cry: Cry(c, frame, wob); break;
                case EmoteId.Angry: Angry(c, frame, wob, wob2); break;
                case EmoteId.ThumbsUp: ThumbsUp(c, frame, wob); break;
                case EmoteId.Shocked: Shocked(c, frame, wob, wob2); break;
                case EmoteId.Taunt: Taunt(c, frame, wob, wob2); break;
                case EmoteId.Clap: Clap(c, frame); break;
                case EmoteId.Heart: HeartEmote(c, frame, wob); break;
                case EmoteId.Cool: CoolEmote(c, frame, wob); break;
                case EmoteId.Sleepy: Sleepy(c, frame, wob); break;
                default: throw new ArgumentOutOfRangeException(nameof(id));
            }
            return c.ToRgba32();
        }

        /// <summary>All emotes in one atlas: column = frame, row = emote (row 0 at the bottom).</summary>
        public static byte[] RenderSheet(int cell, out int width, out int height)
        {
            width = cell * Emotes.Frames;
            height = cell * Emotes.Count;
            var sheet = new byte[width * height * 4];
            for (int e = 0; e < Emotes.Count; e++)
                for (int f = 0; f < Emotes.Frames; f++)
                {
                    byte[] px = Render((EmoteId)e, f, cell);
                    for (int y = 0; y < cell; y++)
                        Buffer.BlockCopy(px, y * cell * 4, sheet, ((e * cell + y) * width + f * cell) * 4, cell * 4);
                }
            return sheet;
        }

        // ------------------------------------------------------------------ drawing helpers

        static Rgba Alpha(Rgba c, float a) => new Rgba(c.R, c.G, c.B, a);

        static void Head(PixelCanvas c, float cx, float cy, Rgba fill)
        {
            c.Ellipse(cx, cy - 0.015f, 0.405f, 0.395f, Edge);
            c.Ellipse(cx, cy, 0.385f, 0.375f, fill);
            c.Ellipse(cx - 0.16f, cy + 0.2f, 0.09f, 0.045f, Alpha(White, 0.35f)); // glossy highlight
        }

        static void Sparkle(PixelCanvas c, float x, float y, float s, Rgba col) => c.Star(x, y, s, s * 0.32f, col, 4);

        // ------------------------------------------------------------------ the ten

        static void Laugh(PixelCanvas c, int f, float wob, float wob2)
        {
            float cx = 0.5f, cy = 0.47f + 0.018f * wob2;
            Head(c, cx, cy, Face);
            foreach (float s in new[] { -1f, 1f })
                c.Arc(cx + s * 0.15f, cy + 0.07f, 0.065f, 0.15f * (float)Math.PI, 0.85f * (float)Math.PI, 0.013f, Dark);
            // big open mouth: lower half-disc
            float mx = cx, my = cy - 0.045f, mr = 0.2f + 0.012f * wob2;
            c.Fill((u, v) => Math.Max((float)Math.Sqrt((u - mx) * (u - mx) + (v - my) * (v - my)) - mr, v - my), Dark, mx - mr, my - mr, mx + mr, my);
            c.Ellipse(cx, my - mr + 0.045f, 0.105f, 0.05f, Red);
            // tears of joy flicking outwards
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, k = (f + i) % 4;
                c.Disc(cx + s * (0.3f + 0.02f * k), cy + 0.0f + 0.03f * k, 0.03f - 0.004f * k, Alpha(Blue, 1f - 0.2f * k));
            }
            // "ha" motion ticks
            c.Capsule(0.1f, 0.78f - 0.01f * f, 0.16f, 0.83f - 0.01f * f, 0.012f, Alpha(Edge, 0.7f));
            c.Capsule(0.9f, 0.78f - 0.01f * f, 0.84f, 0.83f - 0.01f * f, 0.012f, Alpha(Edge, 0.7f));
        }

        static void Cry(PixelCanvas c, int f, float wob)
        {
            float cx = 0.5f, cy = 0.5f + 0.01f * wob;
            Head(c, cx, cy, Face);
            foreach (float s in new[] { -1f, 1f })
            {
                c.Capsule(cx + s * 0.2f, cy + 0.15f, cx + s * 0.07f, cy + 0.2f, 0.012f, Dark); // sad brows
                c.Arc(cx + s * 0.14f, cy + 0.06f, 0.06f, 1.15f * (float)Math.PI, 1.85f * (float)Math.PI, 0.013f, Dark); // closed eyes
                float len = 0.07f + 0.05f * ((f + (s > 0 ? 2 : 0)) % 4);
                c.Capsule(cx + s * 0.16f, cy + 0.03f, cx + s * 0.18f, cy + 0.03f - len, 0.028f, Blue);
                c.Disc(cx + s * 0.18f, cy + 0.03f - len, 0.036f, Blue);
            }
            c.Arc(cx, cy - 0.2f, 0.12f, 0.2f * (float)Math.PI, 0.8f * (float)Math.PI, 0.015f, Dark);   // frown
            c.Ellipse(cx, 0.1f, 0.16f + 0.02f * f, 0.03f, Alpha(Blue, 0.8f));                            // puddle
        }

        static void Angry(PixelCanvas c, int f, float wob, float wob2)
        {
            float cx = 0.5f + 0.012f * (f % 2 == 0 ? 1 : -1), cy = 0.47f;
            Head(c, cx, cy, FaceHot);
            c.Capsule(cx - 0.24f, cy + 0.2f, cx - 0.06f, cy + 0.1f, 0.022f, Dark);
            c.Capsule(cx + 0.24f, cy + 0.2f, cx + 0.06f, cy + 0.1f, 0.022f, Dark);
            c.Disc(cx - 0.13f, cy + 0.05f, 0.036f, Dark);
            c.Disc(cx + 0.13f, cy + 0.05f, 0.036f, Dark);
            var zig = new List<(float, float)>();
            for (int i = 0; i < 6; i++) zig.Add((cx - 0.15f + i * 0.06f, cy - 0.15f + (i % 2 == 0 ? 0f : 0.05f)));
            c.Polyline(zig, 0.014f, Dark);
            // steam puffs rising from the head
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, k = (f + i * 2) % 4;
                c.Disc(cx + s * 0.27f, 0.82f + 0.035f * k, 0.055f - 0.008f * k, Alpha(White, 0.95f - 0.2f * k));
            }
        }

        static void ThumbsUp(PixelCanvas c, int f, float wob)
        {
            float lift = new[] { 0f, 0.025f, 0.005f, -0.015f }[f];
            c.RoundRect(0.5f, 0.38f, 0.25f, 0.21f, 0.07f, Edge);
            c.RoundRect(0.5f, 0.38f, 0.23f, 0.19f, 0.06f, Skin);
            c.Capsule(0.4f, 0.5f, 0.4f, 0.74f + lift, 0.098f, Edge);
            c.Capsule(0.4f, 0.5f, 0.4f, 0.74f + lift, 0.082f, Skin);
            for (int i = 0; i < 3; i++) c.Capsule(0.56f, 0.46f - i * 0.075f, 0.69f, 0.46f - i * 0.075f, 0.012f, Alpha(Edge, 0.8f));
            c.RoundRect(0.5f, 0.12f, 0.25f, 0.075f, 0.03f, Rgba.FromBytes(70, 120, 210));
            Sparkle(c, 0.82f, 0.78f, 0.04f + 0.02f * f, Gold);
            Sparkle(c, 0.17f, 0.62f, 0.04f + 0.02f * ((f + 2) % 4), Gold);
        }

        static void Shocked(PixelCanvas c, int f, float wob, float wob2)
        {
            float cx = 0.5f, cy = 0.47f;
            Head(c, cx, cy, Face);
            float grow = 1f + 0.12f * (f == 1 || f == 2 ? 1f : 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                c.Disc(cx + s * 0.14f, cy + 0.08f, 0.085f * grow, Edge);
                c.Disc(cx + s * 0.14f, cy + 0.08f, 0.07f * grow, White);
                c.Disc(cx + s * 0.14f, cy + 0.08f, 0.025f, Dark);
                c.Arc(cx + s * 0.14f, cy + 0.17f, 0.08f, 0.2f * (float)Math.PI, 0.8f * (float)Math.PI, 0.012f, Dark);
            }
            c.Ellipse(cx, cy - 0.17f, 0.065f, 0.085f + 0.02f * (f % 2), Dark);
            c.Disc(0.84f, 0.5f - 0.012f * f, 0.036f, Blue);                    // sweat drop
            if (f % 2 == 1)
            {
                c.Capsule(0.86f, 0.9f, 0.86f, 0.8f, 0.018f, Red);                // "!"
                c.Disc(0.86f, 0.76f, 0.02f, Red);
            }
        }

        static void Taunt(PixelCanvas c, int f, float wob, float wob2)
        {
            float cx = 0.5f, cy = 0.47f + 0.01f * wob;
            Head(c, cx, cy, Face);
            c.Arc(cx - 0.14f, cy + 0.05f, 0.06f, 0.15f * (float)Math.PI, 0.85f * (float)Math.PI, 0.013f, Dark); // winking eye
            c.Disc(cx + 0.14f, cy + 0.08f, 0.04f, Dark);
            c.Capsule(cx + 0.08f, cy + 0.18f, cx + 0.22f, cy + 0.21f, 0.012f, Dark);                         // raised brow
            c.Arc(cx, cy - 0.12f, 0.16f, 1.2f * (float)Math.PI, 1.8f * (float)Math.PI, 0.015f, Dark);         // smirk
            float tx = cx + 0.1f + new[] { 0f, 0.03f, 0.015f, -0.03f }[f];
            c.Ellipse(tx, cy - 0.2f, 0.065f, 0.095f, Edge);
            c.Ellipse(tx, cy - 0.2f, 0.052f, 0.082f, Pink);
            c.Capsule(tx, cy - 0.15f, tx, cy - 0.24f, 0.007f, Alpha(Red, 0.8f));
        }

        static void Clap(PixelCanvas c, int f)
        {
            float[] gap = { 0.24f, 0.14f, 0.045f, 0.10f };
            float d = gap[f];
            foreach (float s in new[] { -1f, 1f })
            {
                float x = 0.5f + s * d;                    // palm centre; fingers point up and lean toward the other hand
                float lean = -s * 0.03f;
                // thumb on the outside, palm, then four fingers (outline pass first, fill pass second)
                for (int pass = 0; pass < 2; pass++)
                {
                    Rgba col = pass == 0 ? Edge : Skin;
                    float grow = pass == 0 ? 0.016f : 0f;
                    c.Capsule(x + s * 0.1f, 0.3f, x + s * 0.17f, 0.46f, 0.045f + grow, col);
                    c.RoundRect(x, 0.32f, 0.095f + grow, 0.13f + grow, 0.05f, col);
                    for (int i = 0; i < 4; i++)
                    {
                        float fx = x - 0.065f + i * 0.043f;
                        float len = (i == 1 || i == 2) ? 0.3f : 0.26f;
                        c.Capsule(fx, 0.4f, fx + lean * (len / 0.3f), 0.4f + len, 0.02f + grow, col);
                    }
                }
            }
            if (f == 2)
                for (int i = 0; i < 5; i++)
                {
                    double a = Math.PI * (0.2 + 0.15 * i);
                    c.Capsule(0.5f + 0.1f * (float)Math.Cos(a), 0.7f + 0.08f * (float)Math.Sin(a),
                              0.5f + 0.2f * (float)Math.Cos(a), 0.7f + 0.17f * (float)Math.Sin(a), 0.014f, Gold);
                }
        }

        static void HeartEmote(PixelCanvas c, int f, float wob)
        {
            float s = 0.5f + 0.045f * wob;
            c.Heart(0.5f, 0.36f, s + 0.03f, Edge);
            c.Heart(0.5f, 0.37f, s, Red);
            c.Capsule(0.33f, 0.66f, 0.38f, 0.72f, 0.014f, Alpha(White, 0.8f));
            for (int i = 0; i < 2; i++)
            {
                float k = ((f + i * 2) % 4) / 4f;
                c.Heart(0.18f + 0.64f * i, 0.62f + 0.22f * k, 0.12f - 0.03f * k, Alpha(Pink, 1f - 0.5f * k));
            }
        }

        static void CoolEmote(PixelCanvas c, int f, float wob)
        {
            float cx = 0.5f, cy = 0.47f;
            Head(c, cx, cy, Face);
            foreach (float s in new[] { -1f, 1f }) c.RoundRect(cx + s * 0.14f, cy + 0.07f, 0.125f, 0.075f, 0.035f, Dark);
            c.Capsule(cx - 0.04f, cy + 0.085f, cx + 0.04f, cy + 0.085f, 0.012f, Dark);
            float gx = cx - 0.2f + 0.09f * f;
            c.Capsule(gx, cy + 0.03f, gx + 0.05f, cy + 0.1f, 0.012f, Alpha(White, 0.85f));
            c.Arc(cx, cy - 0.08f, 0.14f, 1.2f * (float)Math.PI, 1.8f * (float)Math.PI, 0.015f, Dark);
            Sparkle(c, 0.82f, 0.82f, 0.05f + 0.025f * (f % 2), Gold);
        }

        static void Sleepy(PixelCanvas c, int f, float wob)
        {
            float cx = 0.46f, cy = 0.44f + 0.008f * wob;
            Head(c, cx, cy, Rgba.Lerp(Face, Blue, 0.1f));
            foreach (float s in new[] { -1f, 1f }) c.Capsule(cx + s * 0.14f - 0.05f, cy + 0.06f, cx + s * 0.14f + 0.05f, cy + 0.06f, 0.013f, Dark);
            float bub = 0.03f + 0.02f * (f % 4);
            c.Disc(cx + 0.05f, cy - 0.06f, bub + 0.008f, Edge);
            c.Disc(cx + 0.05f, cy - 0.06f, bub, Alpha(White, 0.8f));
            for (int i = 0; i < 2; i++)
            {
                float k = ((f + i * 2) % 4) / 4f, size = 0.05f + 0.035f * i + 0.01f * k;
                float zx = 0.74f + 0.06f * i, zy = 0.66f + 0.14f * i + 0.04f * k;
                c.Polyline(new List<(float, float)> { (zx - size, zy + size), (zx + size, zy + size), (zx - size, zy - size), (zx + size, zy - size) }, 0.012f, Alpha(Dark, 1f - 0.3f * k));
            }
        }
    }
}
