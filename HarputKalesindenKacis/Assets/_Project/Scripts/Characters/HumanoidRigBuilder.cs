using UnityEngine;
using Ring = HarputEscape.SmoothMeshLib.Ring;

namespace HarputEscape
{
    /// <summary>
    /// Builds the game's characters from procedural parts: the hooded fugitive, Artuklu guards, Belek Gazi and the old master.
    /// All sizes are metres at scale 1; pivots match what CharacterAnimator drives.
    /// </summary>
    public static class HumanoidRigBuilder
    {
        private const float Thigh = 0.38f, Shin = 0.38f, Ankle = 0.085f;

        // ---------------------------------------------------------------- helpers
        private static Transform Pivot(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, Vector3 localEuler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static GameObject Mesh(string name, Mesh mesh, Transform parent, Material mat, Vector3 pos = default, Vector3 euler = default, float scale = 1f)
            => SmoothMeshLib.CreateMeshPart(name, mesh, parent, pos, euler, Vector3.one * scale, mat);

        private static Material QuickMat(Color color, float smoothness, float metallic = 0f, Color? glow = null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (glow.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", glow.Value);
            }
            return m;
        }

        // ---------------------------------------------------------------- shared body parts
        private static Mesh TorsoMesh() => SmoothMeshLib.BuildLathe("TorsoV3", new[]
        {
            new Vector3(-0.12f, 0.160f, 0.115f), new Vector3(-0.02f, 0.158f, 0.112f), new Vector3(0.08f, 0.175f, 0.122f),
            new Vector3(0.18f, 0.205f, 0.136f), new Vector3(0.27f, 0.224f, 0.140f), new Vector3(0.34f, 0.215f, 0.128f),
            new Vector3(0.40f, 0.150f, 0.105f), new Vector3(0.44f, 0.078f, 0.080f), new Vector3(0.49f, 0.060f, 0.064f),
        }, 22);

        private static Mesh HeadMesh() => SmoothMeshLib.BuildLathe("HeadV3", new[]
        {
            new Vector3(-0.125f, 0.030f, 0.040f), new Vector3(-0.110f, 0.055f, 0.068f), new Vector3(-0.075f, 0.082f, 0.096f),
            new Vector3(-0.030f, 0.100f, 0.114f), new Vector3(0.020f, 0.109f, 0.122f), new Vector3(0.070f, 0.112f, 0.126f),
            new Vector3(0.115f, 0.104f, 0.118f), new Vector3(0.150f, 0.080f, 0.092f), new Vector3(0.172f, 0.045f, 0.052f), new Vector3(0.180f, 0.008f, 0.010f),
        }, 22);

        private static Mesh Limb(string key, float len, float top, float bulge, float end) => SmoothMeshLib.BuildLathe(key, new[]
        {
            new Vector3(-len - 0.012f, end * 0.55f, end * 0.55f), new Vector3(-len, end, end), new Vector3(-len * 0.78f, Mathf.Lerp(bulge, end, 0.62f), Mathf.Lerp(bulge, end, 0.62f)),
            new Vector3(-len * 0.45f, bulge, bulge * 1.05f), new Vector3(-len * 0.18f, Mathf.Lerp(top, bulge, 0.5f) * 1.02f, Mathf.Lerp(top, bulge, 0.5f) * 1.05f),
            new Vector3(0f, top, top), new Vector3(top * 0.55f, top * 0.80f, top * 0.80f), new Vector3(top * 0.95f, top * 0.25f, top * 0.25f),
        }, 16);

        private static void Face(Transform head, Material skin, Material hair, Material eyeWhite, Material pupil, bool longBeard)
        {
            Mesh("HeadMesh", HeadMesh(), head, skin, new Vector3(0f, 0.125f, 0.005f));
            Part("Nose", PrimitiveType.Sphere, head, new Vector3(0f, 0.125f, 0.130f), new Vector3(0.030f, 0.060f, 0.044f), skin, new Vector3(-14f, 0f, 0f));
            Part("NoseTip", PrimitiveType.Sphere, head, new Vector3(0f, 0.103f, 0.139f), new Vector3(0.037f, 0.027f, 0.032f), skin);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Eye", PrimitiveType.Sphere, head, new Vector3(0.043f * side, 0.150f, 0.112f), new Vector3(0.034f, 0.020f, 0.020f), eyeWhite, new Vector3(0f, 18f * side, 0f));
                Part("Pupil", PrimitiveType.Sphere, head, new Vector3(0.042f * side, 0.150f, 0.1205f), new Vector3(0.015f, 0.016f, 0.008f), pupil);
                Part("Brow", PrimitiveType.Capsule, head, new Vector3(0.045f * side, 0.172f, 0.115f), new Vector3(0.013f, 0.026f, 0.015f), hair, new Vector3(0f, 0f, (90f - 9f) * side));
                Part("Moustache", PrimitiveType.Capsule, head, new Vector3(0.026f * side, 0.083f, 0.122f), new Vector3(0.018f, 0.030f, 0.020f), hair, new Vector3(0f, 0f, (90f - 24f) * -side));
            }
            Part("Mouth", PrimitiveType.Sphere, head, new Vector3(0f, 0.069f, 0.112f), new Vector3(0.040f, 0.010f, 0.014f), pupil);
            // Beard wraps the jaw, open at the mouth
            float drop = longBeard ? 0.15f : 0.035f;
            Mesh("Beard", SmoothMeshLib.BuildLathe(longBeard ? "BeardLongV3" : "BeardShortV3", new[]
            {
                new Vector3(-0.045f - drop, 0.012f, 0.012f), new Vector3(-0.030f - drop * 0.8f, 0.040f, 0.032f), new Vector3(-0.012f - drop * 0.35f, 0.070f, 0.060f),
                new Vector3(0.018f, 0.088f, 0.080f), new Vector3(0.045f, 0.086f, 0.078f), new Vector3(0.060f, 0.070f, 0.060f),
            }, 18), head, hair, new Vector3(0f, 0.010f, longBeard ? 0.066f : 0.040f), new Vector3(longBeard ? -14f : 0f, 0f, 0f));
        }

