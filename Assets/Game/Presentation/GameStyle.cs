using Ludo.Logic.Geometry;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>
    /// Seat colours come from the Okabe-Ito colour-blind-safe palette (defined in Ludo.Logic so meshes can use it),
    /// and every seat ALSO has a unique shape (token ornament + start-square mark), so colour is never the only signal.
    /// </summary>
    public static class GameStyle
    {
        public static readonly Color[] SeatColors =
        {
            MeshConvert.ToColor(SeatPalette.Seat[0]),
            MeshConvert.ToColor(SeatPalette.Seat[1]),
            MeshConvert.ToColor(SeatPalette.Seat[2]),
            MeshConvert.ToColor(SeatPalette.Seat[3])
        };

        public static readonly string[] SeatNames = { "Red Circle", "Blue Square", "Yellow Triangle", "Green Diamond" };
    }
}
