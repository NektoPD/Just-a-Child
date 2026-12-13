using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace UI
{
    [DefaultExecutionOrder(1000)]
    [RequireComponent(typeof(Image))]
    public sealed class PlayerInteractionPrompt : MonoBehaviour
    {
        [SerializeField] private Camera _worldCamera;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField, Min(0f)] private float _headGap = 0.24f;
        [SerializeField, Min(0f)] private float _screenPadding = 24f;
        [SerializeField, Min(0.1f)] private float _displaySeconds = 3f;

        private SpriteRenderer _playerRenderer;
        private RectTransform _prompt;
        private RectTransform _canvas;
        private Image _background;
        private Vector2 _padding;
        private string _currentHint;
        private bool _pendingHint;
        private float _visibleUntil;
        private string _measuredText;
        private float _measuredMaxWidth;

        [Inject]
        private void Construct(Character player)
        {
            _playerRenderer = player.GetComponent<SpriteRenderer>();
        }

        private void Awake()
        {
            _background = GetComponent<Image>();
            _prompt = _background.rectTransform;
            _canvas = (RectTransform)_prompt.parent;
            _padding = _label.rectTransform.offsetMin - _label.rectTransform.offsetMax;
        }

        private void LateUpdate()
        {
            string hint = _label.text;
            float now = Time.unscaledTime;
            if (_currentHint != hint)
            {
                _currentHint = hint;
                _visibleUntil = float.NegativeInfinity;
                _pendingHint = !string.IsNullOrEmpty(hint);
            }

            if (_playerRenderer == null || _worldCamera == null || (!_pendingHint && now >= _visibleUntil))
            {
                SetVisible(false);
                return;
            }

            Bounds playerBounds = _playerRenderer.bounds;
            Vector3 head = playerBounds.center;
            head.y = playerBounds.max.y + _headGap;
            Vector3 screenPoint = _worldCamera.WorldToScreenPoint(head);
            if (screenPoint.z <= 0f ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, screenPoint, null, out Vector2 position))
            {
                SetVisible(false);
                return;
            }

            if (_pendingHint)
            {
                _pendingHint = false;
                _visibleUntil = now + _displaySeconds;
            }

            SetVisible(true);
            Rect canvasRect = _canvas.rect;
            ResizeToFit(Mathf.Max(1f, Mathf.Min(800f, canvasRect.width - 2f * _screenPadding)));

            float edge = _prompt.rect.width * 0.5f + _screenPadding;
            position.x = Mathf.Clamp(position.x, canvasRect.xMin + edge, canvasRect.xMax - edge);
            position.y = Mathf.Clamp(position.y, canvasRect.yMin + _screenPadding,
                canvasRect.yMax - _prompt.rect.height - _screenPadding);
            _prompt.localPosition = position;
        }

        private void ResizeToFit(float maxWidth)
        {
            if (_measuredText == _label.text && Mathf.Approximately(_measuredMaxWidth, maxWidth))
            {
                return;
            }

            _measuredText = _label.text;
            _measuredMaxWidth = maxWidth;

            float preferredWidth = _label.GetPreferredValues(_measuredText, Mathf.Infinity, Mathf.Infinity).x;
            float textWidth = Mathf.Min(Mathf.Ceil(preferredWidth) + 2f, Mathf.Max(1f, maxWidth - _padding.x));
            float textHeight = _label.GetPreferredValues(_measuredText, textWidth, Mathf.Infinity).y;
            _prompt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, textWidth + _padding.x);
            _prompt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Ceil(textHeight) + _padding.y);
        }

        private void SetVisible(bool visible)
        {
            _background.enabled = visible;
            _label.enabled = visible;
        }
    }
}
