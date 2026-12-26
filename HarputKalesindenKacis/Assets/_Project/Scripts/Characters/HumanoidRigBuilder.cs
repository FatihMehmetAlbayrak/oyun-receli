using UnityEngine;

namespace HarputEscape
{
    public static class HumanoidRigBuilder
    {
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

        private static Transform Pivot(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        public static CharacterAnimator BuildPlayer(
            Transform root,
            Material tunicMat,
            Material cloakMat,
            Material skinMat,
            Material leatherMat,
            Material ironMat)
        {
            var anim = root.gameObject.AddComponent<CharacterAnimator>();
            anim.isGuard = false;
            float s = 1.04f; // ~1.90m heroic prisoner proportions for crisp TPS silhouette

            // Shared accent materials (lightweight, created once from base shaders if needed)
            var eyeMat = CreateQuickMat(new Color(0.08f, 0.08f, 0.10f), 0.7f);
            var hairMat = CreateQuickMat(new Color(0.18f, 0.12f, 0.08f), 0.18f);
            var brassMat = CreateQuickMat(new Color(0.80f, 0.62f, 0.28f), 0.68f, 0.75f);

            var torso = Pivot("Torso", root, new Vector3(0f, 1.08f * s, 0f));
            anim.torso = torso;

            // Sculpted layered chest, collar, tunic skirt & belt gear
            Part("Chest", PrimitiveType.Cube, torso, new Vector3(0f, 0.16f * s, 0f), new Vector3(0.46f * s, 0.50f * s, 0.26f * s), tunicMat);
            Part("RibTaper", PrimitiveType.Cube, torso, new Vector3(0f, -0.02f * s, 0f), new Vector3(0.40f * s, 0.22f * s, 0.23f * s), tunicMat);
            Part("CollarTrim", PrimitiveType.Cylinder, torso, new Vector3(0f, 0.40f * s, 0.01f * s), new Vector3(0.32f * s, 0.05f * s, 0.26f * s), cloakMat);
            Part("BaldricStrap", PrimitiveType.Cube, torso, new Vector3(0f, 0.16f * s, 0.01f * s), new Vector3(0.08f * s, 0.62f * s, 0.29f * s), leatherMat, new Vector3(0f, 0f, 34f));
            Part("Belt", PrimitiveType.Cube, torso, new Vector3(0f, -0.11f * s, 0f), new Vector3(0.45f * s, 0.09f * s, 0.27f * s), leatherMat);
            Part("BeltBuckle", PrimitiveType.Cube, torso, new Vector3(0f, -0.11f * s, 0.145f * s), new Vector3(0.11f * s, 0.08f * s, 0.03f), brassMat);
            Part("StonePouch", PrimitiveType.Sphere, torso, new Vector3(0.24f * s, -0.15f * s, 0.05f * s), new Vector3(0.12f * s, 0.15f * s, 0.12f * s), leatherMat);
            Part("WaterFlask", PrimitiveType.Cylinder, torso, new Vector3(-0.24f * s, -0.17f * s, -0.02f * s), new Vector3(0.10f * s, 0.09f * s, 0.06f * s), leatherMat, new Vector3(0f, 0f, 12f));
            Part("TunicTail_F", PrimitiveType.Cube, torso, new Vector3(0f, -0.28f * s, 0.04f * s), new Vector3(0.44f * s, 0.28f * s, 0.21f * s), tunicMat);
            Part("TunicTail_B", PrimitiveType.Cube, torso, new Vector3(0f, -0.30f * s, -0.06f * s), new Vector3(0.46f * s, 0.30f * s, 0.18f * s), cloakMat);

            // Layered shoulders & clasp
            Part("Mantle", PrimitiveType.Cube, torso, new Vector3(0f, 0.39f * s, -0.02f * s), new Vector3(0.58f * s, 0.11f * s, 0.34f * s), cloakMat);
            Part("L_ShoulderCap", PrimitiveType.Sphere, torso, new Vector3(-0.29f * s, 0.36f * s, 0f), new Vector3(0.22f * s, 0.17f * s, 0.24f * s), cloakMat);
            Part("R_ShoulderCap", PrimitiveType.Sphere, torso, new Vector3(0.29f * s, 0.36f * s, 0f), new Vector3(0.22f * s, 0.17f * s, 0.24f * s), cloakMat);
            Part("CloakClasp", PrimitiveType.Sphere, torso, new Vector3(0f, 0.36f * s, 0.155f * s), new Vector3(0.08f * s, 0.08f * s, 0.05f * s), brassMat);

            // 3-panel tiered flowing cloak
            var capePivot = Pivot("CapePivot", torso, new Vector3(0f, 0.36f * s, -0.155f * s));
            anim.cape = capePivot;
            Part("CapeUpper", PrimitiveType.Cube, capePivot, new Vector3(0f, -0.24f * s, -0.02f), new Vector3(0.52f * s, 0.48f * s, 0.05f), cloakMat);
            Part("CapeLower", PrimitiveType.Cube, capePivot, new Vector3(0f, -0.68f * s, -0.05f), new Vector3(0.60f * s, 0.50f * s, 0.04f), cloakMat, new Vector3(6f, 0f, 0f));
            Part("CapeHemTrim", PrimitiveType.Cube, capePivot, new Vector3(0f, -0.92f * s, -0.075f), new Vector3(0.62f * s, 0.05f * s, 0.045f), leatherMat, new Vector3(6f, 0f, 0f));

            // Detailed Head: face, eyes, brows, nose, beard, hair, layered hood
            var head = Pivot("Head", root, new Vector3(0f, 1.59f * s, 0f));
            anim.head = head;
            Part("Neck", PrimitiveType.Cylinder, head, new Vector3(0f, -0.08f * s, 0f), new Vector3(0.13f * s, 0.09f * s, 0.13f * s), skinMat);
            Part("Skull", PrimitiveType.Sphere, head, new Vector3(0f, 0.09f * s, 0.01f * s), new Vector3(0.26f * s, 0.30f * s, 0.28f * s), skinMat);
            Part("Jaw", PrimitiveType.Cube, head, new Vector3(0f, 0.00f * s, 0.04f * s), new Vector3(0.18f * s, 0.12f * s, 0.18f * s), skinMat);
            Part("Beard", PrimitiveType.Cube, head, new Vector3(0f, -0.02f * s, 0.095f * s), new Vector3(0.19f * s, 0.11f * s, 0.10f * s), hairMat);
            Part("Nose", PrimitiveType.Cube, head, new Vector3(0f, 0.08f * s, 0.145f * s), new Vector3(0.04f * s, 0.07f * s, 0.05f * s), skinMat);
            Part("Eye_L", PrimitiveType.Sphere, head, new Vector3(-0.055f * s, 0.11f * s, 0.132f * s), new Vector3(0.032f * s, 0.030f * s, 0.02f * s), eyeMat);
            Part("Eye_R", PrimitiveType.Sphere, head, new Vector3(0.055f * s, 0.11f * s, 0.132f * s), new Vector3(0.032f * s, 0.030f * s, 0.02f * s), eyeMat);
            Part("Brow_L", PrimitiveType.Cube, head, new Vector3(-0.055f * s, 0.14f * s, 0.132f * s), new Vector3(0.06f * s, 0.018f * s, 0.02f * s), hairMat, new Vector3(0f, 0f, -8f));
            Part("Brow_R", PrimitiveType.Cube, head, new Vector3(0.055f * s, 0.14f * s, 0.132f * s), new Vector3(0.06f * s, 0.018f * s, 0.02f * s), hairMat, new Vector3(0f, 0f, 8f));
            Part("HairBack", PrimitiveType.Cube, head, new Vector3(0f, 0.07f * s, -0.09f * s), new Vector3(0.24f * s, 0.22f * s, 0.10f * s), hairMat);
            // Layered Hood
            Part("HoodDome", PrimitiveType.Cube, head, new Vector3(0f, 0.14f * s, -0.04f * s), new Vector3(0.32f * s, 0.29f * s, 0.27f * s), cloakMat);
            Part("HoodPoint", PrimitiveType.Cube, head, new Vector3(0f, 0.17f * s, -0.19f * s), new Vector3(0.20f * s, 0.16f * s, 0.16f * s), cloakMat, new Vector3(-25f, 0f, 0f));
            Part("HoodRim", PrimitiveType.Cube, head, new Vector3(0f, 0.245f * s, 0.05f * s), new Vector3(0.31f * s, 0.06f * s, 0.22f * s), cloakMat);

            // Articulated Arms + forearms + broken prison shackles & chain links
            BuildPlayerArm("LeftArm", torso, -0.31f * s, 0.32f * s, s, tunicMat, skinMat, ironMat, out var lArm);
            BuildPlayerArm("RightArm", torso, 0.31f * s, 0.32f * s, s, tunicMat, skinMat, ironMat, out var rArm);
            anim.leftArm = lArm;
            anim.rightArm = rArm;

            // Articulated Legs + knee pads + tall cuffed leather boots
            BuildLeg("LeftLeg", root, -0.125f * s, 0.80f * s, s, tunicMat, leatherMat, leatherMat, out var lLeg);
            BuildLeg("RightLeg", root, 0.125f * s, 0.80f * s, s, tunicMat, leatherMat, leatherMat, out var rLeg);
            anim.leftLeg = lLeg;
            anim.rightLeg = rLeg;

            return anim;
        }

        private static void BuildPlayerArm(string name, Transform torso, float x, float y, float s, Material sleeve, Material skin, Material iron, out Transform pivot)
        {
            pivot = Pivot(name, torso, new Vector3(x, y, 0f));
            Part("Upper", PrimitiveType.Capsule, pivot, new Vector3(0f, -0.13f * s, 0f), new Vector3(0.13f * s, 0.15f * s, 0.13f * s), sleeve);
            Part("Elbow", PrimitiveType.Sphere, pivot, new Vector3(0f, -0.25f * s, 0f), new Vector3(0.115f * s, 0.115f * s, 0.115f * s), sleeve);
            Part("Forearm", PrimitiveType.Capsule, pivot, new Vector3(0f, -0.36f * s, 0.02f * s), new Vector3(0.11f * s, 0.13f * s, 0.11f * s), sleeve, new Vector3(-8f, 0f, 0f));
            Part("Shackle", PrimitiveType.Cylinder, pivot, new Vector3(0f, -0.44f * s, 0.03f * s), new Vector3(0.13f * s, 0.028f * s, 0.13f * s), iron);
            Part("ChainLink", PrimitiveType.Cube, pivot, new Vector3(0f, -0.50f * s, 0.03f * s), new Vector3(0.035f * s, 0.09f * s, 0.035f * s), iron);
            Part("Hand", PrimitiveType.Sphere, pivot, new Vector3(0f, -0.51f * s, 0.04f * s), new Vector3(0.095f * s, 0.11f * s, 0.085f * s), skin);
        }

        private static void BuildLeg(string name, Transform root, float x, float y, float s, Material trouser, Material kneeMat, Material bootMat, out Transform pivot)
        {
            pivot = Pivot(name, root, new Vector3(x, y, 0f));
            Part("Thigh", PrimitiveType.Capsule, pivot, new Vector3(0f, -0.20f * s, 0f), new Vector3(0.17f * s, 0.21f * s, 0.17f * s), trouser);
            Part("KneePad", PrimitiveType.Sphere, pivot, new Vector3(0f, -0.37f * s, 0.05f * s), new Vector3(0.14f * s, 0.13f * s, 0.12f * s), kneeMat);
            Part("Shin", PrimitiveType.Capsule, pivot, new Vector3(0f, -0.53f * s, 0f), new Vector3(0.145f * s, 0.19f * s, 0.145f * s), bootMat);
            Part("BootCuff", PrimitiveType.Cylinder, pivot, new Vector3(0f, -0.44f * s, 0f), new Vector3(0.16f * s, 0.035f * s, 0.16f * s), kneeMat);
            Part("Foot", PrimitiveType.Cube, pivot, new Vector3(0f, -0.71f * s, 0.06f * s), new Vector3(0.15f * s, 0.13f * s, 0.29f * s), bootMat);
        }

        public static CharacterAnimator BuildGuard(
            Transform root,
            Material armorMat,
            Material clothMat,
            Material bronzeMat,
            Material skinMat,
            Material woodMat,
            Material flameMat,
            bool isCommander = false)
        {
            var anim = root.gameObject.AddComponent<CharacterAnimator>();
            anim.isGuard = true;
            float s = isCommander ? 1.24f : 1.07f; // ~2.28m guards, ~2.64m Belek Gazi!

            var eyeMat = CreateQuickMat(new Color(0.08f, 0.08f, 0.10f), 0.7f);
            var beardMat = CreateQuickMat(new Color(0.15f, 0.10f, 0.07f), 0.15f);
            var mailMat = CreateQuickMat(new Color(0.28f, 0.29f, 0.33f), 0.55f, 0.78f);

            var torso = Pivot("Torso", root, new Vector3(0f, 1.10f * s, 0f));
            anim.torso = torso;

            // Layered lamellar cuirass + sash + kaftan + scabbard
            Part("Cuirass", PrimitiveType.Cube, torso, new Vector3(0f, 0.16f * s, 0f), new Vector3(0.52f * s, 0.50f * s, 0.30f * s), armorMat);
            Part("ChestPlate_Trim", PrimitiveType.Cube, torso, new Vector3(0f, 0.18f * s, 0.155f * s), new Vector3(0.36f * s, 0.34f * s, 0.04f * s), bronzeMat);
            Part("Belt", PrimitiveType.Cube, torso, new Vector3(0f, -0.09f * s, 0f), new Vector3(0.54f * s, 0.10f * s, 0.33f * s), bronzeMat);
            Part("Sash", PrimitiveType.Cube, torso, new Vector3(0f, -0.17f * s, 0.01f * s), new Vector3(0.51f * s, 0.10f * s, 0.32f * s), clothMat);
            Part("KaftanSkirt", PrimitiveType.Cube, torso, new Vector3(0f, -0.32f * s, 0f), new Vector3(0.54f * s, 0.30f * s, 0.32f * s), clothMat);
            Part("Scabbard", PrimitiveType.Cube, torso, new Vector3(-0.29f * s, -0.26f * s, -0.06f * s), new Vector3(0.06f * s, 0.65f * s, 0.08f * s), woodMat, new Vector3(28f, 0f, 8f));

            // Layered pauldrons
            Part("L_Pauldron", PrimitiveType.Sphere, torso, new Vector3(-0.33f * s, 0.34f * s, 0f), new Vector3(0.26f * s, 0.21f * s, 0.27f * s), bronzeMat);
            Part("L_Pauldron2", PrimitiveType.Cylinder, torso, new Vector3(-0.36f * s, 0.23f * s, 0f), new Vector3(0.18f * s, 0.06f * s, 0.20f * s), armorMat, new Vector3(0f, 0f, 18f));
            Part("R_Pauldron", PrimitiveType.Sphere, torso, new Vector3(0.33f * s, 0.34f * s, 0f), new Vector3(0.26f * s, 0.21f * s, 0.27f * s), bronzeMat);
            Part("R_Pauldron2", PrimitiveType.Cylinder, torso, new Vector3(0.36f * s, 0.23f * s, 0f), new Vector3(0.18f * s, 0.06f * s, 0.20f * s), armorMat, new Vector3(0f, 0f, -18f));

            if (isCommander)
            {
                var capePivot = Pivot("CommanderCape", torso, new Vector3(0f, 0.38f * s, -0.18f * s));
                anim.cape = capePivot;
                Part("CapeUpper", PrimitiveType.Cube, capePivot, new Vector3(0f, -0.35f * s, -0.02f), new Vector3(0.62f * s, 0.70f * s, 0.06f), clothMat);
                Part("CapeLower", PrimitiveType.Cube, capePivot, new Vector3(0f, -0.92f * s, -0.05f), new Vector3(0.72f * s, 0.56f * s, 0.05f), clothMat, new Vector3(6f, 0f, 0f));
                Part("CapeGoldTrim", PrimitiveType.Cube, capePivot, new Vector3(0f, -1.18f * s, -0.08f), new Vector3(0.74f * s, 0.07f * s, 0.055f), bronzeMat, new Vector3(6f, 0f, 0f));
            }

            // Head, face, mustache, nasal guard & pointed Artuklu helmet with mail aventail
            var head = Pivot("Head", root, new Vector3(0f, 1.62f * s, 0f));
            anim.head = head;
            Part("NeckAventail", PrimitiveType.Cylinder, head, new Vector3(0f, -0.07f * s, -0.02f * s), new Vector3(0.28f * s, 0.12f * s, 0.28f * s), mailMat);
            Part("Skull", PrimitiveType.Sphere, head, new Vector3(0f, 0.09f * s, 0f), new Vector3(0.27f * s, 0.30f * s, 0.29f * s), skinMat);
            Part("Mustache", PrimitiveType.Cube, head, new Vector3(0f, 0.02f * s, 0.135f * s), new Vector3(0.18f * s, 0.05f * s, 0.06f * s), beardMat);
            Part("Beard", PrimitiveType.Cube, head, new Vector3(0f, -0.04f * s, 0.105f * s), new Vector3(0.19f * s, 0.12f * s, 0.10f * s), beardMat);
            Part("Eye_L", PrimitiveType.Sphere, head, new Vector3(-0.055f * s, 0.11f * s, 0.132f * s), new Vector3(0.03f * s, 0.028f * s, 0.02f * s), eyeMat);
            Part("Eye_R", PrimitiveType.Sphere, head, new Vector3(0.055f * s, 0.11f * s, 0.132f * s), new Vector3(0.03f * s, 0.028f * s, 0.02f * s), eyeMat);
            Part("HelmRim", PrimitiveType.Cylinder, head, new Vector3(0f, 0.17f * s, 0f), new Vector3(0.35f * s, 0.065f * s, 0.35f * s), bronzeMat);
            Part("NasalGuard", PrimitiveType.Cube, head, new Vector3(0f, 0.10f * s, 0.165f * s), new Vector3(0.035f * s, 0.16f * s, 0.035f * s), bronzeMat);
            Part("HelmDome", PrimitiveType.Sphere, head, new Vector3(0f, 0.22f * s, 0f), new Vector3(0.31f * s, 0.28f * s, 0.31f * s), mailMat);
            Part("HelmSpire", PrimitiveType.Cylinder, head, new Vector3(0f, 0.42f * s, 0f), new Vector3(0.06f * s, 0.16f * s, 0.06f * s), bronzeMat);
            if (isCommander)
            {
                Part("PlumeBase", PrimitiveType.Sphere, head, new Vector3(0f, 0.56f * s, 0f), new Vector3(0.11f * s, 0.11f * s, 0.11f * s), bronzeMat);
                Part("Plume", PrimitiveType.Cube, head, new Vector3(0f, 0.56f * s, -0.13f * s), new Vector3(0.08f * s, 0.22f * s, 0.30f * s), clothMat, new Vector3(-16f, 0f, 0f));
            }

            // Left arm + ornate round shield
            var lArm = Pivot("LeftArm", torso, new Vector3(-0.34f * s, 0.31f * s, 0f));
            anim.leftArm = lArm;
            Part("L_Upper", PrimitiveType.Capsule, lArm, new Vector3(0f, -0.13f * s, 0f), new Vector3(0.15f * s, 0.15f * s, 0.15f * s), armorMat);
            Part("L_Bracer", PrimitiveType.Capsule, lArm, new Vector3(0f, -0.35f * s, 0.03f * s), new Vector3(0.13f * s, 0.14f * s, 0.13f * s), bronzeMat, new Vector3(-10f, 0f, 0f));
            Part("ShieldRim", PrimitiveType.Cylinder, lArm, new Vector3(-0.11f * s, -0.31f * s, 0.16f * s), new Vector3(0.66f * s, 0.035f, 0.66f * s), bronzeMat, new Vector3(0f, 0f, 90f));
            Part("ShieldFace", PrimitiveType.Cylinder, lArm, new Vector3(-0.125f * s, -0.31f * s, 0.16f * s), new Vector3(0.56f * s, 0.032f, 0.56f * s), clothMat, new Vector3(0f, 0f, 90f));
            Part("ShieldBoss", PrimitiveType.Sphere, lArm, new Vector3(-0.145f * s, -0.31f * s, 0.16f * s), new Vector3(0.18f * s, 0.18f * s, 0.18f * s), bronzeMat);

            // Right arm + curved sword (commander) or swinging lantern + spear (guard)
            var rArm = Pivot("RightArm", torso, new Vector3(0.34f * s, 0.31f * s, 0f));
            anim.rightArm = rArm;
            Part("R_Upper", PrimitiveType.Capsule, rArm, new Vector3(0f, -0.13f * s, 0f), new Vector3(0.15f * s, 0.15f * s, 0.15f * s), armorMat);
            Part("R_Bracer", PrimitiveType.Capsule, rArm, new Vector3(0f, -0.35f * s, 0.03f * s), new Vector3(0.13f * s, 0.14f * s, 0.13f * s), bronzeMat, new Vector3(-10f, 0f, 0f));

            if (isCommander)
            {
                Part("SwordGuard", PrimitiveType.Cube, rArm, new Vector3(0f, -0.38f * s, 0.14f * s), new Vector3(0.28f * s, 0.06f * s, 0.06f * s), bronzeMat);
                Part("SwordBlade1", PrimitiveType.Cube, rArm, new Vector3(0f, -0.38f * s, 0.44f * s), new Vector3(0.05f * s, 0.11f * s, 0.62f * s), mailMat);
                Part("SwordBlade2", PrimitiveType.Cube, rArm, new Vector3(0f, -0.34f * s, 0.86f * s), new Vector3(0.04f * s, 0.09f * s, 0.42f * s), mailMat, new Vector3(-14f, 0f, 0f));
            }
            else
            {
                var lanternPivot = Pivot("LanternPivot", rArm, new Vector3(0.06f * s, -0.45f * s, 0.20f * s));
                anim.lantern = lanternPivot;
                Part("LanternCap", PrimitiveType.Cylinder, lanternPivot, new Vector3(0f, 0.02f, 0f), new Vector3(0.26f, 0.04f, 0.26f), bronzeMat);
                Part("LanternFrame", PrimitiveType.Cube, lanternPivot, new Vector3(0f, -0.14f, 0f), new Vector3(0.18f, 0.26f, 0.18f), bronzeMat);
                Part("LanternCore", PrimitiveType.Sphere, lanternPivot, new Vector3(0f, -0.14f, 0f), new Vector3(0.16f, 0.20f, 0.16f), flameMat);

                var lt = lanternPivot.gameObject.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = new Color(1f, 0.74f, 0.30f);
                lt.intensity = 3.8f;
                lt.range = 6.8f;
                lt.shadows = LightShadows.None;

                Part("SpearShaft", PrimitiveType.Cylinder, torso, new Vector3(0.28f * s, 0.35f * s, -0.20f * s), new Vector3(0.05f * s, 1.22f * s, 0.05f * s), woodMat, new Vector3(-8f, 0f, -10f));
                Part("SpearTip", PrimitiveType.Cube, torso, new Vector3(0.47f * s, 1.54f * s, -0.37f * s), new Vector3(0.09f * s, 0.30f * s, 0.04f * s), bronzeMat, new Vector3(-8f, 0f, -10f));
            }

            // Articulated greaved legs
            BuildLeg("LeftLeg", root, -0.14f * s, 0.80f * s, s, armorMat, bronzeMat, woodMat, out var lLeg);
            BuildLeg("RightLeg", root, 0.14f * s, 0.80f * s, s, armorMat, bronzeMat, woodMat, out var rLeg);
            anim.leftLeg = lLeg;
            anim.rightLeg = rLeg;

            return anim;
        }

        public static CharacterAnimator BuildSittingPrisoner(
            Transform root,
            Material tunicMat,
            Material skinMat,
            Material beardMat,
            Material leatherMat)
        {
            var anim = root.gameObject.AddComponent<CharacterAnimator>();
            anim.isSittingNpc = true;
            var eyeMat = CreateQuickMat(new Color(0.08f, 0.08f, 0.10f), 0.7f);
            var goldMat = CreateQuickMat(new Color(0.84f, 0.66f, 0.24f), 0.7f, 0.8f);

            var torso = Pivot("Torso", root, new Vector3(0f, 0.58f, 0f));
            anim.torso = torso;
            Part("Chest", PrimitiveType.Cube, torso, new Vector3(0f, 0.16f, 0f), new Vector3(0.46f, 0.52f, 0.28f), tunicMat);
            Part("Sash", PrimitiveType.Cube, torso, new Vector3(0f, -0.06f, 0f), new Vector3(0.48f, 0.10f, 0.30f), leatherMat);
            Part("CrossStrap", PrimitiveType.Cube, torso, new Vector3(0f, 0.16f, 0.01f), new Vector3(0.07f, 0.56f, 0.30f), leatherMat, new Vector3(0f, 0f, -28f));

            var head = Pivot("Head", torso, new Vector3(0f, 0.54f, 0.03f));
            anim.head = head;
            Part("Skull", PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.28f, 0.31f, 0.29f), skinMat);
            Part("Eye_L", PrimitiveType.Sphere, head, new Vector3(-0.055f, 0.03f, 0.135f), new Vector3(0.03f, 0.028f, 0.02f), eyeMat);
            Part("Eye_R", PrimitiveType.Sphere, head, new Vector3(0.055f, 0.03f, 0.135f), new Vector3(0.03f, 0.028f, 0.02f), eyeMat);
            Part("Beard", PrimitiveType.Cube, head, new Vector3(0f, -0.09f, 0.10f), new Vector3(0.22f, 0.16f, 0.14f), beardMat);
            Part("Hair", PrimitiveType.Cube, head, new Vector3(0f, 0.12f, -0.03f), new Vector3(0.30f, 0.14f, 0.26f), beardMat);
            // Worn royal circlet nodding to King Baldwin II of Jerusalem
            Part("CrownBand", PrimitiveType.Cylinder, head, new Vector3(0f, 0.16f, 0.01f), new Vector3(0.29f, 0.035f, 0.29f), goldMat);

            var rArm = Pivot("RightArm", torso, new Vector3(0.28f, 0.30f, 0.05f));
            anim.rightArm = rArm;
            Part("R_Arm", PrimitiveType.Capsule, rArm, new Vector3(0f, -0.20f, 0.10f), new Vector3(0.14f, 0.22f, 0.14f), tunicMat, new Vector3(50f, 0f, 0f));
            Part("R_Hand", PrimitiveType.Sphere, rArm, new Vector3(0f, -0.34f, 0.24f), new Vector3(0.10f, 0.10f, 0.10f), skinMat);

            var lArm = Pivot("LeftArm", torso, new Vector3(-0.28f, 0.30f, 0.04f));
            anim.leftArm = lArm;
            Part("L_Arm", PrimitiveType.Capsule, lArm, new Vector3(0f, -0.20f, 0.10f), new Vector3(0.14f, 0.22f, 0.14f), tunicMat, new Vector3(45f, 0f, 0f));
            Part("L_Hand", PrimitiveType.Sphere, lArm, new Vector3(0f, -0.34f, 0.22f), new Vector3(0.10f, 0.10f, 0.10f), skinMat);

            Part("L_Thigh", PrimitiveType.Capsule, root, new Vector3(-0.14f, 0.26f, 0.26f), new Vector3(0.17f, 0.26f, 0.17f), leatherMat, new Vector3(88f, 0f, 0f));
            Part("L_Boot", PrimitiveType.Cube, root, new Vector3(-0.14f, 0.10f, 0.50f), new Vector3(0.15f, 0.14f, 0.26f), leatherMat);
            Part("R_Thigh", PrimitiveType.Capsule, root, new Vector3(0.14f, 0.26f, 0.26f), new Vector3(0.17f, 0.26f, 0.17f), leatherMat, new Vector3(88f, 0f, 0f));
            Part("R_Boot", PrimitiveType.Cube, root, new Vector3(0.14f, 0.10f, 0.50f), new Vector3(0.15f, 0.14f, 0.26f), leatherMat);

            return anim;
        }

        private static Material CreateQuickMat(Color color, float smoothness, float metallic = 0f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(shader);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return m;
        }
    }
}
