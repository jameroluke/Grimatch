using UnityEngine;
using UnityEngine.UI;

namespace Grimatch
{
    internal readonly struct PortraitPose
    {
        public PortraitPose(float x, float y, float angle, float width = 0f, float height = 0f)
        {
            Offset = new Vector2(x, y);
            Angle = angle;
            Stretch = new Vector2(width, height);
        }

        private Vector2 Offset { get; }
        private float Angle { get; }
        private Vector2 Stretch { get; }

        public static PortraitPose Lerp(PortraitPose from, PortraitPose to, float amount)
        {
            return new PortraitPose(
                Mathf.Lerp(from.Offset.x, to.Offset.x, amount),
                Mathf.Lerp(from.Offset.y, to.Offset.y, amount),
                Mathf.Lerp(from.Angle, to.Angle, amount),
                Mathf.Lerp(from.Stretch.x, to.Stretch.x, amount),
                Mathf.Lerp(from.Stretch.y, to.Stretch.y, amount));
        }

        public static PortraitPose WindUpAndRelease(
            PortraitPose start, PortraitPose windup, PortraitPose release, PortraitPose settle,
            float progress, float windupEnd, float releaseEnd)
        {
            if (progress < windupEnd)
            {
                return Lerp(start, windup, Mathf.SmoothStep(0f, 1f, progress / windupEnd));
            }

            if (progress < releaseEnd)
            {
                float releaseProgress = Mathf.InverseLerp(windupEnd, releaseEnd, progress);
                return Lerp(windup, release, releaseProgress * releaseProgress);
            }

            float settleProgress = Mathf.InverseLerp(releaseEnd, 1f, progress);
            return Lerp(release, settle, 1f - Mathf.Pow(1f - settleProgress, 3f));
        }

        public void Apply(RectTransform portrait, Vector2 restPosition, Vector3 restScale, Quaternion restRotation)
        {
            portrait.anchoredPosition = restPosition + Offset;
            portrait.localScale = Vector3.Scale(restScale, new Vector3(1f + Stretch.x, 1f + Stretch.y, 1f));
            portrait.localRotation = restRotation * Quaternion.Euler(0f, 0f, Angle);
        }
    }

    // The scene supplies the resting layout. Only the portrait image moves during feedback.
    internal sealed class PortraitVisual
    {
        private readonly Image image;
        private readonly RectTransform rect;
        private readonly Vector2 restPosition;
        private readonly Vector3 restScale;
        private readonly Quaternion restRotation;

        public Color BaseColor { get; private set; }

        public PortraitVisual(Image image)
        {
            this.image = image;
            rect = image.rectTransform;
            restPosition = rect.anchoredPosition;
            restScale = rect.localScale;
            restRotation = rect.localRotation;
            BaseColor = image.color;
        }

        public void Bind(Sprite sprite, Color color)
        {
            image.sprite = sprite;
            BaseColor = color;
            Restore();
        }

        public void Restore()
        {
            Apply(default, BaseColor);
        }

        public void Apply(PortraitPose pose, Color color)
        {
            if (PresentationPreferences.ReducedMotion)
            {
                pose = default;
            }

            pose.Apply(rect, restPosition, restScale, restRotation);
            image.color = color;
        }
    }
}
