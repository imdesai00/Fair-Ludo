using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Ludo.Logic.Bots;
using Ludo.Logic.Data;
using Ludo.Logic.Geometry;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    /// <summary>
    /// NOT a real test (Explicit: never runs by default). Exports the scene's real meshes and a few staged scenes as JSON so
    /// tools/render_preview.py can draw them WITHOUT Unity. Run:
    ///   LUDO_PREVIEW_DIR=/some/dir dotnet test LogicTests/Tests/Ludo.Logic.Tests.csproj --filter PreviewExporter
    /// </summary>
    [TestFixture, Explicit("Writes preview data; run on demand")]
    public class PreviewExporter
    {
        static string F(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);

        static void WriteMesh(StringBuilder sb, string name, MeshData m)
        {
            sb.Append('"').Append(name).Append("\":{\"p\":[");
            for (int i = 0; i < m.VertexCount; i++) { if (i > 0) sb.Append(','); sb.Append(F(m.Positions[i].X)).Append(',').Append(F(m.Positions[i].Y)).Append(',').Append(F(m.Positions[i].Z)); }
            sb.Append("],\"n\":[");
            for (int i = 0; i < m.VertexCount; i++) { if (i > 0) sb.Append(','); sb.Append(F(m.Normals[i].X)).Append(',').Append(F(m.Normals[i].Y)).Append(',').Append(F(m.Normals[i].Z)); }
            sb.Append("],\"c\":[");
            for (int i = 0; i < m.VertexCount; i++) { if (i > 0) sb.Append(','); sb.Append(F(m.Colors[i].R)).Append(',').Append(F(m.Colors[i].G)).Append(',').Append(F(m.Colors[i].B)); }
            sb.Append("],\"t\":[").Append(string.Join(",", m.Triangles)).Append("]}");
        }

        sealed class Inst
        {
            public string Mesh; public double X, Y, Z, Scale = 1, Tint = -1; public Rgba? TintColor; public double YawDeg; public Vec3? Axis; public double AxisDeg;
        }

        static string Json(Inst i)
        {
            var sb = new StringBuilder();
            sb.Append("{\"mesh\":\"").Append(i.Mesh).Append("\",\"pos\":[").Append(F(i.X)).Append(',').Append(F(i.Y)).Append(',').Append(F(i.Z)).Append("],\"scale\":").Append(F(i.Scale));
            sb.Append(",\"yaw\":").Append(F(i.YawDeg));
            if (i.Axis.HasValue) sb.Append(",\"axis\":[").Append(F(i.Axis.Value.X)).Append(',').Append(F(i.Axis.Value.Y)).Append(',').Append(F(i.Axis.Value.Z)).Append("],\"axisDeg\":").Append(F(i.AxisDeg));
            if (i.TintColor.HasValue) sb.Append(",\"tint\":[").Append(F(i.TintColor.Value.R)).Append(',').Append(F(i.TintColor.Value.G)).Append(',').Append(F(i.TintColor.Value.B)).Append(']');
            return sb.Append('}').ToString();
        }

        static string Rgb(Rgba c) => $"[{F(c.R)},{F(c.G)},{F(c.B)}]";

        static void Dice(List<Inst> list, int value, double yaw)
        {
            Vec3 n = DiceModel.FaceNormal(value);
            var up = Vec3.Up;
            var axis = Vec3.Cross(n, up);
            double dot = Vec3.Dot(n, up);
            Inst d = new Inst { Mesh = "dice", X = 7, Y = SolidMeshes.CellTop + 0.5 * 1.5, Z = 7, Scale = 1.5, YawDeg = yaw };
            if (axis.Length < 1e-6f) { if (dot < 0) { d.Axis = Vec3.Right; d.AxisDeg = 180; } }
            else { d.Axis = axis.Normalized; d.AxisDeg = Math.Acos(Math.Max(-1, Math.Min(1, dot))) * 180 / Math.PI; }
            list.Add(d);
        }

        // Same fan-out rule as BoardView.Relayout.
        static void Pawns(List<Inst> list, LudoGame game)
        {
            var groups = new Dictionary<string, List<(int seat, int token, GridPoint p)>>();
            for (int s = 0; s < 4; s++)
                for (int t = 0; t < 4; t++)
                {
                    if (!game.IsSeatActive(s)) continue;
                    int prog = game.GetProgress(s, t);
                    var p = BoardLayout.TokenPosition(s, t, prog);
                    bool shareable = prog >= 0 && prog < Board.Home;
                    string key = shareable ? $"{Math.Round(p.X * 10)}:{Math.Round(p.Y * 10)}" : $"solo{s}{t}";
                    if (!groups.TryGetValue(key, out var g)) groups[key] = g = new List<(int, int, GridPoint)>();
                    g.Add((s, t, p));
                }
            foreach (var g in groups.Values)
                for (int i = 0; i < g.Count; i++)
                {
                    double x = g[i].p.X, z = g[i].p.Y, scale = 1;
                    if (g.Count > 1)
                    {
                        double a = Math.PI * 2 * i / g.Count + Math.PI * 0.25, r = g.Count == 2 ? 0.24 : 0.3;
                        x += Math.Cos(a) * r; z += Math.Sin(a) * r; scale = g.Count == 2 ? 0.8 : 0.68;
                    }
                    list.Add(new Inst { Mesh = "token" + g[i].seat, X = x, Y = SolidMeshes.TokenRestY, Z = z, Scale = scale * SolidMeshes.PawnScale });
                }
        }

        static string Scene(string name, BoardTheme th, CameraPose cam, double aspect, List<Inst> insts, string note, string hud = null)
        {
            var sb = new StringBuilder();
            sb.Append('"').Append(name).Append("\":{\"note\":\"").Append(note).Append("\",\"theme\":{\"name\":\"").Append(th.Name)
              .Append("\",\"bg\":").Append(Rgb(th.Background)).Append(",\"light\":").Append(Rgb(th.Light)).Append(",\"ambient\":").Append(Rgb(th.Ambient))
              .Append(",\"shade\":").Append(Rgb(th.Shade)).Append(",\"glow\":").Append(F(th.Glow)).Append("},");
            sb.Append("\"camera\":{\"pos\":[").Append(F(cam.Position.X)).Append(',').Append(F(cam.Position.Y)).Append(',').Append(F(cam.Position.Z))
              .Append("],\"look\":[").Append(F(cam.LookAt.X)).Append(',').Append(F(cam.LookAt.Y)).Append(',').Append(F(cam.LookAt.Z))
              .Append("],\"fov\":").Append(F(CameraFraming.VerticalFovDegrees)).Append(",\"aspect\":").Append(F(aspect)).Append("},\"instances\":[");
            sb.Append(string.Join(",", insts.ConvertAll(Json))).Append("]");
            if (hud != null) sb.Append(",\"hud\":").Append(hud);
            return sb.Append('}').ToString();
        }

        // Layout numbers for the approximate HUD mock (the real card positions, from HudLayout).
        static string HudJson(LudoGame game, MatchSetup setup, int activeSeat, string profile) => HudJsonFor(1080, 2340, game, setup, activeSeat, profile);

        static string HudJsonFor(float w, float h, LudoGame game, MatchSetup setup, int activeSeat, string profile)
        {
            HudLayout.CardBands(w, h, out float tMin, out float tMax, out float bMin, out float bMax);
            var sb = new StringBuilder();
            sb.Append("{\"canvas\":").Append(F(HudLayout.CanvasHeight(w, h))).Append(",\"cardH\":").Append(F(HudLayout.CardHeight))
              .Append(",\"topMin\":").Append(F(tMin)).Append(",\"topMax\":").Append(F(tMax)).Append(",\"botMin\":").Append(F(bMin)).Append(",\"botMax\":").Append(F(bMax))
              .Append(",\"active\":").Append(activeSeat).Append(",\"banner\":\"").Append(PlayerNames.For(setup, activeSeat, profile)).Append("'s turn\",\"cards\":[");
            for (int s = 0; s < 4; s++)
            {
                if (s > 0) sb.Append(',');
                int homeTokens = game.TokensHome(s);
                sb.Append("{\"on\":").Append(game.IsSeatActive(s) ? "true" : "false")
                  .Append(",\"name\":\"").Append(PlayerNames.For(setup, s, profile)).Append("\",\"sub\":\"").Append(PlayerNames.Subtitle(setup, s))
                  .Append("\",\"home\":").Append(homeTokens).Append(",\"dice\":").Append(s == activeSeat ? 0 : (s % 6) + 1).Append('}');
            }
            return sb.Append("]}").ToString();
        }

        [Test]
        public void Export()
        {
            string dir = Environment.GetEnvironmentVariable("LUDO_PREVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Set LUDO_PREVIEW_DIR");
            Directory.CreateDirectory(dir);

            const double aspect = 9.0 / 19.5;
            var all = new[] { true, true, true, true };

            var meshes = new StringBuilder();
            for (int t = 0; t < Themes.All.Length; t++) { WriteMesh(meshes, "board" + t, SolidMeshes.BuildBoard(Themes.All[t], all)); meshes.Append(','); }
            for (int t = 0; t < Themes.All.Length; t++) { WriteMesh(meshes, "ground" + t, SolidMeshes.BuildGround(Themes.All[t])); meshes.Append(','); }
            WriteMesh(meshes, "board_2p", SolidMeshes.BuildBoard(Themes.All[0], new[] { true, false, true, false })); meshes.Append(',');
            for (int s = 0; s < 4; s++) { WriteMesh(meshes, "token" + s, SolidMeshes.BuildToken(s)); meshes.Append(','); }
            WriteMesh(meshes, "dice", SolidMeshes.BuildDice()); meshes.Append(',');
            WriteMesh(meshes, "crown", SolidMeshes.BuildCrown()); meshes.Append(',');
            WriteMesh(meshes, "podium", SolidMeshes.BuildPodium()); meshes.Append(',');
            WriteMesh(meshes, "turnframe", SolidMeshes.BuildTurnFrame());

            var scenes = new List<string>();
            var th0 = Themes.All[0];

            // 1. a new 4-player game, overview camera
            var start = new LudoGame(MatchConfig.ForPlayerCount(4));
            var l1 = new List<Inst> { new Inst { Mesh = "ground0" }, new Inst { Mesh = "board0" } };
            Pawns(l1, start);
            scenes.Add(Scene("start_classic", th0, CameraFraming.ForSeat((float)aspect, 0, CameraFraming.FocusStyle.None), aspect, l1, "New 4-player game, Classic theme, overview camera"));

            // 2. mid-game (seeded bots), dice showing 5, turn frame on seat 1, camera focused on seat 1
            var mid = new LudoGame(MatchConfig.ForPlayerCount(4));
            var rolls = new Random(2024); var bot = BotFactory.Create(BotDifficulty.Hard, 5);
            for (int step = 0; step < 260 && mid.Phase != GamePhase.GameOver; step++)
            {
                if (mid.Phase == GamePhase.AwaitingRoll) mid.ApplyRoll(T.R(mid.CurrentSeat, rolls.Next(1, 7))); else mid.ApplyMove(bot.ChooseToken(mid));
            }
            var l2 = new List<Inst> { new Inst { Mesh = "ground0" }, new Inst { Mesh = "board0" } };
            Pawns(l2, mid);
            Dice(l2, 5, 137.5);
            var bc = BoardLayout.BaseCenter(1);
            l2.Add(new Inst { Mesh = "turnframe", X = bc.X, Y = SolidMeshes.CellTop, Z = bc.Y, TintColor = SeatPalette.Seat[1].Lighter(0.3f) });
            var vsSetup = MatchSetup.Default(SetupMode.VsBots);
            scenes.Add(Scene("mid_focus_seat1", th0, CameraFraming.ForSeat((float)aspect, 1, CameraFraming.FocusStyle.Gentle), aspect, l2, "Mid-game, dice shows 5, turn frame + GENTLE camera focus on seat 1 (blue square)", HudJson(mid, vsSetup, 1, "Ace")));

            var lz = new List<Inst>(l2);
            scenes.Add(Scene("mid_zoom_seat1", th0, CameraFraming.ForSeat((float)aspect, 1, CameraFraming.FocusStyle.Zoom), aspect, lz, "Same position with the optional ZOOM focus (crops the far side)"));

            // 3. other themes, start position
            for (int t = 1; t < Themes.All.Length; t++)
            {
                var l = new List<Inst> { new Inst { Mesh = "ground" + t }, new Inst { Mesh = "board" + t } };
                Pawns(l, start);
                Dice(l, 6, 40);
                scenes.Add(Scene("start_" + (t == 1 ? "neon" : t == 2 ? "garden" : "wood"), Themes.All[t], CameraFraming.ForSeat((float)aspect, 0, CameraFraming.FocusStyle.None), aspect, l, Themes.All[t].Name + ", dice shows 6"));
            }

            // 4. two-player game (opposite corners lit, others dimmed)
            var two = new LudoGame(MatchConfig.ForPlayerCount(2));
            var l4 = new List<Inst> { new Inst { Mesh = "ground0" }, new Inst { Mesh = "board_2p" } };
            Pawns(l4, two);
            scenes.Add(Scene("two_player", th0, CameraFraming.ForSeat((float)aspect, 0, CameraFraming.FocusStyle.None), aspect, l4, "2-player game: seats 0 and 2 active, 1 and 3 dimmed"));

            // 4b. the same mid-game on a 3:4 tablet (1536 x 2048)
            const double tabAspect = 1536.0 / 2048.0;
            scenes.Add(Scene("tablet_3x4", th0, CameraFraming.ForSeat((float)tabAspect, 1, CameraFraming.FocusStyle.Gentle), tabAspect, l2, "Same mid-game on a 3:4 tablet", HudJsonFor(1536, 2048, mid, vsSetup, 1, "Ace")));

            // 5. podium
            var l5 = new List<Inst> { new Inst { Mesh = "ground0" }, new Inst { Mesh = "podium" } };
            int[] order = { 1, 3, 0, 2 };
            for (int rank = 1; rank <= 4; rank++)
            {
                PodiumLayout.Slot(rank, out float x, out float h);
                l5.Add(new Inst { Mesh = "token" + order[rank - 1], X = x, Y = h, Z = 0, Scale = 1.25 });
            }
            PodiumLayout.Slot(1, out float wx, out float wh);
            l5.Add(new Inst { Mesh = "crown", X = wx, Y = wh + 1.15, Z = 0, Scale = 1.0 });
            var podCam = CameraFraming.Compute((float)aspect, PodiumLayout.CenterX, 0f, PodiumLayout.CameraZoom, PodiumLayout.CameraPitch);
            scenes.Add(Scene("podium", th0, podCam, aspect, l5, "Winners' podium: seat 1 first, with crown"));

            File.WriteAllText(Path.Combine(dir, "preview.json"), "{\"meshes\":{" + meshes + "},\"scenes\":{" + string.Join(",", scenes) + "}}");
        }
    }
}
