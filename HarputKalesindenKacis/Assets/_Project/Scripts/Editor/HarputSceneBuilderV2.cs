#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HarputEscape.EditorTools
{
    public static class HarputSceneBuilderV2
    {
        private static Shader _lit;
        private static Shader _unlit;
        private static readonly Dictionary<string, Mesh> MeshCache = new Dictionary<string, Mesh>();

        [MenuItem("Harput/Rebuild All Scenes V2")]
        public static void RebuildFromMenu()
        {
            BuildAll();
            Debug.Log("[HarputSceneBuilderV2] All scenes, meshes, shaders, and materials rebuilt!");
        }

        private static void EnsureFolder(string parent, string folder)
        {
            string full = $"{parent}/{folder}";
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, folder);
        }

        private static void EnsureAlwaysIncludedShaders()
        {
            EnsureFolder("Assets/_Project", "Resources");
            EnsureFolder("Assets/_Project/Resources", "Materials");

            var unlitMatPath = "Assets/_Project/Resources/Materials/UnlitBase.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(unlitMatPath) == null && _unlit != null)
            {
                var m = new Material(_unlit);
                m.SetColor("_BaseColor", Color.white);
                AssetDatabase.CreateAsset(m, unlitMatPath);
            }

            var gs = GraphicsSettings.GetGraphicsSettings();
            if (gs != null)
            {
                var so = new SerializedObject(gs);
                var prop = so.FindProperty("m_AlwaysIncludedShaders");
                if (prop != null && prop.isArray)
                {
                    AddShaderIfMissing(prop, _unlit);
                    AddShaderIfMissing(prop, _lit);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(gs);
                }
            }
        }

        private static void AddShaderIfMissing(SerializedProperty prop, Shader shader)
        {
            if (shader == null) return;
            for (int i = 0; i < prop.arraySize; i++)
            {
                if (prop.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    return;
            }
            int idx = prop.arraySize;
            prop.InsertArrayElementAtIndex(idx);
            prop.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
        }

        private static Mesh GetWorldScaledCubeMesh(Vector3 scale, float metersPerTile = 2.6f)
        {
            EnsureFolder("Assets/_Project", "Meshes");
            string key = $"{scale.x:0.#}_{scale.y:0.#}_{scale.z:0.#}_{metersPerTile:0.#}".Replace('.', '_').Replace('-', 'n');
            if (MeshCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            string path = $"Assets/_Project/Meshes/TileBox_{key}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                MeshCache[key] = existing;
                return existing;
            }

            float sx = Mathf.Max(0.1f, Mathf.Abs(scale.x)) / metersPerTile;
            float sy = Mathf.Max(0.1f, Mathf.Abs(scale.y)) / metersPerTile;
            float sz = Mathf.Max(0.1f, Mathf.Abs(scale.z)) / metersPerTile;

            var mesh = new Mesh { name = $"TileBox_{key}" };
            Vector3[] v =
            {
                // Front (+Z)
                new Vector3(-0.5f,-0.5f, 0.5f), new Vector3( 0.5f,-0.5f, 0.5f), new Vector3( 0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f),
                // Back (-Z)
                new Vector3( 0.5f,-0.5f,-0.5f), new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(-0.5f, 0.5f,-0.5f), new Vector3( 0.5f, 0.5f,-0.5f),
                // Left (-X)
                new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(-0.5f,-0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f,-0.5f),
                // Right (+X)
                new Vector3( 0.5f,-0.5f, 0.5f), new Vector3( 0.5f,-0.5f,-0.5f), new Vector3( 0.5f, 0.5f,-0.5f), new Vector3( 0.5f, 0.5f, 0.5f),
                // Top (+Y)
                new Vector3(-0.5f, 0.5f, 0.5f), new Vector3( 0.5f, 0.5f, 0.5f), new Vector3( 0.5f, 0.5f,-0.5f), new Vector3(-0.5f, 0.5f,-0.5f),
                // Bottom (-Y)
                new Vector3(-0.5f,-0.5f,-0.5f), new Vector3( 0.5f,-0.5f,-0.5f), new Vector3( 0.5f,-0.5f, 0.5f), new Vector3(-0.5f,-0.5f, 0.5f),
            };
            Vector2[] uv =
            {
                new Vector2(0,0), new Vector2(sx,0), new Vector2(sx,sy), new Vector2(0,sy),
                new Vector2(0,0), new Vector2(sx,0), new Vector2(sx,sy), new Vector2(0,sy),
                new Vector2(0,0), new Vector2(sz,0), new Vector2(sz,sy), new Vector2(0,sy),
                new Vector2(0,0), new Vector2(sz,0), new Vector2(sz,sy), new Vector2(0,sy),
                new Vector2(0,0), new Vector2(sx,0), new Vector2(sx,sz), new Vector2(0,sz),
                new Vector2(0,0), new Vector2(sx,0), new Vector2(sx,sz), new Vector2(0,sz),
            };
            int[] tris =
            {
                0,1,2, 0,2,3,
                4,5,6, 4,6,7,
                8,9,10, 8,10,11,
                12,13,14, 12,14,15,
                16,17,18, 16,18,19,
                20,21,22, 20,22,23
            };

            mesh.vertices = v;
            mesh.uv = uv;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, path);
            MeshCache[key] = mesh;
            return mesh;
        }

        private static Material Mat(string name, Color color, Color? emission = null, float smoothness = 0.25f, float metallic = 0f)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(_lit);
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
                if (emission.HasValue)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission.Value);
                }
                AssetDatabase.CreateAsset(m, path);
            }
            return m;
        }

        private static GameObject Box(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, Vector3 euler = default, float tileMeters = 2.6f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            if (tileMeters > 0f && (scale.x > 1.3f || scale.y > 1.3f || scale.z > 1.3f))
                go.GetComponent<MeshFilter>().sharedMesh = GetWorldScaledCubeMesh(scale, tileMeters);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject StoneWall(string name, Vector3 pos, Vector3 scale, Material wallMat, Material trimMat, Transform parent, bool addPilasters = true)
        {
            var wall = Box(name, pos, scale, wallMat, parent);
            float bottomY = pos.y - scale.y * 0.5f;
            float topY = pos.y + scale.y * 0.5f;

            // Stone base plinth (kaide) & top coping (silme)
            var plinth = Box($"{name}_Plinth", new Vector3(pos.x, bottomY + 0.22f, pos.z),
                new Vector3(scale.x + 0.26f, 0.44f, scale.z + 0.26f), trimMat, parent);
            Object.DestroyImmediate(plinth.GetComponent<Collider>());

            var coping = Box($"{name}_Coping", new Vector3(pos.x, topY - 0.12f, pos.z),
                new Vector3(scale.x + 0.22f, 0.26f, scale.z + 0.22f), trimMat, parent);
            Object.DestroyImmediate(coping.GetComponent<Collider>());

            if (addPilasters)
            {
                bool alongX = scale.x >= scale.z;
                float len = alongX ? scale.x : scale.z;
                int count = Mathf.FloorToInt(len / 7.0f);
                for (int i = 1; i <= count; i++)
                {
                    float u = -0.5f + (float)i / (count + 1);
                    Vector3 pPos = pos + (alongX ? new Vector3(u * scale.x, 0f, 0f) : new Vector3(0f, 0f, u * scale.z));
                    Vector3 pScale = alongX
                        ? new Vector3(0.75f, scale.y + 0.10f, scale.z + 0.34f)
                        : new Vector3(scale.x + 0.34f, scale.y + 0.10f, 0.75f);
                    var pil = Box($"{name}_Pilaster_{i}", pPos, pScale, trimMat, parent);
                    Object.DestroyImmediate(pil.GetComponent<Collider>());
                }
            }

            return wall;
        }

        private static GameObject Cyl(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, Vector3 euler = default, bool noCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            if (noCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Moves every torch of the open scene onto the nearest wall with a proper bracket sconce, so none of them floats.</summary>
        private static void MountTorches()
        {
            Physics.SyncTransforms();
            var iron = Mat("RustedIron", new Color(0.24f, 0.24f, 0.26f));
            var bronze = Mat("Bronze", new Color(0.78f, 0.58f, 0.24f), null, 0.68f, 0.78f);
            foreach (var torch in Object.FindObjectsByType<TorchFlicker>(FindObjectsInactive.Include))
            {
                Transform t = torch.transform;
                Vector3 pos = t.position;
                RaycastHit best = default;
                float bestDist = 99f;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 dir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                    foreach (var hit in Physics.RaycastAll(pos - dir * 1.2f, dir, 8f))
                    {
                        string n = hit.collider.name;
                        if (!(n.Contains("Wall") || n.Contains("Tower") || n.Contains("Pillar") || n.Contains("Gate") || n.Contains("Keep") || n.Contains("Parapet"))) continue;
                        if (n.Contains("Era") || n.Contains("Barrier") || Vector3.Dot(hit.normal, -dir) < 0.95f) continue;
                        float d = Mathf.Abs(hit.distance - 1.2f);
                        if (hit.distance > 0.01f && d < bestDist) { bestDist = d; best = hit; }
                    }
                }
                if (bestDist > 6f)
                {
                    // Place on a grounded stone/iron brazier pillar instead of floating in air
                    var stone = Mat("SutKalesiLimestone", new Color(0.80f, 0.76f, 0.68f));
                    t.SetPositionAndRotation(new Vector3(pos.x, 1.55f, pos.z), Quaternion.identity);
                    Box("BrazierBase", new Vector3(pos.x, 0.14f, pos.z), new Vector3(0.56f, 0.28f, 0.56f), stone, t);
                    Cyl("BrazierPost", new Vector3(pos.x, 0.84f, pos.z), new Vector3(0.18f, 0.58f, 0.18f), iron, t, default, true);
                    foreach (var c in t.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                    Debug.LogWarning($"TORCH {t.gameObject.scene.name} {pos} duvar yok -> yer mesalesine cevrildi");
                    continue;
                }

                Vector3 normal = best.normal;
                Bounds wb = best.collider.bounds;
                float clampedY = Mathf.Clamp(best.point.y, wb.min.y + 0.75f, Mathf.Max(wb.min.y + 0.80f, wb.max.y - 0.55f));
                Vector3 wall = new Vector3(best.point.x, clampedY, best.point.z);
                Quaternion wallRot = Quaternion.LookRotation(normal);

                // Rebuild torch in clean wall-mounted sconce coordinates (zero gap between wall, plate, arm, cup, and handle)
                var stick = t.Find("Stick");
                var bracket = t.Find("Bracket");
                var flame = t.Find("Flame");
                var fireFx = t.Find("FireFX");

                t.SetPositionAndRotation(wall, wallRot);
                if (stick != null)
                {
                    stick.localPosition = new Vector3(0f, 0.16f, 0.43f);
                    stick.localRotation = Quaternion.Euler(22f, 0f, 0f);
                }
                if (bracket != null)
                {
                    bracket.localPosition = new Vector3(0f, -0.02f, 0.36f);
                    bracket.localRotation = Quaternion.Euler(22f, 0f, 0f);
                    bracket.localScale = new Vector3(0.22f, 0.14f, 0.22f);
                }
                if (flame != null)
                {
                    flame.localPosition = new Vector3(0f, 0.56f, 0.59f);
                    flame.localRotation = Quaternion.identity;
                }
                if (fireFx != null)
                {
                    fireFx.localPosition = new Vector3(0f, 0.56f, 0.59f);
                    fireFx.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                }

                // Wall plate embedded slightly (-0.01..+0.07) + horizontal arm + angled iron brace + bronze collar
                var plate = Box("TorchPlate", Vector3.zero, new Vector3(0.26f, 0.58f, 0.09f), iron, t, default, 0f);
                plate.transform.localPosition = new Vector3(0f, -0.10f, 0.03f);
                plate.transform.localRotation = Quaternion.identity;

                var arm = Box("TorchArm", Vector3.zero, new Vector3(0.08f, 0.08f, 0.38f), iron, t, default, 0f);
                arm.transform.localPosition = new Vector3(0f, -0.02f, 0.20f);
                arm.transform.localRotation = Quaternion.identity;

                var strut = Box("TorchStrut", Vector3.zero, new Vector3(0.06f, 0.06f, 0.36f), iron, t, default, 0f);
                strut.transform.localPosition = new Vector3(0f, -0.18f, 0.18f);
                strut.transform.localRotation = Quaternion.Euler(-38f, 0f, 0f);

                var rivetTop = Box("TorchRivetTop", Vector3.zero, new Vector3(0.14f, 0.06f, 0.11f), bronze, t, default, 0f);
                rivetTop.transform.localPosition = new Vector3(0f, 0.12f, 0.04f);
                rivetTop.transform.localRotation = Quaternion.identity;

                foreach (var c in t.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            }
        }

        private static void MakeTorch(Vector3 pos, Transform parent, bool addLight = true)
        {
            var root = new GameObject("Torch");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            var wood = Mat("WoodDark", new Color(0.26f, 0.16f, 0.09f));
            var iron = Mat("RustedIron", new Color(0.24f, 0.24f, 0.26f));
            var flameMat = Mat("FlameGlow", new Color(1f, 0.65f, 0.14f), new Color(2.6f, 1.15f, 0.16f), 0.1f);

            Cyl("Bracket", pos + new Vector3(0f, -0.22f, 0f), new Vector3(0.20f, 0.08f, 0.20f), iron, root.transform, default, true);
            Cyl("Stick", pos, new Vector3(0.11f, 0.42f, 0.11f), wood, root.transform, default, true);
            var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Flame";
            flame.transform.SetParent(root.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            flame.transform.localScale = new Vector3(0.24f, 0.36f, 0.24f);
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.GetComponent<Renderer>().sharedMaterial = flameMat;

            var fxGo = new GameObject("FireFX");
            fxGo.transform.SetParent(root.transform, false);
            fxGo.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            var ps = fxGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.65f;
            main.startSpeed = 1.1f;
            main.startSize = 0.14f;
            main.startColor = new Color(1f, 0.58f, 0.14f, 0.85f);
            main.maxParticles = 14;
            var em = ps.emission;
            em.rateOverTime = 9f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 18f;
            sh.radius = 0.08f;
            var psr = fxGo.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                var pMat = Mat("FireParticleURP", new Color(1f, 0.62f, 0.16f), new Color(2.2f, 1.0f, 0.18f), 0f);
                psr.sharedMaterial = pMat;
            }
            fxGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var fl = root.AddComponent<TorchFlicker>();
            fl.flameTransform = flame.transform;
            if (addLight)
            {
                var pl = root.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.color = new Color(1f, 0.68f, 0.28f);
                pl.intensity = 6.2f;
                pl.range = 9.5f;
                pl.shadows = LightShadows.None;
                fl.targetLight = pl;
                fl.baseIntensity = 6.2f;
            }
        }

        private static void MakeArch(Vector3 pos, float width, float height, Material stoneMat, Transform parent, bool rotateY90 = false)
        {
            var root = new GameObject("StoneArch");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            if (rotateY90) root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            float hw = width * 0.5f;
            Box("Pillar_L", root.transform.position + root.transform.right * (-hw), new Vector3(1.1f, height, 1.1f), stoneMat, root.transform, root.transform.eulerAngles);
            Box("Pillar_R", root.transform.position + root.transform.right * hw, new Vector3(1.1f, height, 1.1f), stoneMat, root.transform, root.transform.eulerAngles);
            Box("Lintel", root.transform.position + Vector3.up * (height * 0.5f + 0.45f), new Vector3(width + 1.4f, 0.9f, 1.25f), stoneMat, root.transform, root.transform.eulerAngles);
        }

        private static void MakeIronBars(Vector3 pos, float width, float height, Transform parent, string name = "IronBars")
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var iron = Mat("RustedIron", new Color(0.24f, 0.24f, 0.26f));

            int count = Mathf.Max(3, Mathf.RoundToInt(width / 0.55f));
            for (int i = 0; i <= count; i++)
            {
                float x = Mathf.Lerp(-width * 0.5f, width * 0.5f, (float)i / count);
                Cyl($"Bar_{i}", pos + new Vector3(x, height * 0.5f, 0f), new Vector3(0.09f, height * 0.5f, 0.09f), iron, root.transform);
            }
            Box("Cross_Top", pos + new Vector3(0f, height - 0.35f, 0f), new Vector3(width + 0.2f, 0.14f, 0.14f), iron, root.transform);
            Box("Cross_Bot", pos + new Vector3(0f, 0.35f, 0f), new Vector3(width + 0.2f, 0.14f, 0.14f), iron, root.transform);
        }

        private static void MakeCrenellations(Vector3 start, Vector3 end, float y, int merlons, Material mat, Transform parent)
        {
            for (int i = 0; i <= merlons; i++)
            {
                float u = (float)i / Mathf.Max(1, merlons);
                Vector3 p = Vector3.Lerp(start, end, u);
                p.y = y;
                Box($"Merlon_{i}", p, new Vector3(1.1f, 0.95f, 1.1f), mat, parent);
            }
        }

        private static void MakeBarrelCluster(Vector3 pos, Transform parent, bool hideable = false, string label = "Fıçılara Saklan")
        {
            var root = new GameObject(hideable ? "HideSpot_Barrels" : "Barrels");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var wood = Mat("CrateWood", new Color(0.50f, 0.34f, 0.18f));
            var iron = Mat("RustedIron", new Color(0.24f, 0.24f, 0.26f));
            var hay = Mat("HayCloth", new Color(0.66f, 0.55f, 0.32f));

            Cyl("Barrel_1", pos + new Vector3(-0.35f, 0.6f, 0f), new Vector3(0.85f, 0.6f, 0.85f), wood, root.transform);
            Cyl("Band_1", pos + new Vector3(-0.35f, 0.95f, 0f), new Vector3(0.88f, 0.05f, 0.88f), iron, root.transform, default, true);
            Cyl("Barrel_2", pos + new Vector3(0.45f, 0.55f, 0.2f), new Vector3(0.78f, 0.55f, 0.78f), wood, root.transform);
            Box("HaySack", pos + new Vector3(0.05f, 0.38f, -0.58f), new Vector3(0.95f, 0.76f, 0.68f), hay, root.transform, new Vector3(0f, 14f, 0f));

            if (hideable)
            {
                var hs = root.AddComponent<HideSpot>();
                hs.label = label;
                hs.interactRadius = 2.25f;
                var hint = Cyl("HideRing", pos + new Vector3(0f, 0.05f, 0f), new Vector3(2.2f, 0.02f, 2.2f),
                    Mat("HideRingMat", new Color(0.25f, 0.65f, 0.45f), new Color(0.08f, 0.30f, 0.20f)), root.transform, default, true);
                hint.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void MakeBanner(Vector3 pos, Transform parent, float yaw = 0f, bool wallMounted = false)
        {
            var root = new GameObject("ArtukluBanner");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var wood = Mat("WoodDark", new Color(0.26f, 0.16f, 0.09f));
            var red = Mat("BannerRed", new Color(0.64f, 0.16f, 0.14f));
            var gold = Mat("Bronze", new Color(0.78f, 0.58f, 0.24f), null, 0.65f, 0.75f);
            var iron = Mat("RustedIron", new Color(0.24f, 0.24f, 0.26f));

            if (wallMounted)
            {
                // Horizontal wall-mounted banner bracket anchored directly into masonry
                var arm = Box("WallBracket", Vector3.zero, new Vector3(0.12f, 0.12f, 0.75f), iron, root.transform, default, 0f);
                arm.transform.localPosition = new Vector3(0f, 0.10f, 0.05f);
                arm.transform.localRotation = Quaternion.identity;
                var cross = Box("Crossbar", Vector3.zero, new Vector3(1.1f, 0.09f, 0.09f), gold, root.transform, default, 0f);
                cross.transform.localPosition = new Vector3(0f, 0.05f, 0.38f);
                cross.transform.localRotation = Quaternion.identity;
                var clothPivot = new GameObject("ClothPivot").transform;
                clothPivot.SetParent(root.transform, false);
                clothPivot.localPosition = new Vector3(0f, 0f, 0.38f);
                var cloth = Box("Cloth", Vector3.zero, new Vector3(0.95f, 1.95f, 0.05f), red, clothPivot);
                cloth.transform.localPosition = new Vector3(0f, -0.98f, 0f);
                Object.DestroyImmediate(cloth.GetComponent<Collider>());
                clothPivot.gameObject.AddComponent<FlagWave>();
                return;
            }

            var stone = Mat("SutKalesiLimestone", new Color(0.80f, 0.76f, 0.68f));
            Box("PoleBase", pos + Vector3.up * 0.14f, new Vector3(0.46f, 0.28f, 0.46f), stone, root.transform, new Vector3(0f, yaw, 0f));
            Cyl("Pole", pos + Vector3.up * 2.1f, new Vector3(0.10f, 2.1f, 0.10f), wood, root.transform, default, true);
            Box("Crossbar", pos + Vector3.up * 3.85f, new Vector3(1.1f, 0.09f, 0.09f), gold, root.transform, new Vector3(0f, yaw, 0f));
            var clothPivotGround = new GameObject("ClothPivot").transform;
            clothPivotGround.SetParent(root.transform, false);
            clothPivotGround.localPosition = new Vector3(0f, 3.80f, 0.08f);
            var clothGround = Box("Cloth", Vector3.zero, new Vector3(0.95f, 1.95f, 0.05f), red, clothPivotGround);
            clothGround.transform.localPosition = new Vector3(0f, -0.98f, 0f);
            Object.DestroyImmediate(clothGround.GetComponent<Collider>());
            clothPivotGround.gameObject.AddComponent<FlagWave>();
        }

        private static GameObject MakeEgriMinare(Vector3 pos, float scale, Transform parent, bool onlyInTodayEra = false)
        {
            var root = new GameObject("EgriMinare_Landmark");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var brick = Mat("EgriMinareBrick", new Color(0.68f, 0.35f, 0.23f));
            var limestone = Mat("SutKalesiLimestone", new Color(0.84f, 0.80f, 0.70f));
            var iron = Mat("RustedIron", new Color(0.24f, 0.24f, 0.26f));

            Box("Base", pos + Vector3.up * (1.8f * scale), new Vector3(2.8f * scale, 3.6f * scale, 2.8f * scale), limestone, root.transform);
            var shaftPivot = new GameObject("TiltedShaft").transform;
            shaftPivot.SetParent(root.transform, false);
            shaftPivot.localPosition = new Vector3(0f, 3.4f * scale, 0f);
            shaftPivot.localRotation = Quaternion.Euler(0f, 0f, -6.5f);

            var shaft = Cyl("Shaft", Vector3.zero, new Vector3(1.85f * scale, 6.2f * scale, 1.85f * scale), brick, shaftPivot, default, true);
            shaft.transform.localPosition = new Vector3(0f, 6.2f * scale, 0f);
            var band = Cyl("Serefe", Vector3.zero, new Vector3(2.65f * scale, 0.48f * scale, 2.65f * scale), limestone, shaftPivot, default, true);
            band.transform.localPosition = new Vector3(0f, 11.4f * scale, 0f);
            var upper = Cyl("UpperNeck", Vector3.zero, new Vector3(1.45f * scale, 1.35f * scale, 1.45f * scale), brick, shaftPivot, default, true);
            upper.transform.localPosition = new Vector3(0f, 13.0f * scale, 0f);
            var cone = Cyl("Kulah", Vector3.zero, new Vector3(0.9f * scale, 1.3f * scale, 0.9f * scale), iron, shaftPivot, default, true);
            cone.transform.localPosition = new Vector3(0f, 15.2f * scale, 0f);

            if (onlyInTodayEra)
            {
                var era = root.AddComponent<EraObject>();
                era.mode = EraMode.OnlyToday;
            }
            return root;
        }

        private static GameObject MakePlayer(Vector3 pos, bool sunlightMechanic)
        {
            var root = new GameObject("Player_Kacak");
            root.transform.position = pos;

            var cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.height = 1.8f;
            cc.radius = 0.40f;

            var tunic = Mat("PlayerTunic", new Color(0.28f, 0.27f, 0.30f));
            var cloak = Mat("PlayerCloak", new Color(0.14f, 0.26f, 0.48f));
            var skin = Mat("SkinTone", new Color(0.82f, 0.65f, 0.52f), null, 0.18f);
            var leather = Mat("WoodDark", new Color(0.26f, 0.16f, 0.09f));
            var iron = Mat("RustedIron", new Color(0.24f, 0.24f, 0.26f));
            HumanoidRigBuilder.BuildPlayer(root.transform, tunic, cloak, skin, leather, iron);

            var pc = root.AddComponent<PlayerController>();
            pc.followCamera = Camera.main != null ? Camera.main.transform : null;

            var se = root.AddComponent<ShadowExposure>();
            se.activeOnThisLevel = sunlightMechanic;
            return root;
        }

        private static void MakeGuard(string name, Vector3 pos, Vector3[] waypoints, float speed, float viewDist, bool lookout = false, float yaw = 0f, float hearing = 1f)
        {
            var root = new GameObject(name);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var armor = Mat("GuardArmor", new Color(0.42f, 0.22f, 0.20f), null, 0.42f, 0.45f);
            var cloth = Mat("BannerRed", new Color(0.64f, 0.16f, 0.14f));
            var bronze = Mat("Bronze", new Color(0.78f, 0.58f, 0.24f), null, 0.68f, 0.78f);
            var skin = Mat("SkinTone", new Color(0.82f, 0.65f, 0.52f));
            var wood = Mat("WoodDark", new Color(0.26f, 0.16f, 0.09f));
            var flame = Mat("FlameGlow", new Color(1f, 0.68f, 0.18f), new Color(2.4f, 1.1f, 0.16f));

            HumanoidRigBuilder.BuildGuard(root.transform, armor, cloth, bronze, skin, wood, flame, false);

            var ai = root.AddComponent<GuardAI>();
            ai.patrolPoints = waypoints;
            ai.patrolSpeed = speed;
            ai.viewDistance = viewDist;
            ai.stationaryLookout = lookout;
            ai.hearingMultiplier = hearing;
            if (hearing > 1f)
            {
                // Surlar & Kale Bahçesi: more attentive guards
                ai.viewAngle = 68f;
                ai.suspicionFillSpeed = 0.64f;
                ai.suspicionDrainSpeed = 0.36f;
                ai.chaseSpeed = 4.3f;
            }
        }

        private static void MakeBelekGaziSilhouette(Vector3 pos, float yaw, Transform parent)
        {
            var root = new GameObject("BelekGazi_Commander");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var armor = Mat("BelekArmor", new Color(0.22f, 0.16f, 0.15f), null, 0.55f, 0.65f);
            var kaftan = Mat("BannerRed", new Color(0.64f, 0.16f, 0.14f));
            var gold = Mat("Bronze", new Color(0.85f, 0.66f, 0.25f), null, 0.72f, 0.85f);
            var skin = Mat("SkinTone", new Color(0.80f, 0.62f, 0.48f));
            var wood = Mat("WoodDark", new Color(0.26f, 0.16f, 0.09f));
            var flame = Mat("FlameGlow", new Color(1f, 0.68f, 0.18f), new Color(2.4f, 1.1f, 0.16f));

            HumanoidRigBuilder.BuildGuard(root.transform, armor, kaftan, gold, skin, wood, flame, true);
        }

        private static void MakeLever(string name, Vector3 pos, GameObject barrier, string prompt, string msg, Transform parent, float yaw = 0f)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var iron = Mat("RustedIron", new Color(0.24f, 0.24f, 0.26f));
            var bronze = Mat("Bronze", new Color(0.78f, 0.58f, 0.24f), null, 0.68f, 0.78f);
            var wood = Mat("WoodDark", new Color(0.26f, 0.16f, 0.09f));
            var stone = Mat("SutKalesiLimestone", new Color(0.80f, 0.76f, 0.68f));
            var darkStone = Mat("DungeonWall", new Color(0.45f, 0.47f, 0.52f));
            var indMat = new Material(_lit);
            indMat.SetColor("_BaseColor", new Color(0.95f, 0.30f, 0.22f));
            indMat.EnableKeyword("_EMISSION");
            indMat.SetColor("_EmissionColor", new Color(1.2f, 0.25f, 0.18f));
            AssetDatabase.CreateAsset(indMat, $"Assets/_Project/Materials/{name}_Ind.mat");

            // Stepped base plinth grounded firmly at y = 0 + carved mechanism column + iron top housing (zero floating parts)
            var basePlinth = Box("BasePlinth", Vector3.zero, new Vector3(0.96f, 0.18f, 0.96f), darkStone, root.transform, default, 0f);
            basePlinth.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            basePlinth.transform.localRotation = Quaternion.identity;

            var col = Box("Pedestal", Vector3.zero, new Vector3(0.70f, 0.78f, 0.70f), stone, root.transform, default, 0f);
            col.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            col.transform.localRotation = Quaternion.identity;

            // Slotted iron mechanism box flush on top of pedestal (y = 0.90..1.06)
            var housing = Box("MechHousing", Vector3.zero, new Vector3(0.44f, 0.16f, 0.58f), iron, root.transform, default, 0f);
            housing.transform.localPosition = new Vector3(0f, 0.98f, 0f);
            housing.transform.localRotation = Quaternion.identity;

            // Bronze side cog wheel flush against pedestal & housing
            var cog = Cyl("MechanismGear", Vector3.zero, new Vector3(0.48f, 0.05f, 0.48f), bronze, root.transform, default, true);
            cog.transform.localPosition = new Vector3(0.36f, 0.88f, 0f);
            cog.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Framed glowing signal crystal recessed directly into front stone face
            var bezel = Box("IndicatorFrame", Vector3.zero, new Vector3(0.42f, 0.24f, 0.12f), bronze, root.transform, default, 0f);
            bezel.transform.localPosition = new Vector3(0f, 0.68f, -0.34f);
            bezel.transform.localRotation = Quaternion.identity;
            var ind = Box("Indicator", Vector3.zero, new Vector3(0.30f, 0.14f, 0.14f), indMat, root.transform, default, 0f);
            ind.transform.localPosition = new Vector3(0f, 0.68f, -0.35f);
            ind.transform.localRotation = Quaternion.identity;

            // Lever shaft anchored inside housing slot + wooden T-grip pommel
            var pivot = new GameObject("LeverPivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0f, 0.98f, 0f);
            var handle = Cyl("Handle", Vector3.zero, new Vector3(0.08f, 0.44f, 0.08f), iron, pivot, default, true);
            handle.transform.localPosition = new Vector3(0f, 0.38f, 0f);
            handle.transform.localRotation = Quaternion.identity;
            var grip = Cyl("HandleGrip", Vector3.zero, new Vector3(0.11f, 0.18f, 0.11f), wood, pivot, default, true);
            grip.transform.localPosition = new Vector3(0f, 0.78f, 0f);
            grip.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            pivot.localRotation = Quaternion.Euler(-38f, 0f, 0f);

            foreach (var c in root.GetComponentsInChildren<Collider>())
                if (c.gameObject.name != "Pedestal" && c.gameObject.name != "BasePlinth")
                    Object.DestroyImmediate(c);

            var ip = root.AddComponent<InteractableProp>();
            ip.type = InteractType.SwitchLever;
            ip.promptText = prompt;
            ip.messageText = msg;
            ip.linkedBarrier = barrier;
            ip.leverPivot = pivot;
            ip.statusRenderer = ind.GetComponent<Renderer>();
            ip.oneShot = true;
        }

        private static InteractableProp MakeFountainValve(string name, Vector3 pos, Vector3 pipeTarget, GameObject jets, string prompt, string msg, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            var iron = Mat("RustedIron", new Color(0.24f, 0.24f, 0.26f));
            var bronze = Mat("Bronze", new Color(0.78f, 0.58f, 0.24f), null, 0.68f, 0.78f);
            var darkStone = Mat("DungeonWall", new Color(0.45f, 0.47f, 0.52f));
            var indMat = new Material(_lit);
            indMat.SetColor("_BaseColor", new Color(0.95f, 0.30f, 0.22f));
            indMat.EnableKeyword("_EMISSION");
            indMat.SetColor("_EmissionColor", new Color(1.2f, 0.25f, 0.18f));
            AssetDatabase.CreateAsset(indMat, $"Assets/_Project/Materials/{name}_Ind.mat");

            // Stone anchor post + iron valve riser + horizontal copper pipe leading directly into the fountain basin
            var baseFoot = Box("ValveBase", Vector3.zero, new Vector3(0.68f, 0.22f, 0.68f), darkStone, root.transform, default, 0f);
            baseFoot.transform.localPosition = new Vector3(0f, 0.11f, 0f);

            var riser = Cyl("ValvePipe", Vector3.zero, new Vector3(0.18f, 0.46f, 0.18f), iron, root.transform, default, true);
            riser.transform.localPosition = new Vector3(0f, 0.56f, 0f);

            Vector3 delta = new Vector3(pipeTarget.x - pos.x, 0f, pipeTarget.z - pos.z);
            float pipeLen = Mathf.Max(0.4f, delta.magnitude);
            var feedPipe = Cyl("BasinFeedPipe", Vector3.zero, new Vector3(0.14f, pipeLen * 0.5f, 0.14f), bronze, root.transform, default, true);
            feedPipe.transform.localPosition = new Vector3(delta.x * 0.5f, 0.38f, delta.z * 0.5f);
            feedPipe.transform.localRotation = Quaternion.LookRotation(delta.normalized) * Quaternion.Euler(90f, 0f, 0f);

            var collar = Cyl("ValveCollar", Vector3.zero, new Vector3(0.28f, 0.10f, 0.28f), bronze, root.transform, default, true);
            collar.transform.localPosition = new Vector3(0f, 0.96f, 0f);

            var ind = Box("Indicator", Vector3.zero, new Vector3(0.20f, 0.12f, 0.20f), indMat, root.transform, default, 0f);
            ind.transform.localPosition = new Vector3(0f, 0.72f, -0.10f);
            Object.DestroyImmediate(ind.GetComponent<Collider>());

            // Spoked bronze handwheel facing the player
            var wheelPivot = new GameObject("ValveWheelPivot").transform;
            wheelPivot.SetParent(root.transform, false);
            wheelPivot.localPosition = new Vector3(0f, 1.06f, -0.12f);

            var hub = Cyl("WheelHub", Vector3.zero, new Vector3(0.16f, 0.08f, 0.16f), iron, wheelPivot, default, true);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var spokeH = Box("SpokeH", Vector3.zero, new Vector3(0.56f, 0.06f, 0.05f), bronze, wheelPivot, default, 0f);
            Object.DestroyImmediate(spokeH.GetComponent<Collider>());
            var spokeV = Box("SpokeV", Vector3.zero, new Vector3(0.06f, 0.56f, 0.05f), bronze, wheelPivot, default, 0f);
            Object.DestroyImmediate(spokeV.GetComponent<Collider>());
            for (int i = 0; i < 8; i++)
            {
                float ang = i * 45f;
                Vector3 rp = Quaternion.Euler(0f, 0f, ang) * new Vector3(0f, 0.28f, 0f);
                var seg = Box($"Rim_{i}", Vector3.zero, new Vector3(0.24f, 0.06f, 0.07f), bronze, wheelPivot, default, 0f);
                seg.transform.localPosition = rp;
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                Object.DestroyImmediate(seg.GetComponent<Collider>());
            }

            var ip = root.AddComponent<InteractableProp>();
            ip.type = InteractType.FountainValve;
            ip.promptText = prompt;
            ip.messageText = msg;
            ip.leverPivot = wheelPivot;
            ip.statusRenderer = ind.GetComponent<Renderer>();
            ip.activateOnUse = jets;
            ip.noiseMaskRadius = 10f;
            ip.oneShot = true;
            return ip;
        }

        private static void MakeMilkPassage(string name, Vector3 pos, Vector3 exitA, Vector3 exitB, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            var milkMat = Mat("MilkMortarCrack", new Color(0.92f, 0.95f, 1.0f), new Color(0.35f, 0.44f, 0.55f), 0.35f);
            var seam1 = Box("MilkSeam_1", pos + new Vector3(-0.18f, 1.4f, 0f), new Vector3(0.16f, 2.4f, 1.06f), milkMat, root.transform, new Vector3(0f, 0f, 12f));
            var seam2 = Box("MilkSeam_2", pos + new Vector3(0.20f, 1.2f, 0f), new Vector3(0.14f, 2.0f, 1.06f), milkMat, root.transform, new Vector3(0f, 0f, -15f));
            Object.DestroyImmediate(seam1.GetComponent<Collider>());
            Object.DestroyImmediate(seam2.GetComponent<Collider>());

            var ptA = new GameObject("ExitA").transform;
            ptA.SetParent(root.transform, false);
            ptA.position = exitA;
            var ptB = new GameObject("ExitB").transform;
            ptB.SetParent(root.transform, false);
            ptB.position = exitB;

            var ip = root.AddComponent<InteractableProp>();
            ip.type = InteractType.MilkPassage;
            ip.interactRadius = 2.5f;
            ip.promptText = "[E] Süt Harcı Çatlağından Sız";
            ip.messageText = "Süt harçlı gevşek taşların arasından sessizce geçtin!";
            ip.passagePointA = ptA;
            ip.passagePointB = ptB;
        }

        private static void MakeEraSwitchWall(string name, Vector3 pos, Vector3 scale, Material stone1122, Material rubbleToday, Transform parent)
        {
            var container1122 = new GameObject($"{name}_Donem_1122");
            container1122.transform.SetParent(parent, false);
            container1122.AddComponent<EraObject>().mode = EraMode.Only1122;

            Box("WallBody", pos, scale, stone1122, container1122.transform);

            // Visual crack indicator on the 1122 wall so players know [F] works here
            var crackMat = Mat("EraCrackGlow", new Color(0.42f, 0.80f, 1f), new Color(0.30f, 0.65f, 1.05f), 0.3f);
            var mark = Box("TimeCrackStripe", pos, new Vector3(0.24f, scale.y * 0.72f, scale.z + 0.08f), crackMat, container1122.transform, default, 0f);
            Object.DestroyImmediate(mark.GetComponent<Collider>());

            var rubble = Box($"{name}_Donem_Bugun", new Vector3(pos.x, 0.22f, pos.z), new Vector3(scale.x, 0.44f, scale.z), rubbleToday, parent);
            Object.DestroyImmediate(rubble.GetComponent<Collider>());
            rubble.AddComponent<EraObject>().mode = EraMode.OnlyToday;
        }

        private static void MakeLoreTablet(string name, Vector3 pos, string prompt, string message, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var stone = Mat("SutKalesiLimestone", new Color(0.80f, 0.76f, 0.68f));
            var darkStone = Mat("DungeonWall", new Color(0.45f, 0.47f, 0.52f));
            var gold = Mat("KeyGold", new Color(1f, 0.82f, 0.18f), new Color(1.5f, 1.05f, 0.12f), 0.75f);

            Box("Plinth", pos + Vector3.up * 0.12f, new Vector3(1.16f, 0.24f, 0.52f), darkStone, root.transform);
            Box("Tablet", pos + Vector3.up * 0.84f, new Vector3(0.95f, 1.32f, 0.30f), stone, root.transform);
            var rune = Box("GlowRune", pos + new Vector3(0f, 0.95f, -0.14f), new Vector3(0.55f, 0.45f, 0.08f), gold, root.transform);
            Object.DestroyImmediate(rune.GetComponent<Collider>());

            var ip = root.AddComponent<InteractableProp>();
            ip.type = InteractType.LoreHint;
            ip.promptText = prompt;
            ip.messageText = message;
            ip.oneShot = false;
        }

        /// <summary>Builds a carved limestone cistern/well with real stone curb walls and recessed water inside.</summary>
        private static void MakeStoneCistern(string name, Vector3 pos, float sizeX, float sizeZ, float rimHeight, Material wallMat, Material trimMat, Material waterMat, Transform parent, bool addWellRoof = false)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            float wallT = 0.36f;
            float innerX = sizeX - wallT * 2f;
            float innerZ = sizeZ - wallT * 2f;

            // Recessed dark basin bottom + animated water sitting cleanly inside the stone walls
            var bottom = Box("CisternFloor", pos + Vector3.up * 0.03f, new Vector3(sizeX - 0.1f, 0.06f, sizeZ - 0.1f), trimMat, root.transform);
            Object.DestroyImmediate(bottom.GetComponent<Collider>());
            var water = Box("CisternWater", pos + Vector3.up * (rimHeight * 0.68f), new Vector3(innerX + 0.04f, 0.04f, innerZ + 0.04f), waterMat, root.transform);
            water.AddComponent<WaterScroller>();
            Object.DestroyImmediate(water.GetComponent<Collider>());

            // Four stone curb walls + coping lip
            Box("Curb_N", pos + new Vector3(0f, rimHeight * 0.5f, sizeZ * 0.5f - wallT * 0.5f), new Vector3(sizeX, rimHeight, wallT), wallMat, root.transform);
            Box("Curb_S", pos + new Vector3(0f, rimHeight * 0.5f, -sizeZ * 0.5f + wallT * 0.5f), new Vector3(sizeX, rimHeight, wallT), wallMat, root.transform);
            Box("Curb_W", pos + new Vector3(-sizeX * 0.5f + wallT * 0.5f, rimHeight * 0.5f, 0f), new Vector3(wallT, rimHeight, innerZ), wallMat, root.transform);
            Box("Curb_E", pos + new Vector3(sizeX * 0.5f - wallT * 0.5f, rimHeight * 0.5f, 0f), new Vector3(wallT, rimHeight, innerZ), wallMat, root.transform);

            if (addWellRoof)
            {
                var wood = Mat("WoodDark", new Color(0.26f, 0.16f, 0.09f));
                var iron = Mat("RustedIron", new Color(0.24f, 0.24f, 0.26f));
                float postX = sizeX * 0.5f - wallT * 0.5f;
                Box("WellPost_L", pos + new Vector3(-postX, rimHeight + 0.65f, 0f), new Vector3(0.20f, 1.35f, 0.20f), wood, root.transform);
                Box("WellPost_R", pos + new Vector3(postX, rimHeight + 0.65f, 0f), new Vector3(0.20f, 1.35f, 0.20f), wood, root.transform);
                Box("WellBeam", pos + new Vector3(0f, rimHeight + 1.36f, 0f), new Vector3(sizeX + 0.35f, 0.22f, 0.28f), wood, root.transform);
                var rope = Cyl("WellRope", pos + new Vector3(0f, rimHeight + 0.65f, 0f), new Vector3(0.05f, 0.68f, 0.05f), iron, root.transform, default, true);
                var bucket = Cyl("WellBucket", pos + new Vector3(0f, rimHeight - 0.02f, 0f), new Vector3(0.38f, 0.20f, 0.38f), wood, root.transform, default, true);
                Object.DestroyImmediate(rope.GetComponent<Collider>());
                Object.DestroyImmediate(bucket.GetComponent<Collider>());
            }
        }

        private static void MakeKey(Vector3 pos, int keyNum)
        {
            var root = new GameObject($"Key_{keyNum}");
            root.transform.position = pos;

            var mat = Mat("KeyGold", new Color(1f, 0.82f, 0.16f), new Color(1.9f, 1.3f, 0.15f), 0.8f, 0.8f);
            var ring = Cyl("Ring", pos, new Vector3(0.62f, 0.08f, 0.62f), mat, root.transform, new Vector3(90f, 0f, 0f), true);
            ring.transform.localPosition = Vector3.zero;
            var shaft = Box("Shaft", pos, new Vector3(0.14f, 0.14f, 0.82f), mat, root.transform);
            shaft.transform.localPosition = new Vector3(0f, 0f, 0.50f);
            Object.DestroyImmediate(shaft.GetComponent<Collider>());
            var tooth = Box("Tooth", pos, new Vector3(0.14f, 0.24f, 0.16f), mat, root.transform);
            tooth.transform.localPosition = new Vector3(0f, -0.14f, 0.80f);
            Object.DestroyImmediate(tooth.GetComponent<Collider>());

            var kp = root.AddComponent<KeyPickup>();
            kp.keyNumber = keyNum;

            var glow = root.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.85f, 0.3f);
            glow.intensity = 4.6f;
            glow.range = 6.5f;
            glow.shadows = LightShadows.None;
        }

        private static void MakeDoor(string name, Vector3 pos, int requiredKeys, string lockedMsg, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var wood = Mat("DoorWood", new Color(0.34f, 0.20f, 0.11f));
            var stone = Mat("SutKalesiLimestone", new Color(0.78f, 0.74f, 0.66f));
            var indMat = Mat($"DoorInd_{requiredKeys}", new Color(0.88f, 0.22f, 0.22f), new Color(1.2f, 0.2f, 0.2f));

            MakeArch(pos + Vector3.up * 1.9f, 3.6f, 3.8f, stone, root.transform);
            Box("DoorPanel", pos + Vector3.up * 1.65f, new Vector3(3.1f, 3.3f, 0.36f), wood, root.transform);
            var ind = Box("DoorIndicator", pos + new Vector3(0f, 4.10f, -0.58f), new Vector3(1.8f, 0.36f, 0.20f), indMat, root.transform);

            var door = root.AddComponent<LevelDoor>();
            door.requiredKeys = requiredKeys;
            door.indicatorRenderer = ind.GetComponent<Renderer>();
            door.lockedMessage = lockedMsg;
        }

        private static void SetupLighting(bool dramaticRampart, bool mainMenu = false)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = dramaticRampart ? new Color(0.12f, 0.15f, 0.28f) : new Color(0.08f, 0.11f, 0.20f);
            cam.farClipPlane = 160f;
            if (mainMenu)
            {
                cam.transform.position = new Vector3(-5.8f, 4.3f, -8.8f);
                cam.transform.rotation = Quaternion.Euler(8f, 24f, 0f);
                var drift = camGo.AddComponent<MenuCameraDrift>();
                drift.lookTarget = new Vector3(-2.8f, 3.4f, 10.0f);
                drift.orbitRadius = 16.5f;
                drift.height = 6.0f;
            }
            else
            {
                cam.transform.position = new Vector3(0.52f, 2.9f, -10.4f);
                cam.transform.rotation = Quaternion.Euler(14f, 0f, 0f);
            }

            var dirGo = new GameObject("Directional Light");
            var dir = dirGo.AddComponent<Light>();
            dir.type = LightType.Directional;
            dir.intensity = dramaticRampart ? 1.45f : 1.25f;
            dir.color = dramaticRampart ? new Color(0.95f, 0.68f, 0.45f) : new Color(0.56f, 0.66f, 0.88f);
            dir.transform.rotation = Quaternion.Euler(34f, -34f, 0f);
            dir.shadows = LightShadows.Soft;

            var dawn = dirGo.AddComponent<DawnLighting>();
            dawn.directionalLight = dir;
            dawn.targetCamera = cam;
            dawn.dramaticRampartMode = dramaticRampart;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = dramaticRampart ? 36f : 24f;
            RenderSettings.fogEndDistance = dramaticRampart ? 110f : 68f;
            RenderSettings.fogColor = dramaticRampart ? new Color(0.28f, 0.22f, 0.26f) : new Color(0.10f, 0.13f, 0.22f);
        }

        /// <summary>Soft distant hills; brick-textured boxes looked like one flat wall on the horizon.</summary>
        private static void MakeHills(Transform parent, params Vector4[] hills)
        {
            var rock = Mat("DistantHill", new Color(0.38f, 0.33f, 0.31f), null, 0.02f);
            for (int i = 0; i < hills.Length; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                g.name = $"Hill_{i}";
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(parent, false);
                g.transform.position = new Vector3(hills[i].x, hills[i].y, hills[i].z);
                g.transform.localScale = new Vector3(hills[i].w, hills[i].w * 0.34f, hills[i].w * 0.6f);
                g.GetComponent<Renderer>().sharedMaterial = rock;
                g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ==================== Garden props ====================
        private static Material GrassMat()
        {
            return Mat("GardenGrass", new Color(0.21f, 0.34f, 0.15f), null, 0.04f);
        }

        private static void Hedge(string name, float x0, float x1, float z, Transform parent)
        {
            // 1.35 m: hides a standing player from guards' eye line, but does not muffle the keys
            Box(name, new Vector3((x0 + x1) * 0.5f, 0.675f, z), new Vector3(x1 - x0, 1.35f, 1.1f),
                Mat("GardenHedge", new Color(0.16f, 0.34f, 0.15f), null, 0.05f), parent);
        }

        private static void MakeTree(Vector3 pos, float s, Transform parent)
        {
            var root = new GameObject("Tree");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            Cyl("Trunk", pos + Vector3.up * (1.3f * s), new Vector3(0.42f * s, 1.3f * s, 0.42f * s), Mat("WoodDark", new Color(0.26f, 0.16f, 0.09f)), root.transform);
            var leaf = Mat("GardenLeaf", new Color(0.20f, 0.40f, 0.18f), null, 0.05f);
            Vector3[] o = { new Vector3(0f, 3.1f, 0f), new Vector3(0.75f, 2.7f, 0.3f), new Vector3(-0.7f, 2.8f, -0.25f), new Vector3(0.1f, 3.8f, 0.1f) };
            float[] r = { 2.1f, 1.5f, 1.6f, 1.4f };
            for (int i = 0; i < o.Length; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                g.name = "Leaves";
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(root.transform, false);
                g.transform.position = pos + o[i] * s;
                g.transform.localScale = Vector3.one * (r[i] * s);
                g.GetComponent<Renderer>().sharedMaterial = leaf;
            }
        }

        private static void MakeRoseBed(Vector3 pos, Transform parent)
        {
            Box("RoseBed", pos + Vector3.up * 0.12f, new Vector3(2.6f, 0.24f, 1.1f), Mat("GardenHedge", new Color(0.16f, 0.34f, 0.15f), null, 0.05f), parent);
            var rose = Mat("GardenRose", new Color(0.78f, 0.14f, 0.22f), new Color(0.22f, 0.02f, 0.05f), 0.2f);
            for (int i = 0; i < 7; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                g.name = "Rose";
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(parent, false);
                g.transform.position = pos + new Vector3(-1.1f + i * 0.37f, 0.36f, (i % 2 == 0 ? 0.22f : -0.22f));
                g.transform.localScale = Vector3.one * 0.22f;
                g.GetComponent<Renderer>().sharedMaterial = rose;
            }
        }

        // ==================== SCENE 04: Kale Bahçesi ====================
        private static void BuildGarden()
        {
            var s4 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(true);
            var w = new GameObject("World").transform;
            var sut = Mat("SutKalesiLimestone", new Color(0.88f, 0.84f, 0.74f));
            var dark = Mat("DungeonWall", new Color(0.52f, 0.54f, 0.60f));
            var path = Mat("CourtyardFloor", new Color(0.56f, 0.51f, 0.44f));
            var water = Mat("CisternWater", new Color(0.10f, 0.28f, 0.38f));

            Box("Lawn", new Vector3(0f, -0.5f, 14f), new Vector3(30f, 1f, 46f), GrassMat(), w);
            void Path(string n, Vector3 p, Vector3 s) => Object.DestroyImmediate(Box(n, p, s, path, w).GetComponent<Collider>());
            Path("Path_S", new Vector3(-1f, 0.01f, -1f), new Vector3(3.0f, 0.03f, 14f));
            Path("Path_Ring", new Vector3(0f, 0.012f, 18f), new Vector3(11f, 0.03f, 10f));
            Path("Path_N", new Vector3(0f, 0.01f, 31f), new Vector3(3.0f, 0.03f, 8f));

            StoneWall("Wall_S", new Vector3(0f, 2.2f, -8f), new Vector3(30f, 4.4f, 1.4f), sut, dark, w);
            StoneWall("Wall_N", new Vector3(0f, 2.2f, 36f), new Vector3(30f, 4.4f, 1.4f), sut, dark, w);
            StoneWall("Wall_W", new Vector3(-15f, 2.2f, 14f), new Vector3(1.4f, 4.4f, 45f), sut, dark, w);
            StoneWall("Wall_E", new Vector3(15f, 2.2f, 14f), new Vector3(1.4f, 4.4f, 45f), sut, dark, w);
            MakeCrenellations(new Vector3(-13.5f, 4.8f, 36f), new Vector3(13.5f, 4.8f, 36f), 4.8f, 9, sut, w);

            // Hedge maze with offset gaps, so the direct line to the gate is never open
            Hedge("Hedge_A_L", -14.3f, -3f, 3f, w);
            Hedge("Hedge_A_R", 1f, 14.3f, 3f, w);
            Hedge("Hedge_B", -9f, 9f, 11f, w);
            StoneWall("GardenWall_Milk", new Vector3(-10.35f, 1.3f, 25f), new Vector3(7.9f, 2.6f, 1.0f), sut, dark, w, false);
            MakeMilkPassage("MilkCrack_Bahce", new Vector3(-11.0f, 0f, 25f), new Vector3(-11.0f, 0.1f, 23.2f), new Vector3(-11.0f, 0.1f, 26.8f), w);
            Hedge("Hedge_C_M", -2.4f, 7.6f, 25f, w);
            MakeEraSwitchWall("BahceEraGecidi", new Vector3(9.4f, 1.6f, 25f), new Vector3(3.6f, 3.2f, 1.2f), dark, path, w);
            Hedge("Hedge_C_R", 11.2f, 14.3f, 25f, w);

            // Fountain with raised stone basin rim so water sits cleanly inside (not floating on top)
            var basinFloor = Cyl("Fountain_BasinFloor", new Vector3(0f, 0.28f, 18f), new Vector3(3.85f, 0.28f, 3.85f), dark, w);
            for (int i = 0; i < 12; i++)
            {
                float ang = i * 30f;
                Vector3 rp = new Vector3(0f, 0.44f, 18f) + Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0f, 2.02f);
                Box($"Fountain_Rim_{i}", rp, new Vector3(1.18f, 0.88f, 0.34f), sut, w, new Vector3(0f, ang, 0f), 0f);
            }
            var fw = Cyl("Fountain_Water", new Vector3(0f, 0.68f, 18f), new Vector3(3.7f, 0.02f, 3.7f), water, w, default, true);
            fw.AddComponent<WaterScroller>();
            Cyl("Fountain_Column", new Vector3(0f, 1.15f, 18f), new Vector3(0.62f, 0.72f, 0.62f), sut, w);
            Cyl("Fountain_Bowl", new Vector3(0f, 1.90f, 18f), new Vector3(1.6f, 0.12f, 1.6f), sut, w, default, true);

            // Water jets, switched on by the fountain valve: the splash covers footsteps and jingling keys
            var jets = new GameObject("Fountain_Jets");
            jets.transform.SetParent(w, false);
            jets.transform.position = new Vector3(0f, 1.9f, 18f);
            var jetMat = Mat("FountainJet", new Color(0.62f, 0.82f, 0.95f), new Color(0.12f, 0.20f, 0.26f), 0.8f);
            Cyl("Jet_Center", new Vector3(0f, 2.5f, 18f), new Vector3(0.16f, 0.6f, 0.16f), jetMat, jets.transform, default, true);
            for (int i = 0; i < 8; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 45f, 0f);
                Cyl($"Jet_{i}", new Vector3(0f, 1.32f, 18f) + q * new Vector3(0f, 0f, 1.12f), new Vector3(0.07f, 0.64f, 0.07f), jetMat, jets.transform, new Vector3(-28f, i * 45f, 0f), true);
            }
            jets.SetActive(false);
            MakeFountainValve("CesmeVanasi", new Vector3(-3.0f, 0f, 18f), new Vector3(-1.95f, 0f, 18f), jets,
                "[E] Çeşmenin Vanasını Aç", "Çeşme çağlıyor! Suyun yanında anahtar şıngırtısı yarı yarıya az duyulur.", w);

            MakeTree(new Vector3(-11.5f, 0f, 16f), 1.15f, w);
            MakeTree(new Vector3(11.5f, 0f, 20.5f), 1.25f, w);
            MakeTree(new Vector3(-12f, 0f, 32.5f), 1.05f, w);
            MakeTree(new Vector3(12f, 0f, 32.5f), 1.15f, w);
            MakeTree(new Vector3(-8f, 0f, -3.5f), 1.1f, w);
            MakeTree(new Vector3(8.5f, 0f, -3f), 1.2f, w);
            MakeRoseBed(new Vector3(-6f, 0f, 1.4f), w);
            MakeRoseBed(new Vector3(6f, 0f, 1.4f), w);
            MakeRoseBed(new Vector3(-7f, 0f, 33.6f), w);
            MakeRoseBed(new Vector3(7f, 0f, 33.6f), w);

            MakeBarrelCluster(new Vector3(-12.6f, 0f, 21f), w, true, "Bahçıvan Sepetlerine Saklan");
            MakeBarrelCluster(new Vector3(12.4f, 0f, 14.5f), w, true, "Gül Çuvallarına Saklan");
            MakeLoreTablet("BahceNotu", new Vector3(4.4f, 0f, -4.6f), "[E] Bahçıvanın Notunu Oku",
                "\"Muhafızlar burada kulak kesilir. Üç anahtarla koşan, bahçe kapısını göremez.\"", w);
            MakeBanner(new Vector3(-4.5f, 0f, 34.9f), w, 0f);
            MakeBanner(new Vector3(4.5f, 0f, 34.9f), w, 0f);

            MakeTorch(new Vector3(-13.9f, 2.5f, 7f), w, true);
            MakeTorch(new Vector3(13.9f, 2.5f, 7f), w, true);
            MakeTorch(new Vector3(-2.8f, 2.7f, 34.8f), w, true);
            MakeTorch(new Vector3(2.8f, 2.7f, 34.8f), w, true);
            MakeEgriMinare(new Vector3(27f, -0.5f, 44f), 1.05f, w, false);

            MakePlayer(new Vector3(0f, 0.1f, -3.4f), false);
            MakeGuard("Guard_Bahce_1", new Vector3(-10f, 0f, 7f), new[] { new Vector3(-11f, 0f, 7f), new Vector3(11f, 0f, 7f) }, 2.5f, 7.6f, false, 0f, 1.35f);
            MakeGuard("Guard_Bahce_2", new Vector3(5f, 0f, 22f), new[] { new Vector3(5f, 0f, 22.2f), new Vector3(-5f, 0f, 22.2f), new Vector3(-5f, 0f, 14f), new Vector3(5f, 0f, 14f) }, 2.6f, 7.6f, false, 0f, 1.35f);
            MakeGuard("Guard_Bahce_3", new Vector3(8f, 0f, 29f), new[] { new Vector3(10f, 0f, 29f), new Vector3(-9f, 0f, 29f) }, 2.5f, 7.4f, false, 180f, 1.35f);

            MakeDoor("Door_BahceKapisi", new Vector3(0f, 0f, 35.1f), 3, "Bahçe Kapısı kilitli! Üç anahtar da gerekli.", w);
            MountTorches();
            EditorSceneManager.SaveScene(s4, "Assets/_Project/Scenes/04_KaleBahcesi.unity");
        }

        // ==================== SCENE 05: Final cinematic ====================
        private static void BuildFinale()
        {
            var s5 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(true);
            var dawn = Object.FindAnyObjectByType<DawnLighting>();
            dawn.fixedProgress = 0.62f;
            var w = new GameObject("World").transform;
            var sut = Mat("SutKalesiLimestone", new Color(0.88f, 0.84f, 0.74f));
            var dark = Mat("DungeonWall", new Color(0.52f, 0.54f, 0.60f));
            var path = Mat("CourtyardFloor", new Color(0.56f, 0.51f, 0.44f));

            Box("Slope", new Vector3(0f, -4f, 8f), new Vector3(60f, 8f, 32f), GrassMat(), w);
            Object.DestroyImmediate(Box("Road", new Vector3(0f, 0.01f, 10f), new Vector3(4.2f, 0.03f, 24f), path, w).GetComponent<Collider>());
            Box("Valley", new Vector3(0f, -21f, 130f), new Vector3(320f, 6f, 200f), Mat("DistantHill", new Color(0.38f, 0.33f, 0.31f), null, 0.02f), w, default, 0f);
            MakeHills(w, new Vector4(-46f, -14f, 118f, 78f), new Vector4(-8f, -15f, 132f, 92f), new Vector4(38f, -14f, 122f, 82f), new Vector4(84f, -14f, 104f, 70f), new Vector4(-88f, -14f, 96f, 72f), new Vector4(16f, -16f, 110f, 56f));

            // Harput mountain: a long slope from the castle terrace to the valley, with a winding goat track
            const float edge = 24f, drop = 0.4f;
            float tilt = Mathf.Atan(drop) * Mathf.Rad2Deg;
            Vector3 OnSlope(float x, float z) => new Vector3(x, -Mathf.Max(0f, z - edge) * drop, z);
            Vector3 slopeUp = Quaternion.Euler(tilt, 0f, 0f) * Vector3.up;
            Box("MountainSide", OnSlope(0f, 48f) - slopeUp * 2f, new Vector3(90f, 4f, 53f), GrassMat(), w, new Vector3(tilt, 0f, 0f));
            var heroPath = new[] { new Vector3(0f, 0f, 21f), OnSlope(0f, 24f), OnSlope(-4f, 33f), OnSlope(3.5f, 43f), OnSlope(-3.5f, 53f), OnSlope(1f, 63f), OnSlope(0f, 69f), new Vector3(0f, -18f, 84f) };
            for (int i = 1; i < heroPath.Length - 2; i++)
            {
                Vector3 a = heroPath[i], b = heroPath[i + 1];
                var track = Box($"GoatTrack_{i}", (a + b) * 0.5f, new Vector3(2.0f, 0.06f, (b - a).magnitude + 1.2f), path, w);
                track.transform.rotation = Quaternion.LookRotation(b - a, slopeUp);
                Object.DestroyImmediate(track.GetComponent<Collider>());
            }
            var boulder = Mat("MountainRock", new Color(0.46f, 0.42f, 0.38f), null, 0.04f);
            for (int i = 0; i < 34; i++)
            {
                // Fixed pseudo-random spread, kept clear of the track
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (6.5f + Mathf.Repeat(i * 5.37f, 22f)), z = 27f + Mathf.Repeat(i * 7.13f, 40f), size = 0.6f + Mathf.Repeat(i * 0.77f, 1.7f);
                var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.name = $"Rock_{i}";
                Object.DestroyImmediate(rock.GetComponent<Collider>());
                rock.transform.SetParent(w, false);
                rock.transform.SetPositionAndRotation(OnSlope(x, z), Quaternion.Euler(i * 31f, i * 67f, i * 13f));
                rock.transform.localScale = new Vector3(size * 1.4f, size, size * 1.1f);
                rock.GetComponent<Renderer>().sharedMaterial = boulder;
            }
            foreach (var p in new[] { new Vector2(-9f, 36f), new Vector2(10f, 32f), new Vector2(-12f, 50f), new Vector2(9f, 52f), new Vector2(-8f, 63f), new Vector2(14f, 64f), new Vector2(20f, 42f), new Vector2(-21f, 42f) })
                MakeTree(OnSlope(p.x, p.y), 1.1f, w);
            StoneWall("Wall_L", new Vector3(-13.4f, 2.8f, 0f), new Vector3(22f, 5.6f, 1.8f), sut, dark, w);
            StoneWall("Wall_R", new Vector3(13.4f, 2.8f, 0f), new Vector3(22f, 5.6f, 1.8f), sut, dark, w);
            MakeArch(new Vector3(0f, 2.3f, 0f), 4.6f, 4.6f, sut, w);
            Box("GateInterior", new Vector3(0f, 2.4f, -5.2f), new Vector3(9f, 4.8f, 0.5f), dark, w);
            MakeCrenellations(new Vector3(-22f, 6.0f, 0f), new Vector3(-4f, 6.0f, 0f), 6.0f, 8, sut, w);
            MakeCrenellations(new Vector3(4f, 6.0f, 0f), new Vector3(22f, 6.0f, 0f), 6.0f, 8, sut, w);
            Box("Tower_L", new Vector3(-6.6f, 4.2f, -1.4f), new Vector3(4.4f, 8.4f, 4.4f), sut, w);
            Box("Tower_R", new Vector3(6.6f, 4.2f, -1.4f), new Vector3(4.4f, 8.4f, 4.4f), sut, w);
            MakeBanner(new Vector3(-3.6f, 3.6f, 0.95f), w, 180f, true);
            MakeBanner(new Vector3(3.6f, 3.6f, 0.95f), w, 180f, true);
            MakeTorch(new Vector3(-2.7f, 2.7f, 1.3f), w, true);
            MakeTorch(new Vector3(2.7f, 2.7f, 1.3f), w, true);
            MakeTree(new Vector3(-10.5f, 0f, 10f), 1.2f, w);
            MakeTree(new Vector3(11.5f, 0f, 13f), 1.3f, w);
            MakeEgriMinare(new Vector3(17f, 0f, -9f), 1.1f, w, false);

            CharacterAnimator Actor(string name, Vector3 pos, bool commander)
            {
                var root = new GameObject(name);
                root.transform.position = pos;
                return HumanoidRigBuilder.BuildGuard(root.transform,
                    commander ? Mat("BelekArmor", new Color(0.22f, 0.16f, 0.15f), null, 0.55f, 0.65f) : Mat("GuardArmor", new Color(0.42f, 0.22f, 0.20f), null, 0.42f, 0.45f),
                    Mat("BannerRed", new Color(0.64f, 0.16f, 0.14f)), Mat("Bronze", new Color(0.78f, 0.58f, 0.24f), null, 0.68f, 0.78f),
                    Mat("SkinTone", new Color(0.82f, 0.65f, 0.52f)), Mat("WoodDark", new Color(0.26f, 0.16f, 0.09f)),
                    Mat("FlameGlow", new Color(1f, 0.68f, 0.18f), new Color(2.4f, 1.1f, 0.16f)), commander);
            }

            var heroGo = MakePlayer(new Vector3(0f, 0f, 1.5f), false);
            heroGo.name = "Kacak_Sinematik";
            Object.DestroyImmediate(heroGo.GetComponent<PlayerController>());
            Object.DestroyImmediate(heroGo.GetComponent<ShadowExposure>());
            Object.DestroyImmediate(heroGo.GetComponent<CharacterController>());

            var dir = new GameObject("CinematicDirector").AddComponent<CinematicDirector>();
            dir.cam = Camera.main;
            dir.hero = heroGo.GetComponent<CharacterAnimator>();
            dir.belek = Actor("BelekGazi", new Vector3(0f, 0f, -4.2f), true);
            dir.guardMarks = new[]
            {
                new Vector3(-3.4f, 0f, 22.4f), new Vector3(3.4f, 0f, 22.4f),
                new Vector3(-5.6f, 0f, 21.6f), new Vector3(5.6f, 0f, 21.6f),
                new Vector3(-7.8f, 0f, 20.4f), new Vector3(7.8f, 0f, 20.4f),
            };
            dir.heroPath = heroPath;
            dir.guards = new CharacterAnimator[dir.guardMarks.Length];
            for (int i = 0; i < dir.guards.Length; i++)
                dir.guards[i] = Actor($"Muhafiz_{i + 1}", new Vector3(i % 2 == 0 ? -1.1f : 1.1f, 0f, -2.0f - (i / 2) * 0.9f), false);

            MountTorches();
            EditorSceneManager.SaveScene(s5, "Assets/_Project/Scenes/05_Final.unity");
        }

        public static void BuildAll()
        {
            _lit = Shader.Find("Universal Render Pipeline/Lit");
            _unlit = Shader.Find("Universal Render Pipeline/Unlit");
            MeshCache.Clear();

            EnsureAlwaysIncludedShaders();
            TextureGenerator.GenerateAllProjectMaterials();

            var dungeonFloor = Mat("DungeonFloor", new Color(0.42f, 0.44f, 0.50f));
            var dungeonWall = Mat("DungeonWall", new Color(0.52f, 0.54f, 0.60f));
            var sutStone = Mat("SutKalesiLimestone", new Color(0.88f, 0.84f, 0.74f));
            var courtFloor = Mat("CourtyardFloor", new Color(0.56f, 0.51f, 0.44f));
            var crateWood = Mat("CrateWood", new Color(0.52f, 0.35f, 0.19f));
            var hay = Mat("HayCloth", new Color(0.68f, 0.56f, 0.32f));
            var water = Mat("CisternWater", new Color(0.10f, 0.28f, 0.38f));
            var skin = Mat("SkinTone", new Color(0.82f, 0.65f, 0.52f));
            var woodDark = Mat("WoodDark", new Color(0.26f, 0.16f, 0.09f));

            // ==================== SCENE 00: Main Menu (01_giris_ekrani_konsept vista) ====================
            var s0 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(true, true);
            var w0 = new GameObject("HarputVista").transform;
            Box("RockPlateau", new Vector3(4f, -1.6f, 14f), new Vector3(48f, 3.2f, 40f), dungeonWall, w0);
            StoneWall("CastleWallFront_L", new Vector3(-4.2f, 1.8f, 4.5f), new Vector3(8.0f, 3.6f, 1.6f), sutStone, dungeonWall, w0);
            StoneWall("CastleWallFront_R", new Vector3(8.4f, 1.8f, 4.5f), new Vector3(9.6f, 3.6f, 1.6f), sutStone, dungeonWall, w0);
            MakeArch(new Vector3(1.8f, 1.9f, 4.5f), 3.6f, 3.8f, sutStone, w0);
            MakeIronBars(new Vector3(1.8f, 0f, 4.5f), 3.2f, 3.5f, w0, "MenuGateBars");
            MakeCrenellations(new Vector3(-7.8f, 4.0f, 4.5f), new Vector3(12.6f, 4.0f, 4.5f), 4.0f, 9, sutStone, w0);
            Box("KeepTower_Center", new Vector3(4.0f, 4.2f, 12.5f), new Vector3(5.8f, 8.4f, 5.8f), sutStone, w0);
            MakeCrenellations(new Vector3(1.5f, 8.8f, 9.9f), new Vector3(6.5f, 8.8f, 9.9f), 8.8f, 3, sutStone, w0);
            Box("KeepTower_Right", new Vector3(11.2f, 3.4f, 11.0f), new Vector3(4.6f, 6.8f, 4.6f), sutStone, w0);
            MakeBanner(new Vector3(2.0f, 7.6f, 9.55f), w0, 0f, true);
            MakeBanner(new Vector3(11.2f, 5.8f, 8.65f), w0, 12f, true);
            MakeTorch(new Vector3(-0.3f, 2.5f, 3.4f), w0, true);
            MakeTorch(new Vector3(3.9f, 2.5f, 3.4f), w0, true);
            MakeBelekGaziSilhouette(new Vector3(4.0f, 8.4f, 10.6f), 195f, w0);
            MakeEgriMinare(new Vector3(13.5f, 0f, 24f), 0.85f, w0, false);
            MountTorches();
            EditorSceneManager.SaveScene(s0, "Assets/_Project/Scenes/00_MainMenu.unity");

            // ==================== SCENE 01: Zindan ====================
            var s1 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(false);
            var w1 = new GameObject("World").transform;
            Box("Floor", new Vector3(0f, -0.5f, 10f), new Vector3(28f, 1f, 38f), dungeonFloor, w1);
            StoneWall("Wall_S", new Vector3(0f, 1.9f, -9f), new Vector3(28f, 3.8f, 1.2f), dungeonWall, sutStone, w1);
            StoneWall("Wall_N", new Vector3(0f, 1.9f, 29f), new Vector3(28f, 3.8f, 1.2f), dungeonWall, sutStone, w1);
            StoneWall("Wall_W", new Vector3(-14f, 1.9f, 10f), new Vector3(1.2f, 3.8f, 38f), dungeonWall, sutStone, w1);
            StoneWall("Wall_E", new Vector3(14f, 1.9f, 10f), new Vector3(1.2f, 3.8f, 38f), dungeonWall, sutStone, w1);

            // Cell walls + Milk-mortar secret crack on west cell wall + Lockpick bars
            StoneWall("CellWall_W", new Vector3(-8.0f, 1.8f, -1.6f), new Vector3(12.0f, 3.6f, 0.9f), dungeonWall, sutStone, w1);
            MakeMilkPassage("MilkCrack_Cell", new Vector3(-9.5f, 0f, -1.6f), new Vector3(-9.5f, 0.1f, -3.3f), new Vector3(-9.5f, 0.1f, 0.3f), w1);

            var cellGate = new GameObject("CellGateBarrier");
            cellGate.transform.SetParent(w1, false);
            MakeIronBars(new Vector3(-0.6f, 0f, -1.6f), 2.8f, 3.3f, cellGate.transform, "CellBars");
            StoneWall("CellWall_Mid", new Vector3(2.0f, 1.8f, -1.6f), new Vector3(2.4f, 3.6f, 0.9f), dungeonWall, sutStone, w1, false);
            MakeIronBars(new Vector3(5.2f, 0f, -1.6f), 4.0f, 3.3f, w1, "PrisonerCellBars");
            StoneWall("CellWall_E", new Vector3(10.6f, 1.8f, -1.6f), new Vector3(6.8f, 3.6f, 0.9f), dungeonWall, sutStone, w1, false);
            MakeLever("CellPicklock", new Vector3(-2.1f, 0f, -2.5f), cellGate, "[E] Gevşek Demirle Hücreyi Aç", "Hücre kapısı açıldı! Sessizce sarnıç koridoruna süzül.", w1, 180f);

            // Baldwin II, king of Jerusalem, was held prisoner in Harput castle by Belek Gazi
            var prisoner = new GameObject("NPC_KralBaudouin");
            prisoner.transform.SetParent(w1, false);
            prisoner.transform.position = new Vector3(5.2f, 0f, -4.4f);
            HumanoidRigBuilder.BuildSittingPrisoner(prisoner.transform, hay, skin, woodDark, woodDark);
            MakeLoreTablet("BaudouinHint", new Vector3(3.1f, 0f, -3.2f), "[E] Kral II. Baudouin'i Dinle",
                "II. Baudouin: \"Kudüs Kralıydım, şimdi Belek Gazi'nin esiriyim. Eğri Minare bir güneş saatidir: 3 anahtarı topla, gölge çekilmeden kaç!\"", w1);

            // Limestone Süt Kalesi pillars & arches
            StoneWall("Pillar_Sut_1", new Vector3(-6.2f, 1.8f, 6.5f), new Vector3(2.4f, 3.6f, 2.4f), sutStone, dungeonWall, w1, false);
            StoneWall("Pillar_Sut_2", new Vector3(6.2f, 1.8f, 6.5f), new Vector3(2.4f, 3.6f, 2.4f), sutStone, dungeonWall, w1, false);
            StoneWall("Pillar_Sut_3", new Vector3(-6.2f, 1.8f, 18.0f), new Vector3(2.4f, 3.6f, 2.4f), sutStone, dungeonWall, w1, false);
            StoneWall("Pillar_Sut_4", new Vector3(6.2f, 1.8f, 18.0f), new Vector3(2.4f, 3.6f, 2.4f), sutStone, dungeonWall, w1, false);
            // Two halls: the watched central arch, or the cracked flank wall with [F]
            MakeArch(new Vector3(0f, 1.8f, 12.9f), 5.8f, 3.6f, sutStone, w1);
            StoneWall("HallWall_W", new Vector3(-8.4f, 1.8f, 12.9f), new Vector3(10.0f, 3.6f, 1.0f), dungeonWall, sutStone, w1);
            StoneWall("HallWall_E", new Vector3(5.1f, 1.8f, 12.9f), new Vector3(3.4f, 3.6f, 1.0f), dungeonWall, sutStone, w1, false);
            // Side room for the key, open only to the south
            StoneWall("KeyRoomWall", new Vector3(-5.4f, 1.8f, 25.8f), new Vector3(0.9f, 3.6f, 5.2f), dungeonWall, sutStone, w1, false);
            MakeLoreTablet("SutKalesiTablet", new Vector3(-6.2f, 0f, 4.9f), "[E] Güneş Saati Yazıtını Oku",
                "\"Yüz yılda bir bu şafakta, Eğri Minare'nin gölgesi Kayıp Kapı'yı açar. Süt Kalesi'nin 1. anahtarı sarnıcın kuzeybatısındadır.\"", w1);

            // Era-shift flank wall (sağlam duvar <-> yıkık harabe geçit)
            MakeEraSwitchWall("ZindanEraShortcut", new Vector3(10.1f, 1.8f, 12.9f), new Vector3(6.6f, 3.6f, 1.0f), sutStone, dungeonFloor, w1);

            MakeStoneCistern("CisternPool", new Vector3(0f, 0f, 7.0f), 3.6f, 3.0f, 0.48f, sutStone, dungeonWall, water, w1, false);

            MakeBarrelCluster(new Vector3(-10.2f, 0f, 9.5f), w1, true, "Fıçılara Saklan");
            MakeBarrelCluster(new Vector3(12.0f, 0f, 6.8f), w1, true, "Çuvallara Saklan");
            Box("Crate_1", new Vector3(-1.8f, 0.85f, 19.6f), new Vector3(2.0f, 1.7f, 1.8f), crateWood, w1);

            MakeTorch(new Vector3(-2.6f, 2.4f, -2.2f), w1, true);
            MakeTorch(new Vector3(7.6f, 2.4f, -2.2f), w1, false);
            MakeTorch(new Vector3(-13.1f, 2.5f, 17.0f), w1, true);
            MakeTorch(new Vector3(13.1f, 2.5f, 8.8f), w1, true);
            MakeTorch(new Vector3(3.6f, 2.5f, 27.6f), w1, true);

            MakePlayer(new Vector3(0f, 0.1f, -4.2f), false);
            MakeGuard("Guard_Zindan_1", new Vector3(-8f, 0f, 9f), new[] {
                new Vector3(-8.4f, 0f, 10.8f), new Vector3(8.4f, 0f, 10.8f), new Vector3(8.4f, 0f, 3.5f), new Vector3(-8.4f, 0f, 3.5f)
            }, 2.4f, 6.8f);
            MakeGuard("Guard_Zindan_2", new Vector3(9f, 0f, 22f), new[] {
                new Vector3(9f, 0f, 22f), new Vector3(-9f, 0f, 22f), new Vector3(-9f, 0f, 15f), new Vector3(9f, 0f, 15f), new Vector3(-9f, 0f, 15f), new Vector3(-9f, 0f, 22f)
            }, 2.6f, 7.0f);

            MakeKey(new Vector3(-9.2f, 1.0f, 24.5f), 1);
            MakeDoor("Door_To_KaleIci", new Vector3(0f, 0f, 28.2f), 1, "1. Anahtar'ı bulmadan İç Kale kapısı açılmaz!", w1);
            MountTorches();
            EditorSceneManager.SaveScene(s1, "Assets/_Project/Scenes/01_Zindan.unity");

            // ==================== SCENE 02: Kale İçi ====================
            var s2 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(false);
            var w2 = new GameObject("World").transform;
            Box("Floor", new Vector3(0f, -0.5f, 12f), new Vector3(32f, 1f, 40f), courtFloor, w2);
            StoneWall("Wall_S", new Vector3(0f, 2.2f, -8f), new Vector3(32f, 4.4f, 1.4f), sutStone, dungeonWall, w2);
            StoneWall("Wall_N", new Vector3(0f, 2.2f, 32f), new Vector3(32f, 4.4f, 1.4f), sutStone, dungeonWall, w2);
            StoneWall("Wall_W", new Vector3(-16f, 2.2f, 12f), new Vector3(1.4f, 4.4f, 40f), sutStone, dungeonWall, w2);
            StoneWall("Wall_E", new Vector3(16f, 2.2f, 12f), new Vector3(1.4f, 4.4f, 40f), sutStone, dungeonWall, w2);
            MakeCrenellations(new Vector3(-14f, 4.8f, 32f), new Vector3(14f, 4.8f, 32f), 4.8f, 9, sutStone, w2);

            Box("Ambar_1", new Vector3(-7.8f, 1.3f, 2.5f), new Vector3(5.2f, 2.6f, 2.8f), crateWood, w2);
            Box("Ambar_Roof", new Vector3(-7.8f, 2.725f, 2.5f), new Vector3(6.2f, 0.25f, 3.8f), hay, w2);
            Box("Ambar1_Post_FL", new Vector3(-10.55f, 1.3f, 0.90f), new Vector3(0.24f, 2.6f, 0.24f), woodDark, w2);
            Box("Ambar1_Post_FR", new Vector3(-5.05f, 1.3f, 0.90f), new Vector3(0.24f, 2.6f, 0.24f), woodDark, w2);
            Box("Ambar1_Post_BL", new Vector3(-10.55f, 1.3f, 4.10f), new Vector3(0.24f, 2.6f, 0.24f), woodDark, w2);
            Box("Ambar1_Post_BR", new Vector3(-5.05f, 1.3f, 4.10f), new Vector3(0.24f, 2.6f, 0.24f), woodDark, w2);
            Box("Ambar_2", new Vector3(7.5f, 1.3f, 4.0f), new Vector3(4.8f, 2.6f, 2.6f), crateWood, w2);
            Box("Ambar2_Roof", new Vector3(7.5f, 2.725f, 4.0f), new Vector3(5.6f, 0.25f, 3.4f), hay, w2);

            // Middle courtyard wall with Era-shift center shortcut!
            // Spans the yard: open the blue-cracked arch with [F], or take the long guarded way round the west end
            StoneWall("InnerWall_L", new Vector3(-7.0f, 1.8f, 12.0f), new Vector3(9.8f, 3.6f, 1.6f), sutStone, dungeonWall, w2, false);
            MakeEraSwitchWall("AvluEraArch", new Vector3(0f, 1.8f, 12.0f), new Vector3(4.2f, 3.6f, 1.5f), sutStone, courtFloor, w2);
            StoneWall("InnerWall_R", new Vector3(8.7f, 1.8f, 12.0f), new Vector3(13.2f, 3.6f, 1.6f), sutStone, dungeonWall, w2, false);
            MakeLoreTablet("ZamanTasi", new Vector3(3.4f, 0f, 10.8f), "[E] Çatlak Duvarı İncele",
                "Duvardaki mavi çatlak titreşiyor... [F] ile Zaman Çırası'nı yak, duvarın bugünkü yıkığından geç!", w2);

            MakeStoneCistern("CourtyardCistern", new Vector3(5.6f, 0f, 18.8f), 2.6f, 2.6f, 0.68f, sutStone, dungeonWall, water, w2, true);

            // Gate wall + lever puzzle (Issue #5 fixed: walls seal both sides from x=-15.4 to x=+15.4!)
            StoneWall("GateWall_W", new Vector3(-8.9f, 2.0f, 26.8f), new Vector3(13.0f, 4.0f, 1.2f), sutStone, dungeonWall, w2);
            StoneWall("GateWall_E", new Vector3(8.9f, 2.0f, 26.8f), new Vector3(13.0f, 4.0f, 1.2f), sutStone, dungeonWall, w2);
            MakeArch(new Vector3(0f, 1.9f, 26.8f), 4.8f, 3.8f, sutStone, w2);

            var innerGate = new GameObject("MeterisInnerBarrier");
            innerGate.transform.SetParent(w2, false);
            MakeIronBars(new Vector3(0f, 0f, 26.8f), 4.8f, 3.4f, innerGate.transform, "InnerBars");
            MakeLever("CourtyardLever", new Vector3(-13.8f, 0f, 16.5f), innerGate, "[E] Saat Kulesi Şalterini İndir",
                "Saat kulesinin çarkları döndü! Meteris parmaklığı açıldı — 2. anahtarı al.", w2, -90f);

            // Milk-mortar crack bypass on East GateWall as Harput alternative
            MakeMilkPassage("MilkCrack_Avlu", new Vector3(8.5f, 0f, 26.8f), new Vector3(8.5f, 0.1f, 24.8f), new Vector3(8.5f, 0.1f, 28.6f), w2);

            MakeBarrelCluster(new Vector3(-12.5f, 0f, 6.5f), w2, true, "Ambar Fıçılarına Saklan");
            MakeBarrelCluster(new Vector3(12.2f, 0f, 9.0f), w2, true, "Ot Çuvallarına Saklan");
            MakeBarrelCluster(new Vector3(-1.5f, 0f, 18.0f), w2, true, "Sandık Arkasına Saklan");
            MakeBanner(new Vector3(-5.5f, 0f, 30.8f), w2, 0f);
            MakeBanner(new Vector3(5.5f, 0f, 30.8f), w2, 0f);

            MakeTorch(new Vector3(-12.2f, 2.5f, 1f), w2, true);
            MakeTorch(new Vector3(12.2f, 2.5f, 1f), w2, true);
            MakeTorch(new Vector3(-12.2f, 2.5f, 22f), w2, true);
            MakeTorch(new Vector3(12.2f, 2.5f, 22f), w2, true);
            MakeTorch(new Vector3(3.6f, 2.5f, 30.6f), w2, true);

            MakePlayer(new Vector3(0f, 0.1f, -2.5f), false);
            MakeGuard("Guard_Avlu_1", new Vector3(-10f, 0f, 8.2f), new[] { new Vector3(-10.4f, 0f, 8.6f), new Vector3(10.4f, 0f, 8.6f) }, 2.7f, 7.6f);
            MakeGuard("Guard_Avlu_2", new Vector3(9f, 0f, 20f), new[] { new Vector3(11f, 0f, 22f), new Vector3(-10f, 0f, 22f), new Vector3(-10f, 0f, 15.5f), new Vector3(11f, 0f, 15.5f) }, 2.9f, 7.5f);
            MakeGuard("Guard_Avlu_Lookout", new Vector3(0f, 0f, 29.2f), new[] { new Vector3(0f, 0f, 29.2f) }, 0f, 7.8f, true, 180f);

            MakeKey(new Vector3(12.2f, 1.0f, 24.5f), 2);
            MakeDoor("Door_Meteris", new Vector3(0f, 0f, 31.1f), 2, "Meteris Kapısı kilitli! 2. Anahtar'ı bul.", w2);
            MountTorches();
            EditorSceneManager.SaveScene(s2, "Assets/_Project/Scenes/02_KaleIci.unity");

            // ==================== SCENE 03: Surlar ====================
            var s3 = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLighting(true);
            var w3 = new GameObject("World").transform;
            Box("RampartDeck", new Vector3(0f, -0.5f, 14f), new Vector3(18f, 1f, 44f), sutStone, w3);
            Box("CastleFoundation", new Vector3(0f, -5.5f, 14f), new Vector3(20f, 9f, 46f), dungeonWall, w3);
            Box("ValleyCliff_W", new Vector3(-26f, -8.5f, 16f), new Vector3(26f, 8f, 58f), Mat("DistantHill", new Color(0.38f, 0.33f, 0.31f), null, 0.02f), w3, new Vector3(0f, 8f, 0f), 0f);
            Box("ValleyCliff_E", new Vector3(31f, -6.0f, 18f), new Vector3(28f, 10f, 64f), Mat("DistantHill", new Color(0.38f, 0.33f, 0.31f), null, 0.02f), w3, new Vector3(0f, -6f, 0f), 0f);
            MakeHills(w3, new Vector4(-34f, -8f, 66f, 58f), new Vector4(4f, -9f, 78f, 66f), new Vector4(44f, -8f, 68f, 60f), new Vector4(-62f, -8f, 38f, 50f), new Vector4(70f, -8f, 40f, 52f));

            StoneWall("Parapet_W", new Vector3(-9f, 1.1f, 14f), new Vector3(1.3f, 2.2f, 44f), sutStone, dungeonWall, w3);
            StoneWall("Parapet_E", new Vector3(9f, 1.1f, 14f), new Vector3(1.3f, 2.2f, 44f), sutStone, dungeonWall, w3);
            StoneWall("Parapet_S", new Vector3(0f, 2.2f, -8f), new Vector3(18f, 4.4f, 1.3f), sutStone, dungeonWall, w3, false);
            StoneWall("Parapet_N", new Vector3(0f, 1.6f, 36f), new Vector3(18f, 3.2f, 1.3f), sutStone, dungeonWall, w3, false);
            MakeCrenellations(new Vector3(-9f, 2.65f, -6f), new Vector3(-9f, 2.65f, 34f), 2.65f, 12, sutStone, w3);
            MakeCrenellations(new Vector3(9f, 2.65f, -6f), new Vector3(9f, 2.65f, 34f), 2.65f, 12, sutStone, w3);

            // Tall shadow-casting battlement covers
            StoneWall("Cover_Shade_1", new Vector3(-4.2f, 1.6f, 0.5f), new Vector3(3.4f, 3.2f, 2.2f), dungeonWall, sutStone, w3, false);
            StoneWall("Cover_Shade_2", new Vector3(4.2f, 1.6f, 9.0f), new Vector3(3.4f, 3.2f, 2.2f), dungeonWall, sutStone, w3, false);
            MakeEraSwitchWall("SurEraCover", new Vector3(-4.0f, 1.6f, 17.5f), new Vector3(4.4f, 3.2f, 1.6f), dungeonWall, courtFloor, w3);
            // Gatehouse across the wall walk: lower the lever, or slip through the cracked wall with [F]
            StoneWall("GateHouse_W", new Vector3(-7.3f, 1.6f, 17.5f), new Vector3(2.2f, 3.2f, 1.6f), dungeonWall, sutStone, w3, false);
            StoneWall("GateHouse_M", new Vector3(-0.35f, 1.6f, 17.5f), new Vector3(2.9f, 3.2f, 1.6f), dungeonWall, sutStone, w3, false);
            StoneWall("GateHouse_E", new Vector3(6.75f, 1.6f, 17.5f), new Vector3(3.3f, 3.2f, 1.6f), dungeonWall, sutStone, w3, false);
            MakeArch(new Vector3(3.1f, 1.6f, 17.5f), 3.6f, 3.2f, sutStone, w3);
            var surGate = new GameObject("SurGateBarrier");
            surGate.transform.SetParent(w3, false);
            MakeIronBars(new Vector3(3.1f, 0f, 17.5f), 2.5f, 3.0f, surGate.transform, "SurBars");
            MakeLever("SurLever", new Vector3(7.4f, 0f, 11.6f), surGate, "[E] Burç Kapısının Şalterini İndir",
                "Zincirler gıcırdadı, burç kapısı açıldı! Eğri Minare'nin gölgesinde kalırsan zor görülürsün.", w3, 90f);
            StoneWall("Cover_Shade_4", new Vector3(3.8f, 1.6f, 26.0f), new Vector3(3.4f, 3.2f, 2.2f), dungeonWall, sutStone, w3, false);

            Box("Tower_Belek", new Vector3(7.2f, 3.4f, 30f), new Vector3(4.2f, 6.8f, 4.2f), sutStone, w3);
            MakeBanner(new Vector3(7.2f, 5.4f, 27.85f), w3, 0f, true);
            MakeBelekGaziSilhouette(new Vector3(7.0f, 6.8f, 29.8f), 205f, w3);

            // Iconic Eğri Minare (giant sundial always visible on horizon, STRICTLY non-enterable & zero combat!)
            MakeEgriMinare(new Vector3(26f, -0.5f, 26f), 0.92f, w3, false);

            // Live sweeping sundial shadow beam from Eğri Minare across the Lost Gate!
            var beamPivot = new GameObject("EgriMinare_SundialShadow");
            beamPivot.transform.SetParent(w3, false);
            beamPivot.transform.position = new Vector3(24f, 0.08f, 26f);
            var beamMat = new Material(_unlit != null ? _unlit : Shader.Find("Sprites/Default"));
            beamMat.SetFloat("_Surface", 1f);
            beamMat.SetFloat("_Blend", 0f);
            beamMat.SetOverrideTag("RenderType", "Transparent");
            beamMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            beamMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            beamMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            beamMat.SetInt("_ZWrite", 0);
            beamMat.renderQueue = 3000;
            beamMat.SetColor("_BaseColor", new Color(0.10f, 0.14f, 0.28f, 0.42f));
            AssetDatabase.CreateAsset(beamMat, "Assets/_Project/Materials/SundialShadowBeam.mat");
            var beamQuad = Box("ShadowStrip", new Vector3(-24f, 0f, 0f), new Vector3(18.5f, 0.04f, 2.8f), beamMat, beamPivot.transform, default, 0f);
            beamQuad.transform.localPosition = new Vector3(-25.2f, 0f, 0f);
            Object.DestroyImmediate(beamQuad.GetComponent<Collider>());
            var beamComp = beamPivot.AddComponent<SundialShadowBeam>();
            beamComp.beamRenderer = beamQuad.GetComponent<Renderer>();

            MakeBarrelCluster(new Vector3(-6.4f, 0f, 11.5f), w3, true, "Burç Siperine Saklan");
            MakeBarrelCluster(new Vector3(6.4f, 0f, 19.5f), w3, true, "Fıçılara Saklan");

            MakeTorch(new Vector3(-7.4f, 1.75f, 10f), w3, true);
            MakeTorch(new Vector3(7.4f, 1.75f, 22f), w3, true);
            MakeTorch(new Vector3(-5.0f, 2.5f, 34f), w3, true);
            MakeTorch(new Vector3(5.0f, 2.5f, 34f), w3, true);

            // Sundial secret inscription near the Lost Gate
            MakeLoreTablet("FiratRaftHint", new Vector3(-6.2f, 0f, 33.2f), "[E] Kayıp Kapı Sırrını Oku",
                "\"Eğri Minare'nin gölgesi tam bu şafakta kilide düşer. 3 anahtarla geç — yoksa yüz yıl daha kapanır!\"", w3);

            MakePlayer(new Vector3(0f, 0.1f, -4.0f), true);
            MakeGuard("Guard_Sur_1", new Vector3(0f, 0f, 4.5f), new[] { new Vector3(-6.2f, 0f, 4.5f), new Vector3(6.2f, 0f, 4.5f) }, 3.0f, 8.0f, false, 0f, 1.35f);
            MakeGuard("Guard_Sur_2", new Vector3(-5f, 0f, 13.5f), new[] { new Vector3(-6f, 0f, 13.5f), new Vector3(6f, 0f, 13.5f) }, 3.1f, 8.2f, false, 0f, 1.35f);
            MakeGuard("Guard_Sur_3", new Vector3(-5f, 0f, 28f), new[] { new Vector3(-6f, 0f, 29f), new Vector3(1.4f, 0f, 29f), new Vector3(1.4f, 0f, 21.5f), new Vector3(-6f, 0f, 21.5f) }, 3.2f, 8.2f, false, 0f, 1.35f);

            MakeKey(new Vector3(-6.2f, 1.0f, 25.0f), 3);
            MakeDoor("ExitGate_Harput", new Vector3(0f, 0f, 35.1f), 3, "Kayıp Kapı kilitli! 3. Anahtar'ı al.", w3);
            MountTorches();
            EditorSceneManager.SaveScene(s3, "Assets/_Project/Scenes/03_Surlar.unity");

            BuildGarden();
            BuildFinale();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/_Project/Scenes/00_MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/01_Zindan.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/02_KaleIci.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/03_Surlar.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/04_KaleBahcesi.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/05_Final.unity", true),
            };

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_MainMenu.unity");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
#endif
