using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Grimatch
{
    public sealed class ExpeditionPresentation : MonoBehaviour
    {
        [Header("Expedition HUD")]
        [SerializeField] private TMP_Text floorText;
        [SerializeField] private TMP_Text roomText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private Image timerFill;

        [Header("Route Selection")]
        [SerializeField] private GameObject routeOverlay;
        [SerializeField] private TMP_Text routeTitle;
        [SerializeField] private TMP_Text routeStatus;
        [SerializeField] private Button[] roomButtons;
        [SerializeField] private TMP_Text[] roomTitleTexts;
        [SerializeField] private TMP_Text[] roomDescriptionTexts;
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueButtonText;
        [SerializeField] private Button extractButton;

        private Action<int> roomSelectedHandler;
        private Action continueHandler;
        private Action extractHandler;

        public bool IsConfigured =>
            floorText != null &&
            roomText != null &&
            timerText != null &&
            timerFill != null &&
            routeOverlay != null &&
            routeTitle != null &&
            routeStatus != null &&
            roomButtons != null &&
            roomButtons.Length == 3 &&
            roomTitleTexts != null &&
            roomTitleTexts.Length == roomButtons.Length &&
            roomDescriptionTexts != null &&
            roomDescriptionTexts.Length == roomButtons.Length &&
            continueButton != null &&
            continueButtonText != null &&
            extractButton != null;

        public void SetHandlers(Action<int> onRoomSelected, Action onContinue, Action onExtract)
        {
            RemoveHandlers();
            roomSelectedHandler = onRoomSelected;
            continueHandler = onContinue;
            extractHandler = onExtract;

            for (int index = 0; index < roomButtons.Length; index++)
            {
                int capturedIndex = index;
                roomButtons[index].onClick.AddListener(() => HandleRoomSelected(capturedIndex));
            }

            continueButton.onClick.AddListener(HandleContinue);
            extractButton.onClick.AddListener(HandleExtract);
        }

        public void RemoveHandlers()
        {
            if (roomButtons != null)
            {
                for (int index = 0; index < roomButtons.Length; index++)
                {
                    if (roomButtons[index] != null)
                    {
                        roomButtons[index].onClick.RemoveAllListeners();
                    }
                }
            }

            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(HandleContinue);
            }

            if (extractButton != null)
            {
                extractButton.onClick.RemoveListener(HandleExtract);
            }

            roomSelectedHandler = null;
            continueHandler = null;
            extractHandler = null;
        }

        public void UpdateHud(ExpeditionState state, ExpeditionSettings settings)
        {
            if (state == null || settings == null)
            {
                floorText.text = "FLOOR  —";
                roomText.text = "SANCTUARY GATE";
                timerText.text = "TIME  —:—";
                timerFill.fillAmount = 0f;
                return;
            }

            floorText.text = $"FLOOR  {state.CurrentFloor} / {settings.MaximumFloors}";
            roomText.text = state.HasCurrentRoom
                ? state.CurrentRoom.RoomType.ToString().ToUpperInvariant()
                : "CHOOSE A PATH";
            int totalSeconds = Mathf.CeilToInt(state.TimeRemaining);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            timerText.text = $"TIME  {minutes:00}:{seconds:00}";
            timerFill.fillAmount = settings.MaximumTime > 0f
                ? Mathf.Clamp01(state.TimeRemaining / settings.MaximumTime)
                : 0f;
        }

        public void ShowRoute(
            DungeonRoomChoice[] choices,
            int nextFloor,
            bool canExtract,
            CombatState playerState)
        {
            routeOverlay.SetActive(true);
            routeTitle.text = $"CHOOSE THE PATH TO FLOOR {nextFloor}";
            routeStatus.text =
                $"HEALTH {playerState.PlayerHealth}/{playerState.PlayerMaxHealth}   •   " +
                $"LANTERN {playerState.LanternEnergy}/{playerState.LanternMaxEnergy}   •   " +
                $"GOLD {playerState.Gold}";

            for (int index = 0; index < roomButtons.Length; index++)
            {
                bool hasChoice = choices != null && index < choices.Length;
                roomButtons[index].gameObject.SetActive(hasChoice);
                if (!hasChoice)
                {
                    continue;
                }

                DungeonRoomChoice choice = choices[index];
                roomTitleTexts[index].text = choice.Title.ToUpperInvariant();
                roomDescriptionTexts[index].text =
                    $"{choice.Description}\n" +
                    $"REWARD: {choice.Reward}   •   DANGER: {choice.Danger}";
            }

            continueButton.gameObject.SetActive(false);
            extractButton.gameObject.SetActive(canExtract);
        }

        public void ShowRoomEvent(string title, string message)
        {
            routeOverlay.SetActive(true);
            routeTitle.text = title.ToUpperInvariant();
            routeStatus.text = message;
            for (int index = 0; index < roomButtons.Length; index++)
            {
                roomButtons[index].gameObject.SetActive(false);
            }

            extractButton.gameObject.SetActive(false);
            continueButtonText.text = "CONTINUE DESCENT";
            continueButton.gameObject.SetActive(true);
        }

        public void HideRoute()
        {
            routeOverlay.SetActive(false);
        }

        private void HandleRoomSelected(int index)
        {
            roomSelectedHandler?.Invoke(index);
        }

        private void HandleContinue()
        {
            continueHandler?.Invoke();
        }

        private void HandleExtract()
        {
            extractHandler?.Invoke();
        }
    }
}
