using UnityEngine;

namespace Anomalies
{
    public sealed class TransformAnomaly : Anomaly
    {
        [SerializeField] private Vector3 _localOffset;
        [SerializeField] private float _localAngle;
        [SerializeField] private float _degreesPerSecond;
        [SerializeField, Min(0f)] private float _bobHeight;
        [SerializeField, Min(0f)] private float _bobFrequency = 1f;

        private Vector3 _originalPosition;
        private Quaternion _originalRotation;
        private float _startedAt;

        protected override void OnActivated()
        {
            _originalPosition = transform.localPosition;
            _originalRotation = transform.localRotation;
            _startedAt = Time.time;
            ApplyMotion(0f);
        }

        private void Update()
        {
            if (IsActive)
            {
                ApplyMotion(Time.time - _startedAt);
            }
        }

        protected override void OnDeactivated()
        {
            transform.localPosition = _originalPosition;
            transform.localRotation = _originalRotation;
        }

        private void ApplyMotion(float elapsed)
        {
            float bob = _bobHeight * Mathf.Sin(elapsed * _bobFrequency * Mathf.PI * 2f);
            transform.localPosition = _originalPosition + _localOffset + Vector3.up * bob;
            transform.localRotation = _originalRotation *
                Quaternion.Euler(0f, 0f, _localAngle + elapsed * _degreesPerSecond);
        }
    }
}
