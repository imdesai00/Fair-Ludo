using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ludo.Logic.Art;
using Ludo.Logic.Data;
using Ludo.Logic.Geometry;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class LocalDataTests
    {
        string dir;

        [SetUp] public void MakeDir() { dir = Path.Combine(Path.GetTempPath(), "ludo-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); }
        [TearDown] public void DeleteDir() { try { Directory.Delete(dir, true); } catch (IOException) { } }

        // ------------------------------------------------------------------ atomic file

        [Test]
        public void Write_ThenRead_RoundTripsAndKeepsPreviousVersionAsBackup()
        {
            string p = Path.Combine(dir, "save.json");
            AtomicFile.Write(p, "{\"v\":1}");
            Assert.AreEqual("{\"v\":1}", AtomicFile.Read(p, null));
            Assert.IsFalse(File.Exists(AtomicFile.BackupPath(p)), "nothing to back up on the first write");

            AtomicFile.Write(p, "{\"v\":2}");
            Assert.AreEqual("{\"v\":2}", AtomicFile.Read(p, null));
            Assert.AreEqual("{\"v\":1}", File.ReadAllText(AtomicFile.BackupPath(p)), "previous version kept");
            Assert.IsFalse(File.Exists(AtomicFile.TempPath(p)), "no temp file left behind");
        }

        [Test]
        public void Read_FallsBackToTheBackup_WhenTheMainFileIsCorrupt()
        {
            string p = Path.Combine(dir, "save.json");
            Func<string, bool> looksLikeJson = t => t.TrimStart().StartsWith("{") && t.TrimEnd().EndsWith("}");
            AtomicFile.Write(p, "{\"good\":1}");
            AtomicFile.Write(p, "{\"newer\":2}");
            File.WriteAllText(p, "{\"half written...");            // simulate a torn write / bad flash block

            Assert.AreEqual("{\"good\":1}", AtomicFile.Read(p, looksLikeJson), "falls back to the last good version");
        }

        [Test]
        public void Read_WhenBothAreBadOrMissing_ReturnsNullInsteadOfThrowing()
        {
            string p = Path.Combine(dir, "save.json");
            Assert.IsNull(AtomicFile.Read(p, null), "no file at all");
            File.WriteAllText(p, "garbage"); File.WriteAllText(AtomicFile.BackupPath(p), "more garbage");
            Assert.IsNull(AtomicFile.Read(p, t => t.StartsWith("{")));
        }

        [Test]
        public void Read_IgnoresALeftoverTempFromAnInterruptedWrite()
        {
            string p = Path.Combine(dir, "save.json");
            AtomicFile.Write(p, "{\"ok\":true}");
            File.WriteAllText(AtomicFile.TempPath(p), "{\"half\":");          // process died after creating the temp file
            Assert.AreEqual("{\"ok\":true}", AtomicFile.Read(p, null));
            AtomicFile.Write(p, "{\"ok\":2}");                                 // and the next save simply overwrites the stale temp
            Assert.AreEqual("{\"ok\":2}", AtomicFile.Read(p, null));
        }

        [Test]
        public void Write_CreatesMissingDirectories_AndHandlesLargeAndUnicodeText()
        {
            string p = Path.Combine(dir, "a", "b", "save.json");
            string big = "{\"x\":\"" + new string('é', 200000) + "\"}";
            AtomicFile.Write(p, big);
            Assert.AreEqual(big, AtomicFile.Read(p, null));
            Assert.Throws<ArgumentException>(() => AtomicFile.Write("", "x"));
        }

        // ------------------------------------------------------------------ profile

        [Test]
        public void Profile_NormalizesNameAndAvatar()
        {
            var p = new PlayerProfile { Name = "   ", Avatar = 9 };
            p.Normalize();
            Assert.AreEqual(PlayerProfile.Names[0], p.Name);
            Assert.AreEqual(0, p.Avatar);

            p.Name = "  A very very long player name indeed  ";
            p.Normalize();
            Assert.AreEqual(PlayerProfile.MaxNameLength, p.Name.Length);
            Assert.AreEqual(p.Name, p.Name.Trim());
            Assert.IsTrue(PlayerProfile.Names.All(n => n.Length >= 2 && n.Length <= PlayerProfile.MaxNameLength));
            Assert.AreEqual(PlayerProfile.Names.Length, PlayerProfile.Names.Distinct().Count());
        }

        [Test]
        public void Profile_StepsThroughNamesAndAvatarsAndWraps()
        {
            var p = new PlayerProfile();
            p.StepName(-1);
            Assert.AreEqual(PlayerProfile.Names[PlayerProfile.Names.Length - 1], p.Name);
            p.StepName(1);
            Assert.AreEqual(PlayerProfile.Names[0], p.Name);
            p.Name = "Custom";
            p.StepName(1);
            Assert.AreEqual(PlayerProfile.Names[0], p.Name, "a custom name steps back into the presets");

            p.Avatar = 3; p.StepAvatar(1); Assert.AreEqual(0, p.Avatar);
            p.StepAvatar(-1); Assert.AreEqual(3, p.Avatar);
        }

        [Test]
        public void PlayerNames_YouGetYourName_BotsGetFriendlyOnes_ExtraHumansAreNumbered()
        {
            var vs = MatchSetup.Default(SetupMode.VsBots);
            Assert.AreEqual("Ace", PlayerNames.For(vs, 0, "Ace"));
            Assert.AreEqual("You", PlayerNames.Subtitle(vs, 0));
            Assert.AreEqual("Pixel", PlayerNames.For(vs, 1, "Ace"));
            Assert.AreEqual("Medium bot", PlayerNames.Subtitle(vs, 1));
            Assert.AreEqual(PlayerNames.Bots.Length, PlayerNames.Bots.Distinct().Count());

            var pp = MatchSetup.Default(SetupMode.PassAndPlay);
            pp.Roles[2] = (int)SeatRole.Bot; pp.BotLevels[2] = 2;
            Assert.AreEqual("Ace", PlayerNames.For(pp, 0, "Ace"));
            Assert.AreEqual("Player 2", PlayerNames.For(pp, 1, "Ace"));
            Assert.AreEqual("Nova", PlayerNames.For(pp, 2, "Ace"));
            Assert.AreEqual("Hard bot", PlayerNames.Subtitle(pp, 2));
            Assert.AreEqual("", PlayerNames.For(pp, 3, "Ace"));
            Assert.AreEqual("Human", PlayerNames.Subtitle(pp, 1));
        }

        // ------------------------------------------------------------------ history

        static MatchRecord Rec(long ticks, params int[] order) => new MatchRecord { UtcTicks = ticks, Order = order };

        [Test]
        public void History_KeepsNewestFirst_AndCapsItself()
        {
            var h = new MatchHistory();
            for (int i = 0; i < MatchHistory.MaxEntries + 20; i++) h.Add(Rec(i, 1, 0));
            Assert.AreEqual(MatchHistory.MaxEntries, h.Entries.Count);
            Assert.AreEqual(MatchHistory.MaxEntries + 19, h.Entries[0].UtcTicks, "newest first");
            Assert.AreEqual(20, h.Entries[MatchHistory.MaxEntries - 1].UtcTicks, "oldest dropped");
            h.Clear();
            Assert.AreEqual(0, h.Entries.Count);
            Assert.Throws<ArgumentNullException>(() => h.Add(null));
        }

        [Test]
        public void Record_FromAFinishedGame_HasWinnerOrderAndRoles()
        {
            var setup = MatchSetup.Default(SetupMode.VsBots);
            var game = new LudoGame(setup.ToConfig(new RuleSettings()));
            var rolls = new Random(5); var bot = Bots.BotFactory.Create(Bots.BotDifficulty.Medium, 5);
            while (game.Phase != GamePhase.GameOver)
                if (game.Phase == GamePhase.AwaitingRoll) game.ApplyRoll(T.R(game.CurrentSeat, rolls.Next(1, 7))); else game.ApplyMove(bot.ChooseToken(game));

            var r = MatchHistory.Record(game, setup, 12345);
            Assert.AreEqual(12345, r.UtcTicks);
            Assert.AreEqual(game.FinishOrder[0], r.WinnerSeat);
            Assert.AreEqual(4, r.Order.Length);
            Assert.AreEqual(1, r.PlaceOf(r.WinnerSeat));
            Assert.AreEqual(4, r.PlaceOf(r.Order[3]));
            CollectionAssert.AreEqual(setup.Roles, r.Roles);
            r.Roles[0] = 99;
            Assert.AreNotEqual(99, setup.Roles[0], "the record owns its own copy");
        }

        [Test]
        public void History_NormalizeRepairsDamage()
        {
            var h = new MatchHistory { Entries = new List<MatchRecord> { null, new MatchRecord { Roles = null, Order = new[] { 2, 2, 9, -1, 1 } } } };
            h.Normalize();
            Assert.AreEqual(1, h.Entries.Count);
            CollectionAssert.AreEqual(new[] { 2, 1 }, h.Entries[0].Order);
            Assert.AreEqual(4, h.Entries[0].Roles.Length);
            Assert.AreEqual(-1, new MatchRecord().WinnerSeat);
            Assert.AreEqual(0, h.Entries[0].PlaceOf(3));
        }

        [TestCase(0, "just now")] [TestCase(59, "just now")] [TestCase(60, "1 min ago")] [TestCase(3599, "59 min ago")]
        [TestCase(3600, "1 h ago")] [TestCase(86399, "23 h ago")] [TestCase(86400, "yesterday")] [TestCase(2 * 86400, "2 days ago")]
        [TestCase(29 * 86400, "29 days ago")] [TestCase(30 * 86400, "over a month ago")] [TestCase(-500, "just now")]
        public void TimeAgo_ReadsNaturally(long secondsAgo, string expected) =>
            Assert.AreEqual(expected, MatchHistory.TimeAgo(secondsAgo * TimeSpan.TicksPerSecond + 1000, 1000));

        [Test]
        public void HistoryText_SpeaksToYouInVsBots_AndNamesTheWinnerInPassAndPlay()
        {
            long now = 10_000L * TimeSpan.TicksPerSecond, then = now - 5 * 60 * TimeSpan.TicksPerSecond;
            var vsWin = new MatchRecord { UtcTicks = then, Mode = 0, Roles = new[] { 1, 2, 2, 2 }, Order = new[] { 0, 2, 1, 3 } };
            Assert.AreEqual("Vs Bots", MatchHistory.ModeName(vsWin));
            Assert.AreEqual("You won! - 5 min ago", MatchHistory.Detail(vsWin, "Ace", now));

            var vsLoss = new MatchRecord { UtcTicks = then, Mode = 0, Roles = new[] { 1, 2, 2, 2 }, Order = new[] { 1, 0, 2, 3 } };
            Assert.AreEqual("You finished 2nd - Pixel won - 5 min ago", MatchHistory.Detail(vsLoss, "Ace", now));

            var dnf = new MatchRecord { UtcTicks = then, Mode = 0, Roles = new[] { 1, 2, 0, 0 }, Order = new[] { 1 } };
            Assert.AreEqual("You did not finish - Pixel won - 5 min ago", MatchHistory.Detail(dnf, "Ace", now));

            var pass = new MatchRecord { UtcTicks = then, Mode = 1, Roles = new[] { 1, 1, 2, 0 }, Order = new[] { 1, 0, 2 } };
            Assert.AreEqual("Pass & Play", MatchHistory.ModeName(pass));
            Assert.AreEqual("Player 2 won - 3 players - 5 min ago", MatchHistory.Detail(pass, "Ace", now));
            Assert.AreEqual("? won - 0 players - just now", MatchHistory.Detail(new MatchRecord { UtcTicks = now, Mode = 1 }, "Ace", now));
        }

        // ------------------------------------------------------------------ save document

        [Test]
        public void SaveData_Defaults_AreValidAndNormalizeIsIdempotent()
        {
            var s = new SaveData();
            s.Normalize(4);
            Assert.AreEqual(SaveData.CurrentSchema, s.Version);
            Assert.IsTrue(s.Setup.IsValid(out _));
            Assert.IsFalse(s.HasMatch);
            var again = new SaveData(); again.Normalize(4); again.Normalize(4);
            Assert.AreEqual(s.MusicVolume, again.MusicVolume);
        }

        [Test]
        public void SaveData_RepairsEverythingThatCanGoWrong()
        {
            var s = new SaveData
            {
                Version = 1, Profile = null, History = null, Stats = null, Rules = null, Setup = null, MatchSetup = null, Lifetime = null,
                SeatKinds = new int[2], BotLevels = null, Theme = 99, Graphics = -3, CameraFocus = 7, MusicVolume = float.NaN, SfxVolume = 5f,
                HasMatch = true, Match = new GameSnapshot()           // an unrestorable "match in progress"
            };
            s.Normalize(4);
            Assert.AreEqual(0, s.Theme); Assert.AreEqual(0, s.Graphics); Assert.AreEqual(1, s.CameraFocus);
            Assert.AreEqual(0f, s.MusicVolume); Assert.AreEqual(1f, s.SfxVolume);
            Assert.IsFalse(s.HasMatch, "an unrestorable match must never be offered as Resume");
            Assert.IsNull(s.Match);
            Assert.AreEqual(4, s.SeatKinds.Length); Assert.AreEqual(4, s.BotLevels.Length);
            Assert.IsNotNull(s.Profile); Assert.IsNotNull(s.History); Assert.IsNotNull(s.Stats); Assert.IsNotNull(s.Rules);
            Assert.AreEqual(SaveData.CurrentSchema, s.Version);
        }

        [Test]
        public void SaveData_KeepsAValidMatchInProgress()
        {
            var game = new LudoGame(MatchConfig.ForPlayerCount(4));
            game.ApplyRoll(T.R(0, 6));
            var s = new SaveData { HasMatch = true, Match = game.ToSnapshot() };
            s.Normalize(4);
            Assert.IsTrue(s.HasMatch);
            Assert.IsTrue(LudoGame.TryRestore(s.Match, out _));
        }

        // ------------------------------------------------------------------ ui art

        [Test]
        public void VerticalGradient_RunsFromTopColourToBottomColour()
        {
            var top = Rgba.FromBytes(255, 0, 0); var bottom = Rgba.FromBytes(0, 0, 255);
            byte[] px = UiArt.VerticalGradient(4, 64, top, bottom);
            Assert.AreEqual(4 * 64 * 4, px.Length);
            int topRow = 63 * 4 * 4, bottomRow = 0;
            Assert.AreEqual(255, px[topRow]); Assert.AreEqual(0, px[topRow + 2]);
            Assert.AreEqual(0, px[bottomRow]); Assert.AreEqual(255, px[bottomRow + 2]);
            int mid = 32 * 4 * 4;
            Assert.That(px[mid], Is.InRange(120, 135)); Assert.That(px[mid + 2], Is.InRange(120, 135));
            Assert.AreEqual(255, px[3]);
            Assert.AreEqual(4 * 1 * 4, UiArt.VerticalGradient(4, 1, top, bottom).Length, "one-row gradients do not divide by zero");
        }

        [Test]
        public void DiceFaces_PipAreaGrowsWithTheValue_AndTheTapFaceIsDistinct()
        {
            int Ink(byte[] px) { int n = 0; for (int i = 0; i < px.Length; i += 4) if (px[i + 3] > 200 && px[i] < 120 && px[i + 1] < 120) n++; return n; }
            int one = Ink(UiArt.DiceFace(2, 96)) / 2;
            Assert.That(one, Is.GreaterThan(80));
            for (int v = 2; v <= 6; v++) Assert.That(Ink(UiArt.DiceFace(v, 96)) / (float)(one * v), Is.InRange(0.8f, 1.2f), "value " + v);

            var hashes = new HashSet<string>();
            for (int v = 0; v <= 6; v++) Assert.IsTrue(hashes.Add(Convert.ToBase64String(System.Security.Cryptography.MD5.Create().ComputeHash(UiArt.DiceFace(v, 64)))), "face " + v);
            Assert.AreEqual(0, UiArt.DiceFace(3, 64)[3], "rounded corner is transparent");
            Assert.Throws<ArgumentOutOfRangeException>(() => UiArt.DiceFace(7, 32));
        }
    }
}
