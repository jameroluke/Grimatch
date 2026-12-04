using System;
using UnityEngine;

namespace Grimatch
{
    [Serializable]
    public struct ComboBonusTier
    {
        public ComboBonusTier(
            string label,
            float minimumMeter,
            float swordMultiplier,
            float magicMultiplier,
            float goldMultiplier,
            float criticalChance)
        {
            this.label = label;
            this.minimumMeter = minimumMeter;
            this.swordMultiplier = swordMultiplier;
            this.magicMultiplier = magicMultiplier;
            this.goldMultiplier = goldMultiplier;
            this.criticalChance = criticalChance;
        }

        [SerializeField] private string label;
        [Min(0f)] [SerializeField] private float minimumMeter;
        [Min(1f)] [SerializeField] private float swordMultiplier;
        [Min(1f)] [SerializeField] private float magicMultiplier;
        [Min(1f)] [SerializeField] private float goldMultiplier;
        [Range(0f, 1f)] [SerializeField] private float criticalChance;

        public string Label => label;
        public float MinimumMeter => minimumMeter;
        public float SwordMultiplier => Mathf.Max(1f, swordMultiplier);
        public float MagicMultiplier => Mathf.Max(1f, magicMultiplier);
        public float GoldMultiplier => Mathf.Max(1f, goldMultiplier);
        public float CriticalChance => Mathf.Clamp01(criticalChance);
    }

    [Serializable]
    public struct SpecialCreationRule
    {
        public SpecialCreationRule(
            SpecialTileType specialType,
            int minimumMatchSize,
            int maximumMatchSize,
            bool categorySpecific,
            TileCategory requiredCategory,
            bool allowCascades)
        {
            this.specialType = specialType;
            this.minimumMatchSize = minimumMatchSize;
            this.maximumMatchSize = maximumMatchSize;
            this.categorySpecific = categorySpecific;
            this.requiredCategory = requiredCategory;
            this.allowCascades = allowCascades;
        }

        [SerializeField] private SpecialTileType specialType;
        [Min(3)] [SerializeField] private int minimumMatchSize;
        [Min(0)] [SerializeField] private int maximumMatchSize;
        [SerializeField] private bool categorySpecific;
        [SerializeField] private TileCategory requiredCategory;
        [SerializeField] private bool allowCascades;

        public SpecialTileType SpecialType => specialType;

        public bool Matches(TileCategory category, int matchSize, bool isCascade)
        {
            if (specialType == SpecialTileType.None || matchSize < minimumMatchSize)
            {
                return false;
            }

            if (maximumMatchSize > 0 && matchSize > maximumMatchSize)
            {
                return false;
            }

            if (categorySpecific && category != requiredCategory)
            {
                return false;
            }

            return !isCascade || allowCascades;
        }
    }

    [Serializable]
    public struct SpecialTilePresentation
    {
        public SpecialTilePresentation(SpecialTileType specialType, string shortLabel, Color color)
        {
            this.specialType = specialType;
            this.shortLabel = shortLabel;
            this.color = color;
        }

        [SerializeField] private SpecialTileType specialType;
        [SerializeField] private string shortLabel;
        [SerializeField] private Color color;

        public SpecialTileType SpecialType => specialType;
        public string ShortLabel => shortLabel;
        public Color Color => color;
    }

    [CreateAssetMenu(fileName = "PhaseTwoSettings", menuName = "Grimatch/Phase Two Settings")]
    public sealed class PhaseTwoSettings : ScriptableObject
    {
        [Header("Combo Meter")]
        [Min(1f)] [SerializeField] private float maximumComboMeter = 100f;
        [Min(0f)] [SerializeField] private float playerMatchGain = 18f;
        [Min(0f)] [SerializeField] private float cascadeMatchGain = 24f;
        [Min(0f)] [SerializeField] private float inactivityDelay = 2.5f;
        [Min(0f)] [SerializeField] private float decayPerSecond = 10f;
        [Min(0f)] [SerializeField] private float invalidSwapPenalty = 30f;
        [Min(1f)] [SerializeField] private float criticalDamageMultiplier = 2f;
        [Min(0f)] [SerializeField] private float cascadeBonusPerStep = 0.1f;
        [Min(0f)] [SerializeField] private float maximumCascadeBonus = 0.4f;
        [SerializeField] private ComboBonusTier[] comboBonusTiers =
        {
            new ComboBonusTier("KINDLED", 20f, 1.1f, 1.1f, 1.15f, 0.05f),
            new ComboBonusTier("BLAZING", 50f, 1.25f, 1.3f, 1.35f, 0.12f),
            new ComboBonusTier("INFERNO", 80f, 1.45f, 1.55f, 1.65f, 0.22f)
        };

        [Header("Special Tile Rules")]
        [SerializeField] private SpecialCreationRule[] specialCreationRules =
        {
            new SpecialCreationRule(SpecialTileType.Lantern, 4, 4, true, TileCategory.Food, true),
            new SpecialCreationRule(SpecialTileType.Lightning, 5, 0, true, TileCategory.Magic, true),
            new SpecialCreationRule(SpecialTileType.Bomb, 5, 5, false, TileCategory.Sword, true),
            new SpecialCreationRule(SpecialTileType.Lightning, 6, 0, false, TileCategory.Sword, true)
        };
        [Min(0)] [SerializeField] private int bombRadius = 1;
        [Min(1)] [SerializeField] private int maximumSpecialActivations = 32;
        [Min(1)] [SerializeField] private int maximumCascadeSteps = 64;
        [Min(1)] [SerializeField] private int lanternMaximumEnergy = 100;
        [Min(0)] [SerializeField] private int lanternStartingEnergy = 60;
        [Min(0)] [SerializeField] private int lanternRestoreAmount = 25;
        [SerializeField] private SpecialTilePresentation[] specialPresentations =
        {
            new SpecialTilePresentation(SpecialTileType.Bomb, "BOMB", new Color(1f, 0.34f, 0.18f, 1f)),
            new SpecialTilePresentation(SpecialTileType.Lightning, "BOLT", new Color(0.35f, 0.88f, 1f, 1f)),
            new SpecialTilePresentation(SpecialTileType.Lantern, "LAMP", new Color(1f, 0.78f, 0.22f, 1f))
        };

