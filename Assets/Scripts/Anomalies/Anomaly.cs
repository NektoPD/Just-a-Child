using UnityEngine;

namespace Anomalies
{
    public abstract class Anomaly : MonoBehaviour
    {
        [SerializeField] private AnomalyMarkTarget _markTarget;

        public AnomalyMarkTarget MarkTarget => _markTarget;
        public bool IsActive { get; private set; }

        /// <summary>Prepares this anomaly for the current room loop.</summary>
        public bool TryActivate()
        {
            if (IsActive || !isActiveAndEnabled || _markTarget == null)
            {
                return false;
            }

            IsActive = true;
            OnActivated();
            return true;
        }

        /// <summary>Ends the anomaly and restores its normal state.</summary>
        public void Deactivate()
        {
            if (!IsActive)
            {
                return;
            }

            IsActive = false;
            OnDeactivated();
        }

        protected virtual void OnDisable()
        {
            Deactivate();
        }

        protected abstract void OnActivated();

        // Restore changed objects and stop any effects still running.
        protected abstract void OnDeactivated();
    }
}
