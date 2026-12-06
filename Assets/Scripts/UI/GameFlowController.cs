using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Grimatch
{
    public sealed class GameFlowController : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private GrimatchPrototype gameplay;
        [SerializeField] private RunBuildManager buildManager;
        [SerializeField] private GameAudio gameAudio;

        [Header("Main Menu")]
        [SerializeField] private GameObject mainMenuRoot;
        [SerializeField] private Button startButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button sanctuaryButton;
        [SerializeField] private Button equipmentButton;
        [SerializeField] private Button relicCollectionButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private TMP_Text menuStatusText;

        [Header("Demo Rewards")]
        [SerializeField] private CanvasGroup menuControls;
        [SerializeField] private TMP_Text crystalBalance;
        [SerializeField] private Button watchAdButton;
        [SerializeField] private Button buyCrystalsButton;
        [SerializeField] private GameObject offerRoot;
        [SerializeField] private TMP_Text offerTitle;
        [SerializeField] private TMP_Text offerDetails;
        [SerializeField] private Image adProgress;
        [SerializeField] private Button confirmPurchaseButton;
        [SerializeField] private Button closeOfferButton;
        [SerializeField] private TMP_Text closeOfferLabel;

        private const int AdSeconds = 5;
        private const int AdCrystals = 10;
        private const int PackCrystals = 100;
        private int sessionCrystals;
        private Button offerOpener;
        private Coroutine adRoutine;

        [Header("Dungeon HUD")]
        [SerializeField] private Button pauseButton;

        [Header("Pause")]
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button pauseMainMenuButton;

        [Header("Settings")]
        [SerializeField] private GameObject settingsRoot;
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Toggle reducedMotionToggle;
        [SerializeField] private Toggle highContrastToggle;
        [SerializeField] private Button settingsCloseButton;

        [Header("Information and Catalog")]
        [SerializeField] private GameObject informationRoot;
        [SerializeField] private TMP_Text informationTitle;
        [SerializeField] private TMP_Text informationBody;
        [SerializeField] private Button informationCloseButton;
        [SerializeField] private GameObject catalogRoot;
        [SerializeField] private TMP_Text catalogTitle;
        [SerializeField] private TMP_Text catalogBody;
        [SerializeField] private Button catalogCloseButton;

        [Header("Results")]
        [SerializeField] private Button resultNewExpeditionButton;
        [SerializeField] private Button resultMainMenuButton;

        private bool initialized;
        private bool hasLiveRun;
        private bool paused;
        private bool settingsOpenedFromPause;

        public bool IsConfigured =>
            gameplay != null && buildManager != null && gameAudio != null && gameAudio.IsConfigured &&
            mainMenuRoot != null && startButton != null && continueButton != null && sanctuaryButton != null &&
            equipmentButton != null && relicCollectionButton != null && settingsButton != null && menuStatusText != null &&
            menuControls != null && crystalBalance != null && watchAdButton != null && buyCrystalsButton != null &&
            offerRoot != null && offerTitle != null && offerDetails != null && adProgress != null &&
            confirmPurchaseButton != null && closeOfferButton != null && closeOfferLabel != null &&
            pauseButton != null && pauseRoot != null && resumeButton != null && pauseSettingsButton != null && pauseMainMenuButton != null &&
            settingsRoot != null && masterVolumeSlider != null && musicVolumeSlider != null && sfxVolumeSlider != null &&
            reducedMotionToggle != null && highContrastToggle != null && settingsCloseButton != null &&
            informationRoot != null && informationTitle != null && informationBody != null && informationCloseButton != null &&
            catalogRoot != null && catalogTitle != null && catalogBody != null && catalogCloseButton != null &&
            resultNewExpeditionButton != null && resultMainMenuButton != null;

        private void Update()
        {
            if (!initialized || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (offerRoot.activeSelf)
            {
                CloseOffer();
            }
            else if (settingsRoot.activeSelf)
            {
                CloseSettings();
            }
            else if (catalogRoot.activeSelf)
            {
                CloseCatalog();
            }
            else if (informationRoot.activeSelf)
            {
                CloseInformation();
            }
            else if (paused && !mainMenuRoot.activeSelf)
            {
                ResumeGame();
            }
            else if (!mainMenuRoot.activeSelf && gameplay.CanPause)
            {
                PauseGame();
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (!initialized)
            {
                return;
            }

            startButton.onClick.RemoveListener(StartExpedition);
            watchAdButton.onClick.RemoveListener(WatchAd);
            buyCrystalsButton.onClick.RemoveListener(PreviewPurchase);
            confirmPurchaseButton.onClick.RemoveListener(ConfirmPurchase);
            closeOfferButton.onClick.RemoveListener(CloseOffer);
            continueButton.onClick.RemoveListener(ContinueRun);
            sanctuaryButton.onClick.RemoveListener(OpenSanctuaryInformation);
            equipmentButton.onClick.RemoveListener(OpenEquipment);
            relicCollectionButton.onClick.RemoveListener(OpenRelics);
            settingsButton.onClick.RemoveListener(OpenSettingsFromMenu);
            pauseButton.onClick.RemoveListener(PauseGame);
            resumeButton.onClick.RemoveListener(ResumeGame);
            pauseSettingsButton.onClick.RemoveListener(OpenSettingsFromPause);
            pauseMainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
            settingsCloseButton.onClick.RemoveListener(CloseSettings);
            informationCloseButton.onClick.RemoveListener(CloseInformation);
            catalogCloseButton.onClick.RemoveListener(CloseCatalog);
            resultNewExpeditionButton.onClick.RemoveListener(StartExpedition);
            resultMainMenuButton.onClick.RemoveListener(ReturnToMainMenuFromResults);
            masterVolumeSlider.onValueChanged.RemoveListener(SetMasterVolume);
            musicVolumeSlider.onValueChanged.RemoveListener(SetMusicVolume);
            sfxVolumeSlider.onValueChanged.RemoveListener(SetSfxVolume);
            reducedMotionToggle.onValueChanged.RemoveListener(SetReducedMotion);
            highContrastToggle.onValueChanged.RemoveListener(SetHighContrast);
        }

        public void Initialize()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;
            BindButtons();
            UpdateBalance();
            masterVolumeSlider.SetValueWithoutNotify(PresentationPreferences.MasterVolume);
            musicVolumeSlider.SetValueWithoutNotify(PresentationPreferences.MusicVolume);
            sfxVolumeSlider.SetValueWithoutNotify(PresentationPreferences.SfxVolume);
            reducedMotionToggle.SetIsOnWithoutNotify(PresentationPreferences.ReducedMotion);
            highContrastToggle.SetIsOnWithoutNotify(PresentationPreferences.HighContrast);
            masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
            musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
            sfxVolumeSlider.onValueChanged.AddListener(SetSfxVolume);
            reducedMotionToggle.onValueChanged.AddListener(SetReducedMotion);
            highContrastToggle.onValueChanged.AddListener(SetHighContrast);
            ShowMainMenu(false);
        }

        public void NotifyExpeditionEnded()
        {
            hasLiveRun = false;
            paused = false;
            Time.timeScale = 1f;
            pauseRoot.SetActive(false);
        }

        private void BindButtons()
        {
            startButton.onClick.AddListener(StartExpedition);
            watchAdButton.onClick.AddListener(WatchAd);
            buyCrystalsButton.onClick.AddListener(PreviewPurchase);
            confirmPurchaseButton.onClick.AddListener(ConfirmPurchase);
            closeOfferButton.onClick.AddListener(CloseOffer);
            continueButton.onClick.AddListener(ContinueRun);
            sanctuaryButton.onClick.AddListener(OpenSanctuaryInformation);
            equipmentButton.onClick.AddListener(OpenEquipment);
            relicCollectionButton.onClick.AddListener(OpenRelics);
            settingsButton.onClick.AddListener(OpenSettingsFromMenu);
            pauseButton.onClick.AddListener(PauseGame);
            resumeButton.onClick.AddListener(ResumeGame);
            pauseSettingsButton.onClick.AddListener(OpenSettingsFromPause);
            pauseMainMenuButton.onClick.AddListener(ReturnToMainMenu);
            settingsCloseButton.onClick.AddListener(CloseSettings);
            informationCloseButton.onClick.AddListener(CloseInformation);
            catalogCloseButton.onClick.AddListener(CloseCatalog);
            resultNewExpeditionButton.onClick.AddListener(StartExpedition);
            resultMainMenuButton.onClick.AddListener(ReturnToMainMenuFromResults);
        }

        private void UpdateBalance()
        {
            crystalBalance.text = $"DEMO CRYSTALS   {sessionCrystals:N0}";
        }

        private void OpenOffer(Button opener)
        {
            PlayClick();
            offerOpener = opener;
            menuControls.interactable = false;
            menuControls.alpha = 0f;
            confirmPurchaseButton.gameObject.SetActive(opener == buyCrystalsButton);
            adProgress.gameObject.SetActive(opener == watchAdButton);
            closeOfferLabel.text = "CANCEL";
            ShowRoot(offerRoot);
            Select(closeOfferButton);
        }

        private void WatchAd()
        {
            if (offerRoot.activeSelf)
            {
                return;
            }

            OpenOffer(watchAdButton);
            offerTitle.text = "DEMO AD";
            adRoutine = StartCoroutine(PlayDemoAd());
        }

        private IEnumerator PlayDemoAd()
        {
            int secondsShown = 0;
            for (float elapsed = 0f; elapsed < AdSeconds; elapsed += Time.unscaledDeltaTime)
            {
                adProgress.fillAmount = elapsed / AdSeconds;
                int remaining = Mathf.CeilToInt(AdSeconds - elapsed);
                if (remaining != secondsShown)
                {
                    secondsShown = remaining;
                    offerDetails.text = $"Watch to earn {AdCrystals} crystals\n{remaining}s remaining";
                }
                yield return null;
            }

            adRoutine = null;
            GrantCrystals(AdCrystals);
        }

        private void PreviewPurchase()
        {
            if (offerRoot.activeSelf)
            {
                return;
            }

            OpenOffer(buyCrystalsButton);
            offerTitle.text = "DEMO PURCHASE";
            offerDetails.text = $"{PackCrystals} crystals for $0.99\nSimulation only. No real charge.";
        }

        private void ConfirmPurchase()
        {
            if (confirmPurchaseButton.gameObject.activeInHierarchy)
            {
                PlayClick();
                GrantCrystals(PackCrystals);
            }
        }

        private void GrantCrystals(int amount)
        {
            sessionCrystals += amount;
            UpdateBalance();
            adProgress.gameObject.SetActive(false);
            confirmPurchaseButton.gameObject.SetActive(false);
            offerTitle.text = $"+{amount} CRYSTALS";
            offerDetails.text = $"Demo balance   {sessionCrystals:N0}\nAvailable this session";
            closeOfferLabel.text = "DONE";
            Select(closeOfferButton);
        }

        private void CloseOffer()
        {
            PlayClick();
            if (adRoutine != null)
            {
                StopCoroutine(adRoutine);
                adRoutine = null;
            }

            offerRoot.SetActive(false);
            menuControls.alpha = 1f;
            menuControls.interactable = true;
            Select(offerOpener);
        }

        private void StartExpedition()
        {
            PlayClick();
            Time.timeScale = 1f;
            paused = false;
            hasLiveRun = true;
            mainMenuRoot.SetActive(false);
            pauseRoot.SetActive(false);
            settingsRoot.SetActive(false);
            informationRoot.SetActive(false);
            catalogRoot.SetActive(false);
            gameplay.BeginNewExpedition();
        }

        private void ContinueRun()
        {
            if (!hasLiveRun)
            {
                return;
            }

            PlayClick();
            mainMenuRoot.SetActive(false);
            ResumeGame();
        }

        private void PauseGame()
        {
            if (paused || !gameplay.CanPause)
            {
                return;
            }

            PlayClick();
            paused = true;
            gameplay.SetPauseState(true);
            Time.timeScale = 0f;
            ShowRoot(pauseRoot);
            Select(resumeButton);
        }

        private void ResumeGame()
        {
            if (!paused && !mainMenuRoot.activeSelf)
            {
                return;
            }

            PlayClick();
            paused = false;
            Time.timeScale = 1f;
            pauseRoot.SetActive(false);
            mainMenuRoot.SetActive(false);
            gameplay.SetPauseState(false);
        }

        private void ReturnToMainMenu()
        {
            PlayClick();
            paused = true;
            gameplay.SetPauseState(true);
            Time.timeScale = 0f;
            pauseRoot.SetActive(false);
            ShowMainMenu(true);
        }

        private void ReturnToMainMenuFromResults()
        {
            PlayClick();
            gameplay.HideResultOverlay();
            ShowMainMenu(false);
        }

        private void ShowMainMenu(bool canContinue)
        {
            hasLiveRun = canContinue && gameplay.HasLiveExpedition;
            ShowRoot(mainMenuRoot);
            settingsRoot.SetActive(false);
            informationRoot.SetActive(false);
            catalogRoot.SetActive(false);
            continueButton.interactable = hasLiveRun;
            menuStatusText.text = hasLiveRun
                ? "EXPEDITION PAUSED IN MEMORY"
                : "NO SAVED EXPEDITION • CONTINUE UNAVAILABLE";
            Select(startButton);
        }

        private void OpenSanctuaryInformation()
        {
            PlayClick();
            informationTitle.text = "SANCTUARY";
            informationBody.text = "The Sanctuary progression systems belong to Phase 7 and are not installed in this build. No resources are banked or spent here.";
            ShowRoot(informationRoot);
            Select(informationCloseButton);
        }

        private void OpenEquipment()
        {
            PlayClick();
            catalogTitle.text = "EQUIPMENT";
            catalogBody.text = buildManager.GetEquipmentCatalogSummary();
            ShowRoot(catalogRoot);
            Select(catalogCloseButton);
        }

        private void OpenRelics()
        {
            PlayClick();
            catalogTitle.text = "RELIC COLLECTION";
            catalogBody.text = buildManager.GetRelicCatalogSummary();
            ShowRoot(catalogRoot);
            Select(catalogCloseButton);
        }

        private void OpenSettingsFromMenu()
        {
            settingsOpenedFromPause = false;
            OpenSettings();
        }

        private void OpenSettingsFromPause()
        {
            settingsOpenedFromPause = true;
            OpenSettings();
        }

        private void OpenSettings()
        {
            PlayClick();
            ShowRoot(settingsRoot);
            Select(settingsCloseButton);
        }

        private void CloseSettings()
        {
            PlayClick();
            settingsRoot.SetActive(false);
            Select(settingsOpenedFromPause ? pauseSettingsButton : settingsButton);
        }

        private void CloseInformation()
        {
            PlayClick();
            informationRoot.SetActive(false);
            Select(sanctuaryButton);
        }

        private void CloseCatalog()
        {
            PlayClick();
            catalogRoot.SetActive(false);
            Select(mainMenuRoot.activeSelf ? equipmentButton : pauseButton);
        }

        private void SetMasterVolume(float value)
        {
            PresentationPreferences.MasterVolume = value;
            gameAudio.ApplyVolumes();
        }

        private void SetMusicVolume(float value)
        {
            PresentationPreferences.MusicVolume = value;
            gameAudio.ApplyVolumes();
        }

        private void SetSfxVolume(float value)
        {
            PresentationPreferences.SfxVolume = value;
            gameAudio.ApplyVolumes();
        }

        private void SetReducedMotion(bool enabled)
        {
            PresentationPreferences.ReducedMotion = enabled;
        }

        private void SetHighContrast(bool enabled)
        {
            PresentationPreferences.HighContrast = enabled;
            gameplay.ApplyPresentationPreferences();
        }

        private void ShowRoot(GameObject root)
        {
            root.SetActive(true);
            CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
            if (canvasGroup == null || PresentationPreferences.ReducedMotion)
            {
                if (canvasGroup != null)
                {
                    canvasGroup.alpha = 1f;
                }

                return;
            }

            StartCoroutine(FadeIn(canvasGroup));
        }

        private static IEnumerator FadeIn(CanvasGroup canvasGroup)
        {
            canvasGroup.alpha = 0f;
            float elapsed = 0f;
            const float duration = 0.18f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            canvasGroup.alpha = 1f;
        }

        private void PlayClick()
        {
            gameAudio.PlayUiClick();
        }

        private static void Select(Button button)
        {
            if (EventSystem.current != null && button != null && button.gameObject.activeInHierarchy && button.interactable)
            {
                EventSystem.current.SetSelectedGameObject(button.gameObject);
            }
        }
    }
}
