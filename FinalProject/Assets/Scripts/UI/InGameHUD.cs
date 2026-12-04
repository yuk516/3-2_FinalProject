using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using FallingDodger.Core;
using FallingDodger.Player;

namespace FallingDodger.UI
{
    /// <summary>
    /// [ASTRO SURVIVOR: EVOLUTION — Sci-Fi Tactical UI/UX 시스템]
    /// - Docs/design.md 가이드라인 전면 반영 (8px 그리드, Deep-Space Glassmorphism, 다크 드롭섀도우 가독성)
    /// - 1280x720 가상 해상도 매트릭스 고정 비율 유지
    /// - 전 버튼 마이크로 인터랙션(호버 리프트, 네온 글로우, 클릭 눌림, 모달 팝인 이징, 피격 비네트, 골드 펄스)
    /// </summary>
    public partial class InGameHUD : MonoBehaviour
    {
        public const float DESIGN_WIDTH = 1280f;
        public const float DESIGN_HEIGHT = 720f;

        // =========================================================================
        // 디자인 시스템 컬러 팔레트 (Deep-Space Sci-Fi Tactical Theme)
        // =========================================================================
        private static readonly Color COL_BG_SCRIM = new Color(0.02f, 0.04f, 0.08f, 0.72f);
        private static readonly Color COL_PANEL_DEEP = new Color(0.055f, 0.085f, 0.145f, 0.94f);
        private static readonly Color COL_PANEL_CARD = new Color(0.085f, 0.125f, 0.205f, 0.94f);
        private static readonly Color COL_PANEL_HEADER = new Color(0.09f, 0.15f, 0.25f, 0.98f);
        private static readonly Color COL_BORDER_SUBTLE = new Color(0.24f, 0.36f, 0.52f, 0.65f);

        private static readonly Color COL_CYAN = new Color(0.16f, 0.82f, 0.98f, 1f);
        private static readonly Color COL_AMBER = new Color(0.98f, 0.72f, 0.14f, 1f);
        private static readonly Color COL_ORANGE = new Color(0.98f, 0.45f, 0.12f, 1f);
        private static readonly Color COL_EMERALD = new Color(0.20f, 0.85f, 0.55f, 1f);
        private static readonly Color COL_CRIMSON = new Color(0.96f, 0.24f, 0.34f, 1f);
        private static readonly Color COL_PURPLE = new Color(0.68f, 0.42f, 1.0f, 1f);
        private static readonly Color COL_SLATE = new Color(0.55f, 0.64f, 0.76f, 1f);

        private static readonly Color COL_TEXT_PRIMARY = new Color(0.95f, 0.97f, 1.0f, 1f);
        private static readonly Color COL_TEXT_SECONDARY = new Color(0.66f, 0.75f, 0.86f, 1f);
        private static readonly Color COL_TEXT_MUTED = new Color(0.45f, 0.53f, 0.64f, 1f);

        private PlayerStats _playerStats;
        private GameManager _gameManager;

        // Kenney 아이콘 & 폰트 텍스처
        private Texture2D _starFilledTex;
        private Texture2D _starEmptyTex;
        private Texture2D _lifeIconTex;
        private Font _kenneyFont;

        // 비행기 텍스처 4종
        private Texture2D _shipBlueTex;
        private Texture2D _shipGreenTex;
        private Texture2D _shipOrangeTex;
        private Texture2D _shipRedTex;

        // 프로시저럴 라운드 글래스 / 네온 UI 텍스처
        private Texture2D _roundedPanelTex;
        private Texture2D _roundedBorderTex;
        private Texture2D _gradientVTex;
        private Texture2D _vignetteTex;
        private GUIStyle _roundedPanelStyle;
        private GUIStyle _roundedBorderStyle;
        private GUIStyle _labelBaseStyle;
        private GUIStyle _shadowLabelStyle;
        private GUIStyle _measureStyle;
        private readonly GUIContent _measureContent = new GUIContent();
        private bool _isInitialized = false;

