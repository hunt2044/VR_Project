using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Bai25.Editor
{
    /// <summary>
    /// Sinh các Mesh 3D chi tiết bằng code (hộp bo góc/bevel, bóng đèn tròn thuôn cổ lathe,
    /// dây dẫn cong 3D theo đường Bezier) để thay cho các primitive thô, vẫn đảm bảo nhẹ và 60 FPS WebGL.
    /// </summary>
    public static class ProceduralMeshFactory
    {
        private const string MeshDir = "Assets/Meshes";

        public static Mesh CreateBeveledBox(string name, Vector3 size, float bevel, int segments = 2)
        {
            // Tạo hộp có cạnh vát/bo góc (chamfered box) bằng cách dịch các đỉnh của lưới chia mặt
            Vector3 half = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.45f);

            Mesh mesh = new Mesh { name = name };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 6 mặt với viền vát (3x3 grid mỗi mặt -> bo đều 12 cạnh và 8 góc)
            AddBeveledFace(verts, uvs, tris, Vector3.forward, Vector3.right, Vector3.up, half.z, half.x, half.y, b);
            AddBeveledFace(verts, uvs, tris, Vector3.back, Vector3.left, Vector3.up, half.z, half.x, half.y, b);
            AddBeveledFace(verts, uvs, tris, Vector3.right, Vector3.back, Vector3.up, half.x, half.z, half.y, b);
            AddBeveledFace(verts, uvs, tris, Vector3.left, Vector3.forward, Vector3.up, half.x, half.z, half.y, b);
            AddBeveledFace(verts, uvs, tris, Vector3.up, Vector3.right, Vector3.back, half.y, half.x, half.z, b);
            AddBeveledFace(verts, uvs, tris, Vector3.down, Vector3.right, Vector3.forward, half.y, half.x, half.z, b);

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMeshAsset(name, mesh);
        }

        private static void AddBeveledFace(
            List<Vector3> verts,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 normal,
            Vector3 right,
            Vector3 up,
            float depth,
            float halfW,
            float halfH,
            float b)
        {
            int baseIdx = verts.Count;
            float[] xs = { -halfW, -halfW + b, halfW - b, halfW };
            float[] ys = { -halfH, -halfH + b, halfH - b, halfH };

            for (int iy = 0; iy < 4; iy++)
            {
                for (int ix = 0; ix < 4; ix++)
                {
                    bool edgeX = (ix == 0 || ix == 3);
                    bool edgeY = (iy == 0 || iy == 3);
                    float d = depth;
                    if (edgeX && edgeY) d -= b * 0.85f;
                    else if (edgeX || edgeY) d -= b * 0.45f;

                    Vector3 p = normal * d + right * xs[ix] + up * ys[iy];
                    verts.Add(p);
                    uvs.Add(new Vector2((xs[ix] + halfW) / (2f * halfW), (ys[iy] + halfH) / (2f * halfH)));
                }
            }

            for (int iy = 0; iy < 3; iy++)
            {
                for (int ix = 0; ix < 3; ix++)
                {
                    int i0 = baseIdx + iy * 4 + ix;
                    int i1 = i0 + 1;
                    int i2 = i0 + 4;
                    int i3 = i2 + 1;

                    tris.Add(i0);
                    tris.Add(i2);
                    tris.Add(i1);

                    tris.Add(i1);
                    tris.Add(i2);
                    tris.Add(i3);
                }
            }
        }

        internal static Mesh CreateMeterHousing(out Vector3 panelCenter, out Quaternion panelRotation)
        {
            const string name = "Mesh_MeterBody";
            const float front = -0.052f;
            const float back = 0.080f;
            const float frontTop = 0.038f;
            const float backTop = 0.105f;

            var vertices = new List<Vector3>(96);
            var shellIndices = new List<int>(84);
            var baseIndices = new List<int>(84);

            AddEnclosure(shellIndices, 0.108f, front, back, 0.011f, 0.022f, frontTop, backTop);
            AddEnclosure(baseIndices, 0.112f, -0.105f, 0.080f, 0.014f, 0.006f, 0.024f, 0.024f);

            float tilt = Mathf.Atan2(back - front, backTop - frontTop) * Mathf.Rad2Deg;
            panelRotation = Quaternion.Euler(tilt, 0f, 0f);
            panelCenter = new Vector3(0f, (frontTop + backTop) * 0.5f, (front + back) * 0.5f) +
                panelRotation * Vector3.back * 0.002f;

            Mesh mesh = new Mesh { name = name, subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(shellIndices, 0);
            mesh.SetTriangles(baseIndices, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMeshAsset(name, mesh);

            void AddEnclosure(List<int> indices, float halfWidth, float frontZ, float backZ,
                float corner, float bottom, float frontHeight, float backHeight)
            {
                var outline = new[]
                {
                    new Vector2(-halfWidth + corner, frontZ), new Vector2(halfWidth - corner, frontZ),
                    new Vector2(halfWidth, frontZ + corner), new Vector2(halfWidth, backZ - corner),
                    new Vector2(halfWidth - corner, backZ), new Vector2(-halfWidth + corner, backZ),
                    new Vector2(-halfWidth, backZ - corner), new Vector2(-halfWidth, frontZ + corner)
                };

                var topFace = new Vector3[outline.Length];
                var bottomFace = new Vector3[outline.Length];
                for (int i = 0; i < outline.Length; i++)
                {
                    Vector2 point = outline[i];
                    float fraction = Mathf.InverseLerp(frontZ, backZ, point.y);
                    topFace[i] = new Vector3(point.x, Mathf.Lerp(frontHeight, backHeight, fraction), point.y);
                    bottomFace[i] = new Vector3(point.x, bottom, point.y);
                }

                for (int i = 0; i < outline.Length; i++)
                {
                    int next = (i + 1) % outline.Length;
                    AddFace(indices, bottomFace[i], topFace[i], topFace[next], bottomFace[next]);
                }

                AddFace(indices, bottomFace);
                System.Array.Reverse(topFace);
                AddFace(indices, topFace);
            }

            void AddFace(List<int> indices, params Vector3[] face)
            {
                int first = vertices.Count;
                vertices.AddRange(face);
                for (int i = 1; i < face.Length - 1; i++)
                {
                    indices.Add(first);
                    indices.Add(first + i);
                    indices.Add(first + i + 1);
                }
            }
        }

        public static Mesh CreateLatheBulb(string name, int radialSegments = 20)
        {
            // Biên dạng bóng đèn tròn thuôn cổ (từ đui lên đỉnh)
            Vector2[] profile =
            {
                new Vector2(0.016f, 0.000f),
                new Vector2(0.018f, 0.014f),
                new Vector2(0.028f, 0.028f),
                new Vector2(0.042f, 0.046f),
                new Vector2(0.046f, 0.064f),
                new Vector2(0.042f, 0.082f),
                new Vector2(0.028f, 0.096f),
                new Vector2(0.012f, 0.104f),
                new Vector2(0.000f, 0.106f)
            };

            return CreateLatheMesh(name, profile, radialSegments);
        }

        private static Mesh CreateLatheMesh(string name, Vector2[] profile, int radialSegments)
        {
            Mesh mesh = new Mesh { name = name };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int rings = profile.Length;
            for (int r = 0; r < rings; r++)
            {
                float radius = profile[r].x;
                float y = profile[r].y;
                float v = r / (float)(rings - 1);

                for (int s = 0; s <= radialSegments; s++)
                {
                    float u = s / (float)radialSegments;
                    float ang = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * radius, y, Mathf.Sin(ang) * radius));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = radialSegments + 1;
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < radialSegments; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = (r + 1) * stride + s;
                    int d = c + 1;

                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(b);

                    tris.Add(b);
                    tris.Add(c);
                    tris.Add(d);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMeshAsset(name, mesh);
        }

        public static Mesh CreateCurvedWire(
            string name,
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            float radius = 0.0055f,
            int pathSegments = 14,
            int radialSegments = 8)
        {
            Mesh mesh = new Mesh { name = name };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= pathSegments; i++)
            {
                float t = i / (float)pathSegments;
                Vector3 center = EvalCubicBezier(p0, p1, p2, p3, t);
                Vector3 tangent = EvalCubicBezierTangent(p0, p1, p2, p3, t).normalized;
                if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.forward;

                Vector3 up = Mathf.Abs(Vector3.Dot(tangent, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up;
                Vector3 binormal = Vector3.Cross(tangent, up).normalized;
                Vector3 normal = Vector3.Cross(binormal, tangent).normalized;

                for (int s = 0; s <= radialSegments; s++)
                {
                    float u = s / (float)radialSegments;
                    float ang = u * Mathf.PI * 2f;
                    Vector3 offset = (normal * Mathf.Cos(ang) + binormal * Mathf.Sin(ang)) * radius;
                    verts.Add(center + offset);
                    uvs.Add(new Vector2(u, t * 4f));
                }
            }

            int stride = radialSegments + 1;
            for (int i = 0; i < pathSegments; i++)
            {
                for (int s = 0; s < radialSegments; s++)
                {
                    int a = i * stride + s;
                    int b = a + 1;
                    int c = (i + 1) * stride + s;
                    int d = c + 1;

                    tris.Add(a);
                    tris.Add(b);
                    tris.Add(c);

                    tris.Add(b);
                    tris.Add(d);
                    tris.Add(c);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMeshAsset(name, mesh);
        }

        private static Vector3 EvalCubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            return u * u * u * p0 +
                   3f * u * u * t * p1 +
                   3f * u * t * t * p2 +
                   t * t * t * p3;
        }

        private static Vector3 EvalCubicBezierTangent(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            return 3f * u * u * (p1 - p0) +
                   6f * u * t * (p2 - p1) +
                   3f * t * t * (p3 - p2);
        }

        private static Mesh SaveMeshAsset(string name, Mesh mesh)
        {
            if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets", "Meshes");
            string path = $"{MeshDir}/{name}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
