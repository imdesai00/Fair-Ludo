using System;
using System.Collections.Generic;

namespace Ludo.Logic.Geometry
{
    public readonly struct ProfilePoint
    {
        public readonly float Radius, Y;
        public readonly Rgba Color;
        public ProfilePoint(float radius, float y, Rgba color) { Radius = radius; Y = y; Color = color; }
    }

    public static class MeshBuilder
    {
        static readonly Vec3[] Axes = { Vec3.Right, Vec3.Up, Vec3.Forward };

        static float Comp(Vec3 v, int axis) => axis == 0 ? v.X : axis == 1 ? v.Y : v.Z;

        // ------------------------------------------------------------------ boxes

        public static void AddBox(MeshData m, Vec3 center, Vec3 half, Rgba color)
        {
            for (int a = 0; a < 3; a++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int b = (a + 1) % 3, c = (a + 2) % 3;
                    Vec3 n = Axes[a] * s;
                    Vec3 o = center + n * Comp(half, a);
                    Vec3 eb = Axes[b] * Comp(half, b), ec = Axes[c] * Comp(half, c);
                    m.AddOrientedQuad(o - eb - ec, o + eb - ec, o + eb + ec, o - eb + ec, n, color);
                }
        }

        /// <summary>Box whose 12 edges are chamfered by <paramref name="bevel"/> (the toy / pebble look).</summary>
        public static void AddBeveledBox(MeshData m, Vec3 center, Vec3 half, float bevel, Rgba color)
        {
            var h = new[] { half.X, half.Y, half.Z };
            if (bevel <= 0f || bevel >= Math.Min(h[0], Math.Min(h[1], h[2])))
                throw new ArgumentOutOfRangeException(nameof(bevel));

            // Faces: shrunk by the bevel on both tangent axes.
            for (int a = 0; a < 3; a++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int b = (a + 1) % 3, c = (a + 2) % 3;
                    Vec3 n = Axes[a] * s;
                    Vec3 o = center + n * h[a];
                    Vec3 eb = Axes[b] * (h[b] - bevel), ec = Axes[c] * (h[c] - bevel);
                    m.AddOrientedQuad(o - eb - ec, o + eb - ec, o + eb + ec, o - eb + ec, n, color);
                }

            // Edge strips: for every pair of axes (a, b) and sign pair, a strip along the third axis c.
            for (int a = 0; a < 3; a++)
                for (int b = a + 1; b < 3; b++)
                {
                    int c = 3 - a - b;
                    for (int sa = -1; sa <= 1; sa += 2)
                        for (int sb = -1; sb <= 1; sb += 2)
                        {
                            Vec3 ea = Axes[a] * sa, eb = Axes[b] * sb, ec = Axes[c] * (h[c] - bevel);
                            Vec3 pa = center + ea * h[a] + eb * (h[b] - bevel);
                            Vec3 pb = center + eb * h[b] + ea * (h[a] - bevel);
                            m.AddOrientedQuad(pa - ec, pa + ec, pb + ec, pb - ec, ea + eb, color);
                        }
                }

            // Corner triangles.
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vec3 ex = Vec3.Right * sx, ey = Vec3.Up * sy, ez = Vec3.Forward * sz;
                        float ix = h[0] - bevel, iy = h[1] - bevel, iz = h[2] - bevel;
                        Vec3 px = center + ex * h[0] + ey * iy + ez * iz;
                        Vec3 py = center + ey * h[1] + ex * ix + ez * iz;
                        Vec3 pz = center + ez * h[2] + ex * ix + ey * iy;
                        m.AddOrientedTriangle(px, py, pz, ex + ey + ez, color);
                    }
        }

        // ------------------------------------------------------------------ prisms (flat shapes extruded along Y)

        /// <summary>
        /// Extrudes a polygon given in the XZ plane. Must be star-shaped around its average point
        /// (convex shapes and stars both are). Caps are fanned from that point.
        /// </summary>
        public static void AddPrism(MeshData m, IList<(float x, float z)> poly, float y0, float y1, Rgba color)
        {
            int n = poly.Count;
            if (n < 3) throw new ArgumentException("Polygon needs 3+ points.");

            float cx = 0, cz = 0;
            foreach (var p in poly) { cx += p.x; cz += p.z; }
            cx /= n; cz /= n;
            var topCenter = new Vec3(cx, y1, cz);
            var botCenter = new Vec3(cx, y0, cz);

            for (int i = 0; i < n; i++)
            {
                var p = poly[i];
                var q = poly[(i + 1) % n];
                m.AddOrientedTriangle(topCenter, new Vec3(p.x, y1, p.z), new Vec3(q.x, y1, q.z), Vec3.Up, color);
                m.AddOrientedTriangle(botCenter, new Vec3(p.x, y0, p.z), new Vec3(q.x, y0, q.z), -Vec3.Up, color);

                // Side wall: outward = the edge's perpendicular that points out of the polygon.
                float ex = q.x - p.x, ez = q.z - p.z;
                var perp = new Vec3(ez, 0, -ex);
                float mx = (p.x + q.x) * 0.5f, mz = (p.z + q.z) * 0.5f;
                float len = (float)Math.Sqrt(ex * ex + ez * ez);
                if (len < 1e-9f) continue;
                if (Inside(poly, mx + perp.X / len * 1e-3f, mz + perp.Z / len * 1e-3f)) perp = -perp;
                m.AddOrientedQuad(new Vec3(p.x, y0, p.z), new Vec3(q.x, y0, q.z), new Vec3(q.x, y1, q.z), new Vec3(p.x, y1, p.z), perp, color);
            }
        }

