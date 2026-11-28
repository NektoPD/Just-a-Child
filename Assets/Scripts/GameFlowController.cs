using System;
using Cinemachine;
using Cysharp.Threading.Tasks;
using UI;
using UnityEngine;
using Zenject;

public sealed class GameFlowController : MonoBehaviour
{
    private static readonly int SleepState = Animator.StringToHash("Base Layer.Kid_Sleep");
    private static readonly int WakeUpState = Animator.StringToHash("Base Layer.Kid_WakeUp");
    private static readonly int IdleState = Animator.StringToHash("Base Layer.IdleCharacter");

    [SerializeField] private Transform _bedSpawn;
    [SerializeField] private Transform _bedExit;

    [Header("Wake-up cue")]
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _wakeUpSound;
    [SerializeField, Range(0f, 1f)] private float _wakeUpVolume = 0.35f;
    [SerializeField, Min(0f)] private float _sleepHold = 0.45f;
    [SerializeField, Min(0f)] private float _soundLead = 0.2f;

    private Character _player;
    private CinemachineVirtualCamera _camera;
    private ScreenFader _screenFader;
    private bool _isPlaying;

    public bool IsPlaying => _isPlaying;

    [Inject]
    private void Construct(Character player, CinemachineVirtualCamera camera, ScreenFader screenFader)
    {
        _player = player;
        _camera = camera;
        _screenFader = screenFader;
    }

    private void Start()
    {
        PlayWakeUpSequenceAsync(startCovered: true, prepareNight: null).Forget();
    }

    /// <summary>Replays the wake-up. The next night's setup runs while the screen is black.</summary>
    public UniTask<bool> PlayWakeUpAsync(Action prepareNight = null)
    {
        return PlayWakeUpSequenceAsync(startCovered: false, prepareNight);
    }

    private async UniTask<bool> PlayWakeUpSequenceAsync(bool startCovered, Action prepareNight)
    {
        if (_isPlaying || (_player != null && _player.IsTeleporting))
        {
            return false;
        }

        if (_player == null || _screenFader == null || _bedSpawn == null || _bedExit == null ||
            !_player.TryGetComponent(out MovementController movement) ||
            !_player.TryGetComponent(out Animator animator) || !animator.isActiveAndEnabled ||
            !animator.HasState(0, SleepState) || !animator.HasState(0, WakeUpState) ||
            !animator.HasState(0, IdleState))
        {
            Debug.LogError("Wake-up needs a player, a screen fader, both bed points and all three Animator states.", this);
            if (startCovered && _screenFader != null)
            {
                _screenFader.SetDark(false);
            }

            return false;
        }

        var cancellationToken = destroyCancellationToken;
        _isPlaying = true;
        bool movementWasEnabled = movement.enabled;
        movement.enabled = false;

        try
        {
            if (startCovered)
            {
                _screenFader.SetDark(true);
            }
            else
            {
                await _screenFader.FadeInAsync().AttachExternalCancellation(cancellationToken);
            }

            prepareNight?.Invoke();
            Vector3 previousPosition = _player.transform.position;
            _player.ApplyTeleport(_bedSpawn);
            if (_camera != null)
            {
                _camera.OnTargetObjectWarped(_player.transform, _player.transform.position - previousPosition);
                _camera.PreviousStateIsValid = false;
            }

            animator.Play(SleepState, 0, 0f);
            animator.Update(0f);
            await UniTask.NextFrame(cancellationToken: cancellationToken);
            await _screenFader.FadeOutAsync().AttachExternalCancellation(cancellationToken);
            await UniTask.Delay(TimeSpan.FromSeconds(_sleepHold), cancellationToken: cancellationToken);

            if (_audioSource != null && _wakeUpSound != null)
            {
                _audioSource.PlayOneShot(_wakeUpSound, _wakeUpVolume);
                await UniTask.Delay(TimeSpan.FromSeconds(_soundLead), cancellationToken: cancellationToken);
            }

            animator.Play(WakeUpState, 0, 0f);
            animator.Update(0f);
            await UniTask.WaitUntil(() => animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f,
                cancellationToken: cancellationToken);

            _player.ApplyTeleport(_bedExit);
            return true;
        }
        finally
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                animator.Play(IdleState, 0, 0f);
                if (movement != null)
                {
                    movement.enabled = movementWasEnabled;
                }

                _screenFader.SetDark(false);
            }

            _isPlaying = false;
        }
    }
}
