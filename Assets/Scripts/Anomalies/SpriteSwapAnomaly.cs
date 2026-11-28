using UnityEngine;

namespace Anomalies
{
    public sealed class SpriteSwapAnomaly : Anomaly
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Sprite _alternateSprite;

        private Sprite _normalSprite;

        protected override void OnActivated()
        {
            _normalSprite = _renderer.sprite;
            _renderer.sprite = _alternateSprite;
        }

        protected override void OnDeactivated()
        {
            _renderer.sprite = _normalSprite;
        }
    }
}
