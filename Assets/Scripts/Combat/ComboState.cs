using UnityEngine;

namespace Grimatch
{
    /// <summary>
    /// Tracks the current match streak independently from board presentation and frame timing.
    /// </summary>
    public sealed class ComboState
    {
        private float inactivityTime;

        public float Meter { get; private set; }
        public int MatchCount { get; private set; }
        public int HighestMatchCount { get; private set; }

        public void Reset()
        {
            Meter = 0f;
            MatchCount = 0;
            HighestMatchCount = 0;
            inactivityTime = 0f;
        }

        public void RegisterMatches(int matchGroupCount, bool isCascade, PhaseTwoSettings settings)
        {
            if (matchGroupCount <= 0 || settings == null)
            {
                return;
            }

            float gainPerGroup = isCascade ? settings.CascadeMatchGain : settings.PlayerMatchGain;
            Meter = Mathf.Min(settings.MaximumComboMeter, Meter + gainPerGroup * matchGroupCount);
            MatchCount += matchGroupCount;
            HighestMatchCount = Mathf.Max(HighestMatchCount, MatchCount);
            inactivityTime = 0f;
        }

        public void RegisterInvalidSwap(PhaseTwoSettings settings)
        {
            if (settings == null)
            {
                return;
            }

            Meter = Mathf.Max(0f, Meter - settings.InvalidSwapPenalty);
            MatchCount = 0;
            inactivityTime = 0f;
        }

        public bool Tick(float deltaTime, bool canDecay, PhaseTwoSettings settings)
        {
            if (!canDecay || settings == null || Meter <= 0f || deltaTime <= 0f)
            {
                return false;
            }

            inactivityTime += deltaTime;
            if (inactivityTime <= settings.InactivityDelay)
            {
                return false;
            }

            float previousMeter = Meter;
            MatchCount = 0;
            Meter = Mathf.Max(0f, Meter - settings.DecayPerSecond * deltaTime);
            if (Meter <= 0f)
            {
                MatchCount = 0;
                inactivityTime = 0f;
            }

            return !Mathf.Approximately(previousMeter, Meter);
        }
    }
}
