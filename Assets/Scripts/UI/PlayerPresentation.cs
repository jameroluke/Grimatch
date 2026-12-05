using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Grimatch
{
    public sealed class PlayerPresentation : MonoBehaviour
    {
        [SerializeField] private Image portraitImage;

        private RectTransform portraitRect;
        private Vector3 authoredScale;
        private Color authoredColor;
        private Coroutine animationRoutine;

        public bool IsConfigured => portraitImage != null;

        private void Awake()
        {
            portraitRect = portraitImage != null ? portraitImage.rectTransform : null;
            authoredScale = portraitRect != null ? portraitRect.localScale : Vector3.one;
            authoredColor = portraitImage != null ? portraitImage.color : Color.white;
        }

        public void ResetPresentation()
        {
            StopAllCoroutines();
            animationRoutine = null;
            if (portraitRect != null)
            {
                portraitRect.localScale = authoredScale;
                portraitRect.localRotation = Quaternion.identity;
            }

            if (portraitImage != null)
            {
                portraitImage.color = authoredColor;
            }
        }

        public void PlayMatch(TileCategory category)
        {
            Color accent;
            switch (category)
            {
                case TileCategory.Sword:
                    accent = new Color(1f, 0.3f, 0.25f, 1f);
                    break;
                case TileCategory.Magic:
                    accent = new Color(0.72f, 0.42f, 1f, 1f);
                    break;
                case TileCategory.Shield:
                    accent = new Color(0.4f, 0.78f, 1f, 1f);
                    break;
                case TileCategory.Food:
                    accent = new Color(0.45f, 1f, 0.55f, 1f);
                    break;
                default:
                    accent = new Color(1f, 0.78f, 0.22f, 1f);
                    break;
            }

            StartAnimation(AnimatePulse(accent, category == TileCategory.Shield ? 1.08f : 1.14f));
        }

        public void PlayHit()
        {
            StartAnimation(AnimateHit());
        }

        private void StartAnimation(IEnumerator routine)
        {
            if (animationRoutine != null)
            {
                StopCoroutine(animationRoutine);
            }

            portraitRect.localScale = authoredScale;
            portraitRect.localRotation = Quaternion.identity;
            portraitImage.color = authoredColor;
            animationRoutine = StartCoroutine(routine);
        }

        private IEnumerator AnimatePulse(Color accent, float peakScale)
        {
            float duration = Mathf.Max(0.04f, PresentationPreferences.MotionDuration(0.32f));
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float pulse = Mathf.Sin(progress * Mathf.PI);
                portraitRect.localScale = authoredScale * Mathf.Lerp(1f, peakScale, pulse);
                portraitImage.color = Color.Lerp(authoredColor, accent, pulse * 0.55f);
                yield return null;
            }

            ResetTransform();
        }

        private IEnumerator AnimateHit()
        {
            float duration = Mathf.Max(0.04f, PresentationPreferences.MotionDuration(0.28f));
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float shake = Mathf.Sin(progress * Mathf.PI * 5f);
                portraitRect.localRotation = Quaternion.Euler(0f, 0f, shake * 5f);
                portraitImage.color = Color.Lerp(authoredColor, new Color(1f, 0.25f, 0.25f, 1f), Mathf.Sin(progress * Mathf.PI) * 0.7f);
                yield return null;
            }

            ResetTransform();
        }

        private void ResetTransform()
        {
            portraitRect.localScale = authoredScale;
            portraitRect.localRotation = Quaternion.identity;
            portraitImage.color = authoredColor;
            animationRoutine = null;
        }
    }
}
