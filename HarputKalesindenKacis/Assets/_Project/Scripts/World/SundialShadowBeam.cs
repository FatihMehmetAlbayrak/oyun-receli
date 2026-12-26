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
        public float startYaw = -26f;
        public float endYaw = 34f;
        private Vector3 _basePos;

        private void Awake()
        {
            _basePos = transform.position;
            if (beamRenderer == null) beamRenderer = GetComponentInChildren<Renderer>();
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
                    new Color(0.95f, 0.45f, 0.14f, 0.56f),
                    p);
                beamRenderer.material.SetColor("_BaseColor", c);
            }
        }
    }
}
