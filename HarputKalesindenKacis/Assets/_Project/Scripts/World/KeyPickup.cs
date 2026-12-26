using UnityEngine;
using UnityEngine.InputSystem;

namespace HarputEscape
{
    public class KeyPickup : MonoBehaviour
    {
        public int keyNumber = 1;
        public float pickupRadius = 2.1f;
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

            transform.Rotate(Vector3.up, 80f * Time.deltaTime, Space.World);
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 3.0f) * 0.16f);

            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            if (_player == null)
                _player = FindAnyObjectByType<PlayerController>();
            if (_player == null) return;

            float dist = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(_player.Position.x, 0f, _player.Position.z));

            if (dist <= pickupRadius + 0.8f)
                GameManager.Instance?.SetInteractPrompt($"[E] {keyNumber}. Anahtar'ı Al");

            if (dist <= pickupRadius)
            {
                bool pressE = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
                if (autoCollectOnTouch || pressE)
                {
                    _collected = true;
                    _player.PlayReach();
                    _player.TriggerMicroShake(0.12f);
                    // Collect key BEFORE visual burst so an effect failure can never block progression
                    GameManager.Instance?.CollectKey(keyNumber);
                    GameManager.Instance?.RaiseAlarm(transform.position);
                    SpawnGoldBurst(transform.position);
                    Destroy(gameObject);
                }
            }
        }

        private void SpawnGoldBurst(Vector3 pos)
        {
            var go = new GameObject("KeyBurst");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.4f;
            main.startLifetime = 0.55f;
            main.startSpeed = 4.2f;
            main.startSize = 0.18f;
            main.startColor = new Color(1f, 0.85f, 0.28f);
            main.loop = false;
            var em = ps.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.25f;
            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                Shader shdr = Shader.Find("Universal Render Pipeline/Unlit");
                Material baseMat = Resources.Load<Material>("Materials/UnlitBase");
                Material pMat = shdr != null
                    ? new Material(shdr)
                    : (baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Sprites/Default")));
                pMat.SetColor("_BaseColor", new Color(1f, 0.86f, 0.28f));
                psr.material = pMat;
            }
            ps.Play();
            Destroy(go, 1.5f);
        }
    }
}
