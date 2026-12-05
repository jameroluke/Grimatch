using System;
using UnityEngine;

namespace Grimatch
{
    public enum MatchEffectTarget
    {
        Enemy,
        Player,
        Resource
    }

    public readonly struct MatchEffectResult
    {
        public MatchEffectResult(
            TileCategory category,
            MatchEffectTarget target,
            int appliedValue,
            bool critical,
            string message)
        {
            Category = category;
            Target = target;
            AppliedValue = appliedValue;
            Critical = critical;
            Message = message;
        }

        public TileCategory Category { get; }
        public MatchEffectTarget Target { get; }
        public int AppliedValue { get; }
        public bool Critical { get; }
        public string Message { get; }
    }

    public readonly struct EnemyAttackResult
    {
        public EnemyAttackResult(int healthDamage, int absorbedDamage, bool fatalPrevented, string message)
        {
            HealthDamage = healthDamage;
            AbsorbedDamage = absorbedDamage;
            FatalPrevented = fatalPrevented;
            Message = message;
        }

        public int HealthDamage { get; }
        public int AbsorbedDamage { get; }
        public bool FatalPrevented { get; }
        public string Message { get; }
    }

    public sealed class CombatState
    {
        private float healingMultiplier = 1f;
        private float incomingDamageMultiplier = 1f;
        private int encounterStartingArmor;
        private Func<bool> fatalAttackPreventer;

        public CombatState(
            int playerMaxHealth,
            int lanternMaxEnergy,
            int lanternStartingEnergy)
        {
            if (playerMaxHealth <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerMaxHealth), "Player health must be positive.");
            }

            if (lanternMaxEnergy <= 0 || lanternStartingEnergy < 0 || lanternStartingEnergy > lanternMaxEnergy)
            {
                throw new ArgumentOutOfRangeException(nameof(lanternMaxEnergy), "Lantern energy must be within its configured range.");
            }

