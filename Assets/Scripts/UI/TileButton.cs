using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Grimatch
{
    [RequireComponent(typeof(Button), typeof(Image), typeof(Outline))]
    public sealed class TileButton : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float MinimumDragDistance = 30f;

        private static readonly Color SelectionColor = new Color(1f, 0.78f, 0.22f, 1f);
        private static readonly Color EmptyColor = new Color(0.12f, 0.12f, 0.16f, 0.35f);

        private Button button;
        private Image background;
        private Image icon;
        private TMP_Text label;
        private TMP_Text specialBadge;
        private TMP_Text curseBadge;
        private Outline outline;
        private Animation animationComponent;
        private RectTransform visualRoot;
        private CanvasGroup visualCanvasGroup;
        private Action<TileButton> clickHandler;
        private Action<TileButton, Vector2Int> dragHandler;
        private TileDefinition definition;
        private SpecialTileData special;
        private TileModifierData modifier;
        private PhaseTwoSettings phaseTwoSettings;
        private Vector2 dragStartPosition;
        private bool interactionEnabled;
        private bool dragged;
        private Coroutine visualRoutine;

        public int X { get; private set; }
        public int Y { get; private set; }
        public BoardPosition Position => new BoardPosition(X, Y);

        private void Awake()
        {
            CacheComponents();
        }

        public void Bind(
            int x,
            int y,
            TileDefinition tileDefinition,
            PhaseTwoSettings settings,
            Action<TileButton> onClicked,
            Action<TileButton, Vector2Int> onDragged)
        {
            CacheComponents();
            X = x;
            Y = y;
            definition = tileDefinition;
            special = default;
            modifier = default;
            phaseTwoSettings = settings;
            clickHandler = onClicked;
            dragHandler = onDragged;

            button.onClick.RemoveListener(HandleClick);
            button.onClick.AddListener(HandleClick);
            ShowDefinition();
            SetSelected(false);
        }

        public void SetDefinition(
            TileDefinition tileDefinition,
            SpecialTileData specialTile,
            TileModifierData tileModifier,
            PhaseTwoSettings settings)
        {
            definition = tileDefinition;
            special = specialTile;
            modifier = tileModifier;
            phaseTwoSettings = settings;
            ShowDefinition();
        }

        public void SetInteractable(bool interactable)
        {
            CacheComponents();
            interactionEnabled = interactable && definition != null;
            button.interactable = interactionEnabled;
        }

        public void SetSelected(bool selected)
        {
            CacheComponents();
            outline.enabled = selected || PresentationPreferences.HighContrast;
            outline.effectColor = PresentationPreferences.HighContrast ? Color.white : SelectionColor;
            outline.effectDistance = PresentationPreferences.HighContrast
                ? new Vector2(2f, -2f)
                : new Vector2(4f, -4f);
            StartVisualRoutine(AnimateSelection(
                selected ? 1.08f : 1f,
                phaseTwoSettings != null ? phaseTwoSettings.SelectionAnimationDuration : 0.12f));
        }

        public void PlayMatchAnimation()
        {
            CacheComponents();
            if (definition == null || definition.MatchAnimation == null || animationComponent == null)
            {
                return;
            }

            string clipName = definition.MatchAnimation.name;
            if (animationComponent.GetClip(clipName) == null)
            {
                animationComponent.AddClip(definition.MatchAnimation, clipName);
            }

            animationComponent.Play(clipName);
        }

        public void PlayDestructionAnimation(float duration)
        {
            StartVisualRoutine(AnimateDestruction(duration));
        }

        public void PlayFallAnimation(float duration)
        {
            StartVisualRoutine(AnimateFall(duration));
        }

        public void PlaySpecialActivation(Color color, float duration)
        {
            StartVisualRoutine(AnimateSpecial(color, duration));
        }

        public IEnumerator AnimateSwapWith(TileButton other, float duration)
        {
            CacheComponents();
            if (other == null)
            {
                yield break;
            }

            other.CacheComponents();
            StopVisualRoutine();
            other.StopVisualRoutine();

            Vector3 firstStart = visualRoot.position;
            Vector3 secondStart = other.visualRoot.position;
            float safeDuration = Mathf.Max(0.05f, PresentationPreferences.MotionDuration(duration));
            float elapsed = 0f;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);
                float eased = progress * progress * (3f - 2f * progress);
                visualRoot.position = Vector3.Lerp(firstStart, secondStart, eased);
                other.visualRoot.position = Vector3.Lerp(secondStart, firstStart, eased);
                yield return null;
            }

            visualRoot.anchoredPosition = Vector2.zero;
            other.visualRoot.anchoredPosition = Vector2.zero;
            visualRoot.localScale = Vector3.one;
            other.visualRoot.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            dragged = false;
            dragStartPosition = eventData.position;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!interactionEnabled)
            {
                return;
            }

            dragged = false;
            dragStartPosition = eventData.position;
            SetSelected(true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            // Unity requires IDragHandler to route begin/end drag events to this tile.
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!interactionEnabled)
            {
                return;
            }

            SetSelected(false);
            Vector2 dragDelta = eventData.position - dragStartPosition;
            if (dragDelta.magnitude < MinimumDragDistance)
            {
                return;
            }

            dragged = true;
            Vector2Int direction = Mathf.Abs(dragDelta.x) >= Mathf.Abs(dragDelta.y)
                ? new Vector2Int(dragDelta.x > 0f ? 1 : -1, 0)
                : new Vector2Int(0, dragDelta.y > 0f ? 1 : -1);
            dragHandler?.Invoke(this, direction);
        }

        private void HandleClick()
        {
            if (!dragged && interactionEnabled)
            {
                clickHandler?.Invoke(this);
            }
        }

        private void ShowDefinition()
        {
            CacheComponents();
            StopVisualRoutine();
            visualRoot.anchoredPosition = Vector2.zero;
            visualRoot.localScale = Vector3.one;
            visualRoot.localRotation = Quaternion.identity;
            visualCanvasGroup.alpha = 1f;

            if (definition == null)
            {
                interactionEnabled = false;
                background.color = EmptyColor;
                icon.enabled = false;
                label.text = string.Empty;
                specialBadge.text = string.Empty;
                curseBadge.text = string.Empty;
                button.interactable = false;
                return;
            }

            Color tileColor = definition.DisplayColor;
            if (special.IsSpecial && phaseTwoSettings != null)
            {
                SpecialTilePresentation presentation = phaseTwoSettings.GetSpecialPresentation(special.Type);
                tileColor = Color.Lerp(tileColor, presentation.Color, 0.58f);
                specialBadge.text = presentation.ShortLabel;
                specialBadge.color = presentation.Color;
            }
            else
            {
                specialBadge.text = string.Empty;
            }

            if (modifier.IsCursed)
            {
                Color curseColor = new Color(0.72f, 0.22f, 0.86f, 1f);
                tileColor = Color.Lerp(tileColor, curseColor, 0.42f);
                curseBadge.text = "CURSED";
                curseBadge.color = curseColor;
            }
            else
            {
                curseBadge.text = string.Empty;
            }

            background.color = tileColor;
            icon.sprite = definition.Sprite;
            icon.enabled = definition.Sprite != null;
            label.text = definition.ShortLabel;
        }

        private void CacheComponents()
        {
            if (button != null)
            {
                return;
            }

            button = GetComponent<Button>();
            outline = GetComponent<Outline>();
            animationComponent = GetComponent<Animation>();

            Transform visualRootTransform = transform.Find("Visual Root");
            visualRoot = visualRootTransform != null ? visualRootTransform.GetComponent<RectTransform>() : null;
            if (visualRoot == null)
            {
                Debug.LogError("TileButton prefab requires a Visual Root child.", this);
                visualRoot = transform as RectTransform;
            }

            background = visualRoot.GetComponent<Image>();
            visualCanvasGroup = visualRoot.GetComponent<CanvasGroup>();
            if (background == null)
            {
                background = GetComponent<Image>();
            }

            if (visualCanvasGroup == null)
            {
                Debug.LogError("TileButton Visual Root requires a CanvasGroup.", this);
            }

            Transform iconTransform = visualRoot.Find("Icon");
            Transform labelTransform = visualRoot.Find("Label");
            Transform specialBadgeTransform = visualRoot.Find("Special Badge");
            Transform curseBadgeTransform = visualRoot.Find("Curse Badge");
            icon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
            label = labelTransform != null ? labelTransform.GetComponent<TMP_Text>() : null;
            specialBadge = specialBadgeTransform != null ? specialBadgeTransform.GetComponent<TMP_Text>() : null;
            curseBadge = curseBadgeTransform != null ? curseBadgeTransform.GetComponent<TMP_Text>() : null;

            if (icon == null || label == null || specialBadge == null || curseBadge == null || background == null || visualCanvasGroup == null)
            {
                Debug.LogError("TileButton prefab requires Visual Root with Icon, Label, Special Badge, Curse Badge, Image, and CanvasGroup.", this);
            }
        }

        private void StartVisualRoutine(IEnumerator routine)
        {
            StopVisualRoutine();
            if (routine != null)
            {
                visualRoutine = StartCoroutine(routine);
            }
        }

        private void StopVisualRoutine()
        {
            if (visualRoutine != null)
            {
                StopCoroutine(visualRoutine);
                visualRoutine = null;
            }
        }

        private IEnumerator AnimateSelection(float targetScale, float duration)
        {
            Vector3 startScale = visualRoot.localScale;
            Vector3 endScale = Vector3.one * targetScale;
            float safeDuration = Mathf.Max(0.05f, PresentationPreferences.MotionDuration(duration));
            float elapsed = 0f;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);
                visualRoot.localScale = Vector3.Lerp(startScale, endScale, progress);
                yield return null;
            }

            visualRoot.localScale = endScale;
            visualRoutine = null;
        }

        private IEnumerator AnimateDestruction(float duration)
        {
            float safeDuration = Mathf.Max(0.05f, PresentationPreferences.MotionDuration(duration));
            float elapsed = 0f;
            Vector3 startScale = visualRoot.localScale;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);
                visualRoot.localScale = Vector3.Lerp(startScale, Vector3.one * 0.25f, progress);
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, progress * 18f);
                visualCanvasGroup.alpha = 1f - progress;
                yield return null;
            }

            visualRoutine = null;
        }

        private IEnumerator AnimateFall(float duration)
        {
            float safeDuration = Mathf.Max(0.05f, PresentationPreferences.MotionDuration(duration));
            float elapsed = 0f;
            visualRoot.anchoredPosition = new Vector2(0f, 38f);
            visualRoot.localScale = Vector3.one * 0.9f;
            visualCanvasGroup.alpha = 0.15f;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);
                float eased = 1f - Mathf.Pow(1f - progress, 3f);
                visualRoot.anchoredPosition = Vector2.Lerp(new Vector2(0f, 38f), Vector2.zero, eased);
                visualRoot.localScale = Vector3.Lerp(Vector3.one * 0.9f, Vector3.one, eased);
                visualCanvasGroup.alpha = Mathf.Lerp(0.15f, 1f, eased);
                yield return null;
            }

            visualRoot.anchoredPosition = Vector2.zero;
            visualRoot.localScale = Vector3.one;
            visualCanvasGroup.alpha = 1f;
            visualRoutine = null;
        }

        private IEnumerator AnimateSpecial(Color color, float duration)
        {
            float safeDuration = Mathf.Max(0.05f, PresentationPreferences.MotionDuration(duration));
            float elapsed = 0f;
            Color originalColor = background.color;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);
                float pulse = Mathf.Sin(progress * Mathf.PI);
                visualRoot.localScale = Vector3.one * Mathf.Lerp(1f, 1.28f, pulse);
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(progress * Mathf.PI * 4f) * 8f);
                background.color = Color.Lerp(originalColor, color, pulse * 0.75f);
                yield return null;
            }

            visualRoot.localScale = Vector3.one;
            visualRoot.localRotation = Quaternion.identity;
            background.color = originalColor;
            visualRoutine = null;
        }
    }
}
