using UnityEngine;

namespace HarputEscape
{
    public class DawnLighting : MonoBehaviour
    {
        public Light directionalLight;
        public Camera targetCamera;
        public Color nightLightColor = new Color(0.28f, 0.36f, 0.58f);
        public Color dawnLightColor = new Color(1.0f, 0.56f, 0.24f);
        public Color nightBgColor = new Color(0.05f, 0.07f, 0.14f);
        public Color dawnBgColor = new Color(0.86f, 0.44f, 0.22f);
        public float minIntensity = 0.55f;
        public float maxIntensity = 1.65f;
        public bool dramaticRampartMode;

        private void Update()
        {
            float p = GameManager.Instance != null ? GameManager.Instance.DawnProgress : 0f;
            float t = dramaticRampartMode ? Mathf.Clamp01(0.25f + p * 0.75f) : p * 0.55f;

            if (directionalLight != null)
            {
                directionalLight.color = Color.Lerp(nightLightColor, dawnLightColor, t);
                directionalLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
                directionalLight.transform.rotation = Quaternion.Euler(Mathf.Lerp(26f, 44f, t), Mathf.Lerp(-35f, 18f, t), 0f);
            }

            if (targetCamera != null)
            {
                targetCamera.clearFlags = CameraClearFlags.SolidColor;
                targetCamera.backgroundColor = Color.Lerp(nightBgColor, dawnBgColor, t);
            }

            RenderSettings.ambientLight = Color.Lerp(
                new Color(0.14f, 0.17f, 0.26f),
                new Color(0.45f, 0.28f, 0.22f),
                t);
        }
    }
}
