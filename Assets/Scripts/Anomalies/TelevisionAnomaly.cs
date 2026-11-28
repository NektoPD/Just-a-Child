using UnityEngine;
using Zenject;

namespace Anomalies
{
    public sealed class TelevisionAnomaly : TriggeredAnomaly
    {
        // Pixel dimensions of the TV sprite; the broadcast leaves its frame visible.
        private const int TextureWidth = 29;
        private const int TextureHeight = 37;
        private const int ScreenHeight = 16;

        [SerializeField] private SpriteRenderer _screen;
        [SerializeField, Min(0.1f)] private float _triggerRadius = 1.05f;
        [SerializeField, Min(0.1f)] private float _broadcastSeconds = 1.6f;

        private Character _player;
        private Texture2D _texture;
        private Sprite _broadcast;
        private Color32[] _pixels;
        private float _startedAt;
        private int _lastFrame;

        [Inject]
        private void Construct(Character player)
        {
            _player = player;
        }

        private void Update()
        {
            if (!IsActive)
            {
                return;
            }

            if (!HasTriggered)
            {
                if (_player != null && !_player.IsTeleporting &&
                    ((Vector2)_player.transform.position - MarkTarget.InteractionPosition).sqrMagnitude
                    <= _triggerRadius * _triggerRadius)
                {
                    TryTrigger();
                }

                return;
            }

            if (!_screen.enabled)
            {
                return;
            }

            float elapsed = Time.time - _startedAt;
            if (elapsed >= _broadcastSeconds)
            {
                _screen.enabled = false;
                return;
            }

            int frame = Mathf.FloorToInt(elapsed * 8f);
            if (_lastFrame != frame)
            {
                DrawFrame(frame);
            }
        }

        protected override void PlayEffect()
        {
            if (_texture == null)
            {
                _texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false)
                {
                    name = "Television Broadcast",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                _pixels = new Color32[TextureWidth * TextureHeight];
                _broadcast = Sprite.Create(_texture, new Rect(0f, 0f, TextureWidth, TextureHeight),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                _screen.sprite = _broadcast;
            }

            _startedAt = Time.time;
            DrawFrame(0);
            _screen.enabled = true;
        }

        protected override void ResetEffect()
        {
            _screen.enabled = false;
        }

        private void DrawFrame(int frame)
        {
            _lastFrame = frame;
            for (int x = 4; x <= 24; x++)
            {
                int top = 6 + x / 2;
                int eyeX = x - 14;
                for (int row = 0; row < ScreenHeight; row++)
                {
                    int eyeY = row - 7;
                    int grain = ((x * 37 + row * 53 + frame * 71) ^ (x * row * 11 + frame * 29)) & 31;
                    byte background = (byte)(37 + grain + (row % 2) * 10);
                    Color32 color = new Color32(background, (byte)(background + 10), (byte)(background + 16), 255);

                    // The interference breaks up briefly before the eye opens.
                    if (frame > 0 && Mathf.Abs(eyeX) + Mathf.Abs(eyeY) * 2 <= 9)
                    {
                        color = eyeX * eyeX + eyeY * eyeY <= 5
                            ? new Color32(24, 4, 10, 255)
                            : new Color32((byte)(173 + grain * 2), 39, 53, 255);
                    }

                    int y = TextureHeight - 1 - top - row;
                    _pixels[y * TextureWidth + x] = color;
                }
            }

            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        private void OnDestroy()
        {
            Destroy(_broadcast);
            Destroy(_texture);
        }
    }
}
