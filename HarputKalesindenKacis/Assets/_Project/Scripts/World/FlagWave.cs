using UnityEngine;

namespace HarputEscape
{
    public class FlagWave : MonoBehaviour
    {
        public float speed = 2.6f;
        public float angle = 11f;
        public float phase;
        private Quaternion _baseRot;

        private void Awake()
        {
            _baseRot = transform.localRotation;
            if (phase == 0f) phase = transform.position.x * 0.7f + transform.position.z * 0.5f;
        }

        private void Update()
        {
            float w = Mathf.Sin(Time.time * speed + phase) * angle;
            float w2 = Mathf.Cos(Time.time * speed * 1.4f + phase) * (angle * 0.35f);
            transform.localRotation = _baseRot * Quaternion.Euler(w2, w, 0f);
        }
    }
}
