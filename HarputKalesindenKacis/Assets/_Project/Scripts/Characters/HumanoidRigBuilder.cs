using UnityEngine;

namespace HarputEscape
{
    public static class HumanoidRigBuilder
    {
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

        private static Material QuickMat(Color color, float smoothness, float metallic = 0f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return m;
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
            float s = 1.04f;

            // Organic soft material tuning
            var smoothSkin = QuickMat(new Color(0.84f, 0.67f, 0.54f), 0.16f);
            var hairMat = QuickMat(new Color(0.18f, 0.12f, 0.08f), 0.14f);
            var eyeMat = QuickMat(new Color(0.07f, 0.08f, 0.10f), 0.78f);
            var brassMat = QuickMat(new Color(0.82f, 0.64f, 0.28f), 0.64f, 0.78f);
            var trouserMat = QuickMat(new Color(0.22f, 0.21f, 0.24f), 0.16f);
            var bootMat = QuickMat(new Color(0.20f, 0.13f, 0.08f), 0.30f);

            var hips = Pivot("Hips", root, new Vector3(0f, 0.88f * s, 0f));
            anim.hips = hips;

            var torso = Pivot("Torso", hips, new Vector3(0f, 0.16f * s, 0f));
            anim.torso = torso;

            // Smooth sculpted athletic torso & flared tunic hem
            SmoothMeshLib.CreateMeshPart("TorsoMesh", SmoothMeshLib.TorsoPlayer(), torso, Vector3.zero, Vector3.zero, Vector3.one * s, tunicMat);
            // Smooth rounded belt & brass clasp + pouch + water flask
            Part("Belt", PrimitiveType.Cylinder, torso, new Vector3(0f, -0.04f * s, 0f), new Vector3(0.42f * s, 0.045f * s, 0.28f * s), bootMat);
            Part("BeltBuckle", PrimitiveType.Sphere, torso, new Vector3(0f, -0.04f * s, 0.14f * s), new Vector3(0.10f * s, 0.085f * s, 0.04f * s), brassMat);
            Part("Baldric", PrimitiveType.Capsule, torso, new Vector3(0f, 0.17f * s, 0.01f * s), new Vector3(0.06f * s, 0.33f * s, 0.27f * s), bootMat, new Vector3(0f, 0f, 36f));
            Part("StonePouch", PrimitiveType.Sphere, torso, new Vector3(0.22f * s, -0.09f * s, 0.04f * s), new Vector3(0.11f * s, 0.14f * s, 0.11f * s), leatherMat);
            Part("WaterFlask", PrimitiveType.Sphere, torso, new Vector3(-0.22f * s, -0.10f * s, -0.02f * s), new Vector3(0.10f * s, 0.13f * s, 0.08f * s), leatherMat);

            // Soft sculpted shoulders/mantle & clasp
            Part("MantleWrap", PrimitiveType.Sphere, torso, new Vector3(0f, 0.35f * s, -0.01f * s), new Vector3(0.56f * s, 0.19f * s, 0.34f * s), cloakMat);
            Part("L_Shoulder", PrimitiveType.Sphere, torso, new Vector3(-0.24f * s, 0.34f * s, 0f), new Vector3(0.20f * s, 0.19f * s, 0.20f * s), cloakMat);
            Part("R_Shoulder", PrimitiveType.Sphere, torso, new Vector3(0.24f * s, 0.34f * s, 0f), new Vector3(0.20f * s, 0.19f * s, 0.20f * s), cloakMat);
            Part("CloakClasp", PrimitiveType.Sphere, torso, new Vector3(0f, 0.35f * s, 0.15f * s), new Vector3(0.075f * s, 0.075f * s, 0.04f * s), brassMat);

            // Curved dynamic cloth cape mesh (live vertex wave!)
            var capePivot = Pivot("CapePivot", torso, new Vector3(0f, 0.36f * s, -0.13f * s));
            anim.cape = capePivot;
            var capeGo = SmoothMeshLib.CreateMeshPart("CapeCloth", SmoothMeshLib.BuildDynamicCape(0.46f * s, 0.68f * s, 1.02f * s), capePivot, Vector3.zero, Vector3.zero, Vector3.one, cloakMat);
            anim.capeMeshFilter = capeGo.GetComponent<MeshFilter>();

            // Sculpted oval head, natural beard, eyes, brows, nose & draped hood
            var head = Pivot("Head", torso, new Vector3(0f, 0.45f * s, 0.01f * s));
            anim.head = head;
            Part("Neck", PrimitiveType.Capsule, head, new Vector3(0f, 0.01f * s, 0f), new Vector3(0.125f * s, 0.08f * s, 0.125f * s), smoothSkin);
            SmoothMeshLib.CreateMeshPart("HeadMesh", SmoothMeshLib.SculptedHead(), head, new Vector3(0f, 0.11f * s, 0f), Vector3.zero, Vector3.one * s, smoothSkin);
            Part("Beard", PrimitiveType.Sphere, head, new Vector3(0f, 0.055f * s, 0.06f * s), new Vector3(0.19f * s, 0.14f * s, 0.15f * s), hairMat);
            Part("Nose", PrimitiveType.Sphere, head, new Vector3(0f, 0.13f * s, 0.132f * s), new Vector3(0.042f * s, 0.065f * s, 0.048f * s), smoothSkin);
            Part("Eye_L", PrimitiveType.Sphere, head, new Vector3(-0.048f * s, 0.155f * s, 0.122f * s), new Vector3(0.028f * s, 0.024f * s, 0.018f * s), eyeMat);
            Part("Eye_R", PrimitiveType.Sphere, head, new Vector3(0.048f * s, 0.155f * s, 0.122f * s), new Vector3(0.028f * s, 0.024f * s, 0.018f * s), eyeMat);
            Part("Brow_L", PrimitiveType.Capsule, head, new Vector3(-0.048f * s, 0.180f * s, 0.122f * s), new Vector3(0.016f * s, 0.025f * s, 0.016f * s), hairMat, new Vector3(0f, 0f, 82f));
            Part("Brow_R", PrimitiveType.Capsule, head, new Vector3(0.048f * s, 0.180f * s, 0.122f * s), new Vector3(0.016f * s, 0.025f * s, 0.016f * s), hairMat, new Vector3(0f, 0f, -82f));
            SmoothMeshLib.CreateMeshPart("HoodMesh", SmoothMeshLib.HoodDrape(), head, new Vector3(0f, 0.09f * s, -0.04f * s), new Vector3(-12f, 0f, 0f), Vector3.one * s, cloakMat);

            // Two-joint smooth tapered arms + broken shackles
            BuildSmoothArm("LeftArm", torso, -0.26f * s, 0.32f * s, s, tunicMat, smoothSkin, ironMat, out var lArm, out var lFore);
            BuildSmoothArm("RightArm", torso, 0.26f * s, 0.32f * s, s, tunicMat, smoothSkin, ironMat, out var rArm, out var rFore);
            anim.leftArm = lArm; anim.leftForearm = lFore;
            anim.rightArm = rArm; anim.rightForearm = rFore;

            // Two-joint smooth tapered legs + contoured boots
            BuildSmoothLeg("LeftLeg", hips, -0.115f * s, -0.04f * s, s, trouserMat, bootMat, bootMat, out var lLeg, out var lShin);
            BuildSmoothLeg("RightLeg", hips, 0.115f * s, -0.04f * s, s, trouserMat, bootMat, bootMat, out var rLeg, out var rShin);
            anim.leftLeg = lLeg; anim.leftShin = lShin;
            anim.rightLeg = rLeg; anim.rightShin = rShin;

            return anim;
        }

