using UnityEngine;

namespace HarputEscape
{
    public class GuardAI : MonoBehaviour
    {
        public Vector3[] patrolPoints;
        public float patrolSpeed = 2.6f;
        public float chaseSpeed = 4.0f;
        public float viewDistance = 7.6f;
        public float viewAngle = 62f;
        public float catchDistance = 1.25f;
        public float suspicionFillSpeed = 0.56f;
        public float suspicionDrainSpeed = 0.45f;
        public bool stationaryLookout;
        public float hearingMultiplier = 1f; // >1 on Surlar and Kale Bahçesi: these guards hear jingling keys from farther away

        private enum GuardState { Patrol, Investigate, Chase }
        private GuardState _state = GuardState.Patrol;
        private int _wpIndex;
        private float _waitTimer;
        private float _suspicion;
        private Vector3 _investigateTarget;
        private float _investigateMoveTimer;
        private float _investigateLookTimer;
        private PlayerController _player;
        private CharacterAnimator _anim;
        private Mesh _coneMesh;
        private MeshRenderer _coneRenderer;
        private Material _coneMaterial;
        private GameObject _alertMarker;
        private Material _alertMarkerMat;
        private bool _playedAlert;
        private float _baseYaw;

        // Alarm (3rd key taken). The chase stays just below the player's 5.4 m/s run, so escaping is hard but possible.
        private const float AlarmPatrol = 1.35f, AlarmChaseSpeed = 5.1f, AlarmSuspicion = 1.25f;
        private float _startleTimer;
        private static bool Alarm => GameManager.Instance != null && GameManager.Instance.IsAlarm;

        private const int ConeSegments = 22;

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            _anim = GetComponent<CharacterAnimator>();
            _baseYaw = transform.eulerAngles.y;
            if (patrolPoints == null || patrolPoints.Length == 0)
                patrolPoints = new[] { transform.position };

