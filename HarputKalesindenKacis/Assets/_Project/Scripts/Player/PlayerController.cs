using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HarputEscape
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement & Heading")]
        public float walkSpeed = 5.4f;
        public float crouchSpeed = 2.6f; // Shift: slow, silent walk (keys held still)
        public float turnRateDegrees = 132f; // Smooth A/D turn speed when cursor isn't locked
        public float gravity = -20f;

        [Header("Follow-Cam TPS (tracks character heading!)")]
        public Transform followCamera;
        public float cameraDistance = 5.4f;
        public float minDistance = 2.4f;
        public float maxDistance = 7.8f;
        public float cameraHeight = 1.80f;
        public float shoulderOffset = 0.44f;
        public float mouseSensitivity = 0.18f;
        public float pitchMin = -16f;
        public float pitchMax = 42f;
        public float cameraFollowSmooth = 9.5f;

        [Header("Distraction Stone")]
        public float maxThrowDistance = 14f;
        public float distractionRadius = 10.5f;

        public bool IsCrouching { get; private set; }
        public bool IsHidden { get; private set; }
        public bool IsCursorLocked => Cursor.lockState == CursorLockMode.Locked;
        public Vector3 Position => transform.position;

        // CreatePrimitive() needs these at runtime; the references stop WebGL stripping them
        private SphereCollider _keepSphereCollider;
        private CapsuleCollider _keepCapsuleCollider;

        private CharacterController _cc;
        private CharacterAnimator _anim;
        private ShadowExposure _shadow;
        private float _verticalVel;
        private float _stepTimer;
        private bool _wasCloaked;
        private Renderer[] _renderers;
        private Color[] _baseColors;
        private float _shakeTimer;
        private float _camYaw;
        private float _pitch = 13f;
        private float _freeLookOffset;
        private Vector3 _preHidePosition;
        private GameState _lastObservedState = GameState.Menu;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _anim = GetComponent<CharacterAnimator>();
            _shadow = GetComponent<ShadowExposure>();
            _renderers = GetComponentsInChildren<Renderer>(true); // the belt keys start inactive
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i].material.HasProperty("_BaseColor"))
                    _baseColors[i] = _renderers[i].material.GetColor("_BaseColor");
            }
            if (followCamera == null && Camera.main != null)
                followCamera = Camera.main.transform;
            _camYaw = transform.eulerAngles.y;
        }

        private void Start()
        {
            ApplyPreferredCursorLock();
        }

        private void OnDisable()
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void ApplyPreferredCursorLock()
        {
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
            {
                bool lockIt = GameManager.Instance.PreferredCursorLocked;
                Cursor.lockState = lockIt ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !lockIt;
            }
        }

        public void SetHidden(bool hidden, Vector3 anchorPos)
        {
            if (hidden && !IsHidden)
                _preHidePosition = transform.position;

            IsHidden = hidden;
            if (GameManager.Instance != null)
                GameManager.Instance.IsPlayerHidden = hidden;
            foreach (var r in _renderers) r.enabled = !hidden;

            _cc.enabled = false;
            if (hidden)
            {
                transform.position = new Vector3(anchorPos.x, transform.position.y, anchorPos.z);
            }
            else if (_preHidePosition != Vector3.zero)
            {
                transform.position = _preHidePosition;
            }
            _cc.enabled = true;
        }

        public void PlayReach() => _anim?.TriggerReach();

        public void TriggerMicroShake(float duration = 0.16f)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void Update()
        {
            GameState curState = GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing;
            if (_anim != null) _anim.IsCaught = curState == GameState.Lost;
            if (curState != GameState.Playing)
            {
                _lastObservedState = curState;
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                return;
            }

            if (_lastObservedState != GameState.Playing)
            {
                _lastObservedState = GameState.Playing;
                ApplyPreferredCursorLock();
            }

            if (_shadow != null && GameManager.Instance != null)
            {
                GameManager.Instance.IsPlayerInSunlight = _shadow.IsInSunlight && !IsHidden;
                GameManager.Instance.IsInMinareShadow = _shadow.IsInMinareShadow;
            }

            HandleCameraInput();

            if (!IsHidden)
            {
                HandleMovement();
                HandleActions();
                UpdateCloakVisual();
            }
            UpdateFollowTPSCamera();
        }

        private void HandleCameraInput()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null && kb.tabKey.wasPressedThisFrame)
            {
                bool lockNow = Cursor.lockState != CursorLockMode.Locked;
                Cursor.lockState = lockNow ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !lockNow;
                if (GameManager.Instance != null)
                    GameManager.Instance.PreferredCursorLocked = lockNow;
                _freeLookOffset = 0f;
            }

            if (mouse == null) return;

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                cameraDistance = Mathf.Clamp(cameraDistance - Mathf.Sign(scroll) * 0.55f, minDistance, maxDistance);

            Vector2 delta = mouse.delta.ReadValue();
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                transform.Rotate(0f, delta.x * mouseSensitivity, 0f);
                _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, pitchMin, pitchMax);
                _freeLookOffset = 0f;
            }
            else if (mouse.rightButton.isPressed)
            {
                _freeLookOffset += delta.x * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, pitchMin, pitchMax);
            }
            else
            {
                _freeLookOffset = Mathf.Lerp(_freeLookOffset, 0f, Time.deltaTime * 5.0f);
            }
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

            Vector3 moveDir;
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                moveDir = transform.forward * v + transform.right * h;
            }
            else
            {
                if (Mathf.Abs(h) > 0.01f)
                {
                    float reverseFlip = v < -0.1f ? -0.8f : 1.0f;
                    transform.Rotate(0f, h * turnRateDegrees * reverseFlip * Time.deltaTime, 0f);
                }
                moveDir = transform.forward * v;
            }

            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();
            float speed = IsCrouching ? crouchSpeed : (v < -0.1f ? walkSpeed * 0.72f : walkSpeed);
            Vector3 move = moveDir * speed;

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            _verticalVel += gravity * Time.deltaTime;
            move.y = _verticalVel;
            _cc.Move(move * Time.deltaTime);

            if (moveDir.sqrMagnitude > 0.01f)
            {
                _stepTimer -= Time.deltaTime;
                if (_stepTimer <= 0f)
                {
                    _stepTimer = _anim != null ? _anim.StepInterval : IsCrouching ? 0.48f : 0.32f; // sound matches the feet
                    AudioManager.Instance?.PlayFootstep(IsCrouching);
                    if (!IsCrouching)
                    {
                        SpawnStepDust();
                        var gm = GameManager.Instance;
                        if (gm != null)
                        {
                            AudioManager.Instance?.PlayKeyJingle(gm.KeysCollected);
                            gm.EmitFootstepNoise(transform.position, gm.FootstepNoiseRadius);
                        }
                    }
                }
            }
        }

        private static Material CreateSafeUnlitMaterial(Color color)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            Material baseMat = Resources.Load<Material>("Materials/UnlitBase");
            Material mat = sh != null
                ? new Material(sh)
                : (baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Sprites/Default")));
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            return mat;
        }

        private void SpawnStepDust()
        {
            var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            puff.name = "StepDust";
            Destroy(puff.GetComponent<Collider>());
            puff.transform.position = transform.position + new Vector3(Random.Range(-0.14f, 0.14f), 0.10f, Random.Range(-0.14f, 0.14f));
            puff.transform.localScale = Vector3.one * 0.15f;
            puff.GetComponent<Renderer>().material = CreateSafeUnlitMaterial(new Color(0.76f, 0.72f, 0.64f, 0.42f));
            StartCoroutine(FadeAndDestroy(puff, 0.28f, 0.36f));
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

            if (kb != null && kb.fKey.wasPressedThisFrame)
                GameManager.Instance?.TryToggleEra(() => EraObject.CanReturnTo1122(transform.position));

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && followCamera != null)
            {
                if (Cursor.lockState != CursorLockMode.Locked &&
                    EventSystem.current != null &&
                    EventSystem.current.IsPointerOverGameObject())
                {
                    return;
                }

                if (GameManager.Instance != null && !GameManager.Instance.CanThrowStone)
                    return;

                Vector2 aimPoint = Cursor.lockState == CursorLockMode.Locked
                    ? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
                    : mouse.position.ReadValue();

                Ray ray = followCamera.GetComponent<Camera>().ScreenPointToRay(aimPoint);
                Vector3 target;
                Plane ground = new Plane(Vector3.up, new Vector3(0f, 0.12f, 0f));
                if (Physics.Raycast(ray, out RaycastHit physHit, 26f))
                    target = physHit.point;
                else if (ground.Raycast(ray, out float enter))
                    target = ray.GetPoint(enter);
                else
                    target = transform.position + transform.forward * 7f;

                Vector3 delta = target - transform.position;
                delta.y = 0f;
                if (delta.magnitude > maxThrowDistance)
                    target = transform.position + delta.normalized * maxThrowDistance;
                target.y = 0.25f;

                if (GameManager.Instance == null || GameManager.Instance.TryConsumeStoneCooldown(2.6f))
                {
                    _anim?.TriggerThrow();
                    StartCoroutine(ThrowStoneRoutine(transform.position + Vector3.up * 1.48f, target));
                }
            }
        }

        private IEnumerator ThrowStoneRoutine(Vector3 start, Vector3 target)
        {
            var stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            stone.name = "DistractionStone";
            stone.transform.localScale = Vector3.one * 0.20f;
            Destroy(stone.GetComponent<Collider>());
            var r = stone.GetComponent<Renderer>();
            Shader litSh = Shader.Find("Universal Render Pipeline/Lit");
            if (litSh != null) r.material = new Material(litSh);
            if (r.material.HasProperty("_BaseColor"))
                r.material.SetColor("_BaseColor", new Color(0.86f, 0.81f, 0.68f));

            float dur = 0.30f, t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                Vector3 pos = Vector3.Lerp(start, target, u);
                pos.y += Mathf.Sin(u * Mathf.PI) * 2.1f;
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
            var mat = CreateSafeUnlitMaterial(new Color(0.95f, 0.86f, 0.45f, 0.85f));
            r.material = mat;

            float dur = 0.55f, t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = t / dur;
                float s = Mathf.Lerp(0.5f, 6.8f, u);
                ring.transform.localScale = new Vector3(s, 0.02f, s);
                Color col = Color.Lerp(new Color(0.95f, 0.86f, 0.45f, 0.9f), new Color(0.95f, 0.86f, 0.45f, 0f), u);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                else mat.color = col;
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

        private void UpdateFollowTPSCamera()
        {
            if (followCamera == null) return;

            float targetYaw = transform.eulerAngles.y + _freeLookOffset;
            _camYaw = Mathf.LerpAngle(_camYaw, targetYaw, Time.deltaTime * cameraFollowSmooth);

            Quaternion orbit = Quaternion.Euler(_pitch, _camYaw, 0f);
            float crouchDrop = IsCrouching ? 0.15f : 0f;
            Vector3 pivot = transform.position + Vector3.up * (cameraHeight - crouchDrop) + (Quaternion.Euler(0f, _camYaw, 0f) * Vector3.right * shoulderOffset);
            Vector3 backDir = orbit * Vector3.back;
            float targetDist = cameraDistance;

            if (Physics.SphereCast(pivot, 0.28f, backDir, out RaycastHit hit, cameraDistance))
            {
                if (!hit.transform.IsChildOf(transform) && hit.transform != transform)
                    targetDist = Mathf.Clamp(hit.distance - 0.18f, 1.05f, cameraDistance);
            }

            Vector3 desired = pivot + backDir * targetDist;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                desired += Random.insideUnitSphere * 0.16f;
            }

            followCamera.position = Vector3.Lerp(followCamera.position, desired, Time.deltaTime * (cameraFollowSmooth + 3f));
            Vector3 lookTarget = pivot + orbit * Vector3.forward * 12f;
            followCamera.rotation = Quaternion.Slerp(followCamera.rotation, Quaternion.LookRotation(lookTarget - followCamera.position, Vector3.up), Time.deltaTime * (cameraFollowSmooth + 4f));
        }
    }
}
