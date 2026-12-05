using System;
using UnityEngine;

namespace Grimatch
{
    public enum BossPhaseId
    {
        Armored,
        Exposed,
        Desperation
    }

    [Serializable]
    public sealed class BossPhaseDefinition
    {
        [SerializeField] private BossPhaseId phaseId;
        [SerializeField] private string displayName;
        [TextArea] [SerializeField] private string transitionMessage;
        [TextArea] [SerializeField] private string strategyHint;
        [Range(0f, 1f)] [SerializeField] private float startHealthFraction = 1f;
        [Min(0f)] [SerializeField] private float physicalDamageTakenMultiplier = 1f;
        [Min(0f)] [SerializeField] private float magicDamageTakenMultiplier = 1f;
        [SerializeField] private Color accentColor = Color.white;
        [SerializeField] private EnemyAttackDefinition[] attackPattern;

        public BossPhaseId PhaseId => phaseId;
        public string DisplayName => displayName;
        public string TransitionMessage => transitionMessage;
        public string StrategyHint => strategyHint;
        public float StartHealthFraction => startHealthFraction;
        public float PhysicalDamageTakenMultiplier => physicalDamageTakenMultiplier;
        public float MagicDamageTakenMultiplier => magicDamageTakenMultiplier;
        public Color AccentColor => accentColor;
        public int AttackCount => attackPattern != null ? attackPattern.Length : 0;

        public BossPhaseDefinition(
            BossPhaseId id,
            string name,
            string transition,
            string hint,
            float threshold,
            float physicalMultiplier,
            float magicMultiplier,
            Color color,
            EnemyAttackDefinition[] attacks)
        {
            phaseId = id;
            displayName = name;
            transitionMessage = transition;
            strategyHint = hint;
            startHealthFraction = Mathf.Clamp01(threshold);
            physicalDamageTakenMultiplier = Mathf.Max(0f, physicalMultiplier);
            magicDamageTakenMultiplier = Mathf.Max(0f, magicMultiplier);
            accentColor = color;
            attackPattern = attacks;
        }

        public EnemyAttackDefinition GetAttack(int index)
        {
            if (attackPattern == null || attackPattern.Length == 0)
            {
                throw new InvalidOperationException($"Boss phase {displayName} requires at least one attack.");
            }

            int wrappedIndex = ((index % attackPattern.Length) + attackPattern.Length) % attackPattern.Length;
            return attackPattern[wrappedIndex];
        }
    }
}
