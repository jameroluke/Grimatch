using System;
using System.Collections.Generic;
using UnityEngine;

namespace Grimatch
{
    public sealed class ExpeditionManager : MonoBehaviour
    {
        [SerializeField] private ExpeditionSettings settings;
        [SerializeField] private ExpeditionPresentation presentation;
        [SerializeField] private RunBuildManager buildManager;

        private readonly List<DungeonRoomChoice> routeChoices = new List<DungeonRoomChoice>();
        private System.Random random;
        private float lanternDrainElapsed;
        private float darknessDamageElapsed;
        private float timeGainMultiplier = 1f;
        private bool darknessWarningShown;
        private bool resolutionPaused;
        private bool failurePending;
        private RelicContinuation pendingRelicContinuation;
        private string pendingRoomTitle;
        private string pendingRoomOutcome;

        private enum RelicContinuation
        {
            None,
            Treasure,
            Elite
        }

        public event Action<CombatEncounterPlan> CombatEncounterRequested;
        public event Action<ExpeditionEndReason> ExpeditionFailureRequested;
        public event Action<ExpeditionResult> ExpeditionEnded;
        public event Action<string> MessageRaised;
        public event Action<int> PlayerDamaged;
        public event Action LootCollected;

        public ExpeditionState State { get; private set; }
        public CombatState PlayerState => State != null ? State.PlayerState : null;
        public CombatEncounterPlan CurrentCombatPlan { get; private set; }
        public ExpeditionSettings Settings => settings;
        public RunBuildManager BuildManager => buildManager;

        public bool IsConfigured =>
            settings != null &&
            presentation != null && presentation.IsConfigured &&
            buildManager != null && buildManager.IsConfigured;
        public bool IsActive => State != null && State.Phase != ExpeditionPhase.Ended && State.Phase != ExpeditionPhase.Idle;

        private void Awake()
        {
            if (presentation != null)
            {
                presentation.SetHandlers(SelectRoom, ContinueAfterRoomEvent, Extract);
            }

            if (buildManager != null)
            {
                buildManager.MessageRaised += RelayBuildMessage;
            }
        }

        private void OnDestroy()
        {
            if (presentation != null)
            {
                presentation.RemoveHandlers();
            }

            if (buildManager != null)
            {
                buildManager.MessageRaised -= RelayBuildMessage;
            }
        }

        private void Update()
        {
            if (!IsActive)
            {
                return;
            }

            if (resolutionPaused)
            {
                RefreshHud();
                return;
            }

            bool survivalPaused = settings.PauseSurvivalDuringRouteSelection &&
                                  (State.Phase == ExpeditionPhase.ChoosingRoute ||
                                   State.Phase == ExpeditionPhase.RoomEvent ||
                                   State.Phase == ExpeditionPhase.ChoosingRelic);
            if (survivalPaused)
            {
                RefreshHud();
                return;
            }

            float deltaTime = Time.deltaTime;
            State.TickTime(deltaTime);
            if (State.TimeRemaining <= 0f)
            {
                RequestFailure(ExpeditionEndReason.Timeout);
                return;
            }

            TickLantern(deltaTime);
            if (PlayerState.PlayerIsDead)
            {
                RequestFailure(ExpeditionEndReason.Death);
                return;
            }

            RefreshHud();
        }

        public void StartExpedition(
            int playerMaxHealth,
            int lanternMaximumEnergy,
            int lanternStartingEnergy,
            int seed)
        {
            if (!IsConfigured)
            {
                throw new InvalidOperationException("ExpeditionManager is not fully configured.");
            }

            random = new System.Random(seed);
            lanternDrainElapsed = 0f;
            darknessDamageElapsed = 0f;
            darknessWarningShown = false;
            resolutionPaused = false;
            failurePending = false;
            pendingRelicContinuation = RelicContinuation.None;
            timeGainMultiplier = 1f;
            buildManager.BeginRun(seed ^ 0x2F39);
            RunModifiers modifiers = buildManager.Modifiers;
            int modifiedHealth = Mathf.Max(1, playerMaxHealth + modifiers.MaximumHealthBonus);
            int modifiedLanternMaximum = Mathf.Max(1, lanternMaximumEnergy + modifiers.MaximumLanternBonus);
            int modifiedLanternStarting = Mathf.Clamp(
                lanternStartingEnergy + modifiers.MaximumLanternBonus,
                0,
                modifiedLanternMaximum);
            CombatState playerState = new CombatState(
                modifiedHealth,
                modifiedLanternMaximum,
                modifiedLanternStarting);
            playerState.ConfigureBuild(
                modifiers.HealingMultiplier,
                modifiers.IncomingDamageMultiplier,
                modifiers.StartingArmor,
                buildManager.TryConsumeLastSpark);
            State = new ExpeditionState(settings, playerState);
            CurrentCombatPlan = default;
            GenerateRoute();
            MessageRaised?.Invoke("The expedition begins. Choose the first path.");
            RefreshHud();
        }

