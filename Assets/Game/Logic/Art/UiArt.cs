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
