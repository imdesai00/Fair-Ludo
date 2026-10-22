using System;
using Ludo.Logic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ludo.Presentation
{
    public sealed class TokenView : MonoBehaviour, IPointerClickHandler
    {
        public int Seat { get; private set; }
        public int Token { get; private set; }

        /// <summary>What the player currently SEES. The engine is always ahead of this while events play.</summary>
        public int VisualProgress;

        public Action<int, int> Clicked;

        SpriteRenderer body, outline, halo;
        bool highlighted;
        float baseScale = 0.72f;

        public static TokenView Create(Transform parent, int seat, int token)
        {
            var go = new GameObject($"Token s{seat} t{token}");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<TokenView>();
            view.Init(seat, token);
            return view;
        }

        void Init(int seat, int token)
        {
            Seat = seat;
            Token = token;
            VisualProgress = Board.InBase;

            var shape = GreyboxStyle.ShapeFor(seat);

            outline = Child("Outline", shape, Color.black, 1.2f, 11);
            body = Child("Body", shape, GreyboxStyle.SeatColors[seat], 1f, 12);
            halo = Child("Halo", SpriteFactory.Ring, Color.white, 1.7f, 10);
            halo.gameObject.SetActive(false);

            // Fat finger: the touch target is much bigger than the drawn token.
            var hit = gameObject.AddComponent<CircleCollider2D>();
            hit.radius = 1.05f;
            transform.localScale = Vector3.one * baseScale;
        }

        SpriteRenderer Child(string name, Sprite sprite, Color color, float scale, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        public void SetScale(float s) { baseScale = s; if (!highlighted) transform.localScale = Vector3.one * s; }

        public void SetRaised(bool raised)
        {
            int add = raised ? 20 : 0;
            outline.sortingOrder = 11 + add;
            body.sortingOrder = 12 + add;
            halo.sortingOrder = 10 + add;
        }

        public void SetHighlighted(bool on)
        {
            highlighted = on;
            halo.gameObject.SetActive(on);
            if (!on) transform.localScale = Vector3.one * baseScale;
        }

        void Update()
        {
            if (!highlighted) return;
            float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 8f);
            transform.localScale = Vector3.one * baseScale * pulse;
        }

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(Seat, Token);
    }
}
