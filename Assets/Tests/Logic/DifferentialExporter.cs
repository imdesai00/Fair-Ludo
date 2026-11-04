using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Ludo.Logic.Bots;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    /// <summary>
    /// NOT a real test (Explicit). Writes reference data from the C# engine so the JavaScript port (web/) can be checked
    /// against it event for event:  LUDO_DIFF_DIR=out dotnet test ... --filter DifferentialExporter
    /// </summary>
    [TestFixture, Explicit("Writes reference data for the JavaScript port; run on demand")]
    public class DifferentialExporter
    {
        static string F(double v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
        static string Arr(IEnumerable<int> a) => "[" + string.Join(",", a) + "]";
        static string Ev(GameEvent e) => $"[\"{e.Kind}\",{e.Seat},{e.Token},{e.From},{e.To},{e.OtherSeat},{e.OtherToken},{e.Value}]";

        static string State(LudoGame g)
        {
            var legal = g.Phase == GamePhase.AwaitingMove ? g.LegalMoves.Select(m => m.Token) : Enumerable.Empty<int>();
            var progress = new List<int>();
            for (int s = 0; s < 4; s++) for (int t = 0; t < 4; t++) progress.Add(g.GetProgress(s, t));
            return $"{{\"seat\":{g.CurrentSeat},\"phase\":{(int)g.Phase},\"lastRoll\":{g.LastRoll},\"sixes\":{g.ConsecutiveSixes},\"progress\":{Arr(progress)},\"finish\":{Arr(g.FinishOrder)},\"legal\":{Arr(legal)}}}";
        }

        static string SnapshotJson(LudoGame g)
        {
            var s = g.ToSnapshot();
            var r = s.Rules;
            return "{\"version\":1,\"activeSeats\":[" + string.Join(",", s.ActiveSeats.Select(b => b ? "true" : "false")) + "]," +
                   $"\"rules\":{{\"extraRollOnSix\":{(r.ExtraRollOnSix ? "true" : "false")},\"threeSixesForfeit\":{(r.ThreeSixesForfeit ? "true" : "false")},\"extraRollOnCapture\":{(r.ExtraRollOnCapture ? "true" : "false")},\"safeSquares\":{(r.SafeSquares ? "true" : "false")},\"extraRollOnHome\":{(r.ExtraRollOnHome ? "true" : "false")},\"autoMoveSingle\":{(r.AutoMoveSingle ? "true" : "false")}}}," +
                   $"\"progress\":{Arr(s.Progress)},\"currentSeat\":{s.CurrentSeat},\"phase\":{s.Phase},\"lastRoll\":{s.LastRoll},\"consecutiveSixes\":{s.ConsecutiveSixes},\"finishOrder\":{Arr(s.FinishOrder)}}}";
        }

        [Test]
        public void Export()
        {
            string dir = Environment.GetEnvironmentVariable("LUDO_DIFF_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Set LUDO_DIFF_DIR");
            Directory.CreateDirectory(dir);

            // ---- 1. complete scripted games over every rule combination
            var games = new List<string>();
            for (int mask = 0; mask < 64; mask++)
                for (int rep = 0; rep < 2; rep++)
                {
                    int players = 2 + (mask + rep) % 3;
                    var rules = new RuleSettings
                    {
                        ExtraRollOnSix = (mask & 1) != 0, ThreeSixesForfeit = false, ExtraRollOnCapture = (mask & 4) != 0,
                        SafeSquares = (mask & 8) != 0, ExtraRollOnHome = (mask & 16) != 0, AutoMoveSingle = (mask & 32) != 0
                    };
                    var cfg = MatchConfig.ForPlayerCount(players, rules);
                    var g = new LudoGame(cfg);
                    var rng = new Random(mask * 31 + rep);
                    var steps = new StringBuilder();
                    int n = 0;
                    while (g.Phase != GamePhase.GameOver && n < 20000)
                    {
                        List<GameEvent> events; string input;
                        if (g.Phase == GamePhase.AwaitingRoll)
                        {
                            int v = rng.Next(1, 7);
                            if (g.ConsecutiveSixes >= 2 && v == 6) v = rng.Next(1, 6);   // the web app draws 1-5 after two sixes (no third six)
                            events = g.ApplyRoll(T.R(g.CurrentSeat, v));
                            input = $"[\"roll\",{v}]";
                        }
                        else
                        {
                            // deterministic, not clever: spread choices over the legal tokens
                            int token = g.LegalMoves[(n * 7 + 3) % g.LegalMoves.Count].Token;
                            events = g.ApplyMove(token);
                            input = $"[\"move\",{token}]";
                        }
                        if (n++ > 0) steps.Append(',');
                        steps.Append($"{{\"in\":{input},\"events\":[{string.Join(",", events.Select(Ev))}],\"state\":{State(g)}}}");
                    }
                    var r = cfg.Rules;
                    games.Add($"{{\"players\":{players},\"activeSeats\":[{string.Join(",", cfg.ActiveSeats.Select(b => b ? "true" : "false"))}],\"rules\":{{\"extraRollOnSix\":{(r.ExtraRollOnSix ? "true" : "false")},\"threeSixesForfeit\":{(r.ThreeSixesForfeit ? "true" : "false")},\"extraRollOnCapture\":{(r.ExtraRollOnCapture ? "true" : "false")},\"safeSquares\":{(r.SafeSquares ? "true" : "false")},\"extraRollOnHome\":{(r.ExtraRollOnHome ? "true" : "false")},\"autoMoveSingle\":{(r.AutoMoveSingle ? "true" : "false")}}},\"steps\":[{steps}]}}");
                }

            // ---- 2. bot scores for real mid-game decisions
            var decisions = new List<string>();
            for (int seed = 0; seed < 40; seed++)
            {
                var rules = new RuleSettings { SafeSquares = seed % 5 != 0, AutoMoveSingle = false };
                var g = new LudoGame(MatchConfig.ForPlayerCount(2 + seed % 3, rules));
                var rng = new Random(1000 + seed);
                var bot = BotFactory.Create(BotDifficulty.Hard, seed);
                for (int step = 0; step < 400 && g.Phase != GamePhase.GameOver; step++)
                {
                    if (g.Phase == GamePhase.AwaitingRoll) { int v = rng.Next(1, 7); if (g.ConsecutiveSixes >= 2 && v == 6) v = rng.Next(1, 6); g.ApplyRoll(T.R(g.CurrentSeat, v)); continue; }
                    if (step % 3 == 0)
                    {
                        var scores = g.LegalMoves.Select(m => $"[{m.Token},{F(MoveEvaluator.Score(g, m, true))},{F(MoveEvaluator.Score(g, m, false))}]");
                        decisions.Add($"{{\"snapshot\":{SnapshotJson(g)},\"scores\":[{string.Join(",", scores)}]}}");
                    }
                    g.ApplyMove(bot.ChooseToken(g));
                }
            }

            // ---- 3. layout
            var layout = new StringBuilder();
            for (int seat = 0; seat < 4; seat++)
                for (int token = 0; token < 4; token++)
                    for (int p = -1; p <= 56; p++)
                    {
                        var pt = BoardLayout.TokenPosition(seat, token, p);
                        if (layout.Length > 0) layout.Append(',');
                        layout.Append($"[{seat},{token},{p},{F(pt.X)},{F(pt.Y)}]");
                    }
            var ring = Enumerable.Range(0, 52).Select(i => { var c = BoardLayout.RingCell(i); return $"[{F(c.X)},{F(c.Y)}]"; });
            var cols = Enumerable.Range(0, 4).SelectMany(s => Enumerable.Range(0, 5).Select(k => { var c = BoardLayout.ColumnCell(s, k); return $"[{F(c.X)},{F(c.Y)}]"; }));

            File.WriteAllText(Path.Combine(dir, "diff.json"),
                $"{{\"games\":[{string.Join(",", games)}],\"decisions\":[{string.Join(",", decisions)}],\"layout\":[{layout}],\"ring\":[{string.Join(",", ring)}],\"columns\":[{string.Join(",", cols)}]}}");
        }
    }
}
