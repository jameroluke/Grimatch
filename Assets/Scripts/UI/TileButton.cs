using System;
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
        private Text label;
        private Outline outline;
        private Animation animationComponent;
        private Action<TileButton> clickHandler;
        private Action<TileButton, Vector2Int> dragHandler;
        private TileDefinition definition;
        private Vector2 dragStartPosition;
        private bool interactionEnabled;
        private bool dragged;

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
            Action<TileButton> onClicked,
            Action<TileButton, Vector2Int> onDragged)
        {
            CacheComponents();
            X = x;
            Y = y;
            definition = tileDefinition;
            clickHandler = onClicked;
            dragHandler = onDragged;

            button.onClick.RemoveListener(HandleClick);
            button.onClick.AddListener(HandleClick);
            ShowDefinition();
            SetSelected(false);
        }

        public void SetDefinition(TileDefinition tileDefinition)
        {
            definition = tileDefinition;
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
            outline.enabled = selected;
            outline.effectColor = SelectionColor;
            outline.effectDistance = new Vector2(4f, -4f);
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
            if (definition == null)
            {
                interactionEnabled = false;
                background.color = EmptyColor;
                icon.enabled = false;
                label.text = string.Empty;
                button.interactable = false;
                return;
            }

            background.color = definition.DisplayColor;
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
            background = GetComponent<Image>();
            outline = GetComponent<Outline>();
            animationComponent = GetComponent<Animation>();

            Transform iconTransform = transform.Find("Icon");
            Transform labelTransform = transform.Find("Label");
            icon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
            label = labelTransform != null ? labelTransform.GetComponent<Text>() : null;

            if (icon == null || label == null)
            {
                Debug.LogError("TileButton prefab requires Icon and Label children.", this);
            }
        }
    }
}
