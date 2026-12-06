using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Grimatch
{
    public sealed class PlayerPresentation : MonoBehaviour
    {
        [SerializeField] private Image portraitImage;

        private PortraitVisual visual;
        private PortraitPose currentPose;
        private PortraitPose actionStart;
        private PortraitPose windup;
        private PortraitPose release;
        private Color accent;
        private float duration;
        private float progress = 1f;
        private bool defeated;

        public bool IsConfigured => portraitImage != null;

        private void Awake()
        {
            if (portraitImage != null)
            {
                visual = new PortraitVisual(portraitImage);
            }
        }

        private void Update()
        {
            if (visual == null)
            {
                return;
            }

            if (progress < 1f)
            {
                float motionDuration = Mathf.Max(0.08f, PresentationPreferences.MotionDuration(duration));
                progress = Mathf.Clamp01(progress + Time.deltaTime / motionDuration);
            }

            if (defeated)
            {
                RenderDefeat();
                return;
            }

            float breath = Mathf.Sin(Time.time * 2.1f);
            PortraitPose idle = new PortraitPose(breath * 1.5f, breath * 3.5f, breath, -breath * 0.012f, breath * 0.018f);
            currentPose = progress < 1f
                ? PortraitPose.WindUpAndRelease(actionStart, windup, release, idle, progress, 0.18f, 0.39f)
                : idle;
            float glow = Mathf.Sin(progress * Mathf.PI) * 0.55f;
            visual.Apply(currentPose, Color.Lerp(visual.BaseColor, accent, glow));
        }

        public void ResetPresentation()
        {
            defeated = false;
            progress = 1f;
            currentPose = default;
            visual?.Restore();
        }

        public void PlayMatch(TileCategory category)
        {
            switch (category)
            {
                case TileCategory.Sword:
                    StartAction(new PortraitPose(-8f, -6f, 7f, 0.07f, -0.08f),
                        new PortraitPose(24f, 12f, -11f, 0.10f, 0.04f),
                        new Color(1f, 0.52f, 0.36f), 0.36f);
                    break;
                case TileCategory.Magic:
                    StartAction(new PortraitPose(-5f, -5f, 4f, 0.03f, -0.07f),
                        new PortraitPose(6f, 20f, -4f, -0.02f, 0.13f),
                        new Color(0.74f, 0.54f, 1f), 0.49f);
                    break;
                case TileCategory.Shield:
                    StartAction(new PortraitPose(-4f, -4f, 5f),
                        new PortraitPose(-10f, -7f, 8f, 0.12f, -0.09f),
                        new Color(0.47f, 0.79f, 1f), 0.37f);
                    break;
                case TileCategory.Food:
                    StartAction(new PortraitPose(0f, -7f, 4f, 0.06f, -0.08f),
                        new PortraitPose(0f, 10f, -3f, -0.04f, 0.08f),
                        new Color(0.56f, 0.97f, 0.63f), 0.42f);
                    break;
                case TileCategory.Gold:
                    StartAction(new PortraitPose(-5f, -3f, 3f),
                        new PortraitPose(10f, 8f, -5f, 0.06f, 0.08f),
                        new Color(1f, 0.79f, 0.38f), 0.38f);
                    break;
            }
        }

        public void PlayBlock()
        {
            StartAction(new PortraitPose(8f, 4f, -4f, 0.08f, 0.06f),
                new PortraitPose(-11f, -7f, 10f, 0.13f, -0.11f),
                new Color(0.54f, 0.87f, 1f), 0.36f);
        }

        public void PlayHit()
        {
            StartAction(new PortraitPose(2f, 2f, -3f),
                new PortraitPose(-21f, -11f, 14f, 0.08f, -0.12f),
                new Color(1f, 0.37f, 0.32f), 0.31f);
        }

        public IEnumerator PlayVictory()
        {
            StartAction(new PortraitPose(0f, -6f, 4f, 0.08f, -0.10f),
                new PortraitPose(5f, 16f, -6f, -0.03f, 0.13f),
                new Color(1f, 0.83f, 0.49f), 0.5f);

            while (visual != null && isActiveAndEnabled && !defeated && progress < 1f)
            {
                yield return null;
            }
        }

        public IEnumerator PlayDefeat()
        {
            if (!defeated)
            {
                defeated = true;
                actionStart = currentPose;
                progress = 0f;
                duration = 0.48f;
            }

            while (visual != null && isActiveAndEnabled && defeated && progress < 1f)
            {
                yield return null;
            }
        }

        private void StartAction(PortraitPose anticipation, PortraitPose impact, Color color, float length)
        {
            if (defeated)
            {
                return;
            }

            actionStart = currentPose;
            windup = anticipation;
            release = impact;
            accent = color;
            duration = length;
            progress = 0f;
        }

        private void RenderDefeat()
        {
            currentPose = PortraitPose.WindUpAndRelease(actionStart,
                new PortraitPose(1f, 7f, -2f, -0.02f, 0.05f),
                new PortraitPose(-18f, -17f, 18f, 0.08f, -0.13f),
                new PortraitPose(-21f, -20f, 20f, 0.08f, -0.14f), progress, 0.16f, 0.68f);
            Color color = Color.Lerp(visual.BaseColor, new Color(0.35f, 0.28f, 0.41f, 1f), progress * 0.85f);
            visual.Apply(currentPose, color);
        }
    }
}
