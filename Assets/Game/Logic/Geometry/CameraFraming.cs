using System;

namespace Ludo.Logic.Geometry
{
    public readonly struct CameraPose
    {
        public readonly Vec3 Position;
        public readonly Vec3 LookAt;
        public CameraPose(Vec3 position, Vec3 lookAt) { Position = position; LookAt = lookAt; }
    }

    /// <summary>Where the tilted perspective camera should sit. Pure maths: no Cinemachine, no Unity.</summary>
    public static class CameraFraming
    {
        public const float BoardWidth = 15.6f;
        public const float VerticalFovDegrees = 48f;
        public const float PitchDegrees = 58f;
        public const float Margin = 1.06f;

        /// <summary>
        /// <paramref name="focusAmount"/> 0 = whole board centred; 1 = fully shifted onto the seat's corner.
        /// <paramref name="zoom"/> 1 = fit board width; &lt;1 moves closer.
        /// </summary>
        public static CameraPose Compute(float aspect, float focusX, float focusZ, float zoom)
        {
            float halfV = (float)(VerticalFovDegrees * Math.PI / 360.0);
            float tanHalfH = (float)Math.Tan(halfV) * Math.Max(aspect, 0.1f);
            float distance = (BoardWidth * Margin * 0.5f) / tanHalfH * zoom;

            float pitch = (float)(PitchDegrees * Math.PI / 180.0);
            var look = new Vec3(focusX, 0f, focusZ);
            // Camera sits south of (below, on screen) the target and looks north (+Z) and down.
            var pos = look + new Vec3(0f, (float)Math.Sin(pitch), -(float)Math.Cos(pitch)) * distance;
            return new CameraPose(pos, look);
        }

        /// <summary>Overview = board centre. Focus = pulled a quarter of the way toward the seat's base, slightly closer.</summary>
        public static CameraPose ForSeat(float aspect, int seat, bool focus)
        {
            if (!focus) return Compute(aspect, BoardLayout7, BoardLayout7, 1f);
            var b = BoardLayout.BaseCenter(seat);
            const float pull = 0.25f;
            return Compute(aspect, BoardLayout7 + (b.X - BoardLayout7) * pull, BoardLayout7 + (b.Y - BoardLayout7) * pull, 0.9f);
        }

        const float BoardLayout7 = 7f;
    }
}
