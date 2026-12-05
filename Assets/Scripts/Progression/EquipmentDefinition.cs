using System;
using UnityEngine;

namespace Grimatch
{
    public enum EquipmentCategory
    {
        Weapon,
        Armor,
        Lantern,
        Charm
    }

    [Serializable]
    public struct EquipmentModifierData
    {
        public EquipmentModifierData(
            int healthBonus,
            int armorBonus,
            int lanternBonus,
            float swordMultiplier,
            float magicMultiplier,
            float healingMultiplier,
            float goldMultiplier,
            float incomingMultiplier,
            float lanternDrainMultiplier,
            float comboTimeMultiplier)
        {
            maximumHealthBonus = healthBonus;
            startingArmor = armorBonus;
            maximumLanternBonus = lanternBonus;
            swordDamageMultiplier = swordMultiplier;
            magicDamageMultiplier = magicMultiplier;
            this.healingMultiplier = healingMultiplier;
            this.goldMultiplier = goldMultiplier;
            incomingDamageMultiplier = incomingMultiplier;
            this.lanternDrainMultiplier = lanternDrainMultiplier;
            this.comboTimeMultiplier = comboTimeMultiplier;
        }

        [SerializeField] private int maximumHealthBonus;
        [SerializeField] private int startingArmor;
        [SerializeField] private int maximumLanternBonus;
        [Min(0f)] [SerializeField] private float swordDamageMultiplier;
        [Min(0f)] [SerializeField] private float magicDamageMultiplier;
        [Min(0f)] [SerializeField] private float healingMultiplier;
        [Min(0f)] [SerializeField] private float goldMultiplier;
        [Min(0f)] [SerializeField] private float incomingDamageMultiplier;
        [Min(0f)] [SerializeField] private float lanternDrainMultiplier;
        [Min(0f)] [SerializeField] private float comboTimeMultiplier;

        public int MaximumHealthBonus => maximumHealthBonus;
        public int StartingArmor => startingArmor;
        public int MaximumLanternBonus => maximumLanternBonus;
        public float SwordDamageMultiplier => swordDamageMultiplier <= 0f ? 1f : swordDamageMultiplier;
        public float MagicDamageMultiplier => magicDamageMultiplier <= 0f ? 1f : magicDamageMultiplier;
        public float HealingMultiplier => healingMultiplier <= 0f ? 1f : healingMultiplier;
        public float GoldMultiplier => goldMultiplier <= 0f ? 1f : goldMultiplier;
        public float IncomingDamageMultiplier => incomingDamageMultiplier <= 0f ? 1f : incomingDamageMultiplier;
        public float LanternDrainMultiplier => lanternDrainMultiplier <= 0f ? 1f : lanternDrainMultiplier;
        public float ComboTimeMultiplier => comboTimeMultiplier <= 0f ? 1f : comboTimeMultiplier;
    }

    [CreateAssetMenu(fileName = "EquipmentDefinition", menuName = "Grimatch/Equipment Definition")]
    public sealed class EquipmentDefinition : ScriptableObject
    {
        [SerializeField] private string equipmentId;
        [SerializeField] private string displayName;
        [TextArea] [SerializeField] private string description;
        [TextArea] [SerializeField] private string unlockCondition;
        [SerializeField] private EquipmentCategory category;
        [SerializeField] private Sprite icon;
        [SerializeField] private Color accentColor = Color.white;
        [SerializeField] private bool unlockedByDefault = true;
        [SerializeField] private EquipmentModifierData modifiers;

        public string EquipmentId => equipmentId;
        public string DisplayName => displayName;
        public string Description => description;
        public string UnlockCondition => unlockCondition;
        public EquipmentCategory Category => category;
        public Sprite Icon => icon;
        public Color AccentColor => accentColor;
        public bool UnlockedByDefault => unlockedByDefault;
        public EquipmentModifierData Modifiers => modifiers;

#if UNITY_EDITOR
        public void ConfigurePrototype(
            string id,
            string equipmentDisplayName,
            string equipmentDescription,
            string condition,
            EquipmentCategory equipmentCategory,
            Sprite equipmentIcon,
            Color color,
            bool defaultUnlocked,
            EquipmentModifierData modifierData)
        {
            equipmentId = id;
            displayName = equipmentDisplayName;
            description = equipmentDescription;
            unlockCondition = condition;
            category = equipmentCategory;
            icon = equipmentIcon;
            accentColor = color;
            unlockedByDefault = defaultUnlocked;
            modifiers = modifierData;
        }
#endif
    }
}
