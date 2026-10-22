using System.Collections.Generic;

namespace Ludo.Logic.Geometry
{
    /// <summary>Which die face points where, and where its pips go. Opposite faces sum to 7.</summary>
    public static class DiceModel
    {
        public static Vec3 FaceNormal(int value)
        {
            switch (value)
            {
                case 1: return Vec3.Up;
                case 6: return -Vec3.Up;
                case 2: return Vec3.Forward;
                case 5: return -Vec3.Forward;
                case 3: return Vec3.Right;
                case 4: return -Vec3.Right;
                default: throw new System.ArgumentOutOfRangeException(nameof(value));
            }
        }

        public static void FaceTangents(Vec3 n, out Vec3 u, out Vec3 v)
        {
            u = System.Math.Abs(Vec3.Dot(n, Vec3.Up)) > 0.99f ? Vec3.Right : Vec3.Cross(n, Vec3.Up).Normalized;
            v = Vec3.Cross(n, u).Normalized;
        }

        static readonly (int, int)[][] Grid =
        {
            null,
            new[] { (0, 0) },
            new[] { (-1, -1), (1, 1) },
            new[] { (-1, -1), (0, 0), (1, 1) },
            new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) },
            new[] { (-1, -1), (-1, 1), (0, 0), (1, -1), (1, 1) },
            new[] { (-1, -1), (-1, 0), (-1, 1), (1, -1), (1, 0), (1, 1) }
        };

        /// <summary>Pip centres on the face, for a die whose half-size is <paramref name="halfSize"/>.</summary>
        public static List<Vec3> PipPositions(int value, float halfSize, float spacing)
        {
            Vec3 n = FaceNormal(value);
            FaceTangents(n, out Vec3 u, out Vec3 v);
            var list = new List<Vec3>();
            foreach (var (a, b) in Grid[value]) list.Add(n * halfSize + u * (a * spacing) + v * (b * spacing));
            return list;
        }
    }
}
