namespace Anomalies
{
    public abstract class TriggeredAnomaly : Anomaly
    {
        public bool HasTriggered { get; private set; }

        public bool TryTrigger()
        {
            if (!IsActive || HasTriggered)
            {
                return false;
            }

            HasTriggered = true;
            PlayEffect();
            return true;
        }

        protected sealed override void OnActivated()
        {
            HasTriggered = false;
        }

        protected sealed override void OnDeactivated()
        {
            if (!HasTriggered)
            {
                return;
            }

            HasTriggered = false;
            ResetEffect();
        }

        protected abstract void PlayEffect();
        protected abstract void ResetEffect();
    }
}
