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
    /// V32 Studio Adaptive Audio Director (TTS Voice Acting cleanly removed per client request):
    /// - Dual-deck equal-power crossfading across 5 Japanese anime/JRPG PeriTune + Victory tracks (unscaledDeltaTime).
    /// - Perceptual squared volume sliders (BGM / SFX).
    /// - 8-channel pooled SFX ring (pitch jitter on one hit never bends already-playing SFX!) + no consecutive clip repeat + subtle stereo pan.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        [Header("Legacy Fallback")]
        public AudioClip bgmClip;
        public AudioClip ambientClip;

        [Header("Adaptive Soundtrack (5 States)")]
        public AudioClip musicTitleStory;
        public AudioClip musicExplore;
        public AudioClip musicCombat;
        public AudioClip musicBoss;
        public AudioClip musicVictory;

        [Header("SFX Banks")]
        public SfxEntry[] sfxEntries;

        [Header("Voice Acting (Japanese, keyed by loc/voice key)")]
        public VoiceEntry[] voiceEntries;

        public MusicState CurrentMusicState { get; private set; } = MusicState.TitleStory;
        public int LoadedMusicCount { get; private set; }

        private const int SfxPoolSize = 8;
        private const float BaseBgmGain = 0.48f;
        private const float BaseAmbGain = 0.16f;

        private AudioSource _bgmDeckA;
        private AudioSource _bgmDeckB;
        private int _activeDeck; // 0 = A, 1 = B
        private float _crossfadeElapsed = 1f;
        private float _crossfadeDuration = 0.9f;

        private AudioSource _ambSource;
        private AudioSource[] _sfxPool;
        private int _sfxRingIdx;
        private AudioSource _voiceSource;
        private AudioSource _battleVoiceSource;

        private readonly Dictionary<SfxId, SfxEntry> _map = new Dictionary<SfxId, SfxEntry>();
        private readonly Dictionary<SfxId, int> _lastClipIdx = new Dictionary<SfxId, int>();
        private readonly Dictionary<string, AudioClip> _voiceMap = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, int> _lastVoiceVariant = new Dictionary<string, int>();

        private void Awake()
        {
            Instance = this;
            _bgmDeckA = CreateSource("BGM_DeckA", true, 0f, priority: 16);
            _bgmDeckB = CreateSource("BGM_DeckB", true, 0f, priority: 16);
            _ambSource = CreateSource("Ambience", true, 0f, priority: 96);

            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
                _sfxPool[i] = CreateSource($"SFX_Pool_{i}", false, 1f, priority: 128);

            _voiceSource = CreateSource("Voice_Story", false, 1f, priority: 32);
            _battleVoiceSource = CreateSource("Voice_Battle", false, 1f, priority: 48);

            _map.Clear();
            if (sfxEntries != null)
            {
                foreach (var e in sfxEntries)
                    _map[e.id] = e;
            }

            _voiceMap.Clear();
            if (voiceEntries != null)
            {
                foreach (var e in voiceEntries)
                    if (!string.IsNullOrEmpty(e.key) && e.clip != null)
                        _voiceMap[e.key] = e.clip;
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
            if (_crossfadeElapsed >= _crossfadeDuration) return;
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _crossfadeElapsed = Mathf.Min(_crossfadeDuration, _crossfadeElapsed + udt);
            UpdateDeckVolumes();
            if (_crossfadeElapsed >= _crossfadeDuration)
            {
                AudioSource idle = _activeDeck == 0 ? _bgmDeckB : _bgmDeckA;
                if (idle != null && idle.isPlaying) idle.Stop();
            }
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
            float v = VoiceGain();
            if (_voiceSource != null) _voiceSource.volume = v;
            if (_battleVoiceSource != null) _battleVoiceSource.volume = v;
        }

        private static float VoiceGain() => 0.95f * SquaredPerceptual(SaveService.Data.voiceVolume);

        public int LoadedVoiceCount => _voiceMap.Count;
        public bool HasVoice(string key) => !string.IsNullOrEmpty(key) && _voiceMap.ContainsKey(key);
        public bool IsStoryVoicePlaying => _voiceSource != null && _voiceSource.isPlaying;

        /// <summary>Story/dialogue voice: replaces whatever line was playing.</summary>
        public bool PlayVoice(string key)
        {
            if (_voiceSource == null || string.IsNullOrEmpty(key)) return false;
            if (!_voiceMap.TryGetValue(key, out var clip) || clip == null) return false;
            _voiceSource.Stop();
            _voiceSource.clip = clip;
            _voiceSource.pitch = 1f;
            _voiceSource.panStereo = 0f;
            _voiceSource.volume = VoiceGain();
            _voiceSource.Play();
            return true;
        }

        public void StopVoice()
        {
            if (_voiceSource != null && _voiceSource.isPlaying) _voiceSource.Stop();
        }

        /// <summary>Battle shout on its own channel; never cuts story dialogue.
        /// baseKey without variant suffix, e.g. "voice_luo_switch" with variants 3.</summary>
        public bool PlayBattleVoice(string baseKey, int variants = 1)
        {
            if (_battleVoiceSource == null || string.IsNullOrEmpty(baseKey)) return false;
            string key = baseKey;
            if (variants > 1)
            {
                _lastVoiceVariant.TryGetValue(baseKey, out int prev);
                int idx = UnityEngine.Random.Range(0, variants);
                if (idx == prev) idx = (idx + 1) % variants;
                _lastVoiceVariant[baseKey] = idx;
                key = $"{baseKey}_{idx}";
            }
            if (!_voiceMap.TryGetValue(key, out var clip) || clip == null) return false;
            _battleVoiceSource.Stop();
            _battleVoiceSource.clip = clip;
            _battleVoiceSource.pitch = 1f;
            _battleVoiceSource.panStereo = 0f;
            _battleVoiceSource.volume = VoiceGain();
            _battleVoiceSource.Play();
            return true;
        }

        private void UpdateDeckVolumes()
        {
            float b = SquaredPerceptual(SaveService.Data.bgmVolume);
            float t = _crossfadeDuration > 0.001f ? Mathf.Clamp01(_crossfadeElapsed / _crossfadeDuration) : 1f;
            float inGain = Mathf.Sin(t * Mathf.PI * 0.5f);
            float outGain = Mathf.Cos(t * Mathf.PI * 0.5f);
            float master = BaseBgmGain * b;

            if (_bgmDeckA != null)
                _bgmDeckA.volume = master * (_activeDeck == 0 ? inGain : outGain);
            if (_bgmDeckB != null)
                _bgmDeckB.volume = master * (_activeDeck == 1 ? inGain : outGain);
            if (_ambSource != null)
                _ambSource.volume = BaseAmbGain * b;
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

        public bool HasSfx(SfxId id) => _map.TryGetValue(id, out var e) && e.clips != null && e.clips.Length > 0;

        public void Play(SfxId id, float pitchOffset = 0f, float worldX = float.NaN)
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
            src.pitch = Mathf.Clamp(1f + pitchOffset + UnityEngine.Random.Range(-0.045f, 0.045f), 0.65f, 1.45f);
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
