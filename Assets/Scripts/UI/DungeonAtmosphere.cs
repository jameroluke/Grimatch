using UnityEngine;
using UnityEngine.UI;

namespace Grimatch
{
    public sealed class DungeonAtmosphere : MonoBehaviour
    {
        [SerializeField] private Image[] glowImages;
        [SerializeField] private Image[] particleImages;

        public bool IsConfigured => glowImages != null && glowImages.Length >= 2 && particleImages != null && particleImages.Length >= 6;

        private void Update()
        {
            float motion = PresentationPreferences.ReducedMotion ? 0.25f : 1f;
            float time = Time.unscaledTime * motion;
            for (int index = 0; index < glowImages.Length; index++)
            {
                Image image = glowImages[index];
                Color color = image.color;
                color.a = 0.06f + Mathf.Sin(time * (0.32f + index * 0.07f) + index) * 0.025f;
                image.color = color;
            }

            for (int index = 0; index < particleImages.Length; index++)
            {
                Image image = particleImages[index];
                Color color = image.color;
                color.a = 0.08f + Mathf.Sin(time * (0.7f + index * 0.05f) + index * 0.8f) * 0.07f;
                image.color = color;
            }
        }
    }
}
