using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    /// <summary>
    /// Fairness rule 1 ("no other code path may produce a roll") enforced mechanically:
    /// these tests read the logic source and fail the build the day someone sneaks in a second dice.
    /// </summary>
    [TestFixture]
    public class SourceGuardTests
    {
        static string LogicDir([CallerFilePath] string here = "")
        {
            var candidates = new[]
            {
                Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here) ?? "", "..", "..", "Game", "Logic")),
                Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Assets", "Game", "Logic")),
                Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Game", "Logic"))
            };
            foreach (var c in candidates) if (Directory.Exists(c)) return c;
            Assert.Fail("Cannot find Assets/Game/Logic; looked in: " + string.Join(" | ", candidates));
            return null;
        }

        static (string rel, string code)[] Sources()
        {
            string root = LogicDir();
            return Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
                .Select(f => (rel: f.Substring(root.Length + 1).Replace('\\', '/'), code: StripComments(File.ReadAllText(f))))
                .ToArray();
        }

        static string StripComments(string s)
        {
            s = Regex.Replace(s, @"/\*.*?\*/", "", RegexOptions.Singleline);
            return Regex.Replace(s, @"//[^\r\n]*", "");
        }

        [Test]
        public void SourcesWereFound()
        {
            Assert.That(Sources().Length, Is.GreaterThan(10));
        }

        [Test]
        public void LogicAssemblyHasNoUnityDependency()
        {
            foreach (var (rel, code) in Sources())
                Assert.IsFalse(Regex.IsMatch(code, @"\bUnity(Engine|Editor)\b"), rel + " references Unity");
        }

        [Test]
        public void OnlyDiceServiceTouchesTheCryptoRng()
        {
            foreach (var (rel, code) in Sources())
            {
                if (rel == "Dice/DiceService.cs")
                {
                    Assert.IsTrue(code.Contains("RandomNumberGenerator.GetInt32(1, 7)"), "DiceService must draw with GetInt32(1, 7)");
                    continue;
                }
                Assert.IsFalse(code.Contains("RandomNumberGenerator"), rel + " uses the RNG");
            }
        }

        [Test]
        public void NoOtherRandomSourceExistsOutsideBots()
        {
            foreach (var (rel, code) in Sources())
            {
                if (rel.StartsWith("Bots/")) continue;
                Assert.IsFalse(Regex.IsMatch(code, @"\bRandom\b"), rel + " uses a Random");
                Assert.IsFalse(Regex.IsMatch(code, @"\bGuid\b|\bNewGuid\b"), rel + " uses Guid");
            }
        }

        [Test]
        public void OnlyDiceServiceCanMintARollResult()
        {
            foreach (var (rel, code) in Sources())
            {
                if (rel == "Dice/DiceService.cs") continue;
                Assert.IsFalse(Regex.IsMatch(code, @"new\s+RollResult\s*\("), rel + " fabricates a RollResult");
            }
        }

        [Test]
        public void BotsCannotSeeOrTriggerRolls()
        {
            foreach (var (rel, code) in Sources().Where(s => s.rel.StartsWith("Bots/")))
                Assert.IsFalse(
                    Regex.IsMatch(code, @"\b(DiceService|DiceStats|DiceStatsData|RollResult|RandomNumberGenerator|GameSession|ApplyRoll|ApplyMove)\b"),
                    rel + " reaches for dice or game mutation");
        }

        [Test]
        public void RulesAndDiceNeverReadTheClock()
        {
            foreach (var (rel, code) in Sources().Where(s => !s.rel.StartsWith("Bots/")))
                Assert.IsFalse(Regex.IsMatch(code, @"\b(DateTime|DateTimeOffset|Stopwatch|TickCount|Environment\.Tick)\b"), rel + " reads time");
        }

        [Test]
        public void TheEngineNeverReadsDiceStatistics()
        {
            foreach (var (rel, code) in Sources().Where(s => s.rel.StartsWith("Rules/")))
                Assert.IsFalse(Regex.IsMatch(code, @"\b(DiceService|DiceStats|DiceStatsData)\b"), rel + " depends on dice internals");
        }
    }
}
