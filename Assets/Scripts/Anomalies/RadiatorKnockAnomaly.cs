using System.Collections;
using UnityEngine;
using Zenject;

namespace Anomalies
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class RadiatorKnockAnomaly : Anomaly
    {
        [SerializeField] private SpriteRenderer _fingers;
        [SerializeField, Min(0.1f)] private float _triggerRadius = 1.1f;
        [SerializeField, Min(0.1f)] private float _rearmRadius = 1.55f;

        private Character _player;
        private AudioSource _audio;
        private AudioClip _knock;
        private Texture2D _texture;
        private Sprite _sprite;
        private Coroutine _sequence;
        private bool _armed;

        [Inject]
        private void Construct(Character player)
        {
            _player = player;
        }

        private void Awake()
        {
            _audio = GetComponent<AudioSource>();
        }

        protected override void OnActivated()
        {
            _armed = true;
            if (_sprite != null)
            {
                return;
            }

            CreateFingers();
            const int rate = 22050;
            var samples = new float[rate / 8];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float tone = Mathf.Sin(t * 2f * Mathf.PI * 137f) + 0.35f * Mathf.Sin(t * 2f * Mathf.PI * 401f);
                samples[i] = 0.7f * tone * Mathf.Exp(-t * 52f) * Mathf.Min(1f, t * 500f);
            }
            _knock = AudioClip.Create("Radiator knock", samples.Length, 1, rate, false);
            _knock.SetData(samples, 0);
        }

        private void Update()
        {
            if (!IsActive || _player == null || _player.IsTeleporting)
            {
                return;
            }

            float distance = ((Vector2)_player.transform.position - MarkTarget.InteractionPosition).sqrMagnitude;
            if (distance >= _rearmRadius * _rearmRadius)
            {
                _armed = true;
            }
            else if (_armed && _sequence == null && distance <= _triggerRadius * _triggerRadius)
            {
                _armed = false;
                _sequence = StartCoroutine(PlaySequence());
            }
        }

        private IEnumerator PlaySequence()
        {
            for (int i = 0; i < 3; i++)
            {
                _audio.PlayOneShot(_knock);
                yield return new WaitForSeconds(i == 0 ? 0.27f : i == 1 ? 0.39f : 0.09f);
            }

            _fingers.enabled = true;
            yield return new WaitForSeconds(1f);
            _fingers.enabled = false;
            _sequence = null;
        }

        private void CreateFingers()
        {
            string[] rows = { ".#..#..#.", ".#..#..#.", ".#..#..#.", ".##.##.#.", "..#####..", "...####.." };
            int width = rows[0].Length;
            int height = rows.Length;
            _texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (rows[y][x] == '#')
                    {
                        pixels[(height - y - 1) * width + x] = new Color32(208, 167, 150, 255);
                    }
                }
            }
            _texture.SetPixels32(pixels);
            _texture.Apply(false);
            _sprite = Sprite.Create(_texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _fingers.sprite = _sprite;
        }

        protected override void OnDeactivated()
        {
            if (_sequence != null)
            {
                StopCoroutine(_sequence);
                _sequence = null;
            }
            _audio.Stop();
            _fingers.enabled = false;
        }

        private void OnDestroy()
        {
            Destroy(_knock);
            Destroy(_sprite);
            Destroy(_texture);
        }
    }
}