        private static void BuildSmoothArm(string name, Transform torso, float x, float y, float s, Material sleeve, Material skin, Material shackle, out Transform upperPivot, out Transform forePivot)
        {
            upperPivot = Pivot(name, torso, new Vector3(x, y, 0f));
            SmoothMeshLib.CreateMeshPart("Upper", SmoothMeshLib.TaperedLimb("ArmUpper", 0.29f * s, 0.072f * s, 0.064f * s, 0.056f * s), upperPivot, Vector3.zero, Vector3.zero, Vector3.one, sleeve);
            forePivot = Pivot("Forearm", upperPivot, new Vector3(0f, -0.28f * s, 0f));
            Part("ElbowJoint", PrimitiveType.Sphere, forePivot, Vector3.zero, Vector3.one * (0.105f * s), sleeve);
            SmoothMeshLib.CreateMeshPart("ForeMesh", SmoothMeshLib.TaperedLimb("ArmFore", 0.27f * s, 0.056f * s, 0.052f * s, 0.042f * s), forePivot, Vector3.zero, Vector3.zero, Vector3.one, sleeve);
            Part("Shackle", PrimitiveType.Cylinder, forePivot, new Vector3(0f, -0.24f * s, 0f), new Vector3(0.108f * s, 0.022f * s, 0.108f * s), shackle);
            Part("Hand", PrimitiveType.Sphere, forePivot, new Vector3(0f, -0.30f * s, 0.01f * s), new Vector3(0.088f * s, 0.105f * s, 0.072f * s), skin);
        }

