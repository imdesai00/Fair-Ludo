using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>
    /// Colours come from the Okabe-Ito colour-blind-safe palette, and every seat ALSO has a unique shape,
    /// so colour is never the only signal.
    /// </summary>
    public static class GreyboxStyle
    {
        public static readonly Color[] SeatColors =
        {
            new Color32(213, 94, 0, 255),    // vermillion
            new Color32(0, 114, 178, 255),   // blue
            new Color32(240, 228, 66, 255),  // yellow
            new Color32(0, 158, 115, 255)    // bluish green
        };

        public static readonly string[] SeatNames = { "Red Circle", "Blue Square", "Yellow Triangle", "Green Diamond" };

        public static readonly Color Background = new Color32(24, 26, 33, 255);
        public static readonly Color BoardPanel = new Color32(236, 232, 222, 255);
        public static readonly Color RingCell = new Color32(255, 255, 255, 255);
        public static readonly Color CenterCell = new Color32(60, 62, 72, 255);

        public static Color Tint(int seat, float towardWhite) => Color.Lerp(SeatColors[seat], Color.white, towardWhite);

        public static Sprite ShapeFor(int seat)
        {
            switch (seat)
            {
                case 0: return SpriteFactory.Circle;
                case 1: return SpriteFactory.Square;
                case 2: return SpriteFactory.Triangle;
                default: return SpriteFactory.Diamond;
            }
        }
    }
}
