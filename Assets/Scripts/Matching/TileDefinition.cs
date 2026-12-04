using UnityEngine;

namespace Grimatch
{
    public enum TileCategory
    {
        Sword,
        Shield,
        Magic,
        Food,
        Gold
    }

    [CreateAssetMenu(fileName = "TileDefinition", menuName = "Grimatch/Tile Definition")]
    public sealed class TileDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string tileId;
        [SerializeField] private TileCategory category;
        [SerializeField] private string displayName;
        [SerializeField] private string shortLabel;

        [Header("Presentation")]
        [SerializeField] private Sprite sprite;
        [SerializeField] private Color displayColor = Color.white;
        [SerializeField] private AnimationClip matchAnimation;

        [Header("Match Effect")]
        [TextArea]
        [SerializeField] private string matchEffect;
        [Min(0)] [SerializeField] private int threeMatchValue;
        [Min(0)] [SerializeField] private int fourMatchValue;
        [Min(0)] [SerializeField] private int fiveMatchValue;
        [Min(0)] [SerializeField] private int sixPlusMatchValue;

        public string TileId => tileId;
        public TileCategory Category => category;
        public string DisplayName => displayName;
        public string ShortLabel => shortLabel;
        public Sprite Sprite => sprite;
        public Color DisplayColor => displayColor;
        public AnimationClip MatchAnimation => matchAnimation;
        public string MatchEffect => matchEffect;

        public int GetValueForMatch(int matchSize)
        {
            if (matchSize >= 6)
            {
                return sixPlusMatchValue;
            }

            if (matchSize == 5)
            {
                return fiveMatchValue;
            }

            return matchSize == 4 ? fourMatchValue : threeMatchValue;
        }

#if UNITY_EDITOR
        public void ConfigurePrototype(
            string id,
            TileCategory tileCategory,
            string tileDisplayName,
            string label,
            Sprite icon,
            Color color,
            AnimationClip animation,
            string effectDescription,
            int valueForThree,
            int valueForFour,
            int valueForFive,
            int valueForSixPlus)
        {
            tileId = id;
            category = tileCategory;
            displayName = tileDisplayName;
            shortLabel = label;
            sprite = icon;
            displayColor = color;
            matchAnimation = animation;
            matchEffect = effectDescription;
            threeMatchValue = Mathf.Max(0, valueForThree);
            fourMatchValue = Mathf.Max(threeMatchValue, valueForFour);
            fiveMatchValue = Mathf.Max(fourMatchValue, valueForFive);
            sixPlusMatchValue = Mathf.Max(fiveMatchValue, valueForSixPlus);
        }
#endif

        private void OnValidate()
        {
            threeMatchValue = Mathf.Max(0, threeMatchValue);
            fourMatchValue = Mathf.Max(threeMatchValue, fourMatchValue);
            fiveMatchValue = Mathf.Max(fourMatchValue, fiveMatchValue);
            sixPlusMatchValue = Mathf.Max(fiveMatchValue, sixPlusMatchValue);
        }
    }
}
