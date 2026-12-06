using System;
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
        private enum PortraitAction
        {
            Idle,
            Telegraph,
            Attack,
            Hit,
            Interrupt,
            Death
        }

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
        private int lastMovesRemaining;
        private PortraitVisual visual;
        private EnemyPortraitMotion motion;
        private Animation portraitAnimation;
        private PortraitPose currentPose;
        private PortraitPose actionStart;
        private PortraitAction portraitAction;
        private Color actionAccent;
        private float actionDuration;
        private float actionProgress;
        private bool playingClip;
        private bool telegraphQueued;
        private Action previousHandler;
        private Action nextHandler;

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
            if (visual == null || currentDefinition == null)
            {
                return;
            }

            if (playingClip)
            {
                if (PresentationPreferences.ReducedMotion)
                {
                    StopClip();
                }
                else if (portraitAnimation.isPlaying)
                {
                    return;
                }
                else
                {
                    StopClip();
                    FinishAction();
                }
            }

            PortraitPose idle = motion.Idle(Time.time);
            if (portraitAction == PortraitAction.Idle)
            {
                if (!TryPlayClip(currentDefinition.IdleAnimation, WrapMode.Loop))
                {
                    currentPose = idle;
                    visual.Apply(currentPose, visual.BaseColor);
                }

                return;
            }

            float duration = Mathf.Max(0.08f, PresentationPreferences.MotionDuration(actionDuration));
            actionProgress = Mathf.Clamp01(actionProgress + Time.deltaTime / duration);
            RenderAction(idle);
            if (actionProgress >= 1f)
            {
                FinishAction();
            }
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
            motion = EnemyPortraitMotion.ForEnemy(currentDefinition.EnemyId);
            visual.Bind(currentDefinition.Portrait, currentDefinition.PortraitTint);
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
            if (currentDefinition != null &&
                (!ReferenceEquals(lastTelegraphedAttack, attack) ||
                 (intent.MovesRemaining == 1 && lastMovesRemaining != 1)))
            {
                if (portraitAction == PortraitAction.Idle || portraitAction == PortraitAction.Telegraph)
                {
                    PlayTelegraph(attack);
                }
                else if (portraitAction != PortraitAction.Death)
                {
                    telegraphQueued = true;
                }
            }

            lastTelegraphedAttack = attack;
            lastMovesRemaining = intent.MovesRemaining;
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
            if (currentDefinition != null && portraitAction != PortraitAction.Death)
            {
                StartAction(PortraitAction.Hit, currentDefinition.HitAnimation,
                    new Color(1f, 0.58f, 0.49f), 0.22f + motion.AttackDuration * 0.1f);
            }
        }

        public void PlayAttack()
        {
            if (currentDefinition != null && portraitAction != PortraitAction.Death)
            {
                Color attackAccent = lastTelegraphedAttack != null
                    ? GetTelegraphColor(lastTelegraphedAttack.AttackKind)
                    : Color.white;
                lastMovesRemaining = 0;
                StartAction(PortraitAction.Attack, currentDefinition.AttackAnimation, attackAccent, motion.AttackDuration);
            }
        }

        public void PlayInterrupt()
        {
            if (currentDefinition != null && portraitAction != PortraitAction.Death)
            {
                lastMovesRemaining = 0;
                StartAction(PortraitAction.Interrupt, currentDefinition.InterruptAnimation,
                    new Color(0.43f, 0.88f, 1f), 0.40f + motion.AttackDuration * 0.1f);
            }
        }

        public void PlayDeath()
        {
            if (currentDefinition == null || portraitAction == PortraitAction.Death)
            {
                return;
            }

            telegraphQueued = false;
            StartAction(PortraitAction.Death, currentDefinition.DeathAnimation,
                new Color(0.25f, 0.18f, 0.32f), 0.35f + motion.AttackDuration * 0.27f);
        }

        public void ResetPresentation()
        {
            StopClip();
            portraitAction = PortraitAction.Idle;
            actionProgress = 0f;
            currentPose = default;
            telegraphQueued = false;
            lastTelegraphedAttack = null;
            lastMovesRemaining = 0;
            visual?.Restore();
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
            if (portraitImage == null || visual != null)
            {
                return;
            }

            visual = new PortraitVisual(portraitImage);
            portraitAnimation = portraitImage.GetComponent<Animation>();
        }

        private void PlayTelegraph(EnemyAttackDefinition attack)
        {
            telegraphQueued = false;
            StartAction(PortraitAction.Telegraph, currentDefinition.TelegraphAnimation,
                GetTelegraphColor(attack.AttackKind), 0.26f + motion.AttackDuration * 0.35f);
        }

        private void StartAction(PortraitAction action, AnimationClip clip, Color accent, float duration)
        {
            StopClip();
            portraitAction = action;
            actionStart = currentPose;
            actionAccent = accent;
            actionDuration = duration;
            actionProgress = 0f;
            TryPlayClip(clip, WrapMode.Once);
        }

        private bool TryPlayClip(AnimationClip clip, WrapMode wrapMode)
        {
            if (PresentationPreferences.ReducedMotion || clip == null || !clip.legacy || portraitAnimation == null)
            {
                return false;
            }

            if (portraitAnimation.GetClip(clip.name) == null)
            {
                portraitAnimation.AddClip(clip, clip.name);
            }

            portraitAnimation[clip.name].wrapMode = wrapMode;
            playingClip = portraitAnimation.Play(clip.name);
            return playingClip;
        }

        private void StopClip()
        {
            if (!playingClip)
            {
                return;
            }

            playingClip = false;
            portraitAnimation.Stop();
            currentPose = default;
            visual.Restore();
        }

        private void FinishAction()
        {
            if (portraitAction == PortraitAction.Death)
            {
                actionProgress = 1f;
                return;
            }

            portraitAction = PortraitAction.Idle;
            if (telegraphQueued)
            {
                PlayTelegraph(lastTelegraphedAttack);
            }
        }

        private void RenderAction(PortraitPose idle)
        {
            float progress = actionProgress;
            float flash = Mathf.Sin(progress * Mathf.PI);
            Color color = visual.BaseColor;

            switch (portraitAction)
            {
                case PortraitAction.Telegraph:
                    currentPose = motion.Telegraph(actionStart, idle, progress);
                    color = Color.Lerp(color, actionAccent, flash * 0.38f);
                    break;
                case PortraitAction.Attack:
                    currentPose = motion.Attack(actionStart, idle, progress);
                    color = Color.Lerp(color, actionAccent, flash * 0.47f);
                    break;
                case PortraitAction.Hit:
                    currentPose = motion.Hit(actionStart, idle, progress);
                    color = Color.Lerp(color, actionAccent, Mathf.Sin(Mathf.Pow(progress, 0.55f) * Mathf.PI) * 0.76f);
                    break;
                case PortraitAction.Interrupt:
                    currentPose = motion.Interrupt(actionStart, idle, progress);
                    color = Color.Lerp(color, actionAccent, flash * 0.72f);
                    break;
                case PortraitAction.Death:
                    currentPose = motion.Death(actionStart, progress);
                    color = Color.Lerp(color, actionAccent, progress * 0.76f);
                    color.a = visual.BaseColor.a * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.99f, progress)));
                    break;
            }

            visual.Apply(currentPose, color);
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
