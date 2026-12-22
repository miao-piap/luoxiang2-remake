using System;
using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    [Serializable]
    public struct SfxEntry
    {
        public SfxId id;
        public AudioClip[] clips;
        [Range(0.1f, 1.5f)] public float volume;
    }

    [Serializable]
    public struct VoiceEntry
    {
        public string key;
        public AudioClip clip;
    }

    /// <summary>
    /// V31 Adaptive Studio Audio & Voice Director:
    /// - Dual-deck equal-power crossfading across 5 Japanese anime/JRPG music states (unscaledDeltaTime).
    /// - Perceptual squared volume sliders (BGM / SFX / Voice).
    /// - Smooth sidechain-style BGM ducking (1.0 -> 0.36) under active story voice acting.
    /// - 8-channel pooled SFX ring (pitch jitter on one hit never bends already-playing SFX!) + no consecutive clip repeat + subtle stereo pan.
    /// - Dedicated Story Voice (interrupts prior line, drives ducking) & rate-limited Combat Voice channels.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        [Header("Legacy Fallback")]
        public AudioClip bgmClip;
        public AudioClip ambientClip;

        [Header("V31 Adaptive Soundtrack (5 States)")]
        public AudioClip musicTitleStory;
        public AudioClip musicExplore;
        public AudioClip musicCombat;
        public AudioClip musicBoss;
        public AudioClip musicVictory;

        [Header("SFX & Chinese Voice Banks")]
        public SfxEntry[] sfxEntries;
        public VoiceEntry[] voiceEntries;

        public MusicState CurrentMusicState { get; private set; } = MusicState.TitleStory;
        public float CurrentDuckFactor => _duckFactor;
        public int LoadedMusicCount { get; private set; }
        public int LoadedVoiceCount => _voiceMap.Count;
        public bool IsStoryVoicePlaying => _storyVoiceSource != null && _storyVoiceSource.isPlaying;

        private const int SfxPoolSize = 8;
        private const float BaseBgmGain = 0.48f;
        private const float BaseAmbGain = 0.16f;
        private const float BaseVoiceGain = 0.96f;
        private const float DuckTarget = 0.36f;

        private AudioSource _bgmDeckA;
        private AudioSource _bgmDeckB;
        private int _activeDeck; // 0 = A, 1 = B
        private float _crossfadeElapsed = 1f;
        private float _crossfadeDuration = 0.9f;
        private float _duckFactor = 1f;

        private AudioSource _ambSource;
        private AudioSource[] _sfxPool;
        private int _sfxRingIdx;
        private AudioSource _storyVoiceSource;
        private AudioSource _combatVoiceSource;
        private double _lastCombatVoiceTime = -10.0;

        private readonly Dictionary<SfxId, SfxEntry> _map = new Dictionary<SfxId, SfxEntry>();
        private readonly Dictionary<SfxId, int> _lastClipIdx = new Dictionary<SfxId, int>();
        private readonly Dictionary<string, AudioClip> _voiceMap = new Dictionary<string, AudioClip>(StringComparer.Ordinal);

        private void Awake()
        {
            Instance = this;
            _bgmDeckA = CreateSource("BGM_DeckA", true, 0f, priority: 16);
            _bgmDeckB = CreateSource("BGM_DeckB", true, 0f, priority: 16);
            _ambSource = CreateSource("Ambience", true, 0f, priority: 96);

            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
                _sfxPool[i] = CreateSource($"SFX_Pool_{i}", false, 1f, priority: 128);

            _storyVoiceSource = CreateSource("Voice_Story", false, BaseVoiceGain, priority: 48);
            _combatVoiceSource = CreateSource("Voice_Combat", false, BaseVoiceGain * 0.92f, priority: 64);

            _map.Clear();
            if (sfxEntries != null)
            {
                foreach (var e in sfxEntries)
                    _map[e.id] = e;
            }

            _voiceMap.Clear();
            if (voiceEntries != null)
            {
                foreach (var ve in voiceEntries)
                {
                    if (!string.IsNullOrEmpty(ve.key) && ve.clip != null)
                        _voiceMap[ve.key] = ve.clip;
                }
            }

            LoadedMusicCount = 0;
            if (musicTitleStory != null) LoadedMusicCount++;
            if (musicExplore != null) LoadedMusicCount++;
            if (musicCombat != null) LoadedMusicCount++;
            if (musicBoss != null) LoadedMusicCount++;
            if (musicVictory != null) LoadedMusicCount++;
        }

        private void Start()
        {
            ApplyVolumeSettings();
            if (ambientClip != null)
            {
                _ambSource.clip = ambientClip;
                _ambSource.Play();
            }

            AudioClip startClip = GetClipForState(MusicState.TitleStory);
            if (startClip != null)
            {
                CurrentMusicState = MusicState.TitleStory;
                _activeDeck = 0;
                _bgmDeckA.clip = startClip;
                _bgmDeckA.loop = true;
                _bgmDeckA.Play();
                _crossfadeElapsed = _crossfadeDuration;
                UpdateDeckVolumes();
            }
        }

        private void Update()
        {
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool dirty = false;

            if (_crossfadeElapsed < _crossfadeDuration)
            {
                _crossfadeElapsed = Mathf.Min(_crossfadeDuration, _crossfadeElapsed + udt);
                dirty = true;
                if (_crossfadeElapsed >= _crossfadeDuration)
                {
                    AudioSource idle = _activeDeck == 0 ? _bgmDeckB : _bgmDeckA;
                    if (idle != null && idle.isPlaying) idle.Stop();
                }
            }

            float targetDuck = IsStoryVoicePlaying ? DuckTarget : 1f;
            if (!Mathf.Approximately(_duckFactor, targetDuck))
            {
                float speed = targetDuck < _duckFactor ? 7.5f : 2.8f; // fast dip, smooth recovery (~0.35s)
                _duckFactor = Mathf.MoveTowards(_duckFactor, targetDuck, speed * udt);
                dirty = true;
            }

            if (dirty)
                UpdateDeckVolumes();
        }

        public AudioClip GetClipForState(MusicState state)
        {
            AudioClip chosen = state switch
            {
                MusicState.TitleStory => musicTitleStory,
                MusicState.Explore => musicExplore,
                MusicState.Combat => musicCombat,
                MusicState.Boss => musicBoss,
                MusicState.Victory => musicVictory,
                _ => musicTitleStory
            };
            if (chosen != null) return chosen;
            return bgmClip;
        }

        public void TransitionMusic(MusicState state, float fadeSec = 0.9f)
        {
            AudioClip nextClip = GetClipForState(state);
            if (nextClip == null) return;

            AudioSource curDeck = _activeDeck == 0 ? _bgmDeckA : _bgmDeckB;
            if (CurrentMusicState == state && curDeck != null && curDeck.clip == nextClip && curDeck.isPlaying)
                return;

            CurrentMusicState = state;
            bool shouldLoop = state != MusicState.Victory;

            if (curDeck == null || !curDeck.isPlaying || fadeSec <= 0.02f)
            {
                if (_bgmDeckA != null) _bgmDeckA.Stop();
                if (_bgmDeckB != null) _bgmDeckB.Stop();
                _activeDeck = 0;
                _bgmDeckA.clip = nextClip;
                _bgmDeckA.loop = shouldLoop;
                _bgmDeckA.Play();
                _crossfadeDuration = 0.05f;
                _crossfadeElapsed = _crossfadeDuration;
                UpdateDeckVolumes();
                return;
            }

            int nextDeckIdx = 1 - _activeDeck;
            AudioSource nextDeck = nextDeckIdx == 0 ? _bgmDeckA : _bgmDeckB;
            nextDeck.clip = nextClip;
            nextDeck.loop = shouldLoop;
            nextDeck.volume = 0f;
            nextDeck.Play();

            _activeDeck = nextDeckIdx;
            _crossfadeDuration = Mathf.Max(0.05f, fadeSec);
            _crossfadeElapsed = 0f;
            UpdateDeckVolumes();
        }

        public void ApplyVolumeSettings()
        {
            UpdateDeckVolumes();
            float b = SquaredPerceptual(SaveService.Data.bgmVolume);
            float v = SquaredPerceptual(SaveService.Data.voiceVolume);
            if (_ambSource != null) _ambSource.volume = BaseAmbGain * b * _duckFactor;
            if (_storyVoiceSource != null) _storyVoiceSource.volume = BaseVoiceGain * v;
            if (_combatVoiceSource != null) _combatVoiceSource.volume = BaseVoiceGain * 0.92f * v;
        }

        private void UpdateDeckVolumes()
        {
            float b = SquaredPerceptual(SaveService.Data.bgmVolume);
            float t = _crossfadeDuration > 0.001f ? Mathf.Clamp01(_crossfadeElapsed / _crossfadeDuration) : 1f;
            // Equal-power crossfade preserves perceived loudness through midpoint
            float inGain = Mathf.Sin(t * Mathf.PI * 0.5f);
            float outGain = Mathf.Cos(t * Mathf.PI * 0.5f);
            float master = BaseBgmGain * b * _duckFactor;

            if (_bgmDeckA != null)
                _bgmDeckA.volume = master * (_activeDeck == 0 ? inGain : outGain);
            if (_bgmDeckB != null)
                _bgmDeckB.volume = master * (_activeDeck == 1 ? inGain : outGain);
            if (_ambSource != null)
                _ambSource.volume = BaseAmbGain * b * _duckFactor;
        }

        private static float SquaredPerceptual(float slider01)
        {
            float c = Mathf.Clamp01(slider01);
            return c * c;
        }

        private AudioSource CreateSource(string childName, bool loop, float vol, int priority = 128)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = loop;
            src.playOnAwake = false;
            src.volume = vol;
            src.priority = priority;
            src.spatialBlend = 0f;
            return src;
        }

        public void PlayStoryVoice(string key)
        {
            if (_storyVoiceSource == null || string.IsNullOrEmpty(key)) return;
            if (!_voiceMap.TryGetValue(key, out var clip) || clip == null) return;

            _storyVoiceSource.Stop();
            _storyVoiceSource.clip = clip;
            _storyVoiceSource.pitch = 1f;
            _storyVoiceSource.volume = BaseVoiceGain * SquaredPerceptual(SaveService.Data.voiceVolume);
            _storyVoiceSource.Play();
        }

        public void StopStoryVoice()
        {
            if (_storyVoiceSource != null && _storyVoiceSource.isPlaying)
                _storyVoiceSource.Stop();
        }

        public void PlayCombatVoice(string key, float pitchJitter = 0.04f)
        {
            if (_combatVoiceSource == null || string.IsNullOrEmpty(key)) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now - _lastCombatVoiceTime < 0.45) return;
            if (!_voiceMap.TryGetValue(key, out var clip) || clip == null) return;

            _lastCombatVoiceTime = now;
            _combatVoiceSource.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            _combatVoiceSource.volume = BaseVoiceGain * 0.92f * SquaredPerceptual(SaveService.Data.voiceVolume);
            _combatVoiceSource.PlayOneShot(clip, 1f);
        }

        public void Play(SfxId id, float pitchJitter = 0.06f, float worldX = float.NaN)
        {
            if (_sfxPool == null || _sfxPool.Length == 0 || !_map.TryGetValue(id, out var entry))
                return;
            if (entry.clips == null || entry.clips.Length == 0)
                return;

            int idx = PickNonRepeatingClipIndex(id, entry.clips.Length);
            var clip = entry.clips[idx];
            if (clip == null) return;

            var src = _sfxPool[_sfxRingIdx];
            _sfxRingIdx = (_sfxRingIdx + 1) % _sfxPool.Length;
            if (src == null) return;

            float pan = 0f;
            if (!float.IsNaN(worldX) && Camera.main != null)
                pan = Mathf.Clamp((worldX - Camera.main.transform.position.x) / 14f, -0.45f, 0.45f);

            src.panStereo = pan;
            src.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            src.volume = (entry.volume > 0f ? entry.volume : 0.8f) * SquaredPerceptual(SaveService.Data.sfxVolume);
            src.PlayOneShot(clip, 1f);
        }

        private int PickNonRepeatingClipIndex(SfxId id, int count)
        {
            if (count <= 1) return 0;
            _lastClipIdx.TryGetValue(id, out int prev);
            int idx = UnityEngine.Random.Range(0, count);
            if (idx == prev)
                idx = (idx + 1 + UnityEngine.Random.Range(0, count - 1)) % count;
            _lastClipIdx[id] = idx;
            return idx;
        }
    }
}
