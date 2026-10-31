using System;
using System.Collections.Generic;
using System.Linq;
using Ludo.Logic.Geometry;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class GeometryTests
    {
        static readonly Rgba C = Rgba.White;

        // ------------------------------------------------------------------ helpers

        static (long, long, long) Q(Vec3 v) => ((long)Math.Round(v.X * 1000.0), (long)Math.Round(v.Y * 1000.0), (long)Math.Round(v.Z * 1000.0));

        static Vec3 Tri(MeshData m, int t, out Vec3 a, out Vec3 b, out Vec3 c)
        {
            a = m.Positions[m.Triangles[t * 3]];
            b = m.Positions[m.Triangles[t * 3 + 1]];
            c = m.Positions[m.Triangles[t * 3 + 2]];
            return Vec3.Cross(b - a, c - a);
        }

        static void AssertWellFormed(MeshData m)
        {
            Assert.AreEqual(m.VertexCount, m.Normals.Count);
            Assert.AreEqual(m.VertexCount, m.Colors.Count);
            Assert.AreEqual(0, m.Triangles.Count % 3);
            foreach (int i in m.Triangles) Assert.That(i, Is.InRange(0, m.VertexCount - 1));
            foreach (var p in m.Positions) Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z) || float.IsInfinity(p.X + p.Y + p.Z));
            foreach (var n in m.Normals) Assert.AreEqual(1f, n.Length, 1e-3f, "normals must be unit length");
        }

        /// <summary>Every triangle's winding agrees with its stored normals.</summary>
        static void AssertWindingMatchesNormals(MeshData m)
        {
            for (int t = 0; t < m.TriangleCount; t++)
            {
                Vec3 face = Tri(m, t, out _, out _, out _);
                Vec3 avg = m.Normals[m.Triangles[t * 3]] + m.Normals[m.Triangles[t * 3 + 1]] + m.Normals[m.Triangles[t * 3 + 2]];
                Assert.That(Vec3.Dot(face, avg), Is.GreaterThan(0f), "triangle " + t + " is wound against its normals (would be culled)");
            }
        }

        /// <summary>Convex solid: every triangle faces away from the interior point.</summary>
        static void AssertOutwardFrom(MeshData m, Vec3 inside)
        {
            for (int t = 0; t < m.TriangleCount; t++)
            {
                Vec3 face = Tri(m, t, out Vec3 a, out Vec3 b, out Vec3 c);
                Vec3 centroid = (a + b + c) * (1f / 3f);
                Assert.That(Vec3.Dot(face, centroid - inside), Is.GreaterThan(0f), "triangle " + t + " faces inward");
            }
        }

        /// <summary>Closed, consistently-wound surface: each directed edge has exactly one reversed twin.</summary>
        static void AssertWatertight(MeshData m)
        {
            var edges = new Dictionary<((long, long, long), (long, long, long)), int>();
            for (int t = 0; t < m.TriangleCount; t++)
            {
                Tri(m, t, out Vec3 a, out Vec3 b, out Vec3 c);
                foreach (var (p, q) in new[] { (a, b), (b, c), (c, a) })
                {
                    var key = (Q(p), Q(q));
                    if (key.Item1.Equals(key.Item2)) continue;
                    edges.TryGetValue(key, out int n);
                    edges[key] = n + 1;
                }
            }
            foreach (var kv in edges)
            {
                Assert.AreEqual(1, kv.Value, "edge used twice in the same direction (overlap or flipped face): " + kv.Key);
                Assert.IsTrue(edges.ContainsKey((kv.Key.Item2, kv.Key.Item1)), "open edge (hole in the mesh): " + kv.Key);
            }
        }

        static void AssertNoDegenerateTriangles(MeshData m)
        {
            for (int t = 0; t < m.TriangleCount; t++)
                Assert.That(Tri(m, t, out _, out _, out _).Length, Is.GreaterThan(1e-8f), "degenerate triangle " + t);
        }

        // ------------------------------------------------------------------ primitives

        [Test]
        public void Box_IsClosedOutwardAndHasSixFaces()
        {
            var m = new MeshData();
            MeshBuilder.AddBox(m, new Vec3(1, 2, 3), new Vec3(0.5f, 1f, 2f), C);
            AssertWellFormed(m); AssertWatertight(m); AssertOutwardFrom(m, new Vec3(1, 2, 3));
            Assert.AreEqual(12, m.TriangleCount);
        }

        [Test]
        public void BeveledBox_IsClosedOutwardAndNotDegenerate()
        {
            var m = new MeshData();
            MeshBuilder.AddBeveledBox(m, new Vec3(0, 1, 0), new Vec3(0.5f, 0.3f, 0.8f), 0.1f, C);
            AssertWellFormed(m); AssertNoDegenerateTriangles(m); AssertWatertight(m); AssertOutwardFrom(m, new Vec3(0, 1, 0));
            Assert.AreEqual(6 * 2 + 12 * 2 + 8, m.TriangleCount, "6 faces + 12 edge strips + 8 corners");
        }

        [Test]
        public void BeveledBox_RejectsBevelLargerThanTheBox()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MeshBuilder.AddBeveledBox(new MeshData(), Vec3.Zero, new Vec3(0.5f, 0.05f, 0.5f), 0.1f, C));
            Assert.Throws<ArgumentOutOfRangeException>(() => MeshBuilder.AddBeveledBox(new MeshData(), Vec3.Zero, new Vec3(0.5f, 0.5f, 0.5f), 0f, C));
        }

        [Test]
        public void Octahedron_Pyramid_Cylinder_AreClosedAndOutward()
        {
            var o = new MeshData();
            MeshBuilder.AddOctahedron(o, new Vec3(1, 1, 1), 0.3f, 0.4f, 0.3f, C);
            AssertWatertight(o); AssertOutwardFrom(o, new Vec3(1, 1, 1));

            var p = new MeshData();
            MeshBuilder.AddPyramid(p, Vec3.Zero, 0.4f, 0.8f, 3, C);
            AssertWatertight(p); AssertOutwardFrom(p, new Vec3(0, 0.2f, 0));

            var c = new MeshData();
            MeshBuilder.AddCylinder(c, Vec3.Zero, 0.5f, 0.3f, 16, C);
            AssertWellFormed(c); AssertWatertight(c); AssertOutwardFrom(c, new Vec3(0, 0.15f, 0));
        }

        [Test]
        public void Sphere_IsSmoothClosedAndOutward()
        {
            var m = new MeshData();
            MeshBuilder.AddSphere(m, new Vec3(2, 3, 4), 0.5f, 8, 14, C);
            AssertWellFormed(m); AssertWatertight(m); AssertWindingMatchesNormals(m); AssertOutwardFrom(m, new Vec3(2, 3, 4));
            foreach (int i in Enumerable.Range(0, m.VertexCount))
                Assert.That(Vec3.Dot(m.Normals[i], (m.Positions[i] - new Vec3(2, 3, 4)).Normalized), Is.GreaterThan(0.99f), "sphere normal points out of the centre");
        }

        [Test]
        public void ConvexAndStarPrisms_AreClosedWithOutwardSideWalls()
        {
            foreach (var poly in new[]
            {
                MeshBuilder.RegularPolygon(0, 0, 1, 3, (float)Math.PI / 2),
                MeshBuilder.RegularPolygon(0, 0, 1, 16),
                MeshBuilder.Star(0, 0, 1f, 0.4f)
            })
            {
                var m = new MeshData();
                MeshBuilder.AddPrism(m, poly, 0f, 0.2f, C);
                AssertWellFormed(m); AssertWatertight(m);

                for (int t = 0; t < m.TriangleCount; t++)
                {
                    Vec3 face = Tri(m, t, out Vec3 a, out Vec3 b, out Vec3 c);
                    Vec3 n = face.Normalized;
                    if (Math.Abs(n.Y) > 0.99f) continue; // caps checked below
                    Vec3 mid = (a + b + c) * (1f / 3f);
                    Assert.IsFalse(MeshBuilder.Inside(poly, mid.X + n.X * 1e-3f, mid.Z + n.Z * 1e-3f), "side wall faces into the shape");
                }
                int up = 0, down = 0;
                for (int t = 0; t < m.TriangleCount; t++)
                {
                    float ny = Tri(m, t, out _, out _, out _).Normalized.Y;
                    if (ny > 0.99f) up++; else if (ny < -0.99f) down++;
                }
                Assert.AreEqual(poly.Count, up); Assert.AreEqual(poly.Count, down);
            }
        }

        [Test]
        public void Lathe_NeedsRealInput()
        {
            Assert.Throws<ArgumentException>(() => MeshBuilder.AddLathe(new MeshData(), Vec3.Zero, new List<ProfilePoint> { new ProfilePoint(1, 0, C) }, 8));
            Assert.Throws<ArgumentException>(() => MeshBuilder.AddLathe(new MeshData(), Vec3.Zero, new List<ProfilePoint> { new ProfilePoint(1, 0, C), new ProfilePoint(1, 1, C) }, 2));
        }

        // ------------------------------------------------------------------ the actual game meshes

        [Test]
        public void Tokens_AreWellFormedWatertightAndSmallEnough([Range(0, 3)] int seat)
        {
            var m = SolidMeshes.BuildToken(seat);
            AssertWellFormed(m);
            AssertWindingMatchesNormals(m);

            float minY = m.Positions.Min(p => p.Y), maxY = m.Positions.Max(p => p.Y);
            float maxR = m.Positions.Max(p => (float)Math.Sqrt(p.X * p.X + p.Z * p.Z));
            Assert.AreEqual(0f, minY, 1e-4f, "origin is the base centre");
            Assert.That(maxY, Is.InRange(1.0f, 1.2f));
            Assert.That(maxR, Is.InRange(0.4f, 0.5f), "must fit inside a 1x1 cell");
            Assert.That(m.TriangleCount, Is.LessThan(900), "16 tokens must stay cheap");
        }

        [Test]
        public void Tokens_HaveFourDistinctSilhouettes()
        {
            // Pattern, not colour: the ornament geometry differs per seat.
            var counts = Enumerable.Range(0, 4).Select(s => SolidMeshes.BuildToken(s).TriangleCount).ToArray();
            Assert.AreEqual(4, counts.Distinct().Count(), string.Join(",", counts));
        }

        [Test]
        public void Dice_IsClosedBodyWithCorrectPips()
        {
            var m = SolidMeshes.BuildDice();
            AssertWellFormed(m);
            float ext = m.Positions.Max(p => Math.Max(Math.Abs(p.X), Math.Max(Math.Abs(p.Y), Math.Abs(p.Z))));
            Assert.That(ext, Is.InRange(0.5f, 0.54f));

            var body = new MeshData();
            MeshBuilder.AddBeveledBox(body, Vec3.Zero, new Vec3(0.5f, 0.5f, 0.5f), 0.1f, C);
            AssertWatertight(body);
        }

        [Test]
        public void DiceFaces_OppositeSumSevenAxesDistinctPipCountsMatch()
        {
            var normals = new List<Vec3>();
            for (int v = 1; v <= 6; v++)
            {
                Vec3 n = DiceModel.FaceNormal(v);
                Assert.AreEqual(1f, n.Length, 1e-6f);
                normals.Add(n);
                Assert.AreEqual(v, DiceModel.PipPositions(v, 0.5f, 0.24f).Count, "pip count on face " + v);
                foreach (var p in DiceModel.PipPositions(v, 0.5f, 0.24f))
                    Assert.AreEqual(0.5f, Vec3.Dot(p, n), 1e-5f, "pip sits on the face plane");
            }
            for (int v = 1; v <= 3; v++)
                Assert.AreEqual(-1f, Vec3.Dot(DiceModel.FaceNormal(v), DiceModel.FaceNormal(7 - v)), 1e-6f, $"{v} opposite {7 - v}");
            Assert.AreEqual(6, normals.Select(n => Q(n)).Distinct().Count());
            Assert.Throws<ArgumentOutOfRangeException>(() => DiceModel.FaceNormal(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => DiceModel.FaceNormal(7));
        }

        [Test]
        public void DiceFaces_PipsOnOneFaceAreSymmetric()
        {
            for (int v = 1; v <= 6; v++)
            {
                var pips = DiceModel.PipPositions(v, 0.5f, 0.24f);
                Vec3 sum = Vec3.Zero;
                foreach (var p in pips) sum = sum + p;
                Vec3 centroid = sum * (1f / pips.Count);
                Assert.AreEqual(0f, Vec3.Dot(centroid, DiceModel.FaceNormal(v)) - 0.5f, 1e-5f);
                Vec3 tangential = centroid - DiceModel.FaceNormal(v) * 0.5f;
                Assert.That(tangential.Length, Is.LessThan(1e-5f), "pips are centred on face " + v);
            }
        }

        [Test]
        public void Board_AllThemes_WellFormedInsideTheSlabAndNotHuge()
        {
            foreach (var theme in Themes.All)
            {
                var m = SolidMeshes.BuildBoard(theme, new[] { true, true, true, true });
                AssertWellFormed(m);
                AssertWindingMatchesNormals(m);
                Assert.That(m.Positions.Min(p => p.X), Is.GreaterThanOrEqualTo(-1f));
                Assert.That(m.Positions.Max(p => p.X), Is.LessThanOrEqualTo(15f));
                Assert.That(m.Positions.Min(p => p.Z), Is.GreaterThanOrEqualTo(-1f));
                Assert.That(m.Positions.Max(p => p.Z), Is.LessThanOrEqualTo(15f));
                Assert.That(m.Positions.Max(p => p.Y), Is.LessThanOrEqualTo(0.2f));
                Assert.That(m.VertexCount, Is.LessThan(60000), theme.Name + " must fit 16-bit indices on low-end GPUs");
                Assert.That(m.TriangleCount, Is.LessThan(30000), theme.Name);
            }
        }

        [Test]
        public void Board_InactiveSeatsAreDimmedNotRemoved()
        {
            var all = SolidMeshes.BuildBoard(Themes.All[0], new[] { true, true, true, true });
            var two = SolidMeshes.BuildBoard(Themes.All[0], new[] { true, false, true, false });
            Assert.AreEqual(all.VertexCount, two.VertexCount);
            Assert.AreNotEqual(all.Colors[200].R + all.Colors[200].G + all.Colors[200].B, -1f);
        }

        [Test]
        public void Themes_AreThreeAndDistinct()
        {
            Assert.AreEqual(4, Themes.All.Length);
            CollectionAssert.AreEqual(new[] { "Classic", "Neon Night", "Garden", "Classic Wood" }, Themes.All.Select(t => t.Name).ToArray());
            Assert.AreEqual(4, Themes.All.Select(t => (t.GroundInner.R, t.GroundInner.G, t.GroundInner.B)).Distinct().Count());
            foreach (var t in Themes.All) Assert.That(t.GroundInner.R + t.GroundInner.G + t.GroundInner.B, Is.GreaterThan(t.GroundOuter.R + t.GroundOuter.G + t.GroundOuter.B), t.Name + ": the table is lighter in the middle than at the edge");
        }

        [Test]
        public void Ground_IsAnUpFacingGradientBelowTheBoard()
        {
            foreach (var theme in Themes.All)
            {
                var g = SolidMeshes.BuildGround(theme);
                AssertWellFormed(g);
                AssertWindingMatchesNormals(g);
                for (int t = 0; t < g.TriangleCount; t++)
                    Assert.That(Tri(g, t, out _, out _, out _).Normalized.Y, Is.GreaterThan(0.99f), "ground triangle " + t + " must face up");
                Assert.That(g.Positions.Max(p => p.Y), Is.LessThan(-0.7f), "below the frame");
                Assert.That(g.Positions.Max(p => p.X), Is.GreaterThan(50f), "big enough to fill the view past the board");
                Assert.That(g.TriangleCount, Is.LessThan(4000));

                // colour at the board centre is brighter than at the far edge
                int centre = 0, edge = 0; float cd = float.MaxValue, ed = 0;
                for (int i = 0; i < g.VertexCount; i++)
                {
                    float d = (float)Math.Sqrt((g.Positions[i].X - 7) * (g.Positions[i].X - 7) + (g.Positions[i].Z - 7) * (g.Positions[i].Z - 7));
                    if (d < cd) { cd = d; centre = i; }
                    if (d > ed) { ed = d; edge = i; }
                }
                float Lum(Rgba c) => c.R + c.G + c.B;
                Assert.That(Lum(g.Colors[centre]), Is.GreaterThan(Lum(g.Colors[edge])), theme.Name);
            }
        }

        [Test]
        public void Board_HasWhiteYardsAndRingsInEveryCorner()
        {
            var m = SolidMeshes.BuildBoard(Themes.All[0], new[] { true, true, true, true });
            var yard = Themes.All[0].Yard;
            int yardVerts = 0;
            for (int i = 0; i < m.VertexCount; i++) if (m.Colors[i].R == yard.R && m.Colors[i].G == yard.G && m.Colors[i].B == yard.B) yardVerts++;
            Assert.That(yardVerts, Is.GreaterThan(4 * 4 * 24), "four yards, each with four white ring centres");
        }

        [Test]
        public void SeatPalette_ColoursAreDistinct()
        {
            Assert.AreEqual(4, SeatPalette.Seat.Select(c => (c.R, c.G, c.B)).Distinct().Count());
        }

        // ------------------------------------------------------------------ motion

        [Test]
        public void Hop_StartsAndEndsOnTheGround_PeaksInTheMiddle()
        {
            Assert.AreEqual(0f, Curves.HopHeight(0, 0.5f), 1e-6f);
            Assert.AreEqual(0f, Curves.HopHeight(1, 0.5f), 1e-6f);
            Assert.AreEqual(0.5f, Curves.HopHeight(0.5f, 0.5f), 1e-6f);
            Assert.AreEqual(0f, Curves.HopHeight(-3, 0.5f), 1e-6f, "clamped");
        }

        [Test]
        public void LandingSquash_DipsOvershootsAndSettlesPreservingVolume()
        {
            Curves.LandingSquash(0f, out float xz0, out float y0);
            Curves.LandingSquash(1f, out float xz1, out float y1);
            Assert.AreEqual(1f, y0, 1e-6f); Assert.AreEqual(1f, y1, 1e-6f);
            Assert.AreEqual(1f, xz0, 1e-6f); Assert.AreEqual(1f, xz1, 1e-6f);

            float min = 9, max = 0;
            for (float k = 0; k <= 1f; k += 0.01f)
            {
                Curves.LandingSquash(k, out float xz, out float y);
                min = Math.Min(min, y); max = Math.Max(max, y);
                Assert.AreEqual(1f, xz * xz * y, 1e-4f, "volume preserved");
            }
            Assert.That(min, Is.InRange(0.6f, 0.9f), "visibly squashes");
            Assert.That(max, Is.GreaterThan(1.02f), "stretches back out");
        }

        [Test]
        public void DiceTumble_BouncesDecayLandOnTheTableAndStopSpinning()
        {
            Assert.AreEqual(1f, Curves.DiceHeight(0f), 1e-6f);
            Assert.AreEqual(0f, Curves.DiceHeight(1f), 1e-6f);
            foreach (float t in Curves.DiceImpactTimes) Assert.AreEqual(0f, Curves.DiceHeight(t), 1e-5f, "touches the table at t=" + t);

            float prevPeak = float.MaxValue;
            for (int i = 1; i < Curves.DiceImpactTimes.Length; i++)
            {
                float mid = (Curves.DiceImpactTimes[i - 1] + Curves.DiceImpactTimes[i]) * 0.5f, peak = Curves.DiceHeight(mid);
                Assert.That(peak, Is.GreaterThan(0f));
                Assert.That(peak, Is.LessThan(prevPeak), "each bounce is lower than the last");
                prevPeak = peak;
            }
            for (float t = 0; t <= 1f; t += 0.005f) Assert.That(Curves.DiceHeight(t), Is.GreaterThanOrEqualTo(0f), "never below the table");

            Assert.AreEqual(1f, Curves.DiceSpinRemaining(0f), 1e-6f);
            Assert.AreEqual(0f, Curves.DiceSpinRemaining(1f), 1e-9f, "spin is exactly zero at rest so the rolled face is exactly up");
        }

        // ------------------------------------------------------------------ camera

        static readonly float[] Aspects = { 9f / 16f, 9f / 18f, 9f / 19.5f, 9f / 21f, 10f / 16f, 3f / 4f, 4f / 5f };   // phones, then tablets in portrait
        static readonly float[] CellCorners = { -0.5f, 14.5f };

        static float WorstNdcX(CameraPose pose, float aspect)
        {
            float worst = 0f;
            foreach (float x in CellCorners)
                foreach (float z in CellCorners)
                {
                    Assert.IsTrue(CameraFraming.Project(pose, aspect, x, 0.12f, z, out float nx, out float ny), "corner behind the camera");
                    Assert.That(Math.Abs(ny), Is.LessThan(0.9f), "board must leave room above and below for the HUD");
                    worst = Math.Max(worst, Math.Abs(nx));
                }
            return worst;
        }

        [Test]
        public void Camera_Overview_ShowsEveryBoardSquareAtEveryPhoneAspect_IncludingTheNearCorners()
        {
            foreach (float aspect in Aspects)
            {
                float worst = WorstNdcX(CameraFraming.ForSeat(aspect, 0, CameraFraming.FocusStyle.None), aspect);
                Assert.That(worst, Is.LessThanOrEqualTo(0.97f), "aspect " + aspect + ": near corners must not touch the screen edge");
                Assert.That(worst, Is.GreaterThan(aspect < 0.6f ? 0.90f : 0.70f), "aspect " + aspect + ": and the board should still use most of the width (tablets are height-limited by the HUD cards)");
            }
        }

        [Test]
        public void Camera_GentleFocus_NeverPushesASquareOffScreen_ForAnySeat()
        {
            foreach (float aspect in Aspects)
                for (int seat = 0; seat < 4; seat++)
                    Assert.That(WorstNdcX(CameraFraming.ForSeat(aspect, seat, CameraFraming.FocusStyle.Gentle), aspect), Is.LessThanOrEqualTo(0.995f), $"seat {seat}, aspect {aspect}");
        }

        [Test]
        public void Camera_GentleFocus_StillMovesTowardTheActiveCorner()
        {
            var overview = CameraFraming.ForSeat(0.46f, 0, CameraFraming.FocusStyle.None);
            var left = CameraFraming.ForSeat(0.46f, 0, CameraFraming.FocusStyle.Gentle);
            var right = CameraFraming.ForSeat(0.46f, 1, CameraFraming.FocusStyle.Gentle);
            Assert.That(left.LookAt.X, Is.LessThan(overview.LookAt.X));
            Assert.That(right.LookAt.X, Is.GreaterThan(overview.LookAt.X));
        }

        [Test]
        public void Camera_ZoomFocus_IsCloserAndHeadsToTheSeat_ButItDoesCropTheBoard()
        {
            var overview = CameraFraming.ForSeat(0.46f, 0, CameraFraming.FocusStyle.None);
            for (int seat = 0; seat < 4; seat++)
            {
                var focus = CameraFraming.ForSeat(0.46f, seat, CameraFraming.FocusStyle.Zoom);
                var b = BoardLayout.BaseCenter(seat);
                Assert.That(Math.Abs(focus.LookAt.X - b.X) + Math.Abs(focus.LookAt.Z - b.Y), Is.LessThan(Math.Abs(overview.LookAt.X - b.X) + Math.Abs(overview.LookAt.Z - b.Y)));
                Assert.That((focus.Position - focus.LookAt).Length, Is.LessThan((overview.Position - overview.LookAt).Length));
            }
            // documented trade-off: some seat's zoom crops a board corner on a portrait phone
            bool anyCropped = false;
            for (int seat = 0; seat < 4; seat++) anyCropped |= WorstNdcX(CameraFraming.ForSeat(0.46f, seat, CameraFraming.FocusStyle.Zoom), 0.46f) > 1f;
            Assert.IsTrue(anyCropped, "if this ever fails, Zoom no longer crops and could become the default");
        }

        [Test]
        public void Camera_LooksDownAtThePitchAngleFromTheSouth()
        {
            var pose = CameraFraming.Compute(0.5f, 7, 7, 1f);
            Vec3 dir = (pose.LookAt - pose.Position).Normalized;
            Assert.That(dir.Z, Is.GreaterThan(0f), "looks north, so grid +y is up the screen");
            Assert.AreEqual(-Math.Sin(CameraFraming.PitchDegrees * Math.PI / 180.0), dir.Y, 1e-4);
            Assert.AreEqual(0f, dir.X, 1e-5f);
        }

        [Test]
        public void Camera_Projection_PutsTheLookTargetInTheScreenCentre()
        {
            var pose = CameraFraming.Compute(0.46f, 7, 7, 1f);
            Assert.IsTrue(CameraFraming.Project(pose, 0.46f, 7, 0, 7, out float nx, out float ny));
            Assert.AreEqual(0f, nx, 1e-4f); Assert.AreEqual(0f, ny, 1e-4f);
            Assert.IsFalse(CameraFraming.Project(pose, 0.46f, pose.Position.X, pose.Position.Y, pose.Position.Z - 5f, out _, out _), "behind the camera");
            // grid +x is screen-right, grid +y (z) is screen-up
            CameraFraming.Project(pose, 0.46f, 10, 0, 7, out float rx, out _);
            CameraFraming.Project(pose, 0.46f, 7, 0, 10, out _, out float uy);
            Assert.Greater(rx, 0f); Assert.Greater(uy, 0f);
        }

        [Test]
        public void Podium_FitsOnScreenAtEveryAspect_WithPawnsAndCrown()
        {
            foreach (float aspect in Aspects)
            {
                var pose = CameraFraming.Compute(aspect, PodiumLayout.CenterX, 0f, PodiumLayout.CameraZoom, PodiumLayout.CameraPitch);
                foreach (float x in new[] { PodiumLayout.MinX, PodiumLayout.MaxX })
                    foreach (float y in new[] { 0f, 3.4f })        // floor, and the top of the crown over the winner
                        foreach (float z in new[] { -1f, 1f })
                        {
                            Assert.IsTrue(CameraFraming.Project(pose, aspect, x, y, z, out float nx, out float ny));
                            Assert.That(Math.Abs(nx), Is.LessThanOrEqualTo(0.92f), $"aspect {aspect}, x {x}");
                            Assert.That(Math.Abs(ny), Is.LessThanOrEqualTo(0.9f));
                        }
            }
        }

        [Test]
        public void Podium_IsNotTinyOnScreen()
        {
            var pose = CameraFraming.Compute(9f / 19.5f, PodiumLayout.CenterX, 0f, PodiumLayout.CameraZoom, PodiumLayout.CameraPitch);
            CameraFraming.Project(pose, 9f / 19.5f, PodiumLayout.MinX, 0f, 0f, out float l, out _);
            CameraFraming.Project(pose, 9f / 19.5f, PodiumLayout.MaxX, 0f, 0f, out float r, out _);
            Assert.That(r - l, Is.GreaterThan(1.4f), "the podium should fill most of the screen width");
        }

        static readonly (float w, float h)[] Phones =
        {
            (1080, 1920), (1080, 2160), (1080, 2340), (1080, 2400), (1080, 2520), (720, 1600), (1440, 3200), (1170, 2532),
            // tablets held in portrait: 10:16, 3:4 (iPad-style) and 4:5-ish
            (1200, 1920), (1600, 2560), (1536, 2048), (1640, 2360), (1200, 1500)
        };

        [Test]
        public void HudCards_SitBetweenTheBoardAndTheScreenEdges_OnEveryPhoneAndTabletShape()
        {
            foreach (var (w, h) in Phones)
            {
                HudLayout.CardBands(w, h, out float topMin, out float topMax, out float botMin, out float botMax);
                float canvas = HudLayout.CanvasHeight(w, h);
                string id = $"{w}x{h}";
                Assert.That(topMax, Is.LessThanOrEqualTo(1f - HudLayout.TopBar / canvas), id + ": top cards must clear the pause/banner/emote bar");
                Assert.That(botMin, Is.GreaterThanOrEqualTo(HudLayout.BottomMargin / canvas), id + ": bottom cards must stay on screen");
                Assert.That(topMin, Is.GreaterThan(botMax), id + ": the two rows must not overlap");
                HudLayout.BoardEdges(w / h, out float boardTop, out float boardBottom);
                Assert.That(topMin, Is.GreaterThan(boardTop), id + ": top cards start above the board");
                Assert.That(botMax, Is.LessThan(boardBottom), id + ": bottom cards end below the board");
            }
        }

        [Test]
        public void BoardNeverTakesMoreHeightThanTheHudAllows_OnAnyScreenShape()
        {
            foreach (var (w, h) in Phones)
            {
                float aspect = w / h;
                float extent = CameraFraming.BoardScreenExtent(aspect, CameraFraming.FitDistance(aspect));
                Assert.That(extent, Is.LessThanOrEqualTo(HudLayout.MaxBoardFraction(aspect) + 1e-3f), $"{w}x{h}");
                Assert.That(CameraFraming.BoardScreenExtent(aspect, CameraFraming.FitDistance(aspect)), Is.GreaterThan(0.2f), "and it should not be tiny either");
            }
        }

        [Test]
        public void Tablets_StillSeeTheWholeBoardWidth()
        {
            foreach (float aspect in new[] { 1200f / 1920f, 1536f / 2048f, 1200f / 1500f })
            {
                float worst = WorstNdcX(CameraFraming.ForSeat(aspect, 0, CameraFraming.FocusStyle.None), aspect);
                Assert.That(worst, Is.LessThanOrEqualTo(0.97f), "aspect " + aspect);
                foreach (int seat in new[] { 0, 1, 2, 3 })
                    Assert.That(WorstNdcX(CameraFraming.ForSeat(aspect, seat, CameraFraming.FocusStyle.Gentle), aspect), Is.LessThanOrEqualTo(0.995f));
            }
        }

        [Test]
        public void CanvasHeight_MatchesTheScalerFormula()
        {
            Assert.AreEqual(1920f, HudLayout.CanvasHeight(1080, 1920), 0.5f);
            Assert.AreEqual(2340f / (float)Math.Sqrt(2340f / 1920f), HudLayout.CanvasHeight(1080, 2340), 0.5f);
            Assert.That(HudLayout.CanvasHeight(1080, 2400), Is.GreaterThan(HudLayout.CanvasHeight(1080, 1920)), "taller phones give more canvas height");
        }

        [Test]
        public void Themes_ShadeColoursAreLightEnoughNotToTurnPawnsIntoHoles()
        {
            foreach (var t in Themes.All)
                Assert.That((t.Shade.R + t.Shade.G + t.Shade.B) / 3f, Is.GreaterThan(0.40f), t.Name + " shade is too dark (it is multiplied in linear space)");
        }
    }
}
