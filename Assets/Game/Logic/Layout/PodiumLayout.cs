namespace Ludo.Logic
{
    /// <summary>Where each finishing rank stands on the winners' podium (x offset from stage centre, block height).</summary>
    public static class PodiumLayout
    {
        public const int Slots = 4;

        public static void Slot(int rank, out float x, out float height)
        {
            switch (rank)
            {
                case 1: x = 0f; height = 1.6f; break;
                case 2: x = -2.4f; height = 1.1f; break;
                case 3: x = 2.4f; height = 0.8f; break;
                case 4: x = 4.8f; height = 0.5f; break;
                default: throw new System.ArgumentOutOfRangeException(nameof(rank));
            }
        }

        public const float BlockHalfWidth = 1.0f;

        /// <summary>World-x extent of all four blocks, relative to the stage origin.</summary>
        public const float MinX = -2.4f - BlockHalfWidth;
        public const float MaxX = 4.8f + BlockHalfWidth;

        /// <summary>Camera zoom (fraction of the board-fit distance) that frames the whole podium with a margin. Verified by a projection test.</summary>
        public const float CameraZoom = 0.66f;

        /// <summary>A low camera angle so the different block heights actually read as a podium.</summary>
        public const float CameraPitch = 28f;

        /// <summary>Stage centre in x, so the camera frames all four blocks.</summary>
        public const float CenterX = 1.2f;
    }
}
