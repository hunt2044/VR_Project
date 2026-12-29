using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Bai25.Editor
{
    internal static class VRProceduralMeshFactory
    {
        private const string MeshDir = "Assets/Meshes/VR";

        public static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Meshes")) AssetDatabase.CreateFolder("Assets", "Meshes");
            if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/Meshes", "VR");
        }

        public static Mesh GetBeveledUnitBox()
        {
            return CreateBeveledBox("VR_BeveledUnitBox", Vector3.one, 0.045f);
        }

        public static Mesh CreateBeveledBox(string name, Vector3 size, float bevel)
        {
            Vector3 half = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.42f);
            var verts = new List<Vector3>(96);
            var uvs = new List<Vector2>(96);
            var tris = new List<int>(324);

            AddBeveledFace(verts, uvs, tris, Vector3.forward, Vector3.right, Vector3.up, half.z, half.x, half.y, b);
            AddBeveledFace(verts, uvs, tris, Vector3.back, Vector3.left, Vector3.up, half.z, half.x, half.y, b);
            AddBeveledFace(verts, uvs, tris, Vector3.right, Vector3.back, Vector3.up, half.x, half.z, half.y, b);
            AddBeveledFace(verts, uvs, tris, Vector3.left, Vector3.forward, Vector3.up, half.x, half.z, half.y, b);
            AddBeveledFace(verts, uvs, tris, Vector3.up, Vector3.right, Vector3.back, half.y, half.x, half.z, b);
            AddBeveledFace(verts, uvs, tris, Vector3.down, Vector3.right, Vector3.forward, half.y, half.x, half.z, b);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return SaveMesh(name, mesh);
        }

        private static void AddBeveledFace(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector3 normal, Vector3 right, Vector3 up, float depth, float halfW, float halfH, float b)
        {
            int start = verts.Count;
            float[] xs = { -halfW, -halfW + b, halfW - b, halfW };
            float[] ys = { -halfH, -halfH + b, halfH - b, halfH };

            for (int iy = 0; iy < 4; iy++)
            {
                for (int ix = 0; ix < 4; ix++)
                {
                    bool ex = ix == 0 || ix == 3;
                    bool ey = iy == 0 || iy == 3;
                    float d = depth - (ex && ey ? b * 0.85f : (ex || ey ? b * 0.45f : 0f));
                    verts.Add(normal * d + right * xs[ix] + up * ys[iy]);
                    uvs.Add(new Vector2((xs[ix] + halfW) / (2f * halfW), (ys[iy] + halfH) / (2f * halfH)));
                }
            }

            for (int iy = 0; iy < 3; iy++)
            {
                for (int ix = 0; ix < 3; ix++)
                {
                    int i0 = start + iy * 4 + ix;
                    // Each face is defined so that right x up points out of the box.
                    tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 4);
                    tris.Add(i0 + 1); tris.Add(i0 + 5); tris.Add(i0 + 4);
                }
            }
        }

        public static Mesh CreateLathe(string name, Vector2[] profile, int segs = 32, bool doubleSided = false)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int rings = profile.Length;

            for (int r = 0; r < rings; r++)
            {
                float rad = profile[r].x;
                float y = profile[r].y;
                float v = r / (float)(rings - 1);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = segs + 1;
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s, b = a + 1, c = a + stride, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                    if (doubleSided)
                    {
                        tris.Add(a); tris.Add(b); tris.Add(c);
                        tris.Add(b); tris.Add(d); tris.Add(c);
                    }
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return SaveMesh(name, mesh);
        }

        public static Mesh CreateClockDisc(string name, float radius = 0.22f, int segs = 40)
        {
            var verts = new List<Vector3>(segs + 2) { Vector3.zero };
            var uvs = new List<Vector2>(segs + 2) { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>(segs * 3);

            // Faces -Z so it matches Quad orientation facing into the room
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * radius;
                float y = Mathf.Sin(a) * radius;
                verts.Add(new Vector3(x, y, 0f));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }
            for (int i = 1; i <= segs; i++)
            {
                tris.Add(0); tris.Add(i + 1); tris.Add(i);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMesh(name, mesh);
        }

        public static Mesh CreateClockBezel()
        {
            // Turned round wooden clock case + stepped rim facing -Z (rotated around X=90 in scene)
            Vector2[] profile =
            {
                new(0.000f, -0.028f), new(0.242f, -0.028f), new(0.252f, -0.018f),
                new(0.256f,  0.008f), new(0.246f,  0.026f), new(0.226f,  0.028f),
                new(0.214f,  0.020f), new(0.214f,  0.000f)
            };
            return CreateLathe("VR_ClockBezel", profile, 40);
        }

        public static Mesh CreateErlenmeyerFlask()
        {
            Vector2[] p =
            {
                new(0.000f, 0.000f), new(0.062f, 0.000f), new(0.068f, 0.012f),
                new(0.056f, 0.058f), new(0.032f, 0.125f), new(0.021f, 0.165f),
                new(0.021f, 0.215f), new(0.027f, 0.222f), new(0.018f, 0.222f),
                new(0.017f, 0.165f)
            };
            return CreateLathe("VR_ErlenmeyerFlask", p, 24);
        }

        public static Mesh CreateRoundFlask()
        {
            Vector2[] p =
            {
                new(0.000f, 0.000f), new(0.036f, 0.000f), new(0.062f, 0.028f),
                new(0.068f, 0.062f), new(0.056f, 0.098f), new(0.024f, 0.125f),
                new(0.020f, 0.190f), new(0.026f, 0.198f), new(0.016f, 0.198f)
            };
            return CreateLathe("VR_RoundFlask", p, 24);
        }

        public static Mesh CreateBeaker()
        {
            Vector2[] p =
            {
                new(0.000f, 0.000f), new(0.048f, 0.000f), new(0.050f, 0.008f),
                new(0.050f, 0.132f), new(0.054f, 0.138f), new(0.045f, 0.138f),
                new(0.045f, 0.008f), new(0.000f, 0.008f)
            };
            return CreateLathe("VR_Beaker", p, 24);
        }

        public static Mesh CreateHollowTrashBin()
        {
            Vector2[] p =
            {
                new(0.000f, 0.000f), new(0.125f, 0.000f), new(0.165f, 0.395f),
                new(0.176f, 0.415f), new(0.172f, 0.425f), new(0.156f, 0.422f),
                new(0.150f, 0.395f), new(0.114f, 0.014f), new(0.000f, 0.014f)
            };
            return CreateLathe("VR_HollowTrashBin", p, 32);
        }

        public static Mesh CreateDeskLampShade()
        {
            Vector2[] p =
            {
                new(0.022f, 0.140f), new(0.045f, 0.134f), new(0.075f, 0.105f),
                new(0.102f, 0.048f), new(0.112f, 0.004f), new(0.106f, 0.000f),
                new(0.096f, 0.045f), new(0.068f, 0.100f), new(0.020f, 0.132f)
            };
            return CreateLathe("VR_DeskLampShade", p, 28);
        }

        public static Mesh CreateFanMotorHousing()
        {
            Vector2[] p =
            {
                new(0.000f, -0.090f), new(0.088f, -0.082f), new(0.145f, -0.052f),
                new(0.172f, -0.018f), new(0.176f,  0.018f), new(0.148f,  0.055f),
                new(0.075f,  0.072f), new(0.025f,  0.076f)
            };
            return CreateLathe("VR_FanMotorHousing", p, 32);
        }

        public static Mesh CreatePlanterPot()
        {
            Vector2[] p =
            {
                new(0.000f, 0.000f), new(0.140f, 0.000f), new(0.175f, 0.120f),
                new(0.195f, 0.280f), new(0.206f, 0.335f), new(0.200f, 0.355f),
                new(0.180f, 0.355f), new(0.174f, 0.300f), new(0.000f, 0.300f)
            };
            return CreateLathe("VR_PlanterPot", p, 28);
        }

        public static Mesh CreateGlobePedestal()
        {
            Vector2[] p =
            {
                new(0.000f, 0.000f), new(0.115f, 0.000f), new(0.115f, 0.014f),
                new(0.098f, 0.026f), new(0.042f, 0.040f), new(0.026f, 0.072f),
                new(0.036f, 0.092f), new(0.022f, 0.112f), new(0.000f, 0.112f)
            };
            return CreateLathe("VR_GlobePedestal", p, 28);
        }

        public static Mesh CreateCurvedChairBack()
        {
            // Gently curved ergonomic bent-plywood chair backrest
            const int cols = 10, rows = 4;
            const float width = 0.42f, height = 0.26f, thick = 0.022f, curveDepth = 0.055f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int side = 0; side < 2; side++)
            {
                int baseIdx = verts.Count;
                float zOff = side == 0 ? thick * 0.5f : -thick * 0.5f;
                for (int r = 0; r <= rows; r++)
                {
                    float v = r / (float)rows;
                    float y = (v - 0.5f) * height;
                    for (int c = 0; c <= cols; c++)
                    {
                        float u = c / (float)cols;
                        float x = (u - 0.5f) * width;
                        float nx = (u - 0.5f) * 2f;
                        float z = -curveDepth * (1f - nx * nx) + zOff;
                        verts.Add(new Vector3(x, y, z));
                        uvs.Add(new Vector2(u, v));
                    }
                }
                int stride = cols + 1;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int a = baseIdx + r * stride + c, b = a + 1, d = a + stride, e = d + 1;
                        if (side == 0) { tris.Add(a); tris.Add(d); tris.Add(b); tris.Add(b); tris.Add(d); tris.Add(e); }
                        else { tris.Add(a); tris.Add(b); tris.Add(d); tris.Add(b); tris.Add(e); tris.Add(d); }
                    }
                }
            }

            var mesh = new Mesh { name = "VR_CurvedChairBack" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMesh("VR_CurvedChairBack", mesh);
        }

        public static Mesh CreateArcTube(string name, float arcRadius, float tubeRadius, float startDeg, float endDeg, int pathSegs = 24, int radSegs = 10)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= pathSegs; i++)
            {
                float t = i / (float)pathSegs;
                float ang = Mathf.Lerp(startDeg, endDeg, t) * Mathf.Deg2Rad;
                Vector3 center = new Vector3(Mathf.Sin(ang) * arcRadius, Mathf.Cos(ang) * arcRadius, 0f);
                Vector3 radial = new Vector3(Mathf.Sin(ang), Mathf.Cos(ang), 0f);
                Vector3 side = Vector3.forward;

                for (int s = 0; s <= radSegs; s++)
                {
                    float u = s / (float)radSegs;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(center + (radial * Mathf.Cos(a) + side * Mathf.Sin(a)) * tubeRadius);
                    uvs.Add(new Vector2(u, t));
                }
            }

            int stride = radSegs + 1;
            for (int i = 0; i < pathSegs; i++)
            {
                for (int s = 0; s < radSegs; s++)
                {
                    int a = i * stride + s, b = a + 1, c = a + stride, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMesh(name, mesh);
        }

        public static Mesh CreateBotanicalLeaf()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            const int segs = 7;

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float len = t * 0.34f;
                float archY = Mathf.Sin(t * Mathf.PI * 0.85f) * 0.12f - t * t * 0.08f;
                float halfW = Mathf.Sin(t * Mathf.PI) * 0.085f;
                verts.Add(new Vector3(-halfW, archY - 0.008f, len));
                verts.Add(new Vector3(0f, archY + 0.008f, len));
                verts.Add(new Vector3(halfW, archY - 0.008f, len));
                uvs.Add(new Vector2(0f, t)); uvs.Add(new Vector2(0.5f, t)); uvs.Add(new Vector2(1f, t));
            }
            for (int i = 0; i < segs; i++)
            {
                int r0 = i * 3, r1 = (i + 1) * 3;
                AddDoubleQuad(tris, r0, r0 + 1, r1, r1 + 1);
                AddDoubleQuad(tris, r0 + 1, r0 + 2, r1 + 1, r1 + 2);
            }

            var mesh = new Mesh { name = "VR_BotanicalLeaf" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMesh("VR_BotanicalLeaf", mesh);
        }

        private static void AddDoubleQuad(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a); tris.Add(c); tris.Add(b);
            tris.Add(b); tris.Add(c); tris.Add(d);
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(b); tris.Add(d); tris.Add(c);
        }

        private static Mesh SaveMesh(string name, Mesh mesh)
        {
            EnsureFolder();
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
