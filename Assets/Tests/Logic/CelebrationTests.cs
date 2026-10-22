using System;
using System.Diagnostics;
using System.Linq;
using Ludo.Logic.Art;
using Ludo.Logic.Audio;
using Ludo.Logic.Geometry;
using NUnit.Framework;

namespace Ludo.Logic.Tests
{
    [TestFixture]
    public class CelebrationTests
    {
        // ------------------------------------------------------------------ emote art

        [Test]
        public void EveryEmoteFrame_IsDrawn_TransparentAtTheEdges_AndNotMostlyEmpty()
        {
            foreach (int size in new[] { 64, 96 })
                for (int e = 0; e < Emotes.Count; e++)
                    for (int f = 0; f < Emotes.Frames; f++)
                    {
                        byte[] px = EmoteArt.Render((EmoteId)e, f, size);
                        Assert.AreEqual(size * size * 4, px.Length);
                        int opaque = 0;
                        for (int i = 0; i < size * size; i++) if (px[i * 4 + 3] > 200) opaque++;
                        Assert.That(opaque, Is.GreaterThan(size * size * 0.04), $"{(EmoteId)e} frame {f} nearly empty");
                        Assert.That(opaque, Is.LessThan(size * size * 0.8), $"{(EmoteId)e} frame {f} fills the whole cell");

                        for (int k = 0; k < size; k++)
                        {
                            Assert.AreEqual(0, px[(k) * 4 + 3], $"{(EmoteId)e}/{f} bottom edge");
                            Assert.AreEqual(0, px[((size - 1) * size + k) * 4 + 3], $"{(EmoteId)e}/{f} top edge");
                            Assert.AreEqual(0, px[(k * size) * 4 + 3], $"{(EmoteId)e}/{f} left edge");
                            Assert.AreEqual(0, px[(k * size + size - 1) * 4 + 3], $"{(EmoteId)e}/{f} right edge");
                        }
                    }
        }

        static string Hash(byte[] b) => Convert.ToBase64String(System.Security.Cryptography.MD5.Create().ComputeHash(b));

        [Test]
        public void EmotesAreDistinct_AndEveryEmoteActuallyAnimates()
        {
            var all = new System.Collections.Generic.HashSet<string>();
            for (int e = 0; e < Emotes.Count; e++)
            {
                var frames = Enumerable.Range(0, Emotes.Frames).Select(f => Hash(EmoteArt.Render((EmoteId)e, f, 64))).ToArray();
                Assert.AreEqual(Emotes.Frames, frames.Distinct().Count(), $"{(EmoteId)e} has duplicate frames");
                foreach (var h in frames) Assert.IsTrue(all.Add(h), $"{(EmoteId)e} repeats another emote's frame");
            }
        }

        [Test]
        public void Sheet_PacksFramesAsColumnsAndEmotesAsRows()
        {
            byte[] sheet = EmoteArt.RenderSheet(64, out int w, out int h);
            Assert.AreEqual(64 * Emotes.Frames, w);
            Assert.AreEqual(64 * Emotes.Count, h);
            Assert.AreEqual(w * h * 4, sheet.Length);

            byte[] single = EmoteArt.Render(EmoteId.Heart, 2, 64);
            int row = (int)EmoteId.Heart;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    Assert.AreEqual(single[(y * 64 + x) * 4 + 3], sheet[(((row * 64) + y) * w + 2 * 64 + x) * 4 + 3]);
        }

