using System;
using System.Collections;
using System.Collections.Generic;
using Ludo.Logic;
using Ludo.Logic.Audio;
using Ludo.Logic.Geometry;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>
    /// The "fun layer": capture pounce + bonk + slow-motion, home confetti, finish crown + fireworks,
    /// and the winners' podium. Pure choreography: it never reads or writes game state.
    /// Every routine takes a skip predicate and every particle/shake/slow-mo is a no-op under Reduce motion.
    /// </summary>
    public sealed class CelebrationDirector : MonoBehaviour
    {
        static readonly Vector3 StageOrigin = new Vector3(40f, 0f, 7f);

        BoardView board;
        CameraRig rig;
        Fx fx;
        AudioManager audio;
        EmoteSystem emotes;
        HudUI ui;

        readonly Dictionary<int, CrownView> crowns = new Dictionary<int, CrownView>();
        GameObject podium;
        Coroutine podiumRoutine;
        int reactionCounter;

        public void Init(BoardView b, CameraRig r, Fx effects, AudioManager a, EmoteSystem e, HudUI hud)
        {
            board = b; rig = r; fx = effects; audio = a; emotes = e; ui = hud;
        }

        void OnDisable() => Time.timeScale = 1f;

        /// <summary>Remove crowns / podium and restore normal time. Call when a match ends, restarts or is abandoned.</summary>
        public void Clear()
        {
            Time.timeScale = 1f;
            if (podiumRoutine != null) { StopCoroutine(podiumRoutine); podiumRoutine = null; }
            if (podium != null) { Destroy(podium); podium = null; }
            foreach (var c in crowns.Values) if (c != null) Destroy(c.gameObject);
            crowns.Clear();
            emotes.HideAll();
        }

        static Vector3 CornerCentre(int seat, float y = 0.1f)
        {
            var c = BoardLayout.BaseCenter(seat);
            return new Vector3(c.X, y, c.Y);
        }

        IEnumerator SlowMotion(float realSeconds, float scale, Func<bool> skip)
        {
            if (MotionSettings.Reduce) yield break;
            Time.timeScale = scale;
            for (float t = 0f; t < realSeconds && !skip(); t += Time.unscaledDeltaTime) yield return null;
            Time.timeScale = 1f;
        }

        static IEnumerator Wait(float seconds, Func<bool> skip)
        {
            for (float t = 0f; t < seconds && !skip(); t += Time.unscaledDeltaTime) yield return null;
        }

        IEnumerator Track(IEnumerator inner, Action<bool> done)
        {
            done(false);
            yield return inner;
            done(true);
        }

        // ------------------------------------------------------------------ capture

        public IEnumerator Capture(TokenView attacker, TokenView victim, Vector3 victimHome, GameEvent e, Func<bool> skip)
        {
            Color attackerColor = GameStyle.SeatColors[e.Seat];
            Vector3 victimPos = victim.transform.position;
            int n = reactionCounter++;

            // 1. the attacker winds up and slams down on the spot
            audio?.Play(Sfx.Pounce);
            yield return attacker.HopTo(attacker.transform.position, 0.3f, 1.3f, true, skip);

            // 2. BONK
            audio?.Play(Sfx.Capture);
            Haptics.Play(HapticKind.Bonk);
            rig.Shake(0.22f, 0.3f);
            ui.Popup("BONK!", new Color(1f, 0.85f, 0.2f), 0.9f);
            fx.Burst(FxKind.Star, victimPos + Vector3.up * 0.9f, new Color(1f, 0.85f, 0.2f), 7, 3.2f, 0.9f, 0.45f, upward: true);
            fx.Burst(FxKind.Spark, victimPos + Vector3.up * 0.3f, attackerColor, 10, 4f, 0.5f, 0.2f, upward: false);

            // 3. the victim is launched back to base while time slows for a beat
            bool flying = true;
            StartCoroutine(Track(victim.HopTo(victimHome, 0.75f, 3.0f, true, skip, 720f), d => flying = !d));
            emotes.Show(e.Seat, EmoteReactions.Gloat(n));
            emotes.Show(e.OtherSeat, EmoteReactions.Sulk(n));
            yield return SlowMotion(0.32f, 0.25f, skip);

            while (flying && !skip()) yield return null;
            if (skip()) { victim.transform.position = victimHome; }
            yield return Wait(0.25f, skip);
        }

        // ------------------------------------------------------------------ home + finish

        public IEnumerator TokenHome(TokenView tv, int seat, Func<bool> skip)
        {
            audio?.Play(Sfx.Home);
            Haptics.Play(HapticKind.Thud);
            Vector3 p = tv.transform.position + Vector3.up * 0.4f;
            Color c = GameStyle.SeatColors[seat];
            fx.Burst(FxKind.Confetti, p, c, 26, 5.0f, 1.4f, 0.26f);
            fx.Burst(FxKind.Confetti, p, Color.white, 16, 4.2f, 1.3f, 0.22f);
            yield return Wait(0.4f, skip);
        }

        /// <param name="isBot">per seat, used to decide who reacts automatically.</param>
        public IEnumerator SeatFinished(int seat, int rank, bool[] isBot, bool[] active, Func<bool> skip)
        {
            audio?.Play(Sfx.Finish);
            Haptics.Play(HapticKind.Celebrate);
            ui.Popup(Ordinal.Of(rank) + "!", GameStyle.SeatColors[seat], 1.6f);

            // crown drops onto the corner and stays
            if (!crowns.TryGetValue(seat, out var crown) || crown == null)
                crowns[seat] = crown = CrownView.Create(board.transform);
            StartCoroutine(crown.DropTo(CornerCentre(seat, 0.12f), 1.1f, skip));

            // fireworks over the corner
            Vector3 c = CornerCentre(seat, 0f);
            for (int i = 0; i < 3 && !skip(); i++)
            {
                Vector3 at = c + new Vector3((i - 1) * 1.6f, 4.5f + i * 0.5f, (i % 2 == 0 ? -1f : 1f) * 0.8f);
                Color col = i == 1 ? Color.white : GameStyle.SeatColors[seat];
                fx.Burst(FxKind.Spark, at, col, 34, 5.5f, 1.3f, 0.2f, upward: false);
                audio?.Play(Sfx.Home, 1.3f + 0.2f * i, 0.5f);
                yield return Wait(0.3f, skip);
            }

            // bots react: the finisher cheers, the others applaud
            int n = reactionCounter++;
            for (int s = 0; s < Board.SeatCount; s++)
            {
                if (!active[s] || !isBot[s]) continue;
                emotes.Show(s, s == seat ? EmoteReactions.Cheer(n) : EmoteReactions.Applaud(n + s));
                if (skip()) break;
            }
            yield return Wait(0.5f, skip);
        }

        // ------------------------------------------------------------------ podium

        /// <summary>Starts the winners' scene and returns immediately; it runs until <see cref="Clear"/>.</summary>
        public void StartPodium(IReadOnlyList<int> finishOrder)
        {
            Clear();
            podium = new GameObject("Podium");
            podium.transform.position = StageOrigin;

            var meshGo = new GameObject("PodiumMesh");
            meshGo.transform.SetParent(podium.transform, false);
            meshGo.AddComponent<MeshFilter>().sharedMesh = MeshConvert.ToUnity(SolidMeshes.BuildPodium(), "Podium");
            var r = meshGo.AddComponent<MeshRenderer>();
            r.sharedMaterial = ToonMaterials.Create("Podium", MeshConvert.ToColor(Themes.All[0].Shade), 0f, 0.2f);
            r.receiveShadows = true;

            rig.ShowPoint(StageOrigin.x + PodiumLayout.CenterX, StageOrigin.z, PodiumLayout.CameraZoom, PodiumLayout.CameraPitch);
            podiumRoutine = StartCoroutine(PodiumShow(finishOrder));
        }

        IEnumerator PodiumShow(IReadOnlyList<int> finishOrder)
        {
            // Everybody off the board except one pawn per player, standing on their block.
            foreach (var tv in board.Tokens) if (tv != null) tv.gameObject.SetActive(false);

            var stars = new List<(TokenView tv, Vector3 pos)>();
            for (int rank = 1; rank <= finishOrder.Count && rank <= PodiumLayout.Slots; rank++)
            {
                PodiumLayout.Slot(rank, out float x, out float h);
                var tv = board.Get(finishOrder[rank - 1], 0);
                tv.gameObject.SetActive(true);
                tv.SetHighlighted(false);
                Vector3 pos = StageOrigin + new Vector3(x, h, 0f);
                tv.SetRest(pos);
                tv.SetScale(1.25f);
                stars.Add((tv, pos));
            }

            yield return new WaitForSecondsRealtime(0.9f);

            audio?.Play(Sfx.Win);
            Haptics.Play(HapticKind.Celebrate);

            var winner = stars[0];
            var crown = CrownView.Create(podium.transform);
            StartCoroutine(crown.DropTo(winner.pos + Vector3.up * 1.15f, 1.0f, () => false));

            for (int i = 0; i < 4; i++)
            {
                Vector3 at = StageOrigin + new Vector3(PodiumLayout.CenterX + (i - 1.5f) * 2.4f, 5.5f + (i % 2) * 1f, 0.5f);
                fx.Burst(FxKind.Spark, at, i % 2 == 0 ? Color.white : GameStyle.SeatColors[finishOrder[Mathf.Min(i, finishOrder.Count - 1)]], 36, 5.5f, 1.4f, 0.22f, upward: false);
                audio?.Play(Sfx.Home, 1.1f + 0.15f * i, 0.5f);
                yield return new WaitForSecondsRealtime(0.28f);
            }

            // the dance: winner jumps and spins, the rest bob along; confetti keeps falling
            int beat = 0;
            while (true)
            {
                if (MotionSettings.Reduce) { yield return null; continue; }

                bool spin = beat % 2 == 1;
                bool flying = true;
                StartCoroutine(Track(winner.tv.HopTo(winner.pos, 0.5f, 0.9f, true, () => false, spin ? 360f : 0f), d => flying = !d));
                for (int i = 1; i < stars.Count; i++)
                    if ((beat + i) % 2 == 0) StartCoroutine(stars[i].tv.HopTo(stars[i].pos, 0.45f, 0.35f, true, () => false));
                audio?.Play(Sfx.Hop, 0.8f + 0.1f * (beat % 3), 0.6f);

                if (beat % 2 == 0)
                    fx.Burst(FxKind.Confetti, StageOrigin + new Vector3(PodiumLayout.CenterX + ((beat / 2) % 3 - 1) * 2.5f, 6.5f, 0f),
                             GameStyle.SeatColors[finishOrder[(beat / 2) % finishOrder.Count]], 22, 1.6f, 2.6f, 0.26f);

                while (flying) yield return null;
                yield return new WaitForSeconds(0.12f);
                beat++;
            }
        }
    }
}
