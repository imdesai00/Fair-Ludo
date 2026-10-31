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
        public const float PitchDegrees = 74f;

        /// <summary>The board's outermost cell corners must sit inside this fraction of the screen half-width.</summary>
        public const float TargetNdc = 0.96f;

        static readonly float[] CornerCoords = { -0.5f, 14.5f };

        /// <summary>
        /// Pose looking at (focusX, focusZ) from <paramref name="distance"/> away, tilted by <see cref="PitchDegrees"/>.
        /// </summary>
        public static CameraPose PoseAt(float focusX, float focusZ, float distance, float pitchDegrees = PitchDegrees)
        {
            float pitch = (float)(pitchDegrees * Math.PI / 180.0);
            var look = new Vec3(focusX, 0f, focusZ);
            // Camera sits south of (below, on screen) the target and looks north (+Z) and down.
            var pos = look + new Vec3(0f, (float)Math.Sin(pitch), -(float)Math.Cos(pitch)) * distance;
            return new CameraPose(pos, look);
        }

        /// <summary>
        /// Distance at which the whole board fits the screen WIDTH. Perspective makes the near edge of a tilted board
        /// wider on screen than its centre, so this is solved against the near corners, not the centre line.
        /// </summary>
        public static float FitDistance(float aspect)
        {
            float tanHalfH = (float)Math.Tan(VerticalFovDegrees * Math.PI / 360.0) * Math.Max(aspect, 0.1f);
            float d = (BoardWidth * 0.5f) / tanHalfH;
            for (int i = 0; i < 6; i++)
            {
                var pose = PoseAt(7f, 7f, d);
                float worst = 0f;
                foreach (float x in CornerCoords)
                    foreach (float z in CornerCoords)
                        if (Project(pose, aspect, x, 0.12f, z, out float nx, out _)) worst = Math.Max(worst, Math.Abs(nx));
                if (worst < 1e-4f) break;
                d *= worst / TargetNdc;
            }

            // Squarer screens (tablets) have less spare height: back off until the board leaves room for the HUD cards.
            float maxFraction = HudLayout.MaxBoardFraction(aspect);
            for (int i = 0; i < 8; i++)
            {
                float extent = BoardScreenExtent(aspect, d);
                if (extent <= maxFraction) break;
                d *= extent / maxFraction;
            }
            return d;
        }

        /// <summary>Share of the screen height covered by the board frame when viewed from <paramref name="distance"/> (overview camera).</summary>
        public static float BoardScreenExtent(float aspect, float distance)
        {
            var pose = PoseAt(7f, 7f, distance);
            float hi = -9f, lo = 9f;
            foreach (float x in new[] { -0.9f, 14.9f })
                foreach (float z in new[] { -0.9f, 14.9f })
                    if (Project(pose, aspect, x, 0f, z, out _, out float ny)) { hi = Math.Max(hi, ny); lo = Math.Min(lo, ny); }
            return (hi - lo) * 0.5f;
        }

        /// <param name="zoom">1 = the whole board just fits the width; below 1 moves closer (and clips the edges).</param>
        public static CameraPose Compute(float aspect, float focusX, float focusZ, float zoom, float pitchDegrees = PitchDegrees) =>
            PoseAt(focusX, focusZ, FitDistance(aspect) * zoom, pitchDegrees);

        /// <summary>Projects a world point to normalised device coordinates (-1..1 on screen) for a pose. Returns false when behind the camera.</summary>
        public static bool Project(CameraPose pose, float aspect, float x, float y, float z, out float ndcX, out float ndcY)
        {
            ndcX = ndcY = 0f;
            Vec3 f = (pose.LookAt - pose.Position).Normalized;
            Vec3 right = Vec3.Cross(Vec3.Up, f).Normalized;     // Unity is left-handed
            Vec3 up = Vec3.Cross(f, right);
            Vec3 rel = new Vec3(x, y, z) - pose.Position;
            float depth = Vec3.Dot(rel, f);
            if (depth <= 0.01f) return false;

            float tanHalf = (float)Math.Tan(VerticalFovDegrees * Math.PI / 360.0);
            ndcX = Vec3.Dot(rel, right) / (depth * tanHalf * Math.Max(aspect, 0.1f));
            ndcY = Vec3.Dot(rel, up) / (depth * tanHalf);
            return true;
        }

        /// <summary>How the camera reacts to whose turn it is.</summary>
        public enum FocusStyle
        {
            /// <summary>Always the full-board overview.</summary>
            None = 0,
            /// <summary>A small pan toward the active corner. Mathematically guaranteed never to push a board square off-screen.</summary>
            Gentle = 1,
            /// <summary>Real zoom toward the active corner. Looks dramatic but crops the far side of the board on a portrait phone.</summary>
            Zoom = 2
        }

        public const float GentlePullX = 0.06f;
        public const float ZoomPull = 0.25f;
        public const float ZoomFactor = 0.92f;

        public static CameraPose ForSeat(float aspect, int seat, FocusStyle style)
        {
            const float c = 7f;
            if (style == FocusStyle.None) return Compute(aspect, c, c, 1f);
            var b = BoardLayout.BaseCenter(seat);
            if (style == FocusStyle.Gentle) return Compute(aspect, c + (b.X - c) * GentlePullX, c, 1f);
            return Compute(aspect, c + (b.X - c) * ZoomPull, c + (b.Y - c) * ZoomPull, ZoomFactor);
        }

    }
}