        [Test]
        public void EmoteArt_RejectsBadArguments()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => EmoteArt.Render(EmoteId.Laugh, 4, 32));
            Assert.Throws<ArgumentOutOfRangeException>(() => EmoteArt.Render((EmoteId)99, 0, 32));
        }

        [Test]
        public void EmoteSheetBuildsFastEnoughToDoAtStartup()
        {
            var sw = Stopwatch.StartNew();
            EmoteArt.RenderSheet(96, out _, out _);
            Assert.That(sw.ElapsedMilliseconds, Is.LessThan(1500), "desktop time; a phone is slower, so keep this small");
            TestContext.WriteLine("emote sheet 96px: " + sw.ElapsedMilliseconds + " ms");
        }

        [Test]
        public void Reactions_AreDeterministicWrapAroundAndFitTheMoment()
        {
            for (int i = -7; i < 20; i++)
            {
                Assert.That(new[] { EmoteId.Taunt, EmoteId.Laugh, EmoteId.Cool }, Does.Contain(EmoteReactions.Gloat(i)));
                Assert.That(new[] { EmoteId.Cry, EmoteId.Angry, EmoteId.Shocked }, Does.Contain(EmoteReactions.Sulk(i)));
                Assert.That(new[] { EmoteId.Heart, EmoteId.ThumbsUp, EmoteId.Cool }, Does.Contain(EmoteReactions.Cheer(i)));
                Assert.That(new[] { EmoteId.Clap, EmoteId.Shocked, EmoteId.ThumbsUp }, Does.Contain(EmoteReactions.Applaud(i)));
            }
            Assert.AreEqual(EmoteReactions.Gloat(1), EmoteReactions.Gloat(4));
            Assert.AreEqual(3, Enumerable.Range(0, 3).Select(EmoteReactions.Gloat).Distinct().Count(), "variety");
            Assert.AreEqual(Emotes.Count, Emotes.Names.Length);
        }

        // ------------------------------------------------------------------ audio

        static readonly Sfx[] AllSfx = Enumerable.Range(0, SoundBank.SfxCount).Select(i => (Sfx)i).ToArray();

        static void AssertSane(float[] x, string name)
        {
            float peak = 0, sumSq = 0;
            foreach (float v in x)
            {
                Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), name + " contains NaN/Inf");
                peak = Math.Max(peak, Math.Abs(v));
                sumSq += v * v;
            }
            Assert.That(peak, Is.LessThanOrEqualTo(1.0f), name + " clips");
            Assert.That(peak, Is.GreaterThan(0.2f), name + " is too quiet");
            Assert.That(Math.Sqrt(sumSq / x.Length), Is.GreaterThan(0.01), name + " is basically silent");
            Assert.That(Math.Abs(x[0]), Is.LessThan(0.01f), name + " starts with a click");
            Assert.That(Math.Abs(x[x.Length - 1]), Is.LessThan(0.01f), name + " ends with a click");
        }

        [Test]
        public void EverySoundEffect_IsSaneAndHasASensibleLength()
        {
            var limits = new System.Collections.Generic.Dictionary<Sfx, (double min, double max)>
            {
                [Sfx.DiceRoll] = (0.3, 0.8), [Sfx.DiceLand] = (0.1, 0.4), [Sfx.Hop] = (0.05, 0.2), [Sfx.Pounce] = (0.15, 0.5),
                [Sfx.Capture] = (0.4, 1.0), [Sfx.Home] = (0.5, 1.5), [Sfx.Finish] = (1.0, 2.5), [Sfx.Win] = (2.0, 4.0),
                [Sfx.EmotePop] = (0.08, 0.3), [Sfx.Click] = (0.02, 0.12)
            };
            foreach (var sfx in AllSfx)
            {
                float[] x = SoundBank.Generate(sfx);
                AssertSane(x, sfx.ToString());
                double seconds = x.Length / (double)Synth.Rate;
                Assert.That(seconds, Is.InRange(limits[sfx].min, limits[sfx].max), sfx + " duration");
            }
        }

        [Test]
        public void SoundEffects_AreAllDifferent()
        {
            var hashes = AllSfx.Select(s => Hash(SoundBank.Generate(s).SelectMany(BitConverter.GetBytes).ToArray())).ToArray();
            Assert.AreEqual(hashes.Length, hashes.Distinct().Count());
        }

        [Test]
        public void Generation_IsDeterministic()
        {
            foreach (var sfx in AllSfx)
                CollectionAssert.AreEqual(SoundBank.Generate(sfx), SoundBank.Generate(sfx), sfx + " must be reproducible");
        }

        [Test]
        public void Music_IsExactlySixteenSecondsAndLoopsWithoutAClick()
        {
            float[] m = SoundBank.GenerateMusic();
            Assert.AreEqual((int)(SoundBank.MusicSeconds * Synth.Rate), m.Length);
            AssertSane(m, "music");
            Assert.That(m.Max(), Is.LessThan(0.55f), "music must sit under the effects");
            // the loop seam is silent: the last and first 2 ms are (nearly) zero, so wrapping around cannot click
            int n = Synth.Rate / 500;
            Assert.That(m.Skip(m.Length - n).Max(v => Math.Abs(v)), Is.LessThan(0.03f));
            Assert.That(m.Take(n).Max(v => Math.Abs(v)), Is.LessThan(0.03f));
        }

        [Test]
        public void Music_HasEnergyThroughoutAndVariesBetweenSections()
        {
            float[] m = SoundBank.GenerateMusic();
            int quarter = m.Length / 4;
            var rms = Enumerable.Range(0, 4).Select(q => Math.Sqrt(m.Skip(q * quarter).Take(quarter).Sum(v => (double)v * v) / quarter)).ToArray();
            foreach (double r in rms) Assert.That(r, Is.GreaterThan(0.02), "no dead sections");
            Assert.That(rms[3], Is.GreaterThan(rms[0]), "the melody section is fuller");
        }

        [Test]
        public void AllAudioGeneratesFastEnoughForStartup()
        {
            var sw = Stopwatch.StartNew();
            foreach (var sfx in AllSfx) SoundBank.Generate(sfx);
            SoundBank.GenerateMusic();
            TestContext.WriteLine("all audio: " + sw.ElapsedMilliseconds + " ms");
            Assert.That(sw.ElapsedMilliseconds, Is.LessThan(3000));
        }

        [Test]
        public void HopIsHigherPitchedAtTheEndThanTheStart()
        {
            float[] hop = SoundBank.Generate(Sfx.Hop);
            Assert.That(ZeroCrossings(hop, hop.Length / 2, hop.Length * 3 / 4), Is.GreaterThan(ZeroCrossings(hop, hop.Length / 10, hop.Length / 4)), "chirps upward");
            float[] bonk = SoundBank.Generate(Sfx.Capture);
            Assert.That(ZeroCrossings(bonk, 0, bonk.Length / 10), Is.GreaterThan(ZeroCrossings(bonk, bonk.Length / 3, bonk.Length / 3 + bonk.Length / 10)), "bonk drops in pitch");
        }

        static int ZeroCrossings(float[] x, int from, int to)
        {
            int n = 0;
            for (int i = from + 1; i < to; i++) if ((x[i - 1] < 0) != (x[i] < 0)) n++;
            return n;
        }

        // ------------------------------------------------------------------ haptics

        [Test]
        public void HapticPatterns_AreValidAndEscalate()
        {
            int prevTotal = 0;
            foreach (HapticKind k in Enum.GetValues(typeof(HapticKind)))
            {
                HapticPatterns.Get(k, out long[] timings, out int amp);
                Assert.That(amp, Is.InRange(1, 255));
                Assert.That(timings.Length, Is.GreaterThanOrEqualTo(2));
                Assert.AreEqual(0, timings.Length % 2, "off/on pairs");
                Assert.AreEqual(0L, timings[0], "starts immediately");
                Assert.That(timings.Max(), Is.LessThan(500), "no half-second buzz");
                int total = (int)timings.Sum();
                Assert.That(total, Is.GreaterThanOrEqualTo(prevTotal), k + " should feel at least as big as the previous kind");
                prevTotal = total;
            }
        }

        [Test]
        public void Ordinals_AreEnglish()
        {
            var expected = new System.Collections.Generic.Dictionary<int, string>
            {
                [1] = "1st", [2] = "2nd", [3] = "3rd", [4] = "4th", [10] = "10th", [11] = "11th", [12] = "12th",
                [13] = "13th", [21] = "21st", [22] = "22nd", [23] = "23rd", [101] = "101st", [111] = "111th"
            };
            foreach (var kv in expected) Assert.AreEqual(kv.Value, Ordinal.Of(kv.Key));
        }

        // ------------------------------------------------------------------ celebration meshes + podium

        static void AssertWindingMatchesNormals(MeshData m)
        {
            for (int t = 0; t < m.TriangleCount; t++)
            {
                Vec3 a = m.Positions[m.Triangles[t * 3]], b = m.Positions[m.Triangles[t * 3 + 1]], c = m.Positions[m.Triangles[t * 3 + 2]];
                Vec3 face = Vec3.Cross(b - a, c - a);
                Vec3 avg = m.Normals[m.Triangles[t * 3]] + m.Normals[m.Triangles[t * 3 + 1]] + m.Normals[m.Triangles[t * 3 + 2]];
                Assert.That(Vec3.Dot(face, avg), Is.GreaterThan(0f), "triangle " + t);
            }
        }

        [Test]
        public void CelebrationMeshes_AreWellFormedAndWoundOutward()
        {
            foreach (var (name, m) in new[]
            {
                ("crown", SolidMeshes.BuildCrown()), ("podium", SolidMeshes.BuildPodium()),
                ("star", SolidMeshes.BuildStarPiece()), ("confetti", SolidMeshes.BuildConfettiPiece())
            })
            {
                Assert.That(m.TriangleCount, Is.GreaterThan(8), name);
                Assert.AreEqual(m.VertexCount, m.Normals.Count);
                foreach (int i in m.Triangles) Assert.That(i, Is.InRange(0, m.VertexCount - 1));
                AssertWindingMatchesNormals(m);
            }
        }

        [Test]
        public void Crown_HasFivePointsAndFitsAPawnBase()
        {
            var m = SolidMeshes.BuildCrown();
            Assert.That(m.Positions.Max(p => p.Y), Is.InRange(0.7f, 0.8f));
            Assert.That(m.Positions.Min(p => p.Y), Is.EqualTo(0f).Within(1e-4f));
            float r = m.Positions.Max(p => (float)Math.Sqrt(p.X * p.X + p.Z * p.Z));
            Assert.That(r, Is.InRange(0.5f, 0.75f), "fits between the four base slots");
            Assert.That(m.TriangleCount, Is.LessThan(2500));
        }

        [Test]
        public void Podium_FirstIsHighestAndCentre_AllFourSlotsDistinct()
        {
            float h1 = 0, prev = float.MaxValue;
            var xs = new System.Collections.Generic.HashSet<float>();
            for (int rank = 1; rank <= 4; rank++)
            {
                PodiumLayout.Slot(rank, out float x, out float h);
                Assert.IsTrue(xs.Add(x));
                Assert.That(h, Is.LessThan(prev), "heights strictly decrease with rank");
                prev = h;
                if (rank == 1) { h1 = h; Assert.AreEqual(0f, x); }
            }
            Assert.That(h1, Is.GreaterThan(1.2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => PodiumLayout.Slot(0, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => PodiumLayout.Slot(5, out _, out _));

            var m = SolidMeshes.BuildPodium();
            Assert.That(m.Positions.Max(p => p.Y), Is.EqualTo(h1).Within(1e-3f), "tallest block is first place");
        }
    }
}
