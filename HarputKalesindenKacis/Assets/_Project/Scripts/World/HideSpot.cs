using UnityEngine;
using UnityEngine.InputSystem;

namespace HarputEscape
{
    public class HideSpot : MonoBehaviour
    {
        public float interactRadius = 2.1f;
        public string label = "Saklan";

        private PlayerController _player;
        private bool _isPlayerInside;

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            if (_player == null)
                _player = FindAnyObjectByType<PlayerController>();
            if (_player == null) return;

            float dist = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(_player.Position.x, 0f, _player.Position.z));

            if (dist <= interactRadius)
            {
                string prompt = _isPlayerInside ? "[E] Çık" : $"[E] {label}";
                GameManager.Instance?.SetInteractPrompt(prompt);

                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                {
                    if (!_isPlayerInside && GameManager.Instance != null && GameManager.Instance.IsBeingChased)
                    {
                        GameManager.Instance.ShowBanner("Nöbetçi peşindeyken saklanamazsın — önce izini kaybettir!", 2.4f);
                        return;
                    }

                    _isPlayerInside = !_isPlayerInside;
                    _player.SetHidden(_isPlayerInside, transform.position);
                    AudioManager.Instance?.PlayCloak();
                    GameManager.Instance?.ShowBanner(
                        _isPlayerInside ? "Saklandın! Nöbetçi görüşünden gizlendin." : "Saklanma noktasından çıktın.",
                        2.2f);
                }
            }
            else if (_isPlayerInside)
            {
                _isPlayerInside = false;
                _player.SetHidden(false, _player.Position);
            }
        }
    }
}
