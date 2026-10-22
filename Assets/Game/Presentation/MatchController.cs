using System.Collections;
using System.Collections.Generic;
using System.Text;
using Ludo.Logic;
using Ludo.Logic.Audio;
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
        GameSession session;
        DiceStats stats;
        SaveData save;
        BoardView board;
        DiceView dice;
        CameraRig rig;
        HudUI ui;
        AudioManager audio;
        EmoteSystem emotes;
        CelebrationDirector director;
        Fx fx;
        bool[] active = new bool[Board.SeatCount];
        readonly bool[] isBot = new bool[Board.SeatCount];
        readonly IBot[] bots = new IBot[Board.SeatCount];

        bool awaitingRoll, awaitingMove, rollRequested, skip;
        int chosenToken = -1;

        LudoGame Game => session.Game;

        public void Begin(GameSession newSession, DiceStats diceStats, SaveData saveData, BoardView boardView, DiceView diceView, CameraRig cameraRig, HudUI gui,
                          AudioManager audioManager, EmoteSystem emoteSystem, CelebrationDirector celebrations, Fx effects)
        {
            StopAllCoroutines();
            session = newSession;
            stats = diceStats;
            save = saveData;
            board = boardView;
            dice = diceView;
            rig = cameraRig;
            ui = gui;
            audio = audioManager;
            emotes = emoteSystem;
            director = celebrations;
            fx = effects;
            director.Clear();

            for (int s = 0; s < Board.SeatCount; s++)
            {
                isBot[s] = save.SeatKinds[s] == 1;
                bots[s] = isBot[s] ? BotFactory.Create((BotDifficulty)Mathf.Clamp(save.BotLevels[s], 0, 2)) : null;
            }

            active = Game.ToSnapshot().ActiveSeats;
            board.Build(active, OnTokenClicked, save.Theme);
            dice.Hide();
            dice.Impact -= OnDiceImpact;
            dice.Impact += OnDiceImpact;
            session.StateChanged += OnStateChanged;
            ui.RollPressed = () => { if (awaitingRoll) rollRequested = true; };
            ui.SkipPressed = () => { skip = true; emotes.HideAll(); };
            ui.EmotePicked = OnEmotePicked;
            ui.ShowEmoteButton(true);
            audio.StartMusic();

            StartCoroutine(Run());
        }

        public void Stop()
        {
            StopAllCoroutines();
            if (director != null) director.Clear();
            if (ui != null) ui.ShowEmoteButton(false);
            if (dice != null) dice.Impact -= OnDiceImpact;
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

        void OnDiceImpact()
        {
            audio.Play(Sfx.DiceLand);
            Haptics.Play(HapticKind.Thud);
        }

        void OnEmotePicked(int index)
        {
            if (Game.Phase == GamePhase.GameOver) return;
            int seat = Game.CurrentSeat;
            if (isBot[seat])
            {
                seat = -1;
                for (int s = 0; s < Board.SeatCount; s++) if (active[s] && !isBot[s]) { seat = s; break; }
            }
            if (seat >= 0) emotes.TrySend(seat, (EmoteId)index);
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
                rig.FocusSeat(seat);
                ui.SetStatus($"{GameStyle.SeatNames[seat]}'s turn" + (isBot[seat] ? " (bot)" : ""));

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
                        ui.SetStatus($"{GameStyle.SeatNames[seat]}: rolled {Game.LastRoll}. Tap a glowing token.");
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

            ui.ShowEmoteButton(false);
            ui.SetStatus("");
            director.StartPodium(Game.FinishOrder);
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
                    // The value was drawn by DiceService before this runs; the tumble only decorates it.
                    ui.SetDice(0);
                    audio.Play(Sfx.DiceRoll);
                    Haptics.Play(HapticKind.Tick);
                    yield return dice.Roll(e.Seat, e.Value, SkipRequested);
                    ui.SetDice(e.Value);
                    yield return Wait(0.3f);
                    break;

                case GameEventKind.NoLegalMove:
                    ui.SetStatus($"{GameStyle.SeatNames[e.Seat]}: no legal move");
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
                    audio.Play(Sfx.Hop, 1.2f);
                    yield return tv.HopTo(BoardView.TargetPosition(e.Seat, e.Token, 0), 0.30f, 0.9f, true, SkipRequested);
                    break;
                }

                case GameEventKind.TokenMoved:
                {
                    var tv = board.Get(e.Seat, e.Token);
                    for (int p = e.From + 1; p <= e.To; p++)
                    {
                        tv.VisualProgress = p;
                        audio.Play(Sfx.Hop, 1f + 0.02f * (p - e.From), 0.8f);
                        Color trail = GameStyle.SeatColors[e.Seat];
                        yield return tv.HopTo(BoardView.TargetPosition(e.Seat, e.Token, p), 0.17f, 0.38f, p == e.To, SkipRequested,
                                              0f, e.To == Board.Home ? (System.Action<Vector3>)(pos => fx.Spark(pos, trail)) : null);
                    }
                    break;
                }

                case GameEventKind.TokenCaptured:
                {
                    ui.SetStatus($"{GameStyle.SeatNames[e.Seat]} captured {GameStyle.SeatNames[e.OtherSeat]}!");
                    var attacker = board.Get(e.Seat, e.Token);
                    var victim = board.Get(e.OtherSeat, e.OtherToken);
                    victim.VisualProgress = Board.InBase;
                    yield return director.Capture(attacker, victim, BoardView.TargetPosition(e.OtherSeat, e.OtherToken, Board.InBase), e, SkipRequested);
                    break;
                }

                case GameEventKind.TokenReachedHome:
                    ui.SetStatus($"{GameStyle.SeatNames[e.Seat]} token is home!");
                    yield return director.TokenHome(board.Get(e.Seat, e.Token), e.Seat, SkipRequested);
                    break;

                case GameEventKind.PlayerFinished:
                    ui.SetStatus($"{GameStyle.SeatNames[e.Seat]} finishes {Ordinal.Of(e.Value)}");
                    // The last seat is placed by elimination and has nothing to celebrate.
                    if (Game.TokensHome(e.Seat) == Board.TokensPerSeat)
                        yield return director.SeatFinished(e.Seat, e.Value, isBot, active, SkipRequested);
                    else
                        yield return Wait(0.5f);
                    break;

                case GameEventKind.ExtraRoll:
                    ui.SetStatus($"{GameStyle.SeatNames[e.Seat]} rolls again");
                    yield return Wait(0.4f);
                    break;
            }
        }

        bool SkipRequested() => skip;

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
                sb.Append(i + 1).Append(".  ").Append(GameStyle.SeatNames[Game.FinishOrder[i]]).Append('\n');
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
                sb.Append(GameStyle.SeatNames[s].Split(' ')[0]).Append(' ').Append(d.LongestSixGap[s]).Append(s < 3 ? "  " : "\n");
        }
    }
}
