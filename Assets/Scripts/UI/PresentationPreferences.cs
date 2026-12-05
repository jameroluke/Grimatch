namespace Grimatch
{
    public static class PresentationPreferences
    {
        public static float MasterVolume { get; set; } = 0.8f;
        public static float MusicVolume { get; set; } = 0.55f;
        public static float SfxVolume { get; set; } = 0.8f;
        public static bool ReducedMotion { get; set; }
        public static bool HighContrast { get; set; }

        public static float MotionDuration(float duration)
        {
            return ReducedMotion ? duration * 0.2f : duration;
        }
    }
}
