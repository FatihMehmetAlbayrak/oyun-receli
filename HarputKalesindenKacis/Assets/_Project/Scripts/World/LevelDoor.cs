using UnityEngine;
using UnityEngine.InputSystem;

namespace HarputEscape
{
    public class LevelDoor : MonoBehaviour
    {
        public int requiredKeys = 1;
        public float interactRadius = 2.9f;
        public Renderer indicatorRenderer;
        public string lockedMessage = "Kapı kilitli! Önce bu bölümün anahtarını bul.";

        private PlayerController _player;
        private bool _triggered;
        private float _msgCooldown;

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            UpdateVisual();
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += UpdateVisual;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= UpdateVisual;
        }

        private void UpdateVisual()
        {
            if (indicatorRenderer == null) return;
            bool unlocked = GameManager.Instance != null && GameManager.Instance.KeysCollected >= requiredKeys;
            Color c = unlocked ? new Color(0.22f, 0.92f, 0.48f) : new Color(0.88f, 0.22f, 0.22f);
            if (indicatorRenderer.material.HasProperty("_BaseColor"))
                indicatorRenderer.material.SetColor("_BaseColor", c);
            if (indicatorRenderer.material.HasProperty("_EmissionColor"))
                indicatorRenderer.material.SetColor("_EmissionColor", c * (unlocked ? 1.8f : 0.6f));
        }

        private void Update()
        {
            if (_triggered) return;
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            UpdateVisual();
            if (_msgCooldown > 0f) _msgCooldown -= Time.deltaTime;

            if (_player == null)
                _player = FindAnyObjectByType<PlayerController>();
            if (_player == null) return;

            float dist = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(_player.Position.x, 0f, _player.Position.z));

            if (dist <= interactRadius)
            {
                bool unlocked = GameManager.Instance == null || GameManager.Instance.KeysCollected >= requiredKeys;
                GameManager.Instance?.SetInteractPrompt(unlocked ? "[E] Kapıdan Geç" : "Kilitli — Anahtar Gerekli");
                bool pressE = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
                if (unlocked && (dist <= 1.8f || pressE))
                {
                    _triggered = true;
                    GameManager.Instance?.LoadNextLevelOrWin();
                }
                else if (!unlocked && _msgCooldown <= 0f)
                {
                    _msgCooldown = 2.6f;
                    GameManager.Instance?.ShowBanner(lockedMessage, 2.5f);
                }
            }
        }
    }
}
