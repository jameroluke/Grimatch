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
        [SerializeField] private TMP_Text comboNotificationText;
        [SerializeField] private TMP_Text cascadeNotificationText;
        [SerializeField] private TMP_Text specialNotificationText;
        [SerializeField] private TMP_Text[] damageNumberSlots;
        [SerializeField] private Image powerfulAttackFlash;

        private Coroutine comboNotificationRoutine;
        private Coroutine cascadeNotificationRoutine;
        private Coroutine specialNotificationRoutine;
        private Coroutine flashRoutine;
        private Coroutine[] damageRoutines;
        private int nextDamageSlot;
        private readonly Dictionary<TMP_Text, Vector2> authoredTextPositions = new Dictionary<TMP_Text, Vector2>();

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
            CacheAuthoredTextPosition(comboNotificationText);
            CacheAuthoredTextPosition(cascadeNotificationText);
            CacheAuthoredTextPosition(specialNotificationText);
            if (damageNumberSlots != null)
            {
                for (int index = 0; index < damageNumberSlots.Length; index++)
                {
                    CacheAuthoredTextPosition(damageNumberSlots[index]);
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
            nextDamageSlot = 0;

            HideText(comboNotificationText);
            HideText(cascadeNotificationText);
            HideText(specialNotificationText);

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
            if (result.AppliedValue <= 0 || damageNumberSlots == null || damageNumberSlots.Length == 0)
            {
                return;
            }

            int slotIndex = nextDamageSlot;
            nextDamageSlot = (nextDamageSlot + 1) % damageNumberSlots.Length;
            TMP_Text slot = damageNumberSlots[slotIndex];
            if (slot == null)
            {
                return;
            }

            if (damageRoutines == null || damageRoutines.Length != damageNumberSlots.Length)
            {
                damageRoutines = new Coroutine[damageNumberSlots.Length];
            }

            if (damageRoutines[slotIndex] != null)
            {
                StopCoroutine(damageRoutines[slotIndex]);
            }

            RestoreAuthoredTextTransform(slot);
            string prefix = result.Target == MatchEffectTarget.Enemy ? "-" : "+";
            string suffix = result.Critical ? " CRIT" : string.Empty;
            damageRoutines[slotIndex] = StartCoroutine(AnimateText(
                slot,
                $"{prefix}{result.AppliedValue}{suffix}",
                GetCategoryColor(result.Category),
                duration,
                result.Critical ? 1.35f : 1.1f));
        }

        public void ShowIncomingDamage(EnemyAttackResult result, EnemyAttackKind attackKind, float duration)
        {
            if ((result.HealthDamage <= 0 && result.AbsorbedDamage <= 0) ||
                damageNumberSlots == null ||
                damageNumberSlots.Length == 0)
            {
                return;
            }

            int slotIndex = nextDamageSlot;
            nextDamageSlot = (nextDamageSlot + 1) % damageNumberSlots.Length;
            TMP_Text slot = damageNumberSlots[slotIndex];
            if (slot == null)
            {
                return;
            }

            if (damageRoutines == null || damageRoutines.Length != damageNumberSlots.Length)
            {
                damageRoutines = new Coroutine[damageNumberSlots.Length];
            }

            if (damageRoutines[slotIndex] != null)
            {
                StopCoroutine(damageRoutines[slotIndex]);
            }

            RestoreAuthoredTextTransform(slot);
            Color color = attackKind == EnemyAttackKind.Magical
                ? new Color(0.78f, 0.48f, 1f, 1f)
                : new Color(1f, 0.3f, 0.28f, 1f);
            string message = result.HealthDamage > 0 ? $"-{result.HealthDamage}" : "BLOCK";
            damageRoutines[slotIndex] = StartCoroutine(AnimateText(slot, message, color, duration, 1.25f));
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
            float scale)
        {
            if (label == null)
            {
                return;
            }

            if (routine != null)
            {
                StopCoroutine(routine);
            }

            RestoreAuthoredTextTransform(label);
            routine = StartCoroutine(AnimateText(label, message, color, duration, scale));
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

        private void CacheAuthoredTextPosition(TMP_Text label)
        {
            if (label != null && !authoredTextPositions.ContainsKey(label))
            {
                authoredTextPositions[label] = label.rectTransform.anchoredPosition;
            }
        }

        private Vector2 GetAuthoredTextPosition(TMP_Text label)
        {
            CacheAuthoredTextPosition(label);
            return label != null && authoredTextPositions.TryGetValue(label, out Vector2 position)
                ? position
                : Vector2.zero;
        }

        private void RestoreAuthoredTextTransform(TMP_Text label)
        {
            if (label == null)
            {
                return;
            }

            label.rectTransform.anchoredPosition = GetAuthoredTextPosition(label);
            label.transform.localScale = Vector3.one;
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
            float peakScale)
        {
            label.text = message;
            label.color = color;
            label.transform.localScale = Vector3.one * 0.8f;
            RectTransform rectTransform = label.rectTransform;
            Vector2 startingPosition = GetAuthoredTextPosition(label);
            rectTransform.anchoredPosition = startingPosition;
            float elapsed = 0f;
            float safeDuration = Mathf.Max(0.05f, PresentationPreferences.MotionDuration(duration));

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);
                float scaleProgress = Mathf.Sin(progress * Mathf.PI);
                label.transform.localScale = Vector3.one * Mathf.Lerp(1f, peakScale, scaleProgress);
                rectTransform.anchoredPosition = startingPosition + Vector2.up * (24f * progress);
                SetTextAlpha(label, progress < 0.65f ? 1f : 1f - (progress - 0.65f) / 0.35f);
                yield return null;
            }

            rectTransform.anchoredPosition = startingPosition;
            label.transform.localScale = Vector3.one;
            SetTextAlpha(label, 0f);
        }

        private IEnumerator AnimateFlash(Color color, float duration)
        {
            float safeDuration = Mathf.Max(0.05f, PresentationPreferences.MotionDuration(duration));
            float elapsed = 0f;
            color.a = 0f;
            powerfulAttackFlash.color = color;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);
                color.a = Mathf.Sin(progress * Mathf.PI) * (PresentationPreferences.ReducedMotion ? 0.12f : 0.35f);
                powerfulAttackFlash.color = color;
                yield return null;
            }

            color.a = 0f;
            powerfulAttackFlash.color = color;
            flashRoutine = null;
        }
    }
}
