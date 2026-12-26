using UnityEngine;

namespace HarputEscape
{
    public enum CharacterPose { Idle, Walk, Crouch, Investigate, Chase, Sitting }

    public class CharacterAnimator : MonoBehaviour
    {
        public Transform head;
        public Transform torso;
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform cape;
        public Transform lantern;

        public bool isGuard;
        public bool isSittingNpc;

        private Vector3 _lastPos;
        private float _walkCycle;
        private float _throwTimer;
        private Quaternion _baseCapeRot = Quaternion.identity;
        private Quaternion _baseTorsoRot = Quaternion.identity;
        private Vector3 _baseTorsoLocalPos;
        private Vector3 _baseHeadLocalPos;

        public bool IsCrouching { get; set; }
        public bool IsInvestigating { get; set; }
        public bool IsChasing { get; set; }

        private void Awake()
        {
            _lastPos = transform.position;
            if (cape != null) _baseCapeRot = cape.localRotation;
            if (torso != null)
            {
                _baseTorsoRot = torso.localRotation;
                _baseTorsoLocalPos = torso.localPosition;
            }
            if (head != null) _baseHeadLocalPos = head.localPosition;
        }

        public void TriggerThrow()
        {
            _throwTimer = 0.35f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (isSittingNpc)
            {
                float breath = Mathf.Sin(Time.time * 1.8f);
                if (torso != null) torso.localPosition = _baseTorsoLocalPos + Vector3.up * (breath * 0.02f);
                if (head != null) head.localRotation = Quaternion.Euler(8f + breath * 3f, Mathf.Sin(Time.time * 0.7f) * 18f, 0f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-38f + Mathf.Sin(Time.time * 1.4f) * 6f, 0f, -12f);
                return;
            }

            Vector3 delta = transform.position - _lastPos;
            delta.y = 0f;
            float speed = delta.magnitude / dt;
            _lastPos = transform.position;

            bool moving = speed > 0.25f;
            float strideFreq = IsChasing ? 13.5f : IsCrouching ? 6.5f : 9.2f;
            float strideAmp = moving ? Mathf.Clamp01(speed / 4.2f) * (IsChasing ? 46f : IsCrouching ? 26f : 34f) : 0f;

            if (moving)
                _walkCycle += dt * strideFreq;
            else
                _walkCycle = Mathf.Lerp(_walkCycle, 0f, dt * 6f);

            float swing = Mathf.Sin(_walkCycle) * strideAmp;
            float bob = moving ? Mathf.Abs(Mathf.Sin(_walkCycle)) * 0.06f : Mathf.Sin(Time.time * 2.1f) * 0.015f;

            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            if (leftArm != null)
            {
                float armSwing = isGuard ? -swing * 0.25f - 18f : -swing * 0.85f;
                leftArm.localRotation = Quaternion.Euler(armSwing, 0f, isGuard ? 10f : 4f);
            }

            if (rightArm != null)
            {
                if (_throwTimer > 0f)
                {
                    _throwTimer = Mathf.Max(0f, _throwTimer - dt);
                    float u = 1f - (_throwTimer / 0.35f);
                    float pitch = Mathf.Lerp(-120f, 35f, u);
                    rightArm.localRotation = Quaternion.Euler(pitch, 0f, -8f);
                }
                else
                {
                    float armSwing = isGuard ? -32f + Mathf.Sin(_walkCycle) * 8f : swing * 0.85f;
                    rightArm.localRotation = Quaternion.Euler(armSwing, 0f, isGuard ? -8f : -4f);
                }
            }

            if (torso != null)
            {
                float crouchDrop = IsCrouching ? -0.18f : 0f;
                float lean = IsChasing ? 16f : IsCrouching ? 22f : moving ? 6f : 0f;
                torso.localPosition = Vector3.Lerp(torso.localPosition, _baseTorsoLocalPos + new Vector3(0f, bob + crouchDrop, 0f), dt * 12f);
                torso.localRotation = Quaternion.Slerp(torso.localRotation, _baseTorsoRot * Quaternion.Euler(lean, 0f, 0f), dt * 10f);
            }

            if (head != null)
            {
                float crouchDrop = IsCrouching ? -0.18f : 0f;
                head.localPosition = Vector3.Lerp(head.localPosition, _baseHeadLocalPos + new Vector3(0f, bob + crouchDrop, 0f), dt * 12f);
                float yaw = IsInvestigating ? Mathf.Sin(Time.time * 2.8f) * 38f : 0f;
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(IsCrouching ? -14f : 0f, yaw, 0f), dt * 8f);
            }

            if (cape != null)
            {
                float flutter = moving ? 16f + Mathf.Sin(_walkCycle * 1.3f) * 8f + (IsChasing ? 14f : 0f) : 5f + Mathf.Sin(Time.time * 2.4f) * 3f;
                cape.localRotation = Quaternion.Slerp(cape.localRotation, _baseCapeRot * Quaternion.Euler(flutter, 0f, 0f), dt * 8f);
            }

            if (lantern != null)
            {
                lantern.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 3.2f) * 8f, 0f, Mathf.Cos(Time.time * 2.6f) * 6f);
            }
        }
    }
}
