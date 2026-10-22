using System;
using System.Collections.Generic;

namespace Ludo.Logic.Audio
{
    public enum Sfx
    {
        DiceRoll = 0, DiceLand, Hop, Pounce, Capture, Home, Finish, Win, EmotePop, Click
    }

    /// <summary>Every sound in the game, synthesised from maths. Original by construction: no samples, no recordings.</summary>
    public static class SoundBank
    {
        public const int SfxCount = 10;
        public const double MusicSeconds = 16.0;

        public static float[] Generate(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.DiceRoll: return DiceRoll();
                case Sfx.DiceLand: return DiceLand();
                case Sfx.Hop: return Hop();
                case Sfx.Pounce: return Pounce();
                case Sfx.Capture: return Capture();
                case Sfx.Home: return Home();
                case Sfx.Finish: return FinishJingle();
                case Sfx.Win: return WinFanfare();
                case Sfx.EmotePop: return EmotePop();
                case Sfx.Click: return Click();
                default: throw new ArgumentOutOfRangeException(nameof(sfx));
            }
        }

        // ------------------------------------------------------------------ effects

        // Plastic die rattling in a cup: a handful of bright clicks over a low rumble.
        static float[] DiceRoll()
        {
            var x = Synth.Buffer(0.5);
            var noise = new Xorshift(7);
            double[] clicks = { 0.00, 0.045, 0.09, 0.15, 0.2, 0.27, 0.33, 0.4, 0.44 };
            for (int c = 0; c < clicks.Length; c++)
            {
                int start = (int)(clicks[c] * Synth.Rate);
                float amp = 0.5f + 0.5f * (float)Math.Sin(c * 1.9 + 0.6);
                for (int i = 0; start + i < x.Length && i < 800; i++)
                    x[start + i] += noise.Next() * Synth.Decay(i / (double)Synth.Rate, 0.004) * amp;
            }
            var rumble = new float[x.Length];
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)Synth.Rate;
                rumble[i] = noise.Next() * 0.25f * (float)Math.Sin(Math.PI * Math.Min(t / 0.5, 1.0));
            }
            Synth.OnePoleLowPass(rumble, 500f);
            for (int i = 0; i < x.Length; i++) x[i] += rumble[i] * 2f;
            Synth.OnePoleHighPass(x, 120f);
            Synth.Finish(x, 0.75);
            return x;
        }

        // A solid thud when the die touches the table.
        static float[] DiceLand()
        {
            var x = Synth.Buffer(0.22);
            var noise = new Xorshift(11);
            double phase = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)Synth.Rate;
                double f = 55.0 + 110.0 * Math.Exp(-t / 0.03);
                phase += f / Synth.Rate;
                x[i] = Synth.Sine(phase) * Synth.Decay(t, 0.07f) + noise.Next() * Synth.Decay(t, 0.004) * 0.5f;
            }
            Synth.Finish(x, 0.9, 0.0005);
            return x;
        }

        // Short rising blip for each square.
        static float[] Hop()
        {
            var x = Synth.Buffer(0.1);
            double phase = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)Synth.Rate;
                phase += (420.0 + 900.0 * t) / Synth.Rate;
                x[i] = Synth.Sine(phase) * Synth.Decay(t, 0.035) * Synth.Attack(t, 0.004);
            }
            Synth.Finish(x, 0.5);
            return x;
        }

        // Rising whoosh of the attacker leaping.
        static float[] Pounce()
        {
            var x = Synth.Buffer(0.28);
            var noise = new Xorshift(21);
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)Synth.Rate / 0.28;
                x[i] = noise.Next() * (float)(t * t * (1.0 - t * 0.2));
            }
            Synth.OnePoleLowPass(x, 2600f);
            Synth.OnePoleHighPass(x, 400f);
            Synth.Finish(x, 0.6, 0.01, 0.02);
            return x;
        }

        // Comic "bonk": a hollow thunk followed by a springy "boing" wobble.
        static float[] Capture()
        {
            var x = Synth.Buffer(0.7);
            var noise = new Xorshift(33);
            double phase = 0, phase2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)Synth.Rate;
                double thunkF = 90.0 + 420.0 * Math.Exp(-t / 0.025);
                phase += thunkF / Synth.Rate;
                float thunk = Synth.Sine(phase) * Synth.Decay(t, 0.09f);

                double tb = Math.Max(0, t - 0.06);
                double vib = Math.Sin(2 * Math.PI * 22.0 * tb) * 60.0 * Math.Exp(-tb / 0.2);
                phase2 += (240.0 + 170.0 * Math.Exp(-tb / 0.12) + vib) / Synth.Rate;
                float boing = t < 0.06 ? 0f : Synth.Triangle(phase2) * Synth.Decay(tb, 0.16f) * 0.55f;

                x[i] = thunk + boing + noise.Next() * Synth.Decay(t, 0.006) * 0.6f;
            }
            Synth.Finish(x, 0.9);
            return x;
        }

        static float[] Bell(double hz, double seconds, double tau)
        {
            var x = Synth.Buffer(seconds);
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)Synth.Rate;
                double p = hz * t;
                x[i] = (Synth.Sine(p) + 0.45f * Synth.Sine(p * 2.01) + 0.2f * Synth.Sine(p * 3.97)) * Synth.Decay(t, tau) * Synth.Attack(t, 0.003);
            }
            return x;
        }

        // A bright ascending arpeggio: a token made it home.
        static float[] Home()
        {
            var x = Synth.Buffer(0.9);
            double[] notes = { 72, 76, 79, 84 };
            for (int i = 0; i < notes.Length; i++) Synth.Mix(x, Bell(Synth.MidiToHz(notes[i]), 0.6, 0.18), i * 0.09, 0.7f);
            Synth.Finish(x, 0.7);
            return x;
        }

        // Longer rising run + chord: a player finished all four tokens.
        static float[] FinishJingle()
        {
            var x = Synth.Buffer(1.5);
            double[] run = { 67, 69, 71, 72, 74, 76, 79 };
            for (int i = 0; i < run.Length; i++) Synth.Mix(x, Bell(Synth.MidiToHz(run[i]), 0.5, 0.15), i * 0.075, 0.6f);
            foreach (double m in new[] { 72.0, 76.0, 79.0, 84.0 }) Synth.Mix(x, Bell(Synth.MidiToHz(m), 1.0, 0.5), 0.55, 0.45f);
            Synth.Finish(x, 0.75);
            return x;
        }

        static float[] Brass(double hz, double seconds)
        {
            var x = Synth.Buffer(seconds);
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)Synth.Rate;
                float env = Synth.Attack(t, 0.03) * (float)Math.Min(1.0, (seconds - t) / 0.12) * (0.8f + 0.2f * Synth.Decay(t, 0.4f));
                x[i] = Synth.Saw(hz * t, 6) * env;
            }
            Synth.OnePoleLowPass(x, 2400f);
            return x;
        }

        // Match win: a small fanfare in C major.
        static float[] WinFanfare()
        {
            var x = Synth.Buffer(2.6);
            var melody = new (double midi, double start, double len)[]
            {
                (67, 0.00, 0.16), (67, 0.18, 0.16), (67, 0.36, 0.16), (72, 0.54, 0.55),
                (69, 1.12, 0.16), (72, 1.30, 0.16), (76, 1.48, 0.85)
            };
            foreach (var n in melody)
            {
                Synth.Mix(x, Brass(Synth.MidiToHz(n.midi), n.len + 0.1), n.start, 0.55f);
                Synth.Mix(x, Brass(Synth.MidiToHz(n.midi - 12), n.len + 0.1), n.start, 0.3f);
            }
            foreach (double m in new[] { 60.0, 64.0, 67.0, 72.0 }) Synth.Mix(x, Brass(Synth.MidiToHz(m), 1.05), 1.48, 0.28f);
            Synth.Mix(x, Bell(Synth.MidiToHz(88), 1.0, 0.35), 1.48, 0.35f);
            Synth.Finish(x, 0.8, 0.002, 0.08);
            return x;
        }

        static float[] EmotePop()
        {
            var x = Synth.Buffer(0.16);
            double phase = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)Synth.Rate;
                phase += (380.0 + 3200.0 * t) / Synth.Rate;
                x[i] = Synth.Sine(phase) * Synth.Decay(t, 0.05) * Synth.Attack(t, 0.003);
            }
            Synth.Finish(x, 0.55);
            return x;
        }

        static float[] Click()
        {
            var x = Synth.Buffer(0.05);
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)Synth.Rate;
                x[i] = Synth.Sine(1300.0 * t) * Synth.Decay(t, 0.008);
            }
            Synth.Finish(x, 0.4, 0.0005, 0.005);
            return x;
        }

        // ------------------------------------------------------------------ music

        static readonly double[][] Chords =
        {
            new[] { 60.0, 64, 67 },   // C
            new[] { 57.0, 60, 64 },   // Am
            new[] { 53.0, 57, 60 },   // F
            new[] { 55.0, 59, 62 }    // G
        };

        static readonly double[] MelodyBars5to8 = { 76, 79, 76, 74,   76, 81, 79, 76,   81, 79, 77, 76,   74, 76, 74, 79 };

        /// <summary>
        /// A 16-second, 120 bpm loop: pad + bass + plucked arpeggio, with a melody on the second half.
        /// Every note finishes before the loop end, so the seam is silent and clickless.
        /// </summary>
        public static float[] GenerateMusic()
        {
            var x = Synth.Buffer(MusicSeconds);
            const double bar = 2.0, beat = 0.5, eighth = 0.25;

            for (int b = 0; b < 8; b++)
            {
                double t0 = b * bar;
                var chord = Chords[b % 4];

                foreach (double m in chord) Synth.Mix(x, Pad(Synth.MidiToHz(m), bar - 0.1), t0, 0.07f);

                Synth.Mix(x, Pluck(Synth.MidiToHz(chord[0] - 24), 0.9, 0.5, true), t0, 0.5f);
                Synth.Mix(x, Pluck(Synth.MidiToHz(chord[0] - 24), 0.9, 0.5, true), t0 + 2 * beat, 0.4f);

                int[] arp = { 0, 1, 2, 1, 2, 1, 0, 1 };
                for (int i = 0; i < 8; i++)
                    Synth.Mix(x, Pluck(Synth.MidiToHz(chord[arp[i]] + 12), 0.4, 0.12, false), t0 + i * eighth, 0.16f);

                if (b >= 4)
                    for (int i = 0; i < 4; i++)
                        Synth.Mix(x, Pluck(Synth.MidiToHz(MelodyBars5to8[(b - 4) * 4 + i]), 0.45, 0.2, false), t0 + i * beat, 0.2f);
            }

            Synth.Finish(x, 0.5, 0.01, 0.05);
            return x;
        }

        static float[] Pad(double hz, double seconds)
        {
            var x = Synth.Buffer(seconds);
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)Synth.Rate;
                float env = (float)(Math.Min(t / 0.35, 1.0) * Math.Min((seconds - t) / 0.4, 1.0));
                x[i] = (Synth.Sine(hz * t) + 0.5f * Synth.Sine(hz * t * 2.003)) * env;
            }
            return x;
        }

        static float[] Pluck(double hz, double seconds, double tau, bool bass)
        {
            var x = Synth.Buffer(seconds);
            for (int i = 0; i < x.Length; i++)
            {
                double t = i / (double)Synth.Rate;
                float wave = bass ? Synth.Sine(hz * t) + 0.3f * Synth.Sine(hz * t * 2) : Synth.Triangle(hz * t) + 0.25f * Synth.Sine(hz * t * 3);
                float release = (float)Math.Min(1.0, (seconds - t) / 0.03);
                x[i] = wave * Synth.Decay(t, tau) * Synth.Attack(t, 0.004) * release;
            }
            return x;
        }
    }
}
