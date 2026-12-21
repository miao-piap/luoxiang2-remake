using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    [System.Serializable]
    public struct SfxEntry
    {
        public SfxId id;
        public AudioClip[] clips;
        [Range(0.1f, 1.5f)] public float volume;
    }

    /// <summary>
    /// Clean pooled audio director for BGM, dusk street ambience, and combat SFX.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        public AudioClip bgmClip;
        public AudioClip ambientClip;
        public SfxEntry[] sfxEntries;

        private AudioSource _bgmSource;
        private AudioSource _ambSource;
        private AudioSource _sfxSource;
        private readonly Dictionary<SfxId, SfxEntry> _map = new Dictionary<SfxId, SfxEntry>();

        private void Awake()
        {
            Instance = this;
            _bgmSource = CreateSource("BGM", true, 0.36f);
            _ambSource = CreateSource("Ambience", true, 0.24f);
            _sfxSource = CreateSource("SFX", false, 0.85f);

            if (sfxEntries != null)
            {
                foreach (var e in sfxEntries)
                    _map[e.id] = e;
            }
        }

        private void Start()
        {
            ApplyVolumeSettings();
            if (bgmClip != null)
            {
                _bgmSource.clip = bgmClip;
                _bgmSource.Play();
            }
            if (ambientClip != null)
            {
                _ambSource.clip = ambientClip;
                _ambSource.Play();
            }
        }

        public void ApplyVolumeSettings()
        {
            float bgm = SaveService.Data.bgmVolume;
            float sfx = SaveService.Data.sfxVolume;
            if (_bgmSource != null) _bgmSource.volume = 0.36f * bgm;
            if (_ambSource != null) _ambSource.volume = 0.24f * bgm;
            if (_sfxSource != null) _sfxSource.volume = 0.85f * sfx;
        }

        private AudioSource CreateSource(string childName, bool loop, float vol)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = loop;
            src.playOnAwake = false;
            src.volume = vol;
            src.spatialBlend = 0f;
            return src;
        }

        public void Play(SfxId id, float pitchJitter = 0.06f)
        {
            if (_sfxSource == null || !_map.TryGetValue(id, out var entry))
                return;
            if (entry.clips == null || entry.clips.Length == 0)
                return;
            var clip = entry.clips[Random.Range(0, entry.clips.Length)];
            if (clip == null) return;
            _sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            _sfxSource.PlayOneShot(clip, (entry.volume > 0f ? entry.volume : 0.8f) * SaveService.Data.sfxVolume);
        }
    }
}
