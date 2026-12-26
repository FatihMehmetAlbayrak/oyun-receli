using UnityEngine;

namespace HarputEscape
{
    public class WaterScroller : MonoBehaviour
    {
        public Vector2 speed = new Vector2(0.03f, 0.045f);
        private Renderer _r;
        private Vector2 _offset;

        private void Awake()
        {
            _r = GetComponent<Renderer>();
        }

        private void Update()
        {
            if (_r == null) return;
            _offset += speed * Time.deltaTime;
            if (_r.material.HasProperty("_BaseMap"))
                _r.material.SetTextureOffset("_BaseMap", _offset);
        }
    }
}
