using System;
using System.Collections.Generic;
using Ludo.Logic;
using Ludo.Logic.Geometry;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>The 3D board: one merged mesh for the whole static board, plus 16 pawns sharing four meshes and one material.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        public readonly TokenView[] Tokens = new TokenView[Board.SeatCount * Board.TokensPerSeat];

        MeshFilter boardFilter, groundFilter;
        Material boardMat, tokenMat, haloMat, groundMat;
        readonly Mesh[] tokenMeshes = new Mesh[Board.SeatCount];
        Mesh haloMesh;
        bool[] active = { true, true, true, true };
        int themeIndex;

        public static Vector3 TargetPosition(int seat, int token, int progress)
        {
            var p = BoardLayout.TokenPosition(seat, token, progress);
            return new Vector3(p.X, SolidMeshes.TokenRestY, p.Y);
        }

        public void Build(bool[] activeSeats, Action<int, int> onTokenClicked, int theme)
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            Array.Clear(Tokens, 0, Tokens.Length);
            active = (bool[])activeSeats.Clone();

            if (haloMesh == null)
            {
                haloMesh = MeshConvert.ToUnity(SolidMeshes.BuildHalo(), "Halo");
                for (int s = 0; s < Board.SeatCount; s++) tokenMeshes[s] = MeshConvert.ToUnity(SolidMeshes.BuildToken(s), "Token " + s);
                var t0 = Themes.All[0];
                boardMat = ToonMaterials.Create("Board", MeshConvert.ToColor(t0.Shade), t0.Glow, 0.10f);
                tokenMat = ToonMaterials.Create("Tokens", MeshConvert.ToColor(t0.Shade), 0f, 0.35f);
                haloMat = ToonMaterials.Create("Halo", Color.white, 1f, 0f);
                groundMat = ToonMaterials.Create("Ground", Color.white, 0.55f, 0f);
            }

            var groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(transform, false);
            groundFilter = groundGo.AddComponent<MeshFilter>();
            var gr = groundGo.AddComponent<MeshRenderer>();
            gr.sharedMaterial = groundMat;
            gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            gr.receiveShadows = true;

            var boardGo = new GameObject("BoardMesh");
            boardGo.transform.SetParent(transform, false);
            boardFilter = boardGo.AddComponent<MeshFilter>();
            var br = boardGo.AddComponent<MeshRenderer>();
            br.sharedMaterial = boardMat;
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            br.receiveShadows = true;

            for (int seat = 0; seat < Board.SeatCount; seat++)
            {
                if (!active[seat]) continue;
                for (int t = 0; t < Board.TokensPerSeat; t++)
                {
                    var tv = TokenView.Create(transform, seat, t, tokenMeshes[seat], haloMesh, tokenMat, haloMat);
                    tv.Clicked = onTokenClicked;
                    Tokens[Board.TokenSlot(seat, t)] = tv;
                }
            }
            ApplyTheme(theme);
        }

        public void ApplyTheme(int index)
        {
            themeIndex = Mathf.Clamp(index, 0, Themes.All.Length - 1);
            var theme = Themes.All[themeIndex];

            if (boardFilter.sharedMesh != null) Destroy(boardFilter.sharedMesh);
            boardFilter.sharedMesh = MeshConvert.ToUnity(SolidMeshes.BuildBoard(theme, active), "Board " + theme.Name);

            if (groundFilter.sharedMesh != null) Destroy(groundFilter.sharedMesh);
            groundFilter.sharedMesh = MeshConvert.ToUnity(SolidMeshes.BuildGround(theme), "Ground " + theme.Name);

            var shade = MeshConvert.ToColor(theme.Shade);
            ToonMaterials.Update(boardMat, shade, theme.Glow, 0.10f);
            ToonMaterials.Update(tokenMat, shade, theme.Glow * 0.4f, 0.35f);
            ToonMaterials.Update(groundMat, shade, Mathf.Max(0.55f, theme.Glow), 0f);
        }

        public TokenView Get(int seat, int token) => Tokens[Board.TokenSlot(seat, token)];

        /// <summary>Snap every pawn to its VISUAL progress, fanning out pawns that share a square.</summary>
        public void Relayout()
        {
            var groups = new Dictionary<long, List<TokenView>>();
            foreach (var tv in Tokens)
            {
                if (tv == null) continue;
                var pos = TargetPosition(tv.Seat, tv.Token, tv.VisualProgress);
                tv.SetRest(pos);
                tv.SetScale(SolidMeshes.PawnScale);

                bool shareable = tv.VisualProgress >= 0 && tv.VisualProgress < Board.Home;
                if (!shareable) continue;
                long key = (long)Mathf.RoundToInt(pos.x * 10f) * 100000L + Mathf.RoundToInt(pos.z * 10f);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<TokenView>(4);
                list.Add(tv);
            }

            foreach (var list in groups.Values)
            {
                if (list.Count < 2) continue;
                float radius = list.Count == 2 ? 0.24f : 0.3f;
                for (int i = 0; i < list.Count; i++)
                {
                    float angle = Mathf.PI * 2f * i / list.Count + Mathf.PI * 0.25f;
                    list[i].SetRest(list[i].transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius);
                    list[i].SetScale(SolidMeshes.PawnScale * (list.Count == 2 ? 0.8f : 0.68f));
                }
            }
        }
    }
}
