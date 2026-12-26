using UnityEngine;

namespace HarputEscape
{
    public enum CharacterPose { Idle, Walk, Crouch, Investigate, Chase, Sitting }

    /// <summary>
    /// Fluid two-joint procedural character animator:
    /// shoulder/hip counter-rotation, elbow & knee flexion, idle breathing & weight shift,
    /// head turn anticipation, throw wind-up/follow-through, and live sinusoidal cloth wave for capes.
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        public Transform hips;
        public Transform torso;
        public Transform head;
        public Transform leftArm;
        public Transform leftForearm;
        public Transform rightArm;
        public Transform rightForearm;
        public Transform leftLeg;
        public Transform leftShin;
        public Transform rightLeg;
        public Transform rightShin;
        public Transform cape;
        public MeshFilter capeMeshFilter;
        public Transform lantern;

        public bool isGuard;
        public bool isSittingNpc;

        private Vector3 _lastPos;
        private float _lastYaw;
        private float _walkCycle;
        private float _throwTimer;
        private float _smoothSpeed;
        private float _smoothTurn;
        private Quaternion _baseCapeRot = Quaternion.identity;
        private Vector3 _baseHipsPos;
        private Vector3 _baseTorsoPos;
        private Vector3[] _capeBaseVerts;
        private float _capeLength = 1f;

        public bool IsCrouching { get; set; }
        public bool IsInvestigating { get; set; }
        public bool IsChasing { get; set; }

        private void Awake()
        {
            _lastPos = transform.position;
            _lastYaw = transform.eulerAngles.y;
            if (cape != null) _baseCapeRot = cape.localRotation;
            if (hips != null) _baseHipsPos = hips.localPosition;
            if (torso != null) _baseTorsoPos = torso.localPosition;
            if (capeMeshFilter != null && capeMeshFilter.sharedMesh != null)
            {
                // Clone once so each character animates its own cloth cleanly
                var cloned = Instantiate(capeMeshFilter.sharedMesh);
                capeMeshFilter.sharedMesh = cloned;
                _capeBaseVerts = cloned.vertices;
                float minY = 0f;
                for (int i = 0; i < _capeBaseVerts.Length; i++)
                    if (_capeBaseVerts[i].y < minY) minY = _capeBaseVerts[i].y;
                _capeLength = Mathf.Max(0.2f, -minY);
            }
        }

        public void TriggerThrow()
        {
            _throwTimer = 0.42f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (isSittingNpc)
            {
                float breath = Mathf.Sin(Time.time * 1.7f);
                if (torso != null) torso.localPosition = _baseTorsoPos + Vector3.up * (breath * 0.018f);
                if (head != null) head.localRotation = Quaternion.Euler(10f + breath * 3f, Mathf.Sin(Time.time * 0.65f) * 20f, Mathf.Sin(Time.time * 0.45f) * 4f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-38f + Mathf.Sin(Time.time * 1.3f) * 7f, 0f, -10f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-32f + Mathf.Cos(Time.time * 1.1f) * 4f, 0f, 10f);
                return;
            }

            Vector3 delta = transform.position - _lastPos;
            delta.y = 0f;
            float instSpeed = delta.magnitude / dt;
            _smoothSpeed = Mathf.Lerp(_smoothSpeed, instSpeed, dt * 10f);
            _lastPos = transform.position;

            float yawDelta = Mathf.DeltaAngle(_lastYaw, transform.eulerAngles.y) / dt;
            _smoothTurn = Mathf.Lerp(_smoothTurn, Mathf.Clamp(yawDelta, -180f, 180f), dt * 8f);
            _lastYaw = transform.eulerAngles.y;

            bool moving = _smoothSpeed > 0.2f;
            float normSpeed = Mathf.Clamp01(_smoothSpeed / (IsChasing ? 4.4f : IsCrouching ? 2.8f : 5.2f));
            float freq = IsChasing ? 13.0f : IsCrouching ? 6.2f : 9.4f;
            float legAmp = moving ? normSpeed * (IsChasing ? 46f : IsCrouching ? 28f : 34f) : 0f;

            if (moving) _walkCycle += dt * freq;
            else _walkCycle = Mathf.Lerp(_walkCycle, 0f, dt * 4f);

            float sinW = Mathf.Sin(_walkCycle);
            float cosW = Mathf.Cos(_walkCycle);
            float idleBreath = Mathf.Sin(Time.time * 1.9f);
            float idleShift = Mathf.Sin(Time.time * 0.9f);

            // Hips: vertical stride bounce + crouch drop + gentle idle weight shift
            if (hips != null)
            {
                float bounce = moving ? Mathf.Abs(sinW) * 0.065f * normSpeed : idleBreath * 0.012f;
                float crouchDrop = IsCrouching ? -0.24f : 0f;
                float sideShift = moving ? sinW * 0.028f * normSpeed : idleShift * 0.018f;
                Vector3 targetHip = _baseHipsPos + new Vector3(sideShift, bounce + crouchDrop, 0f);
                hips.localPosition = Vector3.Lerp(hips.localPosition, targetHip, dt * 12f);

                float hipTwist = moving ? -sinW * 8.5f * normSpeed : 0f;
                float hipTilt = moving ? sinW * 2.5f * normSpeed : idleShift * 1.2f;
                hips.localRotation = Quaternion.Slerp(hips.localRotation, Quaternion.Euler(0f, hipTwist, hipTilt), dt * 10f);
            }

            // Torso: counter-twist opposite to hips, lean into run/crouch/turn, throw twist
            float throwTwist = 0f;
            if (_throwTimer > 0f)
            {
                float u = 1f - (_throwTimer / 0.42f);
                throwTwist = u < 0.35f ? Mathf.Lerp(0f, 26f, u / 0.35f) : Mathf.Lerp(26f, -22f, (u - 0.35f) / 0.65f);
            }
            if (torso != null)
            {
                float lean = IsChasing ? 18f : IsCrouching ? 24f : moving ? 8f * normSpeed : 0f;
                float counterTwist = (moving ? sinW * 11f * normSpeed : 0f) + throwTwist;
                float turnBank = Mathf.Clamp(-_smoothTurn * 0.045f, -7f, 7f);
                torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(lean + idleBreath * 1.4f, counterTwist, turnBank), dt * 11f);
            }

