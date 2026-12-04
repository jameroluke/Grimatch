using System;
using UnityEngine;

namespace Grimatch
{
    public sealed class CombatState
    {
        public CombatState(int playerMaxHealth, int enemyMaxHealth, int enemyAttackDamage)
        {
            if (playerMaxHealth <= 0 || enemyMaxHealth <= 0 || enemyAttackDamage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerMaxHealth), "Combat values must be positive.");
            }

            PlayerMaxHealth = playerMaxHealth;
            EnemyMaxHealth = enemyMaxHealth;
            EnemyAttackDamage = enemyAttackDamage;
            Reset();
        }

        public int PlayerMaxHealth { get; }
        public int PlayerHealth { get; private set; }
        public int PlayerArmor { get; private set; }
        public int EnemyMaxHealth { get; }
        public int EnemyHealth { get; private set; }
        public int EnemyAttackDamage { get; }
        public int Gold { get; private set; }
        public bool PlayerIsDead => PlayerHealth <= 0;
        public bool EnemyIsDead => EnemyHealth <= 0;
        public bool BattleIsOver => PlayerIsDead || EnemyIsDead;

        public void Reset()
        {
            PlayerHealth = PlayerMaxHealth;
            PlayerArmor = 0;
            EnemyHealth = EnemyMaxHealth;
            Gold = 0;
        }

        public string ApplyMatch(TileDefinition definition, int matchSize)
        {
            int value = definition.GetValueForMatch(matchSize);

            switch (definition.Category)
            {
                case TileCategory.Sword:
                    return DamageEnemy(value, matchSize >= 5 ? "Critical sword strike" : "Sword strike");
                case TileCategory.Shield:
                    PlayerArmor += value;
                    return $"Shield match grants {value} armor.";
                case TileCategory.Magic:
                    return DamageEnemy(value, matchSize >= 5 ? "Arcane burst" : "Magic attack");
                case TileCategory.Food:
                    int healthBeforeHealing = PlayerHealth;
                    PlayerHealth = Mathf.Min(PlayerMaxHealth, PlayerHealth + value);
                    return $"Food restores {PlayerHealth - healthBeforeHealing} health.";
                case TileCategory.Gold:
                    Gold += value;
                    return $"Collected {value} gold.";
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        public string ResolveEnemyAttack()
        {
            if (BattleIsOver)
            {
                return string.Empty;
            }

            int absorbedDamage = Mathf.Min(PlayerArmor, EnemyAttackDamage);
            PlayerArmor -= absorbedDamage;
            int healthDamage = EnemyAttackDamage - absorbedDamage;
            PlayerHealth = Mathf.Max(0, PlayerHealth - healthDamage);

            if (absorbedDamage > 0 && healthDamage > 0)
            {
                return $"Gloomling attacks: armor blocks {absorbedDamage}, you take {healthDamage} damage.";
            }

            if (absorbedDamage > 0)
            {
                return $"Gloomling attacks: armor blocks all {absorbedDamage} damage.";
            }

            return $"Gloomling attacks for {healthDamage} damage.";
        }

        private string DamageEnemy(int damage, string attackName)
        {
            int healthBeforeDamage = EnemyHealth;
            EnemyHealth = Mathf.Max(0, EnemyHealth - damage);
            int appliedDamage = healthBeforeDamage - EnemyHealth;
            return $"{attackName} deals {appliedDamage} damage.";
        }
    }
}
