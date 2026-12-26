using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarputEscape
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 5.4f;
        public float crouchSpeed = 3.0f;
        public float turnSpeed = 14f;
        public float gravity = -20f;

        [Header("Camera Follow")]
        public Transform followCamera;
        public Vector3 cameraOffset = new Vector3(0f, 12.2f, -10.2f);
        public float cameraSmooth = 7f;

        [Header("Distraction Stone")]
        public float maxThrowDistance = 12f;
        public float distractionRadius = 10.0f;

        public bool IsCrouching { get; private set; }
        public bool IsHidden { get; private set; }
        public Vector3 Position => transform.position;

        private CharacterController _cc;
        private CharacterAnimator _anim;
        private ShadowExposure _shadow;
        private float _verticalVel;
        private float _stepTimer;
        private bool _wasCloaked;
        private Renderer[] _renderers;
        private Color[] _baseColors;
        private float _shakeTimer;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _anim = GetComponent<CharacterAnimator>();
            _shadow = GetComponent<ShadowExposure>();
            _renderers = GetComponentsInChildren<Renderer>();
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i].material.HasProperty("_BaseColor"))
                    _baseColors[i] = _renderers[i].material.GetColor("_BaseColor");
            }
            if (followCamera == null && Camera.main != null)
                followCamera = Camera.main.transform;
        }

        public void SetHidden(bool hidden, Vector3 anchorPos)
        {
            IsHidden = hidden;
            if (GameManager.Instance != null)
                GameManager.Instance.IsPlayerHidden = hidden;
            foreach (var r in _renderers) r.enabled = !hidden;
            if (hidden)
            {
                _cc.enabled = false;
                transform.position = new Vector3(anchorPos.x, transform.position.y, anchorPos.z);
                _cc.enabled = true;
            }
        }

        public void TriggerMicroShake(float duration = 0.16f)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            if (_shadow != null && GameManager.Instance != null)
                GameManager.Instance.IsPlayerInSunlight = _shadow.IsInSunlight && !IsHidden;

            if (!IsHidden)
            {
                HandleMovement();
                HandleActions();
                UpdateCloakVisual();
            }
            UpdateCamera();
        }

        private void HandleMovement()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            float h = 0f, v = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;

            IsCrouching = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            if (_anim != null) _anim.IsCrouching = IsCrouching;

            Vector3 dir = new Vector3(h, 0f, v);
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            float speed = IsCrouching ? crouchSpeed : walkSpeed;
            Vector3 move = dir * speed;

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            _verticalVel += gravity * Time.deltaTime;
            move.y = _verticalVel;
            _cc.Move(move * Time.deltaTime);

            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * turnSpeed);

                _stepTimer -= Time.deltaTime;
                if (_stepTimer <= 0f)
                {
                    _stepTimer = IsCrouching ? 0.48f : 0.30f;
                    AudioManager.Instance?.PlayFootstep(IsCrouching);
                    if (!IsCrouching) SpawnStepDust();
                }
            }
        }

        private void SpawnStepDust()
        {
            var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            puff.name = "StepDust";
            Destroy(puff.GetComponent<Collider>());
            puff.transform.position = transform.position + new Vector3(Random.Range(-0.18f, 0.18f), 0.10f, Random.Range(-0.18f, 0.18f));
            puff.transform.localScale = Vector3.one * 0.18f;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", new Color(0.76f, 0.72f, 0.64f, 0.45f));
            puff.GetComponent<Renderer>().material = mat;
            StartCoroutine(FadeAndDestroy(puff, 0.28f, 0.42f));
        }

        private IEnumerator FadeAndDestroy(GameObject go, float dur, float targetScale)
        {
            float t = 0f;
            Vector3 s0 = go.transform.localScale;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = t / dur;
                go.transform.localScale = Vector3.Lerp(s0, Vector3.one * targetScale, u);
                go.transform.position += Vector3.up * (Time.deltaTime * 0.4f);
                yield return null;
            }
            Destroy(go);
        }

        private void HandleActions()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null && kb.qKey.wasPressedThisFrame)
                GameManager.Instance?.TryUseCloak();

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && followCamera != null)
            {
                if (GameManager.Instance != null && !GameManager.Instance.CanThrowStone)
                    return;

                Ray ray = followCamera.GetComponent<Camera>().ScreenPointToRay(mouse.position.ReadValue());
                Plane ground = new Plane(Vector3.up, new Vector3(0f, 0.1f, 0f));
                if (ground.Raycast(ray, out float enter))
                {
                    Vector3 hit = ray.GetPoint(enter);
                    Vector3 delta = hit - transform.position;
                    delta.y = 0f;
                    if (delta.magnitude > maxThrowDistance)
                        hit = transform.position + delta.normalized * maxThrowDistance;
                    hit.y = 0.25f;

                    if (GameManager.Instance == null || GameManager.Instance.TryConsumeStoneCooldown(2.6f))
                    {
                        _anim?.TriggerThrow();
                        if (delta.sqrMagnitude > 0.1f)
                            transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
                        StartCoroutine(ThrowStoneRoutine(transform.position + Vector3.up * 1.25f, hit));
                    }
                }
            }
        }

        private IEnumerator ThrowStoneRoutine(Vector3 start, Vector3 target)
        {
            var stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            stone.name = "DistractionStone";
            stone.transform.localScale = Vector3.one * 0.22f;
            Destroy(stone.GetComponent<Collider>());
            var r = stone.GetComponent<Renderer>();
            r.material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            r.material.SetColor("_BaseColor", new Color(0.86f, 0.81f, 0.68f));

            float dur = 0.30f, t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                Vector3 pos = Vector3.Lerp(start, target, u);
                pos.y += Mathf.Sin(u * Mathf.PI) * 2.2f;
                stone.transform.position = pos;
                yield return null;
            }
            Destroy(stone);

            GameManager.Instance?.EmitDistraction(target, distractionRadius);
            StartCoroutine(SpawnSoundRipple(target));
        }

        private IEnumerator SpawnSoundRipple(Vector3 pos)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "SoundRipple";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.position = new Vector3(pos.x, 0.08f, pos.z);
            ring.transform.localScale = new Vector3(0.4f, 0.02f, 0.4f);

            var r = ring.GetComponent<Renderer>();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", new Color(0.95f, 0.86f, 0.45f, 0.85f));
            r.material = mat;

            float dur = 0.55f, t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = t / dur;
                float s = Mathf.Lerp(0.5f, 6.8f, u);
                ring.transform.localScale = new Vector3(s, 0.02f, s);
                mat.SetColor("_BaseColor", Color.Lerp(new Color(0.95f, 0.86f, 0.45f, 0.9f), new Color(0.95f, 0.86f, 0.45f, 0f), u));
                yield return null;
            }
            Destroy(ring);
        }

        private void UpdateCloakVisual()
        {
            bool cloaked = GameManager.Instance != null && GameManager.Instance.IsCloaked;
            if (cloaked == _wasCloaked) return;
            _wasCloaked = cloaked;

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (!_renderers[i].material.HasProperty("_BaseColor")) continue;
                Color c = cloaked ? Color.Lerp(_baseColors[i], new Color(0.45f, 0.34f, 0.24f), 0.65f) : _baseColors[i];
                _renderers[i].material.SetColor("_BaseColor", c);
            }
        }

        private void UpdateCamera()
        {
            if (followCamera == null) return;
            Vector3 desired = transform.position + cameraOffset;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                desired += Random.insideUnitSphere * 0.22f;
            }
            followCamera.position = Vector3.Lerp(followCamera.position, desired, Time.deltaTime * cameraSmooth);
            followCamera.LookAt(transform.position + Vector3.up * 0.7f);
        }
    }
}
