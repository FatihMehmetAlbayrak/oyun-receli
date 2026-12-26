using UnityEngine;

namespace HarputEscape
{
    public class TorchFlicker : MonoBehaviour
    {
        public Light targetLight;
        public Transform flameTransform;
        public float baseIntensity = 5.5f;
        public float amplitude = 1.25f;
        public float speed = 8.5f;
        private float _seed;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            _seed = Random.Range(0f, 100f);
            if (targetLight == null) targetLight = GetComponent<Light>();
            if (targetLight != null) baseIntensity = targetLight.intensity;
            if (flameTransform != null) _baseScale = flameTransform.localScale;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(_seed, Time.time * speed);
            if (targetLight != null)
                targetLight.intensity = baseIntensity + (n - 0.5f) * amplitude;
            if (flameTransform != null)
            {
                float s = 0.88f + n * 0.28f;
                flameTransform.localScale = new Vector3(_baseScale.x * (0.94f + n * 0.14f), _baseScale.y * s, _baseScale.z * (0.94f + n * 0.14f));
            }
        }
    }
}
