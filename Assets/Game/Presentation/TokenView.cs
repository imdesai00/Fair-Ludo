using System;
using System.Collections;
using Ludo.Logic;
using Ludo.Logic.Geometry;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ludo.Presentation
{
    /// <summary>
    /// One pawn. The root sits on the board (and owns the touch collider); "Visual" is the child that bobs and
    /// squashes, so squash pivots at the pawn's feet.
    /// </summary>
    public sealed class TokenView : MonoBehaviour, IPointerClickHandler
    {
        public int Seat { get; private set; }
        public int Token { get; private set; }

        /// <summary>What the player currently SEES. The engine is always ahead of this while events play.</summary>
        public int VisualProgress;

        public Action<int, int> Clicked;

        Transform visual, halo;
        bool busy, highlighted;
        float phase, baseScale = SolidMeshes.PawnScale;

        public static TokenView Create(Transform parent, int seat, int token, Mesh bodyMesh, Mesh haloMesh, Material bodyMat, Material haloMat)
        {
            var go = new GameObject($"Token s{seat} t{token}");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<TokenView>();
            view.Init(seat, token, bodyMesh, haloMesh, bodyMat, haloMat);
            return view;
        }

        void Init(int seat, int token, Mesh bodyMesh, Mesh haloMesh, Material bodyMat, Material haloMat)
        {
            Seat = seat;
            Token = token;
            VisualProgress = Board.InBase;
            phase = (seat * 4 + token) * 0.9f;

            var v = new GameObject("Visual");
            v.transform.SetParent(transform, false);
            v.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
            var r = v.AddComponent<MeshRenderer>();
            r.sharedMaterial = bodyMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = true;
            visual = v.transform;

            var h = new GameObject("Halo");
            h.transform.SetParent(transform, false);
            h.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            h.AddComponent<MeshFilter>().sharedMesh = haloMesh;
            var hr = h.AddComponent<MeshRenderer>();
            hr.sharedMaterial = haloMat;
            hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            hr.receiveShadows = false;
            halo = h.transform;
            halo.gameObject.SetActive(false);

            // Fat finger: the touch target is far bigger than the drawn pawn.
            var hit = gameObject.AddComponent<SphereCollider>();
            hit.center = new Vector3(0f, 0.5f, 0f);
            hit.radius = 0.85f;
        }

        public void SetRest(Vector3 position) { transform.position = position; }

        public void SetScale(float s) { baseScale = s; transform.localScale = Vector3.one * s; }

        public void SetHighlighted(bool on)
        {
            highlighted = on;
            halo.gameObject.SetActive(on);
        }

        void Update()
        {
            if (busy) return;
            float speed = highlighted ? 7f : 2.2f;
            float amp = MotionSettings.Reduce ? 0f : (highlighted ? 0.09f : 0.035f);
            visual.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * speed + phase)) * amp, 0f);
            if (highlighted)
            {
                float pulse = 1f + (MotionSettings.Reduce ? 0f : 0.10f * Mathf.Sin(Time.time * 7f));
                halo.localScale = new Vector3(pulse, 1f, pulse);
            }
        }

        /// <summary>Arc to <paramref name="target"/>; optional squash-and-stretch landing. Snaps instantly when skipped.</summary>
        public IEnumerator HopTo(Vector3 target, float duration, float peak, bool squashOnLand, Func<bool> skip, float spinDegrees = 0f, Action<Vector3> onFrame = null)
        {
            busy = true;
            visual.localPosition = Vector3.zero;
            Vector3 start = transform.position;
            if (MotionSettings.Reduce) duration = 0f;

            for (float t = 0f; t < duration && !skip(); t += Time.deltaTime)
            {
                float k = t / duration;
                Vector3 p = Vector3.Lerp(start, target, k);
                p.y += Curves.HopHeight(k, peak);
                transform.position = p;
                Curves.FlightScale(k, out float xz, out float y);
                visual.localScale = new Vector3(xz, y, xz);
                if (spinDegrees != 0f) visual.localRotation = Quaternion.Euler(0f, spinDegrees * k, 0f);
                onFrame?.Invoke(p);
                yield return null;
            }

            transform.position = target;
            visual.localScale = Vector3.one;
            visual.localRotation = Quaternion.identity;

            if (squashOnLand && !MotionSettings.Reduce && !skip())
            {
                const float squashTime = 0.18f;
                for (float t = 0f; t < squashTime && !skip(); t += Time.deltaTime)
                {
                    Curves.LandingSquash(t / squashTime, out float xz, out float y);
                    visual.localScale = new Vector3(xz, y, xz);
                    yield return null;
                }
            }
            visual.localScale = Vector3.one;
            busy = false;
        }

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(Seat, Token);
    }
}
