using UnityEngine;
using UnityEngine.Serialization;

namespace Grimatch
{
    [CreateAssetMenu(fileName = "ExpeditionSettings", menuName = "Grimatch/Expedition Settings")]
    public sealed class ExpeditionSettings : ScriptableObject
    {
        [Header("Dungeon Structure")]
        [Min(2)] [SerializeField] private int maximumFloors = 6;
        [Min(1)] [SerializeField] private int minimumExtractionFloor = 2;
        [Range(1, 3)] [SerializeField] private int routeChoiceCount = 3;

        [Header("Expedition Timer")]
        [Min(1f)] [SerializeField] private float startingTime = 150f;
        [Min(1f)] [SerializeField] private float maximumTime = 210f;
        [Min(0f)] [SerializeField] private float enemyDefeatTimeBonus = 12f;
        [Min(0f)] [SerializeField] private float eliteDefeatTimeBonus = 18f;
        [Min(1)] [SerializeField] private int comboTimeThreshold = 4;
        [Min(0f)] [SerializeField] private float comboTimeBonus = 5f;
        [Min(0f)] [SerializeField] private float bonusPerExtraCombo = 1f;
        [Min(0f)] [SerializeField] private float maximumComboTimeBonus = 12f;
        [FormerlySerializedAs("pauseTimerDuringRouteSelection")]
        [SerializeField] private bool pauseSurvivalDuringRouteSelection = true;

        [Header("Lantern Survival")]
        [Min(0.1f)] [SerializeField] private float lanternDrainInterval = 4f;
        [Min(1)] [SerializeField] private int lanternDrainAmount = 1;
        [Min(0.1f)] [SerializeField] private float darknessDamageInterval = 5f;
        [Min(1)] [SerializeField] private int darknessDamage = 5;

        [Header("Room Rewards")]
        [Min(0)] [SerializeField] private int treasureGoldMinimum = 15;
        [Min(0)] [SerializeField] private int treasureGoldMaximum = 30;
        [Min(0f)] [SerializeField] private float treasureTimeBonus = 5f;
        [Min(0)] [SerializeField] private int restHealing = 30;
        [Min(0)] [SerializeField] private int restLanternRestore = 25;
        [Min(0)] [SerializeField] private int merchantCost = 15;
        [Min(0)] [SerializeField] private int merchantHealing = 25;
        [Min(0)] [SerializeField] private int merchantLanternRestore = 15;
        [Min(0)] [SerializeField] private int eliteGoldBonus = 10;

        public int MaximumFloors => maximumFloors;
        public int MinimumExtractionFloor => Mathf.Min(minimumExtractionFloor, maximumFloors);
        public int RouteChoiceCount => routeChoiceCount;
        public float StartingTime => startingTime;
        public float MaximumTime => Mathf.Max(startingTime, maximumTime);
        public float EnemyDefeatTimeBonus => enemyDefeatTimeBonus;
        public float EliteDefeatTimeBonus => eliteDefeatTimeBonus;
        public int ComboTimeThreshold => comboTimeThreshold;
        public float ComboTimeBonus => comboTimeBonus;
        public float BonusPerExtraCombo => bonusPerExtraCombo;
        public float MaximumComboTimeBonus => maximumComboTimeBonus;
        public bool PauseSurvivalDuringRouteSelection => pauseSurvivalDuringRouteSelection;
        public float LanternDrainInterval => lanternDrainInterval;
        public int LanternDrainAmount => lanternDrainAmount;
        public float DarknessDamageInterval => darknessDamageInterval;
        public int DarknessDamage => darknessDamage;
        public int TreasureGoldMinimum => treasureGoldMinimum;
        public int TreasureGoldMaximum => Mathf.Max(treasureGoldMinimum, treasureGoldMaximum);
        public float TreasureTimeBonus => treasureTimeBonus;
        public int RestHealing => restHealing;
        public int RestLanternRestore => restLanternRestore;
        public int MerchantCost => merchantCost;
        public int MerchantHealing => merchantHealing;
        public int MerchantLanternRestore => merchantLanternRestore;
        public int EliteGoldBonus => eliteGoldBonus;

        private void OnValidate()
        {
            maximumFloors = Mathf.Max(2, maximumFloors);
            minimumExtractionFloor = Mathf.Clamp(minimumExtractionFloor, 1, maximumFloors);
            routeChoiceCount = Mathf.Clamp(routeChoiceCount, 1, 3);
            startingTime = Mathf.Max(1f, startingTime);
            maximumTime = Mathf.Max(startingTime, maximumTime);
            enemyDefeatTimeBonus = Mathf.Max(0f, enemyDefeatTimeBonus);
            eliteDefeatTimeBonus = Mathf.Max(0f, eliteDefeatTimeBonus);
            comboTimeThreshold = Mathf.Max(1, comboTimeThreshold);
            comboTimeBonus = Mathf.Max(0f, comboTimeBonus);
            bonusPerExtraCombo = Mathf.Max(0f, bonusPerExtraCombo);
            maximumComboTimeBonus = Mathf.Max(0f, maximumComboTimeBonus);
            lanternDrainInterval = Mathf.Max(0.1f, lanternDrainInterval);
            lanternDrainAmount = Mathf.Max(1, lanternDrainAmount);
            darknessDamageInterval = Mathf.Max(0.1f, darknessDamageInterval);
            darknessDamage = Mathf.Max(1, darknessDamage);
            treasureGoldMinimum = Mathf.Max(0, treasureGoldMinimum);
            treasureGoldMaximum = Mathf.Max(treasureGoldMinimum, treasureGoldMaximum);
            restHealing = Mathf.Max(0, restHealing);
            restLanternRestore = Mathf.Max(0, restLanternRestore);
            merchantCost = Mathf.Max(0, merchantCost);
            merchantHealing = Mathf.Max(0, merchantHealing);
            merchantLanternRestore = Mathf.Max(0, merchantLanternRestore);
            eliteGoldBonus = Mathf.Max(0, eliteGoldBonus);
        }
    }
}
