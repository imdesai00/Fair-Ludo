using System;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>Procedural 1-unit white sprites (anti-aliased), so the greybox needs no art assets and no shaders.</summary>
    public static class SpriteFactory
    {
        const int Size = 64;

        static Sprite square, circle, triangle, diamond, ring;

        public static Sprite Square => square != null ? square : (square = Make(Sdf.Square));
        public static Sprite Circle => circle != null ? circle : (circle = Make(Sdf.Circle));
        public static Sprite Triangle => triangle != null ? triangle : (triangle = Make(Sdf.Triangle));
        public static Sprite Diamond => diamond != null ? diamond : (diamond = Make(Sdf.Diamond));
        public static Sprite Ring => ring != null ? ring : (ring = Make(Sdf.Ring));

        static class Sdf
        {
            // All take u,v in [-1,1] and return signed distance in the same units (negative = inside).
            public static float Circle(float u, float v) => Mathf.Sqrt(u * u + v * v) - 0.92f;
            public static float Square(float u, float v) => Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) - 0.92f;
            public static float Diamond(float u, float v) => (Mathf.Abs(u) + Mathf.Abs(v) - 1.3f) / 1.4142f;
            public static float Ring(float u, float v) => Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 0.84f) - 0.09f;

            public static float Triangle(float u, float v)
            {
                // apex (0, 0.95), base y = -0.7, half-base 0.95
                float edge = (1.65f * Mathf.Abs(u) + 0.95f * (v - 0.95f)) / 1.904f;
                float bottom = -0.7f - v;
                return Mathf.Max(edge, bottom);
            }
        }

        static Sprite Make(Func<float, float, float> sdf)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[Size * Size];
            float pxPerUnit = Size / 2f; // sdf units -> pixels
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size * 2f - 1f;
                    float v = (y + 0.5f) / Size * 2f - 1f;
                    float d = sdf(u, v) * pxPerUnit;
                    byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255f);
                    pixels[y * Size + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size); // 1 world unit across
        }
    }
}
