using System.Collections.Generic;

namespace Ludo.Logic.Geometry
{
    /// <summary>Everything the 3D scene is made of, as engine-neutral meshes. Y is up; grid (x, y) maps to world (x, h, y).</summary>
    public static class SolidMeshes
    {
        public const float CellTop = 0.12f;
        public const float TokenRestY = 0.12f;

        /// <summary>Pawns are drawn this much bigger than their 1-cell footprint suggests: they must read at a glance on a phone.</summary>
        public const float PawnScale = 1.18f;
        public const float DiceHalf = 0.5f;

        // ------------------------------------------------------------------ board

        public static MeshData BuildBoard(BoardTheme theme, bool[] activeSeats)
        {
            var m = new MeshData();

            // Frame and the pale field the track sits on (the field shows through the gaps between squares).
            MeshBuilder.AddBeveledBox(m, new Vec3(7, -0.35f, 7), new Vec3(7.9f, 0.35f, 7.9f), 0.22f, theme.Slab);
            MeshBuilder.AddBeveledBox(m, new Vec3(7, -0.02f, 7), new Vec3(7.55f, 0.05f, 7.55f), 0.03f, theme.Field);

            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                bool on = activeSeats[seat];
                var color = Rgba.Lerp(SeatPalette.Seat[seat], Rgba.White, on ? theme.PadWhiten : theme.DimWhiten);
                var yard = on ? theme.Yard : Rgba.Lerp(theme.Yard, theme.Field, 0.45f);
                var c = BoardLayout.BaseCenter(seat);

                // The classic corner: a saturated square with a white yard set into it, and a coloured ring for each pawn.
                MeshBuilder.AddBeveledBox(m, new Vec3(c.X, 0.05f, c.Y), new Vec3(2.85f, 0.05f, 2.85f), 0.04f, color);
                MeshBuilder.AddBeveledBox(m, new Vec3(c.X, 0.06f, c.Y), new Vec3(2.25f, 0.06f, 2.25f), 0.04f, yard);
                for (int t = 0; t < Board.TokensPerSeat; t++)
                {
                    var s = BoardLayout.BaseSlot(seat, t);
                    MeshBuilder.AddCylinder(m, new Vec3(s.X, 0.12f, s.Y), 0.68f, 0.018f, 24, color);
                    MeshBuilder.AddCylinder(m, new Vec3(s.X, 0.138f, s.Y), 0.5f, 0.012f, 24, yard);
                }
            }

            for (int i = 0; i < Board.TrackLength; i++)
            {
                var p = BoardLayout.RingCell(i);
                int k = i % Board.SeatSpacing, owner = i / Board.SeatSpacing;
                Rgba color = k == 0 ? SeatPalette.Seat[owner] : theme.RingCell;
                MeshBuilder.AddBeveledBox(m, new Vec3(p.X, CellTop * 0.5f, p.Y), new Vec3(0.46f, CellTop * 0.5f, 0.46f), 0.04f, color);

                if (k == Board.StarOffset)
                    MeshBuilder.AddPrism(m, MeshBuilder.Star(p.X, p.Y, 0.34f, 0.15f), CellTop, CellTop + 0.02f, theme.Mark);
                if (k == 0)
                    MeshBuilder.AddPrism(m, SeatShape(owner, p.X, p.Y, 0.28f), CellTop, CellTop + 0.02f, Rgba.White);
            }

            for (int seat = 0; seat < Board.SeatCount; seat++)
                for (int k = 0; k < BoardLayout.ColumnLength; k++)
                {
                    var p = BoardLayout.ColumnCell(seat, k);
                    MeshBuilder.AddBeveledBox(m, new Vec3(p.X, CellTop * 0.5f, p.Y), new Vec3(0.46f, CellTop * 0.5f, 0.46f), 0.04f,
                        Rgba.Lerp(SeatPalette.Seat[seat], Rgba.White, 0.12f));
                }