            BuildVisionCone();
            BuildAlertMarker();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDistractionSound += OnDistractionHeard;
                GameManager.Instance.OnFootstepNoise += OnFootstepHeard;
                GameManager.Instance.OnAlarmRaised += OnAlarmRaised;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDistractionSound -= OnDistractionHeard;
                GameManager.Instance.OnFootstepNoise -= OnFootstepHeard;
                GameManager.Instance.OnAlarmRaised -= OnAlarmRaised;
            }
        }

        private void OnAlarmRaised(Vector3 pos)
        {
            _startleTimer = 1.4f; // a short head start for the player
            if (stationaryLookout || _state == GuardState.Chase || IsWallBetween(pos)) return; // behind a wall: only patrols faster
            _state = GuardState.Investigate;
            _investigateTarget = new Vector3(pos.x, transform.position.y, pos.z);
            _investigateMoveTimer = 7f;
            _investigateLookTimer = 2.4f;
        }

        private void OnDistractionHeard(Vector3 pos, float radius)
        {
            if (Vector3.Distance(FlatPos(transform.position), FlatPos(pos)) <= radius && _state != GuardState.Chase)
            {
                _state = GuardState.Investigate;
                _investigateTarget = new Vector3(pos.x, transform.position.y, pos.z);
                _investigateMoveTimer = 4.8f;
                _investigateLookTimer = 2.4f;
            }
        }

        private void OnFootstepHeard(Vector3 pos, float radius)
        {
            if (_state == GuardState.Chase || IsPlayerSafeFromSight()) return;

            // Stone muffles sound: a wall in between shortens the hearing range
            float range = radius * hearingMultiplier;
            if (IsWallBetween(pos)) range *= 0.6f;

            if (Vector3.Distance(FlatPos(transform.position), FlatPos(pos)) <= range)
            {
                // Noise alone makes a guard suspicious but never starts a chase
                if (_suspicion < 0.40f) _suspicion = Mathf.Min(0.40f, _suspicion + 0.06f * hearingMultiplier);
                _state = GuardState.Investigate;
                _investigateTarget = new Vector3(pos.x, transform.position.y, pos.z);
                _investigateMoveTimer = 2.8f;
                _investigateLookTimer = 1.6f;
            }
        }

        private bool IsWallBetween(Vector3 noisePos)
        {
            Vector3 a = transform.position + Vector3.up * 1.4f;
            Vector3 b = new Vector3(noisePos.x, a.y, noisePos.z);
            return Physics.Linecast(a, b, out RaycastHit hit) &&
                   !hit.transform.IsChildOf(transform) &&
                   (_player == null || !hit.transform.IsChildOf(_player.transform));
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            if (_player == null)
                _player = FindAnyObjectByType<PlayerController>();

            float seenDist;
            bool seesPlayer = CheckVision(out seenDist);

            if (seesPlayer)
            {
                float sunBonus = (GameManager.Instance != null && GameManager.Instance.IsPlayerInSunlight) ? 1.40f : 1.0f;
                float distFactor = Mathf.Lerp(1.55f, 0.72f, Mathf.Clamp01(seenDist / Mathf.Max(1f, viewDistance)));
                _suspicion = Mathf.Clamp01(_suspicion + Time.deltaTime * suspicionFillSpeed * sunBonus * distFactor * (Alarm ? AlarmSuspicion : 1f));
                if (!_playedAlert && _suspicion > 0.22f)
                {
                    _playedAlert = true;
                    AudioManager.Instance?.PlayAlert();
                    _player?.TriggerMicroShake(0.14f);
                }
                if (_suspicion >= 0.48f)
                    _state = GuardState.Chase;
            }
            else
            {
                _suspicion = Mathf.Clamp01(_suspicion - Time.deltaTime * suspicionDrainSpeed);
                if (_suspicion <= 0.05f)
                {
                    _playedAlert = false;
                    if (_state == GuardState.Chase)
                    {
                        _state = GuardState.Investigate;
                        _investigateTarget = _player != null
                            ? new Vector3(_player.Position.x, transform.position.y, _player.Position.z)
                            : transform.position;
                        _investigateMoveTimer = 3.0f;
                        _investigateLookTimer = 2.2f;
                    }
                }
            }

            if (_anim != null)
            {
                _anim.IsInvestigating = _state == GuardState.Investigate;
                _anim.IsChasing = _state == GuardState.Chase;
            }

            GameManager.Instance?.ReportAlert(_suspicion, _state == GuardState.Chase);

            if (_startleTimer > 0f) _startleTimer -= Time.deltaTime;
            else switch (_state)
            {
                case GuardState.Patrol: UpdatePatrol(); break;
                case GuardState.Investigate: UpdateInvestigate(); break;
                case GuardState.Chase: UpdateChase(); break;
            }

            UpdateVisionConeGeometryAndColor();
            UpdateAlertMarker();

            if (_player != null && !IsPlayerSafeFromSight() &&
                Vector3.Distance(FlatPos(transform.position), FlatPos(_player.Position)) <= catchDistance)
            {
                GameManager.Instance?.TriggerCatch("Artuklu nöbetçisine yakalandın!");
            }
        }

        private bool IsPlayerSafeFromSight()
        {
            if (GameManager.Instance == null) return false;
            return GameManager.Instance.IsCloaked || GameManager.Instance.IsPlayerHidden;
        }

        private bool CheckVision(out float distToPlayer)
        {
            distToPlayer = 999f;
            if (_player == null || IsPlayerSafeFromSight()) return false;

            float effectiveRange = _player.IsCrouching ? viewDistance * 0.70f : viewDistance;
            if (GameManager.Instance != null && GameManager.Instance.IsPlayerInSunlight)
                effectiveRange *= 1.18f;
            if (GameManager.Instance != null && GameManager.Instance.IsInMinareShadow)
                effectiveRange *= 0.65f;

            Vector3 toPlayer = FlatPos(_player.Position) - FlatPos(transform.position);
            distToPlayer = toPlayer.magnitude;
            if (distToPlayer > effectiveRange) return false;

            float angle = Vector3.Angle(FlatPos(transform.forward), toPlayer.normalized);
            if (angle > viewAngle * 0.5f) return false;

            Vector3 origin = transform.position + Vector3.up * 1.1f;
            Vector3 target = _player.Position + Vector3.up * 0.95f;
            Vector3 dir = (target - origin).normalized;
            float rayLen = Vector3.Distance(origin, target);

            if (Physics.Raycast(origin, dir, out RaycastHit hit, rayLen))
            {
                if (!hit.transform.IsChildOf(_player.transform) && hit.transform != _player.transform)
                    return false;
            }
            return true;
        }

        private void UpdatePatrol()
        {
            if (stationaryLookout)
            {
                float yaw = _baseYaw + Mathf.Sin(Time.time * 0.9f) * 52f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), Time.deltaTime * 4f);
                return;
            }
            if (patrolPoints.Length == 0) return;
            Vector3 target = new Vector3(patrolPoints[_wpIndex].x, transform.position.y, patrolPoints[_wpIndex].z);
            float dist = Vector3.Distance(FlatPos(transform.position), FlatPos(target));

            if (dist < 0.35f)
            {
                _waitTimer += Time.deltaTime;
                if (_waitTimer >= 0.85f)
                {
                    _waitTimer = 0f;
                    _wpIndex = (_wpIndex + 1) % patrolPoints.Length;
                }
                return;
            }
            MoveTowardWithAvoidance(target, Alarm ? patrolSpeed * AlarmPatrol : patrolSpeed);
        }

        private void UpdateInvestigate()
        {
            float dist = Vector3.Distance(FlatPos(transform.position), FlatPos(_investigateTarget));
            if (dist > 0.65f && _investigateMoveTimer > 0f)
            {
                _investigateMoveTimer -= Time.deltaTime;
                MoveTowardWithAvoidance(_investigateTarget, patrolSpeed * (Alarm ? AlarmPatrol : 1.18f));
                return;
            }

            transform.Rotate(Vector3.up, Mathf.Sin(Time.time * 2.5f) * 65f * Time.deltaTime);
            _investigateLookTimer -= Time.deltaTime;
            if (_investigateLookTimer <= 0f)
                _state = GuardState.Patrol;
        }

        private void UpdateChase()
        {
            if (_player == null) return;
            Vector3 target = new Vector3(_player.Position.x, transform.position.y, _player.Position.z);
            MoveTowardWithAvoidance(target, Alarm ? Mathf.Max(chaseSpeed, AlarmChaseSpeed) : chaseSpeed);
        }

        private void MoveTowardWithAvoidance(Vector3 target, float speed)
        {
            Vector3 dir = FlatPos(target) - FlatPos(transform.position);
            if (dir.sqrMagnitude < 0.001f) return;
            dir.Normalize();

            Vector3 p1 = transform.position + Vector3.up * 0.45f;
            Vector3 p2 = transform.position + Vector3.up * 1.45f;
            float step = speed * Time.deltaTime;

            // Slide along walls so chasing guards never walk through solid stone walls
            if (Physics.CapsuleCast(p1, p2, 0.36f, dir, out RaycastHit hit, step + 0.38f))
            {
                if (_player == null || (!hit.transform.IsChildOf(_player.transform) && hit.transform != _player.transform))
                {
                    Vector3 slide = Vector3.ProjectOnPlane(dir, new Vector3(hit.normal.x, 0f, hit.normal.z));
                    if (slide.sqrMagnitude > 0.02f)
                    {
                        dir = slide.normalized;
                    }
                    else
                    {
                        Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                        bool rightClear = !Physics.CapsuleCast(p1, p2, 0.34f, right, 1.1f);
                        dir = rightClear ? right : -right;
                    }

                    if (Physics.CapsuleCast(p1, p2, 0.34f, dir, out RaycastHit blockHit, step + 0.15f))
                    {
                        if (_player == null || (!blockHit.transform.IsChildOf(_player.transform) && blockHit.transform != _player.transform))
                        {
                            Quaternion rotBlocked = Quaternion.LookRotation(dir, Vector3.up);
                            transform.rotation = Quaternion.Slerp(transform.rotation, rotBlocked, Time.deltaTime * 8.5f);
                            return;
                        }
                    }
                }
            }

            transform.position += dir * step;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 8.5f);
        }

        private Vector3 FlatPos(Vector3 p) => new Vector3(p.x, 0f, p.z);

        private static Material CreateSafeUnlitMaterial(Color color, bool transparent)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            Material baseMat = Resources.Load<Material>("Materials/UnlitBase");
            Material mat = sh != null
                ? new Material(sh)
                : (baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Sprites/Default")));

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3000;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            return mat;
        }

        private void BuildVisionCone()
        {
            var coneGo = new GameObject("VisionCone");
            coneGo.transform.SetParent(transform, false);
            coneGo.transform.localPosition = new Vector3(0f, 0.07f, 0f);

            var mf = coneGo.AddComponent<MeshFilter>();
            _coneRenderer = coneGo.AddComponent<MeshRenderer>();
            _coneRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _coneMesh = new Mesh();
            var verts = new Vector3[ConeSegments + 2];
            var tris = new int[ConeSegments * 3];
            verts[0] = Vector3.zero;
            for (int i = 0; i < ConeSegments; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }
            _coneMesh.vertices = verts;
            _coneMesh.triangles = tris;
            mf.mesh = _coneMesh;

            _coneMaterial = CreateSafeUnlitMaterial(new Color(0.98f, 0.85f, 0.32f, 0.24f), true);
            _coneRenderer.material = _coneMaterial;
            UpdateVisionConeGeometryAndColor();
            UpdateAlertMarker();
        }

        private void UpdateVisionConeGeometryAndColor()
        {
            if (_coneMesh != null)
            {
                var verts = _coneMesh.vertices;
                verts[0] = Vector3.zero;
                Vector3 rayOrigin = transform.position + Vector3.up * 0.95f;
                float halfRad = viewAngle * 0.5f * Mathf.Deg2Rad;

                for (int i = 0; i <= ConeSegments; i++)
                {
                    float a = Mathf.Lerp(-halfRad, halfRad, (float)i / ConeSegments);
                    Vector3 localDir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    Vector3 worldDir = transform.TransformDirection(localDir);
                    float dist = viewDistance;
                    if (Physics.Raycast(rayOrigin, worldDir, out RaycastHit hit, viewDistance))
                    {
                        if (_player == null || (!hit.transform.IsChildOf(_player.transform) && hit.transform != _player.transform))
                            dist = Mathf.Max(0.4f, hit.distance);
                    }
                    verts[i + 1] = localDir * dist;
                }
                _coneMesh.vertices = verts;
                _coneMesh.RecalculateBounds();
            }

            if (_coneMaterial != null)
            {
                Color target = _state == GuardState.Chase
                    ? new Color(0.95f, 0.16f, 0.16f, 0.42f)
                    : _state == GuardState.Investigate || _suspicion > 0.15f
                        ? new Color(1.0f, 0.56f, 0.12f, 0.34f)
                        : new Color(0.98f, 0.85f, 0.32f, 0.22f);
                if (_coneMaterial.HasProperty("_BaseColor")) _coneMaterial.SetColor("_BaseColor", target);
                else _coneMaterial.color = target;
            }
        }

        private void BuildAlertMarker()
        {
            _alertMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _alertMarker.name = "AlertDiamond";
            _alertMarker.transform.SetParent(transform, false);
            _alertMarker.transform.localPosition = new Vector3(0f, 2.75f, 0f);
            _alertMarker.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            _alertMarker.transform.localScale = Vector3.one * 0.30f;
            Destroy(_alertMarker.GetComponent<Collider>());
            _alertMarkerMat = CreateSafeUnlitMaterial(new Color(1f, 0.65f, 0.12f), false);
            _alertMarker.GetComponent<Renderer>().material = _alertMarkerMat;
            _alertMarker.SetActive(false);
        }

        private void UpdateAlertMarker()
        {
            if (_alertMarker == null) return;
            bool show = _state == GuardState.Chase || _state == GuardState.Investigate || _suspicion > 0.12f;
            _alertMarker.SetActive(show);
            if (!show) return;

            bool chase = _state == GuardState.Chase;
            Color col = chase ? new Color(1f, 0.16f, 0.16f) : new Color(1f, 0.64f, 0.12f);
            if (_alertMarkerMat.HasProperty("_BaseColor")) _alertMarkerMat.SetColor("_BaseColor", col);
            else _alertMarkerMat.color = col;

            float pulse = 0.28f + Mathf.Abs(Mathf.Sin(Time.time * (chase ? 10f : 4.5f))) * (chase ? 0.18f : 0.08f);
            _alertMarker.transform.localScale = Vector3.one * pulse;
            _alertMarker.transform.localPosition = new Vector3(0f, 2.72f + Mathf.Sin(Time.time * 5f) * 0.08f, 0f);
            _alertMarker.transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
        }
    }
}
