using UnityEngine;

namespace HarputEscape
{
    public class ShadowExposure : MonoBehaviour
    {
        public bool activeOnThisLevel;
        public Light sunLight;
        public bool IsInSunlight { get; private set; }
        public bool IsInMinareShadow { get; private set; }
        private SundialShadowBeam _beam;

        private void Start()
        {
            _beam = FindAnyObjectByType<SundialShadowBeam>();
            if (sunLight == null)
            {
                foreach (var lt in FindObjectsByType<Light>())
                {
                    if (lt.type == LightType.Directional)
                    {
                        sunLight = lt;
                        break;
                    }
                }
            }
        }

        private void Update()
        {
            IsInMinareShadow = _beam != null && _beam.Contains(transform.position);
            if (!activeOnThisLevel || sunLight == null || IsInMinareShadow)
            {
                IsInSunlight = false;
                return;
            }

            float dawn = GameManager.Instance != null ? GameManager.Instance.DawnProgress : 0f;
            if (dawn < 0.20f)
            {
                IsInSunlight = false;
                return;
            }

            Vector3 dirToSun = -sunLight.transform.forward;
            Vector3 origin = transform.position + Vector3.up * 1.15f;
            bool blocked = Physics.Raycast(origin, dirToSun, 22f);
            IsInSunlight = !blocked;
        }
    }
}
