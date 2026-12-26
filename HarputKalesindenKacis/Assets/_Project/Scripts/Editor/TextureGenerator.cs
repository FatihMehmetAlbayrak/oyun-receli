#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HarputEscape.EditorTools
{
    public static class TextureGenerator
    {
        private const string TexFolder = "Assets/_Project/Textures";
        private const string MatFolder = "Assets/_Project/Materials";

        public static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(TexFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "Textures");
            if (!AssetDatabase.IsValidFolder(MatFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "Materials");
        }

        private static Texture2D SaveTex(string name, Texture2D tex, bool isNormal)
        {
            string path = $"{TexFolder}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Bilinear;
                imp.maxTextureSize = 512;
                imp.textureCompression = TextureImporterCompression.Compressed;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D GenerateNormalFromHeight(float[,] h, int size, float strength)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGB24, true);
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (h[xp, y] - h[xm, y]) * strength;
                    float dy = (h[x, yp] - h[x, ym]) * strength;
                    var n = new Vector3(-dx, -dy, 1f).normalized;
                    tex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static float Hash(int x, int y, int seed)
        {
            int n = x * 374761393 + y * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7FFFFFFF) / 2147483647f;
        }

        private static float Noise(float fx, float fy, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);

            int px0 = ((x0 % period) + period) % period;
            int py0 = ((y0 % period) + period) % period;
            int px1 = (px0 + 1) % period;
            int py1 = (py0 + 1) % period;

            float a = Hash(px0, py0, seed);
            float b = Hash(px1, py0, seed);
            float c = Hash(px0, py1, seed);
            float d = Hash(px1, py1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        private static float SmoothRange(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Fbm(float u, float v, int baseFreq, int seed)
        {
            float sum = 0f, amp = 0.5f;
            int freq = baseFreq;
            for (int i = 0; i < 4; i++)
            {
                sum += Noise(u * freq, v * freq, freq, seed + i * 31) * amp;
                freq *= 2;
                amp *= 0.5f;
            }
            return sum;
        }

        public static void BuildStoneSet(string name, Color baseCol, Color mortarCol, int rows, int cols, float smoothness, float normalStrength, int seed, float tiling = 1f)
        {
            int size = 512;
            var alb = new Texture2D(size, size, TextureFormat.RGB24, true);
            var h = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                int row = Mathf.FloorToInt(v * rows);
                float rv = (v * rows) - row;
                float xOff = (row % 2) * 0.5f;

                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float cu = u * cols + xOff;
                    int col = Mathf.FloorToInt(cu) % cols;
                    float ru = cu - Mathf.Floor(cu);

                    float wobble = (Fbm(u, v, 8, seed) - 0.5f) * 0.018f;
                    float edgeV = Mathf.Min(rv + wobble, 1f - rv + wobble);
                    float edgeU = Mathf.Min(ru + wobble * 0.7f, 1f - ru + wobble * 0.7f);
                    float edge = Mathf.Min(edgeU * 1.25f, edgeV);

                    float mortarMask = SmoothRange(0.045f, 0.085f, edge);
                    float bevel = SmoothRange(0.085f, 0.16f, edge);
                    float grain = Fbm(u, v, 16, seed + 17);
                    float blockVar = (Hash(col, row, seed + 91) - 0.5f) * 0.28f;

                    Color stoneCol = baseCol * (0.80f + grain * 0.30f + blockVar) * (0.86f + 0.14f * bevel);
                    Color finalCol = Color.Lerp(mortarCol * (0.82f + grain * 0.18f), stoneCol, mortarMask);
                    alb.SetPixel(x, y, finalCol);
                    h[x, y] = mortarMask * (0.65f + 0.20f * bevel) + grain * 0.15f;
                }
            }
            alb.Apply();
            var albTex = SaveTex($"{name}_Albedo", alb, false);
            var nrmTex = SaveTex($"{name}_Normal", GenerateNormalFromHeight(h, size, normalStrength), true);
            ApplyToMaterial(name, albTex, nrmTex, Color.white, smoothness, 1.0f, new Vector2(tiling, tiling));
        }

        public static void BuildWoodSet(string name, Color baseCol, Color darkCol, float smoothness, int seed)
        {
            int size = 512;
            var alb = new Texture2D(size, size, TextureFormat.RGB24, true);
            var h = new float[size, size];
            int planks = 6;

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                int plank = Mathf.FloorToInt(v * planks);
                float rv = v * planks - plank;
                float seam = SmoothRange(0.01f, 0.045f, Mathf.Min(rv, 1f - rv));
                float pVar = (Hash(plank, 3, seed) - 0.5f) * 0.16f;

                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float ring = Mathf.Sin((rv * 18f + Fbm(u, v, 6, seed + plank) * 5.2f)) * 0.5f + 0.5f;
                    float streak = Fbm(u * 2f, v * 0.4f, 8, seed + 13);
                    float grain = Mathf.Lerp(ring, streak, 0.45f);
                    Color c = Color.Lerp(darkCol, baseCol, grain * (0.88f + pVar));
                    c = Color.Lerp(darkCol * 0.55f, c, seam);
                    alb.SetPixel(x, y, c);
                    h[x, y] = seam * 0.8f + grain * 0.2f;
                }
            }
            alb.Apply();
            var albTex = SaveTex($"{name}_Albedo", alb, false);
            var nrmTex = SaveTex($"{name}_Normal", GenerateNormalFromHeight(h, size, 3.0f), true);
            ApplyToMaterial(name, albTex, nrmTex, Color.white, smoothness, 0.9f, Vector2.one);
        }

        public static void BuildIronSet(string name, Color baseCol, Color rustCol, int seed)
        {
            int size = 256;
            var alb = new Texture2D(size, size, TextureFormat.RGB24, true);
            var h = new float[size, size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float n = Fbm(u, v, 10, seed);
                    float rust = SmoothRange(0.58f, 0.82f, n);
                    Color c = Color.Lerp(baseCol * (0.85f + n * 0.3f), rustCol, rust * 0.7f);
                    alb.SetPixel(x, y, c);
                    h[x, y] = n;
                }
            }
            alb.Apply();
            var albTex = SaveTex($"{name}_Albedo", alb, false);
            var nrmTex = SaveTex($"{name}_Normal", GenerateNormalFromHeight(h, size, 2.2f), true);
            var mat = ApplyToMaterial(name, albTex, nrmTex, Color.white, 0.52f, 0.8f, Vector2.one);
            if (mat != null) mat.SetFloat("_Metallic", 0.78f);
        }

        public static void BuildWaterSet(string name)
        {
            int size = 256;
            var alb = new Texture2D(size, size, TextureFormat.RGB24, true);
            var h = new float[size, size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float w1 = Mathf.Sin((u * 6f + Fbm(u, v, 4, 7) * 2.5f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float w2 = Mathf.Cos((v * 5f - Fbm(u, v, 6, 19) * 2.2f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float ripple = (w1 + w2) * 0.5f;
                    Color c = Color.Lerp(new Color(0.06f, 0.20f, 0.30f), new Color(0.18f, 0.44f, 0.56f), ripple);
                    alb.SetPixel(x, y, c);
                    h[x, y] = ripple;
                }
            }
            alb.Apply();
            var albTex = SaveTex($"{name}_Albedo", alb, false);
            var nrmTex = SaveTex($"{name}_Normal", GenerateNormalFromHeight(h, size, 2.6f), true);
            var mat = ApplyToMaterial(name, albTex, nrmTex, Color.white, 0.90f, 0.9f, new Vector2(2f, 2f));
            if (mat != null)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.02f, 0.08f, 0.13f));
            }
        }

        public static void BuildClothSet(string name, Color c1, Color c2, int seed)
        {
            int size = 256;
            var alb = new Texture2D(size, size, TextureFormat.RGB24, true);
            var h = new float[size, size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float weave = ((Mathf.Sin(u * 64f * Mathf.PI) * Mathf.Sin(v * 64f * Mathf.PI)) * 0.5f + 0.5f);
                    float n = Fbm(u, v, 8, seed);
                    Color c = Color.Lerp(c1, c2, Mathf.Clamp01(n * 0.7f + weave * 0.3f));
                    alb.SetPixel(x, y, c);
                    h[x, y] = weave * 0.4f + n * 0.6f;
                }
            }
            alb.Apply();
            var albTex = SaveTex($"{name}_Albedo", alb, false);
            var nrmTex = SaveTex($"{name}_Normal", GenerateNormalFromHeight(h, size, 1.5f), true);
            ApplyToMaterial(name, albTex, nrmTex, Color.white, 0.14f, 0.6f, Vector2.one);
        }

        public static Material ApplyToMaterial(string matName, Texture2D albedo, Texture2D normal, Color tint, float smoothness, float bumpScale, Vector2 tiling)
        {
            string path = $"{MatFolder}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void GenerateAllProjectMaterials()
        {
            EnsureFolders();
            BuildStoneSet("SutKalesiLimestone", new Color(0.86f, 0.80f, 0.69f), new Color(0.36f, 0.33f, 0.28f), 6, 4, 0.22f, 6.0f, 11, 1.0f);
            BuildStoneSet("DungeonWall", new Color(0.48f, 0.51f, 0.58f), new Color(0.14f, 0.15f, 0.20f), 7, 4, 0.24f, 6.5f, 23, 1.0f);
            BuildStoneSet("DungeonFloor", new Color(0.38f, 0.40f, 0.47f), new Color(0.12f, 0.13f, 0.18f), 8, 8, 0.26f, 5.8f, 37, 1.0f);
            BuildStoneSet("CourtyardFloor", new Color(0.54f, 0.48f, 0.40f), new Color(0.18f, 0.15f, 0.12f), 8, 6, 0.20f, 5.5f, 49, 1.0f);
            BuildStoneSet("EgriMinareBrick", new Color(0.68f, 0.34f, 0.21f), new Color(0.28f, 0.18f, 0.14f), 14, 7, 0.18f, 5.0f, 61, 1.0f);
            BuildWoodSet("CrateWood", new Color(0.52f, 0.35f, 0.19f), new Color(0.24f, 0.15f, 0.08f), 0.24f, 71);
            BuildWoodSet("DoorWood", new Color(0.38f, 0.23f, 0.12f), new Color(0.16f, 0.09f, 0.05f), 0.26f, 83);
            BuildWoodSet("WoodDark", new Color(0.26f, 0.16f, 0.09f), new Color(0.12f, 0.07f, 0.04f), 0.22f, 97);
            BuildIronSet("RustedIron", new Color(0.22f, 0.23f, 0.26f), new Color(0.45f, 0.23f, 0.13f), 107);
            BuildWaterSet("CisternWater");
            BuildClothSet("HayCloth", new Color(0.68f, 0.56f, 0.32f), new Color(0.48f, 0.38f, 0.20f), 113);
            BuildClothSet("PlayerCloak", new Color(0.14f, 0.26f, 0.48f), new Color(0.08f, 0.15f, 0.30f), 127);
            BuildClothSet("BannerRed", new Color(0.64f, 0.16f, 0.14f), new Color(0.42f, 0.09f, 0.08f), 139);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
#endif
