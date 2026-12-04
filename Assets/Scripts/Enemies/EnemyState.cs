using System;
using UnityEngine;

namespace Grimatch
{
    public readonly struct EnemyDamageResult
    {
        public EnemyDamageResult(int requestedDamage, int appliedDamage, float multiplier, string modifierText)
        {
            RequestedDamage = requestedDamage;
            AppliedDamage = appliedDamage;
            Multiplier = multiplier;
            ModifierText = modifierText;
        }

        public int RequestedDamage { get; }
        public int AppliedDamage { get; }
        public float Multiplier { get; }
        public string ModifierText { get; }
    }

    public readonly struct EnemyIntent
    {
        public EnemyIntent(
            EnemyAttackDefinition attack,
            int movesRemaining,
            int totalMoves,
            int expectedDamage)
        {
            Attack = attack;
            MovesRemaining = movesRemaining;
            TotalMoves = totalMoves;
            ExpectedDamage = expectedDamage;
        }

        public EnemyAttackDefinition Attack { get; }
        public int MovesRemaining { get; }
        public int TotalMoves { get; }
        public int ExpectedDamage { get; }
    }

    public readonly struct EnemyTurnResult
    {
        public EnemyTurnResult(
            bool hasOutcome,
            bool executed,
            bool interrupted,
            EnemyAttackDefinition attack,
            int damage,
            int curseCount,
            string message)
        {
            HasOutcome = hasOutcome;
            Executed = executed;
            Interrupted = interrupted;
            Attack = attack;
            Damage = damage;
            CurseCount = curseCount;
            Message = message;
        }

        public bool HasOutcome { get; }
        public bool Executed { get; }
        public bool Interrupted { get; }
        public EnemyAttackDefinition Attack { get; }
        public int Damage { get; }
        public int CurseCount { get; }
        public string Message { get; }
    }

    /// <summary>
    /// Mutable encounter state for one data-driven enemy. ScriptableObject data is never modified at runtime.
    /// </summary>
    public sealed class EnemyState
    {
        private int attackIndex;
        private int movesRemaining;
        private int currentAttackTotalMoves;
        private bool pendingAttackInterrupted;
        private bool lootClaimed;

        public EnemyState(EnemyDefinition definition, int difficultyTier)
        {
            Definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
            if (definition.AttackCount <= 0)
            {
                throw new ArgumentException("EnemyDefinition requires at least one attack.", nameof(definition));
            }

            DifficultyTier = Mathf.Max(0, difficultyTier);
            MaximumHealth = Mathf.Max(
                1,
                Mathf.RoundToInt(definition.MaxHealth * (1f + definition.HealthGrowthPerTier * DifficultyTier)));
            CurrentHealth = MaximumHealth;
            attackIndex = 0;
            PrimeCurrentAttack();
        }

        public EnemyDefinition Definition { get; }
        public int DifficultyTier { get; }
        public int MaximumHealth { get; }
        public int CurrentHealth { get; private set; }
        public bool IsDead => CurrentHealth <= 0;
        public EnemyAttackDefinition CurrentAttack => Definition.GetAttack(attackIndex);
        public int MovesRemaining => movesRemaining;

        public EnemyDamageResult ApplyDamage(TileCategory source, int rawDamage)
        {
            if (IsDead || rawDamage <= 0)
            {
                return new EnemyDamageResult(rawDamage, 0, 1f, string.Empty);
            }

            float multiplier;
            switch (source)
            {
                case TileCategory.Sword:
                    multiplier = Definition.PhysicalDamageTakenMultiplier;
                    break;
                case TileCategory.Magic:
                    multiplier = Definition.MagicDamageTakenMultiplier;
                    break;
                default:
                    multiplier = 1f;
                    break;
            }

            int adjustedDamage = Mathf.Max(0, Mathf.RoundToInt(rawDamage * multiplier));
            int healthBeforeDamage = CurrentHealth;
            CurrentHealth = Mathf.Max(0, CurrentHealth - adjustedDamage);
            int appliedDamage = healthBeforeDamage - CurrentHealth;

            string modifierText = string.Empty;
            if (multiplier > 1.01f)
            {
                modifierText = " (weakness)";
            }
            else if (multiplier < 0.99f)
            {
                modifierText = " (resisted)";
            }

            return new EnemyDamageResult(rawDamage, appliedDamage, multiplier, modifierText);
        }

