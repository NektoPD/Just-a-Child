using Rooms;
using UnityEngine;
using Zenject;

namespace Anomalies
{
    public sealed class ReturningFootprintsAnomaly : Anomaly
    {
        [SerializeField] private SpriteRenderer _rug;
        [SerializeField] private Room _room;

        private readonly SpriteRenderer[] _prints = new SpriteRenderer[4];
        private Character _player;
        private Texture2D _ink;
        private Sprite _footprint;
        private bool _wasOnRug;
        private int _visiblePrints;
        private float _nextPrintTime;

        [Inject]
        private void Construct(Character player) => _player = player;

        protected override void OnActivated()
        {
            if (_footprint == null)
            {
                CreatePrints();
            }
            ClearPrints();
        }

        private void Update()
        {
            if (!IsActive || _player == null)
            {
                return;
            }
            if (_player.CurrentRoom != _room || _player.IsTeleporting)
            {
                _wasOnRug = false;
                return;
            }

            Bounds bounds = _rug.bounds;
            Vector2 offset = _player.transform.position - bounds.center;
            Vector2 relative = new Vector2(offset.x / bounds.extents.x, offset.y / bounds.extents.y);
            bool onRug = Mathf.Abs(relative.x) + Mathf.Abs(relative.y) < (_wasOnRug ? 0.95f : 0.8f);
            if (onRug && !_wasOnRug)
            {
                ClearPrints();
            }
            else if (!onRug && _wasOnRug)
            {
                PlacePrints(bounds, relative.normalized);
            }
            _wasOnRug = onRug;

            if (_visiblePrints < _prints.Length && Time.time >= _nextPrintTime)
            {
                _prints[_visiblePrints++].enabled = true;
                _nextPrintTime += 0.2f;
            }
        }

        private void PlacePrints(Bounds bounds, Vector2 exitDirection)
        {
            Vector2 trail = Vector2.Scale(exitDirection, bounds.extents);
            Vector2 sideways = Vector2.Perpendicular(trail.normalized) * 0.065f;
            for (int i = 0; i < _prints.Length; i++)
            {
                Transform print = _prints[i].transform;
                Vector2 offset = trail * (-0.63f + 0.28f * i) + sideways * (i % 2 == 0 ? 1f : -1f);
                print.position = bounds.center + (Vector3)offset;
                print.rotation = Quaternion.FromToRotation(Vector3.up, trail);
                _prints[i].flipX = i % 2 == 1;
            }
            _nextPrintTime = Time.time + 0.13f;
        }

        private void CreatePrints()
        {
            string[] sole =
            {
                ".###..", "#####.", "#####.", ".####.", "..###.",
                "..###.", "..##..", ".###..", ".###.."
            };
            _ink = new Texture2D(6, sole.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[6 * sole.Length];
            for (int y = 0; y < sole.Length; y++)
            {
                for (int x = 0; x < 6; x++)
                {
                    if (sole[y][x] == '#')
                    {
                        pixels[(sole.Length - 1 - y) * 6 + x] = new Color32(29, 13, 31, 255);
                    }
                }
            }
            _ink.SetPixels32(pixels);
            _ink.Apply(false, true);
            _footprint = Sprite.Create(_ink, new Rect(0, 0, 6, sole.Length), new Vector2(0.5f, 0.5f), 46f);

            Vector3 scale = transform.lossyScale;
            for (int i = 0; i < _prints.Length; i++)
            {
                var print = new GameObject("Anomalous footprint");
                print.layer = gameObject.layer;
                print.transform.SetParent(transform, false);
                print.transform.localScale = new Vector3(1f / Mathf.Abs(scale.x), 1f / Mathf.Abs(scale.y), 1f);
                SpriteRenderer renderer = print.AddComponent<SpriteRenderer>();
                renderer.sprite = _footprint;
                renderer.sharedMaterial = _rug.sharedMaterial;
                renderer.sortingLayerID = _rug.sortingLayerID;
                renderer.sortingOrder = _rug.sortingOrder + 1;
                _prints[i] = renderer;
            }
        }

        private void ClearPrints()
        {
            foreach (SpriteRenderer print in _prints)
            {
                print.enabled = false;
            }
            _visiblePrints = 0;
            _nextPrintTime = float.PositiveInfinity;
            _wasOnRug = false;
        }

        protected override void OnDeactivated() => ClearPrints();

        private void OnDestroy()
        {
            Destroy(_footprint);
            Destroy(_ink);
        }
    }
}
