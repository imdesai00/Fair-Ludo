using System;
using System.Collections;
using Ludo.Logic;
using Ludo.Logic.Art;
using Ludo.Logic.Audio;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>
    /// Builds the 10 emote sprite-sheets in code (original blob mascot) and shows them as billboards
    /// over a seat's corner. One bubble per seat; a new emote replaces the old one.
    /// </summary>
    public sealed class EmoteSystem : MonoBehaviour
    {
        const int Cell = 96;
        const float WorldSize = 2.6f;
        const float Cooldown = 1.6f;
        const float Fps = 8f;

        Sprite[,] frames;
        readonly SpriteRenderer[] bubbles = new SpriteRenderer[Board.SeatCount];
        readonly Coroutine[] running = new Coroutine[Board.SeatCount];
        readonly float[] readyAt = new float[Board.SeatCount];
        AudioManager audio;
        Camera cam;

        public Sprite Icon(EmoteId id) => frames[(int)id, 0];

        public void Build(Camera camera, AudioManager audioManager)
        {
            cam = camera;
            audio = audioManager;

            byte[] pixels = EmoteArt.RenderSheet(Cell, out int w, out int h);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "EmoteSheet" };
            tex.LoadRawTextureData(pixels);
            tex.Apply(false, true);

            frames = new Sprite[Emotes.Count, Emotes.Frames];
            for (int e = 0; e < Emotes.Count; e++)
                for (int f = 0; f < Emotes.Frames; f++)
                    frames[e, f] = Sprite.Create(tex, new Rect(f * Cell, e * Cell, Cell, Cell), new Vector2(0.5f, 0.5f), Cell / WorldSize);

            for (int s = 0; s < Board.SeatCount; s++)
            {
                var go = new GameObject("Emote " + s);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 100;
                sr.enabled = false;
                bubbles[s] = sr;
            }
        }

        /// <summary>Draws one sprite off-screen so the first emote does not hitch.</summary>
        public IEnumerator Warm()
        {
            var sr = bubbles[0];
            sr.sprite = frames[0, 0];
            sr.transform.position = new Vector3(0f, -200f, 0f);
            sr.enabled = true;
            yield return null;
            yield return null;
            sr.enabled = false;
        }

        public bool CanSend(int seat) => Time.unscaledTime >= readyAt[seat];

        /// <summary>Player-initiated emote. Rate-limited per seat so it cannot be spammed.</summary>
        public bool TrySend(int seat, EmoteId id)
        {
            if (!CanSend(seat)) return false;
            Show(seat, id);
            return true;
        }

        public void Show(int seat, EmoteId id)
        {
            if (frames == null) return;
            readyAt[seat] = Time.unscaledTime + Cooldown;
            if (running[seat] != null) StopCoroutine(running[seat]);
            running[seat] = StartCoroutine(Play(seat, id));
        }

        public void HideAll()
        {
            for (int s = 0; s < bubbles.Length; s++)
            {
                if (running[s] != null) { StopCoroutine(running[s]); running[s] = null; }
                if (bubbles[s] != null) bubbles[s].enabled = false;
            }
        }

        IEnumerator Play(int seat, EmoteId id)
        {
            var sr = bubbles[seat];
            var centre = BoardLayout.BaseCenter(seat);
            Vector3 home = new Vector3(centre.X, 3.4f, centre.Y);
            audio?.Play(Sfx.EmotePop);

            const float total = 2.0f, popTime = 0.28f, fadeTime = 0.35f;
            bool reduce = MotionSettings.Reduce;
            sr.enabled = true;

            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                int frame = (int)(t * Fps) % Emotes.Frames;
                sr.sprite = frames[(int)id, frame];

                float scale = 1f;
                if (!reduce && t < popTime) scale = EaseOutBack(t / popTime);
                float rise = reduce ? 0f : 0.35f * (t / total);
                float alpha = t > total - fadeTime ? (total - t) / fadeTime : 1f;

                sr.transform.position = home + Vector3.up * rise;
                sr.transform.rotation = cam != null ? cam.transform.rotation : Quaternion.identity;
                sr.transform.localScale = Vector3.one * scale;
                sr.color = new Color(1f, 1f, 1f, alpha);
                yield return null;
            }
            sr.enabled = false;
            running[seat] = null;
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            x = Mathf.Clamp01(x);
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
