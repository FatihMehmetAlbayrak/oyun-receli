using UnityEngine;

namespace HarputEscape
{
    /// <summary>
    /// Procedural full-body animator. Feet are planted with two-bone IK and travel exactly as fast as the
    /// ground, so characters never skate; hands follow IK targets (arm swing, throw, reach, spear, shield).
    /// Every pose is a blend of smoothed weights, so there are no snaps between idle, sneak, walk, run and chase.
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        public Transform hips, torso, head;
        public Transform leftArm, leftForearm, rightArm, rightForearm;
        public Transform leftLeg, leftShin, leftFoot, rightLeg, rightShin, rightFoot;
        public Transform cape, lantern, shield, weapon, keyRing;
        public MeshFilter capeMeshFilter, skirt;
        public GameObject[] keyVisuals;
        public bool isGuard, isCommander, isSittingNpc;

        public bool IsCrouching { get; set; }
        public bool IsInvestigating { get; set; }
        public bool IsChasing { get; set; }
        public bool IsCaught { get; set; }

        /// <summary>Seconds between two footfalls at the current speed; footstep sounds follow this.</summary>
        public float StepInterval => _cycleTime * 0.5f;

        private const float UpperLeg = 0.38f, LowerLeg = 0.38f, AnkleHeight = 0.085f;
        private const float UpperArm = 0.27f, LowerArm = 0.29f;
        private const float ThrowTime = 0.55f, ReachTime = 0.75f;

        private Transform _rig;
        private Vector3 _lastPos, _hipsBase, _localVel, _leftFootPos, _rightFootPos;
        private Vector3 _leftHand, _rightHand;
        private float _lastYaw, _phase, _cycleTime = 0.8f, _turn, _seed, _bodyDrop;
        private float _move, _crouch, _chase, _look, _caught, _throwTimer, _reachTimer, _lean;
        private Mesh _capeMesh, _skirtMesh;
        private Vector3[] _capeBase, _capeVerts, _skirtBase, _skirtVerts;
        private float _capeLength = 1f, _skirtLength = 1f, _keySwing, _keySwingVel;
        private int _keysShown = -1;
        private bool _ready;
        private Vector3 _prevVel, _accel;
        private float _glance;

        // Runs on the first frame, so rigs assembled at runtime work as well as rigs saved in a scene
        private void Init()
        {
            _ready = true;
            _seed = Mathf.Repeat(Mathf.Abs(transform.position.x * 3.7f + transform.position.z * 1.3f), 10f);
            _lastPos = transform.position;
            _lastYaw = transform.eulerAngles.y;
            if (hips != null)
            {
                _rig = hips.parent;
                _hipsBase = hips.localPosition;
            }
            _leftFootPos = new Vector3(-0.095f, AnkleHeight, 0f);
            _rightFootPos = new Vector3(0.095f, AnkleHeight, 0f);
            _leftHand = new Vector3(-0.03f, -0.52f, 0.04f);
            _rightHand = new Vector3(0.03f, -0.52f, 0.04f);
            CloneCloth(capeMeshFilter, out _capeMesh, out _capeBase, out _capeVerts, ref _capeLength);
            CloneCloth(skirt, out _skirtMesh, out _skirtBase, out _skirtVerts, ref _skirtLength);
        }

        private void OnEnable()
        {
            _lastPos = transform.position;
            _lastYaw = transform.eulerAngles.y;
        }

        private void OnDestroy()
        {
            if (_capeMesh != null) Destroy(_capeMesh);
            if (_skirtMesh != null) Destroy(_skirtMesh);
        }

        private static void CloneCloth(MeshFilter filter, out Mesh mesh, out Vector3[] rest, out Vector3[] work, ref float length)
        {
            mesh = null; rest = null; work = null;
            if (filter == null || filter.sharedMesh == null) return;
            mesh = Instantiate(filter.sharedMesh);
            mesh.MarkDynamic();
            filter.sharedMesh = mesh;
            rest = mesh.vertices;
            work = new Vector3[rest.Length];
            float min = 0f;
            foreach (var v in rest) min = Mathf.Min(min, v.y);
            length = Mathf.Max(0.2f, -min);
        }

