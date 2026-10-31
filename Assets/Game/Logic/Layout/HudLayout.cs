using System;
using Ludo.Logic.Geometry;

namespace Ludo.Logic
{
    /// <summary>
    /// Where the in-match HUD goes on screen, as pure arithmetic so it can be tested for every phone shape.
    /// The four player cards sit just outside the board in the matching screen corners.
    /// </summary>
    public static class HudLayout
    {
        // canvas units (the UI is authored for 1080 x 1920 and scaled with match = 0.5)
        public const float ReferenceWidth = 1080f, ReferenceHeight = 1920f;
        public const float CardHeight = 196f;
        public const float CardGap = 26f;
        /// <summary>Height reserved at the top for the pause / banner / emote bar.</summary>
        public const float TopBar = 150f;
        /// <summary>Space kept free at the very bottom (gesture bar, shadow of the cards).</summary>
        public const float BottomMargin = 24f;

        /// <summary>Canvas height in canvas units for a screen of the given pixel size (CanvasScaler, match width-or-height = 0.5).</summary>
        public static float CanvasHeight(float screenWidth, float screenHeight)
        {
            float scale = (float)Math.Sqrt((screenWidth / ReferenceWidth) * (screenHeight / ReferenceHeight));
            return screenHeight / scale;
        }

        /// <summary>The board frame's top and bottom edges as fractions of the screen height (0 = bottom, 1 = top), overview camera.</summary>
        public static void BoardEdges(float aspect, out float top, out float bottom)
        {
            var pose = CameraFraming.ForSeat(aspect, 0, CameraFraming.FocusStyle.None);
            float hi = -9f, lo = 9f;
            foreach (float x in new[] { -0.9f, 14.9f })
                foreach (float z in new[] { -0.9f, 14.9f })
                    if (CameraFraming.Project(pose, aspect, x, 0f, z, out _, out float ny)) { hi = Math.Max(hi, ny); lo = Math.Min(lo, ny); }
            top = (hi + 1f) * 0.5f;
            bottom = (lo + 1f) * 0.5f;
        }

        /// <summary>The vertical extent of the top-row and bottom-row cards, as screen fractions.</summary>
        public static void CardBands(float screenWidth, float screenHeight, out float topRowMin, out float topRowMax, out float bottomRowMin, out float bottomRowMax)
        {
            BoardEdges(screenWidth / screenHeight, out float top, out float bottom);
            float canvas = CanvasHeight(screenWidth, screenHeight);
            float card = CardHeight / canvas, gap = CardGap / canvas;
            topRowMin = top + gap; topRowMax = topRowMin + card;
            bottomRowMax = bottom - gap; bottomRowMin = bottomRowMax - card;
        }
    }
}
