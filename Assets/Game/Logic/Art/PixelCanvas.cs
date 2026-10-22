using System;
using System.Collections.Generic;
using Ludo.Logic.Geometry;

namespace Ludo.Logic.Art
{
    /// <summary>
    /// A tiny anti-aliased vector rasteriser (signed-distance shapes composited "over"). Coordinates are
    /// normalised: (0,0) bottom-left, (1,1) top-right, so art is resolution-independent. Output is straight-alpha RGBA,
    /// bottom row first - exactly the layout Unity's Texture2D.SetPixels32 expects.
    /// </summary>
    public sealed class PixelCanvas
    {
        public int Width { get; }
        public int Height { get; }
        readonly float[] pr, pg, pb, pa; // premultiplied

        public PixelCanvas(int width, int height)
        {
            Width = width; Height = height;
            pr = new float[width * height]; pg = new float[width * height];
            pb = new float[width * height]; pa = new float[width * height];
        }

        /// <summary>Paints wherever sdf (in canvas-normalised units, negative = inside) is below zero, with 1px anti-aliasing.</summary>
        public void Fill(Func<float, float, float> sdf, Rgba color, float minU = 0f, float minV = 0f, float maxU = 1f, float maxV = 1f)
        {
            int x0 = Math.Max(0, (int)Math.Floor(minU * Width) - 1), x1 = Math.Min(Width - 1, (int)Math.Ceiling(maxU * Width) + 1);
            int y0 = Math.Max(0, (int)Math.Floor(minV * Height) - 1), y1 = Math.Min(Height - 1, (int)Math.Ceiling(maxV * Height) + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float u = (x + 0.5f) / Width, v = (y + 0.5f) / Height;
                    float cover = 0.5f - sdf(u, v) * Width;
                    if (cover <= 0f) continue;
                    if (cover > 1f) cover = 1f;
                    float a = cover * color.A;
                    int i = y * Width + x;
                    float inv = 1f - a;
                    pr[i] = color.R * a + pr[i] * inv;
                    pg[i] = color.G * a + pg[i] * inv;
                    pb[i] = color.B * a + pb[i] * inv;
                    pa[i] = a + pa[i] * inv;
                }
        }

        // ------------------------------------------------------------------ shapes

        static float Len(float x, float y) => (float)Math.Sqrt(x * x + y * y);

        public void Disc(float cx, float cy, float r, Rgba c) =>
            Fill((u, v) => Len(u - cx, v - cy) - r, c, cx - r, cy - r, cx + r, cy + r);

        public void Ellipse(float cx, float cy, float rx, float ry, Rgba c) =>
            Fill((u, v) => (Len((u - cx) / rx, (v - cy) / ry) - 1f) * Math.Min(rx, ry), c, cx - rx, cy - ry, cx + rx, cy + ry);

        public void RoundRect(float cx, float cy, float hx, float hy, float radius, Rgba c) =>
            Fill((u, v) =>
            {
                float qx = Math.Abs(u - cx) - (hx - radius), qy = Math.Abs(v - cy) - (hy - radius);
                return Len(Math.Max(qx, 0f), Math.Max(qy, 0f)) + Math.Min(Math.Max(qx, qy), 0f) - radius;
            }, c, cx - hx, cy - hy, cx + hx, cy + hy);

        public void Capsule(float ax, float ay, float bx, float by, float radius, Rgba c) =>
            Fill((u, v) => SegmentDistance(u, v, ax, ay, bx, by) - radius, c,
                Math.Min(ax, bx) - radius, Math.Min(ay, by) - radius, Math.Max(ax, bx) + radius, Math.Max(ay, by) + radius);

        static float SegmentDistance(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float len2 = dx * dx + dy * dy;
            float t = len2 < 1e-12f ? 0f : ((px - ax) * dx + (py - ay) * dy) / len2;
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return Len(px - (ax + dx * t), py - (ay + dy * t));
        }

        public void Polyline(IList<(float x, float y)> pts, float radius, Rgba c)
        {
            for (int i = 0; i + 1 < pts.Count; i++) Capsule(pts[i].x, pts[i].y, pts[i + 1].x, pts[i + 1].y, radius, c);
        }

        /// <summary>A circular arc from angle a0 to a1 (radians, counter-clockwise from +x).</summary>
        public void Arc(float cx, float cy, float r, float a0, float a1, float radius, Rgba c, int steps = 14)
        {
            var pts = new List<(float, float)>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                float a = a0 + (a1 - a0) * i / steps;
                pts.Add((cx + r * (float)Math.Cos(a), cy + r * (float)Math.Sin(a)));
            }
            Polyline(pts, radius, c);
        }

        /// <summary>Heart centred on (cx, cy), roughly <paramref name="size"/> tall. Pointing down.</summary>
        public void Heart(float cx, float cy, float size, Rgba c) =>
            Fill((u, v) =>
            {
                // iq's exact heart SDF, in a space where the heart spans x in [-0.5,0.5], y in [0,1].
                float px = Math.Abs((u - cx) / size), py = (v - cy) / size + 0.5f;
                float d;
                if (py + px > 1f)
                    d = Len(px - 0.25f, py - 0.75f) - (float)Math.Sqrt(2.0) / 4f;
                else
                {
                    float m = 0.5f * Math.Max(px + py, 0f);
                    float d1 = px * px + (py - 1f) * (py - 1f);
                    float d2 = (px - m) * (px - m) + (py - m) * (py - m);
                    d = (float)Math.Sqrt(Math.Min(d1, d2)) * Math.Sign(px - py);
                }
                return d * size;
            }, c, cx - size, cy - size, cx + size, cy + size);

        public void Star(float cx, float cy, float outer, float inner, Rgba c, int points = 4)
        {
            var poly = new List<(float x, float y)>();
            for (int i = 0; i < points * 2; i++)
            {
                double a = Math.PI / 2 + i * Math.PI / points;
                float r = i % 2 == 0 ? outer : inner;
                poly.Add((cx + r * (float)Math.Cos(a), cy + r * (float)Math.Sin(a)));
            }
            Polygon(poly, c);
        }

        /// <summary>Filled polygon (any simple polygon, convex or not), anti-aliased.</summary>
        public void Polygon(IList<(float x, float y)> poly, Rgba c)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in poly) { minX = Math.Min(minX, p.x); minY = Math.Min(minY, p.y); maxX = Math.Max(maxX, p.x); maxY = Math.Max(maxY, p.y); }
            Fill((u, v) =>
            {
                // distance to the polygon edges, signed by inside/outside (even-odd).
                float best = float.MaxValue; bool inside = false;
                for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                {
                    best = Math.Min(best, SegmentDistance(u, v, poly[j].x, poly[j].y, poly[i].x, poly[i].y));
                    if ((poly[i].y > v) != (poly[j].y > v) && u < (poly[j].x - poly[i].x) * (v - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
                }
                return inside ? -best : best;
            }, c, minX, minY, maxX, maxY);
        }

        // ------------------------------------------------------------------ output

        public byte[] ToRgba32()
        {
            var bytes = new byte[Width * Height * 4];
            for (int i = 0; i < Width * Height; i++)
            {
                float a = pa[i];
                float r = a > 1e-6f ? pr[i] / a : 0f, g = a > 1e-6f ? pg[i] / a : 0f, b = a > 1e-6f ? pb[i] / a : 0f;
                bytes[i * 4] = ToByte(r); bytes[i * 4 + 1] = ToByte(g); bytes[i * 4 + 2] = ToByte(b); bytes[i * 4 + 3] = ToByte(a);
            }
            return bytes;
        }

        static byte ToByte(float v) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(v * 255f)));
    }
}