        public void TriggerThrow() => _throwTimer = ThrowTime;

        /// <summary>Stretch the right hand forward: levers, locks, keys.</summary>
        public void TriggerReach() => _reachTimer = ReachTime;

        private static float Damp(float a, float b, float rate, float dt) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-rate * dt));
        private static Vector3 Damp(Vector3 a, Vector3 b, float rate, float dt) => Vector3.Lerp(a, b, 1f - Mathf.Exp(-rate * dt));

        // LateUpdate: movement scripts have already moved the root this frame
        private void LateUpdate()
        {
            // The game freezes time when the player is caught, but the surrender pose still plays
            float raw = IsCaught ? Time.unscaledDeltaTime : Time.deltaTime;
            float dt = Mathf.Min(raw, 0.05f);
            if (dt <= 0f || hips == null || torso == null) return;
            if (!_ready) Init();
            float time = (IsCaught ? Time.unscaledTime : Time.time) + _seed;

            if (isSittingNpc) { AnimateSitting(time, dt); return; }

            // ---- measured motion
            Vector3 vel = Quaternion.Inverse(transform.rotation) * (transform.position - _lastPos) / raw;
            vel.y = 0f;
            _lastPos = transform.position;
            if (vel.sqrMagnitude > 81f) vel = Vector3.zero; // teleport (hide spots, restart)
            _localVel = Damp(_localVel, vel, 14f, dt);
            _accel = Damp(_accel, Vector3.ClampMagnitude((_localVel - _prevVel) / dt, 30f), 10f, dt);
            _prevVel = _localVel;
            bool alarm = GameManager.Instance != null && GameManager.Instance.IsAlarm;
            float yaw = transform.eulerAngles.y;
            _turn = Damp(_turn, Mathf.Clamp(Mathf.DeltaAngle(_lastYaw, yaw) / raw, -240f, 240f), 8f, dt);
            _lastYaw = yaw;

            float scale = Mathf.Max(0.1f, _rig.lossyScale.y);
            float speed = _localVel.magnitude / scale;
            Vector3 travel = speed > 0.05f ? _localVel.normalized : Vector3.forward;
            float turnStep = Mathf.InverseLerp(50f, 130f, Mathf.Abs(_turn));

            _move = Damp(_move, Mathf.InverseLerp(0.15f, 1.0f, speed), 12f, dt);
            _crouch = Damp(_crouch, IsCrouching ? 1f : 0f, 9f, dt);
            _chase = Damp(_chase, IsChasing ? 1f : isGuard && !isCommander && alarm ? 0.45f : 0f, 7f, dt); // alarm: weapons ready
            _look = Damp(_look, IsInvestigating ? 1f : 0f, 5f, dt);
            _caught = Damp(_caught, IsCaught ? 1f : 0f, 8f, dt);
            float run = Mathf.InverseLerp(2.7f, 5.0f, speed);

            // ---- gait clock
            _cycleTime = Mathf.Lerp(1.05f, 0.56f, Mathf.Pow(Mathf.InverseLerp(0.5f, 5.4f, speed), 0.6f));
            float duty = Mathf.Lerp(0.62f, 0.36f, Mathf.InverseLerp(1f, 5.4f, speed));
            float stepping = Mathf.Max(_move, turnStep * 0.8f);
            if (stepping > 0.05f) _phase = Mathf.Repeat(_phase + dt / _cycleTime, 1f);
            float swing = Mathf.Cos(_phase * Mathf.PI * 2f); // +1: left foot in front

            // ---- hips
            float bob = Mathf.Cos(_phase * Mathf.PI * 4f + Mathf.Lerp(0f, 0.9f, run));
            float breath = Mathf.Sin(time * 1.7f);
            float shift = Mathf.Sin(time * 0.55f) * (1f - _move) * (1f - _crouch);
            float drop = 0.012f + 0.045f * _move * (1f - run) + 0.075f * run + 0.17f * _crouch + 0.03f * _chase + 0.02f * _look + 0.20f * _caught;
            _bodyDrop = Damp(_bodyDrop, drop, 12f, dt);
            float bobAmp = Mathf.Lerp(0.020f, 0.050f, run) * _move * (1f - 0.6f * _crouch);
            float sway = -Mathf.Sin(_phase * Mathf.PI * 2f) * 0.028f * _move * (1f - run * 0.6f);
            hips.localPosition = _hipsBase + new Vector3(sway + shift * 0.022f, -_bodyDrop - bob * bobAmp + breath * 0.003f, -0.05f * _crouch);
            float forward = Vector3.Dot(travel, Vector3.forward);
            float hipYaw = swing * Mathf.Lerp(7f, 12f, run) * _move * forward;
            hips.localRotation = Quaternion.Euler(5f * run + 7f * _crouch, hipYaw, shift * 1.6f + sway * 90f);

            // ---- legs
            float reach = Mathf.Min(speed * duty * _cycleTime, 1.0f) * 0.5f;
            Foot(_phase, -1, duty, travel, reach, stepping, run, ref _leftFootPos, leftLeg, leftShin, leftFoot, dt);
            Foot(Mathf.Repeat(_phase + 0.5f, 1f), 1, duty, travel, reach, stepping, run, ref _rightFootPos, rightLeg, rightShin, rightFoot, dt);

            // ---- torso
            float throwU = _throwTimer > 0f ? 1f - _throwTimer / ThrowTime : -1f;
            float twist = 0f, throwLean = 0f;
            if (throwU >= 0f)
            {
                twist = throwU < 0.4f ? Mathf.SmoothStep(0f, 34f, throwU / 0.4f) : throwU < 0.62f ? Mathf.Lerp(34f, -30f, (throwU - 0.4f) / 0.22f) : Mathf.SmoothStep(-30f, 0f, (throwU - 0.62f) / 0.38f);
                throwLean = throwU < 0.4f ? -8f * throwU / 0.4f : Mathf.Lerp(16f, 0f, (throwU - 0.5f) / 0.5f);
            }
            float reachW = _reachTimer > 0f ? Mathf.Sin(Mathf.PI * (1f - _reachTimer / ReachTime)) : 0f;
            _lean = Damp(_lean, (3f * _move + 9f * run) * forward + 24f * _crouch + 7f * _chase + 5f * _look - 7f * _caught, 9f, dt);
            float bank = Mathf.Clamp(-_turn * 0.05f, -8f, 8f) * _move;
            // Weight: throw the body into a start, lean back to brake, dip on every running step
            float surge = Mathf.Clamp(_accel.z * 0.75f, -13f, 15f) * (1f - _caught);
            bank = Mathf.Clamp(bank - _accel.x * 0.5f, -13f, 13f);
            float lean = _lean + throwLean + reachW * 12f + breath * 1.3f + surge + bob * 3.5f * run * _move;
            // Standing guards now and then look over a shoulder with the whole body; a hunted runner looks back
            float gate = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 0.92f, Mathf.Sin(time * 0.95f)));
            float sideNow = Mathf.Sin(time * 0.475f + 0.6f) >= 0f ? 1f : -1f;
            float back = !isGuard && alarm ? run * 62f : isGuard && !isCommander ? (1f - _move) * (1f - _look) * (1f - _chase) * 48f : 0f;
            _glance = Damp(_glance, gate * sideNow * back * (1f - _caught), 9f, dt);
            twist += _glance * 0.4f;
            float squash = (-bob * 0.030f * run - bob * 0.012f * (1f - run)) * _move + breath * 0.008f;
            torso.localScale = new Vector3(1f - squash * 0.6f, 1f + squash, 1f - squash * 0.6f);
            float shoulderYaw = -hipYaw * 2.0f;
            torso.localRotation = Quaternion.Euler(lean, shoulderYaw + twist, bank - shift * 2.2f);

            // ---- head stays level and looks where the body is about to turn
            if (head != null)
            {
                float scan = Mathf.Sin(time * 2.3f) * 42f * _look * (1f - _chase);
                float idleLook = (Mathf.PerlinNoise(time * 0.33f, _seed) - 0.5f) * 70f * (1f - _move) * (1f - _look) * (1f - _chase);
                float sneakLook = Mathf.Sin(time * 1.1f) * 20f * _crouch;
                float want = Mathf.Clamp(_turn * 0.18f, -28f, 28f) + scan + idleLook + sneakLook - shoulderYaw - hipYaw - (twist - _glance * 0.4f) * 0.8f + _glance * 0.6f;
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-lean * 0.85f - 4f * _crouch + 6f * _caught, want, -bank * 0.6f), 1f - Mathf.Exp(-10f * dt));
            }

            AnimateArms(time, swing * forward, run, breath, throwU, reachW, dt);
            _throwTimer = Mathf.Max(0f, _throwTimer - dt);
            _reachTimer = Mathf.Max(0f, _reachTimer - dt);
            AnimateProps(time, run, bob, dt);
            AnimateSkirt(time, run);
            AnimateCape(time, speed, lean, dt);
        }

        private void Foot(float p, int side, float duty, Vector3 travel, float reach, float stepping, float run, ref Vector3 pos, Transform thigh, Transform shin, Transform foot, float dt)
        {
            if (thigh == null || shin == null) return;
            float along, lift, pitch;
            if (p < duty)
            {
                // Stance: moves back exactly at ground speed, heel peels off at the end
                float u = p / duty;
                along = Mathf.Lerp(reach, -reach, u);
                pitch = u < 0.18f ? Mathf.Lerp(-16f, 0f, u / 0.18f) : Mathf.Lerp(0f, 44f, Mathf.InverseLerp(0.55f, 1f, u));
                lift = 0f;
            }
            else
            {
                float u = (p - duty) / (1f - duty);
                along = Mathf.Lerp(-reach, reach, Mathf.SmoothStep(0f, 1f, u));
                pitch = u < 0.5f ? Mathf.Lerp(44f, 22f, u / 0.5f) : Mathf.Lerp(22f, -16f, (u - 0.5f) / 0.5f);
                float height = Mathf.Lerp(Mathf.Lerp(0.085f, 0.10f, _crouch), 0.30f, run);
                lift = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f)) * height;
            }
            pitch *= stepping * Mathf.Max(0f, Vector3.Dot(travel, Vector3.forward)) * Mathf.Lerp(1f, 0.6f, _crouch);
            float width = Mathf.Lerp(0.105f, 0.065f, _move) + 0.045f * _crouch + 0.03f * _chase * (1f - _move);
            float stagger = (1f - _move) * side * (0.035f + 0.07f * _crouch + 0.09f * _chase);
            Vector3 target = travel * (along * _move);
            target += new Vector3(width * side, AnkleHeight + lift * stepping + Mathf.Sin(Mathf.Max(0f, pitch) * Mathf.Deg2Rad) * 0.13f, stagger);
            // Only the start/stop transition is smoothed; at full stride the foot stays locked to the ground
            pos = Damp(pos, target, Mathf.Lerp(12f, 60f, _move), dt);

            SolveLimb(thigh, shin, UpperLeg, LowerLeg, hips.InverseTransformPoint(_rig.TransformPoint(pos)) - thigh.localPosition, new Vector3(0.10f * side, 0f, 1f), 1f);
            if (foot != null) foot.rotation = _rig.rotation * Quaternion.Euler(pitch, 6f * side * (1f - run), 0f);
        }

        /// <summary>Two-bone IK. Bones point down -Y. bend +1: knee (toward pole), -1: elbow (pole is where the elbow goes).</summary>
        private static void SolveLimb(Transform upper, Transform lower, float a, float b, Vector3 v, Vector3 pole, float bend)
        {
            float d = Mathf.Clamp(v.magnitude, Mathf.Abs(a - b) + 0.05f, (a + b) * 0.998f);
            Vector3 dir = v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.down;
            float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            float cosE = Mathf.Clamp((a * a + b * b - d * d) / (2f * a * b), -1f, 1f);
            Vector3 side = Vector3.ProjectOnPlane(pole, dir);
            side = side.sqrMagnitude > 1e-5f ? side.normalized : Vector3.forward;
            Vector3 bone = dir * cosA + side * Mathf.Sqrt(1f - cosA * cosA);
            Vector3 fwd = Vector3.ProjectOnPlane(side * bend, bone);
            if (fwd.sqrMagnitude < 1e-5f) fwd = Vector3.ProjectOnPlane(-dir * bend, bone);
            upper.localRotation = Quaternion.LookRotation(fwd, -bone);
            lower.localRotation = Quaternion.Euler(bend * (180f - Mathf.Acos(cosE) * Mathf.Rad2Deg), 0f, 0f);
        }

        private void AnimateArms(float time, float swing, float run, float breath, float throwU, float reachW, float dt)
        {
            // Hand targets are relative to the shoulder. x is outward for that side.
            Vector3 rest = new Vector3(0.045f, -0.515f + breath * 0.004f, 0.05f);
            Vector3 Swing(float s) => Vector3.Lerp(
                new Vector3(0.035f, -0.51f + Mathf.Max(0f, s) * 0.05f, 0.05f + s * 0.27f),
                new Vector3(-0.045f - Mathf.Max(0f, s) * 0.03f, -0.28f + s * 0.12f, 0.12f + s * 0.31f), run);
            Vector3 left = Vector3.Lerp(rest, Swing(-swing), _move);
            Vector3 right = Vector3.Lerp(rest, Swing(swing), _move);
            float rate = 16f;

            if (isCommander)
            {
                left = new Vector3(0.0f, -0.32f, 0.09f); // hand rests on the sword grip
            }
            else if (isGuard)
            {
                left = Vector3.Lerp(new Vector3(0.05f, -0.37f, 0.17f - swing * 0.07f * _move), new Vector3(-0.05f, -0.20f, 0.36f), Mathf.Max(_chase, _look * 0.5f));
                right = Vector3.Lerp(new Vector3(0.10f, -0.30f + swing * 0.02f, 0.27f + swing * 0.04f * _move), new Vector3(0.05f, -0.36f, 0.10f + swing * 0.13f), _chase);
            }
            else
            {
                // Sneaking: left hand feels the way, right hand holds the keys still against the belt
                left = Vector3.Lerp(left, new Vector3(-0.02f, -0.30f, 0.34f - swing * 0.05f * _move), _crouch);
                right = Vector3.Lerp(right, new Vector3(0.0f, -0.37f, 0.16f), _crouch);
            }

            if (throwU >= 0f)
            {
                Vector3 back = new Vector3(0.16f, 0.16f, -0.26f), release = new Vector3(-0.02f, 0.24f, 0.44f), follow = new Vector3(-0.24f, -0.30f, 0.32f);
                right = throwU < 0.4f ? Vector3.Lerp(right, back, Mathf.SmoothStep(0f, 1f, throwU / 0.3f))
                    : throwU < 0.6f ? Vector3.Lerp(back, release, (throwU - 0.4f) / 0.14f)
                    : throwU < 0.8f ? Vector3.Lerp(release, follow, (throwU - 0.6f) / 0.2f) : Vector3.Lerp(follow, right, (throwU - 0.8f) / 0.2f);
                left = Vector3.Lerp(left, new Vector3(0.0f, -0.12f, 0.42f), Mathf.Sin(throwU * Mathf.PI));
                rate = 45f;
            }
            right = Vector3.Lerp(right, new Vector3(-0.05f, -0.10f, 0.50f), reachW);
            if (_caught > 0.01f)
            {
                float shake = Mathf.Sin(time * 13f) * 0.008f;
                left = Vector3.Lerp(left, new Vector3(0.14f, 0.26f + shake, 0.16f), _caught);
                right = Vector3.Lerp(right, new Vector3(0.14f, 0.26f - shake, 0.16f), _caught);
            }

            _leftHand = Damp(_leftHand, new Vector3(-left.x, left.y, left.z), rate, dt);
            _rightHand = Damp(_rightHand, right, rate, dt);
            float lift = Mathf.Max(_caught, throwU >= 0f ? 1f : 0f);
            if (leftArm != null) SolveLimb(leftArm, leftForearm, UpperArm, LowerArm, _leftHand, new Vector3(-0.35f - _caught, -0.3f, -1f + 0.7f * _caught), -1f);
            if (rightArm != null) SolveLimb(rightArm, rightForearm, UpperArm, LowerArm, _rightHand, new Vector3(0.35f + lift, -0.3f, -1f + 0.7f * _caught), -1f);
        }

        private void AnimateProps(float time, float run, float bob, float dt)
        {
            if (weapon != null)
            {
                float pitch = Mathf.Lerp(4f + 10f * _look + bob * 1.2f * _move, 80f + bob * 2f, _chase);
                weapon.rotation = _rig.rotation * Quaternion.Euler(pitch, -4f * _chase, -3f * (1f - _chase));
            }
            if (shield != null)
                shield.rotation = _rig.rotation * Quaternion.Euler(-4f + bob * 1.5f * _move, Mathf.Lerp(-72f, -12f, Mathf.Max(_chase, _look * 0.45f)), 0f);
            if (lantern != null)
                lantern.rotation = _rig.rotation * Quaternion.Euler(-6f - 8f * _move + Mathf.Sin(_phase * Mathf.PI * 4f) * 9f * _move + Mathf.Sin(time * 1.6f) * 2f, 0f, Mathf.Sin(_phase * Mathf.PI * 2f) * 8f * _move);

            if (keyRing != null && keyVisuals != null)
            {
                int keys = GameManager.Instance != null ? GameManager.Instance.KeysCollected : 0;
                if (keys != _keysShown)
                {
                    _keysShown = keys;
                    for (int i = 0; i < keyVisuals.Length; i++)
                        if (keyVisuals[i] != null) keyVisuals[i].SetActive(i < keys);
                }
                // Damped spring kicked by the gait; held still while sneaking
                float drive = Mathf.Sin(_phase * Mathf.PI * 4f) * 46f * _move * (1f - _crouch);
                _keySwingVel += ((drive - _keySwing) * 190f - _keySwingVel * (8f + 24f * _crouch)) * dt;
                _keySwing = Mathf.Clamp(_keySwing + _keySwingVel * dt, -60f, 60f);
                keyRing.rotation = _rig.rotation * Quaternion.Euler(_keySwing, 0f, 8f + Mathf.Abs(_keySwing) * 0.3f);
            }
        }

        private static float LegZ(Transform thigh, Transform shin, float y)
        {
            Vector3 d = thigh.localRotation * Vector3.down;
            Vector3 p = thigh.localPosition;
            float t = Mathf.Min(UpperLeg, (p.y - y) / Mathf.Max(0.25f, -d.y));
            float z = p.z + d.z * t;
            if (t >= UpperLeg)
            {
                Vector3 s = thigh.localRotation * (shin.localRotation * Vector3.down);
                z += s.z * Mathf.Clamp((p.y + d.y * UpperLeg - y) / Mathf.Max(0.25f, -s.y), 0f, LowerLeg);
            }
            return z;
        }

        /// <summary>The tunic/kaftan hem is pushed by the legs, so knees never poke through the cloth.</summary>
        private void AnimateSkirt(float time, float run)
        {
            if (_skirtMesh == null) return;
            for (int i = 0; i < _skirtBase.Length; i++)
            {
                Vector3 b = _skirtBase[i];
                if (b.y >= -0.03f) { _skirtVerts[i] = b; continue; }
                float w = Mathf.Clamp01((-b.y - 0.03f) / _skirtLength);
                float left = LegZ(leftLeg, leftShin, b.y), right = LegZ(rightLeg, rightShin, b.y);
                float side = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.10f, 0.10f, b.x));
                float leg = Mathf.Lerp(left, right, side);
                float z = b.z + leg * 0.35f * w;
                // A lifted thigh is cut at a slant, so it needs more room
                float tilt = Mathf.Max(0.45f, -Mathf.Lerp((leftLeg.localRotation * Vector3.down).y, (rightLeg.localRotation * Vector3.down).y, side));
                float pad = 0.108f / tilt;
                if (b.z >= 0f) z = Mathf.Max(z, leg + pad * Mathf.Clamp01(b.z / 0.06f));
                else z = Mathf.Min(z, leg - pad * Mathf.Clamp01(-b.z / 0.06f));
                float ripple = Mathf.Sin(time * (3f + 5f * _move) + b.x * 14f + b.y * 6f) * (0.004f + 0.012f * _move) * w;
                _skirtVerts[i] = new Vector3(b.x * (1f + (0.06f + 0.08f * Mathf.Max(run, _crouch)) * w), b.y + Mathf.Abs(leg) * 0.12f * w, Mathf.Lerp(b.z, z, Mathf.Clamp01(w * 8f)) + ripple);
            }
            _skirtMesh.vertices = _skirtVerts;
            _skirtMesh.RecalculateNormals();
            _skirtMesh.RecalculateBounds();
        }

        private void AnimateCape(float time, float speed, float lean, float dt)
        {
            if (cape == null) return;
            float ahead = Mathf.Max(0f, _localVel.z);
            float flare = 5f - lean * 0.75f + ahead * 3.6f + 5f * _crouch + Mathf.Sin(time * 1.3f) * 1.5f;
            cape.localRotation = Quaternion.Slerp(cape.localRotation, Quaternion.Euler(flare, Mathf.Clamp(_turn * 0.04f, -8f, 8f), Mathf.Clamp(-_turn * 0.10f, -16f, 16f)), 1f - Mathf.Exp(-6f * dt));
            if (_capeMesh == null) return;

            float amp = 0.014f + 0.016f * Mathf.Min(speed, 5.5f);
            float rate = 2.4f + speed * 1.7f;
            for (int i = 0; i < _capeBase.Length; i++)
            {
                Vector3 b = _capeBase[i];
                float v = Mathf.Clamp01(-b.y / _capeLength);
                float wave = Mathf.Sin(time * rate - v * 5.5f + b.x * 4f) + 0.45f * Mathf.Sin(time * rate * 1.7f - v * 9f - b.x * 9f);
                float fold = Mathf.Cos(b.x * 34f) * 0.014f * v;
                // Hem curls outward with speed instead of swinging like a board
                float curl = v * v * 0.030f * Mathf.Min(speed, 5.5f);
                _capeVerts[i] = new Vector3(b.x * (1f - 0.10f * v * _move) + wave * amp * 0.2f * v, b.y + curl * 0.45f, b.z - wave * amp * v * v - fold - curl);
            }
            _capeMesh.vertices = _capeVerts;
            _capeMesh.RecalculateNormals();
            _capeMesh.RecalculateBounds();
        }

        private void AnimateSitting(float time, float dt)
        {
            float breath = Mathf.Sin(time * 1.5f);
            torso.localRotation = Quaternion.Euler(9f + breath * 1.3f, Mathf.Sin(time * 0.4f) * 4f, Mathf.Sin(time * 0.3f) * 1.5f);
            if (head != null) head.localRotation = Quaternion.Euler(4f + breath, Mathf.Sin(time * 0.6f) * 22f, Mathf.Sin(time * 0.45f) * 4f);
            // Hands in the lap; now and then the right hand rises as he talks
            float talk = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.8f, Mathf.Sin(time * 0.8f)));
            Vector3 right = Vector3.Lerp(new Vector3(-0.10f, -0.33f, 0.29f), new Vector3(-0.02f, -0.14f + Mathf.Sin(time * 5f) * 0.025f, 0.38f), talk);
            _leftHand = Damp(_leftHand, new Vector3(0.10f, -0.34f, 0.29f), 8f, dt);
            _rightHand = Damp(_rightHand, right, 8f, dt);
            if (leftArm != null) SolveLimb(leftArm, leftForearm, UpperArm, LowerArm, _leftHand, new Vector3(-0.8f, -0.5f, -0.6f), -1f);
            if (rightArm != null) SolveLimb(rightArm, rightForearm, UpperArm, LowerArm, _rightHand, new Vector3(0.8f, -0.5f, -0.6f), -1f);
        }
    }
}