        public void CompleteCombatEncounter(int enemyGoldReward)
        {
            if (State == null || State.Phase != ExpeditionPhase.InCombat)
            {
                return;
            }

            int baseGoldReward = Mathf.Max(0, enemyGoldReward);
            float timeBonus = settings.EnemyDefeatTimeBonus;
            if (CurrentCombatPlan.IsElite)
            {
                baseGoldReward += settings.EliteGoldBonus;
                timeBonus = settings.EliteDefeatTimeBonus;
            }

            int goldReward = Mathf.Max(0, Mathf.RoundToInt(baseGoldReward * buildManager.Modifiers.GoldMultiplier));
            PlayerState.AddGold(goldReward);
            State.RecordGoldEarned(goldReward);
            float appliedTime = State.AddTime(timeBonus, timeGainMultiplier);
            State.CompleteRoom(true, CurrentCombatPlan.IsBoss);
            MessageRaised?.Invoke($"Enemy defeated: +{goldReward} gold and +{appliedTime:0} seconds.");

            if (CurrentCombatPlan.IsBoss || State.CurrentFloor >= settings.MaximumFloors)
            {
                string bossReward = buildManager.GrantBossReward();
                State.RecordBossReward(bossReward);
                EndExpedition(ExpeditionEndReason.BossCleared);
                return;
            }

            if (CurrentCombatPlan.IsElite)
            {
                RequestRelicReward("Elite", RelicContinuation.Elite);
                return;
            }

            GenerateRoute();
        }

        public float AwardComboTime(int matchGroupCount)
        {
            if (State == null || State.Phase != ExpeditionPhase.InCombat || matchGroupCount < settings.ComboTimeThreshold)
            {
                return 0f;
            }

            float rawBonus = settings.ComboTimeBonus +
                             Mathf.Max(0, matchGroupCount - settings.ComboTimeThreshold) * settings.BonusPerExtraCombo;
            rawBonus = Mathf.Min(rawBonus, settings.MaximumComboTimeBonus);
            rawBonus *= buildManager.Modifiers.ComboTimeMultiplier;
            float applied = State.AddTime(rawBonus, timeGainMultiplier);
            if (applied > 0f)
            {
                MessageRaised?.Invoke($"Large combo grants +{applied:0} seconds.");
            }

            RefreshHud();
            return applied;
        }

        public void FailPlayerDeath()
        {
            CompleteFailure(ExpeditionEndReason.Death);
        }

        public void CompleteFailure(ExpeditionEndReason reason)
        {
            failurePending = false;
            EndExpedition(reason);
        }

        public void RefreshHud()
        {
            presentation.UpdateHud(State, settings);
        }

        public void SetTimeGainMultiplier(float multiplier)
        {
            timeGainMultiplier = Mathf.Max(0f, multiplier);
        }

        public void SetResolutionPaused(bool paused)
        {
            resolutionPaused = paused;
        }

        public void RecordGoldEarned(int amount)
        {
            if (State != null)
            {
                State.RecordGoldEarned(amount);
            }
        }

        private void SelectRoom(int choiceIndex)
        {
            if (State == null || State.Phase != ExpeditionPhase.ChoosingRoute ||
                choiceIndex < 0 || choiceIndex >= routeChoices.Count)
            {
                return;
            }

            DungeonRoomChoice choice = routeChoices[choiceIndex];
            State.BeginRoom(choice);
            presentation.HideRoute();
            RefreshHud();

            if (choice.RoomType == DungeonRoomType.Combat ||
                choice.RoomType == DungeonRoomType.Elite ||
                choice.RoomType == DungeonRoomType.Boss)
            {
                BeginCombatRoom(choice.RoomType);
                return;
            }

            ResolveNonCombatRoom(choice);
        }

        private void BeginCombatRoom(DungeonRoomType roomType)
        {
            State.Phase = ExpeditionPhase.InCombat;
            int floor = State.CurrentFloor;
            int enemyIndex;
            int difficultyTier = Mathf.Max(0, (floor - 1) / 3);

            if (roomType == DungeonRoomType.Boss)
            {
                enemyIndex = -1;
                difficultyTier += 1;
            }
            else if (roomType == DungeonRoomType.Elite)
            {
                enemyIndex = 1 + random.Next(3);
                difficultyTier += 1;
            }
            else
            {
                enemyIndex = (floor - 1) % 4;
            }

            CurrentCombatPlan = new CombatEncounterPlan(roomType, floor, enemyIndex, difficultyTier);
            CombatEncounterRequested?.Invoke(CurrentCombatPlan);
        }

