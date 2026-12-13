using System.Collections;
using Rooms;
using UnityEngine;
using Zenject;

namespace Anomalies
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class PianoAnswerAnomaly : Anomaly
    {
        [SerializeField] private SpriteRenderer _piano;
        [SerializeField] private Room _room;

        private readonly AudioClip[] _notes = new AudioClip[3];
        private Character _player;
        private AudioSource _audio;
        private Coroutine _answer;
        private Vector2 _previousPosition;
        private Color _normalColor;
        private float _distance;
        private float _lastMovementTime;
        private float _lastStepTime;
        private float _firstInterval;
        private float _secondInterval;
        private int _steps;
        private bool _listening;

        [Inject]
        private void Construct(Character player) => _player = player;

        protected override void OnActivated()
        {
            _audio = GetComponent<AudioSource>();
            _normalColor = _piano.color;
            if (_notes[0] == null)
            {
                _notes[0] = CreateNote(196f);
                _notes[1] = CreateNote(233.08f);
                _notes[2] = CreateNote(185f);
            }
            ResetListening();
        }

        private void Update()
        {
            if (!IsActive || _player == null)
            {
                return;
            }

            Vector2 position = _player.transform.position;
            if (_player.IsTeleporting || _player.CurrentRoom != _room
                || Vector2.Distance(position, MarkTarget.InteractionPosition) > 2.7f)
            {
                ResetListening();
                return;
            }
            if (!_listening)
            {
                _previousPosition = position;
                _listening = true;
            }

            float movement = Vector2.Distance(position, _previousPosition);
            _previousPosition = position;
            if (_answer != null)
            {
                return;
            }
            if (movement > 0.001f)
            {
                _lastMovementTime = Time.time;
                _distance += movement;
                if (_distance >= 0.29f)
                {
                    _firstInterval = _secondInterval;
                    _secondInterval = Mathf.Clamp(Time.time - _lastStepTime, 0.14f, 0.65f);
                    _lastStepTime = Time.time;
                    _steps++;
                    _distance %= 0.29f;
                }
            }
            else if (Time.time - _lastMovementTime > 0.4f)
            {
                if (_steps >= 3)
                {
                    _answer = StartCoroutine(PlayAnswer(_firstInterval, _secondInterval));
                }
                _steps = 0;
                _distance = 0f;
            }
        }

        private IEnumerator PlayAnswer(float firstInterval, float secondInterval)
        {
            float[] intervals = { firstInterval, secondInterval, 0.25f };
            for (int i = 0; i < _notes.Length; i++)
            {
                _audio.PlayOneShot(_notes[i]);
                SetColor(Color.Lerp(_normalColor, new Color(0.8f, 0.60f, 1f), 0.6f));
                yield return new WaitForSeconds(0.10f);
                SetColor(_normalColor);
                yield return new WaitForSeconds(intervals[i] - 0.10f);
            }
            _answer = null;
        }

        private void SetColor(Color color)
        {
            color.a = _piano.color.a;
            _piano.color = color;
        }

        private void ResetListening()
        {
            if (_answer != null)
            {
                StopCoroutine(_answer);
                _answer = null;
                _audio.Stop();
                SetColor(_normalColor);
            }
            _listening = false;
            _steps = 0;
            _distance = 0f;
        }

        private static AudioClip CreateNote(float frequency)
        {
            const int sampleRate = 22050;
            var samples = new float[sampleRate / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                float phase = 2f * Mathf.PI * frequency * time;
                float envelope = Mathf.Min(time * 290f, 1f) * Mathf.Exp(-10f * time);
                samples[i] = envelope * (0.52f * Mathf.Sin(phase) + 0.21f * Mathf.Sin(2.01f * phase)
                    + 0.08f * Mathf.Sin(3.02f * phase));
            }
            AudioClip clip = AudioClip.Create("Piano echo", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        protected override void OnDeactivated()
        {
            ResetListening();
            _audio.Stop();
            SetColor(_normalColor);
        }

        private void OnDestroy()
        {
            foreach (AudioClip note in _notes)
            {
                Destroy(note);
            }
        }
    }
}
