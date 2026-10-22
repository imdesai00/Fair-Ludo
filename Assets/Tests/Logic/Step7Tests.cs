using System;
using System.Collections.Generic;
using System.Linq;
using Ludo.Logic.Art;
using Ludo.Logic.Bots;
using Ludo.Logic.Geometry;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class Step7Tests
    {
        // ------------------------------------------------------------------ match setup

        [Test]
        public void Defaults_AreValid_AndMatchTheSpec()
        {
            var vs = MatchSetup.Default(SetupMode.VsBots);
            Assert.IsTrue(vs.IsValid(out _));
            Assert.AreEqual(1, vs.Count(SeatRole.Human));
            Assert.AreEqual(3, vs.Count(SeatRole.Bot));
            Assert.IsTrue(vs.IsLocked(0)); Assert.IsFalse(vs.IsLocked(1));

            var pp = MatchSetup.Default(SetupMode.PassAndPlay);
            Assert.IsTrue(pp.IsValid(out _));
            Assert.AreEqual(2, pp.Count(SeatRole.Human));
            Assert.AreEqual(2, pp.Count(SeatRole.Empty));
        }

        [Test]
        public void VsBots_Cycle_GoesEmptyEasyMediumHardEmpty_AndNeverTouchesTheHuman()
        {
            var s = MatchSetup.Default(SetupMode.VsBots);
            s.Roles[1] = (int)SeatRole.Empty;
            var seen = new List<string>();
            for (int i = 0; i < 5; i++) { s.Cycle(1); seen.Add(s.Describe(1)); }
            CollectionAssert.AreEqual(new[] { "Bot - Easy", "Bot - Medium", "Bot - Hard", "Empty", "Bot - Easy" }, seen);

            s.Cycle(0);
            Assert.AreEqual(SeatRole.Human, s.RoleOf(0), "seat 0 is locked in Vs Bots");
        }

        [Test]
        public void PassAndPlay_Cycle_OffersHumansAndBotsAndEmpty()
        {
            var s = MatchSetup.Default(SetupMode.PassAndPlay);
            s.Roles[2] = (int)SeatRole.Empty;
            var seen = new List<string>();
            for (int i = 0; i < 6; i++) { s.Cycle(2); seen.Add(s.Describe(2)); }
            CollectionAssert.AreEqual(new[] { "Human", "Bot - Easy", "Bot - Medium", "Bot - Hard", "Empty", "Human" }, seen);
        }

        [Test]
        public void Validation_EnforcesTheModeRules()
        {
            var vs = MatchSetup.Default(SetupMode.VsBots);
            for (int i = 1; i < 4; i++) vs.Roles[i] = (int)SeatRole.Empty;
            Assert.IsFalse(vs.IsValid(out string r1)); StringAssert.Contains("bot", r1);

            var pp = MatchSetup.Default(SetupMode.PassAndPlay);
            pp.Roles[1] = (int)SeatRole.Bot;
            Assert.IsFalse(pp.IsValid(out string r2)); StringAssert.Contains("2 human", r2);

            pp.Roles[2] = (int)SeatRole.Human;       // two humans + a bot: legal ("empty seats can be bots")
            Assert.IsTrue(pp.IsValid(out _));
            Assert.AreEqual(3, pp.ActiveCount);
        }

        [Test]
        public void EveryReachableSetup_ThatIsValid_BuildsARealMatchConfig()
        {
            foreach (var mode in new[] { SetupMode.VsBots, SetupMode.PassAndPlay })
                for (int mask = 0; mask < 81; mask++)
                {
                    var s = MatchSetup.Default(mode);
                    int m = mask;
                    for (int seat = 0; seat < 4; seat++) { for (int k = m % 3; k > 0; k--) s.Cycle(seat); m /= 3; }
                    if (!s.IsValid(out _)) continue;
                    var cfg = s.ToConfig(new RuleSettings());
                    Assert.AreEqual(s.ActiveCount, cfg.ActiveCount);
                    Assert.GreaterOrEqual(cfg.ActiveCount, 2);
                    var game = new LudoGame(cfg);
                    Assert.IsTrue(game.IsSeatActive(game.CurrentSeat));
                }
        }

        [Test]
        public void SwitchMode_ResetsSeatsButKeepsBotLevels()
        {
            var s = MatchSetup.Default(SetupMode.VsBots);
            s.BotLevels[2] = 2;
            s.SwitchMode(SetupMode.PassAndPlay);
            Assert.AreEqual(SetupMode.PassAndPlay, s.ModeValue);
            Assert.AreEqual(2, s.Count(SeatRole.Human));
            Assert.AreEqual(2, s.BotLevels[2]);
            Assert.IsTrue(s.IsValid(out _));
        }

        [Test]
        public void Normalize_RepairsDamagedSaves()
        {
            var bad = new MatchSetup { Mode = 7, Roles = new[] { 9, -1 }, BotLevels = null };
            bad.Normalize();
            Assert.IsTrue(bad.IsValid(out _));
            Assert.AreEqual(Board.SeatCount, bad.Roles.Length);

            var noHuman = new MatchSetup { Mode = 0, Roles = new[] { 0, 2, 2, 2 }, BotLevels = new[] { 1, 1, 1, 7 } };
            noHuman.Normalize();
            Assert.AreEqual(SeatRole.Human, noHuman.RoleOf(0));
            Assert.AreEqual(1, noHuman.BotLevels[3]);
        }

        [Test]
        public void SeatKinds_UseTheSaveEncoding()
        {
            var s = MatchSetup.Default(SetupMode.VsBots);
            CollectionAssert.AreEqual(new[] { 0, 1, 1, 1 }, s.SeatKinds());
            CollectionAssert.AreEqual(new[] { true, true, true, true }, s.ActiveSeats());
        }

        // ------------------------------------------------------------------ rule toggles

        [Test]
        public void RuleSettings_CountChangesAndResetToClassic()
        {
            var r = new RuleSettings();
            Assert.AreEqual(0, r.CountChangedFromClassic());
            r.SafeSquares = false; r.ExtraRollOnHome = false; r.AutoMoveSingle = false;
            Assert.AreEqual(3, r.CountChangedFromClassic());
            r.ResetToClassic();
            Assert.AreEqual(0, r.CountChangedFromClassic());
            Assert.IsTrue(r.ExtraRollOnSix && r.ThreeSixesForfeit && r.ExtraRollOnCapture && r.SafeSquares && r.ExtraRollOnHome && r.AutoMoveSingle);
        }

        [Test]
        public void SetupWithCustomRules_ReachesTheEngine()
        {
            var rules = new RuleSettings { SafeSquares = false };
            var game = new LudoGame(MatchSetup.Default(SetupMode.VsBots).ToConfig(rules));
            Assert.IsFalse(game.Rules.SafeSquares);
            Assert.IsFalse(new LudoGame(MatchSetup.Default(SetupMode.VsBots).ToConfig(new RuleSettings())).Rules.SafeSquares == false);
        }

        // ------------------------------------------------------------------ local stats

        static LudoGame PlayOut(MatchConfig cfg, int seed, Action<List<GameEvent>> onEvents)
        {
            var game = new LudoGame(cfg);
            var rolls = new Random(seed);
            var bot = BotFactory.Create(BotDifficulty.Medium, seed);
            while (game.Phase != GamePhase.GameOver)
            {
                var events = game.Phase == GamePhase.AwaitingRoll
                    ? game.ApplyRoll(T.R(game.CurrentSeat, rolls.Next(1, 7)))
                    : game.ApplyMove(bot.ChooseToken(game));
                onEvents(events);
            }
            return game;
        }

        [Test]
        public void Stats_CountEveryCaptureWinAndMatch_ExactlyOnce()
        {
            var stats = new LocalStatsData();
            int expectedCaptures = 0, matches = 12;
            var winners = new int[4];
            for (int i = 0; i < matches; i++)
            {
                var game = PlayOut(MatchConfig.ForPlayerCount(2 + i % 3), 100 + i, ev =>
                {
                    expectedCaptures += ev.Count(e => e.Kind == GameEventKind.TokenCaptured);
                    stats.Record(ev);
                });
                winners[game.FinishOrder[0]]++;
            }
            Assert.AreEqual(matches, stats.MatchesPlayed);
            Assert.AreEqual(expectedCaptures, stats.TotalCaptures);
            Assert.AreEqual(expectedCaptures, stats.TimesCapturedBySeat.Sum(), "every capture has a victim");
            CollectionAssert.AreEqual(winners, stats.WinsBySeat);
            Assert.AreEqual(matches, stats.TotalWins);
            Assert.Greater(expectedCaptures, 0, "the sample should include captures");
        }

        [Test]
        public void Stats_ThroughASession_AreRecordedBeforeTheSave()
        {
            var session = new GameSession(new LudoGame(MatchConfig.ForPlayerCount(2)), new DiceService(new DiceStats()));
            var stats = new LocalStatsData();
            var order = new List<string>();
            session.EventsProduced += ev => { stats.Record(ev); order.Add("stats"); };
            session.StateChanged += s => order.Add("save");

            Assert.IsTrue(session.TryRoll(out _));
            CollectionAssert.AreEqual(new[] { "stats", "save" }, order, "stats are updated in the same step, just before the save");
        }

        [Test]
        public void Stats_Reset_AndNormalizeRepairDamage()
        {
            var s = new LocalStatsData { MatchesPlayed = -5, WinsBySeat = null, CapturesBySeat = new int[2] };
            s.Normalize();
            Assert.AreEqual(0, s.MatchesPlayed);
            Assert.AreEqual(4, s.WinsBySeat.Length);
            s.WinsBySeat[1] = 3; s.MatchesPlayed = 4;
            s.Reset();
            Assert.AreEqual(0, s.TotalWins); Assert.AreEqual(0, s.MatchesPlayed);
        }

        // ------------------------------------------------------------------ fairness report

        [TestCase(11.0705, 5, 0.05)]
        [TestCase(15.0863, 5, 0.01)]
        [TestCase(20.5150, 5, 0.001)]
        [TestCase(35.8880, 5, 1e-6)]
        [TestCase(9.2364, 5, 0.10)]
        [TestCase(3.8415, 1, 0.05)]
        [TestCase(5.9915, 2, 0.05)]
        [TestCase(37.652, 25, 0.05)]
        public void ChiSquarePValue_MatchesPublishedTables(double chi, int df, double p)
        {
            double got = FairnessMath.ChiSquarePValue(chi, df);
            Assert.AreEqual(p, got, p * 0.02, $"chi2={chi}, df={df}");
        }

        [Test]
        public void ChiSquarePValue_EdgeCases()
        {
            Assert.AreEqual(1.0, FairnessMath.ChiSquarePValue(0, 5));
            Assert.AreEqual(1.0, FairnessMath.ChiSquarePValue(-3, 5));
            Assert.That(FairnessMath.ChiSquarePValue(500, 5), Is.LessThan(1e-90));
            Assert.That(FairnessMath.ChiSquarePValue(1e-6, 5), Is.GreaterThan(0.9999));
        }

        static DiceStatsData Data(params int[] faceCounts)
        {
            var d = new DiceStatsData();
            for (int f = 0; f < 6; f++) d.SeatFaceCounts[f] = faceCounts[f]; // all on seat 0
            return d;
        }

        [Test]
        public void Report_FewRolls_RefusesToJudge()
        {
            var r = FairnessReport.Build(Data(5, 3, 4, 2, 6, 10));
            Assert.IsFalse(r.HasVerdict);
            Assert.AreEqual(30, r.TotalRolls);
            StringAssert.Contains("120", r.Verdict);
        }

        [Test]
        public void Report_PerfectlyEvenSample_IsConsistentWithFair()
        {
            var r = FairnessReport.Build(Data(100, 100, 100, 100, 100, 100));
            Assert.IsTrue(r.HasVerdict);
            Assert.AreEqual(0.0, r.ChiSquare, 1e-9);
            Assert.AreEqual(1.0, r.PValue, 1e-9);
            StringAssert.Contains("Consistent with a fair die", r.Verdict);
            foreach (var row in r.Rows) Assert.AreEqual(100.0 / 6.0, row.Percent, 1e-9);
        }

        [Test]
        public void Report_ObviouslyLoadedDie_IsFlagged_ButNotCalledProof()
        {
            var r = FairnessReport.Build(Data(100, 100, 100, 100, 100, 300));
            Assert.Less(r.PValue, 0.001);
            StringAssert.Contains("Unusually uneven", r.Verdict);
            StringAssert.DoesNotContain("cheat", r.Verdict.ToLower());
        }

        [Test]
        public void Report_BarsAndExplainerAndGaps()
        {
            var d = Data(10, 20, 30, 40, 50, 60);
            d.LongestSixGap[2] = 17;
            var r = FairnessReport.Build(d);
            Assert.AreEqual(210, r.TotalRolls);
            Assert.AreEqual(60 / 210.0 * 100, r.Rows[5].Percent, 1e-9);
            foreach (var row in r.Rows) Assert.That(row.Bar, Is.InRange(0f, 1f));
            Assert.Greater(r.Rows[5].Bar, r.Rows[0].Bar);
            Assert.AreEqual(17, r.LongestSixGap[2]);
            Assert.AreEqual(210, r.RollsBySeat.Sum());
            Assert.AreEqual("Every roll is independent. Streaks happen in real randomness.", FairnessReport.Explainer);
            Assert.AreEqual(100.0 / 6.0 / 30.0, FairnessReport.ExpectedBar, 1e-6);
        }

        [Test]
        public void Report_OfRealDiceService_IsUsuallyConsistent_AndEmptyDataIsSafe()
        {
            Assert.IsFalse(FairnessReport.Build(new DiceStatsData()).HasVerdict);
            var stats = new DiceStats(); var dice = new DiceService(stats);
            for (int i = 0; i < 6000; i++) dice.Roll(i & 3);
            var r = FairnessReport.Build(stats.Session);
            Assert.AreEqual(6000, r.TotalRolls);
            Assert.That(r.PValue, Is.GreaterThan(1e-6), "false alarm rate for this check is one in a million");
        }

        // ------------------------------------------------------------------ ui art + turn frame

        [Test]
        public void UiArt_RoundedRect_HasTransparentCornersAndOpaqueCentre()
        {
            const int size = 64;
            byte[] px = UiArt.RoundedRect(size);
            Assert.AreEqual(0, px[3], "bottom-left corner pixel is cut off");
            Assert.AreEqual(255, px[(size / 2 * size + size / 2) * 4 + 3]);
            Assert.AreEqual(255, px[(size / 2 * size + 1) * 4 + 3], "straight edges stay solid so 9-slicing stretches cleanly");
        }

        [Test]
        public void UiArt_SeatShapes_AreDistinctAndFilled()
        {
            var hashes = new HashSet<string>();
            for (int seat = 0; seat < 4; seat++)
            {
                byte[] px = UiArt.SeatShape(seat, 64);
                int opaque = 0;
                for (int i = 3; i < px.Length; i += 4) if (px[i] > 200) opaque++;
                Assert.Greater(opaque, 600, "seat " + seat);
                Assert.IsTrue(hashes.Add(Convert.ToBase64String(System.Security.Cryptography.MD5.Create().ComputeHash(px))));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => UiArt.SeatShape(4, 32));
            Assert.AreEqual(255, UiArt.Disc(32)[(16 * 32 + 16) * 4 + 3]);
        }

        [Test]
        public void TurnFrame_SurroundsAPadWithoutCoveringIt()
        {
            var m = SolidMeshes.BuildTurnFrame();
            Assert.AreEqual(m.VertexCount, m.Normals.Count);
            Assert.AreEqual(4 * 12, m.TriangleCount);
            // nothing inside the 2.8 half-width base pad, everything outside it (the pad is the 5.6 square)
            foreach (var p in m.Positions) Assert.That(Math.Max(Math.Abs(p.X), Math.Abs(p.Z)), Is.GreaterThanOrEqualTo(2.8f));
            Assert.That(m.Positions.Max(p => p.Y), Is.LessThan(0.2f));
        }
    }
}
