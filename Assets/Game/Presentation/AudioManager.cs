using System.Collections;
using Ludo.Logic.Audio;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>
    /// Plays the synthesised sounds. Clips are generated one per frame at startup (so launch never stalls),
    /// sound effects use a small round-robin pool, music loops on its own source with its own volume.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        const int PoolSize = 8;

        readonly AudioClip[] clips = new AudioClip[SoundBank.SfxCount];
        AudioClip musicClip;
        AudioSource music;
        AudioSource[] pool;
        int next;
        bool musicWanted;

        public float MusicVolume { get; private set; } = 0.6f;
        public float SfxVolume { get; private set; } = 0.9f;
        public bool Ready { get; private set; }

        public IEnumerator Build(float musicVolume, float sfxVolume)
        {
            MusicVolume = musicVolume;
            SfxVolume = sfxVolume;

            if (FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            music.spatialBlend = 0f;
            music.volume = MusicVolume;

            pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                pool[i] = gameObject.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 0f;
            }

            for (int i = 0; i < SoundBank.SfxCount; i++)
            {
                clips[i] = MakeClip(((Sfx)i).ToString(), SoundBank.Generate((Sfx)i));
                yield return null;
            }
            musicClip = MakeClip("Music", SoundBank.GenerateMusic());
            music.clip = musicClip;
            Ready = true;
            if (musicWanted) music.Play();
        }

        static AudioClip MakeClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, Synth.Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Play(Sfx sfx, float pitch = 1f, float gain = 1f)
        {
            var clip = clips[(int)sfx];
            if (clip == null) return;
            var src = pool[next];
            next = (next + 1) % PoolSize;
            src.pitch = pitch;
            src.volume = Mathf.Clamp01(SfxVolume * gain);
            src.clip = clip;
            src.Play();
        }

        public void StartMusic()
        {
            musicWanted = true;
            if (Ready && !music.isPlaying) music.Play();
        }

        public void SetMusicVolume(float v)
        {
            MusicVolume = Mathf.Clamp01(v);
            if (music != null) music.volume = MusicVolume;
        }

        public void SetSfxVolume(float v) => SfxVolume = Mathf.Clamp01(v);

        void OnApplicationPause(bool paused) => AudioListener.pause = paused;
    }
}
