using UnityEngine;

namespace Grimatch
{
    public enum RelicRarity
    {
        Common,
        Uncommon,
        Rare,
        Cursed
    }

    public enum RelicStackRule
    {
        Unique,
        Stackable
    }

    public enum RelicEffectType
    {
        Bloodstone,
        BrokenHourglass,
        CursedCoin,
        FrozenHeart,
        ArcaneEye,
        LastSpark,
        IronTooth,
        EmptyChalice,
        LuckyCharm,
        DarkLantern,
        HollowCrest
    }

    [CreateAssetMenu(fileName = "RelicDefinition", menuName = "Grimatch/Relic Definition")]
    public sealed class RelicDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string relicId;
        [SerializeField] private string displayName;
        [TextArea] [SerializeField] private string description;
        [TextArea] [SerializeField] private string unlockCondition;

        [Header("Presentation")]
        [SerializeField] private Sprite icon;
        [SerializeField] private RelicRarity rarity;
        [SerializeField] private Color accentColor = Color.white;

        [Header("Gameplay")]
        [SerializeField] private RelicEffectType effectType;
        [Min(0f)] [SerializeField] private float effectValue;
        [Min(0f)] [SerializeField] private float secondaryValue;
        [SerializeField] private SpecialTileType generatedSpecialType = SpecialTileType.Lightning;
        [SerializeField] private RelicStackRule stackRule;
        [Min(1)] [SerializeField] private int maximumStacks = 1;

        public string RelicId => relicId;
        public string DisplayName => displayName;
        public string Description => description;
        public string UnlockCondition => unlockCondition;
        public Sprite Icon => icon;
        public RelicRarity Rarity => rarity;
        public Color AccentColor => accentColor;
        public RelicEffectType EffectType => effectType;
        public float EffectValue => effectValue;
        public float SecondaryValue => secondaryValue;
        public SpecialTileType GeneratedSpecialType => generatedSpecialType;
        public RelicStackRule StackRule => stackRule;
        public int MaximumStacks => stackRule == RelicStackRule.Unique ? 1 : maximumStacks;

#if UNITY_EDITOR
        public void ConfigurePrototype(
            string id,
            string relicDisplayName,
            string relicDescription,
            string condition,
            Sprite relicIcon,
            RelicRarity relicRarity,
            Color color,
            RelicEffectType type,
            float value,
            float secondValue,
            RelicStackRule stacking,
            int maxStacks,
            SpecialTileType specialType = SpecialTileType.Lightning)
        {
            relicId = id;
            displayName = relicDisplayName;
            description = relicDescription;
            unlockCondition = condition;
            icon = relicIcon;
            rarity = relicRarity;
            accentColor = color;
            effectType = type;
            effectValue = Mathf.Max(0f, value);
            secondaryValue = Mathf.Max(0f, secondValue);
            stackRule = stacking;
            maximumStacks = Mathf.Max(1, maxStacks);
            generatedSpecialType = specialType;
        }
#endif

        private void OnValidate()
        {
            effectValue = Mathf.Max(0f, effectValue);
            secondaryValue = Mathf.Max(0f, secondaryValue);
            maximumStacks = Mathf.Max(1, maximumStacks);
            if (stackRule == RelicStackRule.Unique)
            {
                maximumStacks = 1;
            }
        }
    }
}
