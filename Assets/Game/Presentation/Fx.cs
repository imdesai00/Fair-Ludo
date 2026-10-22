using System.Collections.Generic;
using Ludo.Logic.Geometry;
using UnityEngine;

namespace Ludo.Presentation
{
    public enum FxKind { Confetti, Star, Spark }

    /// <summary>
    /// One-shot particle bursts (confetti, bonk stars, fireworks, trails). Each (kind, colour) pair owns a tiny
    /// particle system, created on first use. Directions come from a fixed golden-angle spiral - no random numbers -
    /// so effects are reproducible. Skipped entirely under Reduce motion.
    /// </summary>
    public sealed class Fx : MonoBehaviour
    {
        const int MaxSystems = 24;

        readonly Dictionary<(FxKind, int), ParticleSystem> systems = new Dictionary<(FxKind, int), ParticleSystem>();
        readonly Dictionary<FxKind, Mesh> meshes = new Dictionary<FxKind, Mesh>();
        int spawned;

        /// <summary>Particle-count multiplier (0.5 on Low graphics).</summary>
        public float Scale = 1f;

        static int ColorKey(Color c) => (Mathf.RoundToInt(c.r * 15f) << 8) | (Mathf.RoundToInt(c.g * 15f) << 4) | Mathf.RoundToInt(c.b * 15f);

        Mesh MeshFor(FxKind kind)
        {
            if (meshes.TryGetValue(kind, out var m)) return m;
            MeshData data = kind == FxKind.Confetti ? SolidMeshes.BuildConfettiPiece()
                          : kind == FxKind.Star ? SolidMeshes.BuildStarPiece()
                          : SolidMeshes.BuildMote();
            return meshes[kind] = MeshConvert.ToUnity(data, "Fx " + kind);
        }

        ParticleSystem SystemFor(FxKind kind, Color color)
        {
            var key = (kind, ColorKey(color));
            if (systems.TryGetValue(key, out var existing)) return existing;
            if (spawned >= MaxSystems) { foreach (var any in systems.Values) return any; }

            var go = new GameObject($"Fx {kind} {key.Item2:x3}");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = kind == FxKind.Confetti ? 1.0f : kind == FxKind.Spark ? 0.5f : 0f;
            main.startRotation3D = true;

            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = MeshFor(kind);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var mat = ToonMaterials.Create("Fx", Color.white, 1f, 0f);
            ToonMaterials.SetTint(mat, color);
            renderer.sharedMaterial = mat;

            systems[key] = ps;
            spawned++;
            ps.Play();
            return ps;
        }

        /// <summary>Creates every particle system the game will use, one per frame, so the first capture/finish never hitches.</summary>
        public System.Collections.IEnumerator Prewarm()
        {
            var gold = new Color(1f, 0.85f, 0.2f);
            SystemFor(FxKind.Star, gold); yield return null;
            SystemFor(FxKind.Confetti, Color.white); yield return null;
            SystemFor(FxKind.Spark, Color.white); yield return null;
            foreach (var c in GameStyle.SeatColors)
            {
                SystemFor(FxKind.Confetti, c); yield return null;
                SystemFor(FxKind.Spark, c); yield return null;
            }
        }

        /// <param name="upward">true = fountain (confetti, fireworks); false = full sphere.</param>
        public void Burst(FxKind kind, Vector3 position, Color color, int count, float speed, float lifetime, float size, bool upward = true)
        {
            count = Mathf.CeilToInt(count * Scale);
            if (MotionSettings.Reduce || count <= 0) return;
            var ps = SystemFor(kind, color);
            var p = new ParticleSystem.EmitParams { position = position };
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float phi = i * 2.39996323f;
                Vector3 dir = new Vector3(Mathf.Cos(phi) * r, upward ? Mathf.Abs(y) * 0.9f + 0.35f : y, Mathf.Sin(phi) * r);
                float jitter = 0.65f + 0.35f * ((i * 7) % 10) / 9f;           // fixed pseudo-variety, no RNG
                p.velocity = dir.normalized * speed * jitter;
                p.startLifetime = lifetime * (0.8f + 0.2f * ((i * 3) % 5) / 4f);
                p.startSize = size * (0.7f + 0.3f * ((i * 11) % 7) / 6f);
                p.rotation3D = new Vector3(i * 37f % 360f, i * 91f % 360f, i * 53f % 360f);
                p.angularVelocity3D = new Vector3(120f + (i * 13) % 200, 90f + (i * 29) % 240, 150f);
                ps.Emit(p, 1);
            }
        }

        /// <summary>A few spark particles drifting off a moving object: the "glowing trail".</summary>
        public void Spark(Vector3 position, Color color)
        {
            if (MotionSettings.Reduce) return;
            var ps = SystemFor(FxKind.Spark, color);
            var p = new ParticleSystem.EmitParams
            {
                position = position + Vector3.up * 0.3f,
                velocity = new Vector3(0f, 0.5f, 0f),
                startLifetime = 0.55f,
                startSize = 0.16f,
                rotation3D = Vector3.zero,
                angularVelocity3D = Vector3.zero
            };
            ps.Emit(p, 1);
        }
    }
}
