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

        /// <summary>Stage centre in x, so the camera frames all four blocks.</summary>
        public const float CenterX = 1.2f;
    }
}
