using System;
using UnityEngine;

namespace Grimatch
{
    public sealed class GameAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        private AudioClip ambientMusic;
        private AudioClip uiClick;
        private AudioClip swap;
        private AudioClip invalidSwap;
        private AudioClip match;
        private AudioClip cascade;
        private AudioClip sword;
        private AudioClip magic;
        private AudioClip shield;
        private AudioClip enemyAttack;
        private AudioClip loot;
        private AudioClip boss;

        public bool IsConfigured => musicSource != null && sfxSource != null;

        private void Awake()
        {
            BuildProceduralAudio();
            ApplyVolumes();
            if (musicSource != null && ambientMusic != null)
            {
                musicSource.clip = ambientMusic;
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.Play();
            }
        }

        public void ApplyVolumes()
        {
            if (musicSource != null)
            {
                musicSource.volume = Mathf.Clamp01(PresentationPreferences.MasterVolume * PresentationPreferences.MusicVolume);
            }

            if (sfxSource != null)
            {
                sfxSource.volume = Mathf.Clamp01(PresentationPreferences.MasterVolume * PresentationPreferences.SfxVolume);
            }
        }

        public void PlayUiClick() => Play(uiClick);
        public void PlaySwap() => Play(swap);
        public void PlayInvalidSwap() => Play(invalidSwap);
        public void PlayMatch(TileCategory category)
        {
            switch (category)
            {
                case TileCategory.Sword:
                    Play(sword);
                    break;
                case TileCategory.Magic:
                    Play(magic);
                    break;
                case TileCategory.Shield:
                    Play(shield);
                    break;
                case TileCategory.Gold:
                    Play(loot);
                    break;
                default:
                    Play(match);
                    break;
            }
        }

        public void PlayCascade() => Play(cascade);
        public void PlayBlock() => Play(shield);
        public void PlayEnemyAttack() => Play(enemyAttack);
        public void PlayLoot() => Play(loot);
        public void PlayBossEncounter() => Play(boss);
        public void PlayBossPhase() => Play(cascade);
        public void PlayVictory() => Play(loot);

        private void Play(AudioClip clip)
        {
            if (clip != null && sfxSource != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }

        private void BuildProceduralAudio()
        {
            ambientMusic = CreateAmbientLoop();
            uiClick = CreateTone("UI Click", 680f, 0.055f, 0.18f, Waveform.Sine);
            swap = CreateTone("Tile Swap", 310f, 0.08f, 0.18f, Waveform.Triangle);
            invalidSwap = CreateTone("Invalid Swap", 125f, 0.15f, 0.24f, Waveform.Square);
            match = CreateTone("Tile Match", 520f, 0.14f, 0.2f, Waveform.Sine);
            cascade = CreateChord("Cascade", 0.25f, 0.18f, 392f, 523.25f, 659.25f);
            sword = CreateNoiseTone("Sword", 185f, 0.13f, 0.22f);
            magic = CreateChord("Magic", 0.22f, 0.17f, 261.63f, 392f, 554.37f);
            shield = CreateTone("Shield", 220f, 0.18f, 0.22f, Waveform.Triangle);
            enemyAttack = CreateNoiseTone("Enemy Attack", 92f, 0.22f, 0.25f);
            loot = CreateChord("Loot", 0.3f, 0.18f, 523.25f, 659.25f, 783.99f);
            boss = CreateChord("Boss Encounter", 0.55f, 0.24f, 73.42f, 110f, 146.83f);
        }

        private static AudioClip CreateAmbientLoop()
        {
            const int sampleRate = 22050;
            const float duration = 8f;
            int sampleCount = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[sampleCount];
            float[] notes = { 55f, 65.41f, 73.42f, 82.41f };
            for (int index = 0; index < sampleCount; index++)
            {
                float time = (float)index / sampleRate;
                int segment = Mathf.FloorToInt(time / 2f) % notes.Length;
                float frequency = notes[segment];
                float pulse = 0.55f + Mathf.Sin(time * Mathf.PI) * 0.15f;
                data[index] =
                    (Mathf.Sin(2f * Mathf.PI * frequency * time) * 0.055f +
                     Mathf.Sin(2f * Mathf.PI * frequency * 1.5f * time) * 0.025f) * pulse;
            }

            AudioClip clip = AudioClip.Create("Gloamkeep Ambient", sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private enum Waveform
        {
            Sine,
            Triangle,
            Square
        }

        private static AudioClip CreateTone(string name, float frequency, float duration, float volume, Waveform waveform)
        {
            const int sampleRate = 22050;
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[sampleCount];
            for (int index = 0; index < sampleCount; index++)
            {
                float time = (float)index / sampleRate;
                float phase = time * frequency;
                float sample;
                switch (waveform)
                {
                    case Waveform.Triangle:
                        sample = 2f * Mathf.Abs(2f * (phase - Mathf.Floor(phase + 0.5f))) - 1f;
                        break;
                    case Waveform.Square:
                        sample = Mathf.Sin(2f * Mathf.PI * phase) >= 0f ? 1f : -1f;
                        break;
                    default:
                        sample = Mathf.Sin(2f * Mathf.PI * phase);
                        break;
                }

                float envelope = Mathf.Sin(Mathf.PI * index / sampleCount);
                data[index] = sample * envelope * volume;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChord(string name, float duration, float volume, params float[] frequencies)
        {
            const int sampleRate = 22050;
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[sampleCount];
            for (int index = 0; index < sampleCount; index++)
            {
                float time = (float)index / sampleRate;
                float sample = 0f;
                for (int frequencyIndex = 0; frequencyIndex < frequencies.Length; frequencyIndex++)
                {
                    sample += Mathf.Sin(2f * Mathf.PI * frequencies[frequencyIndex] * time);
                }

                float envelope = Mathf.Sin(Mathf.PI * index / sampleCount);
                data[index] = sample / frequencies.Length * envelope * volume;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseTone(string name, float frequency, float duration, float volume)
        {
            const int sampleRate = 22050;
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[sampleCount];
            System.Random random = new System.Random(name.GetHashCode());
            for (int index = 0; index < sampleCount; index++)
            {
                float time = (float)index / sampleRate;
                float tonal = Mathf.Sin(2f * Mathf.PI * frequency * time);
                float noise = (float)random.NextDouble() * 2f - 1f;
                float envelope = 1f - (float)index / sampleCount;
                data[index] = (tonal * 0.55f + noise * 0.45f) * envelope * volume;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
