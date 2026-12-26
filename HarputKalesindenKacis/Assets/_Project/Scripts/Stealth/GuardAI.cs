using UnityEngine;

namespace HarputEscape
{
    public class GuardAI : MonoBehaviour
    {
        public Vector3[] patrolPoints;
        public float patrolSpeed = 2.6f;
        public float chaseSpeed = 4.2f;
        public float viewDistance = 7.5f;
        public float viewAngle = 62f;
        public float catchDistance = 1.15f;
        public float suspicionFillSpeed = 1.25f;
        public float suspicionDrainSpeed = 0.65f;

        private enum GuardState { Patrol, Investigate, Chase }
        private GuardState _state = GuardState.Patrol;
        private int _wpIndex;
        private float _waitTimer;
        private float _suspicion;
        private Vector3 _investigateTarget;
        private float _investigateTimer;
        private PlayerController _player;
        private MeshRenderer _coneRenderer;
        private Material _coneMaterial;
        private bool _playedAlert;

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            if (patrolPoints == null || patrolPoints.Length == 0)
                patrolPoints = new[] { transform.position };

            BuildVisionCone();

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
                _investigateTimer = 3.2f;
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
                _suspicion = Mathf.Clamp01(_suspicion + Time.deltaTime * suspicionFillSpeed);
                if (!_playedAlert && _suspicion > 0.25f)
                {
                    _playedAlert = true;
                    AudioManager.Instance?.PlayAlert();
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
                        _investigateTimer = 2.0f;
                    }
                }
            }

            GameManager.Instance?.ReportAlert(_suspicion);

            switch (_state)
            {
                case GuardState.Patrol: UpdatePatrol(); break;
                case GuardState.Investigate: UpdateInvestigate(); break;
                case GuardState.Chase: UpdateChase(); break;
            }

            UpdateVisionConeColor();

            if (_player != null && !IsPlayerCloaked() &&
                Vector3.Distance(FlatPos(transform.position), FlatPos(_player.Position)) <= catchDistance)
            {
                GameManager.Instance?.TriggerCatch("Artuklu nöbetçisine yakalandın!");
            }
            else if (_suspicion >= 1f && seesPlayer)
            {
                GameManager.Instance?.TriggerCatch("Nöbetçi seni fark edip alarm verdi!");
            }
        }

        private bool IsPlayerCloaked()
        {
            return GameManager.Instance != null && GameManager.Instance.IsCloaked;
        }

        private bool CheckVision()
        {
            if (_player == null || IsPlayerCloaked()) return false;

            float effectiveRange = _player.IsCrouching ? viewDistance * 0.72f : viewDistance;
            Vector3 toPlayer = FlatPos(_player.Position) - FlatPos(transform.position);
            float dist = toPlayer.magnitude;
            if (dist > effectiveRange) return false;

            float angle = Vector3.Angle(FlatPos(transform.forward), toPlayer.normalized);
            if (angle > viewAngle * 0.5f) return false;

            Vector3 origin = transform.position + Vector3.up * 1.0f;
            Vector3 target = _player.Position + Vector3.up * 0.9f;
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
            if (patrolPoints.Length == 0) return;
            Vector3 target = new Vector3(patrolPoints[_wpIndex].x, transform.position.y, patrolPoints[_wpIndex].z);
            float dist = Vector3.Distance(transform.position, target);

            if (dist < 0.25f)
            {
                _waitTimer += Time.deltaTime;
                if (_waitTimer >= 0.8f)
                {
                    _waitTimer = 0f;
                    _wpIndex = (_wpIndex + 1) % patrolPoints.Length;
                }
                return;
            }

            MoveToward(target, patrolSpeed);
        }

        private void UpdateInvestigate()
        {
            float dist = Vector3.Distance(transform.position, _investigateTarget);
            if (dist > 0.4f)
            {
                MoveToward(_investigateTarget, patrolSpeed * 1.15f);
            }
            else
            {
                transform.Rotate(Vector3.up, Mathf.Sin(Time.time * 2.5f) * 55f * Time.deltaTime);
                _investigateTimer -= Time.deltaTime;
                if (_investigateTimer <= 0f)
                    _state = GuardState.Patrol;
            }
        }

        private void UpdateChase()
        {
            if (_player == null) return;
            Vector3 target = new Vector3(_player.Position.x, transform.position.y, _player.Position.z);
            MoveToward(target, chaseSpeed);
        }

        private void MoveToward(Vector3 target, float speed)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;

            dir.Normalize();
            transform.position += dir * speed * Time.deltaTime;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 8f);
        }

        private Vector3 FlatPos(Vector3 p) => new Vector3(p.x, 0f, p.z);

        private void BuildVisionCone()
        {
            var coneGo = new GameObject("VisionCone");
            coneGo.transform.SetParent(transform, false);
            coneGo.transform.localPosition = new Vector3(0f, 0.06f, 0f);

            var mf = coneGo.AddComponent<MeshFilter>();
            _coneRenderer = coneGo.AddComponent<MeshRenderer>();

            int segments = 16;
            Vector3[] verts = new Vector3[segments + 2];
            int[] tris = new int[segments * 3];
            verts[0] = Vector3.zero;

            float halfRad = viewAngle * 0.5f * Mathf.Deg2Rad;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(-halfRad, halfRad, (float)i / segments);
                verts[i + 1] = new Vector3(Mathf.Sin(a) * viewDistance, 0f, Mathf.Cos(a) * viewDistance);
                if (i < segments)
                {
                    tris[i * 3] = 0;
                    tris[i * 3 + 1] = i + 1;
                    tris[i * 3 + 2] = i + 2;
                }
            }

            var mesh = new Mesh();
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mf.mesh = mesh;

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            _coneMaterial = new Material(shader);
            _coneMaterial.SetFloat("_Surface", 1f);
            _coneMaterial.SetFloat("_Blend", 0f);
            _coneMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _coneMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _coneMaterial.SetInt("_ZWrite", 0);
            _coneMaterial.renderQueue = 3000;
            _coneRenderer.material = _coneMaterial;
            UpdateVisionConeColor();
        }

        private void UpdateVisionConeColor()
        {
            if (_coneMaterial == null) return;
            Color target = _state == GuardState.Chase
                ? new Color(0.95f, 0.16f, 0.16f, 0.38f)
                : _state == GuardState.Investigate || _suspicion > 0.15f
                    ? new Color(1.0f, 0.58f, 0.12f, 0.32f)
                    : new Color(0.98f, 0.85f, 0.32f, 0.22f);
            _coneMaterial.SetColor("_BaseColor", target);
        }
    }
}
