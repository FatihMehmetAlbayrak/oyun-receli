using UnityEngine;

namespace HarputEscape
{
    /// <summary>
    /// Visualizes Eğri Minare's giant sundial shadow sweeping across the Surlar exit gate
    /// as the countdown ticks down — turns the Harput landmark into a live gameplay indicator.
    /// </summary>
    public class SundialShadowBeam : MonoBehaviour
    {
        public Renderer beamRenderer;
        public float startYaw = 14f;   // approaches the gate...
        public float endYaw = 24.5f;    // ...and only leaves it as the countdown runs out
        private Vector3 _basePos;

        private void Awake()
        {
            _basePos = transform.position;
            if (beamRenderer == null) beamRenderer = GetComponentInChildren<Renderer>();
        }

        /// <summary>True while a point on the wall walk lies inside the drawn shadow strip.</summary>
        public bool Contains(Vector3 worldPos)
        {
            if (beamRenderer == null) return false;
            Vector3 p = beamRenderer.transform.InverseTransformPoint(worldPos);
            return Mathf.Abs(p.x) <= 0.5f && Mathf.Abs(p.z) <= 0.5f;
        }

        private void Update()
        {
            float p = GameManager.Instance != null ? GameManager.Instance.DawnProgress : 0f;
            float yaw = Mathf.Lerp(startYaw, endYaw, p);
            transform.position = _basePos;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (beamRenderer != null && beamRenderer.material.HasProperty("_BaseColor"))
            {
                Color c = Color.Lerp(
                    new Color(0.10f, 0.14f, 0.28f, 0.42f),
                    new Color(0.16f, 0.12f, 0.20f, 0.50f),
                    p);
                beamRenderer.material.SetColor("_BaseColor", c);
            }
        }
    }
}