            // Two-joint legs (hip swing + natural knee bend on recovery!)
            float lHip = sinW * legAmp + (IsCrouching ? -34f : 0f);
            float rHip = -sinW * legAmp + (IsCrouching ? -34f : 0f);
            float lKnee = IsCrouching ? 56f : (moving ? Mathf.Max(0f, -cosW) * 44f * normSpeed + 6f * normSpeed : 0f);
            float rKnee = IsCrouching ? 56f : (moving ? Mathf.Max(0f, cosW) * 44f * normSpeed + 6f * normSpeed : 0f);

            if (leftLeg != null) leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.Euler(lHip, 0f, 0f), dt * 14f);
            if (leftShin != null) leftShin.localRotation = Quaternion.Slerp(leftShin.localRotation, Quaternion.Euler(lKnee, 0f, 0f), dt * 14f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.Euler(rHip, 0f, 0f), dt * 14f);
            if (rightShin != null) rightShin.localRotation = Quaternion.Slerp(rightShin.localRotation, Quaternion.Euler(rKnee, 0f, 0f), dt * 14f);

            // Two-joint arms (natural elbow flexion!)
            if (leftArm != null)
            {
                float armPitch = isGuard ? -24f - sinW * 10f * normSpeed : -sinW * 28f * normSpeed - (IsCrouching ? 16f : 0f);
                float elbowBend = isGuard ? -48f : (-14f - Mathf.Abs(sinW) * 24f * normSpeed);
                leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(armPitch, 0f, isGuard ? 14f : 6f), dt * 12f);
                if (leftForearm != null) leftForearm.localRotation = Quaternion.Slerp(leftForearm.localRotation, Quaternion.Euler(elbowBend, 0f, 0f), dt * 12f);
            }

            if (rightArm != null)
            {
                if (_throwTimer > 0f)
                {
                    _throwTimer = Mathf.Max(0f, _throwTimer - dt);
                    float u = 1f - (_throwTimer / 0.42f);
                    float pitch = u < 0.35f
                        ? Mathf.Lerp(0f, -140f, u / 0.35f)
                        : Mathf.Lerp(-140f, 28f, (u - 0.35f) / 0.65f);
                    float elbow = u < 0.35f ? -40f : -8f;
                    rightArm.localRotation = Quaternion.Euler(pitch, 0f, -10f);
                    if (rightForearm != null) rightForearm.localRotation = Quaternion.Euler(elbow, 0f, 0f);
                }
                else
                {
                    float armPitch = isGuard ? -42f + sinW * 8f * normSpeed : sinW * 28f * normSpeed - (IsCrouching ? 18f : 0f);
                    float elbowBend = isGuard ? -32f : (-14f - Mathf.Abs(sinW) * 24f * normSpeed);
                    rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(armPitch, 0f, isGuard ? -10f : -6f), dt * 12f);
                    if (rightForearm != null) rightForearm.localRotation = Quaternion.Slerp(rightForearm.localRotation, Quaternion.Euler(elbowBend, 0f, 0f), dt * 12f);
                }
            }

            // Head anticipation & guard scan
            if (head != null)
            {
                float turnLook = Mathf.Clamp(_smoothTurn * 0.16f, -26f, 26f);
                float scan = IsInvestigating ? Mathf.Sin(Time.time * 2.8f) * 38f : 0f;
                float pitchHead = IsCrouching ? -18f : (IsChasing ? -8f : 0f) + idleBreath * 1.6f;
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(pitchHead, turnLook + scan, 0f), dt * 9f);
            }

            // Live curved cape flare + cloth ripple wave!
            if (cape != null)
            {
                float flare = moving ? 12f + normSpeed * (IsChasing ? 24f : 12f) : 4f + idleBreath * 2f;
                float sideSway = Mathf.Clamp(-_smoothTurn * 0.08f, -12f, 12f);
                cape.localRotation = Quaternion.Slerp(cape.localRotation, _baseCapeRot * Quaternion.Euler(flare, 0f, sideSway), dt * 7f);
            }

            if (capeMeshFilter != null && _capeBaseVerts != null && capeMeshFilter.sharedMesh != null)
            {
                var mesh = capeMeshFilter.sharedMesh;
                var verts = new Vector3[_capeBaseVerts.Length];
                float windAmp = 0.025f + normSpeed * 0.085f + (IsChasing ? 0.045f : 0f);
                float windSpeed = 3.2f + normSpeed * 6.0f;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 b = _capeBaseVerts[i];
                    float v = Mathf.Clamp01(-b.y / _capeLength);
                    float wave = Mathf.Sin(Time.time * windSpeed - v * 5.2f + b.x * 3.8f) * windAmp * v * v;
                    verts[i] = new Vector3(b.x + wave * 0.25f, b.y, b.z - wave);
                }
                mesh.vertices = verts;
                mesh.RecalculateNormals();
            }

            if (lantern != null)
            {
                lantern.localRotation = Quaternion.Euler(
                    32f + Mathf.Sin(Time.time * 3.6f) * 8f * (0.6f + normSpeed * 0.5f),
                    0f,
                    Mathf.Cos(Time.time * 2.8f) * 7f);
            }
        }
    }
}
