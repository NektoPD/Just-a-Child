using System.Collections.Generic;
using UnityEngine;

namespace Anomalies
{
    public sealed class CurtainPeekAnomaly : Anomaly
    {
        [SerializeField] private SpriteRenderer _figure;
        [SerializeField, Min(0.01f)] private float _retreatSpeed = 1.3f;
        [SerializeField] private Vector3 _retreatOffset = new Vector3(0.22f, 0f, 0f);

        private Vector3 _peekPosition;
        private readonly HashSet<Collider2D> _playersInside = new();

        protected override void OnActivated()
        {
            _peekPosition = _figure.transform.localPosition;
            _playersInside.Clear();
            _figure.enabled = true;
        }

        private void Update()
        {
            if (!IsActive)
            {
                return;
            }

            bool hiding = _playersInside.Count > 0;
            Transform figure = _figure.transform;
            Vector3 target = hiding ? _peekPosition + _retreatOffset : _peekPosition;
            if (figure.localPosition != target)
            {
                figure.localPosition = Vector3.MoveTowards(figure.localPosition, target, _retreatSpeed * Time.deltaTime);
            }

            bool visible = !hiding || figure.localPosition != target;
            if (_figure.enabled != visible)
            {
                _figure.enabled = visible;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryRetreat(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryRetreat(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            _playersInside.Remove(other);
        }

        private void TryRetreat(Collider2D other)
        {
            if (IsActive && !_playersInside.Contains(other) &&
                other.GetComponentInParent<Character>() is Character player && !player.IsTeleporting)
            {
                _playersInside.Add(other);
            }
        }

        protected override void OnDeactivated()
        {
            _figure.enabled = false;
            _playersInside.Clear();
            _figure.transform.localPosition = _peekPosition;
        }
    }
}