        private static void Hand(Transform fore, Material skin, float y, int side)
        {
            Part("Palm", PrimitiveType.Sphere, fore, new Vector3(0f, y - 0.035f, 0.004f), new Vector3(0.052f, 0.090f, 0.078f), skin);
            Part("Fingers", PrimitiveType.Capsule, fore, new Vector3(0.004f * -side, y - 0.080f, 0.020f), new Vector3(0.044f, 0.036f, 0.060f), skin, new Vector3(-32f, 0f, 0f));
            Part("Thumb", PrimitiveType.Capsule, fore, new Vector3(-0.012f * side, y - 0.040f, 0.046f), new Vector3(0.022f, 0.026f, 0.022f), skin, new Vector3(-30f, 0f, 0f));
        }

        private static void Arm(string name, Transform torso, int side, float shoulder, Material sleeve, Material cuff, Material skin, out Transform upper, out Transform fore)
        {
            upper = Pivot(name, torso, new Vector3(shoulder * side, 0.325f, 0f));
            Mesh("Upper", Limb("ArmUpperV3", 0.27f, 0.066f, 0.062f, 0.050f), upper, sleeve);
            fore = Pivot("Forearm", upper, new Vector3(0f, -0.27f, 0f));
            Mesh("Fore", Limb("ArmForeV3", 0.24f, 0.050f, 0.051f, 0.036f), fore, sleeve);
            Mesh("Cuff", SmoothMeshLib.BuildLathe("CuffV3", new[]
            {
                new Vector3(-0.245f, 0.036f, 0.038f), new Vector3(-0.235f, 0.043f, 0.045f), new Vector3(-0.15f, 0.051f, 0.053f), new Vector3(-0.10f, 0.057f, 0.059f), new Vector3(-0.092f, 0.050f, 0.052f),
            }, 16), fore, cuff);
            Hand(fore, skin, -0.245f, side);
        }

        private static void Leg(string name, Transform hips, int side, Material trouser, Material boot, Material trim, out Transform thigh, out Transform shin, out Transform foot)
        {
            thigh = Pivot(name, hips, new Vector3(0.095f * side, -0.04f, 0f));
            Mesh("Thigh", Limb("ThighV3", Thigh, 0.090f, 0.083f, 0.060f), thigh, trouser);
            shin = Pivot("Shin", thigh, new Vector3(0f, -Thigh, 0f));
            Mesh("Calf", Limb("CalfV3", Shin, 0.061f, 0.062f, 0.042f), shin, trouser);
            Mesh("BootShaft", SmoothMeshLib.BuildLathe("BootShaftV3", new[]
            {
                new Vector3(-0.395f, 0.046f, 0.052f), new Vector3(-0.33f, 0.049f, 0.054f), new Vector3(-0.24f, 0.062f, 0.066f),
                new Vector3(-0.15f, 0.071f, 0.075f), new Vector3(-0.115f, 0.075f, 0.079f), new Vector3(-0.108f, 0.060f, 0.064f),
            }, 16), shin, boot);
            Part("BootStrap", PrimitiveType.Cylinder, shin, new Vector3(0f, -0.150f, 0f), new Vector3(0.150f, 0.010f, 0.158f), trim);
            foot = Pivot("Foot", shin, new Vector3(0f, -Shin, 0f));
            Mesh("Shoe", SmoothMeshLib.Shoe(), foot, boot, new Vector3(0f, -0.040f, 0f), new Vector3(90f, 0f, 0f));
        }

