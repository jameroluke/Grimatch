using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Grimatch
{
    public sealed class BuildPresentation : MonoBehaviour
    {
        [SerializeField] private GameObject relicChoiceOverlay;
        [SerializeField] private TMP_Text choiceTitle;
        [SerializeField] private TMP_Text choiceStatus;
        [SerializeField] private Button[] choiceButtons;
        [SerializeField] private Image[] choiceIcons;
        [SerializeField] private TMP_Text[] choiceNames;
        [SerializeField] private TMP_Text[] choiceRarities;
        [SerializeField] private TMP_Text[] choiceDescriptions;
        [SerializeField] private TMP_Text buildSummaryText;
        [Header("Dungeon HUD")]
        [SerializeField] private Image[] activeRelicIcons;
        [SerializeField] private TMP_Text[] activeRelicStackTexts;
        [SerializeField] private TMP_Text relicOverflowText;
        [SerializeField] private TMP_Text consumableText;

        private Action<int> choiceHandler;

        public bool IsConfigured =>
            relicChoiceOverlay != null &&
            choiceTitle != null &&
            choiceStatus != null &&
            choiceButtons != null &&
            choiceButtons.Length == 3 &&
            choiceIcons != null && choiceIcons.Length == 3 &&
            choiceNames != null && choiceNames.Length == 3 &&
            choiceRarities != null && choiceRarities.Length == 3 &&
            choiceDescriptions != null && choiceDescriptions.Length == 3 &&
            buildSummaryText != null &&
            activeRelicIcons != null && activeRelicIcons.Length == 6 &&
            activeRelicStackTexts != null && activeRelicStackTexts.Length == 6 &&
            relicOverflowText != null &&
            consumableText != null;

        public void SetChoiceHandler(Action<int> onChoice)
        {
            RemoveChoiceHandler();
            choiceHandler = onChoice;
            for (int index = 0; index < choiceButtons.Length; index++)
            {
                int capturedIndex = index;
                choiceButtons[index].onClick.AddListener(() => HandleChoice(capturedIndex));
            }
        }

        public void RemoveChoiceHandler()
        {
            if (choiceButtons != null)
            {
                for (int index = 0; index < choiceButtons.Length; index++)
                {
                    if (choiceButtons[index] != null)
                    {
                        choiceButtons[index].onClick.RemoveAllListeners();
                    }
                }
            }

            choiceHandler = null;
        }

        public void ShowRelicChoices(RelicDefinition[] choices, string sourceLabel)
        {
            relicChoiceOverlay.SetActive(true);
            choiceTitle.text = "CHOOSE A RELIC";
            choiceStatus.text = $"{sourceLabel.ToUpperInvariant()} REWARD  •  CHOOSE ONE";

            for (int index = 0; index < choiceButtons.Length; index++)
            {
                bool hasChoice = choices != null && index < choices.Length && choices[index] != null;
                choiceButtons[index].gameObject.SetActive(hasChoice);
                if (!hasChoice)
                {
                    continue;
                }

                RelicDefinition relic = choices[index];
                choiceIcons[index].sprite = relic.Icon;
                choiceIcons[index].enabled = relic.Icon != null;
                choiceNames[index].text = relic.DisplayName.ToUpperInvariant();
                choiceRarities[index].text = relic.Rarity.ToString().ToUpperInvariant();
                choiceRarities[index].color = relic.AccentColor;
                choiceDescriptions[index].text = relic.Description;

                Image cardImage = choiceButtons[index].targetGraphic as Image;
                if (cardImage != null)
                {
                    cardImage.color = Color.Lerp(new Color(0.13f, 0.15f, 0.22f, 1f), relic.AccentColor, 0.16f);
                }
            }
        }

        public void HideRelicChoices()
        {
            relicChoiceOverlay.SetActive(false);
        }

        public void UpdateBuildSummary(RunBuildState run, int discoveredRelics, int unlockedEquipment)
        {
            consumableText.text = "CONSUMABLE: NONE";
            for (int index = 0; index < activeRelicIcons.Length; index++)
            {
                activeRelicIcons[index].gameObject.SetActive(false);
                activeRelicStackTexts[index].text = string.Empty;
            }

            relicOverflowText.text = string.Empty;
            if (run == null)
            {
                buildSummaryText.text = $"BUILD: No active expedition  •  DISCOVERED RELICS {discoveredRelics}  •  EQUIPMENT {unlockedEquipment}";
                return;
            }

            StringBuilder equipmentLine = new StringBuilder("BUILD");
            foreach (EquipmentDefinition item in run.EquippedItems)
            {
                equipmentLine.Append("  •  ");
                equipmentLine.Append(item.DisplayName.ToUpperInvariant());
            }

            buildSummaryText.text = equipmentLine.ToString();
            int relicIndex = 0;
            int totalRelics = 0;
            foreach (RelicDefinition relic in run.ActiveRelics)
            {
                totalRelics++;
                if (relicIndex >= activeRelicIcons.Length)
                {
                    continue;
                }

                activeRelicIcons[relicIndex].gameObject.SetActive(true);
                activeRelicIcons[relicIndex].sprite = relic.Icon;
                activeRelicIcons[relicIndex].color = Color.white;
                int stacks = run.GetRelicStacks(relic);
                activeRelicStackTexts[relicIndex].text = stacks > 1 ? $"x{stacks}" : string.Empty;
                activeRelicStackTexts[relicIndex].color = relic.AccentColor;
                relicIndex++;
            }

            int overflow = Mathf.Max(0, totalRelics - activeRelicIcons.Length);
            relicOverflowText.text = overflow > 0 ? $"+{overflow}" : string.Empty;
        }

        private void HandleChoice(int index)
        {
            for (int buttonIndex = 0; buttonIndex < choiceButtons.Length; buttonIndex++)
            {
                choiceButtons[buttonIndex].interactable = false;
            }

            choiceHandler?.Invoke(index);

            for (int buttonIndex = 0; buttonIndex < choiceButtons.Length; buttonIndex++)
            {
                choiceButtons[buttonIndex].interactable = true;
            }
        }
    }
}
