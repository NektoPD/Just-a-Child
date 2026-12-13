using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] private Image _overlay;
        [SerializeField, Min(0f)] private float _duration;
        [SerializeField] private AudioSource _doorAudio;
        [SerializeField] private AudioClip _doorCreak;
        private DoorTransitionGraphic _door;

        public void SetDark(bool isDark)
        {
            Color color = _overlay.color;
            color.a = isDark ? 1f : 0f;
            _overlay.color = color;
        }

        public UniTask FadeInAsync()
        {
            return FadeAsync(1f, _duration);
        }

        public UniTask FadeOutAsync()
        {
            return FadeAsync(0f, _duration);
        }

        public async UniTask PlayDoorAsync(CancellationToken cancellationToken)
        {
            await FadeAsync(1f, 0.26f).AttachExternalCancellation(cancellationToken);
            EnsureDoor();
            _door.Progress = 0f;
            _door.gameObject.SetActive(true);
            try
            {
                if (_doorAudio != null && _doorCreak != null)
                {
                    _doorAudio.PlayOneShot(_doorCreak, 0.3f);
                }

                Tween animation = DOTween.To(() => _door.Progress, value => _door.Progress = value, 1f, 0.95f)
                    .SetEase(Ease.Linear)
                    .SetLink(gameObject);
                try
                {
                    await animation.AsyncWaitForCompletion().AsUniTask().AttachExternalCancellation(cancellationToken);
                }
                finally
                {
                    animation.Kill();
                }
            }
            finally
            {
                if (_door != null)
                {
                    _door.gameObject.SetActive(false);
                }
            }
        }

        public UniTask RevealRoomAsync()
        {
            return FadeAsync(0f, 0.32f);
        }

        private async UniTask FadeAsync(float alpha, float duration)
        {
            await _overlay.DOFade(alpha, duration)
                .SetLink(gameObject)
                .AsyncWaitForCompletion();
        }

        private void EnsureDoor()
        {
            if (_door != null)
            {
                return;
            }

            var door = new GameObject("Door Transition", typeof(RectTransform));
            door.layer = _overlay.gameObject.layer;
            var rect = (RectTransform)door.transform;
            rect.SetParent(_overlay.rectTransform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _door = door.AddComponent<DoorTransitionGraphic>();
            _door.raycastTarget = false;
        }
    }
}
