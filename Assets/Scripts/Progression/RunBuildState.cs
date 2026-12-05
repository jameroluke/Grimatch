using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Grimatch
{
    public sealed class RunModifiers
    {
        public int MaximumHealthBonus { get; internal set; }
        public int StartingArmor { get; internal set; }
        public int MaximumLanternBonus { get; internal set; }
        public float SwordDamageMultiplier { get; internal set; } = 1f;
        public float MagicDamageMultiplier { get; internal set; } = 1f;
        public float HealingMultiplier { get; internal set; } = 1f;
        public float GoldMultiplier { get; internal set; } = 1f;
        public float TreasureGoldMultiplier { get; internal set; } = 1f;
        public float TreasureTimeMultiplier { get; internal set; } = 1f;
        public float IncomingDamageMultiplier { get; internal set; } = 1f;
        public float LanternDrainMultiplier { get; internal set; } = 1f;
        public float ComboTimeMultiplier { get; internal set; } = 1f;
    }

    /// <summary>
    /// Mutable equipment and relic state for a single expedition.
    /// </summary>
    public sealed class RunBuildState
    {
        private readonly Dictionary<string, int> relicStacks = new Dictionary<string, int>();
        private readonly Dictionary<string, RelicDefinition> relicDefinitions = new Dictionary<string, RelicDefinition>();
        private readonly Dictionary<EquipmentCategory, EquipmentDefinition> equipment = new Dictionary<EquipmentCategory, EquipmentDefinition>();
        private readonly System.Random random;
        private bool lastSparkConsumed;

        public RunBuildState(int seed)
        {
            random = new System.Random(seed);
            Modifiers = new RunModifiers();
        }

        public RunModifiers Modifiers { get; private set; }
        public int RelicCount => relicStacks.Count;
        public bool LastSparkConsumed => lastSparkConsumed;

        public IEnumerable<RelicDefinition> ActiveRelics => relicDefinitions.Values;
        public IEnumerable<EquipmentDefinition> EquippedItems => equipment.Values;

        public void Equip(EquipmentDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            equipment[definition.Category] = definition;
            RecomputeModifiers();
        }

        public bool CanAcquire(RelicDefinition relic)
        {
            if (relic == null)
            {
                return false;
            }

            int currentStacks = GetRelicStacks(relic);
            return currentStacks < relic.MaximumStacks;
        }

        public bool TryAddRelic(RelicDefinition relic)
        {
            if (!CanAcquire(relic))
            {
                return false;
            }

            int currentStacks = GetRelicStacks(relic);
            relicStacks[relic.RelicId] = currentStacks + 1;
            relicDefinitions[relic.RelicId] = relic;
            RecomputeModifiers();
            return true;
        }

        public int GetRelicStacks(RelicDefinition relic)
        {
            if (relic == null || string.IsNullOrWhiteSpace(relic.RelicId))
            {
                return 0;
            }

            return relicStacks.TryGetValue(relic.RelicId, out int stacks) ? stacks : 0;
        }

        public int GetRelicStacks(RelicEffectType effectType)
        {
            int stacks = 0;
            foreach (KeyValuePair<string, RelicDefinition> pair in relicDefinitions)
            {
                if (pair.Value.EffectType == effectType)
                {
                    stacks += relicStacks[pair.Key];
                }
            }

            return stacks;
        }

        public RelicDefinition GetRelic(RelicEffectType effectType)
        {
            foreach (RelicDefinition relic in relicDefinitions.Values)
            {
                if (relic.EffectType == effectType)
                {
                    return relic;
                }
            }

            return null;
        }

        public float GetMatchMultiplier(TileCategory category)
        {
            switch (category)
            {
                case TileCategory.Sword:
                    return Modifiers.SwordDamageMultiplier;
                case TileCategory.Magic:
                    return Modifiers.MagicDamageMultiplier;
                case TileCategory.Food:
                    return 1f;
                case TileCategory.Gold:
                    return Modifiers.GoldMultiplier;
                default:
                    return 1f;
            }
        }

        public int GetBloodstoneHealing()
        {
            RelicDefinition relic = GetRelic(RelicEffectType.Bloodstone);
            return relic == null ? 0 : Mathf.RoundToInt(relic.EffectValue * GetRelicStacks(relic));
        }

        public int GetFrozenHeartDelay()
        {
            RelicDefinition relic = GetRelic(RelicEffectType.FrozenHeart);
            return relic == null ? 0 : Mathf.RoundToInt(relic.EffectValue * GetRelicStacks(relic));
        }

        public bool TryCreateArcaneSpecial(out SpecialTileType specialType)
        {
            RelicDefinition relic = GetRelic(RelicEffectType.ArcaneEye);
            if (relic == null)
            {
                specialType = SpecialTileType.None;
                return false;
            }

            int stacks = GetRelicStacks(relic);
            double missChance = Math.Pow(1d - Mathf.Clamp01(relic.EffectValue), stacks);
            if (random.NextDouble() >= 1d - missChance)
            {
                specialType = SpecialTileType.None;
                return false;
            }

            specialType = relic.GeneratedSpecialType;
            return specialType != SpecialTileType.None;
        }

        public bool TryConsumeLastSpark()
        {
            if (lastSparkConsumed || GetRelicStacks(RelicEffectType.LastSpark) <= 0)
            {
                return false;
            }

            lastSparkConsumed = true;
            return true;
        }

        public string GetBuildSummary()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("EQUIPMENT: ");
            bool first = true;
            foreach (EquipmentCategory category in Enum.GetValues(typeof(EquipmentCategory)))
            {
                if (!first)
                {
                    builder.Append(" • ");
                }

                builder.Append(equipment.TryGetValue(category, out EquipmentDefinition item)
                    ? item.DisplayName
                    : "Empty");
                first = false;
            }

            builder.AppendLine();
            builder.Append("RELICS: ");
            if (relicDefinitions.Count == 0)
            {
                builder.Append("None");
                return builder.ToString();
            }

            first = true;
            foreach (KeyValuePair<string, RelicDefinition> pair in relicDefinitions)
            {
                if (!first)
                {
                    builder.Append(" • ");
                }

                builder.Append(pair.Value.DisplayName);
                int stacks = relicStacks[pair.Key];
                if (stacks > 1)
                {
                    builder.Append($" x{stacks}");
                }

                first = false;
            }

            return builder.ToString();
        }

        private void RecomputeModifiers()
        {
            RunModifiers modifiers = new RunModifiers();
            foreach (EquipmentDefinition item in equipment.Values)
            {
                EquipmentModifierData data = item.Modifiers;
                modifiers.MaximumHealthBonus += data.MaximumHealthBonus;
                modifiers.StartingArmor += data.StartingArmor;
                modifiers.MaximumLanternBonus += data.MaximumLanternBonus;
                modifiers.SwordDamageMultiplier *= data.SwordDamageMultiplier;
                modifiers.MagicDamageMultiplier *= data.MagicDamageMultiplier;
                modifiers.HealingMultiplier *= data.HealingMultiplier;
                modifiers.GoldMultiplier *= data.GoldMultiplier;
                modifiers.IncomingDamageMultiplier *= data.IncomingDamageMultiplier;
                modifiers.LanternDrainMultiplier *= data.LanternDrainMultiplier;
                modifiers.ComboTimeMultiplier *= data.ComboTimeMultiplier;
            }

            foreach (KeyValuePair<string, RelicDefinition> pair in relicDefinitions)
            {
                RelicDefinition relic = pair.Value;
                int stacks = relicStacks[pair.Key];
                switch (relic.EffectType)
                {
                    case RelicEffectType.BrokenHourglass:
                        modifiers.ComboTimeMultiplier *= 1f + relic.EffectValue * stacks;
                        break;
                    case RelicEffectType.CursedCoin:
                        modifiers.GoldMultiplier *= 1f + relic.EffectValue * stacks;
                        modifiers.IncomingDamageMultiplier *= 1f + relic.SecondaryValue * stacks;
                        break;
                    case RelicEffectType.IronTooth:
                        modifiers.SwordDamageMultiplier *= 1f + relic.EffectValue * stacks;
                        break;
                    case RelicEffectType.EmptyChalice:
                        modifiers.HealingMultiplier *= 1f + relic.EffectValue * stacks;
                        break;
                    case RelicEffectType.LuckyCharm:
                        modifiers.TreasureGoldMultiplier *= 1f + relic.EffectValue * stacks;
                        modifiers.TreasureTimeMultiplier *= 1f + relic.SecondaryValue * stacks;
                        break;
                    case RelicEffectType.DarkLantern:
                        modifiers.LanternDrainMultiplier *= Mathf.Max(0.1f, 1f - relic.EffectValue * stacks);
                        break;
                    case RelicEffectType.HollowCrest:
                        modifiers.StartingArmor += Mathf.RoundToInt(relic.EffectValue * stacks);
                        modifiers.SwordDamageMultiplier *= 1f + relic.SecondaryValue * stacks;
                        break;
                }
            }

            Modifiers = modifiers;
        }
    }
}
