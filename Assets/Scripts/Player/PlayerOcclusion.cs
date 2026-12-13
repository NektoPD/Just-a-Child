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
        [SerializeField] private SpriteRenderer[] _wallSprites = System.Array.Empty<SpriteRenderer>();
        [SerializeField] private SpriteRenderer[] _opaqueDoorSprites = System.Array.Empty<SpriteRenderer>();

        [Header("Room depth sorting")]
        [SerializeField] private Room _initialRoom;
        [SerializeField] private Room[] _depthSortedRooms = System.Array.Empty<Room>();
        [SerializeField] private SpriteRenderer[] _floorBasedSprites = System.Array.Empty<SpriteRenderer>();
        [SerializeField] private DepthAnchor[] _depthAnchors = System.Array.Empty<DepthAnchor>();

        [System.Serializable]
        private struct DepthAnchor
        {
            public Transform VisualRoot;
            public BoxCollider2D Footprint;
        }

        private struct DepthSprite
        {
            public Room Room;
            public int OriginalOrder;
            public BoxCollider2D Footprint;
            public bool UseSpriteBase;
        }

        private readonly List<SpriteRenderer> _roomSprites = new();
        private readonly Dictionary<SpriteRenderer, DepthSprite> _depthSprites = new();
        private readonly Dictionary<Room, int> _playerOrdersByRoom = new();
        private readonly HashSet<SpriteRenderer> _walls = new();
        private readonly HashSet<SpriteRenderer> _opaqueDoors = new();
        private readonly Dictionary<SpriteRenderer, float> _originalOpacities = new();
        private readonly SpriteAlphaCache _alphaCache = new();
        private Character _player;
        private int _playerOriginalOrder;
        private Room _activeDepthRoom;
        private MovementController _movement;
        private SpriteRenderer _playerRenderer;
        private RoomManager _roomManager;

        [Inject]
        private void Construct(Character player, RoomManager roomManager)
        {
            _player = player;
            _playerRenderer = player.GetComponent<SpriteRenderer>();
            _movement = player.GetComponent<MovementController>();
            _roomManager = roomManager;
        }

        private void Start()
        {
            _walls.UnionWith(_wallSprites);
            _opaqueDoors.UnionWith(_opaqueDoorSprites);

            foreach (Room room in _roomManager.Rooms)
            {
                if (room != null)
                {
                    _roomSprites.AddRange(room.GetComponentsInChildren<SpriteRenderer>(true));
                }
            }

            CacheDepthSprites();
        }

        private void CacheDepthSprites()
        {
            if (_playerRenderer == null)
            {
                return;
            }

            _playerOriginalOrder = _playerRenderer.sortingOrder;
            var floorBased = new HashSet<SpriteRenderer>(_floorBasedSprites);
            foreach (Room room in _depthSortedRooms)
            {
                if (room != null && !_playerOrdersByRoom.ContainsKey(room))
                {
                    CacheRoomDepth(room, floorBased);
                }
            }
        }

        private void CacheRoomDepth(Room room, HashSet<SpriteRenderer> floorBased)
        {
            int playerOrder = _playerOriginalOrder;
            foreach (SpriteRenderer sprite in room.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sprite.sortingLayerID != _playerRenderer.sortingLayerID)
                {
                    continue;
                }

                BoxCollider2D footprint = sprite.GetComponentInParent<BoxCollider2D>();
                foreach (DepthAnchor anchor in _depthAnchors)
                {
                    if (anchor.VisualRoot != null &&
                        (sprite.transform == anchor.VisualRoot || sprite.transform.IsChildOf(anchor.VisualRoot)))
                    {
                        footprint = anchor.Footprint;
                        break;
                    }
                }

                _depthSprites[sprite] = new DepthSprite
                {
                    Room = room,
                    OriginalOrder = sprite.sortingOrder,
                    Footprint = footprint,
                    UseSpriteBase = floorBased.Contains(sprite)
                };
                playerOrder = Mathf.Max(playerOrder, sprite.sortingOrder + 1);
            }

            _playerOrdersByRoom.Add(room, playerOrder);
        }

        private void LateUpdate()
        {
            if (_playerRenderer == null || !_playerRenderer.enabled || !_playerRenderer.gameObject.activeInHierarchy)
            {
                RestoreDepthOrders();
                RestoreAll();
                return;
            }

            Room room = _player != null && _player.CurrentRoom != null ? _player.CurrentRoom : _initialRoom;
            int playerOrder = _playerOriginalOrder;
            bool isWakeUp = _player != null && !_player.IsTeleporting && _movement != null && !_movement.enabled;
            bool useDepth = !isWakeUp && room != null && _playerOrdersByRoom.TryGetValue(room, out playerOrder);
            Room nextDepthRoom = useDepth ? room : null;
            if (_activeDepthRoom != nextDepthRoom)
            {
                RestoreDepthOrders();
                _activeDepthRoom = nextDepthRoom;
            }

            if (useDepth)
            {
                _playerRenderer.sortingOrder = playerOrder;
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
                bool isWall = _walls.Contains(sprite);
                bool hasRoomDepth = _depthSprites.TryGetValue(sprite, out DepthSprite depth);
                bool depthSorted = useDepth && hasRoomDepth && depth.Room == _activeDepthRoom;
                bool overlaps = !_opaqueDoors.Contains(sprite) && (tracked ? original : color.a) >= 0.5f &&
                    sprite.enabled && sprite.gameObject.activeInHierarchy &&
                    (depthSorted ? IsRoomForeground(depth, isWall) : CanCoverPlayer(sprite, playerBounds, isWall)) &&
                    BoundsOverlap(sprite.bounds, playerBounds) &&
                    CoversVisiblePixels(sprite, isWall || (depthSorted && depth.UseSpriteBase));
                if (depthSorted)
                {
                    int order = overlaps ? playerOrder + 1 + depth.OriginalOrder : depth.OriginalOrder;
                    if (sprite.sortingOrder != order)
                    {
                        sprite.sortingOrder = order;
                    }
                }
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

        private static bool BoundsOverlap(Bounds sprite, Bounds player)
        {
            return sprite.min.x < player.max.x && sprite.max.x > player.min.x &&
                   sprite.min.y < player.max.y && sprite.max.y > player.min.y;
        }

        private bool IsRoomForeground(DepthSprite depth, bool isWall)
        {
            if (depth.UseSpriteBase)
            {
                return true;
            }

            if (depth.OriginalOrder < _playerOriginalOrder)
            {
                return false;
            }

            if (isWall)
            {
                return true;
            }

            return depth.Footprint != null && !depth.Footprint.isTrigger &&
                   _playerRenderer.transform.position.y > depth.Footprint.bounds.center.y;
        }

        private bool CanCoverPlayer(SpriteRenderer sprite, Bounds playerBounds, bool isWall)
        {
            if (!isWall && sprite.transform.position.y >= _playerRenderer.transform.position.y)
            {
                return false;
            }

            Bounds bounds = sprite.bounds;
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

        private bool CoversVisiblePixels(SpriteRenderer occluder, bool useSpriteBase)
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
            float playerY = _playerRenderer.transform.position.y;
            Matrix4x4 occluderToWorld = occluder.transform.localToWorldMatrix;
            foreach (Vector2 point in points)
            {
                Vector2 local = playerToOccluder.MultiplyPoint3x4(Vector2.Scale(point, playerFlip));
                Vector2 sample = Vector2.Scale(local, occluderFlip);
                if (!occluderMask.IsOpaque(sample))
                {
                    continue;
                }

                // A sprite without a footprint uses its base at the overlap column.
                if (useSpriteBase &&
                    (!occluderMask.TryGetBottomEdge(sample.x, occluder.flipY, out float bottom) ||
                     occluderToWorld.MultiplyPoint3x4(new Vector3(local.x, bottom, 0f)).y >= playerY))
                {
                    continue;
                }

                if (++covered >= required)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnDisable()
        {
            RestoreDepthOrders();
            RestoreAll();
        }

        private void RestoreDepthOrders()
        {
            Room previousRoom = _activeDepthRoom;
            if (previousRoom == null)
            {
                return;
            }

            _activeDepthRoom = null;
            if (_playerRenderer != null)
            {
                _playerRenderer.sortingOrder = _playerOriginalOrder;
            }

            foreach (KeyValuePair<SpriteRenderer, DepthSprite> entry in _depthSprites)
            {
                if (entry.Key != null && entry.Value.Room == previousRoom)
                {
                    entry.Key.sortingOrder = entry.Value.OriginalOrder;
                }
            }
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
