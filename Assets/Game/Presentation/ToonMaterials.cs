using Ludo.Logic.Geometry;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ludo.Presentation
{
    public static class ToonMaterials
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int ShadeColor = Shader.PropertyToID("_ShadeColor");
        static readonly int Glow = Shader.PropertyToID("_Glow");
        static readonly int RimStrength = Shader.PropertyToID("_RimStrength");

        static Shader shader;
        static bool resolved;

        /// <summary>True when the toon shader could not be used and flat fallback colours are showing.</summary>
        public static bool UsingFallback { get; private set; }

        static Shader Resolve()
        {
            if (resolved) return shader;
            resolved = true;

            var toon = Resources.Load<Shader>("LudoToon");
            if (toon == null) toon = Shader.Find("Ludo/Toon");
            if (toon != null && toon.isSupported) { shader = toon; return shader; }

            UsingFallback = true;
            Debug.LogError("Ludo/Toon shader missing or failed to compile - using flat fallback. Check the Console for shader errors in Assets/Game/Presentation/Resources/LudoToon.shader.");
            shader = Shader.Find("Sprites/Default");
            return shader;
        }

        public static Material Create(string name, Color shade, float glow, float rim)
        {
            var sh = Resolve();
            var mat = new Material(sh) { name = name };
            mat.SetColor(BaseColor, Color.white);
            if (mat.HasProperty(ShadeColor)) mat.SetColor(ShadeColor, shade);
            if (mat.HasProperty(Glow)) mat.SetFloat(Glow, glow);
            if (mat.HasProperty(RimStrength)) mat.SetFloat(RimStrength, rim);
            return mat;
        }

        public static void Update(Material mat, Color shade, float glow, float rim)
        {
            if (mat.HasProperty(ShadeColor)) mat.SetColor(ShadeColor, shade);
            if (mat.HasProperty(Glow)) mat.SetFloat(Glow, glow);
            if (mat.HasProperty(RimStrength)) mat.SetFloat(RimStrength, rim);
        }

        public static void SetTint(Material mat, Color tint) { mat.SetColor(BaseColor, tint); }
    }

    public static class MeshConvert
    {
        /// <summary>
        /// Vertex colours are authored in sRGB; in a Linear-colour-space project the GPU expects linear
        /// values in the vertex stream (material Color properties are converted for us, vertex data is not).
        /// </summary>
        public static Mesh ToUnity(MeshData data, string name)
        {
            int n = data.VertexCount;
            var verts = new Vector3[n];
            var norms = new Vector3[n];
            var cols = new Color[n];
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int i = 0; i < n; i++)
            {
                var p = data.Positions[i]; var nn = data.Normals[i]; var c = data.Colors[i];
                verts[i] = new Vector3(p.X, p.Y, p.Z);
                norms[i] = new Vector3(nn.X, nn.Y, nn.Z);
                var col = new Color(c.R, c.G, c.B, c.A);
                cols[i] = linear ? col.linear : col;
            }

            var mesh = new Mesh { name = name };
            if (n > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.colors = cols;
            mesh.triangles = data.Triangles.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Color ToColor(Rgba c) => new Color(c.R, c.G, c.B, c.A);
    }

    /// <summary>Accessibility switch. Wired to a settings toggle in step 6/7; every motion system already respects it.</summary>
    public static class MotionSettings
    {
        public static bool Reduce;
    }
}