        public static bool Inside(IList<(float x, float z)> poly, float x, float z)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                if ((poly[i].z > z) != (poly[j].z > z) &&
                    x < (poly[j].x - poly[i].x) * (z - poly[i].z) / (poly[j].z - poly[i].z) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        public static List<(float x, float z)> RegularPolygon(float cx, float cz, float radius, int sides, float rotationRad = 0f)
        {
            var pts = new List<(float, float)>(sides);
            for (int i = 0; i < sides; i++)
            {
                double a = rotationRad + i * 2.0 * Math.PI / sides;
                pts.Add((cx + radius * (float)Math.Cos(a), cz + radius * (float)Math.Sin(a)));
            }
            return pts;
        }

        public static List<(float x, float z)> Star(float cx, float cz, float outer, float inner, int points = 5)
        {
            var pts = new List<(float, float)>(points * 2);
            for (int i = 0; i < points * 2; i++)
            {
                double a = Math.PI / 2 + i * Math.PI / points;
                float r = i % 2 == 0 ? outer : inner;
                pts.Add((cx + r * (float)Math.Cos(a), cz + r * (float)Math.Sin(a)));
            }
            return pts;
        }

        public static void AddCylinder(MeshData m, Vec3 baseCenter, float radius, float height, int sides, Rgba color) =>
            AddPrism(m, RegularPolygon(baseCenter.X, baseCenter.Z, radius, sides), baseCenter.Y, baseCenter.Y + height, color);

        // ------------------------------------------------------------------ pointy solids (flat shaded, convex)

        public static void AddPyramid(MeshData m, Vec3 baseCenter, float radius, float height, int sides, Rgba color)
        {
            var ring = RegularPolygon(baseCenter.X, baseCenter.Z, radius, sides);
            var apex = baseCenter + Vec3.Up * height;
            var interior = baseCenter + Vec3.Up * (height * 0.25f);
            for (int i = 0; i < sides; i++)
            {
                var p = new Vec3(ring[i].x, baseCenter.Y, ring[i].z);
                var q = new Vec3(ring[(i + 1) % sides].x, baseCenter.Y, ring[(i + 1) % sides].z);
                m.AddOutwardTriangle(p, q, apex, interior, color);
                m.AddOutwardTriangle(baseCenter, p, q, interior, color);
            }
        }

        public static void AddOctahedron(MeshData m, Vec3 center, float rx, float ry, float rz, Rgba color)
        {
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                        m.AddOutwardTriangle(center + Vec3.Right * (sx * rx), center + Vec3.Up * (sy * ry), center + Vec3.Forward * (sz * rz), center, color);
        }

        // ------------------------------------------------------------------ surfaces of revolution (pawns, domes, spheres)

        /// <summary>
        /// Lathes a profile (bottom to top, outer silhouette) around the Y axis with smooth normals.
        /// Profile points with radius 0 are poles.
        /// </summary>
        public static void AddLathe(MeshData m, Vec3 origin, IList<ProfilePoint> profile, int segments)
        {
            int rings = profile.Count;
            if (rings < 2 || segments < 3) throw new ArgumentException("Need 2+ profile points and 3+ segments.");

            // Outward 2D normal per profile point, from the neighbouring tangent.
            var nr = new float[rings];
            var ny = new float[rings];
            for (int i = 0; i < rings; i++)
            {
                var prev = profile[Math.Max(i - 1, 0)];
                var next = profile[Math.Min(i + 1, rings - 1)];
                if (profile[i].Radius < 1e-4f) { nr[i] = 0f; ny[i] = i == 0 ? -1f : 1f; continue; } // poles point straight along the axis
                float tr = next.Radius - prev.Radius, ty = next.Y - prev.Y;
                float l = (float)Math.Sqrt(tr * tr + ty * ty);
                if (l < 1e-9f) { nr[i] = 1; ny[i] = 0; continue; }
                nr[i] = ty / l;
                ny[i] = -tr / l;
            }

            int first = m.VertexCount;
            for (int i = 0; i < rings; i++)
                for (int s = 0; s < segments; s++)
                {
                    double a = s * 2.0 * Math.PI / segments;
                    float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                    var pt = profile[i];
                    m.AddVertex(origin + new Vec3(pt.Radius * ca, pt.Y, pt.Radius * sa), new Vec3(nr[i] * ca, ny[i], nr[i] * sa).Normalized, pt.Color);
                }

            for (int i = 0; i < rings - 1; i++)
                for (int s = 0; s < segments; s++)
                {
                    int s2 = (s + 1) % segments;
                    int a = first + i * segments + s, b = first + i * segments + s2;
                    int c = first + (i + 1) * segments + s2, d = first + (i + 1) * segments + s;
                    AddSmoothTriangle(m, a, b, c);
                    AddSmoothTriangle(m, a, c, d);
                }
        }

        // Keeps the triangle only if it has area, flipped so it agrees with its own vertex normals.
        static void AddSmoothTriangle(MeshData m, int a, int b, int c)
        {
            Vec3 pa = m.Positions[a], pb = m.Positions[b], pc = m.Positions[c];
            Vec3 face = Vec3.Cross(pb - pa, pc - pa);
            if (face.Length < 1e-9f) return;
            Vec3 avg = m.Normals[a] + m.Normals[b] + m.Normals[c];
            if (Vec3.Dot(face, avg) < 0f) m.AddTriangle(a, c, b);
            else m.AddTriangle(a, b, c);
        }

        public static void AddSphere(MeshData m, Vec3 center, float radius, int rings, int segments, Rgba color)
        {
            var profile = new List<ProfilePoint>(rings + 1);
            for (int i = 0; i <= rings; i++)
            {
                double t = -Math.PI / 2 + Math.PI * i / rings;
                profile.Add(new ProfilePoint(radius * (float)Math.Cos(t), radius * (float)Math.Sin(t), color));
            }
            AddLathe(m, center, profile, segments);
        }
    }
}
