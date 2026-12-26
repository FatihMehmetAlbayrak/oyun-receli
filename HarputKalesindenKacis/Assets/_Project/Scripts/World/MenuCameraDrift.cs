using UnityEngine;

namespace HarputEscape
{
    public class MenuCameraDrift : MonoBehaviour
    {
        public Vector3 lookTarget = new Vector3(0f, 3.2f, 10f);
        public float orbitRadius = 17f;
        public float height = 7.8f;
        public float speed = 0.16f;
        public float baseAngle = -14f;
        public float swingAngle = 22f;

        private void Update()
        {
            float a = (baseAngle + Mathf.Sin(Time.time * speed) * swingAngle) * Mathf.Deg2Rad;
            Vector3 pos = lookTarget + new Vector3(Mathf.Sin(a) * orbitRadius, height, -Mathf.Cos(a) * orbitRadius);
            transform.position = pos;
            transform.LookAt(lookTarget);
        }
    }
}
