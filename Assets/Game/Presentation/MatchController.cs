using System.Collections;
using System.Collections.Generic;
using System.Text;
using Ludo.Logic;
using Ludo.Logic.Bots;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>
    /// Drives one match: asks humans/bots for input, feeds it to GameSession, then PLAYS BACK the returned
    /// events as animation. All rules and the dice live in Ludo.Logic; this class only schedules and shows.
    /// </summary>
    public sealed class MatchController : MonoBehaviour
    {
        const float HopTime = 0.12f;

        GameSession session;
        DiceStats stats;
        SaveData save;
        BoardView board;
        GreyboxUI ui;
        readonly bool[] isBot = new bool[Board.SeatCount];
        readonly IBot[] bots = new IBot[Board.SeatCount];

        bool awaitingRoll, awaitingMove, rollRequested, skip;
        int chosenToken = -1;

        LudoGame Game => session.Game;

        public void Begin(GameSession newSession, DiceStats diceStats, SaveData saveData, BoardView boardView, GreyboxUI gui)
        {
            StopAllCoroutines();
            session = newSession;
            stats = diceStats;
            save = saveData;
            board = boardView;
            ui = gui;

            for (int s = 0; s < Board.SeatCount; s++)
            {
                isBot[s] = save.SeatKinds[s] == 1;
                bots[s] = isBot[s] ? BotFactory.Create((BotDifficulty)Mathf.Clamp(save.BotLevels[s], 0, 2)) : null;
            }

            board.Build(Game.ToSnapshot().ActiveSeats, OnTokenClicked);
            session.StateChanged += OnStateChanged;
            ui.RollPressed = () => { if (awaitingRoll) rollRequested = true; };
            ui.SkipPressed = () => skip = true;

            StartCoroutine(Run());
        }

        public void Stop()
        {
            StopAllCoroutines();
            if (session != null) session.StateChanged -= OnStateChanged;
            awaitingRoll = awaitingMove = false;
        }

        // Runs BEFORE any animation: the drawn roll is on disk before the dice "lands".
        void OnStateChanged(GameSession s)
        {
            save.HasMatch = s.Game.Phase != GamePhase.GameOver;
            save.Match = s.Game.ToSnapshot();
            SaveStore.Save(save);
        }

        void OnTokenClicked(int seat, int token)
        {
            if (!awaitingMove || seat != Game.CurrentSeat || isBot[seat]) return;
            if (Game.IsLegalToken(token)) chosenToken = token;
        }

        // ------------------------------------------------------------------ main loop

        IEnumerator Run()
        {
            SyncAll();
            while (Game.Phase != GamePhase.GameOver)
            {
                int seat = Game.CurrentSeat;
                ui.SetStatus($"{GreyboxStyle.SeatNames[seat]}'s turn" + (isBot[seat] ? " (bot)" : ""));

                if (Game.Phase == GamePhase.AwaitingRoll)
                {
                    if (isBot[seat]) yield return Wait(0.7f);
                    else
                    {
                        rollRequested = false;
                        awaitingRoll = true;
                        ui.ShowRoll(true, seat);
                        while (!rollRequested) yield return null;
                        awaitingRoll = false;
                        ui.ShowRoll(false);
                    }

                    if (!session.TryRoll(out List<GameEvent> events)) { yield return null; continue; }
                    yield return Play(events);
                    session.EndPlayback();
                }
                else
                {
                    int token;
                    if (isBot[seat])
                    {
                        yield return Wait(0.6f);
                        token = bots[seat].ChooseToken(Game);
                    }
                    else
                    {
                        ui.SetStatus($"{GreyboxStyle.SeatNames[seat]}: rolled {Game.LastRoll}. Tap a glowing token.");
                        chosenToken = -1;
                        SetHighlights(true);
                        awaitingMove = true;
                        while (chosenToken < 0) yield return null;
                        awaitingMove = false;
                        SetHighlights(false);
                        token = chosenToken;
                    }

                    if (!session.TryMove(token, out List<GameEvent> events)) { yield return null; continue; }
                    yield return Play(events);
                    session.EndPlayback();
                }
            }

            ui.SetStatus("Game over");
            ui.ShowResults(BuildResultsText());
        }

        void SetHighlights(bool on)
        {
            foreach (var tv in board.Tokens) if (tv != null) tv.SetHighlighted(false);
            if (!on) return;
            foreach (var m in Game.LegalMoves) board.Get(Game.CurrentSeat, m.Token).SetHighlighted(true);
        }

        // ------------------------------------------------------------------ playback

        IEnumerator Play(List<GameEvent> events)
        {
            skip = false;
            ui.SetSkipOverlay(true);
            foreach (var e in events) yield return PlayEvent(e);
            SyncAll();
            skip = false; // a skipped animation must not also skip the next bot's "thinking" pause
            ui.SetSkipOverlay(false);
        }

        IEnumerator PlayEvent(GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.Rolled:
                    // Cosmetic tumble: a fixed cycle, not a random one. The result was drawn before this runs.
                    for (int i = 0; i < 8 && !skip; i++) { ui.SetDice(1 + (i + e.Value) % 6); yield return Wait(0.06f); }
                    ui.SetDice(e.Value);
                    yield return Wait(0.25f);
                    break;

                case GameEventKind.NoLegalMove:
                    ui.SetStatus($"{GreyboxStyle.SeatNames[e.Seat]}: no legal move");
                    yield return Wait(0.6f);
                    break;

                case GameEventKind.ThreeSixesForfeit:
                    ui.SetStatus("Three sixes in a row - turn lost");
                    yield return Wait(0.9f);
                    break;

                case GameEventKind.TokenReleased:
                {
                    var tv = board.Get(e.Seat, e.Token);
                    tv.VisualProgress = 0;
                    yield return Hop(tv, BoardView.TargetPosition(e.Seat, e.Token, 0));
                    break;
                }

                case GameEventKind.TokenMoved:
                {
                    var tv = board.Get(e.Seat, e.Token);
                    for (int p = e.From + 1; p <= e.To; p++)
                    {
                        tv.VisualProgress = p;
                        yield return Hop(tv, BoardView.TargetPosition(e.Seat, e.Token, p));
                    }
                    break;
                }

                case GameEventKind.TokenCaptured:
                {
                    ui.SetStatus($"{GreyboxStyle.SeatNames[e.Seat]} captured {GreyboxStyle.SeatNames[e.OtherSeat]}!");
                    var victim = board.Get(e.OtherSeat, e.OtherToken);
                    victim.VisualProgress = Board.InBase;
                    victim.SetRaised(true);
                    yield return Glide(victim, BoardView.TargetPosition(e.OtherSeat, e.OtherToken, Board.InBase), 0.35f);
                    victim.SetRaised(false);
                    break;
                }

                case GameEventKind.TokenReachedHome:
                    ui.SetStatus($"{GreyboxStyle.SeatNames[e.Seat]} token is home!");
                    yield return Wait(0.35f);
                    break;

                case GameEventKind.PlayerFinished:
                    ui.SetStatus($"{GreyboxStyle.SeatNames[e.Seat]} finishes #{e.Value}");
                    yield return Wait(0.7f);
                    break;

                case GameEventKind.ExtraRoll:
                    ui.SetStatus($"{GreyboxStyle.SeatNames[e.Seat]} rolls again");
                    yield return Wait(0.4f);
                    break;
            }
        }

        IEnumerator Hop(TokenView tv, Vector3 target)
        {
            tv.SetRaised(true);
            Vector3 start = tv.transform.position;
            for (float t = 0; t < HopTime && !skip; t += Time.deltaTime)
            {
                float k = t / HopTime;
                tv.transform.position = Vector3.Lerp(start, target, k);
                float s = 0.72f * (1f + 0.35f * Mathf.Sin(Mathf.PI * k)); // "height" in a top-down view = size
                tv.transform.localScale = Vector3.one * s;
                yield return null;
            }
            tv.transform.position = target;
            tv.transform.localScale = Vector3.one * 0.72f;
            tv.SetRaised(false);
        }

        IEnumerator Glide(TokenView tv, Vector3 target, float duration)
        {
            Vector3 start = tv.transform.position;
            for (float t = 0; t < duration && !skip; t += Time.deltaTime)
            {
                tv.transform.position = Vector3.Lerp(start, target, t / duration);
                yield return null;
            }
            tv.transform.position = target;
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds && !skip; t += Time.deltaTime) yield return null;
        }

        /// <summary>Make the picture match the engine exactly - the safety net behind skipping and resuming.</summary>
        void SyncAll()
        {
            foreach (var tv in board.Tokens)
                if (tv != null) tv.VisualProgress = Game.GetProgress(tv.Seat, tv.Token);
            board.Relayout();
        }

        string BuildResultsText()
        {
            var sb = new StringBuilder("RESULTS\n\n");
            for (int i = 0; i < Game.FinishOrder.Count; i++)
                sb.Append(i + 1).Append(".  ").Append(GreyboxStyle.SeatNames[Game.FinishOrder[i]]).Append('\n');
            return sb.ToString();
        }

        public static string DescribeStats(DiceStats stats)
        {
            var sb = new StringBuilder();
            AppendBlock(sb, "THIS SESSION", stats.Session);
            sb.Append('\n');
            AppendBlock(sb, "LIFETIME", stats.Lifetime);
            sb.Append("\nEvery roll is independent. Streaks happen in real randomness.");
            return sb.ToString();
        }

        static void AppendBlock(StringBuilder sb, string title, DiceStatsData d)
        {
            sb.Append(title).Append("  -  ").Append(d.TotalRolls).Append(" rolls\n");
            for (int face = 1; face <= 6; face++)
            {
                double pct = d.FacePercent(face);
                int bars = Mathf.RoundToInt((float)pct / 2f);
                sb.Append(face).Append("  ").Append(new string('#', bars)).Append(' ')
                  .Append(pct.ToString("0.0")).Append("%  (").Append(d.FaceCount(face)).Append(")\n");
            }
            sb.Append("Longest run without a six: ");
            for (int s = 0; s < Board.SeatCount; s++)
                sb.Append(GreyboxStyle.SeatNames[s].Split(' ')[0]).Append(' ').Append(d.LongestSixGap[s]).Append(s < 3 ? "  " : "\n");
        }
    }
}