        private static MeshFilter Skirt(string key, Transform hips, float length, float flare, float slit, Material mat)
        {
            var go = Mesh("Skirt", SmoothMeshLib.Shell(key, new[]
            {
                new Ring(-length, 0.180f + flare, 0.140f + flare, 0f, slit), new Ring(-length * 0.72f, 0.180f + flare * 0.80f, 0.138f + flare * 0.80f, 0f, slit * 0.9f),
                new Ring(-length * 0.42f, 0.182f + flare * 0.50f, 0.138f + flare * 0.50f, 0f, slit * 0.6f), new Ring(-length * 0.12f, 0.180f + flare * 0.22f, 0.135f + flare * 0.22f, 0f, slit * 0.25f),
                new Ring(0.07f, 0.172f, 0.124f), new Ring(0.155f, 0.165f, 0.118f),
            }, 0.012f, 30), hips, mat);
            return go.GetComponent<MeshFilter>();
        }

        private static CharacterAnimator Body(Transform root, float s, Material torsoMat, out Transform rig, out Transform hips, out Transform torso, out Transform head)
        {
            var anim = root.gameObject.AddComponent<CharacterAnimator>();
            rig = Pivot("Rig", root, Vector3.zero);
            rig.localScale = Vector3.one * s;
            hips = Pivot("Hips", rig, new Vector3(0f, 0.04f + Thigh + Shin + Ankle, 0f));
            torso = Pivot("Torso", hips, new Vector3(0f, 0.16f, 0f));
            Mesh("TorsoMesh", TorsoMesh(), torso, torsoMat);
            head = Pivot("Head", torso, new Vector3(0f, 0.47f, 0.005f));
            anim.hips = hips; anim.torso = torso; anim.head = head;
            return anim;
        }

