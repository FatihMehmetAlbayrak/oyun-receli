using UnityEngine;

namespace HarputEscape
{
    public class DawnLighting : MonoBehaviour
    {
        public Light directionalLight;
        public Camera targetCamera;
        public Color nightLightColor = new Color(0.42f, 0.50f, 0.72f);
        public Color dawnLightColor = new Color(1.0f, 0.64f, 0.34f);
        public Color todayLightColor = new Color(0.84f, 0.88f, 0.98f);
        public Color nightBgColor = new Color(0.08f, 0.11f, 0.20f);
        public Color dawnBgColor = new Color(0.86f, 0.48f, 0.26f);
        public Color todayBgColor = new Color(0.18f, 0.25f, 0.40f);
        public float minIntensity = 1.28f;
        public float maxIntensity = 2.05f;
        public bool dramaticRampartMode;
        public float fixedProgress = -1f; // >= 0 locks the time of day (final cinematic)

        private void Update()
        {
            float p = GameManager.Instance != null ? GameManager.Instance.DawnProgress : 0f;
            if (fixedProgress >= 0f) p = fixedProgress;
            float t = dramaticRampartMode ? Mathf.Clamp01(0.28f + p * 0.72f) : p * 0.58f;
            bool today = GameManager.Instance != null && GameManager.Instance.IsEraToday;

            if (directionalLight != null)
            {
                Color baseCol = Color.Lerp(nightLightColor, dawnLightColor, t);
                directionalLight.color = today ? Color.Lerp(baseCol, todayLightColor, 0.55f) : baseCol;
                directionalLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, t) * (today ? 1.12f : 1f);
                directionalLight.transform.rotation = Quaternion.Euler(Mathf.Lerp(30f, 46f, t), Mathf.Lerp(-35f, 18f, t), 0f);
            }

            if (targetCamera != null)
            {
                targetCamera.clearFlags = CameraClearFlags.SolidColor;
                Color bg = Color.Lerp(nightBgColor, dawnBgColor, t);
                targetCamera.backgroundColor = today ? Color.Lerp(bg, todayBgColor, 0.50f) : bg;
            }

            Color amb = Color.Lerp(
                new Color(0.38f, 0.42f, 0.52f),
                new Color(0.58f, 0.44f, 0.34f),
                t);
            if (today)
                amb = Color.Lerp(amb, new Color(0.46f, 0.52f, 0.64f), 0.45f);
            RenderSettings.ambientLight = amb;
        }
    }
}
