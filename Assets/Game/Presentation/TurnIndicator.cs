using Ludo.Logic;
using Ludo.Logic.Geometry;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>A pulsing frame around the active player's corner: the "it's your turn" marker (colour + position, not colour alone).</summary>
    public sealed class TurnIndicator : MonoBehaviour
    {
        Material material;
        Color color = Color.white;
        bool shown;

        public static TurnIndicator Create(Transform parent)
        {
            var go = new GameObject("TurnIndicator");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshConvert.ToUnity(SolidMeshes.BuildTurnFrame(), "TurnFrame");
            var r = go.AddComponent<MeshRenderer>();
            var t = go.AddComponent<TurnIndicator>();
            t.material = ToonMaterials.Create("Turn", Color.white, 1f, 0f);
            r.sharedMaterial = t.material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            return t;
        }

        public void Show(int seat)
        {
            var c = BoardLayout.BaseCenter(seat);
            transform.position = new Vector3(c.X, SolidMeshes.CellTop, c.Y);
            color = GameStyle.SeatColors[seat];
            shown = true;
            gameObject.SetActive(true);
            ToonMaterials.SetTint(material, color);
        }

        public void Hide()
        {
            shown = false;
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (!shown) return;
            float pulse = MotionSettings.Reduce ? 0.5f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            ToonMaterials.SetTint(material, Color.Lerp(color, Color.white, 0.55f * pulse));
        }
    }
}
