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
    public class InGameHUD : MonoBehaviour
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
            }
        }

        private void SubscribePlayerEvents()
        {
            if (_playerStats != null)
            {
                _playerStats.OnPlayerDamaged -= HandlePlayerDamaged;
                _playerStats.OnPlayerDamaged += HandlePlayerDamaged;
            }
        }

        private void HandlePlayerDamaged()
        {
            _damageFlashAlpha = 0.85f;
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

        private void InitStyles()
        {
            if (_isInitialized) return;

            _roundedPanelTex = GenerateRoundedRectTexture(64, 12, false);
            _roundedBorderTex = GenerateRoundedRectTexture(64, 12, true);
            _gradientVTex = GenerateVerticalGradientTexture(64);
            _vignetteTex = GenerateEdgeVignetteTexture(128);

            _roundedPanelStyle = new GUIStyle();
            _roundedPanelStyle.normal.background = _roundedPanelTex;
            _roundedPanelStyle.border = new RectOffset(14, 14, 14, 14);

            _roundedBorderStyle = new GUIStyle();
            _roundedBorderStyle.normal.background = _roundedBorderTex;
            _roundedBorderStyle.border = new RectOffset(14, 14, 14, 14);

            _labelBaseStyle = new GUIStyle(GUI.skin.label);
            SetTextColor(_labelBaseStyle, COL_TEXT_PRIMARY);

            // GC 최적화: 프레임당 수십 회 발생하던 new GUIStyle 할당을 제거하기 위한 재사용 스타일 캐시
            _shadowLabelStyle = new GUIStyle(GUI.skin.label);
            _measureStyle = new GUIStyle(GUI.skin.label);

            _isInitialized = true;
        }

        private static Texture2D GenerateRoundedRectTexture(int size, int radius, bool borderOnly)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            float r = radius;
            float borderThickness = 2.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (size - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (size - 1 - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    float outerAlpha = Mathf.Clamp01(r - dist + 0.5f);
                    if (borderOnly)
                    {
                        float innerAlpha = Mathf.Clamp01((r - borderThickness) - dist + 0.5f);
                        float edgeAlpha = Mathf.Clamp01(outerAlpha - innerAlpha);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, edgeAlpha);
                    }
                    else
                    {
                        pixels[y * size + x] = new Color(1f, 1f, 1f, outerAlpha);
                    }
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateVerticalGradientTexture(int height)
        {
            Texture2D tex = new Texture2D(2, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[2 * height];
            for (int y = 0; y < height; y++)
            {
                // Unity Texture2D y=0 is bottom, y=height-1 is top
                float t = (float)y / (height - 1);
                float shade = Mathf.Lerp(0.76f, 1.12f, t);
                Color c = new Color(shade, shade, shade, 1f);
                pixels[y * 2] = c;
                pixels[y * 2 + 1] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateEdgeVignetteTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float alpha = Mathf.Pow(Mathf.Clamp01((edge - 0.52f) / 0.48f), 2.1f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private void SetTextColor(GUIStyle style, Color color)
        {
            if (style == null) return;
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
            style.onNormal.textColor = color;
            style.onHover.textColor = color;
            style.onActive.textColor = color;
            style.onFocused.textColor = color;
        }

        private void Update()
        {
            if (_playerStats == null)
            {
                _playerStats = FindAnyObjectByType<PlayerStats>();
                SubscribePlayerEvents();
            }
            if (_gameManager == null) _gameManager = GameManager.Instance;

            // 피격 비네트 & UI 마이크로 이펙트 감쇠
            if (_damageFlashAlpha > 0f)
                _damageFlashAlpha = Mathf.Max(0f, _damageFlashAlpha - Time.unscaledDeltaTime * 2.4f);
            if (_goldPulseTimer > 0f)
                _goldPulseTimer = Mathf.Max(0f, _goldPulseTimer - Time.unscaledDeltaTime);
            if (_upgradeFlashTimer > 0f)
                _upgradeFlashTimer = Mathf.Max(0f, _upgradeFlashTimer - Time.unscaledDeltaTime);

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

        #region 핵심 디자인 시스템 프리미티브 (Glassmorphism, Juicy Buttons, Shadow Typography)

        private void DrawModalScrim()
        {
            float ease = GetModalEase();
            GUI.color = new Color(COL_BG_SCRIM.r, COL_BG_SCRIM.g, COL_BG_SCRIM.b, COL_BG_SCRIM.a * ease);
            GUI.DrawTexture(new Rect(0, 0, DESIGN_WIDTH, DESIGN_HEIGHT), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        /// <summary>
        /// 깊이감 있는 Sci-Fi 다크 글래스 패널 (라운드 코너 + 그림자 + 상단 스페큘러 + 네온 테두리 + 코너 브래킷)
        /// </summary>
        private void DrawGlassPanel(Rect rect, Color fillColor, Color accentBorder, bool withCornerBrackets = true)
        {
            // 1. 소프트 드롭 섀도우
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.Box(new Rect(rect.x + 4, rect.y + 6, rect.width, rect.height), "", _roundedPanelStyle);

            // 2. 글래스 바디
            GUI.color = fillColor;
            GUI.Box(rect, "", _roundedPanelStyle);

            // 3. 상단 1px 미세 광택 하이라이트 (입체감)
            GUI.color = new Color(1f, 1f, 1f, 0.08f);
            GUI.DrawTexture(new Rect(rect.x + 12, rect.y + 2, rect.width - 24, 2), Texture2D.whiteTexture);

            // 4. 네온 외곽선
            GUI.color = accentBorder;
            GUI.Box(rect, "", _roundedBorderStyle);

            // 5. 전술 코너 브래킷 장식 (SF 조종석 감성)
            if (withCornerBrackets)
            {
                float bLen = 14f;
                float bTh = 2.5f;
                GUI.color = new Color(accentBorder.r, accentBorder.g, accentBorder.b, Mathf.Min(1f, accentBorder.a + 0.35f));
                // 좌상단
                GUI.DrawTexture(new Rect(rect.x - 1, rect.y - 1, bLen, bTh), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x - 1, rect.y - 1, bTh, bLen), Texture2D.whiteTexture);
                // 우상단
                GUI.DrawTexture(new Rect(rect.x + rect.width - bLen + 1, rect.y - 1, bLen, bTh), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x + rect.width - bTh + 1, rect.y - 1, bTh, bLen), Texture2D.whiteTexture);
                // 좌하단
                GUI.DrawTexture(new Rect(rect.x - 1, rect.y + rect.height - bTh + 1, bLen, bTh), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x - 1, rect.y + rect.height - bLen + 1, bTh, bLen), Texture2D.whiteTexture);
                // 우하단
                GUI.DrawTexture(new Rect(rect.x + rect.width - bLen + 1, rect.y + rect.height - bTh + 1, bLen, bTh), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x + rect.width - bTh + 1, rect.y + rect.height - bLen + 1, bTh, bLen), Texture2D.whiteTexture);
            }

            GUI.color = Color.white;
        }

        /// <summary>
        /// 표준 다크 글래스 모달 프레임 (헤더 바 + 액센트 라인 + 타이틀 드롭섀도우)
        /// </summary>
        private Rect DrawTacticalModal(Rect baseRect, string title, string subtitle, Color accentColor)
        {
            float ease = GetModalEase();
            float slideOffset = (1f - ease) * 18f;
            Rect rect = new Rect(baseRect.x, baseRect.y + slideOffset, baseRect.width, baseRect.height);

            DrawGlassPanel(rect, COL_PANEL_DEEP, new Color(accentColor.r, accentColor.g, accentColor.b, 0.75f), true);

            // 헤더 영역 (높이 56px — 8px 그리드 준수)
            Rect headerRect = new Rect(rect.x + 2, rect.y + 2, rect.width - 4, 54);
            GUI.color = COL_PANEL_HEADER;
            GUI.Box(headerRect, "", _roundedPanelStyle);

            // 헤더 하단 네온 디바이더
            GUI.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.85f);
            GUI.DrawTexture(new Rect(rect.x + 16, rect.y + 54, rect.width - 32, 2), Texture2D.whiteTexture);

            // 좌측 액센트 필 바
            GUI.DrawTexture(new Rect(rect.x + 24, rect.y + 15, 5, 26), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 메인 타이틀 (좌측 정렬, 선명한 그림자)
            DrawShadowLabel(new Rect(rect.x + 40, rect.y + 10, rect.width - 240, 36), title, 18, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_PRIMARY);

            // 우측 서브태그
            if (!string.IsNullOrEmpty(subtitle))
            {
                DrawShadowLabel(new Rect(rect.x + rect.width - 280, rect.y + 12, 256, 32), subtitle, 11, FontStyle.Bold, TextAnchor.MiddleRight, accentColor);
            }

            return rect;
        }

        /// <summary>
        /// 높은 가독성을 보장하는 드롭섀도우 텍스트 렌더러 (GC Zero 캐시 스타일 재사용)
        /// </summary>
        private void DrawShadowLabel(Rect rect, string text, int fontSize, FontStyle fontStyle, TextAnchor align, Color color, bool wordWrap = false, bool richText = false)
        {
            _shadowLabelStyle.font = _kenneyFont != null ? _kenneyFont : GUI.skin.font;
            _shadowLabelStyle.fontSize = fontSize;
            _shadowLabelStyle.fontStyle = fontStyle;
            _shadowLabelStyle.alignment = align;
            _shadowLabelStyle.wordWrap = wordWrap;
            _shadowLabelStyle.richText = richText;

            // 다크 드롭 섀도우 (게임 배경 위에서도 뚜렷한 대비 보장)
            if (!richText)
            {
                SetTextColor(_shadowLabelStyle, new Color(0f, 0f, 0f, 0.72f * color.a));
                GUI.Label(new Rect(rect.x + 1.5f, rect.y + 2f, rect.width, rect.height), text, _shadowLabelStyle);
            }

            SetTextColor(_shadowLabelStyle, color);
            GUI.Label(rect, text, _shadowLabelStyle);
        }

        /// <summary>
        /// Game Feel & Juiciness 적용 전술 버튼
        /// - 호버 시 부드러운 확장/네온 발광, 클릭 시 눌림 피드백, 비활성 상태 지원
        /// </summary>
        private bool DrawTacticalButton(Rect rect, string label, string id, Color accentColor, int fontSize = 18, bool isPrimary = false, bool isDisabled = false, string subLabel = null)
        {
            Vector2 mousePos = Event.current.mousePosition;
            bool isHover = !isDisabled && rect.Contains(mousePos);
            bool isPressed = isHover && _isMouseHeld;

            if (!_hoverStates.TryGetValue(id, out float hoverT)) hoverT = 0f;
            if (Event.current.type == EventType.Repaint)
            {
                float targetHover = isHover ? 1f : 0f;
                hoverT = Mathf.MoveTowards(hoverT, targetHover, Time.unscaledDeltaTime * 9f);
                _hoverStates[id] = hoverT;
            }

            // 호버 리프트 & 클릭 눌림 오프셋
            float expand = hoverT * 2.5f;
            float pressY = isPressed ? 2.5f : -hoverT * 1.5f;
            Rect drawRect = new Rect(rect.x - expand, rect.y + pressY - expand * 0.5f, rect.width + expand * 2f, rect.height + expand);

            // 1. 버튼 그림자 (클릭 시 얕아짐)
            float shadowY = isPressed ? 2f : 5f + hoverT * 2f;
            GUI.color = new Color(0f, 0f, 0f, isDisabled ? 0.25f : 0.55f);
            GUI.Box(new Rect(drawRect.x + 2, drawRect.y + shadowY, drawRect.width, drawRect.height), "", _roundedPanelStyle);

            // 2. 호버 외곽 글로우
            if (hoverT > 0.01f && !isDisabled)
            {
                GUI.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.22f * hoverT);
                GUI.Box(new Rect(drawRect.x - 4, drawRect.y - 4, drawRect.width + 8, drawRect.height + 8), "", _roundedPanelStyle);
            }

            // 3. 버튼 배경 필
            Color fillCol;
            if (isDisabled)
            {
                fillCol = new Color(0.12f, 0.15f, 0.20f, 0.75f);
            }
            else if (isPrimary)
            {
                fillCol = Color.Lerp(
                    new Color(accentColor.r * 0.82f, accentColor.g * 0.82f, accentColor.b * 0.82f, 0.96f),
                    new Color(Mathf.Min(1f, accentColor.r * 1.12f), Mathf.Min(1f, accentColor.g * 1.12f), Mathf.Min(1f, accentColor.b * 1.12f), 1f),
                    hoverT);
            }
            else
            {
                fillCol = Color.Lerp(
                    new Color(0.09f, 0.135f, 0.22f, 0.94f),
                    new Color(Mathf.Lerp(0.11f, accentColor.r * 0.42f, 0.85f), Mathf.Lerp(0.16f, accentColor.g * 0.42f, 0.85f), Mathf.Lerp(0.26f, accentColor.b * 0.42f, 0.85f), 0.98f),
                    hoverT);
            }

            GUI.color = fillCol;
            GUI.Box(drawRect, "", _roundedPanelStyle);

            // 4. 상단 광택 베벨 & 하단 깊이 립
            if (!isDisabled)
            {
                GUI.color = new Color(1f, 1f, 1f, isPrimary ? 0.26f : 0.12f + hoverT * 0.1f);
                GUI.DrawTexture(new Rect(drawRect.x + 12, drawRect.y + 2, drawRect.width - 24, 2), Texture2D.whiteTexture);

                GUI.color = new Color(0f, 0f, 0f, 0.28f);
                GUI.DrawTexture(new Rect(drawRect.x + 10, drawRect.y + drawRect.height - 4, drawRect.width - 20, 3), Texture2D.whiteTexture);
            }

            // 5. 네온 테두리
            Color borderCol = isDisabled
                ? new Color(0.28f, 0.33f, 0.40f, 0.55f)
                : new Color(accentColor.r, accentColor.g, accentColor.b, isPrimary ? 0.95f : (0.55f + hoverT * 0.45f));
            GUI.color = borderCol;
            GUI.Box(drawRect, "", _roundedBorderStyle);

            // 6. 좌우 호버 에너지 사이드바
            if (!isDisabled && hoverT > 0.05f)
            {
                float barH = (drawRect.height - 16f) * hoverT;
                float barY = drawRect.y + (drawRect.height - barH) * 0.5f;
                GUI.color = new Color(1f, 1f, 1f, 0.85f * hoverT);
                GUI.DrawTexture(new Rect(drawRect.x + 5, barY, 3, barH), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(drawRect.x + drawRect.width - 8, barY, 3, barH), Texture2D.whiteTexture);
            }

            GUI.color = Color.white;

            // 7. 텍스트 렌더링 (Primary 밝은 노랑/시안 계통도 고대비 보장)
            Color textCol = isDisabled ? COL_TEXT_MUTED : COL_TEXT_PRIMARY;
            if (string.IsNullOrEmpty(subLabel))
            {
                DrawShadowLabel(drawRect, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, textCol);
            }
            else
            {
                DrawShadowLabel(new Rect(drawRect.x, drawRect.y + 4, drawRect.width, drawRect.height * 0.54f), label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, textCol);
                DrawShadowLabel(new Rect(drawRect.x, drawRect.y + drawRect.height * 0.48f, drawRect.width, drawRect.height * 0.44f), subLabel, Mathf.Max(11, fontSize - 6), FontStyle.Bold, TextAnchor.MiddleCenter, isDisabled ? COL_TEXT_MUTED : new Color(0.95f, 0.97f, 1f, 0.85f));
            }

            // 8. 투명 히트 버튼으로 클릭 이벤트 수신
            if (isDisabled) return false;
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        /// <summary>
        /// 세그먼트 게이지 바 (스탯 레벨 / 체력 칸 / 실드 칸 시각화)
        /// </summary>
        private void DrawSegmentedBar(Rect rect, int current, int max, Color filledColor, Color emptyColor, float gap = 4f)
        {
            if (max <= 0) return;
            int clampedMax = Mathf.Clamp(max, 1, 16);
            float segW = (rect.width - gap * (clampedMax - 1)) / clampedMax;

            for (int i = 0; i < clampedMax; i++)
            {
                Rect segRect = new Rect(rect.x + i * (segW + gap), rect.y, segW, rect.height);
                bool filled = i < current;
                GUI.color = filled ? filledColor : emptyColor;
                GUI.DrawTexture(segRect, Texture2D.whiteTexture);

                if (filled)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.35f);
                    GUI.DrawTexture(new Rect(segRect.x, segRect.y, segRect.width, 2f), Texture2D.whiteTexture);
                }
            }
            GUI.color = Color.white;
        }

        /// <summary>
        /// 커스텀 Sci-Fi 글로우 슬라이더 (옵션 볼륨 조절용)
        /// </summary>
        private float DrawTacticalSlider(Rect rect, string label, float value, Color accentColor)
        {
            // 상단 라벨 & 우측 퍼센트 배지
            DrawShadowLabel(new Rect(rect.x, rect.y, rect.width - 80, 22), label, 13, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_PRIMARY);
            DrawShadowLabel(new Rect(rect.x + rect.width - 80, rect.y, 80, 22), $"{Mathf.RoundToInt(value * 100)}%", 14, FontStyle.Bold, TextAnchor.MiddleRight, accentColor);

            // 슬라이더 트랙 영역
            Rect trackRect = new Rect(rect.x, rect.y + 28, rect.width, 12);
            GUI.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);
            GUI.DrawTexture(trackRect, Texture2D.whiteTexture);
            DrawBorder(trackRect, new Color(0.25f, 0.35f, 0.48f, 0.7f), 1);

            // 채워진 게이지
            float fillW = Mathf.Clamp01(value) * (trackRect.width - 2);
            if (fillW > 1f)
            {
                GUI.color = accentColor;
                GUI.DrawTexture(new Rect(trackRect.x + 1, trackRect.y + 1, fillW, trackRect.height - 2), Texture2D.whiteTexture);
            }

            // 마우스 드래그/클릭 처리
            Rect hitRect = new Rect(trackRect.x - 8, trackRect.y - 8, trackRect.width + 16, trackRect.height + 16);
            float newValue = value;
            Event e = Event.current;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && hitRect.Contains(e.mousePosition))
            {
                newValue = Mathf.Clamp01((e.mousePosition.x - trackRect.x) / trackRect.width);
                e.Use();
            }

            // 네온 노브 핸들
            float knobX = trackRect.x + Mathf.Clamp01(newValue) * trackRect.width - 7f;
            Rect knobRect = new Rect(knobX, trackRect.y - 4f, 14f, 20f);
            GUI.color = COL_TEXT_PRIMARY;
            GUI.Box(knobRect, "", _roundedPanelStyle);
            GUI.color = accentColor;
            GUI.Box(knobRect, "", _roundedBorderStyle);
            GUI.color = Color.white;

            return newValue;
        }
        #endregion

        #region 1. 타이틀 화면 (Title Window — 8px Grid & Deep-Space Cockpit Layout)
        private void RenderTitleWindow()
        {
            // [A. 좌측 패널]: 파일럿 텔레메트리 상태창 (x:40, y:40, w:368, h:640)
            DrawPilotStatusBox(new Rect(40, 40, 368, 640));

            // [B. 우상단 히어로 배너]: 타이틀 로고 크레스트 (x:440, y:40, w:800, h:208)
            DrawGameTitleBox(new Rect(440, 40, 800, 208));

            // [C. 우하단 메인 액션 메뉴]: 8px 그리드 정렬 4단 전술 메뉴
            float btnX = 520f;
            float btnW = 640f;

            // 1. Hero Primary CTA — GAME START (솔라 오렌지, 펄스 테두리)
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 3.2f);
            Color startGlow = new Color(COL_ORANGE.r, COL_ORANGE.g * pulse, COL_ORANGE.b, 1f);
            if (DrawTacticalButton(new Rect(btnX, 280, btnW, 72), "GAME START", "title_start", startGlow, fontSize: 24, isPrimary: true, subLabel: "출격 구역 선택 (SECTOR SELECT)"))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenStageSelect();
            }

            // 2. 2분할 서브 메뉴 — SHOP & HANGAR
            float halfW = (btnW - 16f) / 2f;
            if (DrawTacticalButton(new Rect(btnX, 368, halfW, 64), "SHOP (상점)", "title_shop", COL_AMBER, fontSize: 18, subLabel: "스탯 영구 강화"))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenShop();
            }

            if (DrawTacticalButton(new Rect(btnX + halfW + 16f, 368, halfW, 64), "HANGAR (격납고)", "title_hangar", COL_CYAN, fontSize: 18, subLabel: "기체 & 패시브 변경"))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenShipSelect();
            }

            // 3. OPTIONS
            if (DrawTacticalButton(new Rect(btnX, 448, btnW, 56), "OPTIONS (환경 설정)", "title_options", COL_EMERALD, fontSize: 17))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenOptions();
            }

            // 4. QUIT GAME
            if (DrawTacticalButton(new Rect(btnX, 520, btnW, 52), "QUIT GAME (종료)", "title_quit", COL_SLATE, fontSize: 15))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.QuitGame();
            }

            // 하단 조작키 텔레메트리 필 바
            Rect guideBar = new Rect(btnX, 600, btnW, 40);
            DrawGlassPanel(guideBar, new Color(0.05f, 0.08f, 0.14f, 0.85f), new Color(0.22f, 0.35f, 0.50f, 0.55f), false);
            DrawShadowLabel(guideBar, "MOVE: A / D  또는  ← / →     |     PAUSE / BACK: ESC", 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_TEXT_SECONDARY);
        }

        private void DrawPilotStatusBox(Rect rect)
        {
            DrawGlassPanel(rect, COL_PANEL_DEEP, new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.65f), true);

            // 헤더 바
            Rect header = new Rect(rect.x + 2, rect.y + 2, rect.width - 4, 44);
            GUI.color = COL_PANEL_HEADER;
            GUI.Box(header, "", _roundedPanelStyle);
            GUI.color = new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.75f);
            GUI.DrawTexture(new Rect(rect.x + 16, rect.y + 44, rect.width - 32, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;
            DrawShadowLabel(header, "PILOT TELEMETRY // ASTRO-1", 13, FontStyle.Bold, TextAnchor.MiddleCenter, COL_CYAN);

            // 기체 홀로그램 받침 카드
            Rect shipPedestal = new Rect(rect.x + 24, rect.y + 56, rect.width - 48, 128);
            DrawGlassPanel(shipPedestal, new Color(0.04f, 0.07f, 0.13f, 0.9f), new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.35f), false);

            string shipColor = UpgradeManager.Instance != null ? UpgradeManager.Instance.CurrentShipColor : "blue";
            Texture2D curShipTex = GetShipTexture(shipColor);
            if (curShipTex != null)
            {
                float hoverBob = Mathf.Sin(Time.unscaledTime * 2.6f) * 4f;
                Rect shipRect = new Rect(shipPedestal.x + (shipPedestal.width - 76) / 2, shipPedestal.y + 12 + hoverBob, 76, 76);
                GUI.DrawTexture(shipRect, curShipTex, ScaleMode.ScaleToFit);
            }
            DrawShadowLabel(new Rect(shipPedestal.x + 8, shipPedestal.y + 96, shipPedestal.width - 16, 24), GetShipDisplayName(shipColor), 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_TEXT_PRIMARY);

            // 골드 보유 필 배지
            int gold = _gameManager != null ? _gameManager.CurrentGold : 0;
            Rect goldPill = new Rect(rect.x + 24, rect.y + 196, rect.width - 48, 40);
            DrawGlassPanel(goldPill, new Color(0.14f, 0.11f, 0.04f, 0.92f), new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.75f), false);
            DrawShadowLabel(goldPill, $"★  {gold:N0}  GOLD", 16, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);

            // 6대 스탯 행 (세그먼트 진행 바 포함, 8px 간격)
            float statY = rect.y + 252;
            float rowH = 54;

            DrawStatRow(rect.x + 24, statY + rowH * 0, rect.width - 48, "최대 체력 (HP)", UpgradeType.MaxHealth, COL_CRIMSON);
            DrawStatRow(rect.x + 24, statY + rowH * 1, rect.width - 48, "이동 속도 (SPD)", UpgradeType.MoveSpeed, COL_CYAN);
            DrawStatRow(rect.x + 24, statY + rowH * 2, rect.width - 48, "무적 시간 (INV)", UpgradeType.Invincibility, COL_AMBER);
            DrawStatRow(rect.x + 24, statY + rowH * 3, rect.width - 48, "임시 실드 (SHD)", UpgradeType.MaxShield, new Color(0.45f, 0.72f, 1f));
            DrawStatRow(rect.x + 24, statY + rowH * 4, rect.width - 48, "회피 확률 (DDG)", UpgradeType.DodgeChance, COL_EMERALD);
            DrawStatRow(rect.x + 24, statY + rowH * 5, rect.width - 48, "골드 배율 (GLD)", UpgradeType.GoldMultiplier, COL_ORANGE);

            // 하단 안내 문구
            DrawShadowLabel(new Rect(rect.x + 16, rect.y + 596, rect.width - 32, 28), "[SHOP]에서 나노 골드로 기체 성능을 영구 강화하세요", 11, FontStyle.Normal, TextAnchor.MiddleCenter, COL_TEXT_SECONDARY);
        }

        private void DrawStatRow(float x, float y, float w, string label, UpgradeType type, Color accentColor)
        {
            int lv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetLevel(type) : 0;
            int maxLv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetMaxLevel(type) : 5;
            string shipColor = UpgradeManager.Instance != null ? UpgradeManager.Instance.CurrentShipColor : "blue";
            string baseValStr = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetBaseStatDisplayString(type) : "-";

            string bonusValStr = "";
            Color bonusColor = Color.white;
            if (UpgradeManager.Instance != null)
            {
                switch (type)
                {
                    case UpgradeType.MaxHealth:
                        int bHp = UpgradeManager.Instance.GetShipPassiveBonusHealth(shipColor);
                        if (bHp > 0) { bonusValStr = $" +{bHp}"; bonusColor = COL_EMERALD; }
                        break;
                    case UpgradeType.MoveSpeed:
                        float bSpd = UpgradeManager.Instance.GetShipPassiveBonusSpeed(shipColor);
                        if (bSpd > 0f) { bonusValStr = $" +{bSpd:F1}"; bonusColor = COL_CYAN; }
                        break;
                    case UpgradeType.DodgeChance:
                        float bDdg = UpgradeManager.Instance.GetShipPassiveBonusDodge(shipColor);
                        if (bDdg > 0f) { bonusValStr = $" +{Mathf.RoundToInt(bDdg * 100)}%"; bonusColor = COL_CRIMSON; }
                        break;
                    case UpgradeType.GoldMultiplier:
                        float bGld = UpgradeManager.Instance.GetShipPassiveBonusGold(shipColor);
                        if (bGld > 0f) { bonusValStr = $" +{bGld:F1}"; bonusColor = COL_AMBER; }
                        break;
                }
            }

            // 상단 텍스트: 좌측 스탯명, 우측 수치 (+패시브 보너스)
            DrawShadowLabel(new Rect(x, y, w * 0.52f, 20), label, 12, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_PRIMARY);

            float valX = x + w * 0.52f;
            float valW = w * 0.48f;
            if (string.IsNullOrEmpty(bonusValStr))
            {
                DrawShadowLabel(new Rect(valX, y, valW, 20), baseValStr, 12, FontStyle.Bold, TextAnchor.MiddleRight, COL_TEXT_PRIMARY);
            }
            else
            {
                _measureStyle.font = _kenneyFont != null ? _kenneyFont : GUI.skin.font;
                _measureStyle.fontSize = 12;
                _measureStyle.fontStyle = FontStyle.Bold;
                _measureContent.text = bonusValStr;
                float bonusW = _measureStyle.CalcSize(_measureContent).x + 4f;
                DrawShadowLabel(new Rect(valX + valW - bonusW, y, bonusW, 20), bonusValStr, 12, FontStyle.Bold, TextAnchor.MiddleRight, bonusColor);
                DrawShadowLabel(new Rect(valX, y, valW - bonusW, 20), baseValStr, 12, FontStyle.Bold, TextAnchor.MiddleRight, COL_TEXT_PRIMARY);
            }

            // 하단: 레벨 태그 + 세그먼트 게이지 바
            DrawShadowLabel(new Rect(x, y + 24, 52, 16), $"Lv.{lv}", 10, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_SECONDARY);
            DrawSegmentedBar(new Rect(x + 54, y + 28, w - 54, 8), lv, maxLv, accentColor, new Color(0.16f, 0.22f, 0.30f, 0.85f), gap: 3f);
        }

        private void DrawGameTitleBox(Rect rect)
        {
            // 심우주 다크 메탈릭 크레스트 + 시안/오렌지 하이테크 글로우
            DrawGlassPanel(rect, new Color(0.06f, 0.09f, 0.17f, 0.94f), new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.72f), true);

            // 상단/하단 얇은 에너지 스트립
            GUI.color = new Color(COL_ORANGE.r, COL_ORANGE.g, COL_ORANGE.b, 0.85f);
            GUI.DrawTexture(new Rect(rect.x + 48, rect.y + 18, rect.width - 96, 2), Texture2D.whiteTexture);
            GUI.color = new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.55f);
            GUI.DrawTexture(new Rect(rect.x + 96, rect.y + rect.height - 20, rect.width - 192, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 메인 타이틀 (미세한 숨쉬는 네온 글로우)
            float glow = 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 2.2f);
            DrawShadowLabel(new Rect(rect.x, rect.y + 34, rect.width, 58), "ASTRO SURVIVOR", 40, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, glow));

            // 서브 타이틀 배지
            DrawShadowLabel(new Rect(rect.x, rect.y + 98, rect.width, 32), "E V O L U T I O N   //   S P A C E   S U R V I V A L", 15, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);

            // 슬로건
            DrawShadowLabel(new Rect(rect.x, rect.y + 142, rect.width, 28), "4단계 패턴 진화형 우주 탄막 회피 & 인크레멘탈 기체 강화 아케이드", 13, FontStyle.Normal, TextAnchor.MiddleCenter, COL_TEXT_SECONDARY);
        }
        #endregion

        #region 2. 상점 화면 (Incremental Shop Window)
        private void RenderShopWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(120, 40, 1040, 640), "INCREMENTAL SHOP", "UPGRADE BAY // NANO-FORGE", COL_AMBER);

            int curGold = _gameManager != null ? _gameManager.CurrentGold : 0;

            // 상단 보유 골드 바
            Rect goldBar = new Rect(rect.x + 32, rect.y + 68, rect.width - 64, 44);
            DrawGlassPanel(goldBar, new Color(0.13f, 0.10f, 0.04f, 0.92f), new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.7f), false);
            DrawShadowLabel(new Rect(goldBar.x + 20, goldBar.y, 260, goldBar.height), "보유 나노 골드 (AVAILABLE GOLD)", 13, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_SECONDARY);
            DrawShadowLabel(new Rect(goldBar.x + 260, goldBar.y, goldBar.width - 280, goldBar.height), $"★  {curGold:N0} G", 20, FontStyle.Bold, TextAnchor.MiddleRight, COL_AMBER);

            // 6개 스탯 업그레이드 카드 (2열 x 3행, 8px 그리드)
            UpgradeType[] types = (UpgradeType[])Enum.GetValues(typeof(UpgradeType));
            Color[] statColors = { COL_CRIMSON, COL_CYAN, COL_AMBER, new Color(0.45f, 0.72f, 1f), COL_EMERALD, COL_ORANGE };
            float startX = rect.x + 32;
            float startY = rect.y + 128;
            float cardW = 476;
            float cardH = 128;
            float gapX = 24;
            float gapY = 16;

            for (int i = 0; i < types.Length; i++)
            {
                UpgradeType t = types[i];
                int col = i % 2;
                int row = i / 2;
                float cx = startX + col * (cardW + gapX);
                float cy = startY + row * (cardH + gapY);

                DrawUpgradeCard(new Rect(cx, cy, cardW, cardH), t, curGold, statColors[i % statColors.Length]);
            }

            // 하단 뒤로가기 버튼
            if (DrawTacticalButton(new Rect(rect.x + (rect.width - 260) / 2, rect.y + 568, 260, 48), "BACK TO TITLE", "shop_back", COL_SLATE, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }

        private void DrawUpgradeCard(Rect cardRect, UpgradeType type, int currentGold, Color statColor)
        {
            int lv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetLevel(type) : 0;
            int maxLv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetMaxLevel(type) : 5;
            int cost = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetCost(type) : 0;
            string uName = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetUpgradeName(type) : type.ToString();
            string curStat = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetStatDisplayString(type) : "-";

            bool isMax = lv >= maxLv;
            bool canAfford = currentGold >= cost && !isMax;
            bool isFlashing = _upgradeFlashTimer > 0f && _lastUpgradedType == type;

            Color borderCol = isFlashing
                ? COL_EMERALD
                : (isMax ? new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.7f) : new Color(statColor.r, statColor.g, statColor.b, 0.45f));
            Color fillCol = isFlashing ? new Color(0.10f, 0.22f, 0.20f, 0.96f) : COL_PANEL_CARD;

            DrawGlassPanel(cardRect, fillCol, borderCol, false);

            // 좌측 컬러 포인트 바
            GUI.color = statColor;
            GUI.DrawTexture(new Rect(cardRect.x + 8, cardRect.y + 16, 4, cardRect.height - 32), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 스탯 이름 & 레벨 태그
            DrawShadowLabel(new Rect(cardRect.x + 24, cardRect.y + 14, 270, 24), uName, 15, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_PRIMARY);
            string lvText = isMax ? $"MAX LEVEL ({lv})" : $"Lv. {lv} / {maxLv}";
            DrawShadowLabel(new Rect(cardRect.x + 24, cardRect.y + 40, 270, 20), lvText, 12, FontStyle.Bold, TextAnchor.MiddleLeft, isMax ? COL_AMBER : COL_TEXT_SECONDARY);

            // 세그먼트 레벨 게이지 바
            DrawSegmentedBar(new Rect(cardRect.x + 24, cardRect.y + 66, 260, 10), lv, maxLv, statColor, new Color(0.14f, 0.19f, 0.27f, 0.9f), gap: 4f);

            // 현재 수치
            DrawShadowLabel(new Rect(cardRect.x + 24, cardRect.y + 88, 270, 24), $"현재 성능: {curStat}", 13, FontStyle.Bold, TextAnchor.MiddleLeft, COL_EMERALD);

            // 우측 강화 버튼
            Rect btnRect = new Rect(cardRect.x + cardRect.width - 156, cardRect.y + 30, 136, 68);
            if (isMax)
            {
                DrawGlassPanel(btnRect, new Color(0.14f, 0.12f, 0.05f, 0.85f), new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.7f), false);
                DrawShadowLabel(btnRect, "MAX\n최대 강화", 13, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);
            }
            else
            {
                Color btnAccent = canAfford ? COL_AMBER : COL_SLATE;
                if (DrawTacticalButton(btnRect, $"{cost:N0} G", $"shop_upg_{type}", btnAccent, fontSize: 15, isPrimary: canAfford, isDisabled: false, subLabel: canAfford ? "[강화]" : "골드 부족"))
                {
                    if (canAfford && UpgradeManager.Instance != null)
                    {
                        if (UpgradeManager.Instance.TryUpgrade(type, _gameManager))
                        {
                            _lastUpgradedType = type;
                            _upgradeFlashTimer = 0.35f;
                            PlayUISFX(FallingDodger.Audio.SFXType.UIUpgradeSuccess);
                        }
                    }
                    else
                    {
                        PlayUISFX(FallingDodger.Audio.SFXType.UIUpgradeError);
                    }
                }
            }
        }
        #endregion

        #region 3. 비행기 격납고 (Ship Select / Hangar Window)
        private void RenderShipSelectWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(120, 44, 1040, 632), "HANGAR BAY", "SELECT YOUR STARFIGHTER", COL_CYAN);

            DrawShadowLabel(new Rect(rect.x + 32, rect.y + 64, rect.width - 64, 24), "출격할 전투기를 선택하세요 — 기체별 고유 패시브가 실시간으로 전투에 반영됩니다.", 13, FontStyle.Normal, TextAnchor.MiddleCenter, COL_TEXT_SECONDARY);

            string currentSelected = UpgradeManager.Instance != null ? UpgradeManager.Instance.CurrentShipColor : "blue";
            Color[] shipAccents = { COL_CYAN, COL_EMERALD, COL_ORANGE, COL_CRIMSON };

            float startX = rect.x + 32;
            float cardW = 226;
            float gap = 24;
            float cardH = 420;
            float startY = rect.y + 104;

            for (int i = 0; i < UpgradeManager.SHIP_COLORS.Length; i++)
            {
                string colorKey = UpgradeManager.SHIP_COLORS[i];
                string name = UpgradeManager.SHIP_NAMES[i];
                Texture2D tex = GetShipTexture(colorKey);
                bool isSelected = colorKey.Equals(currentSelected, StringComparison.OrdinalIgnoreCase);

                Rect cardRect = new Rect(startX + i * (cardW + gap), startY, cardW, cardH);
                DrawShipCard(cardRect, colorKey, name, tex, isSelected, shipAccents[i % shipAccents.Length]);
            }

            if (DrawTacticalButton(new Rect(rect.x + (rect.width - 260) / 2, rect.y + 556, 260, 48), "BACK TO TITLE", "hangar_back", COL_SLATE, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }

        private void DrawShipCard(Rect cardRect, string colorKey, string name, Texture2D tex, bool isSelected, Color accent)
        {
            Color fillCol = isSelected ? new Color(0.08f, 0.17f, 0.28f, 0.96f) : COL_PANEL_CARD;
            Color borderCol = isSelected ? accent : new Color(0.26f, 0.36f, 0.50f, 0.55f);
            DrawGlassPanel(cardRect, fillCol, borderCol, isSelected);

            // 상단 기체 이름
            DrawShadowLabel(new Rect(cardRect.x + 12, cardRect.y + 18, cardRect.width - 24, 28), name, 14, FontStyle.Bold, TextAnchor.MiddleCenter, isSelected ? accent : COL_TEXT_PRIMARY);

            // 기체 홀로그램 디스플레이 박스
            Rect bayRect = new Rect(cardRect.x + 20, cardRect.y + 56, cardRect.width - 40, 140);
            DrawGlassPanel(bayRect, new Color(0.04f, 0.07f, 0.13f, 0.92f), new Color(accent.r, accent.g, accent.b, isSelected ? 0.65f : 0.25f), false);

            if (tex != null)
            {
                float bob = isSelected ? Mathf.Sin(Time.unscaledTime * 3.0f) * 5f : 0f;
                Rect imgRect = new Rect(bayRect.x + (bayRect.width - 96) / 2, bayRect.y + 22 + bob, 96, 96);
                GUI.DrawTexture(imgRect, tex, ScaleMode.ScaleToFit);
            }

            // 역할군 & 고유 패시브 배지
            string roleTitle = "표준 밸런스형 순항기";
            string passiveTag = "기본 표준 사양 (패시브 없음)";
            Color passiveColor = COL_TEXT_SECONDARY;

            switch (colorKey.ToLower())
            {
                case "green":
                    roleTitle = "중장갑 방어형 요새기";
                    passiveTag = "[패시브] 최대 체력 +1";
                    passiveColor = COL_EMERALD;
                    break;
                case "orange":
                    roleTitle = "고속 기동 인터셉터";
                    passiveTag = "[패시브] 이동속도 +1.0 m/s";
                    passiveColor = COL_CYAN;
                    break;
                case "red":
                    roleTitle = "위상 변위 특수기";
                    passiveTag = "[패시브] 기본 회피율 +15%";
                    passiveColor = COL_CRIMSON;
                    break;
            }

            DrawShadowLabel(new Rect(cardRect.x + 12, cardRect.y + 212, cardRect.width - 24, 24), roleTitle, 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_TEXT_SECONDARY);

            Rect passivePill = new Rect(cardRect.x + 16, cardRect.y + 244, cardRect.width - 32, 44);
            DrawGlassPanel(passivePill, new Color(0.06f, 0.09f, 0.15f, 0.92f), new Color(passiveColor.r, passiveColor.g, passiveColor.b, 0.55f), false);
            DrawShadowLabel(passivePill, passiveTag, 11, FontStyle.Bold, TextAnchor.MiddleCenter, passiveColor);

            // 하단 장착 버튼
            Rect btnRect = new Rect(cardRect.x + 20, cardRect.y + 332, cardRect.width - 40, 56);
            if (isSelected)
            {
                DrawGlassPanel(btnRect, new Color(0.08f, 0.22f, 0.16f, 0.92f), COL_EMERALD, false);
                DrawShadowLabel(btnRect, "장착 중 (ACTIVE)", 14, FontStyle.Bold, TextAnchor.MiddleCenter, COL_EMERALD);
            }
            else
            {
                if (DrawTacticalButton(btnRect, "선택하기", $"ship_{colorKey}", accent, fontSize: 15, isPrimary: false))
                {
                    if (UpgradeManager.Instance != null)
                    {
                        UpgradeManager.Instance.CurrentShipColor = colorKey;
                    }
                    PlayUISFX(FallingDodger.Audio.SFXType.UIUpgradeSuccess);
                }
            }
        }
        #endregion

        #region 4. 옵션 화면 (Options Window — Custom Tactical Sliders & Dark Credits)
        private void RenderOptionsWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(320, 44, 640, 632), "SYSTEM OPTIONS", "AUDIO & TELEMETRY", COL_EMERALD);

            float padX = rect.x + 40;
            float contentW = rect.width - 80;
            float curY = rect.y + 72;

            // 오디오 3채널 커스텀 슬라이더 카드
            Rect audioCard = new Rect(padX, curY, contentW, 200);
            DrawGlassPanel(audioCard, COL_PANEL_CARD, new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.45f), false);

            float sX = audioCard.x + 24;
            float sW = audioCard.width - 48;

            float newMaster = DrawTacticalSlider(new Rect(sX, audioCard.y + 16, sW, 48), "전체 음량 (MASTER VOLUME)", _masterVolume, COL_CYAN);
            if (Mathf.Abs(newMaster - _masterVolume) > 0.005f)
            {
                _masterVolume = newMaster;
                if (FallingDodger.Audio.AudioManager.Instance != null)
                    FallingDodger.Audio.AudioManager.Instance.SetMasterVolume(_masterVolume);
            }

            float newBgm = DrawTacticalSlider(new Rect(sX, audioCard.y + 76, sW, 48), "배경음악 (BGM VOLUME)", _bgmVolume, COL_EMERALD);
            if (Mathf.Abs(newBgm - _bgmVolume) > 0.005f)
            {
                _bgmVolume = newBgm;
                if (FallingDodger.Audio.AudioManager.Instance != null)
                    FallingDodger.Audio.AudioManager.Instance.SetBGMVolume(_bgmVolume);
            }

            float newSfx = DrawTacticalSlider(new Rect(sX, audioCard.y + 136, sW, 48), "효과음 (SFX VOLUME)", _sfxVolume, COL_AMBER);
            if (Mathf.Abs(newSfx - _sfxVolume) > 0.005f)
            {
                _sfxVolume = newSfx;
                if (FallingDodger.Audio.AudioManager.Instance != null)
                {
                    FallingDodger.Audio.AudioManager.Instance.SetSFXVolume(_sfxVolume);
                    if (Time.unscaledTime - _lastSfxTestTime > 0.15f)
                    {
                        _lastSfxTestTime = Time.unscaledTime;
                        PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                    }
                }
            }

            curY += 216;

            // 화면 및 조작 안내 카드
            Rect infoCard = new Rect(padX, curY, contentW, 96);
            DrawGlassPanel(infoCard, COL_PANEL_CARD, COL_BORDER_SUBTLE, false);
            DrawShadowLabel(new Rect(infoCard.x + 20, infoCard.y + 10, infoCard.width - 40, 22), "DISPLAY & CONTROLS", 12, FontStyle.Bold, TextAnchor.MiddleLeft, COL_CYAN);
            DrawShadowLabel(new Rect(infoCard.x + 20, infoCard.y + 34, infoCard.width - 40, 52),
                "• 해상도: 1280 × 720 (16:9 가상 매트릭스 비율 고정)\n• 이동: A / D 또는 ← / → 방향키  |  일시정지 / 뒤로가기: ESC",
                12, FontStyle.Normal, TextAnchor.UpperLeft, COL_TEXT_SECONDARY, wordWrap: true);

            curY += 112;

            // 저작권 및 크레딧 카드 (CC-BY 4.0 & CC0 준수)
            Rect creditCard = new Rect(padX, curY, contentW, 100);
            DrawGlassPanel(creditCard, new Color(0.06f, 0.09f, 0.16f, 0.92f), new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.35f), false);
            DrawShadowLabel(new Rect(creditCard.x + 20, creditCard.y + 10, creditCard.width - 40, 20), "CREDITS & LICENSES", 12, FontStyle.Bold, TextAnchor.MiddleLeft, COL_AMBER);
            DrawShadowLabel(new Rect(creditCard.x + 20, creditCard.y + 32, creditCard.width - 40, 60),
                "• BGM: \"Mesmerizing Galaxy Loop\" Kevin MacLeod (incompetech.com)\n  Licensed under Creative Commons: By Attribution 4.0 License\n• SFX & Sprites: Kenney (kenney.nl) — CC0 1.0 Universal",
                11, FontStyle.Normal, TextAnchor.UpperLeft, COL_TEXT_SECONDARY, wordWrap: true);

            curY += 116;

            // 하단 액션 버튼 (데이터 초기화 / 뒤로가기)
            float halfW = (contentW - 16f) / 2f;
            if (DrawTacticalButton(new Rect(padX, curY, halfW, 48), "저장 데이터 초기화", "opt_reset", COL_CRIMSON, fontSize: 14))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                _gameManager.ResetAllGameData();
            }

            if (DrawTacticalButton(new Rect(padX + halfW + 16f, curY, halfW, 48), "BACK TO TITLE", "opt_back", COL_SLATE, fontSize: 15))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }
        #endregion

        #region 5. 스테이지 선택 창 (Stage Select Window — Rich Sector Cards)
        private void RenderStageSelectWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(310, 68, 660, 584), "SELECT SECTOR", "CHOOSE DEPLOYMENT ZONE", COL_CYAN);

            DrawShadowLabel(new Rect(rect.x + 32, rect.y + 64, rect.width - 64, 24), "출격할 위험 구역을 선택하세요 — 별점 최고 기록 갱신 시 보너스 골드 지급", 12, FontStyle.Normal, TextAnchor.MiddleCenter, COL_TEXT_SECONDARY);

            string[] stageTitles = {
                "STAGE 1  —  소행성 외곽 지대",
                "STAGE 2  —  전함 잔해 묘지",
                "STAGE 3  —  심홍 역류 성운",
                "STAGE 4  —  카오스 차원 핵"
            };
            string[] stageSubs = {
                "수직 낙하 & 선봉 정찰 드론 편대",
                "사선 팽창탄 & 순항형 거대 전함 잔해",
                "바닥 역류 경고 & 소형 중력 블랙홀",
                "전자기 레이저 격벽 & 전방위 카오스 폭격"
            };
            string[] diffBadges = { "초급", "중급", "상급", "극악" };
            Color[] stageColors = { COL_CYAN, COL_AMBER, COL_CRIMSON, COL_PURPLE };

            float cardX = rect.x + 32;
            float cardW = rect.width - 64;
            float startY = rect.y + 100;
            float cardH = 92;
            float gapY = 12;

            for (int s = 1; s <= 4; s++)
            {
                Rect cRect = new Rect(cardX, startY + (s - 1) * (cardH + gapY), cardW, cardH);
                int stars = _gameManager.GetBestStars(s);
                bool isCurrent = (s == _gameManager.CurrentStage);
                Color accent = stageColors[s - 1];

                bool clicked = DrawTacticalButton(cRect, "", $"stage_btn_{s}", accent, isPrimary: false);

                // 카드 내부 전술 정보 오버레이
                Rect badgeRect = new Rect(cRect.x + 18, cRect.y + 20, 58, 24);
                DrawGlassPanel(badgeRect, new Color(accent.r * 0.25f, accent.g * 0.25f, accent.b * 0.25f, 0.95f), accent, false);
                DrawShadowLabel(badgeRect, diffBadges[s - 1], 11, FontStyle.Bold, TextAnchor.MiddleCenter, accent);

                DrawShadowLabel(new Rect(cRect.x + 88, cRect.y + 14, 340, 28), stageTitles[s - 1], 15, FontStyle.Bold, TextAnchor.MiddleLeft, isCurrent ? accent : COL_TEXT_PRIMARY);
                DrawShadowLabel(new Rect(cRect.x + 88, cRect.y + 44, 340, 24), stageSubs[s - 1], 12, FontStyle.Normal, TextAnchor.MiddleLeft, COL_TEXT_SECONDARY);

                // 우측 별점 3개 아이콘
                float starStartX = cRect.x + cRect.width - 132;
                for (int st = 1; st <= 3; st++)
                {
                    Rect stRect = new Rect(starStartX + (st - 1) * 36, cRect.y + 28, 30, 30);
                    Texture2D stTex = st <= stars ? _starFilledTex : _starEmptyTex;
                    if (stTex != null)
                    {
                        GUI.color = st <= stars ? COL_AMBER : new Color(0.35f, 0.42f, 0.52f, 0.7f);
                        GUI.DrawTexture(stRect, stTex, ScaleMode.ScaleToFit);
                        GUI.color = Color.white;
                    }
                    else
                    {
                        DrawShadowLabel(stRect, st <= stars ? "★" : "☆", 18, FontStyle.Bold, TextAnchor.MiddleCenter, st <= stars ? COL_AMBER : COL_TEXT_MUTED);
                    }
                }

                if (clicked)
                {
                    PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                    _gameManager.OpenBriefing(s);
                }
            }

            if (DrawTacticalButton(new Rect(rect.x + (rect.width - 240) / 2, rect.y + 520, 240, 44), "TITLE MENU", "stage_back", COL_SLATE, fontSize: 15))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }
        #endregion

        #region 6. 인게임 상단 3단 반응형 HUD & 피격 비네트 (Zero Clutter Tactical HUD)
        private void RenderInGameHUD()
        {
            // 피격 시 부드러운 붉은 화면 가장자리 비네트 플래시
            if (_damageFlashAlpha > 0.01f && _vignetteTex != null)
            {
                GUI.color = new Color(1f, 0.12f, 0.18f, _damageFlashAlpha * 0.75f);
                GUI.DrawTexture(new Rect(0, 0, DESIGN_WIDTH, DESIGN_HEIGHT), _vignetteTex);
                GUI.color = Color.white;
            }

            float topY = 16f;
            float barH = 52f;

            // [좌측]: 골드 바 (x:32, w:224) + 획득 시 미세 펄스
            float goldPulse = _goldPulseTimer > 0f ? Mathf.Sin((_goldPulseTimer / 0.35f) * Mathf.PI) * 3f : 0f;
            Rect goldRect = new Rect(32 - goldPulse * 0.5f, topY - goldPulse * 0.25f, 224 + goldPulse, barH + goldPulse * 0.5f);
            DrawGlassPanel(goldRect, new Color(0.055f, 0.085f, 0.145f, 0.86f), new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, _goldPulseTimer > 0f ? 0.95f : 0.55f), false);
            int gold = _gameManager != null ? _gameManager.CurrentGold : 0;
            DrawShadowLabel(goldRect, $"★  {gold:N0} G", 16, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);

            // [중앙]: 진행도 바 또는 보스 과열 게이지 (x:280, w:720)
            Rect progressRect = new Rect(280, topY, 720, barH);
            if (_gameManager != null && _gameManager.IsBossPhase && _gameManager.CurrentBoss != null)
            {
                var boss = _gameManager.CurrentBoss;
                float overheatRatio = boss.OverheatRatio;
                float borderAlpha = 0.65f + Mathf.PingPong(Time.time * 4f, 0.35f);

                DrawGlassPanel(progressRect, new Color(0.12f, 0.04f, 0.06f, 0.9f), new Color(COL_CRIMSON.r, COL_CRIMSON.g, COL_CRIMSON.b, borderAlpha), true);

                Rect trackRect = new Rect(progressRect.x + 12, progressRect.y + 10, progressRect.width - 24, progressRect.height - 20);
                GUI.color = new Color(0.08f, 0.03f, 0.04f, 0.95f);
                GUI.DrawTexture(trackRect, Texture2D.whiteTexture);

                Color overheatCol = Color.Lerp(COL_ORANGE, COL_CRIMSON, overheatRatio);
                GUI.color = overheatCol;
                GUI.DrawTexture(new Rect(trackRect.x, trackRect.y, trackRect.width * overheatRatio, trackRect.height), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, 0.28f);
                GUI.DrawTexture(new Rect(trackRect.x, trackRect.y, trackRect.width * overheatRatio, 4f), Texture2D.whiteTexture);
                GUI.color = Color.white;

                float remainSec = Mathf.Max(0f, boss.BattleDuration - boss.Timer);
                string bossStatusStr = overheatRatio >= 1.0f
                    ? $"[BOSS] {boss.BossName}   //   CRITICAL OVERHEAT — 자멸 임박!"
                    : $"[BOSS] {boss.BossName}   //   코어 과열 {Mathf.RoundToInt(overheatRatio * 100)}% ({remainSec:F1}s)";
                DrawShadowLabel(progressRect, bossStatusStr, 13, FontStyle.Bold, TextAnchor.MiddleCenter, COL_TEXT_PRIMARY);
            }
            else
            {
                float survTime = _gameManager != null ? _gameManager.SurvivalTime : 0f;
                float clearTime = _gameManager != null ? _gameManager.StageClearTime : 30f;
                float ratio = Mathf.Clamp01(survTime / clearTime);
                int curStage = _gameManager != null ? _gameManager.CurrentStage : 1;

                DrawGlassPanel(progressRect, new Color(0.055f, 0.085f, 0.145f, 0.86f), new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.55f), false);

                Rect trackRect = new Rect(progressRect.x + 12, progressRect.y + 10, progressRect.width - 24, progressRect.height - 20);
                GUI.color = new Color(0.04f, 0.07f, 0.12f, 0.92f);
                GUI.DrawTexture(trackRect, Texture2D.whiteTexture);

                GUI.color = new Color(0.14f, 0.68f, 0.96f, 0.92f);
                GUI.DrawTexture(new Rect(trackRect.x, trackRect.y, trackRect.width * ratio, trackRect.height), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, 0.25f);
                GUI.DrawTexture(new Rect(trackRect.x, trackRect.y, trackRect.width * ratio, 4f), Texture2D.whiteTexture);
                GUI.color = Color.white;

                DrawShadowLabel(progressRect, $"SECTOR {curStage}   |   생존 {survTime:F1}s / {clearTime:F0}s  ({Mathf.RoundToInt(ratio * 100)}%)", 13, FontStyle.Bold, TextAnchor.MiddleCenter, COL_TEXT_PRIMARY);
            }

            // [우측]: 비주얼 세그먼트 체력 & 실드 HUD (x:1024, w:224)
            float hpShake = _damageFlashAlpha > 0.2f ? Mathf.Sin(Time.unscaledTime * 60f) * 3f : 0f;
            Rect lifeRect = new Rect(1024 + hpShake, topY, 224, barH);
            int hp = _playerStats != null ? _playerStats.CurrentHealth : 3;
            int maxHp = _playerStats != null ? _playerStats.MaxHealth : 3;
            int shield = _playerStats != null ? _playerStats.CurrentShield : 0;
            int maxShield = _playerStats != null ? _playerStats.MaxShield : 0;

            Color hpBorder = hp <= 1 ? COL_CRIMSON : new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.55f);
            DrawGlassPanel(lifeRect, new Color(0.055f, 0.085f, 0.145f, 0.86f), hpBorder, false);

            string hpLabel = shield > 0 ? $"HP {hp}/{maxHp}   SHD +{shield}" : $"HP {hp}/{maxHp}";
            DrawShadowLabel(new Rect(lifeRect.x + 12, lifeRect.y + 6, lifeRect.width - 24, 18), hpLabel, 11, FontStyle.Bold, TextAnchor.MiddleCenter, hp <= 1 ? COL_CRIMSON : COL_TEXT_PRIMARY);

            // 체력 세그먼트 바 (실드가 있으면 상/하 2줄로 깔끔하게 분리)
            if (maxShield > 0 && shield > 0)
            {
                DrawSegmentedBar(new Rect(lifeRect.x + 14, lifeRect.y + 27, lifeRect.width - 28, 8), hp, maxHp, COL_CRIMSON, new Color(0.24f, 0.10f, 0.14f, 0.85f), gap: 3f);
                DrawSegmentedBar(new Rect(lifeRect.x + 14, lifeRect.y + 38, lifeRect.width - 28, 6), shield, Mathf.Max(maxShield, shield), COL_CYAN, new Color(0.10f, 0.20f, 0.28f, 0.85f), gap: 3f);
            }
            else
            {
                DrawSegmentedBar(new Rect(lifeRect.x + 14, lifeRect.y + 29, lifeRect.width - 28, 12), hp, maxHp, COL_CRIMSON, new Color(0.24f, 0.10f, 0.14f, 0.85f), gap: 4f);
            }

            // [하단 라디오 무전 바]
            if (_radioTimer > 0f && !string.IsNullOrEmpty(_radioMessage))
            {
                float alpha = Mathf.Clamp01(_radioTimer / 0.45f);
                DrawBottomRadioBar(alpha);
            }
        }
        #endregion

        #region 7. 일시정지, 게임오버, 스테이지 클리어 팝업
        private void RenderPauseWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(420, 196, 440, 328), "MISSION PAUSED", "SYSTEM STANDBY", COL_EMERALD);

            float bx = rect.x + 40;
            float bw = rect.width - 80;

            if (DrawTacticalButton(new Rect(bx, rect.y + 80, bw, 56), "RESUME (계속하기)", "pause_resume", COL_EMERALD, fontSize: 18, isPrimary: true))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                _gameManager.ResumeGame();
            }

            if (DrawTacticalButton(new Rect(bx, rect.y + 152, bw, 52), "OPTIONS (환경 설정)", "pause_options", COL_CYAN, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenOptions();
            }

            if (DrawTacticalButton(new Rect(bx, rect.y + 220, bw, 52), "TITLE (타이틀로)", "pause_title", COL_SLATE, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }

        private void RenderGameOverWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(380, 148, 520, 424), "MISSION FAILED", "SIGNAL LOST", COL_CRIMSON);

            float padX = rect.x + 36;
            float cw = rect.width - 72;

            // 오퍼레이터 긴급 무전 카드
            Rect quoteCard = new Rect(padX, rect.y + 76, cw, 108);
            DrawGlassPanel(quoteCard, new Color(0.14f, 0.05f, 0.07f, 0.92f), new Color(COL_CRIMSON.r, COL_CRIMSON.g, COL_CRIMSON.b, 0.6f), false);
            DrawShadowLabel(new Rect(quoteCard.x + 16, quoteCard.y + 10, quoteCard.width - 32, 22), "[HQ 통신 // 엘레나]", 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_CRIMSON);
            DrawShadowLabel(new Rect(quoteCard.x + 16, quoteCard.y + 34, quoteCard.width - 32, 38), "\"신호 두절... 탈출 포드 사출! 아스트로-1, 대답하세요...!\"", 12, FontStyle.Normal, TextAnchor.MiddleCenter, COL_TEXT_PRIMARY, wordWrap: true);
            DrawShadowLabel(new Rect(quoteCard.x + 16, quoteCard.y + 74, quoteCard.width - 32, 24), $"생존 시간: {_gameManager.SurvivalTime:F1}초   |   상점에서 스탯을 강화해 재도전하세요!", 11, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);

            // 액션 버튼 3종
            if (DrawTacticalButton(new Rect(padX, rect.y + 204, cw, 56), "RETRY (즉시 재시도)", "go_retry", COL_CRIMSON, fontSize: 18, isPrimary: true))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                _gameManager.RestartCurrentStage();
            }

            if (DrawTacticalButton(new Rect(padX, rect.y + 276, cw, 50), "SHOP (상점 강화)", "go_shop", COL_AMBER, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenShop();
            }

            if (DrawTacticalButton(new Rect(padX, rect.y + 340, cw, 48), "TITLE (타이틀로)", "go_title", COL_SLATE, fontSize: 15))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }

        private void RenderStageClearWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(360, 108, 560, 504), $"SECTOR {_gameManager.CurrentStage} CLEARED!", "MISSION ACCOMPLISHED", COL_CYAN);

            float padX = rect.x + 40;
            float cw = rect.width - 80;

            // 대형 별점 3개 쇼케이스
            int stars = _gameManager.LastEarnedStars;
            float starSize = 54f;
            float starGap = 20f;
            float totalStarW = starSize * 3f + starGap * 2f;
            float starX = rect.x + (rect.width - totalStarW) * 0.5f;
            float starY = rect.y + 72f;

            for (int i = 1; i <= 3; i++)
            {
                bool earned = i <= stars;
                float pop = earned ? (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f + i)) : 1f;
                float s = starSize * pop;
                Rect sr = new Rect(starX + (i - 1) * (starSize + starGap) - (s - starSize) * 0.5f, starY - (s - starSize) * 0.5f, s, s);
                Texture2D tex = earned ? _starFilledTex : _starEmptyTex;
                if (tex != null)
                {
                    GUI.color = earned ? COL_AMBER : new Color(0.32f, 0.40f, 0.50f, 0.65f);
                    GUI.DrawTexture(sr, tex, ScaleMode.ScaleToFit);
                    GUI.color = Color.white;
                }
                else
                {
                    DrawShadowLabel(sr, earned ? "★" : "☆", 36, FontStyle.Bold, TextAnchor.MiddleCenter, earned ? COL_AMBER : COL_TEXT_MUTED);
                }
            }

            // 승리 무전 & 보상 골드 카드
            Rect rewardCard = new Rect(padX, rect.y + 144, cw, 112);
            DrawGlassPanel(rewardCard, COL_PANEL_CARD, new Color(COL_EMERALD.r, COL_EMERALD.g, COL_EMERALD.b, 0.55f), false);
            DrawShadowLabel(new Rect(rewardCard.x + 16, rewardCard.y + 12, rewardCard.width - 32, 24), "[HQ 통신 // 엘레나]", 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_EMERALD);
            DrawShadowLabel(new Rect(rewardCard.x + 16, rewardCard.y + 38, rewardCard.width - 32, 28), "\"보스 격침 확인! 대단한 비행이었습니다, 아스트로-1!\"", 13, FontStyle.Normal, TextAnchor.MiddleCenter, COL_TEXT_PRIMARY);

            string rewardText = _gameManager.IsNewStarRecord
                ? $"★  신규 별점 달성 보너스: +{_gameManager.LastAwardedGold:N0} G!"
                : "이미 최고 별점을 달성한 구역입니다.";
            DrawShadowLabel(new Rect(rewardCard.x + 16, rewardCard.y + 72, rewardCard.width - 32, 28), rewardText, 14, FontStyle.Bold, TextAnchor.MiddleCenter, _gameManager.IsNewStarRecord ? COL_AMBER : COL_TEXT_SECONDARY);

            // 하단 액션 버튼
            float btnY = rect.y + 276;
            if (_gameManager.CurrentStage < 4)
            {
                if (DrawTacticalButton(new Rect(padX, btnY, cw, 58), "NEXT SECTOR (다음 단계)", "clr_next", COL_CYAN, fontSize: 18, isPrimary: true))
                {
                    PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                    _gameManager.NextStage();
                }
                btnY += 72;
            }

            if (DrawTacticalButton(new Rect(padX, btnY, cw, 52), "SHOP (상점 강화)", "clr_shop", COL_AMBER, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenShop();
            }
            btnY += 64;

            if (DrawTacticalButton(new Rect(padX, btnY, cw, 48), "SECTOR SELECT (목록)", "clr_select", COL_SLATE, fontSize: 15))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.OpenStageSelect();
            }
        }
        #endregion

        #region 8. 작전 브리핑 모달 (Mission Briefing Window — Tactical War Room)
        private void RenderBriefingWindow()
        {
            int stage = _gameManager != null ? _gameManager.CurrentStage : 1;
            Rect rect = DrawTacticalModal(new Rect(120, 48, 1040, 624), $"MISSION BRIEFING — STAGE {stage}", GetOperationName(stage), COL_ORANGE);

            // 상단 작전명 + 구역 배너 바
            Rect opBar = new Rect(rect.x + 32, rect.y + 68, rect.width - 64, 42);
            DrawGlassPanel(opBar, new Color(0.11f, 0.08f, 0.05f, 0.92f), new Color(COL_ORANGE.r, COL_ORANGE.g, COL_ORANGE.b, 0.65f), false);
            DrawShadowLabel(new Rect(opBar.x + 20, opBar.y, opBar.width - 40, opBar.height), $"{GetOperationName(stage)}   |   {GetOperationSector(stage)}", 16, FontStyle.Bold, TextAnchor.MiddleLeft, COL_AMBER);

            // 좌측 카드: 전술 오퍼레이터 브리핑
            Rect leftCard = new Rect(rect.x + 32, rect.y + 126, 540, 384);
            DrawGlassPanel(leftCard, COL_PANEL_CARD, new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.45f), false);
            DrawShadowLabel(new Rect(leftCard.x + 24, leftCard.y + 18, leftCard.width - 48, 28), "■  전술 오퍼레이터 브리핑 (HQ 통신 // 엘레나)", 15, FontStyle.Bold, TextAnchor.MiddleLeft, COL_CYAN);
            GUI.color = new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.35f);
            GUI.DrawTexture(new Rect(leftCard.x + 24, leftCard.y + 52, leftCard.width - 48, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;
            DrawShadowLabel(new Rect(leftCard.x + 24, leftCard.y + 68, leftCard.width - 48, leftCard.height - 84), GetOperationBriefingText(stage), 16, FontStyle.Normal, TextAnchor.UpperLeft, COL_TEXT_PRIMARY, wordWrap: true);

            // 우측 카드: 구역 위험 기믹 & 조우 보스 정보
            Rect rightCard = new Rect(rect.x + 592, rect.y + 126, 416, 384);
            DrawGlassPanel(rightCard, COL_PANEL_CARD, new Color(COL_CRIMSON.r, COL_CRIMSON.g, COL_CRIMSON.b, 0.5f), false);
            DrawShadowLabel(new Rect(rightCard.x + 24, rightCard.y + 18, rightCard.width - 48, 28), "■  구역 전술 정보 (TACTICAL INTEL)", 15, FontStyle.Bold, TextAnchor.MiddleLeft, COL_AMBER);
            GUI.color = new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.35f);
            GUI.DrawTexture(new Rect(rightCard.x + 24, rightCard.y + 52, rightCard.width - 48, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 기믹 정보 서브박스
            Rect hazardBox = new Rect(rightCard.x + 20, rightCard.y + 68, rightCard.width - 40, 136);
            DrawGlassPanel(hazardBox, new Color(0.06f, 0.09f, 0.16f, 0.92f), new Color(COL_ORANGE.r, COL_ORANGE.g, COL_ORANGE.b, 0.45f), false);
            DrawShadowLabel(new Rect(hazardBox.x + 16, hazardBox.y + 12, hazardBox.width - 32, 24), $"[레벨 기믹] {GetHazardName(stage)}", 13, FontStyle.Bold, TextAnchor.MiddleLeft, COL_ORANGE);
            DrawShadowLabel(new Rect(hazardBox.x + 16, hazardBox.y + 42, hazardBox.width - 32, 84), GetHazardDesc(stage), 13, FontStyle.Normal, TextAnchor.UpperLeft, COL_TEXT_SECONDARY, wordWrap: true);

            // 보스 정보 서브박스
            Rect bossBox = new Rect(rightCard.x + 20, rightCard.y + 220, rightCard.width - 40, 144);
            DrawGlassPanel(bossBox, new Color(0.11f, 0.05f, 0.08f, 0.92f), new Color(COL_CRIMSON.r, COL_CRIMSON.g, COL_CRIMSON.b, 0.55f), false);
            DrawShadowLabel(new Rect(bossBox.x + 16, bossBox.y + 12, bossBox.width - 32, 24), $"[조우 보스] {GetBossName(stage)}", 13, FontStyle.Bold, TextAnchor.MiddleLeft, COL_CRIMSON);
            DrawShadowLabel(new Rect(bossBox.x + 16, bossBox.y + 42, bossBox.width - 32, 92), GetBossDesc(stage), 13, FontStyle.Normal, TextAnchor.UpperLeft, COL_TEXT_SECONDARY, wordWrap: true);

            // 하단 출격 / 취소 버튼
            if (DrawTacticalButton(new Rect(rect.x + 32, rect.y + 532, 704, 64), "작전 개시 — 출격 (SORTIE)", "brief_sortie", COL_EMERALD, fontSize: 22, isPrimary: true))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                _gameManager.StartStage(stage);
            }

            if (DrawTacticalButton(new Rect(rect.x + 756, rect.y + 532, 252, 64), "작전 취소 (BACK)", "brief_back", COL_SLATE, fontSize: 17))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.OpenStageSelect();
            }
        }

        private string GetOperationName(int stage)
        {
            switch (stage)
            {
                case 1: return "OPERATION: STONEBREAK";
                case 2: return "OPERATION: IRON GRAVE";
                case 3: return "OPERATION: CRIMSON SURGE";
                case 4: return "OPERATION: OMEGA END";
                default: return "OPERATION: UNKNOWN";
            }
        }

        private string GetOperationSector(int stage)
        {
            switch (stage)
            {
                case 1: return "SECTOR 1: DEEP ASTEROID BELT";
                case 2: return "SECTOR 2: STARSHIP GRAVEYARD";
                case 3: return "SECTOR 3: CRIMSON INVERSION NEBULA";
                case 4: return "SECTOR 4: THE CHAOS CORE";
                default: return "UNKNOWN SECTOR";
            }
        }

        private string GetOperationBriefingText(int stage)
        {
            switch (stage)
            {
                case 1:
                    return "아스트로-1, 첫 번째 탈출 구역은 암석형 소행성대입니다.\n\n" +
                           "적의 선봉 정찰 드론 편대가 15초 시점에 V자 편대로 진입해 일제 레이저 사격을 가해옵니다.\n\n" +
                           "25초 후 소행성 파쇄 모함 '에이펙스 스카우트'가 진입하니, 정면 드릴 빔포 사선을 피하며 30초 생존을 달성하세요!";
                case 2:
                    return "침몰한 거대 전함 잔해들의 묘지에 진입했습니다.\n\n" +
                           "거대 전함 잔해(Space Debris)가 좌우로 순항하며 고속 파편을 난사하고, 적들이 사선 팽창탄을 발사합니다.\n\n" +
                           "잔해의 좌우 기동과 파편을 피해 기동하며, 후반부 성단 순양함 '노바 디스트로이어'의 레이저 폭풍에 대비하십시오!";
                case 3:
                    return "심홍 성운의 고밀도 에너지 지대입니다. 바닥 지뢰와 중력 이상을 조심하십시오!\n\n" +
                           "바닥이 붉게 점멸하면 3초 뒤 플라즈마가 치솟으며, 소형 블랙홀이 발생해 기체를 중심으로 끌어당깁니다.\n\n" +
                           "25초 후 심홍의 요새 '크림슨 리바이어던'이 바닥 전체에 역류 파동을 일으키니 부스터를 유지하며 생존하십시오!";
                case 4:
                    return "최종 결전 구역 진입. 시공간 계측기가 한계치를 초과했습니다!\n\n" +
                           "전장을 가로지르는 전자기 레이저 격벽(Laser Grid)이 붉은 경고 후 고압 방출되며, 상하 양방향에서 카오스 탄막이 쏟아집니다.\n\n" +
                           "25초 후 차원의 군주 '카오스 엠페러'가 360도 나선 탄막을 전개합니다. 안전 구역을 신속히 선점하세요!";
                default:
                    return "작전 지침을 확인하고 탄막을 회피하여 생존하십시오.";
            }
        }

        private string GetHazardName(int stage)
        {
            switch (stage)
            {
                case 1: return "선봉 정찰 드론 편대 (3기 V자 편대)";
                case 2: return "순항형 거대 전함 잔해 & 파편 폭발";
                case 3: return "소형 중력 블랙홀 & 바닥 역류 지뢰";
                case 4: return "전자기 레이저 격벽 & 카오스 탄막";
                default: return "미확인 장애물";
            }
        }

        private string GetHazardDesc(int stage)
        {
            switch (stage)
            {
                case 1: return "• 15초에 정찰 드론 3기가 V자 편대로 진입해 좌우 순항\n• 기수 점멸 예고 후 일제 하향 레이저 사격 — 틈새로 회피";
                case 2: return "• 거대 잔해가 좌우로 순항하며 3방향 고속 파편 방출\n• 사선 탄막이 점진적으로 거대 팽창";
                case 3: return "• 소형 블랙홀의 인력에 맞서 부스터 지속 조작\n• 바닥 경고선 후 고열 플라즈마 역류";
                case 4: return "• 경고선 후 고압 전자기 격벽 활성화\n• 레이저가 꺼진 안전 통로를 신속히 선점";
                default: return "• 적의 공격 패턴에 맞춰 침착하게 회피하십시오.";
            }
        }

        private string GetBossName(int stage)
        {
            switch (stage)
            {
                case 1: return "소행성 파쇄 모함 [에이펙스 스카우트]";
                case 2: return "성단 순양함 [노바 디스트로이어]";
                case 3: return "심홍의 요새 [크림슨 리바이어던]";
                case 4: return "차원의 군주 [카오스 엠페러]";
                default: return "미확인 주력함";
            }
        }

        private string GetBossDesc(int stage)
        {
            switch (stage)
            {
                case 1: return "• 주 패턴: 전방 굴착 드릴 빔포 & 운석 산탄 & 유도 별탄\n• 공략 팁: 정면 사선 이탈 후 양 날개 바깥 회피";
                case 2: return "• 주 패턴: 양현 사선 레이저 & 거대 반월 플라즈마구\n• 공략 팁: 사선 교차점을 피해 중앙 안전선 확보";
                case 3: return "• 주 패턴: 사전 경고 바닥 역류 파동 & 3단 조준 저격\n• 공략 팁: 중앙 안전 통로 확보 및 지그재그 기동";
                case 4: return "• 주 패턴: 4중 360도 나선 탄막 & 역류 정지-추격 탄막\n• 공략 팁: 역류 정지 1초 록온 순간 빠르게 궤도 이탈";
                default: return "• 적의 핵심 공격 패턴을 분석하여 생존하십시오.";
            }
        }
        #endregion

        #region 9. 인게임 하단 라디오 무전 바 (방해 없는 1줄 다크 글래스 통신 바)
        public void TriggerRadio(string speaker, string message, float duration = 3.8f)
        {
            _radioSpeaker = speaker;
            _radioMessage = message;
            _radioTimer = duration;

            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.PlaySFXTrimmed(FallingDodger.Audio.SFXType.RadioBeep, 0.5f, 1.0f);
            }
        }

        private void DrawBottomRadioBar(float alpha)
        {
            Rect barRect = new Rect(140, 664, 1000, 40);
            bool isWarning = _radioSpeaker.Contains("경보");
            Color accent = isWarning ? COL_CRIMSON : COL_CYAN;

            DrawGlassPanel(barRect, new Color(0.045f, 0.075f, 0.13f, 0.88f * alpha), new Color(accent.r, accent.g, accent.b, 0.82f * alpha), false);

            // 실시간 송신 점멸 인디케이터 점
            float dotAlpha = (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f))) * alpha;
            GUI.color = new Color(accent.r, accent.g, accent.b, dotAlpha);
            GUI.DrawTexture(new Rect(barRect.x + 14, barRect.y + 15, 10, 10), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 스피커 라벨
            DrawShadowLabel(new Rect(barRect.x + 32, barRect.y, 176, 40), $"[{_radioSpeaker}]", 12, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(accent.r, accent.g, accent.b, alpha));

            // 메시지 라벨
            DrawShadowLabel(new Rect(barRect.x + 212, barRect.y, barRect.width - 228, 40), _radioMessage, 13, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(COL_TEXT_PRIMARY.r, COL_TEXT_PRIMARY.g, COL_TEXT_PRIMARY.b, alpha));
        }

        private string GetStageRadioStart(int stage)
        {
            switch (stage)
            {
                case 1: return "아스트로-1, 전장 진입 확인. 침착하게 탄막 틈을 파고드세요.";
                case 2: return "잔해 지대 진입. 사선 교차 사격에 주의하여 중앙을 벗어나세요.";
                case 3: return "심홍 성운 돌파 시작. 바닥 경고가 뜨면 즉시 안전 레인으로 이동하세요!";
                case 4: return "최종 구역 돌입. 위아래 양방향 탄막 협공에 주의하세요!";
                default: return "전장 진입 확인. 침착하게 회피하십시오.";
            }
        }

        private string GetStageRadioHazard(int stage)
        {
            switch (stage)
            {
                case 1: return "경고! 적 선봉 정찰 드론 3기 V자 편대 진입! 일제 레이저 사격을 피하세요!";
                case 2: return "경고! 순항형 거대 잔해 진입! 좌우 압박과 하향 파편 폭발에 주의하세요!";
                case 3: return "주의! 중력 왜곡 블랙홀 발생! 바닥 플라즈마를 피해 부스터를 가동하세요!";
                case 4: return "경고! 전자기 레이저 격벽 가동! 경고선을 피해 안전 통로로 이동하세요!";
                default: return "구역 고유 장애물 가동! 궤도를 우회하십시오!";
            }
        }

        private string GetStageRadioBoss(int stage)
        {
            switch (stage)
            {
                case 1: return "WARNING! 파쇄 모함 접근! 카메라 시야 확보, 정면 빔포를 피하세요!";
                case 2: return "WARNING! 성단 순양함 교전 개시! 양현 사선 레이저 틈을 노리세요!";
                case 3: return "WARNING! 심홍의 요새 출현! 바닥 역류 파동과 3단 저격을 피하세요!";
                case 4: return "CRITICAL WARNING! 카오스 엠페러 강림! 360도 나선 탄막을 돌파하세요!";
                default: return "적 주력 기함 접근! 회피 기동에 집중하세요!";
            }
        }
        #endregion

        #region 그래픽 보조 유틸리티
        private void DrawBorder(Rect rect, Color color, int thickness)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private Texture2D GetShipTexture(string colorKey)
        {
            switch (colorKey.ToLower())
            {
                case "green": return _shipGreenTex;
                case "orange": return _shipOrangeTex;
                case "red": return _shipRedTex;
                case "blue":
                default: return _shipBlueTex;
            }
        }

        private string GetShipDisplayName(string colorKey)
        {
            switch (colorKey.ToLower())
            {
                case "green": return "Emerald Star (Green)";
                case "orange": return "Solar Flame (Orange)";
                case "red": return "Crimson Comet (Red)";
                case "blue":
                default: return "Astro Blue (Cruiser)";
            }
        }
        #endregion
    }
}
