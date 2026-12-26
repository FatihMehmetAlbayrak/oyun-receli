using System.Collections.Generic;
using UnityEngine;

namespace HarputEscape
{
    /// <summary>
    /// Generates lightweight, smooth-shaded organic meshes for humanoid characters
    /// (sculpted torsos, tapered limbs, domed Artuklu helmets, curved capes, hoods, boots).
    /// Zero external asset bloat — ideal for fast WebGL loading.
    /// </summary>
    public static class SmoothMeshLib
    {
        private static readonly Dictionary<string, Mesh> _cache = new Dictionary<string, Mesh>();

        private static Mesh GetOrCreate(string key, System.Func<Mesh> builder)
        {
#if UNITY_EDITOR
            string folder = "Assets/_Project/Meshes";
            if (!UnityEditor.AssetDatabase.IsValidFolder(folder))
                UnityEditor.AssetDatabase.CreateFolder("Assets/_Project", "Meshes");
            string path = $"{folder}/{key}.asset";
            var saved = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved != null) return saved;

            var mesh = builder();
            mesh.name = key;
            if (!key.StartsWith("Lamellar")) mesh.RecalculateNormals();
            WeldSeamNormals(mesh);
            mesh.RecalculateBounds();
            UnityEditor.AssetDatabase.CreateAsset(mesh, path);
            return mesh;
#else
            if (_cache.TryGetValue(key, out var existing) && existing != null)
                return existing;
            var m = builder();
            m.name = key;
            m.RecalculateNormals();
            m.RecalculateBounds();
            _cache[key] = m;
            return m;
#endif
        }