        [Header("Feedback Timing")]
        [Min(0.05f)] [SerializeField] private float selectionAnimationDuration = 0.12f;
        [Min(0.05f)] [SerializeField] private float specialEffectDuration = 0.32f;
        [Min(0.05f)] [SerializeField] private float notificationDuration = 0.75f;

        public float MaximumComboMeter => maximumComboMeter;
        public float PlayerMatchGain => playerMatchGain;
        public float CascadeMatchGain => cascadeMatchGain;
        public float InactivityDelay => inactivityDelay;
        public float DecayPerSecond => decayPerSecond;
        public float InvalidSwapPenalty => invalidSwapPenalty;
        public float CriticalDamageMultiplier => criticalDamageMultiplier;
        public int BombRadius => bombRadius;
        public int MaximumSpecialActivations => maximumSpecialActivations;
        public int MaximumCascadeSteps => maximumCascadeSteps;
        public int LanternMaximumEnergy => lanternMaximumEnergy;
        public int LanternStartingEnergy => Mathf.Min(lanternStartingEnergy, lanternMaximumEnergy);
        public int LanternRestoreAmount => lanternRestoreAmount;
        public float SelectionAnimationDuration => selectionAnimationDuration;
        public float SpecialEffectDuration => specialEffectDuration;
        public float NotificationDuration => notificationDuration;

        public ComboBonusTier GetComboBonus(float meter)
        {
            ComboBonusTier result = new ComboBonusTier("BUILDING", 0f, 1f, 1f, 1f, 0f);
            if (comboBonusTiers == null)
            {
                return result;
            }

            for (int index = 0; index < comboBonusTiers.Length; index++)
            {
                ComboBonusTier candidate = comboBonusTiers[index];
                if (meter >= candidate.MinimumMeter && candidate.MinimumMeter >= result.MinimumMeter)
                {
                    result = candidate;
                }
            }

            return result;
        }

        public float GetMatchValueMultiplier(TileCategory category, float comboMeter, int cascadeStep)
        {
            ComboBonusTier bonus = GetComboBonus(comboMeter);
            float categoryMultiplier;
            switch (category)
            {
                case TileCategory.Sword:
                    categoryMultiplier = bonus.SwordMultiplier;
                    break;
                case TileCategory.Magic:
                    categoryMultiplier = bonus.MagicMultiplier;
                    break;
                case TileCategory.Gold:
                    categoryMultiplier = bonus.GoldMultiplier;
                    break;
                default:
                    categoryMultiplier = 1f;
                    break;
            }

            float cascadeBonus = Mathf.Min(
                Mathf.Max(0, cascadeStep - 1) * cascadeBonusPerStep,
                maximumCascadeBonus);
            return categoryMultiplier * (1f + cascadeBonus);
        }

        public bool TryGetSpecialForMatch(
            TileCategory category,
            int matchSize,
            bool isCascade,
            out SpecialTileType specialType)
        {
            if (specialCreationRules != null)
            {
                for (int index = 0; index < specialCreationRules.Length; index++)
                {
                    if (specialCreationRules[index].Matches(category, matchSize, isCascade))
                    {
                        specialType = specialCreationRules[index].SpecialType;
                        return true;
                    }
                }
            }

            specialType = SpecialTileType.None;
            return false;
        }

        public SpecialTilePresentation GetSpecialPresentation(SpecialTileType specialType)
        {
            if (specialPresentations != null)
            {
                for (int index = 0; index < specialPresentations.Length; index++)
                {
                    if (specialPresentations[index].SpecialType == specialType)
                    {
                        return specialPresentations[index];
                    }
                }
            }

            return new SpecialTilePresentation(specialType, specialType.ToString().ToUpperInvariant(), Color.white);
        }

        private void OnValidate()
        {
            maximumComboMeter = Mathf.Max(1f, maximumComboMeter);
            playerMatchGain = Mathf.Max(0f, playerMatchGain);
            cascadeMatchGain = Mathf.Max(0f, cascadeMatchGain);
            inactivityDelay = Mathf.Max(0f, inactivityDelay);
            decayPerSecond = Mathf.Max(0f, decayPerSecond);
            invalidSwapPenalty = Mathf.Max(0f, invalidSwapPenalty);
            criticalDamageMultiplier = Mathf.Max(1f, criticalDamageMultiplier);
            cascadeBonusPerStep = Mathf.Max(0f, cascadeBonusPerStep);
            maximumCascadeBonus = Mathf.Max(0f, maximumCascadeBonus);
            bombRadius = Mathf.Max(0, bombRadius);
            maximumSpecialActivations = Mathf.Max(1, maximumSpecialActivations);
            maximumCascadeSteps = Mathf.Max(1, maximumCascadeSteps);
            lanternMaximumEnergy = Mathf.Max(1, lanternMaximumEnergy);
            lanternStartingEnergy = Mathf.Clamp(lanternStartingEnergy, 0, lanternMaximumEnergy);
            lanternRestoreAmount = Mathf.Max(0, lanternRestoreAmount);
        }
    }
}
