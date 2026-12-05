using System;
using System.Collections.Generic;
using UnityEngine;

namespace Grimatch
{
    /// <summary>
    /// Owns the active enemy state, roster selection, and presentation boundary.
    /// </summary>
    public sealed class EnemyManager : MonoBehaviour
    {
        private static readonly string[] RequiredExpeditionOrder =
        {
            "gloomling",
            "boneguard",
            "cave-stalker",
            "hex-witch",
            "rotting-brute"
        };

        [SerializeField] private EnemyDefinition[] enemyRoster;
        [SerializeField] private EnemyDefinition bossDefinition;
        [SerializeField] private EnemyPresentation presentation;
        [SerializeField] private BossPresentation bossPresentation;

        public event Action<int> EnemySelectionRequested;

        public EnemyState CurrentEnemy { get; private set; }
        public int CurrentIndex { get; private set; }
        private int activeCurseCount;
        private bool deathPresented;
        public int RosterCount => enemyRoster != null ? enemyRoster.Length : 0;
        public bool IsDead => CurrentEnemy == null || CurrentEnemy.IsDead;
        public EnemyDefinition CurrentDefinition => CurrentEnemy != null ? CurrentEnemy.Definition : null;
        public bool IsBossEncounter => CurrentEnemy != null && CurrentEnemy.IsBoss;
        public BossPresentation BossPresentation => bossPresentation;

