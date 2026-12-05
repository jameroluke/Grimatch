using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Grimatch
{
    /// <summary>
    /// Owns authored enemy UI and transient animation. It does not mutate combat state.
    /// </summary>
    public sealed class EnemyPresentation : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private Image portraitImage;
        [SerializeField] private TMP_Text enemyTypeText;
        [SerializeField] private TMP_Text enemyNameText;
        [SerializeField] private TMP_Text intentText;
        [SerializeField] private TMP_Text weaknessText;

        [Header("Health and Intent")]
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private Image healthFill;
        [SerializeField] private TMP_Text cooldownText;
        [SerializeField] private Image cooldownFill;
        [SerializeField] private Image telegraphPanel;
        [SerializeField] private TMP_Text telegraphIcon;
        [SerializeField] private TMP_Text telegraphText;

        [Header("Roster")]
        [SerializeField] private Button previousEnemyButton;
        [SerializeField] private Button nextEnemyButton;
        [SerializeField] private TMP_Text rosterText;

        private EnemyDefinition currentDefinition;
        private EnemyAttackDefinition lastTelegraphedAttack;
        private RectTransform portraitRect;
        private Animation portraitAnimation;
        private Vector2 authoredPortraitPosition;
        private Vector3 authoredPortraitScale;
        private Color authoredPortraitColor;
        private Coroutine actionRoutine;
        private Coroutine telegraphRoutine;
        private Action previousHandler;
        private Action nextHandler;
        private bool defeated;

        public bool IsConfigured =>
            portraitImage != null &&
            enemyTypeText != null &&
            enemyNameText != null &&
            intentText != null &&
            weaknessText != null &&
            healthText != null &&
            healthFill != null &&
            cooldownText != null &&
            cooldownFill != null &&
            telegraphPanel != null &&
            telegraphIcon != null &&
            telegraphText != null &&
            previousEnemyButton != null &&
            nextEnemyButton != null &&
            rosterText != null;

        private void Awake()
        {
            CachePortraitState();
        }

        private void Update()
        {
            if (portraitRect == null ||
                currentDefinition == null ||
                defeated ||
                actionRoutine != null ||
                (portraitAnimation != null && portraitAnimation.isPlaying))
            {
                return;
            }

            if (PresentationPreferences.ReducedMotion)
            {
                portraitRect.localScale = authoredPortraitScale;
                return;
            }

            float idlePulse = 1f + Mathf.Sin(Time.time * 2.2f) * 0.015f;
            portraitRect.localScale = authoredPortraitScale * idlePulse;
        }

        public void SetNavigationHandlers(Action onPrevious, Action onNext)
        {
            RemoveNavigationHandlers();
            previousHandler = onPrevious;
            nextHandler = onNext;
            previousEnemyButton.onClick.AddListener(HandlePrevious);
            nextEnemyButton.onClick.AddListener(HandleNext);
        }

        public void RemoveNavigationHandlers()
        {
            if (previousEnemyButton != null)
            {
                previousEnemyButton.onClick.RemoveListener(HandlePrevious);
            }

            if (nextEnemyButton != null)
            {
                nextEnemyButton.onClick.RemoveListener(HandleNext);
            }

            previousHandler = null;
            nextHandler = null;
        }

        public void Bind(EnemyState state, int rosterIndex, int rosterCount, int activeCurseCount)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            CachePortraitState();
            ResetPresentation();
            currentDefinition = state.Definition;
            portraitImage.sprite = currentDefinition.Portrait;
            portraitImage.color = currentDefinition.PortraitTint;
            authoredPortraitColor = currentDefinition.PortraitTint;
            enemyTypeText.text = currentDefinition.Archetype.ToUpperInvariant();
            enemyNameText.text = currentDefinition.DisplayName.ToUpperInvariant();
            weaknessText.text = state.IsBoss ? state.ActivePhase.StrategyHint : currentDefinition.StrategyHint;
            rosterText.text = $"{rosterIndex + 1} / {Mathf.Max(1, rosterCount)}";
            SetBossMode(state.IsBoss);
            RefreshState(state, activeCurseCount);
        }

        public void RefreshState(EnemyState state, int activeCurseCount)
        {
            if (state == null)
            {
                return;
            }

            if (state.IsBoss)
            {
                weaknessText.text = state.ActivePhase.StrategyHint;
            }

            healthText.text = $"{state.Definition.DisplayName.ToUpperInvariant()}  {state.CurrentHealth} / {state.MaximumHealth}";
            healthFill.fillAmount = state.MaximumHealth > 0
                ? Mathf.Clamp01((float)state.CurrentHealth / state.MaximumHealth)
                : 0f;
            ShowIntent(state.GetCurrentIntent(activeCurseCount));
        }

        public void ShowIntent(EnemyIntent intent)
        {
            EnemyAttackDefinition attack = intent.Attack;
            if (!ReferenceEquals(lastTelegraphedAttack, attack))
            {
                lastTelegraphedAttack = attack;
                if (portraitAnimation != null && portraitAnimation.isPlaying)
                {
                    if (telegraphRoutine != null)
                    {
                        StopCoroutine(telegraphRoutine);
                    }

                    telegraphRoutine = StartCoroutine(PlayTelegraphAfterCurrentAnimation(attack));
                }
                else
                {
                    TryPlayClip(currentDefinition != null ? currentDefinition.TelegraphAnimation : null);
                }
            }

            Color telegraphColor = GetTelegraphColor(attack.AttackKind);
            telegraphPanel.color = new Color(telegraphColor.r, telegraphColor.g, telegraphColor.b, 0.9f);
            telegraphIcon.text = GetTelegraphIcon(attack.AttackKind);
            telegraphText.text = $"{attack.AttackKind.ToString().ToUpperInvariant()}  •  {attack.AttackName.ToUpperInvariant()}";

            string interruptText = attack.Interruptible
                ? $"  •  INTERRUPT: {attack.InterruptCategory.ToString().ToUpperInvariant()} {attack.InterruptMatchSize}+"
                : string.Empty;
            intentText.text = $"IN {intent.MovesRemaining} MOVE{(intent.MovesRemaining == 1 ? string.Empty : "S")}{interruptText}";
            cooldownText.text = GetEffectText(intent);
            cooldownFill.color = telegraphColor;
            cooldownFill.fillAmount = intent.TotalMoves > 0
                ? Mathf.Clamp01(1f - (float)intent.MovesRemaining / intent.TotalMoves)
                : 1f;
        }

        public void SetBossMode(bool bossMode)
        {
            previousEnemyButton.gameObject.SetActive(!bossMode);
            nextEnemyButton.gameObject.SetActive(!bossMode);
            rosterText.gameObject.SetActive(!bossMode);
            healthFill.transform.parent.gameObject.SetActive(!bossMode);
        }

        public void SetSelectionInteractable(bool interactable)
        {
            previousEnemyButton.interactable = interactable;
            nextEnemyButton.interactable = interactable;
        }

        public void PlayHit()
        {
            if (!TryPlayClip(currentDefinition != null ? currentDefinition.HitAnimation : null))
            {
                StartAction(AnimateHit());
            }
        }

        public void PlayAttack()
        {
            if (!TryPlayClip(currentDefinition != null ? currentDefinition.AttackAnimation : null))
            {
                StartAction(AnimateAttack());
            }
        }

        public void PlayInterrupt()
        {
            if (!TryPlayClip(currentDefinition != null ? currentDefinition.InterruptAnimation : null))
            {
                StartAction(AnimateInterrupt());
            }
        }

        public void PlayDeath()
        {
            defeated = true;
            lastTelegraphedAttack = null;
            if (telegraphRoutine != null)
            {
                StopCoroutine(telegraphRoutine);
                telegraphRoutine = null;
            }

            if (!TryPlayClip(currentDefinition != null ? currentDefinition.DeathAnimation : null))
            {
                StartAction(AnimateDeath());
            }
        }

        public void ResetPresentation()
        {
            StopAllCoroutines();
            actionRoutine = null;
            telegraphRoutine = null;
            lastTelegraphedAttack = null;
            defeated = false;
            RestorePortraitState();
        }

        private void HandlePrevious()
        {
            previousHandler?.Invoke();
        }

        private void HandleNext()
        {
            nextHandler?.Invoke();
        }

        private void CachePortraitState()
        {
            if (portraitImage == null || portraitRect != null)
            {
                return;
            }

            portraitRect = portraitImage.rectTransform;
            portraitAnimation = portraitImage.GetComponent<Animation>();
            authoredPortraitPosition = portraitRect.anchoredPosition;
            authoredPortraitScale = portraitRect.localScale;
            authoredPortraitColor = portraitImage.color;
        }

        private void RestorePortraitState()
        {
            if (portraitRect == null || portraitImage == null)
            {
                return;
            }

            portraitRect.anchoredPosition = authoredPortraitPosition;
            portraitRect.localScale = authoredPortraitScale;
            portraitRect.localRotation = Quaternion.identity;
            Color color = currentDefinition != null ? currentDefinition.PortraitTint : authoredPortraitColor;
            color.a = 1f;
            portraitImage.color = color;
        }

        private bool TryPlayClip(AnimationClip clip)
        {
            if (PresentationPreferences.ReducedMotion || clip == null || portraitAnimation == null || !clip.legacy)
            {
                return false;
            }

            string clipName = clip.name;
            if (portraitAnimation.GetClip(clipName) == null)
            {
                portraitAnimation.AddClip(clip, clipName);
            }

            portraitAnimation.Play(clipName);
            return true;
        }

        private IEnumerator PlayTelegraphAfterCurrentAnimation(EnemyAttackDefinition attack)
        {
            while (portraitAnimation != null && portraitAnimation.isPlaying)
            {
                yield return null;
            }

            if (!defeated && ReferenceEquals(lastTelegraphedAttack, attack))
            {
                TryPlayClip(currentDefinition != null ? currentDefinition.TelegraphAnimation : null);
            }

            telegraphRoutine = null;
        }

        private void StartAction(IEnumerator routine)
        {
            if (actionRoutine != null)
            {
                StopCoroutine(actionRoutine);
            }

            RestorePortraitState();
            actionRoutine = StartCoroutine(routine);
        }

        private IEnumerator AnimateHit()
        {
            float duration = Mathf.Max(0.04f, PresentationPreferences.MotionDuration(0.22f));
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                portraitRect.anchoredPosition = authoredPortraitPosition + Vector2.right * Mathf.Sin(progress * Mathf.PI * 6f) * 9f;
                portraitImage.color = Color.Lerp(authoredPortraitColor, Color.white, Mathf.Sin(progress * Mathf.PI) * 0.8f);
                yield return null;
            }

            RestorePortraitState();
            actionRoutine = null;
        }

        private IEnumerator AnimateAttack()
        {
            float duration = Mathf.Max(0.04f, PresentationPreferences.MotionDuration(0.34f));
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float lunge = Mathf.Sin(progress * Mathf.PI);
                portraitRect.anchoredPosition = authoredPortraitPosition + Vector2.right * 24f * lunge;
                portraitRect.localScale = authoredPortraitScale * (1f + lunge * 0.08f);
                yield return null;
            }

            RestorePortraitState();
            actionRoutine = null;
        }

        private IEnumerator AnimateInterrupt()
        {
            float duration = Mathf.Max(0.04f, PresentationPreferences.MotionDuration(0.38f));
            float elapsed = 0f;
            Color interruptColor = new Color(0.35f, 0.88f, 1f, 1f);
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float pulse = Mathf.Sin(progress * Mathf.PI);
                portraitRect.localScale = authoredPortraitScale * (1f + pulse * 0.16f);
                portraitImage.color = Color.Lerp(authoredPortraitColor, interruptColor, pulse);
                yield return null;
            }

            RestorePortraitState();
            actionRoutine = null;
        }

        private IEnumerator AnimateDeath()
        {
            float duration = Mathf.Max(0.04f, PresentationPreferences.MotionDuration(0.55f));
            float elapsed = 0f;
            Color startColor = authoredPortraitColor;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                portraitRect.localScale = Vector3.Lerp(authoredPortraitScale, authoredPortraitScale * 0.75f, progress);
                portraitRect.localRotation = Quaternion.Euler(0f, 0f, -12f * progress);
                Color color = Color.Lerp(startColor, new Color(0.12f, 0.12f, 0.16f, 0f), progress);
                portraitImage.color = color;
                yield return null;
            }

            actionRoutine = null;
        }

        private static Color GetTelegraphColor(EnemyAttackKind attackKind)
        {
            switch (attackKind)
            {
                case EnemyAttackKind.Physical:
                    return new Color(0.86f, 0.2f, 0.24f, 1f);
                case EnemyAttackKind.Magical:
                    return new Color(0.58f, 0.3f, 0.9f, 1f);
                default:
                    return new Color(0.14f, 0.12f, 0.18f, 1f);
            }
        }

        private static string GetTelegraphIcon(EnemyAttackKind attackKind)
        {
            switch (attackKind)
            {
                case EnemyAttackKind.Physical:
                    return "!";
                case EnemyAttackKind.Magical:
                    return "ARC";
                default:
                    return "SKULL";
            }
        }

        private static string GetEffectText(EnemyIntent intent)
        {
            switch (intent.Attack.AbilityType)
            {
                case EnemyAbilityType.ApplyCurse:
                    return $"CURSE {intent.Attack.CurseCount} TILES";
                case EnemyAbilityType.CurseBurst:
                    return $"{intent.ExpectedDamage} DAMAGE • CURSES EMPOWER IT";
                default:
                    return $"{intent.ExpectedDamage} DAMAGE";
            }
        }
    }
}