        public bool ObserveMatch(TileCategory category, int matchSize)
        {
            EnemyAttackDefinition attack = CurrentAttack;
            if (IsDead || pendingAttackInterrupted || !attack.Interruptible)
            {
                return false;
            }

            if (category != attack.InterruptCategory || matchSize < attack.InterruptMatchSize)
            {
                return false;
            }

            pendingAttackInterrupted = true;
            return true;
        }

        public EnemyIntent GetCurrentIntent(int activeCurseCount)
        {
            EnemyAttackDefinition attack = CurrentAttack;
            int expectedDamage = GetScaledDamage(attack, activeCurseCount);
            return new EnemyIntent(attack, movesRemaining, currentAttackTotalMoves, expectedDamage);
        }

        public EnemyTurnResult AdvanceAfterPlayerMove(int activeCurseCount)
        {
            if (IsDead)
            {
                return default;
            }

            EnemyAttackDefinition attack = CurrentAttack;
            if (pendingAttackInterrupted)
            {
                string interruptMessage = $"{Definition.DisplayName}'s {attack.AttackName} was interrupted!";
                AdvancePattern();
                return new EnemyTurnResult(true, false, true, attack, 0, 0, interruptMessage);
            }

            movesRemaining = Mathf.Max(0, movesRemaining - 1);
            if (movesRemaining > 0)
            {
                return new EnemyTurnResult(
                    false,
                    false,
                    false,
                    attack,
                    0,
                    0,
                    $"{Definition.DisplayName} prepares {attack.AttackName}.");
            }

            int damage = GetScaledDamage(attack, activeCurseCount);
            int curses = attack.AbilityType == EnemyAbilityType.ApplyCurse ? attack.CurseCount : 0;
            string message = BuildExecutionMessage(attack, damage, curses);
            AdvancePattern();
            return new EnemyTurnResult(true, true, false, attack, damage, curses, message);
        }

        public int ClaimGoldReward()
        {
            if (!IsDead || lootClaimed)
            {
                return 0;
            }

            lootClaimed = true;
            return Definition.GoldReward;
        }

        private int GetScaledDamage(EnemyAttackDefinition attack, int activeCurseCount)
        {
            int baseDamage = attack.BaseDamage;
            if (attack.AbilityType == EnemyAbilityType.CurseBurst)
            {
                baseDamage += Mathf.Max(0, activeCurseCount) * attack.DamagePerCurse;
            }

            return Mathf.Max(
                0,
                Mathf.RoundToInt(baseDamage * (1f + Definition.DamageGrowthPerTier * DifficultyTier)));
        }

        private int GetScaledCooldown(EnemyAttackDefinition attack)
        {
            int reduction = DifficultyTier / Definition.CooldownReductionEveryTiers;
            return Mathf.Max(Definition.MinimumCooldownMoves, attack.CooldownMoves - reduction);
        }

        private void AdvancePattern()
        {
            attackIndex = (attackIndex + 1) % Definition.AttackCount;
            pendingAttackInterrupted = false;
            PrimeCurrentAttack();
        }

        private void PrimeCurrentAttack()
        {
            currentAttackTotalMoves = GetScaledCooldown(CurrentAttack);
            movesRemaining = currentAttackTotalMoves;
            pendingAttackInterrupted = false;
        }

        private string BuildExecutionMessage(EnemyAttackDefinition attack, int damage, int curses)
        {
            switch (attack.AbilityType)
            {
                case EnemyAbilityType.ApplyCurse:
                    return $"{Definition.DisplayName} casts {attack.AttackName}, cursing {curses} tiles.";
                case EnemyAbilityType.CurseBurst:
                    return $"{Definition.DisplayName} unleashes {attack.AttackName} for {damage} damage.";
                default:
                    return $"{Definition.DisplayName} uses {attack.AttackName} for {damage} damage.";
            }
        }
    }
}
