using System;
using UnityEngine;

namespace Grimatch
{
    public enum EnemyAttackKind
    {
        Physical,
        Magical,
        Special
    }

    public enum EnemyAbilityType
    {
        Damage,
        ApplyCurse,
        CurseBurst
    }

    [Serializable]
    public sealed class EnemyAttackDefinition
    {
        [SerializeField] private string attackName;
        [TextArea] [SerializeField] private string description;
        [SerializeField] private EnemyAttackKind attackKind;
        [SerializeField] private EnemyAbilityType abilityType;
        [Min(0)] [SerializeField] private int baseDamage;
        [Min(1)] [SerializeField] private int cooldownMoves = 1;
        [Range(0f, 1f)] [SerializeField] private float armorPenetration;
        [Min(0)] [SerializeField] private int curseCount;
        [Min(0)] [SerializeField] private int damagePerCurse;
        [SerializeField] private bool interruptible;
        [SerializeField] private TileCategory interruptCategory = TileCategory.Magic;
        [Min(3)] [SerializeField] private int interruptMatchSize = 4;

        public string AttackName => attackName;
        public string Description => description;
        public EnemyAttackKind AttackKind => attackKind;
        public EnemyAbilityType AbilityType => abilityType;
        public int BaseDamage => baseDamage;
        public int CooldownMoves => cooldownMoves;
        public float ArmorPenetration => armorPenetration;
        public int CurseCount => curseCount;
        public int DamagePerCurse => damagePerCurse;
        public bool Interruptible => interruptible;
        public TileCategory InterruptCategory => interruptCategory;
        public int InterruptMatchSize => interruptMatchSize;

        public EnemyAttackDefinition(
            string name,
            string attackDescription,
            EnemyAttackKind kind,
            EnemyAbilityType ability,
            int damage,
            int cooldown,
            float armorPiercing = 0f,
            int curses = 0,
            int damageForEachCurse = 0,
            bool canInterrupt = false,
            TileCategory requiredInterruptCategory = TileCategory.Magic,
            int requiredInterruptSize = 4)
        {
            attackName = name;
            description = attackDescription;
            attackKind = kind;
            abilityType = ability;
            baseDamage = Mathf.Max(0, damage);
            cooldownMoves = Mathf.Max(1, cooldown);
            armorPenetration = Mathf.Clamp01(armorPiercing);
            curseCount = Mathf.Max(0, curses);
            damagePerCurse = Mathf.Max(0, damageForEachCurse);
            interruptible = canInterrupt;
            interruptCategory = requiredInterruptCategory;
            interruptMatchSize = Mathf.Max(3, requiredInterruptSize);
        }
    }

