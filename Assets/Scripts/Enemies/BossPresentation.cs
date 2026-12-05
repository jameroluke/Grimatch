using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Grimatch
{
    public sealed class BossPresentation : MonoBehaviour
    {
        [Header("Boss HUD")]
        [SerializeField] private GameObject bossHudRoot;
        [SerializeField] private TMP_Text bossNameText;
        [SerializeField] private TMP_Text phaseText;
        [SerializeField] private TMP_Text bossHealthText;
        [SerializeField] private Image bossHealthFill;
        [SerializeField] private Image bossHealthFrame;

        [Header("Introduction")]
        [SerializeField] private GameObject introductionRoot;
        [SerializeField] private CanvasGroup introductionCanvasGroup;
        [SerializeField] private TMP_Text introductionNameText;
        [SerializeField] private TMP_Text introductionSubtitleText;
        [SerializeField] private TMP_Text introductionMechanicText;

        [Header("Transition Banner")]
        [SerializeField] private GameObject transitionRoot;
        [SerializeField] private CanvasGroup transitionCanvasGroup;
        [SerializeField] private Image transitionBackground;
        [SerializeField] private TMP_Text transitionTitleText;
        [SerializeField] private TMP_Text transitionPhaseText;

        [Header("Special Attack")]
        [SerializeField] private GameObject specialRoot;
        [SerializeField] private CanvasGroup specialCanvasGroup;
        [SerializeField] private Image specialFlash;
        [SerializeField] private TMP_Text specialNameText;
        [SerializeField] private TMP_Text specialDetailText;

        private Coroutine specialRoutine;

        public bool IsConfigured =>
            bossHudRoot != null &&
            bossNameText != null &&
            phaseText != null &&
            bossHealthText != null &&
            bossHealthFill != null &&
            bossHealthFrame != null &&
            introductionRoot != null &&
            introductionCanvasGroup != null &&
            introductionNameText != null &&
            introductionSubtitleText != null &&
            introductionMechanicText != null &&
            transitionRoot != null &&
            transitionCanvasGroup != null &&
            transitionBackground != null &&
            transitionTitleText != null &&
            transitionPhaseText != null &&
            specialRoot != null &&
            specialCanvasGroup != null &&
            specialFlash != null &&
            specialNameText != null &&
            specialDetailText != null;

        public void ResetPresentation()
        {
            StopAllCoroutines();
            specialRoutine = null;
            bossHudRoot.SetActive(false);
            HideCanvas(introductionRoot, introductionCanvasGroup);
            HideCanvas(transitionRoot, transitionCanvasGroup);
            specialCanvasGroup.blocksRaycasts = false;
            specialCanvasGroup.interactable = false;
            HideCanvas(specialRoot, specialCanvasGroup);
        }

        public void Bind(EnemyState state)
        {
            ResetPresentation();
            bossHudRoot.SetActive(true);
            Refresh(state);
        }

        public void Refresh(EnemyState state)
        {
            if (state == null || !state.IsBoss)
            {
                return;
            }

            BossPhaseDefinition phase = state.ActivePhase;
            bossNameText.text = state.Definition.DisplayName.ToUpperInvariant();
            phaseText.text = $"PHASE {state.ActivePhaseIndex + 1}  •  {phase.DisplayName.ToUpperInvariant()}";
            phaseText.color = phase.AccentColor;
            bossHealthText.text = $"{state.CurrentHealth} / {state.MaximumHealth}";
            bossHealthFill.fillAmount = state.MaximumHealth > 0
                ? Mathf.Clamp01((float)state.CurrentHealth / state.MaximumHealth)
                : 0f;
            bossHealthFill.color = phase.AccentColor;
            bossHealthFrame.color = Color.Lerp(new Color(0.08f, 0.09f, 0.13f, 1f), phase.AccentColor, 0.22f);
        }

        public IEnumerator PlayIntroduction(EnemyState state)
        {
            introductionNameText.text = state.Definition.DisplayName.ToUpperInvariant();
            introductionSubtitleText.text = state.Definition.Archetype.ToUpperInvariant();
            introductionMechanicText.text = state.Definition.BossIntroduction;
            yield return AnimateCanvas(introductionRoot, introductionCanvasGroup, 0.28f, 1.05f, 0.32f);
        }

        public IEnumerator PlayPhaseTransition(BossPhaseDefinition phase)
        {
            transitionTitleText.text = phase.TransitionMessage.ToUpperInvariant();
            transitionPhaseText.text = $"PHASE {(int)phase.PhaseId + 1}  •  {phase.DisplayName.ToUpperInvariant()}";
            transitionPhaseText.color = phase.AccentColor;
            transitionBackground.color = Color.Lerp(new Color(0.06f, 0.07f, 0.11f, 0.95f), phase.AccentColor, 0.2f);
            yield return AnimateCanvas(transitionRoot, transitionCanvasGroup, 0.2f, 0.9f, 0.28f);
        }

        public void ShowSpecialAttack(EnemyTurnResult turn)
        {
            if (!turn.Executed || turn.Attack == null)
            {
                return;
            }

            if (specialRoutine != null)
            {
                StopCoroutine(specialRoutine);
            }

            specialNameText.text = turn.Attack.AttackName.ToUpperInvariant();
            specialDetailText.text = turn.Attack.Description;
            specialRoutine = StartCoroutine(AnimateSpecial(turn.Attack.AttackKind));
        }

        public IEnumerator PlayVictory(EnemyDefinition definition)
        {
            transitionTitleText.text = "THE HOLLOW KNIGHT FALLS";
            transitionPhaseText.text = definition.BossVictoryMessage.ToUpperInvariant();
            transitionPhaseText.color = new Color(1f, 0.78f, 0.22f, 1f);
            transitionBackground.color = new Color(0.16f, 0.12f, 0.05f, 0.96f);
            yield return AnimateCanvas(transitionRoot, transitionCanvasGroup, 0.2f, 1.0f, 0.35f);
        }

        public IEnumerator PlayDefeat(EnemyDefinition definition)
        {
            transitionTitleText.text = "THE WARDEN ENDURES";
            transitionPhaseText.text = definition.BossDefeatMessage.ToUpperInvariant();
            transitionPhaseText.color = new Color(0.86f, 0.2f, 0.24f, 1f);
            transitionBackground.color = new Color(0.14f, 0.03f, 0.05f, 0.96f);
            yield return AnimateCanvas(transitionRoot, transitionCanvasGroup, 0.2f, 0.9f, 0.32f);
        }

        private IEnumerator AnimateSpecial(EnemyAttackKind kind)
        {
            specialRoot.SetActive(true);
            specialCanvasGroup.alpha = 0f;
            Color color = kind == EnemyAttackKind.Magical
                ? new Color(0.58f, 0.3f, 0.9f, 1f)
                : kind == EnemyAttackKind.Special
                    ? new Color(0.78f, 0.15f, 0.35f, 1f)
                    : new Color(0.86f, 0.2f, 0.24f, 1f);
            specialFlash.color = new Color(color.r, color.g, color.b, 0f);

            float elapsed = 0f;
            while (elapsed < 0.18f)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / 0.18f);
                specialCanvasGroup.alpha = progress;
                Color flash = specialFlash.color;
                flash.a = progress * 0.28f;
                specialFlash.color = flash;
                yield return null;
            }

            yield return new WaitForSeconds(0.42f);
            elapsed = 0f;
            while (elapsed < 0.24f)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / 0.24f);
                specialCanvasGroup.alpha = 1f - progress;
                Color flash = specialFlash.color;
                flash.a = (1f - progress) * 0.28f;
                specialFlash.color = flash;
                yield return null;
            }

            HideCanvas(specialRoot, specialCanvasGroup);
            specialRoutine = null;
        }

        private static IEnumerator AnimateCanvas(
            GameObject root,
            CanvasGroup canvasGroup,
            float fadeIn,
            float hold,
            float fadeOut)
        {
            fadeIn = Mathf.Max(0.04f, PresentationPreferences.MotionDuration(fadeIn));
            hold = PresentationPreferences.ReducedMotion ? Mathf.Min(hold, 0.15f) : hold;
            fadeOut = Mathf.Max(0.04f, PresentationPreferences.MotionDuration(fadeOut));
            root.SetActive(true);
            canvasGroup.alpha = 0f;
            float elapsed = 0f;
            while (elapsed < fadeIn)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = Mathf.Clamp01(elapsed / fadeIn);
                yield return null;
            }

            canvasGroup.alpha = 1f;
            yield return new WaitForSeconds(hold);
            elapsed = 0f;
            while (elapsed < fadeOut)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeOut);
                yield return null;
            }

            HideCanvas(root, canvasGroup);
        }

        private static void HideCanvas(GameObject root, CanvasGroup canvasGroup)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }

            if (root != null)
            {
                root.SetActive(false);
            }
        }
    }
}
