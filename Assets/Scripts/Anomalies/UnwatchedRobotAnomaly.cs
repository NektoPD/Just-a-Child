using Rooms;
using UnityEngine;
using Zenject;

namespace Anomalies
{
    public sealed class UnwatchedRobotAnomaly : Anomaly
    {
        [SerializeField] private Transform _robot;
        [SerializeField] private Room _room;

        private Character _player;
        private Vector3 _restPosition;
        private Vector2 _lastPlayerPosition;
        private float _stillTime;

        [Inject]
        private void Construct(Character player) => _player = player;

        protected override void OnActivated()
        {
            _restPosition = _robot.localPosition;
            _lastPlayerPosition = _player != null ? _player.transform.position : Vector2.zero;
            _stillTime = 0f;
        }

        private void Update()
        {
            if (!IsActive || _player == null)
            {
                return;
            }

            Vector2 position = _player.transform.position;
            bool moved = (position - _lastPlayerPosition).sqrMagnitude > 0.000001f;
            _lastPlayerPosition = position;
            bool nearby = !_player.IsTeleporting && (_player.CurrentRoom == _room || _player.CurrentRoom == null)
                && Vector2.Distance(position, MarkTarget.InteractionPosition) < 2.1f;
            _stillTime = moved || !nearby ? 0f : _stillTime + Time.deltaTime;
            Vector3 target = _restPosition;
            if (_stillTime >= 0.45f)
            {
                int step = Mathf.Min(4, 1 + Mathf.FloorToInt((_stillTime - 0.45f) / 0.25f));
                target += new Vector3(-0.033f * step, -0.013f * step, 0f);
            }

            _robot.localPosition = Vector3.MoveTowards(_robot.localPosition, target, 0.45f * Time.deltaTime);
        }

        protected override void OnDeactivated() => _robot.localPosition = _restPosition;
    }
}
