using System.Collections.Generic;
using Rooms;
using UnityEngine;
using Zenject;

namespace Player
{
    public sealed class PlayerOcclusion : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _occludingOpacity = 0.25f;
        [SerializeField, Min(0.01f)] private float _fadeSpeed = 10f;

        private readonly List<SpriteRenderer> _roomSprites = new();
        private readonly Dictionary<SpriteRenderer, float> _originalOpacities = new();
        private readonly SpriteAlphaCache _alphaCache = new();
        private SpriteRenderer _playerRenderer;
        private RoomManager _roomManager;

        [Inject]
        private void Construct(Character player, RoomManager roomManager)
        {
            _playerRenderer = player.GetComponent<SpriteRenderer>();
            _roomManager = roomManager;
        }

        private void Start()
        {
            foreach (Room room in _roomManager.Rooms)
            {
                if (room != null)
                {
                    _roomSprites.AddRange(room.GetComponentsInChildren<SpriteRenderer>(true));
                }
            }
        }

        private void LateUpdate()
        {
            if (_playerRenderer == null || !_playerRenderer.enabled || !_playerRenderer.gameObject.activeInHierarchy)
            {
                RestoreAll();
                return;
            }

            Bounds playerBounds = _playerRenderer.bounds;
            float step = _fadeSpeed * Time.deltaTime;

            foreach (SpriteRenderer sprite in _roomSprites)
            {
                if (sprite == null || sprite == _playerRenderer)
                {
                    continue;
                }

                Color color = sprite.color;
                bool tracked = _originalOpacities.TryGetValue(sprite, out float original);
                bool overlaps = (tracked ? original : color.a) >= 0.5f &&
                    sprite.enabled && sprite.gameObject.activeInHierarchy &&
                    CanCoverPlayer(sprite, playerBounds) && CoversVisiblePixels(sprite);
                if (!tracked)
                {
                    if (!overlaps)
                    {
                        continue;
                    }

                    original = color.a;
                    _originalOpacities.Add(sprite, original);
                }

                float target = overlaps ? original * _occludingOpacity : original;
                float opacity = Mathf.MoveTowards(color.a, target, step);
                if (color.a != opacity)
                {
                    color.a = opacity;
                    sprite.color = color;
                }

                if (!overlaps && opacity == original)
                {
                    _originalOpacities.Remove(sprite);
                }
            }
        }

        private bool CanCoverPlayer(SpriteRenderer sprite, Bounds playerBounds)
        {
            if (sprite.transform.position.y >= _playerRenderer.transform.position.y)
            {
                return false;
            }

            Bounds bounds = sprite.bounds;
            if (bounds.min.x >= playerBounds.max.x || bounds.max.x <= playerBounds.min.x ||
                bounds.min.y >= playerBounds.max.y || bounds.max.y <= playerBounds.min.y)
            {
                return false;
            }

            int layer = SortingLayer.GetLayerValueFromID(sprite.sortingLayerID);
            int playerLayer = SortingLayer.GetLayerValueFromID(_playerRenderer.sortingLayerID);
            if (layer != playerLayer)
            {
                return layer > playerLayer;
            }

            if (sprite.sortingOrder != _playerRenderer.sortingOrder)
            {
                return sprite.sortingOrder > _playerRenderer.sortingOrder;
            }

            // The 2D renderer sorts equal-order sprites along the world Y axis.
            float spriteY = sprite.spriteSortPoint == SpriteSortPoint.Pivot ? sprite.transform.position.y : bounds.center.y;
            float playerY = _playerRenderer.spriteSortPoint == SpriteSortPoint.Pivot
                ? _playerRenderer.transform.position.y : playerBounds.center.y;
            return spriteY < playerY;
        }

        private bool CoversVisiblePixels(SpriteRenderer occluder)
        {
            SpriteAlphaCache.Mask playerMask = _alphaCache.GetMask(_playerRenderer.sprite);
            SpriteAlphaCache.Mask occluderMask = _alphaCache.GetMask(occluder.sprite);
            if (playerMask == null || occluderMask == null)
            {
                return false;
            }

            Vector2[] points = playerMask.GetOpaquePoints();
            // Contact with just a few pixels at the edge should leave the object opaque.
            int required = Mathf.Max(1, Mathf.CeilToInt(points.Length * 0.12f));
            int covered = 0;
            Matrix4x4 playerToOccluder = occluder.transform.worldToLocalMatrix *
                _playerRenderer.transform.localToWorldMatrix;
            Vector2 playerFlip = new Vector2(_playerRenderer.flipX ? -1f : 1f, _playerRenderer.flipY ? -1f : 1f);
            Vector2 occluderFlip = new Vector2(occluder.flipX ? -1f : 1f, occluder.flipY ? -1f : 1f);
            foreach (Vector2 point in points)
            {
                Vector2 local = playerToOccluder.MultiplyPoint3x4(Vector2.Scale(point, playerFlip));
                if (occluderMask.IsOpaque(Vector2.Scale(local, occluderFlip)) && ++covered >= required)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnDisable()
        {
            RestoreAll();
        }

        private void RestoreAll()
        {
            foreach (KeyValuePair<SpriteRenderer, float> entry in _originalOpacities)
            {
                if (entry.Key != null)
                {
                    Color color = entry.Key.color;
                    color.a = entry.Value;
                    entry.Key.color = color;
                }
            }

            _originalOpacities.Clear();
        }
    }
}