            // Home: four seat-coloured wedges meeting in the middle. Seat 0's wedge is the left one; the rest are rotations.
            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                var a = BoardLayout.RotateAboutCenter(5.5f, 8.5f, seat);
                var b = BoardLayout.RotateAboutCenter(5.5f, 5.5f, seat);
                var tip = BoardLayout.RotateAboutCenter(7f, 7f, seat);
                var poly = new List<(float, float)> { (a.X, a.Y), (b.X, b.Y), (tip.X, tip.Y) };
                MeshBuilder.AddPrism(m, poly, 0f, CellTop, SeatPalette.Seat[seat]);
            }
            return m;
        }

        /// <summary>
        /// The table under the board: a big grid with a radial gradient (lighter in the middle) and faint concentric
        /// ripples, so the area around the board looks designed instead of empty. Origin = board centre, just below the frame.
        /// </summary>
        public static MeshData BuildGround(BoardTheme theme)
        {
            const int n = 40;
            const float half = 60f, y = -0.75f;
            var m = new MeshData();
            var idx = new int[(n + 1) * (n + 1)];
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float x = 7f + (i / (float)n * 2f - 1f) * half, z = 7f + (j / (float)n * 2f - 1f) * half;
                    float r = (float)System.Math.Sqrt((x - 7f) * (x - 7f) + (z - 7f) * (z - 7f));
                    float t = r / (half * 0.9f);
                    t = t > 1f ? 1f : t;
                    t = t * t * (3f - 2f * t);                                           // smoothstep
                    float ripple = 1f + 0.05f * (float)System.Math.Sin(r * 0.75f) * (1f - t * 0.6f);
                    var c = Rgba.Lerp(theme.GroundInner, theme.GroundOuter, t);
                    idx[j * (n + 1) + i] = m.AddVertex(new Vec3(x, y, z), Vec3.Up, new Rgba(c.R * ripple, c.G * ripple, c.B * ripple, 1f));
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = idx[j * (n + 1) + i], b = idx[j * (n + 1) + i + 1], c2 = idx[(j + 1) * (n + 1) + i + 1], d = idx[(j + 1) * (n + 1) + i];
                    // Up-facing under Unity's rule: cross(b - a, c - a) must point +Y.
                    m.AddTriangle(a, d, c2);
                    m.AddTriangle(a, c2, b);
                }
            return m;
        }

        public static List<(float x, float z)> SeatShape(int seat, float cx, float cz, float size)
        {
            switch (seat)
            {
                case 0: return MeshBuilder.RegularPolygon(cx, cz, size, 16);
                case 1: return MeshBuilder.RegularPolygon(cx, cz, size * 1.3f, 4, (float)System.Math.PI / 4f);
                case 2: return MeshBuilder.RegularPolygon(cx, cz, size * 1.15f, 3, (float)System.Math.PI / 2f);
                default: return MeshBuilder.RegularPolygon(cx, cz, size * 1.25f, 4, 0f);
            }
        }

        // ------------------------------------------------------------------ pawns

        /// <summary>Chunky toy pawn, origin at the base centre. The ornament on top is unique per seat (sphere / cube / pyramid / gem).</summary>
        public static MeshData BuildToken(int seat)
        {
            var m = new MeshData();
            Rgba body = SeatPalette.Seat[seat];
            Rgba foot = body.Darker(0.30f);
            Rgba accent = body.Lighter(0.28f);

            var profile = new List<ProfilePoint>
            {
                new ProfilePoint(0.00f, 0.00f, foot),
                new ProfilePoint(0.44f, 0.00f, foot),
                new ProfilePoint(0.48f, 0.05f, foot),
                new ProfilePoint(0.48f, 0.16f, body),
                new ProfilePoint(0.40f, 0.25f, body),
                new ProfilePoint(0.28f, 0.34f, body),
                new ProfilePoint(0.25f, 0.46f, body),
                new ProfilePoint(0.31f, 0.54f, accent),
                new ProfilePoint(0.31f, 0.58f, accent),
                new ProfilePoint(0.20f, 0.62f, accent),
                new ProfilePoint(0.00f, 0.62f, accent)
            };
            MeshBuilder.AddLathe(m, Vec3.Zero, profile, 20);

            switch (seat)
            {
                case 0: MeshBuilder.AddSphere(m, new Vec3(0, 0.86f, 0), 0.25f, 8, 14, accent); break;
                case 1: MeshBuilder.AddBeveledBox(m, new Vec3(0, 0.85f, 0), new Vec3(0.21f, 0.21f, 0.21f), 0.05f, accent); break;
                case 2: MeshBuilder.AddPyramid(m, new Vec3(0, 0.62f, 0), 0.32f, 0.52f, 3, accent); break;
                default: MeshBuilder.AddOctahedron(m, new Vec3(0, 0.88f, 0), 0.24f, 0.30f, 0.24f, accent); break;
            }
            return m;
        }

        /// <summary>Flat glow disc that sits under a token when it is a legal choice.</summary>
        public static MeshData BuildHalo()
        {
            var m = new MeshData();
            MeshBuilder.AddCylinder(m, new Vec3(0, 0, 0), 0.78f, 0.01f, 28, Rgba.White);
            return m;
        }

        // ------------------------------------------------------------------ dice

        public static MeshData BuildDice()
        {
            var m = new MeshData();
            var ivory = Rgba.FromBytes(250, 246, 235);
            MeshBuilder.AddBeveledBox(m, Vec3.Zero, new Vec3(DiceHalf, DiceHalf, DiceHalf), 0.10f, ivory);

            for (int value = 1; value <= 6; value++)
            {
                Vec3 n = DiceModel.FaceNormal(value);
                Rgba pip = value == 1 ? Rgba.FromBytes(200, 40, 40) : Rgba.FromBytes(30, 30, 40);
                foreach (var pos in DiceModel.PipPositions(value, DiceHalf - 0.004f, 0.24f))
                    AddDisc(m, pos, n, 0.085f, 0.02f, 12, pip);
            }
            return m;
        }

        /// <summary>A small raised disc lying on a surface with normal <paramref name="n"/>.</summary>
        public static void AddDisc(MeshData m, Vec3 center, Vec3 n, float radius, float height, int sides, Rgba color)
        {
            DiceModel.FaceTangents(n, out Vec3 u, out Vec3 v);
            Vec3 top = center + n * height;
            for (int i = 0; i < sides; i++)
            {
                double a0 = i * 2.0 * System.Math.PI / sides, a1 = (i + 1) * 2.0 * System.Math.PI / sides;
                Vec3 r0 = u * (float)System.Math.Cos(a0) + v * (float)System.Math.Sin(a0);
                Vec3 r1 = u * (float)System.Math.Cos(a1) + v * (float)System.Math.Sin(a1);
                Vec3 b0 = center + r0 * radius, b1 = center + r1 * radius;
                Vec3 t0 = top + r0 * radius, t1 = top + r1 * radius;
                m.AddOrientedTriangle(top, t0, t1, n, color);
                m.AddOrientedQuad(b0, b1, t1, t0, (r0 + r1), color);
            }
        }


        // ------------------------------------------------------------------ celebration props

        /// <summary>Gold crown, origin at the centre of its base, about 1.04 wide and 0.7 tall.</summary>
        public static MeshData BuildCrown()
        {
            var m = new MeshData();
            var gold = Rgba.FromBytes(255, 205, 60);
            var rim = Rgba.FromBytes(255, 232, 130);
            var band = new List<ProfilePoint>
            {
                new ProfilePoint(0.44f, 0.00f, rim), new ProfilePoint(0.50f, 0.00f, rim),
                new ProfilePoint(0.52f, 0.04f, gold), new ProfilePoint(0.52f, 0.22f, gold),
                new ProfilePoint(0.50f, 0.26f, rim), new ProfilePoint(0.44f, 0.26f, rim),
                new ProfilePoint(0.42f, 0.22f, gold), new ProfilePoint(0.42f, 0.04f, gold),
                new ProfilePoint(0.44f, 0.00f, rim)
            };
            MeshBuilder.AddLathe(m, Vec3.Zero, band, 24);

            for (int i = 0; i < 5; i++)
            {
                double a = i * 2.0 * System.Math.PI / 5;
                float x = 0.40f * (float)System.Math.Cos(a), z = 0.40f * (float)System.Math.Sin(a);
                MeshBuilder.AddPyramid(m, new Vec3(x, 0.22f, z), 0.13f, 0.42f, 4, gold);
                MeshBuilder.AddSphere(m, new Vec3(x, 0.68f, z), 0.07f, 5, 8, Rgba.FromBytes(250, 250, 250));
            }
            return m;
        }

        /// <summary>Winners' stage: floor slab plus four blocks at <see cref="PodiumLayout"/> slots. Origin = stage centre at floor level.</summary>
        public static MeshData BuildPodium()
        {
            var m = new MeshData();
            MeshBuilder.AddBeveledBox(m, new Vec3(PodiumLayout.CenterX, -0.3f, 0f), new Vec3(6.6f, 0.3f, 2.8f), 0.2f, Rgba.FromBytes(96, 84, 120));
            Rgba[] colors =
            {
                Rgba.FromBytes(255, 205, 60),   // gold
                Rgba.FromBytes(205, 212, 225),  // silver
                Rgba.FromBytes(205, 127, 70),   // bronze
                Rgba.FromBytes(150, 120, 90)    // wood
            };
            for (int rank = 1; rank <= PodiumLayout.Slots; rank++)
            {
                PodiumLayout.Slot(rank, out float x, out float h);
                MeshBuilder.AddBeveledBox(m, new Vec3(x, h * 0.5f, 0f), new Vec3(1.0f, h * 0.5f, 1.0f), 0.12f, colors[rank - 1]);
            }
            return m;
        }

        /// <summary>Flat 4-point sparkle star for the "bonk" stars.</summary>
        public static MeshData BuildStarPiece()
        {
            var m = new MeshData();
            MeshBuilder.AddPrism(m, MeshBuilder.Star(0f, 0f, 0.5f, 0.2f, 4), 0f, 0.12f, Rgba.White);
            return m;
        }

        /// <summary>Thin confetti chip.</summary>
        public static MeshData BuildConfettiPiece()
        {
            var m = new MeshData();
            var rect = new List<(float, float)> { (-0.5f, -0.25f), (0.5f, -0.25f), (0.5f, 0.25f), (-0.5f, 0.25f) };
            MeshBuilder.AddPrism(m, rect, 0f, 0.06f, Rgba.White);
            return m;
        }


        /// <summary>Thin square frame that hugs a base pad: the "it's your turn" marker. Origin = pad centre, floor level.</summary>
        public static MeshData BuildTurnFrame()
        {
            var m = new MeshData();
            const float outer = 3.05f, thick = 0.16f, h = 0.05f;
            float mid = outer - thick * 0.5f;
            var white = Rgba.White;
            MeshBuilder.AddBox(m, new Vec3(0f, h, -mid), new Vec3(outer, h, thick * 0.5f), white);
            MeshBuilder.AddBox(m, new Vec3(0f, h, mid), new Vec3(outer, h, thick * 0.5f), white);
            MeshBuilder.AddBox(m, new Vec3(-mid, h, 0f), new Vec3(thick * 0.5f, h, outer - thick), white);
            MeshBuilder.AddBox(m, new Vec3(mid, h, 0f), new Vec3(thick * 0.5f, h, outer - thick), white);
            return m;
        }

        // ------------------------------------------------------------------ ambient motes

        public static MeshData BuildMote()
        {
            var m = new MeshData();
            MeshBuilder.AddOctahedron(m, Vec3.Zero, 0.5f, 0.5f, 0.5f, Rgba.White);
            return m;
        }
    }
}