        // ---------------------------------------------------------------- the fugitive
        public static CharacterAnimator BuildPlayer(Transform root, Material tunicMat, Material cloakMat, Material skinMat, Material leatherMat, Material ironMat)
        {
            var linen = QuickMat(new Color(0.47f, 0.39f, 0.29f), 0.10f);
            var cloak = QuickMat(new Color(0.12f, 0.20f, 0.33f), 0.12f);
            var cloakTrim = QuickMat(new Color(0.55f, 0.43f, 0.22f), 0.20f);
            var trouser = QuickMat(new Color(0.20f, 0.18f, 0.17f), 0.08f);
            var leather = QuickMat(new Color(0.25f, 0.15f, 0.09f), 0.32f);
            var skin = QuickMat(new Color(0.78f, 0.58f, 0.44f), 0.22f);
            var hair = QuickMat(new Color(0.13f, 0.09f, 0.06f), 0.18f);
            var white = QuickMat(new Color(0.90f, 0.88f, 0.84f), 0.5f);
            var dark = QuickMat(new Color(0.07f, 0.05f, 0.05f), 0.6f);
            var iron = QuickMat(new Color(0.30f, 0.30f, 0.33f), 0.5f, 0.45f);
            var brass = QuickMat(new Color(0.84f, 0.62f, 0.22f), 0.55f, 0.35f, new Color(0.30f, 0.19f, 0.03f));

            var anim = Body(root, 1.0f, linen, out _, out var hips, out var torso, out var head);
            anim.skirt = Skirt("SkirtTunicV3", hips, 0.33f, 0.055f, 9f, linen);

            // Belt, buckle, pouch, flask, diagonal strap
            Part("Belt", PrimitiveType.Cylinder, torso, new Vector3(0f, -0.03f, 0f), new Vector3(0.345f, 0.026f, 0.250f), leather);
            Part("Buckle", PrimitiveType.Cube, torso, new Vector3(0f, -0.03f, 0.125f), new Vector3(0.052f, 0.046f, 0.012f), brass);
            Part("Pouch", PrimitiveType.Sphere, torso, new Vector3(-0.155f, -0.085f, 0.055f), new Vector3(0.085f, 0.115f, 0.080f), leather);
            Part("PouchFlap", PrimitiveType.Sphere, torso, new Vector3(-0.160f, -0.060f, 0.060f), new Vector3(0.090f, 0.060f, 0.086f), trouser);

            // One continuous shoulder mantle instead of separate balls, with a stitched hem
            Mesh("Mantle", SmoothMeshLib.Shell("MantleV4", new[]
            {
                new Ring(0.180f, 0.345f, 0.205f), new Ring(0.255f, 0.343f, 0.200f), new Ring(0.335f, 0.322f, 0.188f), new Ring(0.392f, 0.245f, 0.162f),
                new Ring(0.435f, 0.150f, 0.130f), new Ring(0.480f, 0.118f, 0.118f),
            }, 0.014f), torso, cloak);
            Mesh("MantleHem", SmoothMeshLib.Shell("MantleHemV4", new[] { new Ring(0.174f, 0.349f, 0.209f), new Ring(0.196f, 0.350f, 0.209f) }, 0.018f), torso, cloakTrim);
            Part("Clasp", PrimitiveType.Sphere, torso, new Vector3(0f, 0.400f, 0.158f), new Vector3(0.050f, 0.050f, 0.024f), brass);

            var cape = Pivot("CapePivot", torso, new Vector3(0f, 0.350f, -0.135f));
            anim.cape = cape;
            anim.capeMeshFilter = Mesh("CapeCloth", SmoothMeshLib.BuildDynamicCape(0.42f, 0.66f, 0.97f, 12, 9), cape, cloak).GetComponent<MeshFilter>();

            Face(head, skin, hair, white, dark, false);
            Mesh("Hood", SmoothMeshLib.Shell("HoodV4", new[]
            {
                new Ring(-0.040f, 0.150f, 0.140f, -0.005f, 16f), new Ring(0.025f, 0.140f, 0.150f, -0.008f, 40f), new Ring(0.095f, 0.143f, 0.162f, -0.012f, 50f),
                new Ring(0.170f, 0.146f, 0.172f, -0.008f, 46f), new Ring(0.222f, 0.138f, 0.170f, -0.006f, 26f), new Ring(0.284f, 0.108f, 0.138f, -0.018f, 0f),
                new Ring(0.325f, 0.066f, 0.085f, -0.044f, 0f), new Ring(0.342f, 0.026f, 0.036f, -0.070f, 0f), new Ring(0.346f, 0.004f, 0.005f, -0.082f, 0f),
            }, 0.016f, 32), head, cloak);

            for (int side = -1; side <= 1; side += 2)
            {
                Arm(side < 0 ? "LeftArm" : "RightArm", torso, side, 0.225f, linen, leather, skin, out var up, out var fore);
                Part("Shackle", PrimitiveType.Cylinder, fore, new Vector3(0f, -0.215f, 0f), new Vector3(0.104f, 0.016f, 0.108f), iron);
                Part("ChainLink1", PrimitiveType.Cube, fore, new Vector3(0.052f * side, -0.245f, 0f), new Vector3(0.010f, 0.042f, 0.022f), iron);
                Part("ChainLink2", PrimitiveType.Cube, fore, new Vector3(0.054f * side, -0.282f, 0f), new Vector3(0.022f, 0.042f, 0.010f), iron);
                Leg(side < 0 ? "LeftLeg" : "RightLeg", hips, side, trouser, leather, cloakTrim, out var th, out var sh, out var ft);
                if (side < 0) { anim.leftArm = up; anim.leftForearm = fore; anim.leftLeg = th; anim.leftShin = sh; anim.leftFoot = ft; }
                else { anim.rightArm = up; anim.rightForearm = fore; anim.rightLeg = th; anim.rightShin = sh; anim.rightFoot = ft; }
            }

            // The collected keys hang from the belt and swing while running
            var ring = Pivot("KeyRing", hips, new Vector3(0.190f, 0.115f, 0.060f));
            anim.keyRing = ring;
            anim.keyVisuals = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var k = Pivot($"BeltKey_{i + 1}", ring, Vector3.zero);
                k.localRotation = Quaternion.Euler((i - 1) * 17f, 90f, 0f);
                Part("Bow", PrimitiveType.Cylinder, k, new Vector3(0f, -0.030f, 0f), new Vector3(0.052f, 0.006f, 0.052f), brass, new Vector3(90f, 0f, 0f));
                Part("Stem", PrimitiveType.Cube, k, new Vector3(0f, -0.095f, 0f), new Vector3(0.013f, 0.095f, 0.011f), brass);
                Part("Bit", PrimitiveType.Cube, k, new Vector3(0.017f, -0.128f, 0f), new Vector3(0.028f, 0.026f, 0.010f), brass);
                k.gameObject.SetActive(false);
                anim.keyVisuals[i] = k.gameObject;
            }
            return anim;
        }

