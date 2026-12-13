using System.Collections.Generic;
using UnityEngine;
using Zenject;

namespace Anomalies
{
    public sealed class MirrorEchoAnomaly : Anomaly
    {
        [SerializeField] private SpriteRenderer _reflection;
        [SerializeField, Min(0.1f)] private float _viewRadius = 2f;
        [SerializeField, Min(0f)] private float _echoDelay = 0.4f;

        private readonly Queue<Pose> _history = new();
        private Character _player;
        private SpriteRenderer _playerSprite;
        private Vector3 _mirrorCenter;
        private Pose _echo;

        private struct Pose
        {
            public float Time;
            public Vector2 Position;
            public Sprite Sprite;
            public bool FlipX;
        }

        [Inject]
        private void Construct(Character player)
        {
            _player = player;
            _playerSprite = player.GetComponent<SpriteRenderer>();
        }

        protected override void OnActivated()
        {
            _mirrorCenter = _reflection.transform.localPosition;
            _history.Clear();
        }

        private void LateUpdate()
        {
            if (!IsActive)
            {
                return;
            }

            if (_player == null || _playerSprite == null || _player.IsTeleporting ||
                ((Vector2)_player.transform.position - MarkTarget.InteractionPosition).sqrMagnitude > _viewRadius * _viewRadius)
            {
                _reflection.enabled = false;
                _history.Clear();
                return;
            }

            var pose = new Pose
            {
                Time = Time.unscaledTime,
                Position = _player.transform.position,
                Sprite = _playerSprite.sprite,
                FlipX = _playerSprite.flipX
            };
            if (_history.Count == 0)
            {
                _echo = pose;
            }
            _history.Enqueue(pose);
            while (_history.Count > 0 && _history.Peek().Time <= pose.Time - _echoDelay)
            {
                _echo = _history.Dequeue();
            }

            Vector2 offset = _echo.Position - MarkTarget.InteractionPosition;
            _reflection.transform.localPosition = _mirrorCenter + new Vector3(
                -Mathf.Clamp(offset.x * 0.04f, -0.032f, 0.032f),
                Mathf.Clamp(offset.y * 0.02f, -0.012f, 0.012f), 0f);
            _reflection.sprite = _echo.Sprite;
            _reflection.flipX = !_echo.FlipX;
            _reflection.enabled = true;
        }

        protected override void OnDeactivated()
        {
            _history.Clear();
            _reflection.enabled = false;
            _reflection.transform.localPosition = _mirrorCenter;
        }
    }
}
