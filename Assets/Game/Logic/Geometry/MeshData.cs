using System.Collections.Generic;

namespace Ludo.Logic.Geometry
{
    /// <summary>
    /// Engine-neutral triangle mesh. Winding convention = Unity's: a triangle (a, b, c) faces the viewer when
    /// Cross(b - a, c - a) points at the viewer. Every builder here is tested to wind OUTWARD under that rule.
    /// </summary>
    public sealed class MeshData
    {
        public readonly List<Vec3> Positions = new List<Vec3>();
        public readonly List<Vec3> Normals = new List<Vec3>();
        public readonly List<Rgba> Colors = new List<Rgba>();
        public readonly List<int> Triangles = new List<int>();

        public int VertexCount => Positions.Count;
        public int TriangleCount => Triangles.Count / 3;

        public int AddVertex(Vec3 position, Vec3 normal, Rgba color)
        {
            Positions.Add(position);
            Normals.Add(normal);
            Colors.Add(color);
            return Positions.Count - 1;
        }

        public void AddTriangle(int a, int b, int c)
        {
            Triangles.Add(a); Triangles.Add(b); Triangles.Add(c);
        }

        /// <summary>Flat-shaded triangle, wound exactly as given.</summary>
        public void AddFlatTriangle(Vec3 a, Vec3 b, Vec3 c, Rgba color)
        {
            Vec3 n = Vec3.Cross(b - a, c - a).Normalized;
            AddTriangle(AddVertex(a, n, color), AddVertex(b, n, color), AddVertex(c, n, color));
        }

        /// <summary>Flat triangle that is flipped if needed so its face normal agrees with <paramref name="desiredNormal"/>.</summary>
        public void AddOrientedTriangle(Vec3 a, Vec3 b, Vec3 c, Vec3 desiredNormal, Rgba color)
        {
            if (Vec3.Dot(Vec3.Cross(b - a, c - a), desiredNormal) < 0f) { var t = b; b = c; c = t; }
            AddFlatTriangle(a, b, c, color);
        }

        public void AddOrientedQuad(Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 desiredNormal, Rgba color)
        {
            AddOrientedTriangle(a, b, c, desiredNormal, color);
            AddOrientedTriangle(a, c, d, desiredNormal, color);
        }

        /// <summary>Triangle flipped if needed to face away from a point inside a convex solid.</summary>
        public void AddOutwardTriangle(Vec3 a, Vec3 b, Vec3 c, Vec3 interior, Rgba color)
        {
            Vec3 centroid = (a + b + c) * (1f / 3f);
            AddOrientedTriangle(a, b, c, centroid - interior, color);
        }

        public void Append(MeshData other, Vec3 offset, float scale = 1f)
        {
            int baseIndex = VertexCount;
            for (int i = 0; i < other.VertexCount; i++)
                AddVertex(other.Positions[i] * scale + offset, other.Normals[i], other.Colors[i]);
            foreach (int t in other.Triangles) Triangles.Add(baseIndex + t);
        }
    }
}
