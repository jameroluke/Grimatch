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
        private static readonly Color SelectionColor = new Color(1f, 0.78f, 0.22f, 1f);
        private static readonly Color EmptyColor = new Color(0.12f, 0.12f, 0.16f, 0.35f);

        private Button button;
        private Image background;
        private Image iconShadow;
        private Image icon;
        private Image effect;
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
        private Vector3 authoredTileScale;
        private Color surfaceColor;
        private Color highlightColor;
        private float highlightStrength;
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
            bool highContrast = PresentationPreferences.HighContrast;
            outline.enabled = selected || highContrast;
            outline.effectColor = highContrast && !selected ? Color.white : SelectionColor;
            outline.effectDistance = selected ? new Vector2(5f, -5f) : new Vector2(2f, -2f);
            SetHighlight(SelectionColor, selected ? 0.42f : 0f);
            if (PresentationPreferences.ReducedMotion)
            {
                StopVisualRoutine();
                visualRoot.localScale = Vector3.one;
                return;
            }

            StartVisualRoutine(AnimateSelection(
                selected ? 1.06f : 1f,
                phaseTwoSettings != null ? phaseTwoSettings.SelectionAnimationDuration : 0.12f));
        }

        public void PlayMatchAnimation()
        {
            CacheComponents();
            if (definition == null)
            {
                return;
            }

            AnimationClip clip = definition.MatchAnimation;
            if (!PresentationPreferences.ReducedMotion && clip != null && clip.legacy && animationComponent != null)
            {
                if (animationComponent.GetClip(clip.name) == null)
                {
                    animationComponent.AddClip(clip, clip.name);
                }

                animationComponent.Play(clip.name);
            }

            StartVisualRoutine(AnimateMatch(definition.DisplayColor));
        }

        public void PlayDestructionAnimation(float duration)
        {
            StartVisualRoutine(AnimateDestruction(duration));
        }

        public void PlayFallAnimation(float duration, int clearedRows = 1)
        {
            if (PresentationPreferences.ReducedMotion)
            {
                return;
            }

            CacheComponents();
            float distance = visualRoot.rect.height * Mathf.Min(0.42f, 0.24f + 0.08f * (clearedRows - 1));
            StartVisualRoutine(AnimateFall(duration, distance));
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

            float safeDuration = Mathf.Max(0.05f, PresentationPreferences.MotionDuration(duration));
            if (PresentationPreferences.ReducedMotion)
            {
                yield return new WaitForSeconds(safeDuration);
                yield break;
            }

            Vector3 firstStart = visualRoot.position;
            Vector3 secondStart = other.visualRoot.position;
            // Slight separation makes both icons readable as they pass each other.
            Vector3 swapOffset = Vector3.Cross(Vector3.forward, secondStart - firstStart) * 0.12f;
            float elapsed = 0f;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);
                float eased = progress * progress * (3f - 2f * progress);
                Vector3 arc = swapOffset * Mathf.Sin(progress * Mathf.PI);
                visualRoot.position = Vector3.Lerp(firstStart, secondStart, eased) + arc;
                other.visualRoot.position = Vector3.Lerp(secondStart, firstStart, eased) - arc;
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
            float tilePixels = ((RectTransform)transform).rect.width;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                tilePixels *= canvas.scaleFactor;
            }

            float minimumDragDistance = Mathf.Clamp(tilePixels * 0.3f, 36f, 64f);
            if (dragDelta.magnitude < minimumDragDistance)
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
            if (animationComponent != null && animationComponent.isPlaying)
            {
                animationComponent.Stop();
                transform.localScale = authoredTileScale;
            }

            visualRoot.anchoredPosition = Vector2.zero;
            visualRoot.localScale = Vector3.one;
            visualRoot.localRotation = Quaternion.identity;
            visualCanvasGroup.alpha = 1f;

            if (definition == null)
            {
                interactionEnabled = false;
                surfaceColor = EmptyColor;
                SetHighlight(Color.white, 0f);
                iconShadow.enabled = false;
                icon.enabled = false;
                label.text = string.Empty;
                specialBadge.text = string.Empty;
                curseBadge.text = string.Empty;
                button.interactable = false;
                return;
            }

            Color tileColor;
            switch (definition.Category)
            {
                case TileCategory.Sword:
                    tileColor = new Color(0.725f, 0.212f, 0.275f, 1f);
                    break;
                case TileCategory.Shield:
                    tileColor = new Color(0.157f, 0.416f, 0.471f, 1f);
                    break;
                case TileCategory.Magic:
                    tileColor = new Color(0.443f, 0.188f, 0.659f, 1f);
                    break;
                case TileCategory.Food:
                    tileColor = new Color(0.204f, 0.486f, 0.306f, 1f);
                    break;
                default:
                    tileColor = new Color(0.722f, 0.475f, 0.071f, 1f);
                    break;
            }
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

            surfaceColor = tileColor;
            SetHighlight(Color.white, 0f);
            iconShadow.sprite = definition.Sprite;
            iconShadow.enabled = definition.Sprite != null;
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
            authoredTileScale = transform.localScale;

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

            surfaceColor = background.color;

            if (visualCanvasGroup == null)
            {
                Debug.LogError("TileButton Visual Root requires a CanvasGroup.", this);
            }

            Transform iconShadowTransform = visualRoot.Find("Icon Shadow");
            Transform iconTransform = visualRoot.Find("Icon");
            Transform labelTransform = visualRoot.Find("Label");
            Transform specialBadgeTransform = visualRoot.Find("Special Badge");
            Transform curseBadgeTransform = visualRoot.Find("Curse Badge");
            Transform effectTransform = visualRoot.Find("Effect");
            iconShadow = iconShadowTransform != null ? iconShadowTransform.GetComponent<Image>() : null;
            icon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
            label = labelTransform != null ? labelTransform.GetComponent<TMP_Text>() : null;
            specialBadge = specialBadgeTransform != null ? specialBadgeTransform.GetComponent<TMP_Text>() : null;
            curseBadge = curseBadgeTransform != null ? curseBadgeTransform.GetComponent<TMP_Text>() : null;
            effect = effectTransform != null ? effectTransform.GetComponent<Image>() : null;

            if (iconShadow == null || icon == null || label == null || specialBadge == null || curseBadge == null || background == null || visualCanvasGroup == null)
            {
                Debug.LogError("TileButton prefab requires Visual Root with Icon Shadow, Icon, Label, Special Badge, Curse Badge, Image, and CanvasGroup.", this);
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

        private void SetHighlight(Color accent, float strength)
        {
            highlightColor = accent;
            highlightStrength = strength;
            Color light = Color.Lerp(accent, Color.white, 0.58f);
            background.color = Color.Lerp(surfaceColor, light, strength * 0.48f);
            if (effect != null)
            {
                light.a = strength * 0.9f;
                effect.color = light;
            }
        }

        private IEnumerator AnimateSelection(float targetScale, float duration)
        {
            Vector3 startScale = visualRoot.localScale;
            Vector3 endScale = Vector3.one * targetScale;
            float safeDuration = Mathf.Max(0.05f, duration);

            for (float elapsed = 0f; elapsed < safeDuration; elapsed += Time.deltaTime)
            {
                float settle = 1f - Mathf.Pow(1f - elapsed / safeDuration, 3f);
                visualRoot.localScale = Vector3.Lerp(startScale, endScale, settle);
                yield return null;
            }

            visualRoot.localScale = endScale;
            visualRoutine = null;
        }

        private IEnumerator AnimateMatch(Color accent)
        {
            const float duration = 0.18f;
            float strength = PresentationPreferences.ReducedMotion ? 0.48f : 0.75f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                SetHighlight(accent, strength * (1f - elapsed / duration));
                yield return null;
            }

            SetHighlight(accent, 0f);
            visualRoutine = null;
        }

        private IEnumerator AnimateDestruction(float duration)
        {
            float safeDuration = Mathf.Max(0.05f, duration);
            bool reducedMotion = PresentationPreferences.ReducedMotion;
            Vector3 startScale = visualRoot.localScale;
            float turn = (X + Y) % 2 == 0 ? 12f : -12f;
            Color accent = highlightStrength > 0f ? highlightColor : surfaceColor;

            for (float elapsed = 0f; elapsed < safeDuration; elapsed += Time.deltaTime)
            {
                float progress = elapsed / safeDuration;
                float breakProgress = Mathf.InverseLerp(0.18f, 1f, progress);
                visualCanvasGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, breakProgress);
                SetHighlight(accent, (1f - breakProgress) * (reducedMotion ? 0.48f : 0.86f));
                if (!reducedMotion)
                {
                    float expansion = Mathf.Sin(Mathf.InverseLerp(0f, 0.36f, progress) * Mathf.PI) * 0.11f;
                    visualRoot.localScale = startScale * (1f + expansion - 0.76f * breakProgress);
                    visualRoot.localRotation = Quaternion.Euler(0f, 0f, breakProgress * turn);
                }

                yield return null;
            }

            visualCanvasGroup.alpha = 0f;
            SetHighlight(accent, 0f);
            visualRoutine = null;
        }

        private IEnumerator AnimateFall(float duration, float distance)
        {
            float safeDuration = Mathf.Max(0.05f, duration);

            for (float elapsed = 0f; elapsed < safeDuration; elapsed += Time.deltaTime)
            {
                float progress = elapsed / safeDuration;
                float fall = Mathf.InverseLerp(0f, 0.77f, progress);
                float landing = Mathf.Sin(Mathf.InverseLerp(0.77f, 1f, progress) * Mathf.PI);
                visualRoot.anchoredPosition = Vector2.up * (distance * (1f - fall * fall));
                visualRoot.localScale = new Vector3(1f + 0.06f * landing, 1f - 0.08f * landing, 1f);
                visualCanvasGroup.alpha = Mathf.Lerp(0.35f, 1f, progress * 3f);
                yield return null;
            }

            visualRoot.anchoredPosition = Vector2.zero;
            visualRoot.localScale = Vector3.one;
            visualCanvasGroup.alpha = 1f;
            visualRoutine = null;
        }

        private IEnumerator AnimateSpecial(Color color, float duration)
        {
            float safeDuration = Mathf.Max(0.05f, duration);
            bool reducedMotion = PresentationPreferences.ReducedMotion;
            Vector3 startScale = visualRoot.localScale;

            for (float elapsed = 0f; elapsed < safeDuration; elapsed += Time.deltaTime)
            {
                float progress = elapsed / safeDuration;
                float pulse = 1f - Mathf.SmoothStep(0f, 1f, progress);
                SetHighlight(color, pulse * (reducedMotion ? 0.52f : 1f));
                if (!reducedMotion)
                {
                    float flare = Mathf.Sin(Mathf.Pow(progress, 0.55f) * Mathf.PI);
                    Vector3 stretch;
                    switch (special.Type)
                    {
                        case SpecialTileType.Lightning:
                            stretch = special.LightningDirection == LightningDirection.Column
                                ? new Vector3(0.96f, 1.24f, 1f)
                                : new Vector3(1.24f, 0.96f, 1f);
                            break;
                        case SpecialTileType.Bomb:
                            stretch = new Vector3(1.24f, 1.24f, 1f);
                            break;
                        default:
                            stretch = new Vector3(1.08f, 1.16f, 1f);
                            break;
                    }

                    visualRoot.localScale = Vector3.Scale(startScale, Vector3.Lerp(Vector3.one, stretch, flare));
                }

                yield return null;
            }

            visualRoot.localScale = Vector3.one;
            SetHighlight(color, 0f);
            visualRoutine = null;
        }
    }
}