            PlayerMaxHealth = playerMaxHealth;
            LanternMaxEnergy = lanternMaxEnergy;
            LanternStartingEnergy = lanternStartingEnergy;
            Reset();
        }

        public int PlayerMaxHealth { get; }
        public int PlayerHealth { get; private set; }
        public int PlayerArmor { get; private set; }
        public int Gold { get; private set; }
        public int LanternMaxEnergy { get; }
        public int LanternStartingEnergy { get; }
        public int LanternEnergy { get; private set; }
        public bool PlayerIsDead => PlayerHealth <= 0;

        public void Reset()
        {
            PlayerHealth = PlayerMaxHealth;
            PlayerArmor = 0;
            Gold = 0;
            LanternEnergy = LanternStartingEnergy;
        }

        public MatchEffectResult ApplyMatch(
            TileDefinition definition,
            int matchSize,
            float valueMultiplier,
            bool critical,
            float criticalDamageMultiplier,
            Func<TileCategory, int, EnemyDamageResult> enemyDamageHandler)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            int value = Mathf.Max(0, Mathf.RoundToInt(definition.GetValueForMatch(matchSize) * Mathf.Max(0f, valueMultiplier)));
            if (critical && (definition.Category == TileCategory.Sword || definition.Category == TileCategory.Magic))
            {
                value = Mathf.Max(0, Mathf.RoundToInt(value * Mathf.Max(1f, criticalDamageMultiplier)));
            }

            switch (definition.Category)
            {
                case TileCategory.Sword:
                    return DamageEnemy(
                        definition.Category,
                        value,
                        critical,
                        GetAttackName("Sword strike", "Heavy sword strike", "Powerful sword strike", "Blade storm", matchSize, critical),
                        enemyDamageHandler);
                case TileCategory.Shield:
                    PlayerArmor += value;
                    return new MatchEffectResult(
                        definition.Category,
                        MatchEffectTarget.Player,
                        value,
                        false,
                        $"{GetActionName("Shield", "Reinforced shield", "Temporary armor", "Aegis", matchSize)} grants {value} armor.");
                case TileCategory.Magic:
                    return DamageEnemy(
                        definition.Category,
                        value,
                        critical,
                        GetAttackName("Magic attack", "Empowered magic", "Arcane burst", "Arcane storm", matchSize, critical),
                        enemyDamageHandler);
                case TileCategory.Food:
                    int restoredHealth = Heal(value);
                    return new MatchEffectResult(
                        definition.Category,
                        MatchEffectTarget.Player,
                        restoredHealth,
                        false,
                        $"{GetActionName("Food", "Hearty meal", "Feast", "Grand feast", matchSize)} restores {restoredHealth} health.");
                case TileCategory.Gold:
                    Gold += value;
                    return new MatchEffectResult(
                        definition.Category,
                        MatchEffectTarget.Resource,
                        value,
                        false,
                        $"{GetActionName("Gold", "Gold bonus", "Gold cache", "Treasure windfall", matchSize)} collects {value} gold.");
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        public EnemyAttackResult ResolveEnemyAttack(EnemyTurnResult turn, string enemyName)
        {
            if (!turn.Executed || turn.Attack == null || turn.Damage <= 0 || PlayerIsDead)
            {
                return new EnemyAttackResult(0, 0, false, turn.Message);
            }

            int incomingDamage = Mathf.Max(0, Mathf.RoundToInt(turn.Damage * incomingDamageMultiplier));
            int blockableDamage = Mathf.RoundToInt(incomingDamage * (1f - turn.Attack.ArmorPenetration));
            int absorbedDamage = Mathf.Min(PlayerArmor, Mathf.Max(0, blockableDamage));
            PlayerArmor -= absorbedDamage;
            int healthDamage = Mathf.Max(0, incomingDamage - absorbedDamage);
            int healthBefore = PlayerHealth;
            PlayerHealth = Mathf.Max(0, PlayerHealth - healthDamage);
            bool fatalPrevented = PlayerHealth <= 0 && fatalAttackPreventer != null && fatalAttackPreventer();
            if (fatalPrevented)
            {
                PlayerHealth = 1;
                healthDamage = Mathf.Max(0, healthBefore - PlayerHealth);
            }

            string attackName = turn.Attack.AttackName;
            string saveText = fatalPrevented ? " Last Spark prevents the fatal blow." : string.Empty;
            if (absorbedDamage > 0 && healthDamage > 0)
            {
                return new EnemyAttackResult(
                    healthDamage,
                    absorbedDamage,
                    fatalPrevented,
                    $"{enemyName}'s {attackName}: armor blocks {absorbedDamage}, you take {healthDamage} damage.{saveText}");
            }

            if (absorbedDamage > 0)
            {
                return new EnemyAttackResult(
                    0,
                    absorbedDamage,
                    false,
                    $"{enemyName}'s {attackName}: armor blocks all {absorbedDamage} damage.");
            }

            return new EnemyAttackResult(
                healthDamage,
                0,
                fatalPrevented,
                $"{enemyName}'s {attackName} deals {healthDamage} damage.{saveText}");
        }

        public int RestoreLanternEnergy(int amount)
        {
            int energyBeforeRestore = LanternEnergy;
            LanternEnergy = Mathf.Min(LanternMaxEnergy, LanternEnergy + Mathf.Max(0, amount));
            return LanternEnergy - energyBeforeRestore;
        }

        public int ConsumeLanternEnergy(int amount)
        {
            int energyBefore = LanternEnergy;
            LanternEnergy = Mathf.Max(0, LanternEnergy - Mathf.Max(0, amount));
            return energyBefore - LanternEnergy;
        }

        public int Heal(int amount)
        {
            int modifiedAmount = Mathf.Max(0, Mathf.RoundToInt(amount * healingMultiplier));
            int healthBefore = PlayerHealth;
            PlayerHealth = Mathf.Min(PlayerMaxHealth, PlayerHealth + modifiedAmount);
            return PlayerHealth - healthBefore;
        }

        public int ApplyDirectDamage(int amount)
        {
            int modifiedAmount = Mathf.Max(0, Mathf.RoundToInt(amount * incomingDamageMultiplier));
            int healthBefore = PlayerHealth;
            PlayerHealth = Mathf.Max(0, PlayerHealth - modifiedAmount);
            return healthBefore - PlayerHealth;
        }

        public bool SpendGold(int amount)
        {
            int cost = Mathf.Max(0, amount);
            if (Gold < cost)
            {
                return false;
            }

            Gold -= cost;
            return true;
        }

        public void ConfigureBuild(
            float configuredHealingMultiplier,
            float configuredIncomingDamageMultiplier,
            int startingArmor,
            Func<bool> fatalPreventer)
        {
            healingMultiplier = Mathf.Max(0f, configuredHealingMultiplier);
            incomingDamageMultiplier = Mathf.Max(0f, configuredIncomingDamageMultiplier);
            encounterStartingArmor = Mathf.Max(0, startingArmor);
            fatalAttackPreventer = fatalPreventer;
        }

        public void PrepareForEncounter()
        {
            PlayerArmor = encounterStartingArmor;
        }

        public void AddGold(int amount)
        {
            Gold += Mathf.Max(0, amount);
        }

        private static MatchEffectResult DamageEnemy(
            TileCategory category,
            int damage,
            bool critical,
            string attackName,
            Func<TileCategory, int, EnemyDamageResult> enemyDamageHandler)
        {
            if (enemyDamageHandler == null)
            {
                throw new ArgumentNullException(nameof(enemyDamageHandler));
            }

            EnemyDamageResult damageResult = enemyDamageHandler(category, damage);
            return new MatchEffectResult(
                category,
                MatchEffectTarget.Enemy,
                damageResult.AppliedDamage,
                critical,
                $"{attackName} deals {damageResult.AppliedDamage} damage{damageResult.ModifierText}.");
        }

        private static string GetAttackName(
            string normal,
            string enhanced,
            string powerful,
            string special,
            int matchSize,
            bool critical)
        {
            string name = GetActionName(normal, enhanced, powerful, special, matchSize);
            return critical ? $"Critical {name.ToLowerInvariant()}" : name;
        }

        private static string GetActionName(
            string normal,
            string enhanced,
            string powerful,
            string special,
            int matchSize)
        {
            if (matchSize >= 6)
            {
                return special;
            }

            if (matchSize == 5)
            {
                return powerful;
            }

            return matchSize == 4 ? enhanced : normal;
        }
    }
}
