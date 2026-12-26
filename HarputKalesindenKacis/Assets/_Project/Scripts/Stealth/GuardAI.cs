using UnityEngine;

namespace HarputEscape
{
    public class GuardAI : MonoBehaviour
    {
        public Vector3[] patrolPoints;
        public float patrolSpeed = 2.6f;
        public float chaseSpeed = 4.2f;
        public float viewDistance = 7.6f;
        public float viewAngle = 62f;
        public float catchDistance = 1.2f;
        public float suspicionFillSpeed = 1.2f;
        public float suspicionDrainSpeed = 0.65f;
        public bool stationaryLookout;

        private enum GuardState { Patrol, Investigate, Chase }
        private GuardState _state = GuardState.Patrol;
        private int _wpIndex;
        private float _waitTimer;
        private float _suspicion;
        private Vector3 _investigateTarget;
        private float _investigateTimer;
        private PlayerController _player;
        private CharacterAnimator _anim;
        private Mesh _coneMesh;
        private MeshRenderer _coneRenderer;
        private Material _coneMaterial;
        private GameObject _alertMarker;
        private Material _alertMarkerMat;
        private bool _playedAlert;
        private float _baseYaw;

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
                GameManager.Instance.OnDistractionSound += OnDistractionHeard;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnDistractionSound -= OnDistractionHeard;
        }

        private void OnDistractionHeard(Vector3 pos, float radius)
        {
            if (Vector3.Distance(transform.position, pos) <= radius && _state != GuardState.Chase)
            {
                _state = GuardState.Investigate;
                _investigateTarget = new Vector3(pos.x, transform.position.y, pos.z);
                _investigateTimer = 3.5f;
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            if (_player == null)
                _player = FindAnyObjectByType<PlayerController>();

            bool seesPlayer = CheckVision();

            if (seesPlayer)
            {
                float sunBonus = (GameManager.Instance != null && GameManager.Instance.IsPlayerInSunlight) ? 1.45f : 1.0f;
                _suspicion = Mathf.Clamp01(_suspicion + Time.deltaTime * suspicionFillSpeed * sunBonus);
                if (!_playedAlert && _suspicion > 0.25f)
                {
                    _playedAlert = true;
                    AudioManager.Instance?.PlayAlert();
                    _player?.TriggerMicroShake(0.14f);
                }
                if (_suspicion >= 0.45f)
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
                        _investigateTimer = 2.2f;
                    }
                }
            }

            if (_anim != null)
            {
                _anim.IsInvestigating = _state == GuardState.Investigate;
                _anim.IsChasing = _state == GuardState.Chase;
            }

            GameManager.Instance?.ReportAlert(_suspicion);

            switch (_state)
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
            else if (_suspicion >= 1f && seesPlayer)
            {
                GameManager.Instance?.TriggerCatch("Nöbetçi seni fark edip alarm verdi!");
            }
        }

        private bool IsPlayerSafeFromSight()
        {
            if (GameManager.Instance == null) return false;
            return GameManager.Instance.IsCloaked || GameManager.Instance.IsPlayerHidden;
        }

        private bool CheckVision()
        {
            if (_player == null || IsPlayerSafeFromSight()) return false;

            float effectiveRange = _player.IsCrouching ? viewDistance * 0.72f : viewDistance;
            if (GameManager.Instance != null && GameManager.Instance.IsPlayerInSunlight)
                effectiveRange *= 1.18f;

            Vector3 toPlayer = FlatPos(_player.Position) - FlatPos(transform.position);
            float dist = toPlayer.magnitude;
            if (dist > effectiveRange) return false;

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
            MoveTowardWithAvoidance(target, patrolSpeed);
        }

        private void UpdateInvestigate()
        {
            float dist = Vector3.Distance(FlatPos(transform.position), FlatPos(_investigateTarget));
            if (dist > 0.5f && _investigateTimer > 1.8f)
            {
                MoveTowardWithAvoidance(_investigateTarget, patrolSpeed * 1.15f);
            }
            else
            {
                transform.Rotate(Vector3.up, Mathf.Sin(Time.time * 2.5f) * 60f * Time.deltaTime);
            }
            _investigateTimer -= Time.deltaTime;
            if (_investigateTimer <= 0f) _state = GuardState.Patrol;
        }

        private void UpdateChase()
        {
            if (_player == null) return;
            Vector3 target = new Vector3(_player.Position.x, transform.position.y, _player.Position.z);
            MoveTowardWithAvoidance(target, chaseSpeed);
        }

        private void MoveTowardWithAvoidance(Vector3 target, float speed)
        {
            Vector3 dir = FlatPos(target) - FlatPos(transform.position);
            if (dir.sqrMagnitude < 0.001f) return;
            dir.Normalize();

            Vector3 origin = transform.position + Vector3.up * 0.9f;
            float probeDist = 1.15f;
            if (Physics.Raycast(origin, dir, out RaycastHit hit, probeDist))
            {
                if (_player == null || (!hit.transform.IsChildOf(_player.transform) && hit.transform != _player.transform))
                {
                    Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                    bool rightClear = !Physics.Raycast(origin, right, 1.3f);
                    bool leftClear = !Physics.Raycast(origin, -right, 1.3f);
                    if (rightClear && !leftClear) dir = (dir + right * 1.6f).normalized;
                    else if (leftClear && !rightClear) dir = (dir - right * 1.6f).normalized;
                    else dir = (dir + right * 1.4f).normalized;
                }
            }

            transform.position += dir * speed * Time.deltaTime;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 8.5f);
        }

        private Vector3 FlatPos(Vector3 p) => new Vector3(p.x, 0f, p.z);

        private void BuildVisionCone()
        {
            var coneGo = new GameObject("VisionCone");
            coneGo.transform.SetParent(transform, false);
            coneGo.transform.localPosition = new Vector3(0f, 0.07f, 0f);

            var mf = coneGo.AddComponent<MeshFilter>();
            _coneRenderer = coneGo.AddComponent<MeshRenderer>();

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

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            _coneMaterial = new Material(shader);
            _coneMaterial.SetFloat("_Surface", 1f);
            _coneMaterial.SetFloat("_Blend", 0f);
            _coneMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _coneMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _coneMaterial.SetInt("_ZWrite", 0);
            _coneMaterial.renderQueue = 3000;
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
                    ? new Color(0.95f, 0.16f, 0.16f, 0.40f)
                    : _state == GuardState.Investigate || _suspicion > 0.15f
                        ? new Color(1.0f, 0.56f, 0.12f, 0.34f)
                        : new Color(0.98f, 0.85f, 0.32f, 0.22f);
                _coneMaterial.SetColor("_BaseColor", target);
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
            _alertMarkerMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            _alertMarkerMat.SetColor("_BaseColor", new Color(1f, 0.65f, 0.12f));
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
            _alertMarkerMat.SetColor("_BaseColor", chase ? new Color(1f, 0.16f, 0.16f) : new Color(1f, 0.64f, 0.12f));
            float pulse = 0.28f + Mathf.Abs(Mathf.Sin(Time.time * (chase ? 10f : 4.5f))) * (chase ? 0.18f : 0.08f);
            _alertMarker.transform.localScale = Vector3.one * pulse;
            _alertMarker.transform.localPosition = new Vector3(0f, 2.72f + Mathf.Sin(Time.time * 5f) * 0.08f, 0f);
            _alertMarker.transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
        }
    }
}