        private void ResolveNonCombatRoom(DungeonRoomChoice choice)
        {
            State.Phase = ExpeditionPhase.RoomEvent;
            string outcome;
            switch (choice.RoomType)
            {
                case DungeonRoomType.Treasure:
                    int baseGold = random.Next(settings.TreasureGoldMinimum, settings.TreasureGoldMaximum + 1);
                    int gold = Mathf.Max(0, Mathf.RoundToInt(
                        baseGold * buildManager.Modifiers.GoldMultiplier * buildManager.Modifiers.TreasureGoldMultiplier));
                    PlayerState.AddGold(gold);
                    State.RecordGoldEarned(gold);
                    if (gold > 0)
                    {
                        LootCollected?.Invoke();
                    }

                    float time = State.AddTime(
                        settings.TreasureTimeBonus * buildManager.Modifiers.TreasureTimeMultiplier,
                        timeGainMultiplier);
                    outcome = $"You recover {gold} gold and {time:0} seconds from a sealed cache.";
                    break;
                case DungeonRoomType.Rest:
                    int healed = PlayerState.Heal(settings.RestHealing);
                    int restored = PlayerState.RestoreLanternEnergy(settings.RestLanternRestore);
                    outcome = $"The Lantern Keeper restores {healed} health and {restored} lantern energy.";
                    break;
                case DungeonRoomType.Merchant:
                    if (PlayerState.SpendGold(settings.MerchantCost))
                    {
                        int merchantHealing = PlayerState.Heal(settings.MerchantHealing);
                        int merchantLantern = PlayerState.RestoreLanternEnergy(settings.MerchantLanternRestore);
                        outcome = $"Supplies cost {settings.MerchantCost} gold and restore {merchantHealing} health and {merchantLantern} lantern energy.";
                    }
                    else
                    {
                        outcome = $"The merchant asks for {settings.MerchantCost} gold. You cannot afford the supplies.";
                    }

                    break;
                default:
                    outcome = "The chamber is silent.";
                    break;
            }

            State.CompleteRoom(false);
            MessageRaised?.Invoke(outcome);
            if (choice.RoomType == DungeonRoomType.Treasure)
            {
                pendingRoomTitle = choice.Title;
                pendingRoomOutcome = outcome;
                RequestRelicReward("Treasure", RelicContinuation.Treasure);
                return;
            }

            presentation.ShowRoomEvent(choice.Title, outcome);
            RefreshHud();
        }

        private void ContinueAfterRoomEvent()
        {
            if (State == null || State.Phase != ExpeditionPhase.RoomEvent)
            {
                return;
            }

            GenerateRoute();
        }

        private void Extract()
        {
            if (State == null || State.Phase != ExpeditionPhase.ChoosingRoute ||
                State.CurrentFloor < settings.MinimumExtractionFloor)
            {
                return;
            }

            EndExpedition(ExpeditionEndReason.Extracted);
        }

        private void GenerateRoute()
        {
            State.Phase = ExpeditionPhase.ChoosingRoute;
            routeChoices.Clear();
            int nextFloor = State.CurrentFloor + 1;

            if (nextFloor >= settings.MaximumFloors)
            {
                routeChoices.Add(CreateRoomChoice(DungeonRoomType.Boss));
            }
            else
            {
                routeChoices.Add(CreateRoomChoice(DungeonRoomType.Combat));
                DungeonRoomType supportRoom = nextFloor % 2 == 0 ? DungeonRoomType.Treasure : DungeonRoomType.Rest;
                if (settings.RouteChoiceCount >= 2)
                {
                    routeChoices.Add(CreateRoomChoice(supportRoom));
                }

                if (settings.RouteChoiceCount >= 3)
                {
                    DungeonRoomType thirdRoom;
                    if (nextFloor >= 3 && random.NextDouble() < 0.5)
                    {
                        thirdRoom = DungeonRoomType.Elite;
                    }
                    else
                    {
                        thirdRoom = supportRoom == DungeonRoomType.Treasure
                            ? DungeonRoomType.Merchant
                            : DungeonRoomType.Treasure;
                    }

                    routeChoices.Add(CreateRoomChoice(thirdRoom));
                }
            }

            bool canExtract = State.CurrentFloor >= settings.MinimumExtractionFloor;
            presentation.ShowRoute(routeChoices.ToArray(), nextFloor, canExtract, PlayerState);
            RefreshHud();
        }

