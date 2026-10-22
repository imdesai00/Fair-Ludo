using System;
using System.Collections;
using Ludo.Logic.Geometry;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>A gold crown that drops (with three bounces) onto a corner or a podium winner and then gently spins.</summary>
    public sealed class CrownView : MonoBehaviour
    {
        static Mesh mesh;
        static Material material;
        Vector3 rest;
        bool idle;

        public static CrownView Create(Transform parent)
        {
            if (mesh == null)
            {
                mesh = MeshConvert.ToUnity(SolidMeshes.BuildCrown(), "Crown");
                material = ToonMaterials.Create("Crown", MeshConvert.ToColor(Themes.All[0].Shade), 0.35f, 0.5f);
            }
            var go = new GameObject("Crown");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            go.SetActive(false);
            return go.AddComponent<CrownView>();
        }

        /// <summary>Instantiates and draws a crown off-screen for two frames (mesh/material/shader warm-up), then removes it.</summary>
        public static IEnumerator Warm(Transform parent)
        {
            var c = Create(parent);
            c.transform.position = new Vector3(0f, -200f, 0f);
            c.gameObject.SetActive(true);
            yield return null;
            yield return null;
            Destroy(c.gameObject);
        }

        public IEnumerator DropTo(Vector3 target, float scale, Func<bool> skip)
        {
            rest = target;
            transform.localScale = Vector3.one * scale;
            gameObject.SetActive(true);
            idle = false;

            if (!MotionSettings.Reduce)
            {
                const float duration = 0.95f, height = 6f;
                for (float t = 0f; t < duration && !skip(); t += Time.deltaTime)
                {
                    float u = t / duration;
                    transform.position = target + Vector3.up * (height * Curves.DiceHeight(u));
                    transform.rotation = Quaternion.Euler(0f, 540f * (1f - u), 0f);
                    yield return null;
                }
            }
            transform.SetPositionAndRotation(target, Quaternion.identity);
            idle = true;
        }

        void Update()
        {
            if (!idle || MotionSettings.Reduce) return;
            transform.position = rest + Vector3.up * (0.05f * Mathf.Sin(Time.time * 2f));
            transform.Rotate(0f, 35f * Time.deltaTime, 0f, Space.World);
        }
    }
}
