using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FallingDodger.Audio
{
    public enum SFXType
    {
        PlayerHit,
        PlayerShieldHit,
        PlayerShieldBreak,
        PlayerExplosion,
        BossWarning,
        BossBeam,
        BossExplosion,
        HazardPulse,
        GoldPickup,
        RadioBeep,
        UIClick,
        UIModalOpen,
        UIModalClose,
        UIUpgradeSuccess,
        UIUpgradeError,
        GameOver
    }

    /// <summary>
    /// [오디오 통합 관리 시스템]
    /// - BGM & SFX 채널 분리 및 실시간 마스터/BGM/SFX 볼륨 조절
    /// - PlayerPrefs 기반 볼륨 설정 영구 저장 및 자동 로드
    /// - 16종 Kenney 효과음 사전 캐싱, 음량 노멀라이징 및 다중 채널 SFX 풀링 재생
    /// - 무전/대사 효과음 길이 단축(페이드아웃 트림) 전용 채널 지원
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const string PREFS_MASTER_VOL = "Audio_MasterVolume";
        private const string PREFS_BGM_VOL = "Audio_BGMVolume";
        private const string PREFS_SFX_VOL = "Audio_SFXVolume";

        [Header("볼륨 기본값 (0.0 ~ 1.0)")]
        [SerializeField] private float _masterVolume = 1.0f;
        [SerializeField] private float _bgmVolume = 0.7f;
        [SerializeField] private float _sfxVolume = 0.85f;

        [Header("오디오 소스 컴포넌트")]
        private AudioSource _bgmSource;
        private AudioSource _radioSource;
        private Coroutine _radioFadeCoroutine;
        private float _radioVolumeMultiplier = 1.0f;
        private List<AudioSource> _sfxPool = new List<AudioSource>();
        private const int SFX_POOL_SIZE = 10;

        [Header("BGM 클립")]
        [SerializeField] private AudioClip _mainBgmClip;

        [Header("SFX 클립 매핑")]
        private Dictionary<SFXType, AudioClip> _sfxClips = new Dictionary<SFXType, AudioClip>();

        // 클립별 체감 음량 밸런스 보정치 (피격음·보스 폭발음을 무전 소리 수준으로 증폭)
        private readonly Dictionary<SFXType, float> _sfxDefaultGains = new Dictionary<SFXType, float>
        {
            { SFXType.PlayerHit, 2.2f },
            { SFXType.PlayerShieldHit, 1.8f },
            { SFXType.PlayerShieldBreak, 2.1f },
            { SFXType.PlayerExplosion, 2.2f },
            { SFXType.BossWarning, 1.5f },
            { SFXType.BossBeam, 1.4f },
            { SFXType.BossExplosion, 2.5f },
            { SFXType.HazardPulse, 1.3f },
            { SFXType.GoldPickup, 1.2f },
            { SFXType.RadioBeep, 0.85f },
            { SFXType.UIClick, 1.4f },
            { SFXType.UIModalOpen, 1.25f },
            { SFXType.UIModalClose, 1.25f },
            { SFXType.UIUpgradeSuccess, 1.2f },
            { SFXType.UIUpgradeError, 1.25f },
            { SFXType.GameOver, 1.5f }
        };

        public float MasterVolume => _masterVolume;
        public float BGMVolume => _bgmVolume;
        public float SFXVolume => _sfxVolume;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeAudioSources();
                LoadVolumeSettings();
                LoadAllSFXClips();
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void InitializeAudioSources()
        {
            // BGM 전용 오디오 소스
            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;

            // 무전/대사 효과음 전용 오디오 소스 (길이 조절 및 중복 방지)
            _radioSource = gameObject.AddComponent<AudioSource>();
            _radioSource.loop = false;
            _radioSource.playOnAwake = false;

            // SFX 전용 오디오 소스 풀 (다중 효과음 동시 재생)
            for (int i = 0; i < SFX_POOL_SIZE; i++)
            {
                AudioSource sfxSrc = gameObject.AddComponent<AudioSource>();
                sfxSrc.loop = false;
                sfxSrc.playOnAwake = false;
                _sfxPool.Add(sfxSrc);
            }

            ApplyVolumes();
        }

        private void LoadVolumeSettings()
        {
            _masterVolume = PlayerPrefs.GetFloat(PREFS_MASTER_VOL, 1.0f);
            _bgmVolume = PlayerPrefs.GetFloat(PREFS_BGM_VOL, 0.7f);
            _sfxVolume = PlayerPrefs.GetFloat(PREFS_SFX_VOL, 0.85f);
            ApplyVolumes();
        }

        public void SaveVolumeSettings()
        {
            PlayerPrefs.SetFloat(PREFS_MASTER_VOL, _masterVolume);
            PlayerPrefs.SetFloat(PREFS_BGM_VOL, _bgmVolume);
            PlayerPrefs.SetFloat(PREFS_SFX_VOL, _sfxVolume);
            PlayerPrefs.Save();
        }

        private void ApplyVolumes()
        {
            if (_bgmSource != null)
            {
                _bgmSource.volume = _masterVolume * _bgmVolume;
            }

            float effectiveSfxVol = _masterVolume * _sfxVolume;
            foreach (var src in _sfxPool)
            {
                if (src != null)
                {
                    src.volume = effectiveSfxVol;
                }
            }

            if (_radioSource != null)
            {
                _radioSource.volume = Mathf.Clamp01(effectiveSfxVol * _radioVolumeMultiplier);
            }
        }

        public void SetMasterVolume(float volume)
        {
            _masterVolume = Mathf.Clamp01(volume);
            ApplyVolumes();
            SaveVolumeSettings();
        }

        public void SetBGMVolume(float volume)
        {
            _bgmVolume = Mathf.Clamp01(volume);
            ApplyVolumes();
            SaveVolumeSettings();
        }

        public void SetSFXVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
            ApplyVolumes();
            SaveVolumeSettings();
        }

        #region BGM & SFX 자동 로드 및 재생
        private void LoadAllSFXClips()
        {
#if UNITY_EDITOR
            if (_mainBgmClip == null)
            {
                _mainBgmClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/BGM/Mesmerizing Galaxy Loop.mp3");
            }
#endif

            RegisterClip(SFXType.PlayerHit, "Assets/Audio/SFX/sfx_player_hit.ogg");
            RegisterClip(SFXType.PlayerShieldHit, "Assets/Audio/SFX/sfx_player_shield_hit.ogg");
            RegisterClip(SFXType.PlayerShieldBreak, "Assets/Audio/SFX/sfx_player_shield_break.ogg");
            RegisterClip(SFXType.PlayerExplosion, "Assets/Audio/SFX/sfx_player_explosion.ogg");

            RegisterClip(SFXType.BossWarning, "Assets/Audio/SFX/sfx_boss_warning.ogg");
            RegisterClip(SFXType.BossBeam, "Assets/Audio/SFX/sfx_boss_beam.ogg");
            RegisterClip(SFXType.BossExplosion, "Assets/Audio/SFX/sfx_boss_explosion.ogg");
            RegisterClip(SFXType.HazardPulse, "Assets/Audio/SFX/sfx_hazard_pulse.ogg");

            RegisterClip(SFXType.GoldPickup, "Assets/Audio/SFX/sfx_gold_pickup.ogg");
            RegisterClip(SFXType.RadioBeep, "Assets/Audio/SFX/sfx_radio_beep.ogg");

            RegisterClip(SFXType.UIClick, "Assets/Audio/SFX/sfx_ui_click.ogg");
            RegisterClip(SFXType.UIModalOpen, "Assets/Audio/SFX/sfx_ui_modal_open.ogg");
            RegisterClip(SFXType.UIModalClose, "Assets/Audio/SFX/sfx_ui_modal_close.ogg");
            RegisterClip(SFXType.UIUpgradeSuccess, "Assets/Audio/SFX/sfx_ui_upgrade_success.ogg");
            RegisterClip(SFXType.UIUpgradeError, "Assets/Audio/SFX/sfx_ui_upgrade_error.ogg");
            RegisterClip(SFXType.GameOver, "Assets/Audio/SFX/sfx_game_over.ogg");
        }

        private void RegisterClip(SFXType type, string assetPath)
        {
#if UNITY_EDITOR
            AudioClip clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip != null)
            {
                _sfxClips[type] = clip;
            }