        // 옵션 볼륨 캐시 (마스터 / BGM / SFX)
        private float _masterVolume = 1.0f;
        private float _bgmVolume = 0.7f;
        private float _sfxVolume = 0.85f;
        private float _lastSfxTestTime = -1f;

        // UX Game Feel & Juiciness 애니메이션 상태
        private GameState _lastTrackedState = GameState.Title;
        private float _modalOpenTime = 0f;
        private float _damageFlashAlpha = 0f;
        private float _goldPulseTimer = 0f;
        private int _lastKnownGold = -1;
        private UpgradeType _lastUpgradedType = UpgradeType.MaxHealth;
        private float _upgradeFlashTimer = 0f;
        private bool _isMouseHeld = false;
        private readonly Dictionary<string, float> _hoverStates = new Dictionary<string, float>();

        // 인게임 하단 라디오 무전 바
        private string _radioSpeaker = "";
        private string _radioMessage = "";
        private float _radioTimer = 0f;
        private int _lastRadioMilestone = -1;

        // 월드 좌표 기반 부유 텍스트 (빨간색 DODGE!, 보너스 골드 +G)
        private struct FloatingWorldText
        {
            public string Text;
            public Vector3 WorldPos;
            public Color Color;
            public float BaseAlpha;
            public int FontSize;
            public float Elapsed;
            public float Duration;
            public float RisePixels;
            public float JitterX;
        }
        private readonly List<FloatingWorldText> _floatingTexts = new List<FloatingWorldText>(8);

        private void PlayUISFX(FallingDodger.Audio.SFXType type, float volumeScale = 1.0f)
        {
            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.PlaySFX(type, volumeScale);
            }
        }

        private void Start()
        {
            _gameManager = GameManager.Instance;
            _playerStats = FindAnyObjectByType<PlayerStats>();
            SubscribePlayerEvents();

            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                _masterVolume = FallingDodger.Audio.AudioManager.Instance.MasterVolume;
                _bgmVolume = FallingDodger.Audio.AudioManager.Instance.BGMVolume;
                _sfxVolume = FallingDodger.Audio.AudioManager.Instance.SFXVolume;
            }

