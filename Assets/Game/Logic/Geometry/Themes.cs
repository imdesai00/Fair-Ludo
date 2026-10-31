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
        /// <summary>The table under the board: lighter in the middle, darker toward the edge (also the camera clear colour).</summary>
        public Rgba GroundInner, GroundOuter;
        public Rgba Slab, Field, RingCell, Yard, Mark, Ambient, Light, Shade;
        /// <summary>0 = fully lit by the sun, 1 = self-lit (neon).</summary>
        public float Glow;
        public float PadWhiten;
        public float DimWhiten;

        public Rgba Background => GroundOuter;
    }

    public static class Themes
    {
        public static readonly BoardTheme[] All =
        {
            // Bright, toy-like, the familiar Ludo feel: white track on a pale field, saturated corners, violet table.
            new BoardTheme
            {
                Name = "Classic",
                GroundInner = Rgba.FromBytes(112, 88, 220), GroundOuter = Rgba.FromBytes(34, 26, 104),
                Slab = Rgba.FromBytes(238, 240, 250), Field = Rgba.FromBytes(204, 214, 238), RingCell = Rgba.FromBytes(255, 255, 255),
                Yard = Rgba.FromBytes(255, 255, 255), Mark = Rgba.FromBytes(62, 66, 110),
                Ambient = Rgba.FromBytes(176, 176, 206), Light = Rgba.FromBytes(255, 250, 240), Shade = Rgba.FromBytes(182, 174, 218),
                Glow = 0.0f, PadWhiten = 0.0f, DimWhiten = 0.72f
            },
            new BoardTheme
            {
                Name = "Neon Night",
                GroundInner = Rgba.FromBytes(52, 24, 112), GroundOuter = Rgba.FromBytes(8, 6, 26),
                Slab = Rgba.FromBytes(30, 28, 70), Field = Rgba.FromBytes(20, 18, 50), RingCell = Rgba.FromBytes(70, 76, 146),
                Yard = Rgba.FromBytes(40, 38, 92), Mark = Rgba.FromBytes(210, 240, 255),
                Ambient = Rgba.FromBytes(70, 70, 120), Light = Rgba.FromBytes(190, 200, 255), Shade = Rgba.FromBytes(124, 110, 204),
                Glow = 0.65f, PadWhiten = 0.0f, DimWhiten = 0.55f
            },
            new BoardTheme
            {
                Name = "Garden",
                GroundInner = Rgba.FromBytes(150, 208, 116), GroundOuter = Rgba.FromBytes(54, 112, 66),
                Slab = Rgba.FromBytes(116, 168, 86), Field = Rgba.FromBytes(226, 240, 206), RingCell = Rgba.FromBytes(253, 251, 238),
                Yard = Rgba.FromBytes(250, 252, 240), Mark = Rgba.FromBytes(56, 98, 56),
                Ambient = Rgba.FromBytes(165, 190, 150), Light = Rgba.FromBytes(255, 248, 224), Shade = Rgba.FromBytes(168, 200, 192),
                Glow = 0.10f, PadWhiten = 0.12f, DimWhiten = 0.8f
            },
            new BoardTheme
            {
                Name = "Classic Wood",
                GroundInner = Rgba.FromBytes(128, 88, 54), GroundOuter = Rgba.FromBytes(50, 32, 20),
                Slab = Rgba.FromBytes(156, 104, 58), Field = Rgba.FromBytes(222, 200, 160), RingCell = Rgba.FromBytes(248, 236, 212),
                Yard = Rgba.FromBytes(252, 244, 226), Mark = Rgba.FromBytes(70, 46, 28),
                Ambient = Rgba.FromBytes(150, 130, 115), Light = Rgba.FromBytes(255, 238, 214), Shade = Rgba.FromBytes(188, 168, 204),
                Glow = 0.0f, PadWhiten = 0.22f, DimWhiten = 0.8f
            }
        };
    }
}
