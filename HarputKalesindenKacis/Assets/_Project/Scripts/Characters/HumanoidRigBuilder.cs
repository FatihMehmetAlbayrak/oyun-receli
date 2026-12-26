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

            var torso = Pivot("Torso", root, new Vector3(0f, 1.05f, 0f));
            anim.torso = torso;

            // Chest & tunic skirt
            Part("Chest", PrimitiveType.Cube, torso, new Vector3(0f, 0.14f, 0f), new Vector3(0.46f, 0.54f, 0.27f), tunicMat);
            Part("Belt", PrimitiveType.Cube, torso, new Vector3(0f, -0.11f, 0f), new Vector3(0.49f, 0.10f, 0.30f), leatherMat);
            Part("BeltBuckle", PrimitiveType.Cube, torso, new Vector3(0f, -0.11f, 0.155f), new Vector3(0.11f, 0.08f, 0.04f), ironMat);
            Part("TunicTail", PrimitiveType.Cube, torso, new Vector3(0f, -0.27f, 0f), new Vector3(0.48f, 0.24f, 0.29f), tunicMat);

            // Shoulders & Mantle
            Part("Mantle", PrimitiveType.Cube, torso, new Vector3(0f, 0.39f, -0.02f), new Vector3(0.58f, 0.12f, 0.36f), cloakMat);

            // Flowing cloak pivot at upper back
            var capePivot = Pivot("CapePivot", torso, new Vector3(0f, 0.36f, -0.15f));
            anim.cape = capePivot;
            Part("CapeCloth", PrimitiveType.Cube, capePivot, new Vector3(0f, -0.46f, -0.03f), new Vector3(0.50f, 0.92f, 0.06f), cloakMat);

            // Head & Hood
            var head = Pivot("Head", root, new Vector3(0f, 1.56f, 0f));
            anim.head = head;
            Part("Neck", PrimitiveType.Cylinder, head, new Vector3(0f, -0.08f, 0f), new Vector3(0.14f, 0.08f, 0.14f), skinMat);
            Part("Skull", PrimitiveType.Sphere, head, new Vector3(0f, 0.08f, 0.01f), new Vector3(0.28f, 0.31f, 0.29f), skinMat);
            Part("HoodBack", PrimitiveType.Cube, head, new Vector3(0f, 0.12f, -0.05f), new Vector3(0.34f, 0.32f, 0.28f), cloakMat);
            Part("HoodRim", PrimitiveType.Cube, head, new Vector3(0f, 0.24f, 0.04f), new Vector3(0.32f, 0.08f, 0.22f), cloakMat);

            // Arms + broken shackles
            var lArm = Pivot("LeftArm", torso, new Vector3(-0.30f, 0.33f, 0f));
            var rArm = Pivot("RightArm", torso, new Vector3(0.30f, 0.33f, 0f));
            anim.leftArm = lArm;
            anim.rightArm = rArm;

            Part("L_Upper", PrimitiveType.Capsule, lArm, new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.24f, 0.14f), tunicMat);
            Part("L_Hand", PrimitiveType.Sphere, lArm, new Vector3(0f, -0.49f, 0f), new Vector3(0.11f, 0.11f, 0.11f), skinMat);
            Part("L_Shackle", PrimitiveType.Cylinder, lArm, new Vector3(0f, -0.40f, 0f), new Vector3(0.15f, 0.03f, 0.15f), ironMat);

            Part("R_Upper", PrimitiveType.Capsule, rArm, new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.24f, 0.14f), tunicMat);
            Part("R_Hand", PrimitiveType.Sphere, rArm, new Vector3(0f, -0.49f, 0f), new Vector3(0.11f, 0.11f, 0.11f), skinMat);
            Part("R_Shackle", PrimitiveType.Cylinder, rArm, new Vector3(0f, -0.40f, 0f), new Vector3(0.15f, 0.03f, 0.15f), ironMat);

            // Legs & Boots
            var lLeg = Pivot("LeftLeg", root, new Vector3(-0.13f, 0.78f, 0f));
            var rLeg = Pivot("RightLeg", root, new Vector3(0.13f, 0.78f, 0f));
            anim.leftLeg = lLeg;
            anim.rightLeg = rLeg;

            Part("L_Thigh", PrimitiveType.Capsule, lLeg, new Vector3(0f, -0.28f, 0f), new Vector3(0.17f, 0.30f, 0.17f), leatherMat);
            Part("L_Boot", PrimitiveType.Cube, lLeg, new Vector3(0f, -0.68f, 0.06f), new Vector3(0.16f, 0.18f, 0.28f), leatherMat);

            Part("R_Thigh", PrimitiveType.Capsule, rLeg, new Vector3(0f, -0.28f, 0f), new Vector3(0.17f, 0.30f, 0.17f), leatherMat);
            Part("R_Boot", PrimitiveType.Cube, rLeg, new Vector3(0f, -0.68f, 0.06f), new Vector3(0.16f, 0.18f, 0.28f), leatherMat);

            return anim;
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
            float s = isCommander ? 1.18f : 1.0f;

            var torso = Pivot("Torso", root, new Vector3(0f, 1.08f * s, 0f));
            anim.torso = torso;

            Part("Cuirass", PrimitiveType.Cube, torso, new Vector3(0f, 0.14f * s, 0f), new Vector3(0.50f * s, 0.56f * s, 0.30f * s), armorMat);
            Part("KaftanSkirt", PrimitiveType.Cube, torso, new Vector3(0f, -0.26f * s, 0f), new Vector3(0.52f * s, 0.32f * s, 0.32f * s), clothMat);
            Part("Belt", PrimitiveType.Cube, torso, new Vector3(0f, -0.09f * s, 0f), new Vector3(0.53f * s, 0.10f * s, 0.33f * s), bronzeMat);

            // Pauldrons
            Part("L_Pauldron", PrimitiveType.Sphere, torso, new Vector3(-0.32f * s, 0.34f * s, 0f), new Vector3(0.24f * s, 0.20f * s, 0.26f * s), bronzeMat);
            Part("R_Pauldron", PrimitiveType.Sphere, torso, new Vector3(0.32f * s, 0.34f * s, 0f), new Vector3(0.24f * s, 0.20f * s, 0.26f * s), bronzeMat);

            if (isCommander)
            {
                var capePivot = Pivot("CommanderCape", torso, new Vector3(0f, 0.38f * s, -0.18f * s));
                anim.cape = capePivot;
                Part("Cape", PrimitiveType.Cube, capePivot, new Vector3(0f, -0.52f * s, -0.03f), new Vector3(0.60f * s, 1.15f * s, 0.06f), clothMat);
            }

            // Head & Pointed Artuklu Helmet
            var head = Pivot("Head", root, new Vector3(0f, 1.60f * s, 0f));
            anim.head = head;
            Part("Neck", PrimitiveType.Cylinder, head, new Vector3(0f, -0.08f * s, 0f), new Vector3(0.15f * s, 0.08f * s, 0.15f * s), skinMat);
            Part("Skull", PrimitiveType.Sphere, head, new Vector3(0f, 0.08f * s, 0f), new Vector3(0.29f * s, 0.32f * s, 0.30f * s), skinMat);
            Part("HelmRim", PrimitiveType.Cylinder, head, new Vector3(0f, 0.16f * s, 0f), new Vector3(0.34f * s, 0.07f * s, 0.34f * s), bronzeMat);
            Part("HelmDome", PrimitiveType.Sphere, head, new Vector3(0f, 0.22f * s, 0f), new Vector3(0.31f * s, 0.26f * s, 0.31f * s), bronzeMat);
            Part("HelmSpire", PrimitiveType.Cylinder, head, new Vector3(0f, 0.40f * s, 0f), new Vector3(0.06f * s, 0.15f * s, 0.06f * s), bronzeMat);
            if (isCommander)
            {
                Part("Plume", PrimitiveType.Cube, head, new Vector3(0f, 0.50f * s, -0.08f * s), new Vector3(0.08f * s, 0.22f * s, 0.26f * s), clothMat);
            }

            // Left arm + shield or spear
            var lArm = Pivot("LeftArm", torso, new Vector3(-0.33f * s, 0.31f * s, 0f));
            anim.leftArm = lArm;
            Part("L_Arm", PrimitiveType.Capsule, lArm, new Vector3(0f, -0.22f * s, 0f), new Vector3(0.15f * s, 0.24f * s, 0.15f * s), armorMat);
            Part("RoundShield", PrimitiveType.Cylinder, lArm, new Vector3(-0.10f * s, -0.30f * s, 0.16f * s), new Vector3(0.62f * s, 0.04f, 0.62f * s), bronzeMat, new Vector3(0f, 0f, 90f));
            Part("ShieldBoss", PrimitiveType.Sphere, lArm, new Vector3(-0.13f * s, -0.30f * s, 0.16f * s), new Vector3(0.18f * s, 0.18f * s, 0.18f * s), clothMat);

            // Right arm + spear or lantern
            var rArm = Pivot("RightArm", torso, new Vector3(0.33f * s, 0.31f * s, 0f));
            anim.rightArm = rArm;
            Part("R_Arm", PrimitiveType.Capsule, rArm, new Vector3(0f, -0.22f * s, 0f), new Vector3(0.15f * s, 0.24f * s, 0.15f * s), armorMat);

            if (isCommander)
            {
                Part("SwordBlade", PrimitiveType.Cube, rArm, new Vector3(0f, -0.26f * s, 0.52f * s), new Vector3(0.06f * s, 0.10f * s, 1.05f * s), bronzeMat);
                Part("SwordGuard", PrimitiveType.Cube, rArm, new Vector3(0f, -0.26f * s, 0.10f * s), new Vector3(0.28f * s, 0.06f * s, 0.06f * s), bronzeMat);
            }
            else
            {
                // Lantern held forward
                var lanternPivot = Pivot("LanternPivot", rArm, new Vector3(0.06f, -0.44f, 0.18f));
                anim.lantern = lanternPivot;
                Part("LanternFrame", PrimitiveType.Cube, lanternPivot, new Vector3(0f, -0.14f, 0f), new Vector3(0.20f, 0.26f, 0.20f), bronzeMat);
                Part("LanternCore", PrimitiveType.Sphere, lanternPivot, new Vector3(0f, -0.14f, 0f), new Vector3(0.15f, 0.18f, 0.15f), flameMat);

                var lt = lanternPivot.gameObject.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = new Color(1f, 0.74f, 0.30f);
                lt.intensity = 3.8f;
                lt.range = 6.8f;
                lt.shadows = LightShadows.None;

                // Spear leaning along back/side
                Part("SpearShaft", PrimitiveType.Cylinder, torso, new Vector3(0.28f, 0.35f, -0.18f), new Vector3(0.05f, 1.15f, 0.05f), woodMat, new Vector3(-8f, 0f, -10f));
                Part("SpearTip", PrimitiveType.Cube, torso, new Vector3(0.45f, 1.48f, -0.34f), new Vector3(0.08f, 0.26f, 0.05f), bronzeMat, new Vector3(-8f, 0f, -10f));
            }

            // Legs & Boots
            var lLeg = Pivot("LeftLeg", root, new Vector3(-0.14f * s, 0.80f * s, 0f));
            var rLeg = Pivot("RightLeg", root, new Vector3(0.14f * s, 0.80f * s, 0f));
            anim.leftLeg = lLeg;
            anim.rightLeg = rLeg;

            Part("L_Leg", PrimitiveType.Capsule, lLeg, new Vector3(0f, -0.29f * s, 0f), new Vector3(0.18f * s, 0.30f * s, 0.18f * s), armorMat);
            Part("L_Boot", PrimitiveType.Cube, lLeg, new Vector3(0f, -0.69f * s, 0.06f * s), new Vector3(0.18f * s, 0.18f * s, 0.30f * s), woodMat);

            Part("R_Leg", PrimitiveType.Capsule, rLeg, new Vector3(0f, -0.29f * s, 0f), new Vector3(0.18f * s, 0.30f * s, 0.18f * s), armorMat);
            Part("R_Boot", PrimitiveType.Cube, rLeg, new Vector3(0f, -0.69f * s, 0.06f * s), new Vector3(0.18f * s, 0.18f * s, 0.30f * s), woodMat);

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

            var torso = Pivot("Torso", root, new Vector3(0f, 0.56f, 0f));
            anim.torso = torso;
            Part("Chest", PrimitiveType.Cube, torso, new Vector3(0f, 0.16f, 0f), new Vector3(0.46f, 0.52f, 0.28f), tunicMat);
            Part("Sash", PrimitiveType.Cube, torso, new Vector3(0f, -0.06f, 0f), new Vector3(0.48f, 0.10f, 0.30f), leatherMat);

            var head = Pivot("Head", torso, new Vector3(0f, 0.54f, 0.03f));
            anim.head = head;
            Part("Skull", PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.28f, 0.31f, 0.29f), skinMat);
            Part("Beard", PrimitiveType.Cube, head, new Vector3(0f, -0.09f, 0.10f), new Vector3(0.22f, 0.16f, 0.14f), beardMat);
            Part("Hair", PrimitiveType.Cube, head, new Vector3(0f, 0.12f, -0.03f), new Vector3(0.30f, 0.14f, 0.26f), beardMat);

            var rArm = Pivot("RightArm", torso, new Vector3(0.28f, 0.30f, 0.05f));
            anim.rightArm = rArm;
            Part("R_Arm", PrimitiveType.Capsule, rArm, new Vector3(0f, -0.20f, 0.10f), new Vector3(0.14f, 0.22f, 0.14f), tunicMat, new Vector3(50f, 0f, 0f));

            var lArm = Pivot("LeftArm", torso, new Vector3(-0.28f, 0.30f, 0.04f));
            anim.leftArm = lArm;
            Part("L_Arm", PrimitiveType.Capsule, lArm, new Vector3(0f, -0.20f, 0.10f), new Vector3(0.14f, 0.22f, 0.14f), tunicMat, new Vector3(45f, 0f, 0f));

            // Seated bent legs
            Part("L_Thigh", PrimitiveType.Capsule, root, new Vector3(-0.14f, 0.26f, 0.26f), new Vector3(0.17f, 0.26f, 0.17f), leatherMat, new Vector3(88f, 0f, 0f));
            Part("R_Thigh", PrimitiveType.Capsule, root, new Vector3(0.14f, 0.26f, 0.26f), new Vector3(0.17f, 0.26f, 0.17f), leatherMat, new Vector3(88f, 0f, 0f));

            return anim;
        }
    }
}
