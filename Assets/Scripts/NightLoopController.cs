using System;
using System.Collections.Generic;
using System.Linq;
using Anomalies;
using Cysharp.Threading.Tasks;
using Rooms;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

public sealed class NightLoopController : MonoBehaviour
{
    [Serializable]
    private sealed class Night
    {
        public bool IsIntroduction;
        [Min(1)] public int MarkSlots = 1;
        [Min(0)] public int MaxAnomalies = 1;
    }

    [SerializeField] private GameFlowController _gameFlow;
    [SerializeField] private Room _inspectionRoom;
    [SerializeField] private Transform _bed;
    [SerializeField, Min(0f)] private float _bedReach = 1.2f;
    [SerializeField, Min(0f)] private float _markReach = 1.4f;
    [SerializeField] private AnomalyMarkTarget[] _markTargets;
    [Header("Anomaly Selection")]
    [SerializeField] private Anomaly[] _anomalyPool = Array.Empty<Anomaly>();
    [SerializeField, Range(0f, 1f)] private float _cleanNightChance = 0.25f;
    [SerializeField] private Night[] _nights;
    [SerializeField] private TMP_Text _status;
    [SerializeField] private TMP_Text _prompt;

    private readonly List<AnomalyMarkTarget> _marks = new();
    private readonly HashSet<AnomalyMarkTarget> _expected = new();
    private readonly List<Anomaly> _activeAnomalies = new();
    private Character _player;
    private int _nightIndex;
    private int _replacementSlot;
    private bool _visitedRoom;
    private bool _complete;
    private bool _submitting;
    private string _nightMessage;

    private Night CurrentNight => _nights[_nightIndex];

    [Inject]
    private void Construct(Character player)
    {
        _player = player;
    }

    private void Start()
    {
        if (_nights.Length == 0)
        {
            enabled = false;
            return;
        }

        _status.outlineWidth = 0.22f;
        BeginNight(0, null);
    }

    private void Update()
    {
        if (_complete || _submitting || _gameFlow.IsPlaying || _player.IsTeleporting)
        {
            _prompt.text = string.Empty;
            return;
        }

        if (_player.CurrentRoom == _inspectionRoom)
        {
            _visitedRoom = true;
        }

        Keyboard keyboard = Keyboard.current;
        bool interact = keyboard != null && keyboard.eKey.wasPressedThisFrame;
        Vector2 position = _player.transform.position;
        if ((position - (Vector2)_bed.position).sqrMagnitude <= _bedReach * _bedReach)
        {
            _prompt.text = GetBedPrompt();
            if (interact && _visitedRoom)
            {
                SubmitAsync().Forget();
            }

            return;
        }

        if (CurrentNight.IsIntroduction)
        {
            _prompt.text = _visitedRoom
                ? "Look around, then return to bed."
                : "Left-click near a door to enter.";
            return;
        }

        AnomalyMarkTarget target = FindClosestTarget(position);
        if (target == null)
        {
            _prompt.text = _visitedRoom
                ? "Look for changes, then return to bed."
                : "Left-click near a door to enter.";
            return;
        }

        int existingSlot = _marks.IndexOf(target);
        bool replace = existingSlot < 0 && _marks.Count >= CurrentNight.MarkSlots;
        if (replace && _marks.Count > 1 && keyboard != null && keyboard.tabKey.wasPressedThisFrame)
        {
            _replacementSlot = (_replacementSlot + 1) % _marks.Count;
        }

        _prompt.text = GetMarkPrompt(target, existingSlot, replace);
        if (interact)
        {
            UpdateMarks(target, existingSlot, replace);
            RefreshStatus();
        }
    }

    private string GetBedPrompt()
    {
        if (!_visitedRoom)
        {
            return "Check the living room first.";
        }

        return CurrentNight.IsIntroduction ? "E  Go to sleep" : "E  Sleep and check marks";
    }

    private AnomalyMarkTarget FindClosestTarget(Vector2 position)
    {
        AnomalyMarkTarget closest = null;
        float closestDistance = _markReach * _markReach;
        foreach (AnomalyMarkTarget target in _markTargets)
        {
            if (target == null || !target.isActiveAndEnabled)
            {
                continue;
            }

            float distance = (position - target.InteractionPosition).sqrMagnitude;
            if (distance <= closestDistance)
            {
                closestDistance = distance;
                closest = target;
            }
        }

        return closest;
    }

