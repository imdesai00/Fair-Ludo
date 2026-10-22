using System;
using System.Collections.Generic;
using Ludo.Logic;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>Draws the greybox board (flat sprites, top-down, 1 world unit = 1 cell) and owns the token views.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        public readonly TokenView[] Tokens = new TokenView[Board.SeatCount * Board.TokensPerSeat];

        public static Vector3 ToWorld(GridPoint p) => new Vector3(p.X, p.Y, 0f);

        public static Vector3 TargetPosition(int seat, int token, int progress) =>
            ToWorld(BoardLayout.TokenPosition(seat, token, progress));

        public void Build(bool[] activeSeats, Action<int, int> onTokenClicked)
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            Array.Clear(Tokens, 0, Tokens.Length);

            Quad("Panel", new Vector2(7, 7), 15.6f, GreyboxStyle.BoardPanel, -20);

            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                bool active = activeSeats[seat];
                var c = BoardLayout.BaseCenter(seat);
                var baseColor = GreyboxStyle.Tint(seat, active ? 0.45f : 0.85f);
                Quad($"Base {seat}", new Vector2(c.X, c.Y), 5.6f, baseColor, -15);
                for (int t = 0; t < Board.TokensPerSeat; t++)
                {
                    var s = BoardLayout.BaseSlot(seat, t);
                    Sprite(SpriteFactory.Ring, new Vector2(s.X, s.Y), 1.0f, new Color(0, 0, 0, active ? 0.45f : 0.15f), -14, "Slot");
                }
            }

            for (int i = 0; i < Board.TrackLength; i++)
            {
                var p = BoardLayout.RingCell(i);
                int m = i % Board.SeatSpacing;
                bool start = m == 0;
                bool star = m == Board.StarOffset;
                Color color = start ? GreyboxStyle.Tint(i / Board.SeatSpacing, 0.15f) : GreyboxStyle.RingCell;
                Quad($"Ring {i}", new Vector2(p.X, p.Y), 0.94f, color, -10);
                if (star) Sprite(SpriteFactory.Diamond, new Vector2(p.X, p.Y), 0.5f, new Color(0.2f, 0.2f, 0.25f, 1f), -9, "Star");
                if (start) Sprite(GreyboxStyle.ShapeFor(i / Board.SeatSpacing), new Vector2(p.X, p.Y), 0.5f, new Color(0, 0, 0, 0.55f), -9, "StartMark");
            }

            for (int seat = 0; seat < Board.SeatCount; seat++)
                for (int k = 0; k < BoardLayout.ColumnLength; k++)
                {
                    var p = BoardLayout.ColumnCell(seat, k);
                    Quad($"Column {seat}.{k}", new Vector2(p.X, p.Y), 0.94f, GreyboxStyle.Tint(seat, 0.35f), -10);
                }

            Quad("Center", new Vector2(7, 7), 2.94f, GreyboxStyle.CenterCell, -10);
            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                var h = BoardLayout.HomeSpot(seat);
                Sprite(GreyboxStyle.ShapeFor(seat), new Vector2(h.X, h.Y), 0.8f, GreyboxStyle.SeatColors[seat], -9, "HomeMark");
            }

            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                if (!activeSeats[seat]) continue;
                for (int t = 0; t < Board.TokensPerSeat; t++)
                {
                    var tv = TokenView.Create(transform, seat, t);
                    tv.Clicked = onTokenClicked;
                    Tokens[Board.TokenSlot(seat, t)] = tv;
                }
            }
        }

        public TokenView Get(int seat, int token) => Tokens[Board.TokenSlot(seat, token)];

        /// <summary>Snap every token to its VISUAL progress, fanning out tokens that share a square.</summary>
        public void Relayout()
        {
            var groups = new Dictionary<long, List<TokenView>>();
            foreach (var tv in Tokens)
            {
                if (tv == null) continue;
                var p = BoardLayout.TokenPosition(tv.Seat, tv.Token, tv.VisualProgress);
                // Home clusters and base slots are already spread out; only fan out shared track/column squares.
                bool shareable = tv.VisualProgress >= 0 && tv.VisualProgress < Board.Home;
                tv.transform.position = ToWorld(p);
                tv.SetScale(0.72f);
                if (!shareable) continue;
                long key = (long)Mathf.RoundToInt(p.X * 10f) * 100000L + Mathf.RoundToInt(p.Y * 10f);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<TokenView>(4);
                list.Add(tv);
            }

            foreach (var list in groups.Values)
            {
                if (list.Count < 2) continue;
                for (int i = 0; i < list.Count; i++)
                {
                    float angle = (Mathf.PI * 2f) * i / list.Count + Mathf.PI * 0.25f;
                    list[i].transform.position += new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.22f;
                    list[i].SetScale(0.5f);
                }
            }
        }

        void Quad(string name, Vector2 pos, float size, Color color, int order) =>
            Sprite(SpriteFactory.Square, pos, size, color, order, name);

        void Sprite(Sprite sprite, Vector2 pos, float size, Color color, int order, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = new Vector3(size, size, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
        }
    }
}