        private DungeonRoomChoice CreateRoomChoice(DungeonRoomType roomType)
        {
            switch (roomType)
            {
                case DungeonRoomType.Combat:
                    return new DungeonRoomChoice(roomType, "Combat Chamber", "Face a dungeon enemy.", "Gold and bonus time", "Moderate");
                case DungeonRoomType.Elite:
                    return new DungeonRoomChoice(roomType, "Elite Hunt", "Challenge a stronger enemy.", "Extra gold and time", "High");
                case DungeonRoomType.Treasure:
                    return new DungeonRoomChoice(roomType, "Sealed Treasury", "Open an abandoned dungeon cache.", "Gold and a little time", "Low");
                case DungeonRoomType.Rest:
                    return new DungeonRoomChoice(roomType, "Lantern Shrine", "Recover before descending.", "Health and lantern energy", "Safe");
                case DungeonRoomType.Merchant:
                    return new DungeonRoomChoice(roomType, "Lost Merchant", "Trade expedition gold for supplies.", "Healing and lantern energy", "Costs gold");
                case DungeonRoomType.Boss:
                    return new DungeonRoomChoice(roomType, "Boss Gate", "A powerful guardian blocks the final floor.", "Expedition completion", "Severe");
                default:
                    throw new ArgumentOutOfRangeException(nameof(roomType));
            }
        }

        private void RequestRelicReward(string sourceLabel, RelicContinuation continuation)
        {
            pendingRelicContinuation = continuation;
            State.Phase = ExpeditionPhase.ChoosingRelic;
            presentation.HideRoute();
            bool started = buildManager.RequestRelicChoice(sourceLabel, CompleteRelicRewardSelection);
            if (!started)
            {
                CompleteRelicRewardSelection(null);
            }

            RefreshHud();
        }

        private void CompleteRelicRewardSelection(RelicDefinition relic)
        {
            ApplyBuildModifiers();
            RelicContinuation continuation = pendingRelicContinuation;
            pendingRelicContinuation = RelicContinuation.None;
            switch (continuation)
            {
                case RelicContinuation.Treasure:
                    State.Phase = ExpeditionPhase.RoomEvent;
                    presentation.ShowRoomEvent(pendingRoomTitle, pendingRoomOutcome);
                    pendingRoomTitle = string.Empty;
                    pendingRoomOutcome = string.Empty;
                    break;
                case RelicContinuation.Elite:
                    GenerateRoute();
                    break;
                default:
                    GenerateRoute();
                    break;
            }

            RefreshHud();
        }

        private void ApplyBuildModifiers()
        {
            if (PlayerState == null)
            {
                return;
            }

            RunModifiers modifiers = buildManager.Modifiers;
            PlayerState.ConfigureBuild(
                modifiers.HealingMultiplier,
                modifiers.IncomingDamageMultiplier,
                modifiers.StartingArmor,
                buildManager.TryConsumeLastSpark);
        }

        private void RelayBuildMessage(string message)
        {
            MessageRaised?.Invoke(message);
        }

        private void TickLantern(float deltaTime)
        {
            if (PlayerState.LanternEnergy > 0)
            {
                darknessDamageElapsed = 0f;
                darknessWarningShown = false;
                lanternDrainElapsed += deltaTime;
                float effectiveDrainInterval = settings.LanternDrainInterval /
                                               Mathf.Max(0.1f, buildManager.Modifiers.LanternDrainMultiplier);
                while (lanternDrainElapsed >= effectiveDrainInterval)
                {
                    lanternDrainElapsed -= effectiveDrainInterval;
                    PlayerState.ConsumeLanternEnergy(settings.LanternDrainAmount);
                }

                return;
            }

            if (!darknessWarningShown)
            {
                darknessWarningShown = true;
                MessageRaised?.Invoke("The lantern is dark. The dungeon begins draining health.");
            }

            darknessDamageElapsed += deltaTime;
            while (darknessDamageElapsed >= settings.DarknessDamageInterval)
            {
                darknessDamageElapsed -= settings.DarknessDamageInterval;
                int damage = PlayerState.ApplyDirectDamage(settings.DarknessDamage);
                if (damage > 0)
                {
                    PlayerDamaged?.Invoke(damage);
                }

                MessageRaised?.Invoke($"Darkness deals {damage} damage.");
            }
        }

        private void RequestFailure(ExpeditionEndReason reason)
        {
            if (failurePending || State == null || State.Phase == ExpeditionPhase.Ended)
            {
                return;
            }

            if (CurrentCombatPlan.IsBoss && State.Phase == ExpeditionPhase.InCombat && ExpeditionFailureRequested != null)
            {
                failurePending = true;
                resolutionPaused = true;
                ExpeditionFailureRequested.Invoke(reason);
                return;
            }

            CompleteFailure(reason);
        }

        private void EndExpedition(ExpeditionEndReason reason)
        {
            if (State == null || State.Phase == ExpeditionPhase.Ended)
            {
                return;
            }

            resolutionPaused = false;
            State.Phase = ExpeditionPhase.Ended;
            presentation.HideRoute();
            RefreshHud();
            ExpeditionEnded?.Invoke(State.CreateResult(reason));
        }
    }
}