        /// <summary>Averages normals of vertices that share a position and roughly a direction (hides lathe seams).</summary>
        private static void WeldSeamNormals(Mesh mesh)
        {
            var v = mesh.vertices;
            var n = mesh.normals;
            var sum = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < v.Length; i++)
            {
                var k = Vector3Int.RoundToInt(v[i] * 20000f);
                if (!sum.TryGetValue(k, out var l)) sum[k] = l = new List<int>();
                l.Add(i);
            }
            var res = (Vector3[])n.Clone();
            foreach (var l in sum.Values)
                foreach (int i in l)
                {
                    Vector3 acc = Vector3.zero;
                    foreach (int j in l) if (Vector3.Dot(n[i], n[j]) > 0.5f) acc += n[j];
                    res[i] = acc.normalized;
                }
            mesh.normals = res;
        }

        /// <summary>Lathe profile mesh around Y axis with elliptical X/Z radii per ring.</summary>
        public static Mesh BuildLathe(string key, Vector3[] rings, int radialSegs = 14)
        {
            // rings[i] = (y, radiusX, radiusZ)
            return GetOrCreate(key, () =>
            {
                int rCount = rings.Length;
                var verts = new Vector3[rCount * (radialSegs + 1) + 2];
                var uvs = new Vector2[verts.Length];
                var tris = new List<int>();

                for (int r = 0; r < rCount; r++)
                {
                    float y = rings[r].x;
                    float rx = rings[r].y;
                    float rz = rings[r].z;
                    float v = (float)r / (rCount - 1);
                    for (int s = 0; s <= radialSegs; s++)
                    {
                        float u = (float)s / radialSegs;
                        float a = u * Mathf.PI * 2f;
                        int idx = r * (radialSegs + 1) + s;
                        verts[idx] = new Vector3(Mathf.Cos(a) * rx, y, Mathf.Sin(a) * rz);
                        uvs[idx] = new Vector2(u, v);
                    }
                }

                for (int r = 0; r < rCount - 1; r++)
                {
                    for (int s = 0; s < radialSegs; s++)
                    {
                        int a = r * (radialSegs + 1) + s;
                        int b = a + radialSegs + 1;
                        int c = b + 1;
                        int d = a + 1;
                        tris.Add(a); tris.Add(b); tris.Add(d);
                        tris.Add(d); tris.Add(b); tris.Add(c);
                    }
                }

                int botCenter = rCount * (radialSegs + 1);
                int topCenter = botCenter + 1;
                verts[botCenter] = new Vector3(0f, rings[0].x, 0f);
                verts[topCenter] = new Vector3(0f, rings[rCount - 1].x, 0f);
                uvs[botCenter] = new Vector2(0.5f, 0f);
                uvs[topCenter] = new Vector2(0.5f, 1f);

                for (int s = 0; s < radialSegs; s++)
                {
                    tris.Add(botCenter); tris.Add(s + 1); tris.Add(s);
                    int tr = (rCount - 1) * (radialSegs + 1);
                    tris.Add(topCenter); tris.Add(tr + s); tris.Add(tr + s + 1);
                }

                var mesh = new Mesh();
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.triangles = tris.ToArray();
                return mesh;
            });
        }

        public static Mesh TorsoPlayer() => BuildLathe("SmoothTorsoPlayer", new[]
        {
            new Vector3(-0.34f, 0.23f, 0.14f), // hem
            new Vector3(-0.18f, 0.20f, 0.13f), // hips
            new Vector3(-0.04f, 0.17f, 0.11f), // waist taper
            new Vector3( 0.14f, 0.22f, 0.135f),// ribs
            new Vector3( 0.29f, 0.26f, 0.145f),// athletic chest
            new Vector3( 0.39f, 0.24f, 0.13f), // shoulders
            new Vector3( 0.43f, 0.12f, 0.10f), // collar
        }, 16);

        public static Mesh TorsoGuard() => BuildLathe("SmoothTorsoGuard", new[]
        {
            new Vector3(-0.36f, 0.27f, 0.165f),// flared kaftan hem
            new Vector3(-0.16f, 0.23f, 0.15f), // hips
            new Vector3(-0.04f, 0.20f, 0.135f),// belted waist
            new Vector3( 0.15f, 0.25f, 0.165f),// lamellar chest
            new Vector3( 0.31f, 0.29f, 0.175f),// broad armored chest
            new Vector3( 0.41f, 0.26f, 0.15f), // shoulder slope
            new Vector3( 0.45f, 0.14f, 0.12f), // neck ring
        }, 16);

        public static Mesh TaperedLimb(string key, float length, float topR, float midR, float botR) => BuildLathe($"{key}_{Mathf.RoundToInt(length * 100)}", new[]
        {
            new Vector3(-length, botR, botR * 0.96f),
            new Vector3(-length * 0.72f, Mathf.Lerp(midR, botR, 0.55f), Mathf.Lerp(midR, botR, 0.55f)),
            new Vector3(-length * 0.42f, midR, midR * 0.98f),
            new Vector3(-length * 0.10f, topR, topR * 0.96f),
            new Vector3(0.02f, topR * 0.72f, topR * 0.72f),
        }, 12);

        public static Mesh SculptedHead() => BuildLathe("SmoothSculptedHead", new[]
        {
            new Vector3(-0.11f, 0.045f, 0.055f), // chin tip
            new Vector3(-0.06f, 0.095f, 0.105f), // jawline
            new Vector3( 0.00f, 0.120f, 0.128f), // cheeks
            new Vector3( 0.07f, 0.128f, 0.136f), // brow
            new Vector3( 0.14f, 0.115f, 0.124f), // forehead
            new Vector3( 0.19f, 0.078f, 0.082f), // crown
            new Vector3( 0.21f, 0.020f, 0.022f), // top
        }, 16);

        public static Mesh ArtukluHelmet() => BuildLathe("SmoothArtukluHelmet", new[]
        {
            new Vector3(0.00f, 0.175f, 0.175f), // rolled rim
            new Vector3(0.03f, 0.168f, 0.172f), // band
            new Vector3(0.11f, 0.155f, 0.160f), // dome base
            new Vector3(0.20f, 0.120f, 0.124f), // ogive curve
            new Vector3(0.29f, 0.065f, 0.068f), // tapering spire
            new Vector3(0.38f, 0.022f, 0.022f), // tip
            new Vector3(0.42f, 0.008f, 0.008f), // finial
        }, 16);

        public static Mesh HoodDrape() => BuildLathe("SmoothHoodDrape", new[]
        {
            new Vector3(-0.12f, 0.20f, 0.18f), // resting on shoulders
            new Vector3(-0.02f, 0.165f, 0.16f),
            new Vector3( 0.09f, 0.162f, 0.172f),
            new Vector3( 0.18f, 0.145f, 0.162f),
            new Vector3( 0.24f, 0.095f, 0.115f),
            new Vector3( 0.27f, 0.03f, 0.045f),
        }, 14);

        public static Mesh CurvedBoot() => BuildLathe("SmoothCurvedBoot", new[]
        {
            new Vector3(-0.08f, 0.072f, 0.125f), // sole
            new Vector3(-0.02f, 0.075f, 0.118f), // instep
            new Vector3( 0.05f, 0.068f, 0.082f), // ankle
            new Vector3( 0.12f, 0.076f, 0.082f), // calf cuff
        }, 12);

        /// <summary>Subdivided curved double-layered cloth cape mesh (zero z-fighting, outward normals on both sides).</summary>
        public static Mesh BuildDynamicCape(float topWidth, float bottomWidth, float length, int rows = 7, int cols = 5)
        {
            string key = $"DynamicCapeV2_{Mathf.RoundToInt(topWidth * 100)}_{Mathf.RoundToInt(length * 100)}";
            return GetOrCreate(key, () =>
            {
                int gridCount = (rows + 1) * (cols + 1);
                var verts = new Vector3[gridCount * 2];
                var uvs = new Vector2[gridCount * 2];
                var tris = new List<int>();
                const float halfThick = 0.008f;

                for (int r = 0; r <= rows; r++)
                {
                    float v = (float)r / rows;
                    float w = Mathf.Lerp(topWidth, bottomWidth, v);
                    float y = -v * length;
                    float drapeZ = -0.02f - Mathf.Sin(v * Mathf.PI * 0.65f) * 0.08f;

                    for (int c = 0; c <= cols; c++)
                    {
                        float u = (float)c / cols;
                        float x = (u - 0.5f) * w;
                        float curveZ = -Mathf.Abs(u - 0.5f) * 0.08f * (0.4f + v);
                        int idx = r * (cols + 1) + c;
                        // Front face (facing +Z, character's back)
                        verts[idx] = new Vector3(x, y, drapeZ + curveZ + halfThick);
                        uvs[idx] = new Vector2(u, 1f - v);
                        // Back face (facing -Z, camera side!)
                        verts[gridCount + idx] = new Vector3(x, y, drapeZ + curveZ - halfThick);
                        uvs[gridCount + idx] = new Vector2(u, 1f - v);
                    }
                }

                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int a = r * (cols + 1) + c;
                        int b = a + cols + 1;
                        int d = a + 1;
                        int e = b + 1;
                        // Outer/camera-facing side
                        tris.Add(gridCount + a); tris.Add(gridCount + d); tris.Add(gridCount + b);
                        tris.Add(gridCount + d); tris.Add(gridCount + e); tris.Add(gridCount + b);
                        // Inner side
                        tris.Add(a); tris.Add(b); tris.Add(d);
                        tris.Add(d); tris.Add(b); tris.Add(e);
                    }
                }

                var mesh = new Mesh();
                mesh.name = key;
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.triangles = tris.ToArray();
                return mesh;
            });
        }

        // ==================== V3 parts: open shells, lamellar armour, shoes ====================

        /// <summary>One horizontal ring of a cloth shell. open = half angle (degrees) left open at the front (+Z).</summary>
        public struct Ring
        {
            public float y, rx, rz, z, open;
            public Ring(float y, float rx, float rz, float z = 0f, float open = 0f) { this.y = y; this.rx = rx; this.rz = rz; this.z = z; this.open = open; }
        }

        /// <summary>Two-sided cloth shell (hoods, mail, skirts) with an optional opening at the front.</summary>
        public static Mesh Shell(string key, Ring[] rings, float thickness = 0.012f, int segs = 26)
        {
            return GetOrCreate(key, () =>
            {
                int n = rings.Length, w = segs + 1;
                var v = new Vector3[n * w * 2];
                var uv = new Vector2[v.Length];
                var t = new List<int>();
                for (int side = 0; side < 2; side++)
                    for (int r = 0; r < n; r++)
                        for (int k = 0; k <= segs; k++)
                        {
                            float a = Mathf.Lerp(90f + rings[r].open, 450f - rings[r].open, (float)k / segs) * Mathf.Deg2Rad;
                            float th = side == 0 ? 0f : thickness;
                            int id = side * n * w + r * w + k;
                            v[id] = new Vector3(Mathf.Cos(a) * Mathf.Max(0.001f, rings[r].rx - th), rings[r].y, Mathf.Sin(a) * Mathf.Max(0.001f, rings[r].rz - th) + rings[r].z);
                            uv[id] = new Vector2((float)k / segs, (float)r / (n - 1));
                        }
                int off = n * w;
                for (int r = 0; r < n - 1; r++)
                    for (int k = 0; k < segs; k++)
                    {
                        int a = r * w + k, b = a + w;
                        t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                        t.AddRange(new[] { off + a, off + a + 1, off + b, off + a + 1, off + b + 1, off + b });
                    }
                // Rims so the cloth edge never looks paper thin
                for (int r = 0; r < n - 1; r++)
                {
                    int l = r * w, e = r * w + segs;
                    t.AddRange(new[] { l, off + l, l + w, l + w, off + l, off + l + w });
                    t.AddRange(new[] { e, e + w, off + e, off + e, e + w, off + e + w });
                }
                for (int k = 0; k < segs; k++)
                    t.AddRange(new[] { k, k + 1, off + k, k + 1, off + k + 1, off + k });
                return new Mesh { vertices = v, uv = uv, triangles = t.ToArray() };
            });
        }

        /// <summary>Rows of overlapping armour plates wrapped round an elliptical body, combined in one mesh.</summary>
        public static Mesh Lamellar(string key, Vector3[] rows, int perRow, float plateHeight)
        {
            return GetOrCreate(key, () =>
            {
                var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                var list = new List<CombineInstance>();
                for (int r = 0; r < rows.Length; r++)
                    for (int k = 0; k < perRow; k++)
                    {
                        float a = (k + (r % 2) * 0.5f) / perRow * Mathf.PI * 2f;
                        var pos = new Vector3(Mathf.Cos(a) * rows[r].y, rows[r].x, Mathf.Sin(a) * rows[r].z);
                        var normal = new Vector3(Mathf.Cos(a) / rows[r].y, 0f, Mathf.Sin(a) / rows[r].z).normalized;
                        float width = Mathf.PI * (rows[r].y + rows[r].z) / perRow * 0.94f;
                        list.Add(new CombineInstance
                        {
                            mesh = cube,
                            transform = Matrix4x4.TRS(pos, Quaternion.LookRotation(normal) * Quaternion.Euler(7f, 0f, 0f), new Vector3(width, plateHeight, 0.016f))
                        });
                    }
                var m = new Mesh();
                m.CombineMeshes(list.ToArray(), true, true);
                return m;
            });
        }

        /// <summary>Shoe lying along Y; rotate 90 degrees about X so the toe points forward.</summary>
        public static Mesh Shoe() => BuildLathe("ShoeV4", new[]
        {
            new Vector3(-0.080f, 0.003f, 0.003f), new Vector3(-0.077f, 0.020f, 0.019f), new Vector3(-0.066f, 0.038f, 0.034f), new Vector3(-0.02f, 0.045f, 0.046f),
            new Vector3(0.04f, 0.046f, 0.043f), new Vector3(0.10f, 0.050f, 0.032f), new Vector3(0.150f, 0.044f, 0.025f),
            new Vector3(0.185f, 0.026f, 0.017f), new Vector3(0.198f, 0.006f, 0.006f),
        }, 14);

        public static GameObject CreateMeshPart(string name, Mesh mesh, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            return go;
        }
    }
}
