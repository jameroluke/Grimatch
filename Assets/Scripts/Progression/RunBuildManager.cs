using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Grimatch
{
    public sealed class RunBuildManager : MonoBehaviour
    {
        [SerializeField] private RelicDefinition[] relicCatalog;
        [SerializeField] private RelicDefinition bossRewardRelic;
        [SerializeField] private EquipmentDefinition[] equipmentCatalog;
        [SerializeField] private BuildPresentation presentation;

        private readonly HashSet<string> discoveredRelicIds = new HashSet<string>();
        private readonly HashSet<string> unlockedEquipmentIds = new HashSet<string>();
        private readonly HashSet<string> unlockedBossRewardIds = new HashSet<string>();
        private readonly List<RelicDefinition> currentChoices = new List<RelicDefinition>(3);
        private System.Random random;
        private Action<RelicDefinition> relicChoiceCompleted;
        private int currentRunNewDiscoveries;

        public event Action<string> MessageRaised;

        public RunBuildState ActiveRun { get; private set; }
        public bool RelicChoiceActive => relicChoiceCompleted != null;
        public int CurrentRunNewDiscoveries => currentRunNewDiscoveries;
        public RunModifiers Modifiers => ActiveRun != null ? ActiveRun.Modifiers : new RunModifiers();

        public bool IsConfigured
        {
            get
            {
                if (presentation == null || !presentation.IsConfigured ||
                    relicCatalog == null || relicCatalog.Length != 10 ||
                    bossRewardRelic == null || bossRewardRelic.EffectType != RelicEffectType.HollowCrest ||
                    equipmentCatalog == null || equipmentCatalog.Length < 4)
                {
                    return false;
                }

                HashSet<string> relicIds = new HashSet<string>();
                HashSet<RelicEffectType> effects = new HashSet<RelicEffectType>();
                for (int index = 0; index < relicCatalog.Length; index++)
                {
                    RelicDefinition relic = relicCatalog[index];
                    if (relic == null || string.IsNullOrWhiteSpace(relic.RelicId) ||
                        !relicIds.Add(relic.RelicId) || !effects.Add(relic.EffectType))
                    {
                        return false;
                    }
                }

                HashSet<string> equipmentIds = new HashSet<string>();
                HashSet<EquipmentCategory> defaultCategories = new HashSet<EquipmentCategory>();
                for (int index = 0; index < equipmentCatalog.Length; index++)
                {
                    EquipmentDefinition item = equipmentCatalog[index];
                    if (item == null || string.IsNullOrWhiteSpace(item.EquipmentId) ||
                        !equipmentIds.Add(item.EquipmentId))
                    {
                        return false;
                    }

                    if (item.UnlockedByDefault)
                    {
                        defaultCategories.Add(item.Category);
                    }
                }

                return defaultCategories.Count == 4;
            }
        }

        private void Awake()
        {
            if (presentation != null)
            {
                presentation.SetChoiceHandler(ChooseRelic);
            }

            InitializeSessionUnlocks();
        }

        private void OnDestroy()
        {
            if (presentation != null)
            {
                presentation.RemoveChoiceHandler();
            }
        }

        public void BeginRun(int seed)
        {
            if (!IsConfigured)
            {
                throw new InvalidOperationException("RunBuildManager is not fully configured.");
            }

            random = new System.Random(seed);
            currentRunNewDiscoveries = 0;
            relicChoiceCompleted = null;
            currentChoices.Clear();
            presentation.HideRelicChoices();
            ActiveRun = new RunBuildState(seed ^ 0x51A7);

            foreach (EquipmentCategory category in Enum.GetValues(typeof(EquipmentCategory)))
            {
                EquipmentDefinition selected = FindFirstUnlockedEquipment(category);
                if (selected != null)
                {
                    ActiveRun.Equip(selected);
                }
            }

            if (unlockedBossRewardIds.Contains(bossRewardRelic.RelicId))
            {
                ActiveRun.TryAddRelic(bossRewardRelic);
            }

            RefreshPresentation();
        }

        public void EndRun()
        {
            relicChoiceCompleted = null;
            currentChoices.Clear();
            presentation.HideRelicChoices();
            ActiveRun = null;
            RefreshPresentation();
        }

        public bool RequestRelicChoice(string sourceLabel, Action<RelicDefinition> onCompleted)
        {
            if (ActiveRun == null || relicChoiceCompleted != null)
            {
                return false;
            }

            List<RelicDefinition> eligible = new List<RelicDefinition>();
            for (int index = 0; index < relicCatalog.Length; index++)
            {
                if (ActiveRun.CanAcquire(relicCatalog[index]))
                {
                    eligible.Add(relicCatalog[index]);
                }
            }

            if (eligible.Count < 3)
            {
                return false;
            }

            currentChoices.Clear();
            for (int choiceIndex = 0; choiceIndex < 3; choiceIndex++)
            {
                int selectedIndex = random.Next(eligible.Count);
                currentChoices.Add(eligible[selectedIndex]);
                eligible.RemoveAt(selectedIndex);
            }

            relicChoiceCompleted = onCompleted;
            presentation.ShowRelicChoices(currentChoices.ToArray(), sourceLabel);
            return true;
        }

        public float GetMatchMultiplier(TileCategory category)
        {
            return ActiveRun != null ? ActiveRun.GetMatchMultiplier(category) : 1f;
        }

        public bool TryCreateArcaneSpecial(out SpecialTileType specialType)
        {
            if (ActiveRun != null)
            {
                return ActiveRun.TryCreateArcaneSpecial(out specialType);
            }

            specialType = SpecialTileType.None;
            return false;
        }

        public string ApplyMatchRelicEffects(
            TileCategory category,
            CombatState combat,
            EnemyManager enemyManager)
        {
            if (ActiveRun == null)
            {
                return string.Empty;
            }

            if (category == TileCategory.Sword)
            {
                int requestedHealing = ActiveRun.GetBloodstoneHealing();
                int restored = combat.Heal(requestedHealing);
                return restored > 0 ? $"Bloodstone restores {restored} health." : string.Empty;
            }

            if (category == TileCategory.Shield)
            {
                int delay = ActiveRun.GetFrozenHeartDelay();
                int applied = enemyManager.DelayCurrentIntent(delay, 3);
                return applied > 0 ? $"Frozen Heart delays the enemy by {applied} move." : string.Empty;
            }

            return string.Empty;
        }

        public bool TryConsumeLastSpark()
        {
            if (ActiveRun == null || !ActiveRun.TryConsumeLastSpark())
            {
                return false;
            }

            MessageRaised?.Invoke("Last Spark prevents a fatal attack and leaves 1 health.");
            RefreshPresentation();
            return true;
        }

        public string GetActiveBuildSummary()
        {
            return ActiveRun != null ? ActiveRun.GetBuildSummary() : "No active build";
        }

        public string GrantBossReward()
        {
            if (bossRewardRelic == null)
            {
                return string.Empty;
            }

            bool newlyUnlocked = unlockedBossRewardIds.Add(bossRewardRelic.RelicId);
            if (discoveredRelicIds.Add(bossRewardRelic.RelicId))
            {
                currentRunNewDiscoveries++;
            }
            if (ActiveRun != null)
            {
                ActiveRun.TryAddRelic(bossRewardRelic);
            }

            RefreshPresentation();
            if (newlyUnlocked)
            {
                MessageRaised?.Invoke($"Boss reward unlocked: {bossRewardRelic.DisplayName}. It will equip on future expeditions.");
            }

            return bossRewardRelic.DisplayName;
        }

        public string GetRelicCatalogSummary()
        {
            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < relicCatalog.Length; index++)
            {
                RelicDefinition relic = relicCatalog[index];
                string status = discoveredRelicIds.Contains(relic.RelicId) ? "DISCOVERED" : "UNDISCOVERED";
                builder.AppendLine($"{relic.DisplayName.ToUpperInvariant()}  •  {status}\n{relic.Description}");
                if (index < relicCatalog.Length - 1)
                {
                    builder.AppendLine();
                }
            }

            if (unlockedBossRewardIds.Contains(bossRewardRelic.RelicId))
            {
                builder.AppendLine();
                builder.AppendLine($"{bossRewardRelic.DisplayName.ToUpperInvariant()}  •  BOSS REWARD\n{bossRewardRelic.Description}");
            }

            return builder.ToString();
        }

        public string GetEquipmentCatalogSummary()
        {
            StringBuilder builder = new StringBuilder();
            foreach (EquipmentCategory category in Enum.GetValues(typeof(EquipmentCategory)))
            {
                EquipmentDefinition item = FindFirstUnlockedEquipment(category);
                builder.AppendLine($"{category.ToString().ToUpperInvariant()}: {(item != null ? item.DisplayName : "LOCKED")}");
                if (item != null)
                {
                    builder.AppendLine(item.Description);
                }

                builder.AppendLine();
            }

            return builder.ToString();
        }

        public void UnlockEquipment(string equipmentId)
        {
            if (!string.IsNullOrWhiteSpace(equipmentId))
            {
                unlockedEquipmentIds.Add(equipmentId);
                RefreshPresentation();
            }
        }

        private void ChooseRelic(int index)
        {
            if (ActiveRun == null || relicChoiceCompleted == null || index < 0 || index >= currentChoices.Count)
            {
                return;
            }

            RelicDefinition chosen = currentChoices[index];
            if (!ActiveRun.TryAddRelic(chosen))
            {
                return;
            }

            if (discoveredRelicIds.Add(chosen.RelicId))
            {
                currentRunNewDiscoveries++;
            }
            Action<RelicDefinition> completion = relicChoiceCompleted;
            relicChoiceCompleted = null;
            currentChoices.Clear();
            presentation.HideRelicChoices();
            RefreshPresentation();
            MessageRaised?.Invoke($"Relic acquired: {chosen.DisplayName}.");
            completion?.Invoke(chosen);
        }

        private void InitializeSessionUnlocks()
        {
            if (equipmentCatalog != null)
            {
                for (int index = 0; index < equipmentCatalog.Length; index++)
                {
                    EquipmentDefinition item = equipmentCatalog[index];
                    if (item != null && item.UnlockedByDefault)
                    {
                        unlockedEquipmentIds.Add(item.EquipmentId);
                    }
                }
            }

            RefreshPresentation();
        }

        private EquipmentDefinition FindFirstUnlockedEquipment(EquipmentCategory category)
        {
            for (int index = 0; index < equipmentCatalog.Length; index++)
            {
                EquipmentDefinition item = equipmentCatalog[index];
                if (item.Category == category && unlockedEquipmentIds.Contains(item.EquipmentId))
                {
                    return item;
                }
            }

            return null;
        }

        private void RefreshPresentation()
        {
            if (presentation != null)
            {
                presentation.UpdateBuildSummary(ActiveRun, discoveredRelicIds.Count, unlockedEquipmentIds.Count);
            }
        }
    }
}