        // ---------------------------------------------------------------- guards & Belek Gazi
        public static CharacterAnimator BuildGuard(Transform root, Material armorMat, Material clothMat, Material bronzeMat, Material skinMat, Material woodMat, Material flameMat, bool isCommander = false)
        {
            var steel = isCommander ? QuickMat(new Color(0.17f, 0.17f, 0.20f), 0.55f, 0.35f) : QuickMat(new Color(0.42f, 0.41f, 0.40f), 0.45f, 0.35f);
            var kaftan = isCommander ? QuickMat(new Color(0.10f, 0.24f, 0.22f), 0.14f) : QuickMat(new Color(0.47f, 0.10f, 0.09f), 0.12f);
            var under = QuickMat(new Color(0.24f, 0.17f, 0.12f), 0.10f);
            var gold = QuickMat(new Color(0.80f, 0.58f, 0.22f), 0.55f, 0.35f);
            var mail = QuickMat(new Color(0.30f, 0.31f, 0.34f), 0.42f, 0.35f);
            var leather = QuickMat(new Color(0.20f, 0.12f, 0.07f), 0.30f);
            var wood = QuickMat(new Color(0.34f, 0.21f, 0.11f), 0.20f);
            var skin = QuickMat(new Color(0.74f, 0.54f, 0.40f), 0.22f);
            var hair = QuickMat(isCommander ? new Color(0.17f, 0.13f, 0.11f) : new Color(0.10f, 0.07f, 0.05f), 0.18f);
            var white = QuickMat(new Color(0.90f, 0.88f, 0.84f), 0.5f);
            var dark = QuickMat(new Color(0.06f, 0.05f, 0.05f), 0.6f);

            var anim = Body(root, isCommander ? 1.14f : 1.03f, kaftan, out _, out var hips, out var torso, out var head);
            anim.isGuard = true;
            anim.isCommander = isCommander;
            anim.skirt = isCommander
                ? Skirt("SkirtCommanderV3", hips, 0.56f, 0.085f, 8f, kaftan)
                : Skirt("SkirtGuardV3", hips, 0.44f, 0.070f, 8f, kaftan);

            // Lamellar cuirass: overlapping plate rows like Seljuk-Artuklu armour
            Mesh("Lamellar", SmoothMeshLib.Lamellar("LamellarCuirassV3", new[]
            {
                new Vector3(0.035f, 0.176f, 0.128f), new Vector3(0.100f, 0.192f, 0.139f), new Vector3(0.165f, 0.212f, 0.149f), new Vector3(0.230f, 0.228f, 0.154f), new Vector3(0.292f, 0.232f, 0.150f),
            }, 20, 0.078f), torso, steel);
            Mesh("LamellarHips", SmoothMeshLib.Lamellar("LamellarHipsV3", new[]
            {
                new Vector3(-0.115f, 0.214f, 0.170f), new Vector3(-0.050f, 0.204f, 0.160f), new Vector3(0.015f, 0.194f, 0.148f),
            }, 18, 0.078f), hips, steel);
            Part("Sash", PrimitiveType.Cylinder, torso, new Vector3(0f, -0.045f, 0f), new Vector3(0.385f, 0.034f, 0.285f), isCommander ? gold : leather);
            Part("Buckle", PrimitiveType.Cylinder, torso, new Vector3(0f, -0.045f, 0.143f), new Vector3(0.070f, 0.010f, 0.070f), gold, new Vector3(90f, 0f, 0f));

            Face(head, skin, hair, white, dark, isCommander);
            // Mail aventail with a face opening, then the pointed helmet
            Mesh("Aventail", SmoothMeshLib.Shell("AventailV3", new[]
            {
                new Ring(-0.090f, 0.205f, 0.180f, 0f, 14f), new Ring(-0.035f, 0.165f, 0.155f, 0f, 24f), new Ring(0.030f, 0.132f, 0.144f, 0f, 40f),
                new Ring(0.110f, 0.130f, 0.146f, 0f, 46f), new Ring(0.195f, 0.130f, 0.146f, 0f, 44f),
            }, 0.010f, 30), head, mail);
            Mesh("Helmet", SmoothMeshLib.BuildLathe("HelmetV3", new[]
            {
                new Vector3(0f, 0.140f, 0.156f), new Vector3(0.018f, 0.143f, 0.159f), new Vector3(0.030f, 0.136f, 0.151f), new Vector3(0.075f, 0.128f, 0.143f), new Vector3(0.120f, 0.106f, 0.119f),
                new Vector3(0.165f, 0.074f, 0.083f), new Vector3(0.205f, 0.042f, 0.046f), new Vector3(0.250f, 0.020f, 0.021f), new Vector3(0.300f, 0.009f, 0.009f), new Vector3(0.335f, 0.003f, 0.003f),
            }, 24), head, steel, new Vector3(0f, 0.180f, 0f));
            Mesh("HelmetBand", SmoothMeshLib.BuildLathe("HelmetBandV3", new[]
            {
                new Vector3(-0.006f, 0.136f, 0.152f), new Vector3(-0.004f, 0.146f, 0.162f), new Vector3(0.026f, 0.146f, 0.162f), new Vector3(0.030f, 0.136f, 0.152f),
            }, 24), head, gold, new Vector3(0f, 0.180f, 0f));
            Part("Nasal", PrimitiveType.Cube, head, new Vector3(0f, 0.150f, 0.158f), new Vector3(0.018f, 0.090f, 0.010f), gold);

            for (int side = -1; side <= 1; side += 2)
            {
                Arm(side < 0 ? "LeftArm" : "RightArm", torso, side, 0.245f, kaftan, leather, skin, out var up, out var fore);
                // Layered shoulder guard that moves with the arm
                Mesh("Pauldron", SmoothMeshLib.BuildLathe("PauldronV3", new[]
                {
                    new Vector3(-0.135f, 0.088f, 0.096f), new Vector3(-0.130f, 0.096f, 0.104f), new Vector3(-0.075f, 0.096f, 0.104f), new Vector3(-0.072f, 0.088f, 0.096f),
                    new Vector3(-0.015f, 0.090f, 0.098f), new Vector3(0.030f, 0.074f, 0.082f), new Vector3(0.062f, 0.042f, 0.048f), new Vector3(0.074f, 0.006f, 0.006f),
                }, 18), up, steel, new Vector3(0.012f * side, 0.012f, 0f), new Vector3(0f, 0f, 14f * side));
                Part("PauldronStud", PrimitiveType.Sphere, up, new Vector3(0.095f * side, -0.020f, 0f), new Vector3(0.026f, 0.040f, 0.040f), gold);
                Leg(side < 0 ? "LeftLeg" : "RightLeg", hips, side, under, leather, gold, out var th, out var sh, out var ft);
                if (side < 0) { anim.leftArm = up; anim.leftForearm = fore; anim.leftLeg = th; anim.leftShin = sh; anim.leftFoot = ft; }
                else { anim.rightArm = up; anim.rightForearm = fore; anim.rightLeg = th; anim.rightShin = sh; anim.rightFoot = ft; }
            }

            // Curved sword (kılıç) in its scabbard on the left hip
            var sword = Pivot("Scabbard", hips, new Vector3(-0.215f, 0.085f, 0.030f));
            sword.localRotation = Quaternion.Euler(28f, 0f, -5f);
            Part("Sheath1", PrimitiveType.Cube, sword, new Vector3(0f, -0.16f, 0f), new Vector3(0.022f, 0.34f, 0.050f), leather);
            Part("Sheath2", PrimitiveType.Cube, sword, new Vector3(0f, -0.43f, -0.028f), new Vector3(0.020f, 0.24f, 0.042f), leather, new Vector3(12f, 0f, 0f));
            Part("SheathTip", PrimitiveType.Cube, sword, new Vector3(0f, -0.555f, -0.058f), new Vector3(0.024f, 0.045f, 0.044f), gold, new Vector3(16f, 0f, 0f));
            Part("CrossGuard", PrimitiveType.Cube, sword, new Vector3(0f, 0.018f, 0f), new Vector3(0.026f, 0.020f, 0.130f), gold);
            Part("Grip", PrimitiveType.Capsule, sword, new Vector3(0f, 0.080f, 0.006f), new Vector3(0.030f, 0.056f, 0.034f), under, new Vector3(8f, 0f, 0f));

            if (isCommander)
            {
                // Turban wrapped round the helmet, fur collar, long cape
                var turban = QuickMat(new Color(0.86f, 0.82f, 0.72f), 0.08f);
                var fur = QuickMat(new Color(0.23f, 0.16f, 0.11f), 0.04f);
                var wrap = SmoothMeshLib.BuildLathe("TurbanV3", new[]
                {
                    new Vector3(-0.036f, 0.138f, 0.154f), new Vector3(-0.028f, 0.164f, 0.180f), new Vector3(0f, 0.176f, 0.192f), new Vector3(0.028f, 0.164f, 0.180f), new Vector3(0.036f, 0.132f, 0.148f),
                }, 24);
                Mesh("Turban1", wrap, head, turban, new Vector3(0f, 0.212f, -0.004f), new Vector3(-7f, 0f, 9f));
                Mesh("Turban2", wrap, head, turban, new Vector3(0f, 0.236f, -0.006f), new Vector3(-9f, 0f, -10f), 0.96f);
                Part("TurbanJewel", PrimitiveType.Sphere, head, new Vector3(0f, 0.235f, 0.186f), new Vector3(0.040f, 0.052f, 0.022f), gold);
                Mesh("FurCollar", SmoothMeshLib.Shell("FurCollarV3", new[]
                {
                    new Ring(0.285f, 0.290f, 0.190f, 0f, 14f), new Ring(0.330f, 0.312f, 0.206f, 0f, 14f), new Ring(0.375f, 0.272f, 0.196f, 0f, 14f), new Ring(0.415f, 0.190f, 0.166f, 0f, 16f), new Ring(0.425f, 0.140f, 0.130f, 0f, 18f),
                }, 0.030f), torso, fur);
                var cape = Pivot("CapePivot", torso, new Vector3(0f, 0.345f, -0.165f));
                anim.cape = cape;
                var capeMat = QuickMat(new Color(0.42f, 0.08f, 0.08f), 0.14f);
                anim.capeMeshFilter = Mesh("CapeCloth", SmoothMeshLib.BuildDynamicCape(0.50f, 0.86f, 1.12f, 12, 9), cape, capeMat).GetComponent<MeshFilter>();
                return anim;
            }

            // Round shield with an eight-pointed Seljuk star
            var shield = Pivot("Shield", anim.leftForearm, new Vector3(-0.045f, -0.17f, 0.03f));
            anim.shield = shield;
            var lie = new Vector3(90f, 0f, 0f);
            Mesh("ShieldFace", SmoothMeshLib.BuildLathe("ShieldV3", new[]
            {
                new Vector3(-0.012f, 0.270f, 0.270f), new Vector3(0.006f, 0.272f, 0.272f), new Vector3(0.030f, 0.215f, 0.215f), new Vector3(0.050f, 0.130f, 0.130f), new Vector3(0.060f, 0.010f, 0.010f),
            }, 28), shield, kaftan, new Vector3(0f, 0f, 0.05f), lie);
            Mesh("ShieldRim", SmoothMeshLib.BuildLathe("ShieldRimV3", new[]
            {
                new Vector3(-0.020f, 0.262f, 0.262f), new Vector3(-0.016f, 0.288f, 0.288f), new Vector3(0.012f, 0.288f, 0.288f), new Vector3(0.018f, 0.262f, 0.262f),
            }, 28), shield, gold, new Vector3(0f, 0f, 0.05f), lie);
            Part("Star1", PrimitiveType.Cube, shield, new Vector3(0f, 0f, 0.090f), new Vector3(0.190f, 0.190f, 0.024f), gold);
            Part("Star2", PrimitiveType.Cube, shield, new Vector3(0f, 0f, 0.089f), new Vector3(0.190f, 0.190f, 0.024f), gold, new Vector3(0f, 0f, 45f));
            Part("Boss", PrimitiveType.Sphere, shield, new Vector3(0f, 0f, 0.104f), new Vector3(0.115f, 0.115f, 0.070f), steel);

            // Spear held in the right hand: upright on patrol, levelled in a chase
            var spear = Pivot("Spear", anim.rightForearm, new Vector3(0f, -0.290f, 0.030f));
            anim.weapon = spear;
            Part("Shaft", PrimitiveType.Cylinder, spear, new Vector3(0f, 0.16f, 0f), new Vector3(0.028f, 0.98f, 0.028f), wood);
            Mesh("SpearHead", SmoothMeshLib.BuildLathe("SpearHeadV3", new[]
            {
                new Vector3(0f, 0.016f, 0.016f), new Vector3(0.05f, 0.018f, 0.016f), new Vector3(0.09f, 0.044f, 0.012f), new Vector3(0.15f, 0.034f, 0.010f), new Vector3(0.25f, 0.002f, 0.002f),
            }, 10), spear, steel, new Vector3(0f, 1.12f, 0f));
            Part("Tassel", PrimitiveType.Sphere, spear, new Vector3(0f, 1.09f, 0f), new Vector3(0.060f, 0.090f, 0.060f), kaftan);

            // Belt lantern
            var lantern = Pivot("LanternPivot", hips, new Vector3(0.150f, 0.075f, 0.175f));
            anim.lantern = lantern;
            Part("LanternCap", PrimitiveType.Cylinder, lantern, new Vector3(0f, -0.045f, 0f), new Vector3(0.095f, 0.010f, 0.095f), gold);
            Part("LanternCore", PrimitiveType.Sphere, lantern, new Vector3(0f, -0.100f, 0f), new Vector3(0.080f, 0.110f, 0.080f), flameMat);
            Part("LanternBase", PrimitiveType.Cylinder, lantern, new Vector3(0f, -0.155f, 0f), new Vector3(0.090f, 0.008f, 0.090f), gold);
            var glow = Pivot("LanternGlow", lantern, new Vector3(0.05f, 0.05f, 0.75f));
            var lt = glow.gameObject.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.74f, 0.36f);
            lt.intensity = 1.3f;
            lt.range = 5.5f;
            lt.shadows = LightShadows.None;
            return anim;
        }

        // ---------------------------------------------------------------- the old master
        public static CharacterAnimator BuildSittingPrisoner(Transform root, Material tunicMat, Material skinMat, Material beardMat, Material leatherMat)
        {
            var robe = QuickMat(new Color(0.84f, 0.80f, 0.70f), 0.08f); // worn white surcoat
            var shawl = QuickMat(new Color(0.50f, 0.09f, 0.10f), 0.12f);   // crimson royal mantle
            var gold = QuickMat(new Color(0.88f, 0.66f, 0.24f), 0.55f, 0.40f, new Color(0.16f, 0.10f, 0.02f));
            var iron = QuickMat(new Color(0.24f, 0.24f, 0.27f), 0.45f, 0.55f);
            var skin = QuickMat(new Color(0.70f, 0.52f, 0.40f), 0.20f);
            var hair = QuickMat(new Color(0.66f, 0.52f, 0.34f), 0.14f); // fair hair and a long beard, as the chronicles describe him
            var white = QuickMat(new Color(0.90f, 0.88f, 0.84f), 0.5f);
            var dark = QuickMat(new Color(0.07f, 0.05f, 0.05f), 0.6f);
            var leather = QuickMat(new Color(0.25f, 0.15f, 0.09f), 0.25f);

            var anim = Body(root, 0.98f, robe, out _, out var hips, out var torso, out var head);
            anim.isSittingNpc = true;
            hips.localPosition = new Vector3(0f, 0.16f, 0f);
            Mesh("Lap", SmoothMeshLib.BuildLathe("SittingLapV3", new[]
            {
                new Vector3(-0.155f, 0.40f, 0.36f), new Vector3(-0.120f, 0.41f, 0.37f), new Vector3(-0.030f, 0.33f, 0.30f), new Vector3(0.060f, 0.22f, 0.19f), new Vector3(0.150f, 0.165f, 0.120f),
            }, 24), hips, robe, new Vector3(0f, 0f, 0.10f));
            Mesh("Shawl", SmoothMeshLib.Shell("RoyalMantleV2", new[]
            {
                new Ring(0.080f, 0.338f, 0.215f, 0f, 58f), new Ring(0.200f, 0.366f, 0.214f, 0f, 52f), new Ring(0.325f, 0.352f, 0.200f, 0f, 42f), new Ring(0.395f, 0.255f, 0.164f, 0f, 30f), new Ring(0.440f, 0.110f, 0.112f, 0f, 20f),
            }, 0.016f), torso, shawl);
            Face(head, skin, hair, white, dark, true);
            // Hair to the neck and a gold crown with eight points
            Part("Hair", PrimitiveType.Sphere, head, new Vector3(0f, 0.170f, -0.026f), new Vector3(0.250f, 0.270f, 0.250f), hair);
            Part("HairNeck", PrimitiveType.Capsule, head, new Vector3(0f, 0.050f, -0.075f), new Vector3(0.190f, 0.100f, 0.100f), hair);
            Mesh("CrownBand", SmoothMeshLib.BuildLathe("CrownBandV1", new[]
            {
                new Vector3(-0.024f, 0.122f, 0.132f), new Vector3(-0.022f, 0.132f, 0.142f), new Vector3(0.022f, 0.136f, 0.146f), new Vector3(0.026f, 0.126f, 0.136f),
            }, 26), head, gold, new Vector3(0f, 0.226f, -0.008f), new Vector3(-6f, 0f, 0f));
            var crown = Pivot("CrownPoints", head, new Vector3(0f, 0.226f, -0.008f));
            crown.localRotation = Quaternion.Euler(-6f, 0f, 0f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var at = new Vector3(Mathf.Sin(a) * 0.130f, 0.044f, Mathf.Cos(a) * 0.140f);
                Part("CrownPoint", PrimitiveType.Cube, crown, at, new Vector3(0.034f, 0.050f, 0.012f), gold, new Vector3(0f, i * 45f, 0f));
                Part("CrownPearl", PrimitiveType.Sphere, crown, at + Vector3.up * 0.034f, Vector3.one * (i % 2 == 0 ? 0.034f : 0.024f), i % 2 == 0 ? shawl : gold);
            }
            // Cross of Jerusalem on the chest: one large, four small
            void Cross(float x, float y, float z, float size)
            {
                Part("CrossV", PrimitiveType.Cube, torso, new Vector3(x, y, z), new Vector3(size * 0.24f, size, 0.016f), gold);
                Part("CrossH", PrimitiveType.Cube, torso, new Vector3(x, y, z), new Vector3(size, size * 0.24f, 0.016f), gold);
            }
            Cross(0f, 0.170f, 0.140f, 0.130f);
            for (int i = 0; i < 4; i++) Cross(i % 2 == 0 ? -0.050f : 0.050f, i < 2 ? 0.120f : 0.220f, 0.136f, 0.036f);
            // Shackled ankles, with a chain running to the floor beside him
            for (int i = 0; i < 9; i++)
                Part("ChainLink", PrimitiveType.Capsule, hips, new Vector3(0.10f + i * 0.055f, -0.125f, 0.50f - i * i * 0.004f), new Vector3(0.024f, 0.034f, 0.024f), iron, new Vector3(i % 2 * 90f, 0f, 90f));
            Part("Shackle", PrimitiveType.Cylinder, hips, new Vector3(0.17f, -0.080f, 0.42f), new Vector3(0.120f, 0.022f, 0.120f), iron, new Vector3(70f, 0f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                Arm(side < 0 ? "LeftArm" : "RightArm", torso, side, 0.225f, robe, robe, skin, out var up, out var fore);
                if (side < 0) { anim.leftArm = up; anim.leftForearm = fore; } else { anim.rightArm = up; anim.rightForearm = fore; }
                Mesh("Shoe", SmoothMeshLib.Shoe(), hips, leather, new Vector3(0.17f * side, -0.105f, 0.44f), new Vector3(90f, -60f * side, 0f));
            }
            return anim;
        }
    }
}
