using System;
using System.Collections.Generic;
using Ludo.Logic.Geometry;

namespace Ludo.Logic.Art
{
    /// <summary>White, anti-aliased UI building blocks (tinted at runtime by Image.color). No image files.</summary>
    public static class UiArt
    {
        public const int SliceBorder = 28;

        /// <summary>Rounded rectangle for 9-slicing: the corner radius equals the slice border.</summary>
        public static byte[] RoundedRect(int size)
        {
            var c = new PixelCanvas(size, size);
            float r = SliceBorder / (float)size;
            c.RoundRect(0.5f, 0.5f, 0.5f, 0.5f, Math.Min(r, 0.5f), Rgba.White);
            return c.ToRgba32();
        }

        public static byte[] Disc(int size)
        {
            var c = new PixelCanvas(size, size);
            c.Disc(0.5f, 0.5f, 0.5f, Rgba.White);
            return c.ToRgba32();
        }


        /// <summary>Vertical gradient, <paramref name="top"/> at the top row to <paramref name="bottom"/> at the bottom row. Straight-alpha RGBA, bottom row first.</summary>
        public static byte[] VerticalGradient(int width, int height, Rgba top, Rgba bottom)
        {
            var bytes = new byte[width * height * 4];
            for (int y = 0; y < height; y++)
            {
                float t = height <= 1 ? 1f : y / (float)(height - 1);      // y = 0 is the bottom row, y = height - 1 the top row
                var c = Rgba.Lerp(bottom, top, t);
                for (int x = 0; x < width; x++)
                {
                    int i = (y * width + x) * 4;
                    bytes[i] = (byte)(c.R * 255f + 0.5f); bytes[i + 1] = (byte)(c.G * 255f + 0.5f); bytes[i + 2] = (byte)(c.B * 255f + 0.5f); bytes[i + 3] = 255;
                }
            }
            return bytes;
        }

        static readonly (float, float)[][] PipLayouts =
        {
            new (float, float)[0],
            new[] { (0.5f, 0.5f) },
            new[] { (0.28f, 0.72f), (0.72f, 0.28f) },
            new[] { (0.27f, 0.73f), (0.5f, 0.5f), (0.73f, 0.27f) },
            new[] { (0.28f, 0.72f), (0.72f, 0.72f), (0.28f, 0.28f), (0.72f, 0.28f) },
            new[] { (0.27f, 0.73f), (0.73f, 0.73f), (0.5f, 0.5f), (0.27f, 0.27f), (0.73f, 0.27f) },
            new[] { (0.28f, 0.74f), (0.72f, 0.74f), (0.28f, 0.5f), (0.72f, 0.5f), (0.28f, 0.26f), (0.72f, 0.26f) }
        };

        /// <summary>
        /// A die face (white rounded square with dark pips) for value 1-6. Value 0 is the "tap me" face: an empty die with a ring,
        /// shown while it is the player's turn to roll.
        /// </summary>
        public static byte[] DiceFace(int value, int size)
        {
            if (value < 0 || value > 6) throw new ArgumentOutOfRangeException(nameof(value));
            var c = new PixelCanvas(size, size);
            c.RoundRect(0.5f, 0.5f, 0.5f, 0.5f, 0.2f, Rgba.White);
            var ink = Rgba.FromBytes(40, 36, 64);
            if (value == 0)
            {
                c.Arc(0.5f, 0.5f, 0.22f, 0f, (float)(Math.PI * 2), 0.035f, Rgba.FromBytes(255, 163, 31), 24);
                return c.ToRgba32();
            }
            foreach (var (x, y) in PipLayouts[value]) c.Disc(x, y, 0.085f, value == 1 ? Rgba.FromBytes(214, 52, 60) : ink);
            return c.ToRgba32();
        }

        /// <summary>The seat's pattern icon: circle, rounded square, triangle, diamond. Same shapes as the pawns and start squares.</summary>
        public static byte[] SeatShape(int seat, int size)
        {
            var c = new PixelCanvas(size, size);
            switch (seat)
            {
                case 0: c.Disc(0.5f, 0.5f, 0.42f, Rgba.White); break;
                case 1: c.RoundRect(0.5f, 0.5f, 0.37f, 0.37f, 0.08f, Rgba.White); break;
                case 2: c.Polygon(new List<(float, float)> { (0.5f, 0.92f), (0.95f, 0.14f), (0.05f, 0.14f) }, Rgba.White); break;
                case 3: c.Polygon(new List<(float, float)> { (0.5f, 0.96f), (0.95f, 0.5f), (0.5f, 0.04f), (0.05f, 0.5f) }, Rgba.White); break;
                default: throw new ArgumentOutOfRangeException(nameof(seat));
            }
            return c.ToRgba32();
        }
    }
}
