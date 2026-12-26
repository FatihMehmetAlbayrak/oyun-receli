using UnityEngine;
using UnityEngine.InputSystem;

namespace HarputEscape
{
    public class KeyPickup : MonoBehaviour
    {
        public int keyNumber = 1;
        public float pickupRadius = 2.0f;
        public bool autoCollectOnTouch = true;

        private bool _collected;
        private PlayerController _player;
        private Vector3 _basePos;

        private void Start()
        {
            _basePos = transform.position;
            _player = FindAnyObjectByType<PlayerController>();
        }

        private void Update()
        {
            if (_collected) return;

            transform.Rotate(Vector3.up, 75f * Time.deltaTime, Space.World);
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 2.8f) * 0.14f);

            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            if (_player == null)
                _player = FindAnyObjectByType<PlayerController>();
            if (_player == null) return;

            float dist = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(_player.Position.x, 0f, _player.Position.z));

            if (dist <= pickupRadius)
            {
                bool pressE = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
                if (autoCollectOnTouch || pressE)
                {
                    _collected = true;
                    GameManager.Instance?.CollectKey(keyNumber);
                    Destroy(gameObject);
                }
            }
        }
    }
}