        private static void BuildSmoothLeg(string name, Transform hips, float x, float y, float s, Material trouser, Material kneeMat, Material bootMat, out Transform thighPivot, out Transform shinPivot)
        {
            thighPivot = Pivot(name, hips, new Vector3(x, y, 0f));
            SmoothMeshLib.CreateMeshPart("Thigh", SmoothMeshLib.TaperedLimb("LegThigh", 0.42f * s, 0.098f * s, 0.086f * s, 0.070f * s), thighPivot, Vector3.zero, Vector3.zero, Vector3.one, trouser);
            shinPivot = Pivot("Shin", thighPivot, new Vector3(0f, -0.40f * s, 0f));
            Part("Knee", PrimitiveType.Sphere, shinPivot, new Vector3(0f, 0f, 0.01f * s), new Vector3(0.135f * s, 0.135f * s, 0.135f * s), kneeMat);
            SmoothMeshLib.CreateMeshPart("ShinMesh", SmoothMeshLib.TaperedLimb("LegShin", 0.38f * s, 0.072f * s, 0.068f * s, 0.054f * s), shinPivot, Vector3.zero, Vector3.zero, Vector3.one, bootMat);
            SmoothMeshLib.CreateMeshPart("Boot", SmoothMeshLib.CurvedBoot(), shinPivot, new Vector3(0f, -0.35f * s, 0.045f * s), Vector3.zero, Vector3.one * s, bootMat);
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
            float s = isCommander ? 1.24f : 1.07f;

            var smoothSkin = QuickMat(new Color(0.82f, 0.64f, 0.50f), 0.16f);
            var hairMat = QuickMat(new Color(0.15f, 0.10f, 0.07f), 0.14f);
            var eyeMat = QuickMat(new Color(0.07f, 0.08f, 0.10f), 0.78f);
            var mailMat = QuickMat(new Color(0.32f, 0.33f, 0.37f), 0.56f, 0.78f);

            var hips = Pivot("Hips", root, new Vector3(0f, 0.90f * s, 0f));
            anim.hips = hips;
            var torso = Pivot("Torso", hips, new Vector3(0f, 0.18f * s, 0f));
            anim.torso = torso;

            // Smooth sculpted lamellar cuirass & kaftan
            SmoothMeshLib.CreateMeshPart("TorsoMesh", SmoothMeshLib.TorsoGuard(), torso, Vector3.zero, Vector3.zero, Vector3.one * s, armorMat);
            Part("Belt", PrimitiveType.Cylinder, torso, new Vector3(0f, -0.04f * s, 0f), new Vector3(0.47f * s, 0.05f * s, 0.31f * s), bronzeMat);
            Part("Sash", PrimitiveType.Cylinder, torso, new Vector3(0f, -0.10f * s, 0f), new Vector3(0.49f * s, 0.055f * s, 0.33f * s), clothMat);
            Part("Scabbard", PrimitiveType.Capsule, torso, new Vector3(-0.27f * s, -0.22f * s, -0.07f * s), new Vector3(0.055f * s, 0.34f * s, 0.065f * s), woodMat, new Vector3(26f, 0f, 10f));

            // Smooth domed pauldrons
            Part("L_Pauldron", PrimitiveType.Sphere, torso, new Vector3(-0.28f * s, 0.34f * s, 0f), new Vector3(0.24f * s, 0.21f * s, 0.25f * s), bronzeMat);
            Part("R_Pauldron", PrimitiveType.Sphere, torso, new Vector3(0.28f * s, 0.34f * s, 0f), new Vector3(0.24f * s, 0.21f * s, 0.25f * s), bronzeMat);

            if (isCommander)
            {
                var capePivot = Pivot("CommanderCape", torso, new Vector3(0f, 0.37f * s, -0.16f * s));
                anim.cape = capePivot;
                var capeGo = SmoothMeshLib.CreateMeshPart("CapeCloth", SmoothMeshLib.BuildDynamicCape(0.54f * s, 0.80f * s, 1.24f * s), capePivot, Vector3.zero, Vector3.zero, Vector3.one, clothMat);
                anim.capeMeshFilter = capeGo.GetComponent<MeshFilter>();
            }

            // Sculpted head + ogive pointed Artuklu helmet + mail aventail
            var head = Pivot("Head", torso, new Vector3(0f, 0.46f * s, 0f));
            anim.head = head;
            Part("Aventail", PrimitiveType.Sphere, head, new Vector3(0f, 0.02f * s, -0.02f * s), new Vector3(0.32f * s, 0.22f * s, 0.31f * s), mailMat);
            SmoothMeshLib.CreateMeshPart("HeadMesh", SmoothMeshLib.SculptedHead(), head, new Vector3(0f, 0.11f * s, 0.01f * s), Vector3.zero, Vector3.one * s, smoothSkin);
            Part("Mustache", PrimitiveType.Capsule, head, new Vector3(0f, 0.085f * s, 0.132f * s), new Vector3(0.04f * s, 0.085f * s, 0.04f * s), hairMat, new Vector3(0f, 0f, 90f));
            Part("Beard", PrimitiveType.Sphere, head, new Vector3(0f, 0.05f * s, 0.07f * s), new Vector3(0.19f * s, 0.14f * s, 0.14f * s), hairMat);
            Part("Eye_L", PrimitiveType.Sphere, head, new Vector3(-0.048f * s, 0.155f * s, 0.124f * s), new Vector3(0.026f * s, 0.022f * s, 0.018f * s), eyeMat);
            Part("Eye_R", PrimitiveType.Sphere, head, new Vector3(0.048f * s, 0.155f * s, 0.124f * s), new Vector3(0.026f * s, 0.022f * s, 0.018f * s), eyeMat);
            SmoothMeshLib.CreateMeshPart("ArtukluHelm", SmoothMeshLib.ArtukluHelmet(), head, new Vector3(0f, 0.18f * s, 0f), Vector3.zero, Vector3.one * s, bronzeMat);
            Part("NasalGuard", PrimitiveType.Capsule, head, new Vector3(0f, 0.14f * s, 0.16f * s), new Vector3(0.028f * s, 0.075f * s, 0.028f * s), bronzeMat);
            if (isCommander)
            {
                Part("PlumeOrb", PrimitiveType.Sphere, head, new Vector3(0f, 0.60f * s, 0f), Vector3.one * (0.095f * s), bronzeMat);
                Part("Plume", PrimitiveType.Sphere, head, new Vector3(0f, 0.62f * s, -0.14f * s), new Vector3(0.09f * s, 0.18f * s, 0.30f * s), clothMat, new Vector3(-16f, 0f, 0f));
            }

            // Left arm + ornate curved round shield
            BuildSmoothArm("LeftArm", torso, -0.29f * s, 0.31f * s, s, armorMat, bronzeMat, bronzeMat, out var lArm, out var lFore);
            anim.leftArm = lArm; anim.leftForearm = lFore;
            Part("ShieldRim", PrimitiveType.Cylinder, lFore, new Vector3(-0.10f * s, -0.10f * s, 0.14f * s), new Vector3(0.66f * s, 0.035f, 0.66f * s), bronzeMat, new Vector3(0f, 0f, 90f));
            Part("ShieldFace", PrimitiveType.Cylinder, lFore, new Vector3(-0.115f * s, -0.10f * s, 0.14f * s), new Vector3(0.56f * s, 0.032f, 0.56f * s), clothMat, new Vector3(0f, 0f, 90f));
            Part("ShieldBoss", PrimitiveType.Sphere, lFore, new Vector3(-0.138f * s, -0.10f * s, 0.14f * s), new Vector3(0.18f * s, 0.18f * s, 0.18f * s), bronzeMat);

            // Right arm + curved sword (Belek Gazi) or swinging lantern + spear (guard)
            BuildSmoothArm("RightArm", torso, 0.29f * s, 0.31f * s, s, armorMat, bronzeMat, bronzeMat, out var rArm, out var rFore);
            anim.rightArm = rArm; anim.rightForearm = rFore;

            if (isCommander)
            {
                Part("SwordGuard", PrimitiveType.Capsule, rFore, new Vector3(0f, -0.28f * s, 0.10f * s), new Vector3(0.055f * s, 0.16f * s, 0.055f * s), bronzeMat, new Vector3(0f, 0f, 90f));
                Part("SwordBlade1", PrimitiveType.Cube, rFore, new Vector3(0f, -0.28f * s, 0.42f * s), new Vector3(0.035f * s, 0.095f * s, 0.62f * s), mailMat);
                Part("SwordBlade2", PrimitiveType.Cube, rFore, new Vector3(0f, -0.24f * s, 0.84f * s), new Vector3(0.025f * s, 0.075f * s, 0.42f * s), mailMat, new Vector3(-16f, 0f, 0f));
            }
            else
            {
                var lanternPivot = Pivot("LanternPivot", rFore, new Vector3(0.04f * s, -0.28f * s, 0.10f * s));
                anim.lantern = lanternPivot;
                Part("LanternCap", PrimitiveType.Cylinder, lanternPivot, new Vector3(0f, 0.02f, 0f), new Vector3(0.24f, 0.038f, 0.24f), bronzeMat);
                Part("LanternCage", PrimitiveType.Cylinder, lanternPivot, new Vector3(0f, -0.14f, 0f), new Vector3(0.18f, 0.13f, 0.18f), bronzeMat);
                Part("LanternCore", PrimitiveType.Sphere, lanternPivot, new Vector3(0f, -0.14f, 0f), new Vector3(0.16f, 0.20f, 0.16f), flameMat);

                var lt = lanternPivot.gameObject.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = new Color(1f, 0.74f, 0.30f);
                lt.intensity = 3.8f;
                lt.range = 6.8f;
                lt.shadows = LightShadows.None;

                Part("SpearShaft", PrimitiveType.Cylinder, torso, new Vector3(0.28f * s, 0.36f * s, -0.20f * s), new Vector3(0.045f * s, 1.24f * s, 0.045f * s), woodMat, new Vector3(-8f, 0f, -10f));
                Part("SpearTip", PrimitiveType.Sphere, torso, new Vector3(0.47f * s, 1.56f * s, -0.37f * s), new Vector3(0.08f * s, 0.28f * s, 0.035f * s), bronzeMat, new Vector3(-8f, 0f, -10f));
            }

            BuildSmoothLeg("LeftLeg", hips, -0.125f * s, -0.04f * s, s, armorMat, bronzeMat, woodMat, out var lLeg, out var lShin);
            BuildSmoothLeg("RightLeg", hips, 0.125f * s, -0.04f * s, s, armorMat, bronzeMat, woodMat, out var rLeg, out var rShin);
            anim.leftLeg = lLeg; anim.leftShin = lShin;
            anim.rightLeg = rLeg; anim.rightShin = rShin;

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
            var smoothSkin = QuickMat(new Color(0.84f, 0.67f, 0.54f), 0.16f);
            var eyeMat = QuickMat(new Color(0.07f, 0.08f, 0.10f), 0.78f);
            var goldMat = QuickMat(new Color(0.84f, 0.66f, 0.24f), 0.68f, 0.8f);

            var torso = Pivot("Torso", root, new Vector3(0f, 0.58f, 0f));
            anim.torso = torso;
            SmoothMeshLib.CreateMeshPart("TorsoMesh", SmoothMeshLib.TorsoPlayer(), torso, new Vector3(0f, 0.04f, 0f), Vector3.zero, Vector3.one, tunicMat);
            Part("Belt", PrimitiveType.Cylinder, torso, new Vector3(0f, -0.04f, 0f), new Vector3(0.42f, 0.045f, 0.28f), leatherMat);

            var head = Pivot("Head", torso, new Vector3(0f, 0.45f, 0.02f));
            anim.head = head;
            SmoothMeshLib.CreateMeshPart("HeadMesh", SmoothMeshLib.SculptedHead(), head, new Vector3(0f, 0.10f, 0f), Vector3.zero, Vector3.one, smoothSkin);
            Part("Eye_L", PrimitiveType.Sphere, head, new Vector3(-0.048f, 0.145f, 0.122f), new Vector3(0.026f, 0.022f, 0.018f), eyeMat);
            Part("Eye_R", PrimitiveType.Sphere, head, new Vector3(0.048f, 0.145f, 0.122f), new Vector3(0.026f, 0.022f, 0.018f), eyeMat);
            Part("Beard", PrimitiveType.Sphere, head, new Vector3(0f, 0.045f, 0.065f), new Vector3(0.19f, 0.15f, 0.15f), beardMat);
            Part("Hair", PrimitiveType.Sphere, head, new Vector3(0f, 0.16f, -0.03f), new Vector3(0.28f, 0.22f, 0.27f), beardMat);
            Part("CrownBand", PrimitiveType.Cylinder, head, new Vector3(0f, 0.22f, 0f), new Vector3(0.27f, 0.03f, 0.27f), goldMat);

            BuildSmoothArm("RightArm", torso, 0.26f, 0.30f, 1.0f, tunicMat, smoothSkin, leatherMat, out var rArm, out _);
            BuildSmoothArm("LeftArm", torso, -0.26f, 0.30f, 1.0f, tunicMat, smoothSkin, leatherMat, out var lArm, out _);
            anim.rightArm = rArm;
            anim.leftArm = lArm;

            Part("L_Thigh", PrimitiveType.Capsule, root, new Vector3(-0.13f, 0.26f, 0.24f), new Vector3(0.17f, 0.24f, 0.17f), leatherMat, new Vector3(88f, 0f, 0f));
            SmoothMeshLib.CreateMeshPart("L_Boot", SmoothMeshLib.CurvedBoot(), root, new Vector3(-0.13f, 0.10f, 0.46f), Vector3.zero, Vector3.one, leatherMat);
            Part("R_Thigh", PrimitiveType.Capsule, root, new Vector3(0.13f, 0.26f, 0.24f), new Vector3(0.17f, 0.24f, 0.17f), leatherMat, new Vector3(88f, 0f, 0f));
            SmoothMeshLib.CreateMeshPart("R_Boot", SmoothMeshLib.CurvedBoot(), root, new Vector3(0.13f, 0.10f, 0.46f), Vector3.zero, Vector3.one, leatherMat);

            return anim;
        }
    }
}
