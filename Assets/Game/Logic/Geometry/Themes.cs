namespace Ludo.Logic.Geometry
{
    /// <summary>Colour-blind-safe seat colours (Okabe-Ito). Shapes carry the other half of the signal.</summary>
    public static class SeatPalette
    {
        public static readonly Rgba[] Seat =
        {
            Rgba.FromBytes(213, 94, 0),     // vermillion
            Rgba.FromBytes(0, 114, 178),    // blue
            Rgba.FromBytes(240, 228, 66),   // yellow
            Rgba.FromBytes(0, 158, 115)     // bluish green
        };
    }

    public sealed class BoardTheme
    {
        public string Name;
        public Rgba Background, Slab, RingCell, Mark, Ambient, Light, Shade;
        /// <summary>0 = fully lit by the sun, 1 = self-lit (neon).</summary>
        public float Glow;
        public float PadWhiten;
        public float DimWhiten;
    }

    public static class Themes
    {
        public static readonly BoardTheme[] All =
        {
            new BoardTheme
            {
                Name = "Classic Wood",
                Background = Rgba.FromBytes(58, 38, 26),
                Slab = Rgba.FromBytes(120, 78, 44),
                RingCell = Rgba.FromBytes(244, 232, 205),
                Mark = Rgba.FromBytes(70, 46, 28),
                Ambient = Rgba.FromBytes(150, 130, 115),
                Light = Rgba.FromBytes(255, 238, 214),
                Shade = Rgba.FromBytes(188, 168, 204),
                Glow = 0.0f, PadWhiten = 0.40f, DimWhiten = 0.80f
            },
            new BoardTheme
            {
                Name = "Neon Night",
                Background = Rgba.FromBytes(8, 8, 22),
                Slab = Rgba.FromBytes(22, 20, 48),
                RingCell = Rgba.FromBytes(70, 74, 130),
                Mark = Rgba.FromBytes(210, 240, 255),
                Ambient = Rgba.FromBytes(70, 70, 120),
                Light = Rgba.FromBytes(190, 200, 255),
                Shade = Rgba.FromBytes(120, 108, 200),
                Glow = 0.65f, PadWhiten = 0.0f, DimWhiten = 0.55f
            },
            new BoardTheme
            {
                Name = "Garden",
                Background = Rgba.FromBytes(120, 176, 110),
                Slab = Rgba.FromBytes(88, 138, 72),
                RingCell = Rgba.FromBytes(250, 246, 226),
                Mark = Rgba.FromBytes(56, 98, 56),
                Ambient = Rgba.FromBytes(165, 190, 150),
                Light = Rgba.FromBytes(255, 248, 224),
                Shade = Rgba.FromBytes(168, 200, 192),
                Glow = 0.10f, PadWhiten = 0.45f, DimWhiten = 0.82f
            }
        };
    }
}
