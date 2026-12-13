using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rooms
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class RoomTeleport : MonoBehaviour
    {
        [SerializeField] private Room _targetRoom;
        [SerializeField] private Transform _targetEntryPoint;
        [SerializeField] private NightLoopController _nightLoop;
        [SerializeField] private GameObject _lockedVisual;
        [SerializeField] private GameObject _unlockedVisual;

        private Collider2D _collider;
        private SpriteRenderer _doorRenderer;
        private Character _playerInReach;

        public Room TargetRoom => _targetRoom;
        public Transform TargetEntryPoint => _targetEntryPoint != null
            ? _targetEntryPoint
            : _targetRoom != null ? _targetRoom.EntryPoint : null;
        public bool PlayerInReach => _playerInReach != null && IsDoorPresent;
        private bool IsDoorPresent => _unlockedVisual == null ||
            (IsUnlocked && _unlockedVisual.activeInHierarchy &&
             (_doorRenderer == null || (_doorRenderer.enabled && _doorRenderer.color.a > 0f)));

        public bool IsUnlocked => _targetRoom != null && (_nightLoop != null ? _nightLoop.NightNumber : 1) >= _targetRoom.UnlockNight;

        public string DoorPrompt => IsUnlocked && IsDoorPresent ? "LMB  Open" : string.Empty;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
            if (_unlockedVisual != null)
            {
                _doorRenderer = _unlockedVisual.GetComponentInChildren<SpriteRenderer>(true);
            }

            if (!_collider.isTrigger)
            {
                Debug.LogWarning("RoomTeleport requires a trigger Collider2D.", this);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            SetPlayerIfFound(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            SetPlayerIfFound(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            Character character = other.GetComponentInParent<Character>();

            if (character == _playerInReach)
            {
                _playerInReach = null;
            }
        }

        private void UpdateDoorVisuals()
        {
            if (_lockedVisual == null && _unlockedVisual == null)
            {
                return;
            }

            bool unlocked = IsUnlocked;
            if (_lockedVisual != null && _lockedVisual.activeSelf == unlocked)
            {
                _lockedVisual.SetActive(!unlocked);
            }

            if (_unlockedVisual != null && _unlockedVisual.activeSelf != unlocked)
            {
                _unlockedVisual.SetActive(unlocked);
            }
        }

        private void Update()
        {
            UpdateDoorVisuals();

            if (!PlayerInReach || _playerInReach.IsTeleporting || Mouse.current == null ||
                !Mouse.current.leftButton.wasPressedThisFrame)
            {
                return;
            }

            if (_nightLoop != null && _nightLoop.FindDoorInReach(_playerInReach.transform.position) != this)
            {
                return;
            }

            if (!IsUnlocked)
            {
                _nightLoop?.ShowThought("It won't open.");
                return;
            }

            TeleportPlayerAsync().Forget();
        }

        private void SetPlayerIfFound(Collider2D other)
        {
            Character character = other.GetComponentInParent<Character>();

            if (character != null)
            {
                _playerInReach = character;
            }
        }

        private async UniTask TeleportPlayerAsync()
        {
            if (_targetRoom == null)
            {
                Debug.LogWarning("RoomTeleport has no target Room assigned.", this);
                return;
            }

            Character player = _playerInReach;

            if (!await player.TeleportToAsync(_targetRoom, _targetEntryPoint))
            {
                Debug.LogWarning("RoomTeleport could not teleport the player.", this);
            }
        }
    }
}
