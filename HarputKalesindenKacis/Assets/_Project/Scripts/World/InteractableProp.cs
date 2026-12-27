using UnityEngine;
using UnityEngine.InputSystem;

namespace HarputEscape
{
    public enum InteractType { LoreHint, SwitchLever, CellPicklock, MilkPassage, FountainValve }

    public class InteractableProp : MonoBehaviour
    {
        public InteractType type = InteractType.LoreHint;
        public float interactRadius = 2.4f;
        public string promptText = "[E] İncele";
        public string messageText = "";
        public GameObject linkedBarrier;
        public Transform leverPivot;
        public Renderer statusRenderer;
        public Transform passagePointA;
        public Transform passagePointB;
        public bool oneShot = false;
        public GameObject activateOnUse;      // FountainValve: water jets
        public float noiseMaskRadius = 0f;    // FountainValve: area where the water covers footsteps

        private bool _used;
        private PlayerController _player;

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
        }

        private void Update()
        {
            if (oneShot && _used) return;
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
                GameManager.Instance?.SetInteractPrompt(promptText);
                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                {
                    Activate();
                }
            }
        }

        private void Activate()
        {
            if (type != InteractType.MilkPassage)
                _used = true;
            _player?.PlayReach();

            switch (type)
            {
                case InteractType.LoreHint:
                    AudioManager.Instance?.PlayUnlock();
                    GameManager.Instance?.ShowBanner(messageText, 5.5f);
                    break;
                case InteractType.SwitchLever:
                case InteractType.CellPicklock:
                    AudioManager.Instance?.PlayDoorOpen();
                    if (leverPivot != null) leverPivot.localRotation = Quaternion.Euler(42f, 0f, 0f);
                    if (statusRenderer != null && statusRenderer.material.HasProperty("_BaseColor"))
                    {
                        statusRenderer.material.SetColor("_BaseColor", new Color(0.24f, 0.90f, 0.45f));
                        if (statusRenderer.material.HasProperty("_EmissionColor"))
                            statusRenderer.material.SetColor("_EmissionColor", new Color(0.3f, 1.4f, 0.6f));
                    }
                    if (linkedBarrier != null)
                        linkedBarrier.SetActive(false);
                    GameManager.Instance?.MarkSwitchActivated();
                    GameManager.Instance?.ShowBanner(string.IsNullOrEmpty(messageText) ? "Geçit açıldı!" : messageText, 3.8f);
                    break;
                case InteractType.MilkPassage:
                    if (passagePointA != null && passagePointB != null && _player != null)
                    {
                        float dA = Vector3.Distance(_player.Position, passagePointA.position);
                        float dB = Vector3.Distance(_player.Position, passagePointB.position);
                        Vector3 dest = dA < dB ? passagePointB.position : passagePointA.position;
                        var cc = _player.GetComponent<CharacterController>();
                        if (cc != null) cc.enabled = false;
                        _player.transform.position = new Vector3(dest.x, _player.transform.position.y, dest.z);
                        if (cc != null) cc.enabled = true;
                        AudioManager.Instance?.PlayCloak();
                        GameManager.Instance?.ShowBanner(string.IsNullOrEmpty(messageText) ? "Süt harçlı çatlaktan sessizce sızdın!" : messageText, 3.2f);
                    }
                    break;
                case InteractType.FountainValve:
                    AudioManager.Instance?.PlayDoorOpen();
                    if (leverPivot != null) leverPivot.localRotation *= Quaternion.Euler(0f, 0f, 135f);
                    if (statusRenderer != null && statusRenderer.material.HasProperty("_BaseColor"))
                    {
                        statusRenderer.material.SetColor("_BaseColor", new Color(0.24f, 0.90f, 0.45f));
                        if (statusRenderer.material.HasProperty("_EmissionColor"))
                            statusRenderer.material.SetColor("_EmissionColor", new Color(0.3f, 1.4f, 0.6f));
                    }
                    if (activateOnUse != null)
                    {
                        activateOnUse.SetActive(true);
                        GameManager.Instance?.SetNoiseMask(activateOnUse.transform.position, noiseMaskRadius);
                        AudioManager.Instance?.PlayWaterAt(activateOnUse);
                    }
                    GameManager.Instance?.ShowBanner(messageText, 4.5f);
                    break;
            }
        }
    }
}