    [CreateAssetMenu(fileName = "EnemyDefinition", menuName = "Grimatch/Enemy Definition")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string enemyId;
        [SerializeField] private string displayName;
        [SerializeField] private string archetype;
        [TextArea] [SerializeField] private string description;
        [TextArea] [SerializeField] private string strategyHint;

        [Header("Presentation")]
        [SerializeField] private Sprite portrait;
        [SerializeField] private Color portraitTint = Color.white;
        [SerializeField] private AnimationClip idleAnimation;
        [SerializeField] private AnimationClip telegraphAnimation;
        [SerializeField] private AnimationClip attackAnimation;
        [SerializeField] private AnimationClip hitAnimation;
        [SerializeField] private AnimationClip interruptAnimation;
        [SerializeField] private AnimationClip deathAnimation;

        [Header("Combat")]
        [Min(1)] [SerializeField] private int maxHealth = 100;
        [Min(0)] [SerializeField] private int goldReward = 10;
        [Min(0f)] [SerializeField] private float physicalDamageTakenMultiplier = 1f;
        [Min(0f)] [SerializeField] private float magicDamageTakenMultiplier = 1f;
        [SerializeField] private EnemyAttackDefinition[] attackPattern;

        [Header("Boss")]
        [SerializeField] private bool isBoss;
        [TextArea] [SerializeField] private string bossIntroduction;
        [TextArea] [SerializeField] private string bossVictoryMessage;
        [TextArea] [SerializeField] private string bossDefeatMessage;
        [SerializeField] private BossPhaseDefinition[] bossPhases;

        [Header("Difficulty Scaling")]
        [Min(0f)] [SerializeField] private float healthGrowthPerTier = 0.15f;
        [Min(0f)] [SerializeField] private float damageGrowthPerTier = 0.1f;
        [Min(1)] [SerializeField] private int cooldownReductionEveryTiers = 3;
        [Min(1)] [SerializeField] private int minimumCooldownMoves = 1;

        public string EnemyId => enemyId;
        public string DisplayName => displayName;
        public string Archetype => archetype;
        public string Description => description;
        public string StrategyHint => strategyHint;
        public Sprite Portrait => portrait;
        public Color PortraitTint => portraitTint;
        public AnimationClip IdleAnimation => idleAnimation;
        public AnimationClip TelegraphAnimation => telegraphAnimation;
        public AnimationClip AttackAnimation => attackAnimation;
        public AnimationClip HitAnimation => hitAnimation;
        public AnimationClip InterruptAnimation => interruptAnimation;
        public AnimationClip DeathAnimation => deathAnimation;
        public int MaxHealth => maxHealth;
        public int GoldReward => goldReward;
        public float PhysicalDamageTakenMultiplier => physicalDamageTakenMultiplier;
        public float MagicDamageTakenMultiplier => magicDamageTakenMultiplier;
        public int AttackCount => attackPattern != null ? attackPattern.Length : 0;
        public float HealthGrowthPerTier => healthGrowthPerTier;
        public float DamageGrowthPerTier => damageGrowthPerTier;
        public int CooldownReductionEveryTiers => cooldownReductionEveryTiers;
        public int MinimumCooldownMoves => minimumCooldownMoves;
        public bool IsBoss => isBoss;
        public string BossIntroduction => bossIntroduction;
        public string BossVictoryMessage => bossVictoryMessage;
        public string BossDefeatMessage => bossDefeatMessage;
        public int BossPhaseCount => bossPhases != null ? bossPhases.Length : 0;

        public BossPhaseDefinition GetBossPhase(int index)
        {
            if (!isBoss || bossPhases == null || bossPhases.Length == 0)
            {
                throw new InvalidOperationException($"{name} has no boss phases.");
            }

            int clampedIndex = Mathf.Clamp(index, 0, bossPhases.Length - 1);
            return bossPhases[clampedIndex];
        }

        public EnemyAttackDefinition GetAttack(int index)
        {
            if (attackPattern == null || attackPattern.Length == 0)
            {
                throw new InvalidOperationException($"{name} requires at least one attack.");
            }

            int wrappedIndex = ((index % attackPattern.Length) + attackPattern.Length) % attackPattern.Length;
            return attackPattern[wrappedIndex];
        }

#if UNITY_EDITOR
        public void ConfigureBossPrototype(
            string id,
            string enemyDisplayName,
            string enemyArchetype,
            string enemyDescription,
            string hint,
            Sprite enemyPortrait,
            Color tint,
            int health,
            int reward,
            string introduction,
            string victoryMessage,
            string defeatMessage,
            BossPhaseDefinition[] phases)
        {
            enemyId = id;
            displayName = enemyDisplayName;
            archetype = enemyArchetype;
            description = enemyDescription;
            strategyHint = hint;
            portrait = enemyPortrait;
            portraitTint = tint;
            maxHealth = Mathf.Max(1, health);
            goldReward = Mathf.Max(0, reward);
            physicalDamageTakenMultiplier = 1f;
            magicDamageTakenMultiplier = 1f;
            attackPattern = phases != null && phases.Length > 0
                ? new[] { phases[0].GetAttack(0) }
                : Array.Empty<EnemyAttackDefinition>();
            isBoss = true;
            bossIntroduction = introduction;
            bossVictoryMessage = victoryMessage;
            bossDefeatMessage = defeatMessage;
            bossPhases = phases;
            healthGrowthPerTier = 0.1f;
            damageGrowthPerTier = 0.08f;
            cooldownReductionEveryTiers = 99;
            minimumCooldownMoves = 1;
        }

        public void ConfigurePrototype(
            string id,
            string enemyDisplayName,
            string enemyArchetype,
            string enemyDescription,
            string hint,
            Sprite enemyPortrait,
            Color tint,
            int health,
            int reward,
            float physicalMultiplier,
            float magicMultiplier,
            EnemyAttackDefinition[] attacks)
        {
            enemyId = id;
            displayName = enemyDisplayName;
            archetype = enemyArchetype;
            description = enemyDescription;
            strategyHint = hint;
            portrait = enemyPortrait;
            portraitTint = tint;
            maxHealth = Mathf.Max(1, health);
            goldReward = Mathf.Max(0, reward);
            physicalDamageTakenMultiplier = Mathf.Max(0f, physicalMultiplier);
            magicDamageTakenMultiplier = Mathf.Max(0f, magicMultiplier);
            attackPattern = attacks;
            isBoss = false;
            bossPhases = null;
        }
#endif

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1, maxHealth);
            goldReward = Mathf.Max(0, goldReward);
            physicalDamageTakenMultiplier = Mathf.Max(0f, physicalDamageTakenMultiplier);
            magicDamageTakenMultiplier = Mathf.Max(0f, magicDamageTakenMultiplier);
            healthGrowthPerTier = Mathf.Max(0f, healthGrowthPerTier);
            damageGrowthPerTier = Mathf.Max(0f, damageGrowthPerTier);
            cooldownReductionEveryTiers = Mathf.Max(1, cooldownReductionEveryTiers);
            minimumCooldownMoves = Mathf.Max(1, minimumCooldownMoves);
        }
    }
}
