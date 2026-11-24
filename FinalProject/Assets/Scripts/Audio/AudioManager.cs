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
    /// - 16종 Kenney 효과음 사전 캐싱 및 다중 채널 SFX 풀링 재생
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
        private List<AudioSource> _sfxPool = new List<AudioSource>();
        private const int SFX_POOL_SIZE = 8;

        [Header("BGM 클립")]
        [SerializeField] private AudioClip _mainBgmClip;

        [Header("SFX 클립 매핑")]
        private Dictionary<SFXType, AudioClip> _sfxClips = new Dictionary<SFXType, AudioClip>();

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
        /// 지정된 타입의 SFX 효과음 재생 (풀링 기반)
        /// </summary>
        public void PlaySFX(SFXType type, float volumeScale = 1.0f)
        {
            if (_sfxClips.TryGetValue(type, out AudioClip clip) && clip != null)
            {
                PlaySFX(clip, volumeScale);
            }
        }

        /// <summary>
        /// AudioClip 직접 재생
        /// </summary>
        public void PlaySFX(AudioClip clip, float volumeScale = 1.0f)
        {
            if (clip == null) return;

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
                float finalVol = _masterVolume * _sfxVolume * Mathf.Clamp01(volumeScale);
                targetSrc.PlayOneShot(clip, finalVol);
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