        public bool IsConfigured
        {
            get
            {
                if (presentation == null || !presentation.IsConfigured ||
                    bossPresentation == null || !bossPresentation.IsConfigured ||
                    bossDefinition == null || !bossDefinition.IsBoss || bossDefinition.BossPhaseCount != 3 ||
                    enemyRoster == null || enemyRoster.Length < 5)
                {
                    return false;
                }

                HashSet<string> ids = new HashSet<string>();
                for (int index = 0; index < enemyRoster.Length; index++)
                {
                    EnemyDefinition definition = enemyRoster[index];
                    if (definition == null || definition.AttackCount <= 0 || string.IsNullOrWhiteSpace(definition.EnemyId))
                    {
                        return false;
                    }

                    if (!ids.Add(definition.EnemyId))
                    {
                        return false;
                    }

                    if (index < RequiredExpeditionOrder.Length &&
                        !string.Equals(definition.EnemyId, RequiredExpeditionOrder[index], StringComparison.Ordinal))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        private void Awake()
        {
            if (presentation != null)
            {
                presentation.SetNavigationHandlers(SelectPrevious, SelectNext);
            }
        }

        private void OnDestroy()
        {
            if (presentation != null)
            {
                presentation.RemoveNavigationHandlers();
            }
        }

        public void BeginEncounter(
            int rosterIndex,
            int difficultyTier,
            int activeCurseCount,
            bool bossEncounter = false)
        {
            if (!IsConfigured)
            {
                throw new InvalidOperationException("EnemyManager is not fully configured.");
            }

            CurrentIndex = bossEncounter ? -1 : WrapIndex(rosterIndex);
            this.activeCurseCount = Mathf.Max(0, activeCurseCount);
            deathPresented = false;
            EnemyDefinition definition = bossEncounter ? bossDefinition : enemyRoster[CurrentIndex];
            CurrentEnemy = new EnemyState(definition, difficultyTier);
            presentation.Bind(CurrentEnemy, Mathf.Max(0, CurrentIndex), RosterCount, this.activeCurseCount);
            if (bossEncounter)
            {
                bossPresentation.Bind(CurrentEnemy);
            }
            else
            {
                bossPresentation.ResetPresentation();
            }
        }

        public EnemyDamageResult ApplyPlayerDamage(TileCategory category, int rawDamage)
        {
            if (CurrentEnemy == null)
            {
                return new EnemyDamageResult(rawDamage, 0, 1f, string.Empty);
            }

            EnemyDamageResult result = CurrentEnemy.ApplyDamage(category, rawDamage);
            if (result.AppliedDamage > 0)
            {
                presentation.PlayHit();
            }

            presentation.RefreshState(CurrentEnemy, activeCurseCount);
            if (IsBossEncounter)
            {
                bossPresentation.Refresh(CurrentEnemy);
            }

            if (CurrentEnemy.IsDead && !deathPresented)
            {
                deathPresented = true;
                presentation.PlayDeath();
            }

            return result;
        }

        public bool HasPendingBossTransition =>
            CurrentEnemy != null && CurrentEnemy.IsBoss && CurrentEnemy.HasPendingPhaseTransition;

        public BossPhaseDefinition PendingBossPhase =>
            HasPendingBossTransition ? CurrentEnemy.PendingPhase : null;

        public bool CommitBossPhaseTransition()
        {
            if (CurrentEnemy == null || !CurrentEnemy.CommitPhaseTransition())
            {
                return false;
            }

            presentation.RefreshState(CurrentEnemy, activeCurseCount);
            bossPresentation.Refresh(CurrentEnemy);
            return true;
        }

        public bool ObserveMatch(TileCategory category, int matchSize)
        {
            return CurrentEnemy != null && CurrentEnemy.ObserveMatch(category, matchSize);
        }

        public int DelayCurrentIntent(int requestedMoves, int maximumAddedMoves)
        {
            if (CurrentEnemy == null || CurrentEnemy.IsDead)
            {
                return 0;
            }

            int applied = CurrentEnemy.DelayCurrentIntent(requestedMoves, maximumAddedMoves);
            if (applied > 0)
            {
                presentation.RefreshState(CurrentEnemy, activeCurseCount);
            }

            return applied;
        }

        public EnemyTurnResult AdvanceAfterPlayerMove(int activeCurseCount)
        {
            if (CurrentEnemy == null || CurrentEnemy.IsDead)
            {
                return default;
            }

            this.activeCurseCount = Mathf.Max(0, activeCurseCount);
            EnemyTurnResult result = CurrentEnemy.AdvanceAfterPlayerMove(this.activeCurseCount);
            if (result.Interrupted)
            {
                presentation.PlayInterrupt();
            }
            else if (result.Executed)
            {
                presentation.PlayAttack();
                if (IsBossEncounter &&
                    (result.Attack.AttackKind == EnemyAttackKind.Special ||
                     result.Attack.AbilityType != EnemyAbilityType.Damage))
                {
                    bossPresentation.ShowSpecialAttack(result);
                }
            }

            presentation.RefreshState(CurrentEnemy, activeCurseCount);
            if (IsBossEncounter)
            {
                bossPresentation.Refresh(CurrentEnemy);
            }
            return result;
        }

        public void RefreshPresentation(int activeCurseCount)
        {
            this.activeCurseCount = Mathf.Max(0, activeCurseCount);
            if (CurrentEnemy != null)
            {
                presentation.RefreshState(CurrentEnemy, this.activeCurseCount);
                if (IsBossEncounter)
                {
                    bossPresentation.Refresh(CurrentEnemy);
                }
            }
        }

        public int ClaimGoldReward()
        {
            return CurrentEnemy != null ? CurrentEnemy.ClaimGoldReward() : 0;
        }

        public void ResetEncounterPresentation()
        {
            presentation.SetBossMode(false);
            bossPresentation.ResetPresentation();
        }

        public void SetSelectionInteractable(bool interactable)
        {
            if (presentation != null)
            {
                presentation.SetSelectionInteractable(interactable);
            }
        }

        private void SelectPrevious()
        {
            EnemySelectionRequested?.Invoke(WrapIndex(CurrentIndex - 1));
        }

        private void SelectNext()
        {
            EnemySelectionRequested?.Invoke(WrapIndex(CurrentIndex + 1));
        }

        private int WrapIndex(int index)
        {
            if (RosterCount <= 0)
            {
                return 0;
            }

            return ((index % RosterCount) + RosterCount) % RosterCount;
        }
    }
}