#endif
        }

        /// <summary>
        /// 지정된 타입의 SFX 효과음 재생 (클립별 음량 노멀라이징 자동 반영)
        /// </summary>
        public void PlaySFX(SFXType type, float volumeScale = 1.0f)
        {
            if (_sfxClips.TryGetValue(type, out AudioClip clip) && clip != null)
            {
                float defaultGain = _sfxDefaultGains.TryGetValue(type, out float g) ? g : 1.0f;
                PlaySFX(clip, defaultGain * volumeScale);
            }
        }

        /// <summary>
        /// 지정된 비율(예: 0.5f = 절반 길이)만큼만 재생 후 부드럽게 페이드아웃 (무전/대사 효과음용)
        /// </summary>
        public void PlaySFXTrimmed(SFXType type, float durationRatio = 0.5f, float volumeScale = 1.0f)
        {
            if (_radioSource == null) return;

            if (_sfxClips.TryGetValue(type, out AudioClip clip) && clip != null)
            {
                if (_radioFadeCoroutine != null)
                {
                    StopCoroutine(_radioFadeCoroutine);
                    _radioFadeCoroutine = null;
                }

                float defaultGain = _sfxDefaultGains.TryGetValue(type, out float g) ? g : 1.0f;
                float targetScale = Mathf.Clamp(defaultGain * volumeScale, 0f, 1.5f);
                float playDuration = Mathf.Max(0.15f, clip.length * Mathf.Clamp(durationRatio, 0.1f, 1.0f));

                _radioFadeCoroutine = StartCoroutine(PlayTrimmedRoutine(clip, playDuration, targetScale));
            }
        }

        private IEnumerator PlayTrimmedRoutine(AudioClip clip, float duration, float baseScale)
        {
            _radioSource.Stop();
            _radioSource.clip = clip;
            _radioVolumeMultiplier = baseScale;
            _radioSource.volume = Mathf.Clamp01(_masterVolume * _sfxVolume * _radioVolumeMultiplier);
            _radioSource.Play();

            float fadeTime = Mathf.Min(0.15f, duration * 0.25f);
            float holdTime = Mathf.Max(0f, duration - fadeTime);

            float elapsed = 0f;
            while (elapsed < holdTime)
            {
                elapsed += Time.unscaledDeltaTime;
                _radioSource.volume = Mathf.Clamp01(_masterVolume * _sfxVolume * _radioVolumeMultiplier);
                yield return null;
            }

            float fadeElapsed = 0f;
            while (fadeElapsed < fadeTime)
            {
                fadeElapsed += Time.unscaledDeltaTime;
                float t = 1f - Mathf.Clamp01(fadeElapsed / fadeTime);
                _radioSource.volume = Mathf.Clamp01(_masterVolume * _sfxVolume * _radioVolumeMultiplier * t);
                yield return null;
            }

            _radioSource.Stop();
            _radioVolumeMultiplier = 1.0f;
            _radioFadeCoroutine = null;
        }

        /// <summary>
        /// AudioClip 직접 재생 (이중 볼륨 감쇠 제거 및 1.0 이상 확실한 증폭 지원)
        /// </summary>
        public void PlaySFX(AudioClip clip, float volumeScale = 1.0f)
        {
            if (clip == null || volumeScale <= 0f) return;

            // 유휴 상태의 AudioSource 검색
            AudioSource targetSrc = null;
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                if (!_sfxPool[i].isPlaying)
                {
                    targetSrc = _sfxPool[i];
                    break;
                }
            }

            // 모든 소스가 재생 중이면 첫 번째 소스 사용
            if (targetSrc == null && _sfxPool.Count > 0)
            {
                targetSrc = _sfxPool[0];
            }

            if (targetSrc != null)
            {
                targetSrc.volume = _masterVolume * _sfxVolume;

                // volumeScale > 1.0f일 때 플랫폼별 클램핑을 피하고 확실한 증폭을 위해 분할 레이어 재생 (최대 3.0x)
                float remaining = Mathf.Clamp(volumeScale, 0f, 3.0f);
                while (remaining > 0.001f)
                {
                    float chunk = Mathf.Min(remaining, 1.0f);
                    targetSrc.PlayOneShot(clip, chunk);
                    remaining -= chunk;
                }
            }
        }

        public void PlayMainBGM()
        {
            if (_mainBgmClip != null)
            {
                PlayBGM(_mainBgmClip, loop: true);
            }
        }

        public void PlayBGM(AudioClip clip, bool loop = true)
        {
            if (_bgmSource == null || clip == null) return;

            if (_bgmSource.clip == clip && _bgmSource.isPlaying) return;

            _bgmSource.clip = clip;
            _bgmSource.loop = loop;
            _bgmSource.volume = _masterVolume * _bgmVolume;
            _bgmSource.Play();
        }

        public void StopBGM()
        {
            if (_bgmSource != null)
            {
                _bgmSource.Stop();
            }
        }
        #endregion
    }
}