    private string GetMarkPrompt(AnomalyMarkTarget target, int existingSlot, bool replace)
    {
        if (existingSlot >= 0)
        {
            return $"E  Remove mark: {target.DisplayName}";
        }

        if (!replace)
        {
            return $"E  Mark {target.DisplayName}";
        }

        string prompt = $"E  Replace slot {_replacementSlot + 1} ({_marks[_replacementSlot].DisplayName}) with {target.DisplayName}";
        return _marks.Count > 1 ? prompt + "\nTab  Choose slot" : prompt;
    }

    private void UpdateMarks(AnomalyMarkTarget target, int existingSlot, bool replace)
    {
        if (existingSlot >= 0)
        {
            _marks.RemoveAt(existingSlot);
            _replacementSlot = 0;
        }
        else if (replace)
        {
            _marks[_replacementSlot] = target;
        }
        else
        {
            _marks.Add(target);
        }
    }

    private async UniTask SubmitAsync()
    {
        _submitting = true;
        _prompt.text = string.Empty;
        try
        {
            bool introduction = CurrentNight.IsIntroduction;
            bool correct = introduction || _expected.SetEquals(_marks);
            if (correct && _nightIndex == _nights.Length - 1)
            {
                EndNight();
                _complete = true;
                RefreshStatus();
                return;
            }

            int nextNight = correct ? _nightIndex + 1 : 0;
            string message = introduction ? "Mark changes. Leave normal rooms unmarked."
                : correct ? "Marks correct." : "Wrong marks. Back to Night 1.";
            await _gameFlow.PlayWakeUpAsync(() =>
            {
                EndNight();
                BeginNight(nextNight, message);
            });
        }
        finally
        {
            _submitting = false;
        }
    }

    private void BeginNight(int index, string message)
    {
        _nightIndex = index;
        _nightMessage = message;
        _visitedRoom = false;
        _replacementSlot = 0;
        _marks.Clear();
        _expected.Clear();

        if (!CurrentNight.IsIntroduction)
        {
            RollAnomalies();
        }

        RefreshStatus();
    }

    private void RollAnomalies()
    {
        int limit = Mathf.Min(CurrentNight.MaxAnomalies, CurrentNight.MarkSlots);
        if (limit <= 0 || _anomalyPool.Length == 0 || _cleanNightChance >= 1f ||
            (_cleanNightChance > 0f && UnityEngine.Random.value < _cleanNightChance))
        {
            return;
        }

        var candidates = new List<Anomaly>(_anomalyPool);
        int count = UnityEngine.Random.Range(1, Mathf.Min(limit, candidates.Count) + 1);
        while (_activeAnomalies.Count < count && candidates.Count > 0)
        {
            int index = UnityEngine.Random.Range(0, candidates.Count);
            Anomaly anomaly = candidates[index];
            int lastIndex = candidates.Count - 1;
            candidates[index] = candidates[lastIndex];
            candidates.RemoveAt(lastIndex);

            AnomalyMarkTarget target = anomaly == null ? null : anomaly.MarkTarget;
            if (target == null || !target.isActiveAndEnabled || Array.IndexOf(_markTargets, target) < 0 ||
                _expected.Contains(target) || !anomaly.TryActivate())
            {
                continue;
            }

            _activeAnomalies.Add(anomaly);
            _expected.Add(target);
        }
    }

    private void EndNight()
    {
        foreach (Anomaly anomaly in _activeAnomalies)
        {
            anomaly.Deactivate();
        }

        _activeAnomalies.Clear();
    }

    private void RefreshStatus()
    {
        if (_complete)
        {
            _status.text = $"{_nights.Length} nights cleared.";
            return;
        }

        string status = $"Night {_nightIndex + 1} / {_nights.Length}";
        if (CurrentNight.IsIntroduction)
        {
            status += "\nLearn what the living room looks like.";
        }
        else
        {
            status += $"\nMarks {_marks.Count} / {CurrentNight.MarkSlots}";
            if (_marks.Count > 0)
            {
                status += "\n" + string.Join("\n", _marks.Select((mark, index) => $"{index + 1}. {mark.DisplayName}"));
            }
        }

        if (!string.IsNullOrEmpty(_nightMessage))
        {
            status += "\n" + _nightMessage;
        }

        _status.text = status;
    }
}
