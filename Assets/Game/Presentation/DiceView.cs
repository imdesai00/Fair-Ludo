using System;
using System.Collections;
using Ludo.Logic;
using Ludo.Logic.Geometry;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>
    /// The 3D die. COSMETIC ONLY: Roll() receives a value that was already drawn by DiceService and merely plays a
    /// scripted tumble that ends with exactly that face up. Nothing here can influence, or even sees, any randomness.
    /// The "random-looking" spin axis and yaw come from a fixed formula of the roll counter.
    /// </summary>
    public sealed class DiceView : MonoBehaviour
    {
        const float Scale = 1.5f;
        const float DropHeight = 4.5f;
        const float Duration = 1.25f;

        Transform body;
        Material material;
        int rollCount;
        Vector3 restPosition;

        /// <summary>Fires each time the die touches the table (hook for sound + haptics in step 6).</summary>
        public event Action Impact;

        public void Build()
        {
            var go = new GameObject("DiceBody");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshConvert.ToUnity(SolidMeshes.BuildDice(), "Dice");
            var r = go.AddComponent<MeshRenderer>();
            material = ToonMaterials.Create("Dice", MeshConvert.ToColor(Themes.All[0].Shade), 0f, 0.4f);
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = true;
            body = go.transform;
            body.localScale = Vector3.one * Scale;
            restPosition = new Vector3(7f, SolidMeshes.CellTop + SolidMeshes.DiceHalf * Scale, 7f);
            body.position = restPosition;
            go.SetActive(false);
        }

        public void ApplyTheme(BoardTheme theme) =>
            ToonMaterials.Update(material, MeshConvert.ToColor(theme.Shade), theme.Glow * 0.4f, 0.4f);

        /// <summary>Draws the die once, far off-screen, so its first real roll does not compile shaders mid-game.</summary>
        public System.Collections.IEnumerator Warm()
        {
            var saved = body.position;
            body.position = new Vector3(0f, -200f, 0f);
            body.gameObject.SetActive(true);
            yield return null;
            yield return null;
            body.gameObject.SetActive(false);
            body.position = saved;
        }

        public void Hide() { if (body != null) body.gameObject.SetActive(false); }

        static Quaternion FaceUp(int value, float yawDegrees)
        {
            Vec3 n = DiceModel.FaceNormal(value);
            return Quaternion.AngleAxis(yawDegrees, Vector3.up) * Quaternion.FromToRotation(new Vector3(n.X, n.Y, n.Z), Vector3.up);
        }

        public IEnumerator Roll(int seat, int value, Func<bool> skip)
        {
            rollCount++;
            body.gameObject.SetActive(true);

            Quaternion end = FaceUp(value, rollCount * 137.5f);
            var corner = BoardLayout.BaseCenter(seat);
            Vector3 toSeat = new Vector3(corner.X - 7f, 0f, corner.Y - 7f).normalized;
            Vector3 from = restPosition + toSeat * 4.5f;
            Vector3 axis = new Vector3(Mathf.Sin(rollCount * 1.7f), 0.6f, Mathf.Cos(rollCount * 2.3f)).normalized;
            float spin = 900f + (rollCount % 3) * 90f;

            if (MotionSettings.Reduce)
            {
                body.SetPositionAndRotation(restPosition, end);
                yield break;
            }

            int nextImpact = 0;
            for (float t = 0f; t < Duration && !skip(); t += Time.deltaTime)
            {
                float u = t / Duration;
                Vector3 p = Vector3.Lerp(from, restPosition, Curves.EaseOut(u));
                p.y = restPosition.y + DropHeight * Curves.DiceHeight(u);
                body.SetPositionAndRotation(p, Quaternion.AngleAxis(spin * Curves.DiceSpinRemaining(u), axis) * end);

                while (nextImpact < Curves.DiceImpactTimes.Length - 1 && u >= Curves.DiceImpactTimes[nextImpact])
                {
                    Impact?.Invoke();
                    nextImpact++;
                }
                yield return null;
            }
            body.SetPositionAndRotation(restPosition, end);
        }
    }
}
