using UnityEngine;

namespace Anomalies
{
    [DisallowMultipleComponent]
    public sealed class AnomalyMarkTarget : MonoBehaviour
    {
        [SerializeField] private string _displayName;

        [SerializeField] private Vector2 _interactionOffset;

        public Vector2 InteractionPosition => transform.position + transform.TransformDirection(_interactionOffset);
        public string DisplayName => string.IsNullOrWhiteSpace(_displayName) ? gameObject.name : _displayName;
    }
}
