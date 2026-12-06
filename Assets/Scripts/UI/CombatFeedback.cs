using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Grimatch
{
    public sealed class CombatFeedback : MonoBehaviour
    {
        [Header("Meters")]
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private Image comboFill;
        [SerializeField] private TMP_Text lanternText;
        [SerializeField] private Image lanternFill;

        [Header("Notifications")]
        [SerializeField] private TMP_Text boardTitle;
        [SerializeField] private TMP_Text comboNotificationText;
        [SerializeField] private TMP_Text cascadeNotificationText;
        [SerializeField] private TMP_Text specialNotificationText;
        [Tooltip("Order the enemy-side slots first and the player-side slots second.")]
        [SerializeField] private TMP_Text[] damageNumberSlots;
        [SerializeField] private Image powerfulAttackFlash;

        private Coroutine comboNotificationRoutine;
        private Coroutine cascadeNotificationRoutine;
        private Coroutine specialNotificationRoutine;
        private Coroutine flashRoutine;
        private Coroutine[] damageRoutines;
        private int nextEnemyDamageSlot;
        private int nextPlayerDamageSlot;
        private readonly Dictionary<TMP_Text, (Vector2 Position, Vector3 Scale)> authoredTextTransforms =
            new Dictionary<TMP_Text, (Vector2, Vector3)>();

        public bool IsConfigured =>
            comboText != null &&
            comboFill != null &&
            lanternText != null &&
            lanternFill != null &&
            comboNotificationText != null &&
            cascadeNotificationText != null &&
            specialNotificationText != null &&
            damageNumberSlots != null &&
            damageNumberSlots.Length > 0 &&
            powerfulAttackFlash != null;

        private void Awake()
        {
            damageRoutines = new Coroutine[damageNumberSlots != null ? damageNumberSlots.Length : 0];
            CacheAuthoredTextTransform(comboNotificationText);
            CacheAuthoredTextTransform(cascadeNotificationText);
            CacheAuthoredTextTransform(specialNotificationText);
            if (damageNumberSlots != null)
            {
                for (int index = 0; index < damageNumberSlots.Length; index++)
                {
                    CacheAuthoredTextTransform(damageNumberSlots[index]);
                }
            }

            ResetFeedback();
        }

        public void ResetFeedback()
        {
            StopAllCoroutines();
            comboNotificationRoutine = null;
            cascadeNotificationRoutine = null;
            specialNotificationRoutine = null;
            flashRoutine = null;
            nextEnemyDamageSlot = 0;
            nextPlayerDamageSlot = 0;
            if (damageRoutines != null)
            {
                System.Array.Clear(damageRoutines, 0, damageRoutines.Length);
            }

            HideText(comboNotificationText);
            HideText(cascadeNotificationText);
            HideText(specialNotificationText);
            if (boardTitle != null)
            {
                boardTitle.enabled = true;
            }

            if (damageNumberSlots != null)
            {
                for (int index = 0; index < damageNumberSlots.Length; index++)
                {
                    HideText(damageNumberSlots[index]);
                }
            }

            if (powerfulAttackFlash != null)
            {
                Color color = powerfulAttackFlash.color;
                color.a = 0f;
                powerfulAttackFlash.color = color;
                powerfulAttackFlash.raycastTarget = false;
            }
        }

        public void UpdateMeters(ComboState combo, CombatState combat, PhaseTwoSettings settings)
        {
            if (combo == null || combat == null || settings == null)
            {
                return;
            }

            ComboBonusTier bonus = settings.GetComboBonus(combo.Meter);
            comboText.text = combo.MatchCount > 0
                ? $"COMBO x{combo.MatchCount}  •  {bonus.Label}"
                : "COMBO  •  READY";
            comboFill.fillAmount = Mathf.Clamp01(combo.Meter / settings.MaximumComboMeter);

            lanternText.text = $"LANTERN  {combat.LanternEnergy} / {combat.LanternMaxEnergy}";
            lanternFill.fillAmount = combat.LanternMaxEnergy > 0
                ? Mathf.Clamp01((float)combat.LanternEnergy / combat.LanternMaxEnergy)
                : 0f;
        }

        public void UpdateComboDecay(float meter, float maximumMeter)
        {
            comboText.text = "COMBO  •  READY";
            comboFill.fillAmount = maximumMeter > 0f ? Mathf.Clamp01(meter / maximumMeter) : 0f;
        }

        public void ShowCombo(int count, ComboBonusTier bonus, float duration)
        {
            if (count <= 0)
            {
                return;
            }

            string message = count == 1 ? "COMBO START!" : $"COMBO x{count}  {bonus.Label}";
            RestartTextRoutine(
                ref comboNotificationRoutine,
                comboNotificationText,
                message,
                new Color(1f, 0.78f, 0.22f, 1f),
                duration,
                1.2f);
        }

        public void ShowCascade(int cascadeStep, float duration)
        {
            if (cascadeStep <= 1)
            {
                return;
            }

            RestartTextRoutine(
                ref cascadeNotificationRoutine,
                cascadeNotificationText,
                $"CASCADE x{cascadeStep}!",
                new Color(0.45f, 0.88f, 1f, 1f),
                duration,
                1.3f);
        }

        public void ShowSpecial(SpecialTileType specialType, Color color, float duration)
        {
            RestartTextRoutine(
                ref specialNotificationRoutine,
                specialNotificationText,
                $"{specialType.ToString().ToUpperInvariant()}!",
                color,
                duration,
                1.25f);
        }

        public void ShowMatchEffect(MatchEffectResult result, float duration)
        {
            if (result.AppliedValue <= 0)
            {
                return;
            }

            bool targetsEnemy = result.Target == MatchEffectTarget.Enemy;
            string amount = targetsEnemy ? $"-{result.AppliedValue}" : $"+{result.AppliedValue}";
            string suffix;
            switch (result.Category)
            {
                case TileCategory.Shield:
                    suffix = " ARMOR";
                    break;
                case TileCategory.Food:
                    suffix = " HP";
                    break;
                case TileCategory.Gold:
                    suffix = " GOLD";
                    break;
                default:
                    suffix = result.Critical ? " CRIT" : string.Empty;
                    break;
            }

            ShowDamageText(
                targetsEnemy,
                amount + suffix,
                GetCategoryColor(result.Category),
                duration,
                result.Critical ? 1.36f : 1.16f);
        }

        public void ShowIncomingDamage(EnemyAttackResult result, EnemyAttackKind attackKind, float duration)
        {
            if (result.HealthDamage <= 0 && result.AbsorbedDamage <= 0)
            {
                return;
            }

            if (result.HealthDamage <= 0)
            {
                ShowDamageText(false, $"BLOCK {result.AbsorbedDamage}", GetCategoryColor(TileCategory.Shield), duration, 1.14f);
                return;
            }

            Color color = attackKind == EnemyAttackKind.Magical
                ? new Color(0.88f, 0.63f, 1f, 1f)
                : new Color(1f, 0.43f, 0.39f, 1f);
            ShowDamageText(false, $"-{result.HealthDamage}", color, duration, 1.25f);
        }

        private void ShowDamageText(bool targetsEnemy, string message, Color color, float duration, float scale)
        {
            if (damageNumberSlots == null || damageNumberSlots.Length == 0)
            {
                return;
            }

            int enemySlotCount = (damageNumberSlots.Length + 1) / 2;
            int slotIndex;
            if (targetsEnemy || damageNumberSlots.Length == 1)
            {
                slotIndex = nextEnemyDamageSlot;
                nextEnemyDamageSlot = (nextEnemyDamageSlot + 1) % enemySlotCount;
            }
            else
            {
                slotIndex = enemySlotCount + nextPlayerDamageSlot;
                nextPlayerDamageSlot = (nextPlayerDamageSlot + 1) % (damageNumberSlots.Length - enemySlotCount);
            }

            RestartTextRoutine(ref damageRoutines[slotIndex], damageNumberSlots[slotIndex], message, color, duration, scale, 50f);
        }

        public void ShowPowerfulAttack(Color color, float duration)
        {
            if (powerfulAttackFlash == null)
            {
                return;
            }

            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
            }

            flashRoutine = StartCoroutine(AnimateFlash(color, duration));
        }

        private void RestartTextRoutine(
            ref Coroutine routine,
            TMP_Text label,
            string message,
            Color color,
            float duration,
            float scale,
            float rise = 6f)
        {
            if (label == null)
            {
                return;
            }

            if (routine != null)
            {
                StopCoroutine(routine);
            }

            CacheAuthoredTextTransform(label);
            RestoreAuthoredTextTransform(label);
            routine = StartCoroutine(AnimateText(label, message, color, duration, scale, rise));
        }

        private static Color GetCategoryColor(TileCategory category)
        {
            switch (category)
            {
                case TileCategory.Sword:
                    return new Color(1f, 0.35f, 0.3f, 1f);
                case TileCategory.Shield:
                    return new Color(0.4f, 0.78f, 1f, 1f);
                case TileCategory.Magic:
                    return new Color(0.78f, 0.48f, 1f, 1f);
                case TileCategory.Food:
                    return new Color(0.45f, 1f, 0.55f, 1f);
                case TileCategory.Gold:
                    return new Color(1f, 0.78f, 0.22f, 1f);
                default:
                    return Color.white;
            }
        }

        private void HideText(TMP_Text label)
        {
            if (label == null)
            {
                return;
            }

            RestoreAuthoredTextTransform(label);
            Color color = label.color;
            color.a = 0f;
            label.color = color;
        }

        private void CacheAuthoredTextTransform(TMP_Text label)
        {
            if (label != null && !authoredTextTransforms.ContainsKey(label))
            {
                RectTransform rect = label.rectTransform;
                authoredTextTransforms[label] = (rect.anchoredPosition, rect.localScale);
            }
        }

        private void RestoreAuthoredTextTransform(TMP_Text label)
        {
            if (label != null && authoredTextTransforms.TryGetValue(label, out var authored))
            {
                label.rectTransform.anchoredPosition = authored.Position;
                label.rectTransform.localScale = authored.Scale;
            }
        }

        private static void SetTextAlpha(TMP_Text label, float alpha)
        {
            Color color = label.color;
            color.a = Mathf.Clamp01(alpha);
            label.color = color;
        }

        private IEnumerator AnimateText(
            TMP_Text label,
            string message,
            Color color,
            float duration,
            float peakScale,
            float rise)
        {
            label.text = message;
            label.color = color;
            if (label == comboNotificationText && boardTitle != null)
            {
                boardTitle.enabled = false;
            }
            RectTransform rect = label.rectTransform;
            var authored = authoredTextTransforms[label];
            float safeDuration = Mathf.Max(0.05f, duration);
            bool reducedMotion = PresentationPreferences.ReducedMotion;

            for (float elapsed = 0f; elapsed < safeDuration; elapsed += Time.deltaTime)
            {
                float progress = elapsed / safeDuration;
                if (!reducedMotion)
                {
                    float scale = progress < 0.1f
                        ? Mathf.Lerp(0.9f, peakScale, progress * 10f)
                        : Mathf.SmoothStep(peakScale, 1f, Mathf.InverseLerp(0.1f, 0.34f, progress));
                    float drift = 1f - (1f - progress) * (1f - progress);
                    rect.localScale = authored.Scale * scale;
                    rect.anchoredPosition = authored.Position + Vector2.up * (rise * drift);
                }

                SetTextAlpha(label, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, progress)));
                yield return null;
            }

            RestoreAuthoredTextTransform(label);
            SetTextAlpha(label, 0f);
            if (label == comboNotificationText && boardTitle != null)
            {
                boardTitle.enabled = true;
            }
        }

        private IEnumerator AnimateFlash(Color color, float duration)
        {
            float safeDuration = Mathf.Max(0.05f, duration);
            float peak = PresentationPreferences.ReducedMotion ? 0.12f : 0.55f;
            color = Color.Lerp(color, Color.white, 0.3f);

            for (float elapsed = 0f; elapsed < safeDuration; elapsed += Time.deltaTime)
            {
                float remaining = 1f - elapsed / safeDuration;
                color.a = peak * remaining * remaining;
                powerfulAttackFlash.color = color;
                yield return null;
            }

            color.a = 0f;
            powerfulAttackFlash.color = color;
            flashRoutine = null;
        }
    }
}