            LoadKenneyTextures();
            _modalOpenTime = Time.unscaledTime;
        }

        private void OnDestroy()
        {
            if (_playerStats != null)
            {
                _playerStats.OnPlayerDamaged -= HandlePlayerDamaged;
                _playerStats.OnPlayerDodged -= HandlePlayerDodged;
            }
            if (_gameManager != null)
            {
                _gameManager.OnBonusGoldEarned -= HandleBonusGoldEarned;
            }
        }

        private void SubscribePlayerEvents()
        {
            if (_playerStats != null)
            {
                _playerStats.OnPlayerDamaged -= HandlePlayerDamaged;
                _playerStats.OnPlayerDamaged += HandlePlayerDamaged;
                _playerStats.OnPlayerDodged -= HandlePlayerDodged;
                _playerStats.OnPlayerDodged += HandlePlayerDodged;
            }
            if (_gameManager != null)
            {
                _gameManager.OnBonusGoldEarned -= HandleBonusGoldEarned;
                _gameManager.OnBonusGoldEarned += HandleBonusGoldEarned;
            }
        }

        private void HandlePlayerDamaged()
        {
            _damageFlashAlpha = 0.85f;
        }

        /// <summary>
        /// 회피(DODGE) 성공 시 기체 피격 부위에 캐릭터의 절반 크기 반투명 빨간색 "DODGE!" 팝업 생성
        /// </summary>
        private void HandlePlayerDodged()
        {
            if (_playerStats == null) return;
            _floatingTexts.Add(new FloatingWorldText
            {
                Text = "DODGE!",
                WorldPos = _playerStats.transform.position + new Vector3(0f, 0.12f, 0f),
                Color = new Color(1f, 0.18f, 0.22f, 1f),
                BaseAlpha = 0.78f,
                FontSize = 24,
                Elapsed = 0f,
                Duration = 0.68f,
                RisePixels = 26f,
                JitterX = UnityEngine.Random.Range(-10f, 10f)
            });
        }

        private void HandleBonusGoldEarned(int amount)
        {
            if (_gameManager == null || _gameManager.CurrentState != GameState.Playing || _playerStats == null) return;
            _floatingTexts.Add(new FloatingWorldText
            {
                Text = $"+{amount}G",
                WorldPos = _playerStats.transform.position + new Vector3(0f, 0.55f, 0f),
                Color = COL_AMBER,
                BaseAlpha = 0.90f,
                FontSize = 18,
                Elapsed = 0f,
                Duration = 0.75f,
                RisePixels = 34f,
                JitterX = UnityEngine.Random.Range(-8f, 8f)
            });
        }

        private void LoadKenneyTextures()
        {
            _starFilledTex = FallingDodger.Utils.ResourceAssetLoader.LoadTexture("Sprites/kenney_ui-pack/PNG/Blue/Default/star");
            _starEmptyTex = FallingDodger.Utils.ResourceAssetLoader.LoadTexture("Sprites/kenney_ui-pack/PNG/Blue/Default/star_outline");
            _lifeIconTex = FallingDodger.Utils.ResourceAssetLoader.LoadTexture("Sprites/Kenney_SpaceShooter/PNG/UI/playerLife1_blue");
            _kenneyFont = FallingDodger.Utils.ResourceAssetLoader.LoadFont("Sprites/kenney_ui-pack/Font/Kenney Future");

            _shipBlueTex = FallingDodger.Utils.ResourceAssetLoader.LoadTexture("Sprites/Kenney_SpaceShooter/PNG/playerShip1_blue");
            _shipGreenTex = FallingDodger.Utils.ResourceAssetLoader.LoadTexture("Sprites/Kenney_SpaceShooter/PNG/playerShip1_green");
            _shipOrangeTex = FallingDodger.Utils.ResourceAssetLoader.LoadTexture("Sprites/Kenney_SpaceShooter/PNG/playerShip1_orange");
            _shipRedTex = FallingDodger.Utils.ResourceAssetLoader.LoadTexture("Sprites/Kenney_SpaceShooter/PNG/playerShip1_red");
        }


        private void Update()
        {
            if (_playerStats == null)
            {
                _playerStats = FindAnyObjectByType<PlayerStats>();
                SubscribePlayerEvents();
            }
            if (_gameManager == null)
            {
                _gameManager = GameManager.Instance;
                SubscribePlayerEvents();
            }

            // 피격 비네트 & UI 마이크로 이펙트 감쇠
            if (_damageFlashAlpha > 0f)
                _damageFlashAlpha = Mathf.Max(0f, _damageFlashAlpha - Time.unscaledDeltaTime * 2.4f);
            if (_goldPulseTimer > 0f)
                _goldPulseTimer = Mathf.Max(0f, _goldPulseTimer - Time.unscaledDeltaTime);
            if (_upgradeFlashTimer > 0f)
                _upgradeFlashTimer = Mathf.Max(0f, _upgradeFlashTimer - Time.unscaledDeltaTime);

            // 부유 텍스트 타이머 갱신 및 만료 제거
            for (int i = _floatingTexts.Count - 1; i >= 0; i--)
            {
                FloatingWorldText ft = _floatingTexts[i];
                ft.Elapsed += Time.deltaTime;
                if (ft.Elapsed >= ft.Duration)
                    _floatingTexts.RemoveAt(i);
                else
                    _floatingTexts[i] = ft;
            }

            if (_gameManager != null)
            {
                // 상태 전환 감지 -> 모달 팝인 애니메이션 트리거
                if (_gameManager.CurrentState != _lastTrackedState)
                {
                    _lastTrackedState = _gameManager.CurrentState;
                    _modalOpenTime = Time.unscaledTime;
                    _hoverStates.Clear();
                }

                // 골드 증가 감지 -> HUD 골드 펄스 트리거
                int curGold = _gameManager.CurrentGold;
                if (_lastKnownGold >= 0 && curGold > _lastKnownGold)
                {
                    _goldPulseTimer = 0.35f;
                }
                _lastKnownGold = curGold;

                // 라디오 무전 마일스톤
                if (_gameManager.CurrentState == GameState.Playing)
                {
                    float t = _gameManager.SurvivalTime;
                    int stage = _gameManager.CurrentStage;

                    if (_lastRadioMilestone < 0 && t >= 0.3f)
                    {
                        _lastRadioMilestone = 0;
                        TriggerRadio("HQ // 엘레나", GetStageRadioStart(stage), 3.8f);
                    }
                    else if (_lastRadioMilestone < 1 && t >= 15.0f)
                    {
                        _lastRadioMilestone = 1;
                        TriggerRadio("경보 // 엘레나", GetStageRadioHazard(stage), 3.8f);
                    }
                    else if (_lastRadioMilestone < 2 && t >= 25.0f)
                    {
                        _lastRadioMilestone = 2;
                        TriggerRadio("위험 경보 // 엘레나", GetStageRadioBoss(stage), 4.2f);
                    }
                }
                else
                {
                    _lastRadioMilestone = -1;
                    if (_floatingTexts.Count > 0) _floatingTexts.Clear();
                }

                if (_radioTimer > 0f)
                {
                    _radioTimer -= Time.deltaTime;
                }
            }
        }

        private float GetModalEase()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - _modalOpenTime) / 0.22f);
            // Smooth Ease-Out Cubic
            return 1f - Mathf.Pow(1f - t, 3f);
        }

        private void OnGUI()
        {
            if (_gameManager == null) return;
            InitStyles();

            if (_kenneyFont != null)
            {
                GUI.skin.font = _kenneyFont;
            }

            // New Input System 호환 마우스 눌림 상태 추적 (InvalidOperationException 방지)
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
                _isMouseHeld = true;
            else if (Event.current.type == EventType.MouseUp && Event.current.button == 0)
                _isMouseHeld = false;

            SetTextColor(GUI.skin.label, COL_TEXT_PRIMARY);
            SetTextColor(GUI.skin.box, COL_TEXT_PRIMARY);

            // [1280 x 720 가상 해상도 고정 매트릭스]
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;

            float scaleX = (float)Screen.width / DESIGN_WIDTH;
            float scaleY = (float)Screen.height / DESIGN_HEIGHT;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scaleX, scaleY, 1f));

            switch (_gameManager.CurrentState)
            {
                case GameState.Title:
                    RenderTitleWindow();
                    break;
                case GameState.StageSelect:
                    DrawModalScrim();
                    RenderStageSelectWindow();
                    break;
                case GameState.Briefing:
                    DrawModalScrim();
                    RenderBriefingWindow();
                    break;
                case GameState.Shop:
                    DrawModalScrim();
                    RenderShopWindow();
                    break;
                case GameState.ShipSelect:
                    DrawModalScrim();
                    RenderShipSelectWindow();
                    break;
                case GameState.Options:
                    DrawModalScrim();
                    RenderOptionsWindow();
                    break;
                case GameState.Playing:
                    RenderInGameHUD();
                    break;
                case GameState.Paused:
                    RenderInGameHUD();
                    DrawModalScrim();
                    RenderPauseWindow();
                    break;
                case GameState.GameOver:
                    RenderInGameHUD();
                    DrawModalScrim();
                    RenderGameOverWindow();
                    break;
                case GameState.StageClear:
                    RenderInGameHUD();
                    DrawModalScrim();
                    RenderStageClearWindow();
                    break;
            }

            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

    }
}
