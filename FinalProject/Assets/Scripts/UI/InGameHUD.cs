using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using FallingDodger.Core;
using FallingDodger.Player;

namespace FallingDodger.UI
{
    /// <summary>
    /// 1280x720 고정 해상도 기준 완벽한 비율 유지 OnGUI 시스템
    /// [타이틀 화면]: 사용자 프리뷰 그림 기반 (좌상단 파란 파일럿 스탯창 / 중앙상단 빨간 타이틀 / 중앙하단 4단 버튼)
    /// [인게임 상단 3단 반응형 HUD]: 좌측 골드, 중앙 프로그레스 바, 우측 하트 라이프
    /// [상점 / 비행기 선택 / 옵션 / 일시정지 / 게임오버 / 클리어] 모달 창 완벽 연동
    /// </summary>
    public class InGameHUD : MonoBehaviour
    {
        public const float DESIGN_WIDTH = 1280f;
        public const float DESIGN_HEIGHT = 720f;

        private PlayerStats _playerStats;
        private GameManager _gameManager;

        // Kenney 텍스처 캐시
        private Texture2D _redBtnTex;
        private Texture2D _blueBtnTex;
        private Texture2D _greenBtnTex;
        private Texture2D _yellowBtnTex;
        private Texture2D _greyBtnTex;
        private Texture2D _panelTex;
        private Texture2D _redPanelTex;
        private Texture2D _bluePanelTex;
        private Texture2D _yellowPanelTex;
        private Texture2D _starFilledTex;
        private Texture2D _starEmptyTex;
        private Texture2D _lifeIconTex;
        private Font _kenneyFont;

        // 비행기 텍스처 4종
        private Texture2D _shipBlueTex;
        private Texture2D _shipGreenTex;
        private Texture2D _shipOrangeTex;
        private Texture2D _shipRedTex;

        // 스타일 캐시 (일반 및 대형)
        private GUIStyle _redBtnStyle;
        private GUIStyle _blueBtnStyle;
        private GUIStyle _greenBtnStyle;
        private GUIStyle _yellowBtnStyle;
        private GUIStyle _greyBtnStyle;

        private GUIStyle _redBtnStyleLarge;
        private GUIStyle _blueBtnStyleLarge;
        private GUIStyle _greenBtnStyleLarge;
        private GUIStyle _yellowBtnStyleLarge;
        private GUIStyle _greyBtnStyleLarge;

        private GUIStyle _panelStyle;
        private GUIStyle _trackStyle;
        private GUIStyle _fillStyle;
        private bool _isInitialized = false;

        // 옵션 설정용 볼륨 캐시 (마스터, BGM, SFX 세분화)
        private float _masterVolume = 1.0f;
        private float _bgmVolume = 0.7f;
        private float _sfxVolume = 0.85f;

        // 인게임 하단 라디오 무전 통신 시스템 (게임 화면 방해 없는 1줄 미니 알림)
        private string _radioSpeaker = "";
        private string _radioMessage = "";
        private float _radioTimer = 0f;
        private int _lastRadioMilestone = -1; // -1: 초기화, 0: 0.3초 진입, 1: 15초 기믹, 2: 25초 보스 경보

        private void Start()
        {
            _gameManager = GameManager.Instance;
            _playerStats = FindAnyObjectByType<PlayerStats>();

            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                _masterVolume = FallingDodger.Audio.AudioManager.Instance.MasterVolume;
                _bgmVolume = FallingDodger.Audio.AudioManager.Instance.BGMVolume;
                _sfxVolume = FallingDodger.Audio.AudioManager.Instance.SFXVolume;
            }

            LoadKenneyTextures();
        }

        private void LoadKenneyTextures()
        {
#if UNITY_EDITOR
            _redBtnTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Red/Default/button_rectangle_depth_flat.png");
            _blueBtnTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Blue/Default/button_rectangle_depth_flat.png");
            _greenBtnTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Green/Default/button_rectangle_depth_flat.png");
            _yellowBtnTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Yellow/Default/button_rectangle_depth_flat.png");
            _greyBtnTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Grey/Default/button_rectangle_depth_flat.png");

            _panelTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Grey/Default/button_rectangle_flat.png");
            _redPanelTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Red/Default/button_rectangle_flat.png");
            _bluePanelTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Blue/Default/button_rectangle_flat.png");
            _yellowPanelTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Yellow/Default/button_rectangle_flat.png");

            _starFilledTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Blue/Default/star.png");
            _starEmptyTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Blue/Default/star_outline.png");
            _lifeIconTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Kenney_SpaceShooter/PNG/UI/playerLife1_blue.png");
            _kenneyFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Sprites/kenney_ui-pack/Font/Kenney Future.ttf");

            // 비행기 텍스처 4종
            _shipBlueTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Kenney_SpaceShooter/PNG/playerShip1_blue.png");
            _shipGreenTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Kenney_SpaceShooter/PNG/playerShip1_green.png");
            _shipOrangeTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Kenney_SpaceShooter/PNG/playerShip1_orange.png");
            _shipRedTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Kenney_SpaceShooter/PNG/playerShip1_red.png");
#endif
        }

        private void InitStyles()
        {
            if (_isInitialized) return;

            // 일반 버튼 스타일 (폰트 크기 20, 볼드)
            _redBtnStyle = Create9SliceStyle(_redBtnTex, Color.white, 20);
            _blueBtnStyle = Create9SliceStyle(_blueBtnTex, Color.white, 20);
            _greenBtnStyle = Create9SliceStyle(_greenBtnTex, Color.white, 20);
            _yellowBtnStyle = Create9SliceStyle(_yellowBtnTex, new Color(0.12f, 0.12f, 0.12f), 20);
            _greyBtnStyle = Create9SliceStyle(_greyBtnTex, new Color(0.25f, 0.25f, 0.25f), 20);

            // 메인 타이틀 및 모달 대형 버튼 스타일 (폰트 크기 26 / 24, 볼드)
            _redBtnStyleLarge = Create9SliceStyle(_redBtnTex, Color.white, 26);
            _blueBtnStyleLarge = Create9SliceStyle(_blueBtnTex, Color.white, 26);
            _greenBtnStyleLarge = Create9SliceStyle(_greenBtnTex, Color.white, 26);
            _yellowBtnStyleLarge = Create9SliceStyle(_yellowBtnTex, new Color(0.12f, 0.12f, 0.12f), 24);
            _greyBtnStyleLarge = Create9SliceStyle(_greyBtnTex, new Color(0.2f, 0.2f, 0.2f), 24);

            _panelStyle = new GUIStyle();
            _panelStyle.normal.background = _panelTex;
            _panelStyle.border = new RectOffset(16, 16, 16, 16);

            _trackStyle = new GUIStyle();
            _trackStyle.normal.background = _panelTex;
            _trackStyle.border = new RectOffset(12, 12, 12, 12);

            _fillStyle = new GUIStyle();
            _fillStyle.normal.background = _redBtnTex;
            _fillStyle.border = new RectOffset(14, 14, 14, 14);

            _isInitialized = true;
        }

        private GUIStyle Create9SliceStyle(Texture2D tex, Color textColor, int fontSize = 20, Color? hoverColor = null)
        {
            GUIStyle style = new GUIStyle();
            style.normal.background = tex;
            style.active.background = tex;
            style.hover.background = tex;
            style.focused.background = tex;
            style.onNormal.background = tex;
            style.onHover.background = tex;
            style.onActive.background = tex;
            style.onFocused.background = tex;

            style.border = new RectOffset(16, 16, 14, 18);
            style.alignment = TextAnchor.MiddleCenter;
            style.fontStyle = FontStyle.Bold;
            style.fontSize = fontSize;

            // [마우스 호버 시 글씨 색상 제어]
            // 마우스 호버 시 원본 텍스트 색상을 그대로 유지하여 흰색으로 변하는 현상을 원천 방지
            Color hColor = hoverColor.HasValue ? hoverColor.Value : textColor;

            style.normal.textColor = textColor;
            style.active.textColor = textColor;
            style.hover.textColor = hColor;
            style.focused.textColor = hColor;
            style.onNormal.textColor = textColor;
            style.onActive.textColor = textColor;
            style.onHover.textColor = hColor;
            style.onFocused.textColor = hColor;
            return style;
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

        private GUIStyle CreateLabelStyle(int fontSize = 16, FontStyle fontStyle = FontStyle.Normal, TextAnchor alignment = TextAnchor.MiddleLeft, Color? textColor = null, bool wordWrap = false)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = fontSize,
                fontStyle = fontStyle,
                alignment = alignment,
                wordWrap = wordWrap
            };
            Color col = textColor.HasValue ? textColor.Value : GUI.skin.label.normal.textColor;
            SetTextColor(style, col);
            return style;
        }

        private void Update()
        {
            if (_playerStats == null) _playerStats = FindAnyObjectByType<PlayerStats>();
            if (_gameManager == null) _gameManager = GameManager.Instance;

            // 라디오 무전 타이머 및 스테이지 마일스톤 체크
            if (_gameManager != null)
            {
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

        private void OnGUI()
        {
            if (_gameManager == null) return;
            InitStyles();

            if (_kenneyFont != null)
            {
                GUI.skin.font = _kenneyFont;
            }

            // [호버 색상 전역 방어] Unity IMGUI 기본 라벨/박스의 hover.textColor가 흰색으로 덮어씌워지는 현상 방지
            SetTextColor(GUI.skin.label, GUI.skin.label.normal.textColor);
            SetTextColor(GUI.skin.box, GUI.skin.box.normal.textColor);

            // [핵심] 1280 x 720 고정 해상도 가상 매트릭스 적용
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;

            float scaleX = (float)Screen.width / DESIGN_WIDTH;
            float scaleY = (float)Screen.height / DESIGN_HEIGHT;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scaleX, scaleY, 1f));

            // 현재 게임 상태에 따른 렌더링
            switch (_gameManager.CurrentState)
            {
                case GameState.Title:
                    RenderTitleWindow();
                    break;
                case GameState.StageSelect:
                    RenderStageSelectWindow();
                    break;
                case GameState.Briefing:
                    RenderBriefingWindow();
                    break;
                case GameState.Shop:
                    RenderShopWindow();
                    break;
                case GameState.ShipSelect:
                    RenderShipSelectWindow();
                    break;
                case GameState.Options:
                    RenderOptionsWindow();
                    break;
                case GameState.Playing:
                    RenderInGameHUD();
                    break;
                case GameState.Paused:
                    RenderInGameHUD();
                    RenderPauseWindow();
                    break;
                case GameState.GameOver:
                    RenderInGameHUD();
                    RenderGameOverWindow();
                    break;
                case GameState.StageClear:
                    RenderInGameHUD();
                    RenderStageClearWindow();
                    break;
            }

            // 가상 매트릭스 원복
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        #region Kenney 기본 창 그리기
        private void DrawKenneyWindow(Rect rect, string headerTitle, Color headerColor)
        {
            // 그림자
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            if (_panelTex != null)
                GUI.DrawTexture(new Rect(rect.x + 6, rect.y + 6, rect.width, rect.height), _panelTex);

            // 패널 바디
            GUI.color = Color.white;
            if (_panelStyle.normal.background != null)
                GUI.Box(rect, "", _panelStyle);
            else
                GUI.Box(rect, "");

            // 상단 헤더 바
            Rect headerRect = new Rect(rect.x, rect.y, rect.width, 42);
            GUI.color = headerColor;
            if (_panelTex != null)
                GUI.DrawTexture(headerRect, _panelTex);

            // 헤더 텍스트
            GUI.color = Color.white;
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 15
            };
            SetTextColor(titleStyle, Color.white);
            GUI.Label(headerRect, headerTitle, titleStyle);
        }
        #endregion

        #region 1. [기획서 & 프리뷰 반영] 타이틀 화면 (Title Window)
        private void RenderTitleWindow()
        {
            // -------------------------------------------------------------
            // [A. 좌측 상단 박스]: 파일럿 상태창 (파란 배경 + 하늘색 테두리)
            // -------------------------------------------------------------
            Rect pilotBox = new Rect(40, 40, 360, 640);
            DrawPilotStatusBox(pilotBox);

            // -------------------------------------------------------------
            // [B. 중앙 상단 박스]: 게임 타이틀 (빨간 배경 + 빨간 테두리)
            // -------------------------------------------------------------
            Rect titleBox = new Rect(440, 40, 800, 200);
            DrawGameTitleBox(titleBox);

            // -------------------------------------------------------------
            // [C. 중앙 하단 버튼들]: 4단 구성 (START, SHOP/HANGAR, OPTIONS, QUIT)
            // -------------------------------------------------------------
            float btnX = 580f;
            float btnW = 520f;
            float btnH = 62f;

            // 1. 주황색 배경, 빨간 테두리 -> GAME START
            Rect r1Border = new Rect(btnX, 270, btnW, btnH);
            DrawBorder(r1Border, new Color(0.9f, 0.2f, 0.2f), 3);
            GUI.color = new Color(1f, 0.55f, 0.15f); // 주황색
            if (GUI.Button(r1Border, "GAME START", _redBtnStyleLarge))
            {
                _gameManager.OpenStageSelect();
            }

            // 2. 노란색 배경, 빨간 테두리 2분할 -> SHOP & HANGAR
            float halfW = (btnW - 16f) / 2f;
            Rect r2Left = new Rect(btnX, 350, halfW, btnH);
            Rect r2Right = new Rect(btnX + halfW + 16f, 350, halfW, btnH);

            DrawBorder(r2Left, new Color(0.9f, 0.2f, 0.2f), 3);
            GUI.color = new Color(1f, 0.88f, 0.2f); // 노란색
            if (GUI.Button(r2Left, "SHOP (상점)", _yellowBtnStyleLarge))
            {
                _gameManager.OpenShop();
            }

            DrawBorder(r2Right, new Color(0.9f, 0.2f, 0.2f), 3);
            GUI.color = new Color(1f, 0.88f, 0.2f); // 노란색
            if (GUI.Button(r2Right, "HANGAR (비행기)", _yellowBtnStyleLarge))
            {
                _gameManager.OpenShipSelect();
            }

            // 3. 초록색 배경, 빨간 테두리 -> OPTIONS
            Rect r3Border = new Rect(btnX, 430, btnW, btnH);
            DrawBorder(r3Border, new Color(0.9f, 0.2f, 0.2f), 3);
            GUI.color = new Color(0.2f, 0.8f, 0.35f); // 초록색
            if (GUI.Button(r3Border, "OPTIONS (옵션)", _greenBtnStyleLarge))
            {
                _gameManager.OpenOptions();
            }

            // 4. 하늘색 배경, 노란 테두리 -> QUIT GAME
            Rect r4Border = new Rect(btnX, 510, btnW, btnH);
            DrawBorder(r4Border, new Color(1f, 0.9f, 0.2f), 3);
            GUI.color = new Color(0.15f, 0.7f, 0.95f); // 하늘색
            if (GUI.Button(r4Border, "QUIT GAME (종료)", _blueBtnStyleLarge))
            {
                _gameManager.QuitGame();
            }

            GUI.color = Color.white;

            // 바닥 조작 안내
            GUIStyle guideStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12
            };
            SetTextColor(guideStyle, new Color(0.8f, 0.85f, 0.9f));
            GUI.Label(new Rect(btnX, 595, btnW, 30), "조작키: A / D (좌우 회피)  |  ESC (일시정지 / 뒤로가기)", guideStyle);
        }

        /// <summary>
        /// [좌측 상단] 파일럿 캐릭터 & 보유 골드 & 세부 스탯 정보창
        /// </summary>
        private void DrawPilotStatusBox(Rect rect)
        {
            // 그림자
            GUI.color = new Color(0f, 0f, 0f, 0.4f);
            if (_panelTex != null) GUI.DrawTexture(new Rect(rect.x + 4, rect.y + 4, rect.width, rect.height), _panelTex);

            // 파란색 배경 & 하늘색 테두리
            GUI.color = new Color(0.12f, 0.25f, 0.55f, 0.95f);
            if (_bluePanelTex != null) GUI.DrawTexture(rect, _bluePanelTex);
            else GUI.Box(rect, "");
            DrawBorder(rect, new Color(0.2f, 0.75f, 1f), 3);

            // 헤더 바
            Rect header = new Rect(rect.x, rect.y, rect.width, 38);
            GUI.color = new Color(0.15f, 0.45f, 0.85f);
            if (_panelTex != null) GUI.DrawTexture(header, _panelTex);

            GUI.color = Color.white;
            GUIStyle headerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 14
            };
            SetTextColor(headerStyle, Color.white);
            GUI.Label(header, "PILOT STATUS", headerStyle);

            // 현재 비행기 외형 렌더링
            string shipColor = UpgradeManager.Instance != null ? UpgradeManager.Instance.CurrentShipColor : "blue";
            Texture2D curShipTex = GetShipTexture(shipColor);
            if (curShipTex != null)
            {
                Rect shipRect = new Rect(rect.x + (rect.width - 90) / 2, rect.y + 50, 90, 80);
                GUI.DrawTexture(shipRect, curShipTex, ScaleMode.ScaleToFit);
            }

            // 비행기 이름
            GUIStyle shipNameStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 13
            };
            SetTextColor(shipNameStyle, new Color(0.9f, 0.95f, 1f));
            string shipDisplayName = GetShipDisplayName(shipColor);
            GUI.Label(new Rect(rect.x + 10, rect.y + 135, rect.width - 20, 24), shipDisplayName, shipNameStyle);

            // 보유 골드 표시
            int gold = _gameManager != null ? _gameManager.CurrentGold : 0;
            GUIStyle goldStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 17
            };
            SetTextColor(goldStyle, new Color(1f, 0.88f, 0.2f));
            GUI.Label(new Rect(rect.x + 10, rect.y + 165, rect.width - 20, 30), $"★ {gold:N0} GOLD", goldStyle);

            // 구분선
            DrawHorizontalLine(new Rect(rect.x + 20, rect.y + 205, rect.width - 40, 2), new Color(0.3f, 0.5f, 0.8f, 0.6f));

            // 세부 스탯 표시
            float statY = rect.y + 220;
            float rowH = 46;

            DrawStatRow(rect.x + 25, statY + rowH * 0, rect.width - 50, "최대 체력 (HP)", UpgradeType.MaxHealth, new Color(1f, 0.4f, 0.4f));
            DrawStatRow(rect.x + 25, statY + rowH * 1, rect.width - 50, "이동 속도 (SPD)", UpgradeType.MoveSpeed, new Color(0.4f, 0.9f, 1f));
            DrawStatRow(rect.x + 25, statY + rowH * 2, rect.width - 50, "무적 시간 (INV)", UpgradeType.Invincibility, new Color(1f, 0.9f, 0.3f));
            DrawStatRow(rect.x + 25, statY + rowH * 3, rect.width - 50, "임시 실드 (SHD)", UpgradeType.MaxShield, new Color(0.5f, 0.7f, 1f));
            DrawStatRow(rect.x + 25, statY + rowH * 4, rect.width - 50, "회피 확률 (DDG)", UpgradeType.DodgeChance, new Color(0.5f, 1f, 0.5f));
            DrawStatRow(rect.x + 25, statY + rowH * 5, rect.width - 50, "골드 배율 (GLD)", UpgradeType.GoldMultiplier, new Color(1f, 0.8f, 0.2f));

            // 하단 팁 문구
            GUIStyle tipStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11
            };
            SetTextColor(tipStyle, new Color(0.7f, 0.85f, 1f, 0.8f));
            GUI.Label(new Rect(rect.x + 10, rect.y + 590, rect.width - 20, 30), "[SHOP]에서 골드로 스탯을 강화하세요!", tipStyle);
        }

        private void DrawStatRow(float x, float y, float w, string label, UpgradeType type, Color color)
        {
            int lv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetLevel(type) : 0;
            string shipColor = UpgradeManager.Instance != null ? UpgradeManager.Instance.CurrentShipColor : "blue";

            string baseValStr = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetBaseStatDisplayString(type) : "-";
            string bonusValStr = "";
            Color bonusColor = Color.white;

            // 캐릭터 고유 패시브 보너스 분리 추출
            if (UpgradeManager.Instance != null)
            {
                switch (type)
                {
                    case UpgradeType.MaxHealth:
                        int bonusHp = UpgradeManager.Instance.GetShipPassiveBonusHealth(shipColor);
                        if (bonusHp > 0)
                        {
                            bonusValStr = $" +{bonusHp}";
                            bonusColor = new Color(0.4f, 1f, 0.4f); // 초록색 보너스
                        }
                        break;

                    case UpgradeType.MoveSpeed:
                        float bonusSpd = UpgradeManager.Instance.GetShipPassiveBonusSpeed(shipColor);
                        if (bonusSpd > 0f)
                        {
                            bonusValStr = $" +{bonusSpd:F1}";
                            bonusColor = new Color(0.3f, 0.85f, 1f); // 하늘색 보너스
                        }
                        break;

                    case UpgradeType.DodgeChance:
                        float bonusDodge = UpgradeManager.Instance.GetShipPassiveBonusDodge(shipColor);
                        if (bonusDodge > 0f)
                        {
                            bonusValStr = $" +{Mathf.RoundToInt(bonusDodge * 100)}%";
                            bonusColor = new Color(1f, 0.4f, 0.4f); // 붉은색 보너스
                        }
                        break;

                    case UpgradeType.GoldMultiplier:
                        float bonusGold = UpgradeManager.Instance.GetShipPassiveBonusGold(shipColor);
                        if (bonusGold > 0f)
                        {
                            bonusValStr = $" +{bonusGold:F1}";
                            bonusColor = new Color(1f, 0.9f, 0.2f); // 황금색 보너스
                        }
                        break;
                }
            }

            GUIStyle nameStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 12
            };
            SetTextColor(nameStyle, Color.white);
            GUI.Label(new Rect(x, y, w * 0.45f, 22), label, nameStyle);

            // 우측 수치 영역: 기본 상점 스탯(흰색) + 패시브 보너스(고유 색상)
            float valAreaX = x + w * 0.45f;
            float valAreaW = w * 0.55f;

            if (string.IsNullOrEmpty(bonusValStr))
            {
                GUIStyle valStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontStyle = FontStyle.Bold,
                    fontSize = 12
                };
                SetTextColor(valStyle, Color.white);
                GUI.Label(new Rect(valAreaX, y, valAreaW, 22), baseValStr, valStyle);
            }
            else
            {
                // 보너스가 있는 경우 우측 정렬 수치 분리 출력
                GUIStyle bonusStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontStyle = FontStyle.Bold,
                    fontSize = 12
                };
                SetTextColor(bonusStyle, bonusColor);

                GUIContent bonusContent = new GUIContent(bonusValStr);
                float bonusW = bonusStyle.CalcSize(bonusContent).x + 4f;

                // 보너스 수치 표기 (우측 끝)
                GUI.Label(new Rect(valAreaX + valAreaW - bonusW, y, bonusW, 22), bonusContent, bonusStyle);

                // 기본 수치 표기 (보너스 바로 왼쪽)
                GUIStyle baseStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontStyle = FontStyle.Bold,
                    fontSize = 12
                };
                SetTextColor(baseStyle, Color.white);
                GUI.Label(new Rect(valAreaX, y, valAreaW - bonusW, 22), baseValStr, baseStyle);
            }

            // 레벨 표시 바
            GUIStyle lvStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 10
            };
            SetTextColor(lvStyle, new Color(0.7f, 0.75f, 0.85f));
            GUI.Label(new Rect(x, y + 20, w, 18), $"Lv.{lv}", lvStyle);
        }

        /// <summary>
        /// [중앙 상단] 게임 타이틀 로고 박스 (빨간 배경 + 빨간 테두리)
        /// 추천 타이틀: ASTRO SURVIVOR: EVOLUTION
        /// </summary>
        private void DrawGameTitleBox(Rect rect)
        {
            // 그림자
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            if (_panelTex != null) GUI.DrawTexture(new Rect(rect.x + 5, rect.y + 5, rect.width, rect.height), _panelTex);

            // 빨간색 배경
            GUI.color = new Color(0.85f, 0.18f, 0.22f, 0.95f);
            if (_redPanelTex != null) GUI.DrawTexture(rect, _redPanelTex);
            else GUI.Box(rect, "");

            // 빨간 테두리
            DrawBorder(rect, new Color(1f, 0.35f, 0.35f), 4);

            GUI.color = Color.white;

            // 메인 타이틀 로고
            GUIStyle mainTitleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 36
            };
            SetTextColor(mainTitleStyle, Color.white);
            GUI.Label(new Rect(rect.x, rect.y + 30, rect.width, 50), "ASTRO SURVIVOR", mainTitleStyle);

            // 서브 타이틀
            GUIStyle subTitleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 17
            };
            SetTextColor(subTitleStyle, new Color(1f, 0.9f, 0.3f));
            GUI.Label(new Rect(rect.x, rect.y + 88, rect.width, 28), "EVOLUTION & UPGRADE", subTitleStyle);

            // 슬로건 설명 문구
            GUIStyle sloganStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13
            };
            SetTextColor(sloganStyle, new Color(0.95f, 0.95f, 0.95f, 0.9f));
            GUI.Label(new Rect(rect.x, rect.y + 130, rect.width, 24), "4단계 패턴 진화형 우주 탄막 회피 & 인크레멘탈 성장 아케이드", sloganStyle);
        }
        #endregion

        #region 2. [신규 구현] 상점 화면 (Shop Window)
        private void RenderShopWindow()
        {
            Rect rect = new Rect(140, 45, 1000, 630);
            DrawKenneyWindow(rect, "INCRIMENTAL SHOP - UPGRADE YOUR SHIP", new Color(0.88f, 0.65f, 0.15f));

            int curGold = _gameManager != null ? _gameManager.CurrentGold : 0;

            // 상단 보유 골드 바
            GUIStyle goldHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 20
            };
            SetTextColor(goldHeaderStyle, new Color(0.1f, 0.1f, 0.1f)); // 뚜렷한 진한 검은색
            GUI.Label(new Rect(rect.x, rect.y + 55, rect.width, 32), $"보유 골드: {curGold:N0} G", goldHeaderStyle);

            // 6개 스탯 업그레이드 슬롯 (2열 x 3행)
            UpgradeType[] types = (UpgradeType[])Enum.GetValues(typeof(UpgradeType));
            float startX = rect.x + 40;
            float startY = rect.y + 100;
            float cardW = 445;
            float cardH = 115;
            float gapX = 30;
            float gapY = 18;

            for (int i = 0; i < types.Length; i++)
            {
                UpgradeType t = types[i];
                int col = i % 2;
                int row = i / 2;
                float cx = startX + col * (cardW + gapX);
                float cy = startY + row * (cardH + gapY);

                DrawUpgradeCard(new Rect(cx, cy, cardW, cardH), t, curGold);
            }

            // 하단 뒤로가기 버튼
            Rect backBtnRect = new Rect(rect.x + (rect.width - 240) / 2, rect.y + 560, 240, 48);
            if (GUI.Button(backBtnRect, "BACK TO TITLE", _greyBtnStyle))
            {
                _gameManager.GoToTitle();
            }
        }

        private void DrawUpgradeCard(Rect cardRect, UpgradeType type, int currentGold)
        {
            // 카드 배경
            GUI.color = new Color(0.18f, 0.22f, 0.28f, 0.95f);
            if (_panelTex != null) GUI.DrawTexture(cardRect, _panelTex);
            DrawBorder(cardRect, new Color(0.35f, 0.45f, 0.6f), 2);
            GUI.color = Color.white;

            int lv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetLevel(type) : 0;
            int maxLv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetMaxLevel(type) : 5;
            int cost = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetCost(type) : 0;
            string uName = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetUpgradeName(type) : type.ToString();
            string curStat = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetStatDisplayString(type) : "-";

            bool isMax = lv >= maxLv;
            bool canAfford = currentGold >= cost && !isMax;

            // 스탯 이름 & 레벨
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontStyle = FontStyle.Bold,
                fontSize = 14
            };
            SetTextColor(titleStyle, Color.white);
            GUI.Label(new Rect(cardRect.x + 18, cardRect.y + 14, 250, 24), uName, titleStyle);

            GUIStyle lvStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 12
            };
            SetTextColor(lvStyle, isMax ? new Color(1f, 0.8f, 0.2f) : new Color(0.7f, 0.85f, 1f));
            string lvText = isMax ? $"MAX LEVEL ({lv})" : $"Lv. {lv} / {maxLv}";
            GUI.Label(new Rect(cardRect.x + 18, cardRect.y + 40, 250, 20), lvText, lvStyle);

            // 현재 수치
            GUIStyle curStatStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontStyle = FontStyle.Bold,
                fontSize = 13
            };
            SetTextColor(curStatStyle, new Color(0.4f, 0.95f, 0.5f));
            GUI.Label(new Rect(cardRect.x + 18, cardRect.y + 70, 250, 24), $"현재: {curStat}", curStatStyle);

            // 강화 버튼
            Rect btnRect = new Rect(cardRect.x + cardRect.width - 150, cardRect.y + 30, 134, 54);
            if (isMax)
            {
                GUI.color = new Color(0.6f, 0.6f, 0.6f);
                GUI.Box(btnRect, "최대 강화", _greyBtnStyle);
                GUI.color = Color.white;
            }
            else
            {
                GUIStyle btnStyle = canAfford ? _blueBtnStyle : _greyBtnStyle;
                string btnLabel = $"{cost:N0} G\n[강화]";
                if (GUI.Button(btnRect, btnLabel, btnStyle))
                {
                    if (canAfford && UpgradeManager.Instance != null)
                    {
                        if (UpgradeManager.Instance.TryUpgrade(type, _gameManager))
                        {
                            if (FallingDodger.Audio.AudioManager.Instance != null)
                                FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.UIUpgradeSuccess);
                        }
                    }
                    else
                    {
                        if (FallingDodger.Audio.AudioManager.Instance != null)
                            FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.UIUpgradeError);
                    }
                }
            }
        }
        #endregion

        #region 3. [신규 구현] 비행기(캐릭터) 외형 선택 (Ship Select / Hangar)
        private void RenderShipSelectWindow()
        {
            Rect rect = new Rect(140, 50, 1000, 620);
            DrawKenneyWindow(rect, "HANGAR - SELECT YOUR SHIP", new Color(0.2f, 0.6f, 0.95f));

            GUIStyle tipStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13
            };
            SetTextColor(tipStyle, new Color(0.85f, 0.9f, 1f));
            GUI.Label(new Rect(rect.x, rect.y + 55, rect.width, 24), "출격할 전투기의 도색과 모델을 선택하세요! (인게임에 실시간 적용)", tipStyle);

            string currentSelected = UpgradeManager.Instance != null ? UpgradeManager.Instance.CurrentShipColor : "blue";

            float startX = rect.x + 40;
            float cardW = 210;
            float gap = 26;
            float cardH = 390;
            float startY = rect.y + 100;

            for (int i = 0; i < UpgradeManager.SHIP_COLORS.Length; i++)
            {
                string colorKey = UpgradeManager.SHIP_COLORS[i];
                string name = UpgradeManager.SHIP_NAMES[i];
                Texture2D tex = GetShipTexture(colorKey);
                bool isSelected = colorKey.Equals(currentSelected, StringComparison.OrdinalIgnoreCase);

                Rect cardRect = new Rect(startX + i * (cardW + gap), startY, cardW, cardH);
                DrawShipCard(cardRect, colorKey, name, tex, isSelected);
            }

            // 하단 뒤로가기 버튼
            Rect backBtnRect = new Rect(rect.x + (rect.width - 240) / 2, rect.y + 535, 240, 48);
            if (GUI.Button(backBtnRect, "BACK TO TITLE", _greyBtnStyle))
            {
                _gameManager.GoToTitle();
            }
        }

        private void DrawShipCard(Rect cardRect, string colorKey, string name, Texture2D tex, bool isSelected)
        {
            GUI.color = isSelected ? new Color(0.15f, 0.35f, 0.65f, 0.95f) : new Color(0.18f, 0.22f, 0.28f, 0.95f);
            if (_panelTex != null) GUI.DrawTexture(cardRect, _panelTex);

            Color borderColor = isSelected ? new Color(0.2f, 0.85f, 1f) : new Color(0.35f, 0.45f, 0.55f);
            DrawBorder(cardRect, borderColor, isSelected ? 3 : 2);
            GUI.color = Color.white;

            // 비행기 이름
            GUIStyle nameStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 14
            };
            SetTextColor(nameStyle, isSelected ? new Color(0.3f, 0.9f, 1f) : Color.white);
            GUI.Label(new Rect(cardRect.x + 10, cardRect.y + 20, cardRect.width - 20, 24), name, nameStyle);

            // 비행기 텍스처
            if (tex != null)
            {
                Rect imgRect = new Rect(cardRect.x + (cardRect.width - 120) / 2, cardRect.y + 70, 120, 120);
                GUI.DrawTexture(imgRect, tex, ScaleMode.ScaleToFit);
            }

            // 기체별 설명 및 전용 패시브 라벨
            string shipDesc = "기본 밸런스형 순항기\n기본 성능";
            switch (colorKey.ToLower())
            {
                case "blue":
                    shipDesc = "표준 밸런스형 순항기\n기본 표준 사양 (패시브 없음)";
                    break;
                case "green":
                    shipDesc = "중장갑 방어형 기체\n<color=#66FF66><b>[패시브]</b> 최대 체력 +1</color>";
                    break;
                case "orange":
                    shipDesc = "고속 기동 인터셉터\n<color=#55D5FF><b>[패시브]</b> 이동속도 +1.0 m/s</color>";
                    break;
                case "red":
                    shipDesc = "위상 변위 특수 기체\n<color=#FF6666><b>[패시브]</b> 기본 회피율 +15%</color>";
                    break;
            }

            GUIStyle descStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                richText = true
            };
            SetTextColor(descStyle, new Color(0.85f, 0.9f, 0.95f));
            GUI.Label(new Rect(cardRect.x + 10, cardRect.y + 215, cardRect.width - 20, 50), shipDesc, descStyle);

            // 선택 버튼
            Rect btnRect = new Rect(cardRect.x + 20, cardRect.y + 300, cardRect.width - 40, 50);
            if (isSelected)
            {
                GUI.color = new Color(0.4f, 0.9f, 0.4f);
                GUI.Box(btnRect, "장착 중 (ACTIVE)", _greenBtnStyle);
                GUI.color = Color.white;
            }
            else
            {
                if (GUI.Button(btnRect, "선택하기", _blueBtnStyle))
                {
                    if (UpgradeManager.Instance != null)
                    {
                        UpgradeManager.Instance.CurrentShipColor = colorKey;
                    }
                }
            }
        }
        #endregion

        #region 4. [신규 구현] 옵션 화면 (Options Window)
        private void RenderOptionsWindow()
        {
            Rect rect = new Rect(340, 45, 600, 630);
            DrawKenneyWindow(rect, "GAME OPTIONS", new Color(0.25f, 0.75f, 0.45f));

            GUILayout.BeginArea(new Rect(rect.x + 40, rect.y + 55, rect.width - 80, rect.height - 70));

            // 해상도 안내
            GUIStyle infoHeader = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 15
            };
            SetTextColor(infoHeader, new Color(0.08f, 0.08f, 0.08f)); // 진한 검은색
            GUILayout.Label("화면 설정 (Screen Resolution)", infoHeader);

            GUIStyle infoBody = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 12
            };
            SetTextColor(infoBody, new Color(0.18f, 0.18f, 0.18f)); // 짙은 먹색 볼드
            GUILayout.Label("• 목표 해상도: 1280 x 720 (16:9 가로 고정 비율)\n• 창 모드 / 전체 화면에서도 가상 매트릭스로 비율이 유지됩니다.", infoBody);
            GUILayout.Space(12);

            // 1. 전체 마스터 볼륨 (Master Volume)
            GUILayout.Label($"전체 음량 (Master) : {Mathf.RoundToInt(_masterVolume * 100)}%", infoHeader);
            float newMaster = GUILayout.HorizontalSlider(_masterVolume, 0f, 1f);
            if (Mathf.Abs(newMaster - _masterVolume) > 0.005f)
            {
                _masterVolume = newMaster;
                if (FallingDodger.Audio.AudioManager.Instance != null)
                    FallingDodger.Audio.AudioManager.Instance.SetMasterVolume(_masterVolume);
            }
            GUILayout.Space(8);

            // 2. 배경음악 볼륨 (BGM Volume)
            GUILayout.Label($"배경음악 (BGM) : {Mathf.RoundToInt(_bgmVolume * 100)}%", infoHeader);
            float newBgm = GUILayout.HorizontalSlider(_bgmVolume, 0f, 1f);
            if (Mathf.Abs(newBgm - _bgmVolume) > 0.005f)
            {
                _bgmVolume = newBgm;
                if (FallingDodger.Audio.AudioManager.Instance != null)
                    FallingDodger.Audio.AudioManager.Instance.SetBGMVolume(_bgmVolume);
            }
            GUILayout.Space(8);

            // 3. 효과음 볼륨 (SFX Volume)
            GUILayout.Label($"효과음 (SFX) : {Mathf.RoundToInt(_sfxVolume * 100)}%", infoHeader);
            float newSfx = GUILayout.HorizontalSlider(_sfxVolume, 0f, 1f);
            if (Mathf.Abs(newSfx - _sfxVolume) > 0.005f)
            {
                _sfxVolume = newSfx;
                if (FallingDodger.Audio.AudioManager.Instance != null)
                    FallingDodger.Audio.AudioManager.Instance.SetSFXVolume(_sfxVolume);
            }
            GUILayout.Space(12);

            // 음원 및 에셋 라이선스 크레딧 표기 (CC-BY 4.0 및 CC0 저작권 준수)
            GUIStyle creditHeader = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 13
            };
            SetTextColor(creditHeader, new Color(0.12f, 0.35f, 0.65f));
            GUILayout.Label("라이선스 및 크레딧 (Credits & License)", creditHeader);

            GUIStyle creditBody = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Normal
            };
            SetTextColor(creditBody, new Color(0.2f, 0.2f, 0.25f));
            GUILayout.Label("• BGM: \"Mesmerizing Galaxy Loop\" Kevin MacLeod (incompetech.com)\n  Licensed under Creative Commons: By Attribution 4.0 License\n• SFX & Sprites: Kenney (kenney.nl) - CC0 1.0 Universal", creditBody);
            GUILayout.Space(12);

            // 조작키 안내
            GUILayout.Label("조작 방법 (Key Controls)", infoHeader);
            GUILayout.Label("• 좌우 이동: A / D 키 또는 ← / → 방향키 | 메뉴: ESC 키", infoBody);
            GUILayout.Space(12);

            // [개발 편의] 저장 데이터 초기화 버튼
            GUI.color = new Color(1f, 0.4f, 0.4f);
            if (GUILayout.Button("저장 데이터 초기화 (Reset Save Data)", _redBtnStyle, GUILayout.Height(34)))
            {
                _gameManager.ResetAllGameData();
            }
            GUI.color = Color.white;
            GUILayout.Space(10);

            if (GUILayout.Button("BACK TO TITLE", _greyBtnStyle, GUILayout.Height(42)))
            {
                _gameManager.GoToTitle();
            }

            GUILayout.EndArea();
        }
        #endregion

        #region 5. 스테이지 선택 창 (Stage Select Window)
        private void RenderStageSelectWindow()
        {
            float w = 500f;
            float h = 480f;
            float x = (DESIGN_WIDTH - w) / 2;
            float y = (DESIGN_HEIGHT - h) / 2;
            Rect rect = new Rect(x, y, w, h);

            DrawKenneyWindow(rect, "SELECT STAGE", new Color(0.2f, 0.55f, 0.95f));

            GUILayout.BeginArea(new Rect(x + 30, y + 55, w - 60, h - 70));

            GUIStyle tip = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12
            };
            SetTextColor(tip, Color.gray);
            GUILayout.Label("도전할 난이도 스테이지를 선택하세요", tip);
            GUILayout.Space(12);

            string[] stageNames = {
                "1단계: 수직 기본 낙하 (초급)",
                "2단계: 사선 낙하 & 거대화 (중급)",
                "3단계: 경고 표시 & 하단 역류 (상급)",
                "4단계: 카오스 난사 & 총력전 (극악)"
            };

            for (int s = 1; s <= 4; s++)
            {
                int stars = _gameManager.GetBestStars(s);
                string starIcons = GetStarString(stars);
                string btnText = $"{stageNames[s - 1]}\n최고 기록: {starIcons}";

                GUIStyle btnStyle = (s == _gameManager.CurrentStage) ? _blueBtnStyle : _greyBtnStyle;

                if (GUILayout.Button(btnText, btnStyle, GUILayout.Height(58)))
                {
                    _gameManager.OpenBriefing(s);
                }
                GUILayout.Space(8);
            }

            GUILayout.Space(8);
            if (GUILayout.Button("TITLE MENU", _greyBtnStyle, GUILayout.Height(40)))
            {
                _gameManager.GoToTitle();
            }

            GUILayout.EndArea();
        }

        private string GetStarString(int count)
        {
            if (count <= 0) return "미달성";
            string s = "";
            for (int i = 0; i < count; i++) s += "★ ";
            for (int i = count; i < 3; i++) s += "☆ ";
            return s.Trim();
        }
        #endregion

        #region 6. 인게임 상단 3단 반응형 HUD (1280x720 기준)
        private void RenderInGameHUD()
        {
            float topY = 16f;
            float barH = 50f;

            // [좌측]: 골드 바 (X = 40, W = 220)
            Rect goldRect = new Rect(40, topY, 220, barH);
            DrawHUDBox(goldRect);
            int gold = _gameManager != null ? _gameManager.CurrentGold : 0;
            GUIStyle goldStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 15
            };
            SetTextColor(goldStyle, new Color(1f, 0.88f, 0.2f));
            GUI.Label(goldRect, $"★ {gold:N0} G", goldStyle);

            // [중앙]: 진행도 프로그레스 바 또는 보스전 전용 HUD (X = 290, W = 700)
            Rect progressRect = new Rect(290, topY, 700, barH);
            DrawHUDBox(progressRect);

            if (_gameManager != null && _gameManager.IsBossPhase && _gameManager.CurrentBoss != null)
            {
                var boss = _gameManager.CurrentBoss;
                float overheatRatio = boss.OverheatRatio;

                // 내부 Fill 바 (붉은빛 과열 게이지)
                Rect fillTrack = new Rect(progressRect.x + 12, progressRect.y + 12, progressRect.width - 24, progressRect.height - 24);
                GUI.color = new Color(0.12f, 0.08f, 0.08f, 0.9f);
                if (_panelTex != null) GUI.DrawTexture(fillTrack, _panelTex);

                Rect fillBar = new Rect(fillTrack.x, fillTrack.y, fillTrack.width * overheatRatio, fillTrack.height);
                Color overheatColor = Color.Lerp(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.15f, 0.15f), overheatRatio);
                GUI.color = overheatColor;
                if (_redBtnTex != null) GUI.DrawTexture(fillBar, _redBtnTex);
                GUI.color = Color.white;

                // 붉은 테두리 경고 점멸
                float borderAlpha = 0.6f + Mathf.PingPong(Time.time * 3f, 0.4f);
                DrawBorder(progressRect, new Color(1f, 0.2f, 0.2f, borderAlpha), 2);

                // 라벨 오버레이
                GUIStyle bossStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = 13
                };
                SetTextColor(bossStyle, Color.white);

                float remainSec = Mathf.Max(0f, boss.BattleDuration - boss.Timer);
                string bossStatusStr = overheatRatio >= 1.0f ?
                    $"[BOSS] {boss.BossName}   //   [CRITICAL OVERHEAT - 폭발 임박!]" :
                    $"[BOSS] {boss.BossName}   //   코어 과열: {Mathf.RoundToInt(overheatRatio * 100)}% ({remainSec:F1}s 남음)";
                GUI.Label(progressRect, bossStatusStr, bossStyle);
            }
            else
            {
                float survTime = _gameManager != null ? _gameManager.SurvivalTime : 0f;
                float clearTime = _gameManager != null ? _gameManager.StageClearTime : 30f;
                float ratio = Mathf.Clamp01(survTime / clearTime);
                int curStage = _gameManager != null ? _gameManager.CurrentStage : 1;

                // 내부 Fill 바
                Rect fillTrack = new Rect(progressRect.x + 12, progressRect.y + 12, progressRect.width - 24, progressRect.height - 24);
                GUI.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);
                if (_panelTex != null) GUI.DrawTexture(fillTrack, _panelTex);

                Rect fillBar = new Rect(fillTrack.x, fillTrack.y, fillTrack.width * ratio, fillTrack.height);
                GUI.color = new Color(0.2f, 0.7f, 1f);
                if (_blueBtnTex != null) GUI.DrawTexture(fillBar, _blueBtnTex);
                GUI.color = Color.white;

                // 라벨 오버레이
                GUIStyle progStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = 13
                };
                SetTextColor(progStyle, Color.white);
                GUI.Label(progressRect, $"STAGE {curStage}   |   생존: {survTime:F1}s / {clearTime:F0}s  ({Mathf.RoundToInt(ratio * 100)}%)", progStyle);
            }

            // [우측]: 체력 및 실드 아이콘 (X = 1020, W = 220)
            Rect lifeRect = new Rect(1020, topY, 220, barH);
            DrawHUDBox(lifeRect);

            int hp = _playerStats != null ? _playerStats.CurrentHealth : 3;
            int maxHp = _playerStats != null ? _playerStats.MaxHealth : 3;
            int shield = _playerStats != null ? _playerStats.CurrentShield : 0;

            GUIStyle lifeStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 13
            };
            SetTextColor(lifeStyle, new Color(1f, 0.35f, 0.35f));

            string lifeStr = $"HP: {hp}/{maxHp}";
            if (shield > 0) lifeStr += $"  (SHD: +{shield})";
            GUI.Label(lifeRect, lifeStr, lifeStyle);

            // [하단 미니 라디오 무전 바] - 게임 플레이/회피 시야를 가리지 않도록 비행기 아래 최하단(Y: 668) 1줄 반투명 노출
            if (_radioTimer > 0f && !string.IsNullOrEmpty(_radioMessage))
            {
                float alpha = Mathf.Clamp01(_radioTimer / 0.5f);
                DrawBottomRadioBar(alpha);
            }
        }

        private void DrawHUDBox(Rect rect)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            if (_panelTex != null) GUI.DrawTexture(new Rect(rect.x + 3, rect.y + 3, rect.width, rect.height), _panelTex);

            GUI.color = new Color(0.15f, 0.2f, 0.28f, 0.9f);
            if (_panelTex != null) GUI.DrawTexture(rect, _panelTex);
            DrawBorder(rect, new Color(0.3f, 0.45f, 0.65f), 2);
            GUI.color = Color.white;
        }
        #endregion

        #region 7. 일시정지, 게임오버, 스테이지 클리어 팝업
        private void RenderPauseWindow()
        {
            float w = 380f;
            float h = 280f;
            float x = (DESIGN_WIDTH - w) / 2;
            float y = (DESIGN_HEIGHT - h) / 2;
            Rect rect = new Rect(x, y, w, h);

            DrawKenneyWindow(rect, "PAUSED", new Color(0.2f, 0.7f, 0.35f));

            GUILayout.BeginArea(new Rect(x + 30, y + 60, w - 60, h - 80));

            if (GUILayout.Button("RESUME (계속하기)", _greenBtnStyle, GUILayout.Height(46)))
            {
                _gameManager.ResumeGame();
            }
            GUILayout.Space(10);

            if (GUILayout.Button("OPTIONS (옵션)", _blueBtnStyle, GUILayout.Height(42)))
            {
                _gameManager.OpenOptions();
            }
            GUILayout.Space(10);

            if (GUILayout.Button("TITLE (타이틀로)", _greyBtnStyle, GUILayout.Height(42)))
            {
                _gameManager.GoToTitle();
            }

            GUILayout.EndArea();
        }

        private void RenderGameOverWindow()
        {
            float w = 420f;
            float h = 320f;
            float x = (DESIGN_WIDTH - w) / 2;
            float y = (DESIGN_HEIGHT - h) / 2;
            Rect rect = new Rect(x, y, w, h);

            DrawKenneyWindow(rect, "GAME OVER", new Color(0.85f, 0.2f, 0.2f));

            GUILayout.BeginArea(new Rect(x + 30, y + 60, w - 60, h - 80));

            GUIStyle failStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 18
            };
            SetTextColor(failStyle, new Color(0.9f, 0.2f, 0.2f));
            GUILayout.Label("MISSION FAILED", failStyle);

            GUIStyle descStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                wordWrap = true
            };
            SetTextColor(descStyle, Color.gray);
            GUILayout.Label($"[HQ 통신 // 엘레나]\n\"신호 두절... 탈출 포드 사출! 아스트로-1, 대답하세요...!\"\n생존 시간: {_gameManager.SurvivalTime:F1}초 | 상점에서 스탯을 강화해 다시 도전하세요!", descStyle);
            GUILayout.Space(14);

            if (GUILayout.Button("RETRY (재시도)", _redBtnStyle, GUILayout.Height(44)))
            {
                _gameManager.RestartCurrentStage();
            }
            GUILayout.Space(8);

            if (GUILayout.Button("SHOP (상점 가기)", _yellowBtnStyle, GUILayout.Height(40)))
            {
                _gameManager.OpenShop();
            }
            GUILayout.Space(8);

            if (GUILayout.Button("TITLE (타이틀)", _greyBtnStyle, GUILayout.Height(36)))
            {
                _gameManager.GoToTitle();
            }

            GUILayout.EndArea();
        }

        private void RenderStageClearWindow()
        {
            float w = 460f;
            float h = 400f;
            float x = (DESIGN_WIDTH - w) / 2;
            float y = (DESIGN_HEIGHT - h) / 2;
            Rect rect = new Rect(x, y, w, h);

            DrawKenneyWindow(rect, "STAGE CLEAR!", new Color(0.15f, 0.55f, 0.95f));

            GUILayout.BeginArea(new Rect(x + 30, y + 55, w - 60, h - 70));

            GUIStyle title = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 20
            };
            SetTextColor(title, new Color(0.2f, 0.8f, 1f));
            GUILayout.Label($"STAGE {_gameManager.CurrentStage} CLEARED!", title);
            GUILayout.Space(10);

            // 별점 3개 표시
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            int stars = _gameManager.LastEarnedStars;
            for (int i = 1; i <= 3; i++)
            {
                DrawStarIcon(i <= stars);
                GUILayout.Space(8);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(6);

            // 오퍼레이터 승리 무전
            GUIStyle victoryRadio = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                fontStyle = FontStyle.Bold
            };
            SetTextColor(victoryRadio, new Color(0.25f, 0.9f, 0.45f));
            GUILayout.Label("[HQ 통신 // 엘레나] \"보스 격침 확인! 대단한 비행이었습니다, 아스트로-1!\"", victoryRadio);
            GUILayout.Space(6);

            // 보상 골드 안내
            GUIStyle goldRewardStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 14
            };
            if (_gameManager.IsNewStarRecord)
            {
                SetTextColor(goldRewardStyle, new Color(1f, 0.85f, 0.1f));
                GUILayout.Label($"★ 신규 별 달성 보너스: +{_gameManager.LastAwardedGold} G!", goldRewardStyle);
            }
            else
            {
                SetTextColor(goldRewardStyle, Color.gray);
                GUILayout.Label("이미 최고 별점을 달성한 스테이지입니다.", goldRewardStyle);
            }
            GUILayout.Space(16);

            if (_gameManager.CurrentStage < 4)
            {
                if (GUILayout.Button("NEXT STAGE (다음 단계)", _blueBtnStyle, GUILayout.Height(44)))
                {
                    _gameManager.NextStage();
                }
                GUILayout.Space(8);
            }

            if (GUILayout.Button("SHOP (상점)", _yellowBtnStyle, GUILayout.Height(38)))
            {
                _gameManager.OpenShop();
            }
            GUILayout.Space(8);

            if (GUILayout.Button("STAGE SELECT (목록)", _greyBtnStyle, GUILayout.Height(36)))
            {
                _gameManager.OpenStageSelect();
            }

            GUILayout.EndArea();
        }

        private void DrawStarIcon(bool filled)
        {
            Texture2D tex = filled ? _starFilledTex : _starEmptyTex;
            if (tex != null)
            {
                Rect r = GUILayoutUtility.GetRect(38, 38);
                GUI.color = filled ? new Color(1f, 0.85f, 0.1f) : new Color(0.5f, 0.5f, 0.5f);
                GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }
            else
            {
                GUILayout.Label(filled ? "★" : "☆", GUILayout.Width(30));
            }
        }
        #endregion

        #region 8. [신규] 작전 브리핑 모달 (Mission Briefing Window)
        private void RenderBriefingWindow()
        {
            float w = 1000f;
            float h = 600f;
            float x = (DESIGN_WIDTH - w) / 2;
            float y = (DESIGN_HEIGHT - h) / 2;
            Rect rect = new Rect(x, y, w, h);

            int stage = _gameManager != null ? _gameManager.CurrentStage : 1;
            string stageTitle = $"MISSION BRIEFING - STAGE {stage}";
            DrawKenneyWindow(rect, stageTitle, new Color(0.85f, 0.55f, 0.15f));

            GUILayout.BeginArea(new Rect(x + 40, y + 55, w - 80, h - 75));

            // 상단 작전명 및 구역 (요청 반영: 100% 깔끔한 영문 22pt 볼드, 1줄 고정)
            GUIStyle opTitleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontStyle = FontStyle.Bold,
                fontSize = 22,
                wordWrap = false
            };
            SetTextColor(opTitleStyle, new Color(0.08f, 0.08f, 0.08f));
            string opName = GetOperationName(stage);
            string opSector = GetOperationSector(stage);
            GUILayout.Label($"{opName}   |   {opSector}", opTitleStyle);
            GUILayout.Space(12);

            // 좌우 2분할 레이아웃
            GUILayout.BeginHorizontal();

            // [좌측]: 전술 지휘관 브리핑 (W = 530, 본문 글자 크기 17pt)
            GUILayout.BeginVertical(GUILayout.Width(530));
            GUIStyle subHeader = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 18
            };
            SetTextColor(subHeader, new Color(0.08f, 0.28f, 0.65f));
            GUILayout.Label("■ 전술 오퍼레이터 브리핑 (HQ 통신)", subHeader);
            GUILayout.Space(6);

            GUIStyle briefBody = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                wordWrap = true,
                richText = true
            };
            SetTextColor(briefBody, new Color(0.12f, 0.12f, 0.12f));
            GUILayout.Label(GetOperationBriefingText(stage), briefBody);
            GUILayout.EndVertical();

            GUILayout.Space(25);

            // [우측]: 위험 구조물 & 보스 정보 박스 (W = 370, 기믹/보스 17pt, 설명 15pt)
            GUILayout.BeginVertical(GUILayout.Width(370));
            GUILayout.Label("■ 구역 전술 정보 (Tactical Intel)", subHeader);
            GUILayout.Space(6);

            GUIStyle intelTitle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 17
            };
            SetTextColor(intelTitle, new Color(0.85f, 0.18f, 0.1f));

            GUIStyle intelBody = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                wordWrap = true,
                richText = true
            };
            SetTextColor(intelBody, new Color(0.14f, 0.14f, 0.14f));

            GUILayout.Label($"[레벨 기믹] {GetHazardName(stage)}", intelTitle);
            GUILayout.Label(GetHazardDesc(stage), intelBody);
            GUILayout.Space(14);

            GUILayout.Label($"[조우 보스] {GetBossName(stage)}", intelTitle);
            GUILayout.Label(GetBossDesc(stage), intelBody);
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();

            // 하단 액션 버튼 (출격하기 / 뒤로가기)
            GUILayout.BeginHorizontal();

            GUI.color = new Color(0.4f, 0.9f, 0.45f);
            if (GUILayout.Button("작전 개시 - 출격 (SORTIE)", _greenBtnStyleLarge, GUILayout.Height(56)))
            {
                _gameManager.StartStage(stage);
            }
            GUI.color = Color.white;

            GUILayout.Space(20);

            if (GUILayout.Button("작전 취소 (BACK)", _greyBtnStyleLarge, GUILayout.Width(250), GUILayout.Height(56)))
            {
                _gameManager.OpenStageSelect();
            }

            GUILayout.EndHorizontal();

            GUILayout.EndArea();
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
                           "적의 선봉 정찰 드론들이 수직 궤도 폭격을 가하고 있으며, 구역 중반부터 난반사 암석 파편이 낙하합니다.\n\n" +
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
                case 1: return "난반사 소행성 파편류";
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
                case 1: return "• 중반부터 불규칙 각도의 암석 파편 낙하\n• 좌우 무빙 라인을 넓게 확보하여 회피";
                case 2: return "• 거대 잔해가 좌우로 순항하며 3방향 고속 파편 방출\n• 사선 탄막이 점진적으로 거대 팽창";
                case 3: return "• 소형 블랙홀의 인력에 맞서 부스터 지속 조작\n• 바닥 붉은 점멸 3초 후 고열 플라즈마 역류";
                case 4: return "• 붉은 경고선 후 고압 전자기 격벽 활성화\n• 레이저가 꺼진 안전 통로를 신속히 선점";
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
                case 1: return "• 주 패턴: 전방 굴착 드릴 빔포 & 운석 산탄\n• 공략 팁: 정면 사선 이탈 후 양 날개 바깥 회피";
                case 2: return "• 주 패턴: 양현 사선 레이저 & 거대 플라즈마구\n• 공략 팁: 사선 교차점을 피해 중앙 안전선 확보";
                case 3: return "• 주 패턴: 전방위 바닥 역류 파동 & 3단 조준 저격\n• 공략 팁: 폭발 순간 고도 상승 및 지그재그 기동";
                case 4: return "• 주 패턴: 360도 전방위 나선 탄막 & 시공간 폭격\n• 공략 팁: 나선 회전 틈새를 파고드는 극한의 무빙";
                default: return "• 적의 핵심 공격 패턴을 분석하여 생존하십시오.";
            }
        }
        #endregion

        #region 9. [신규] 인게임 하단 라디오 무전 바 (방해 없는 1줄 연출)
        public void TriggerRadio(string speaker, string message, float duration = 3.8f)
        {
            _radioSpeaker = speaker;
            _radioMessage = message;
            _radioTimer = duration;

            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.RadioBeep, 0.7f);
            }
        }

        private void DrawBottomRadioBar(float alpha)
        {
            Rect barRect = new Rect(140, 668, 1000, 36);

            // 반투명 다크 배경 (배경 탄막 시야 유지)
            GUI.color = new Color(0.06f, 0.1f, 0.16f, 0.85f * alpha);
            if (_panelTex != null) GUI.DrawTexture(barRect, _panelTex);

            // 사이안 테두리
            DrawBorder(barRect, new Color(0.2f, 0.75f, 0.95f, 0.85f * alpha), 2);
            GUI.color = Color.white;

            // 스피커 라벨
            GUIStyle speakerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontStyle = FontStyle.Bold,
                fontSize = 12
            };
            SetTextColor(speakerStyle, new Color(0.3f, 0.95f, 1f, alpha));
            GUI.Label(new Rect(barRect.x + 16, barRect.y, 160, 36), $"[{_radioSpeaker}]", speakerStyle);

            // 메시지 라벨
            GUIStyle msgStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 12
            };
            SetTextColor(msgStyle, new Color(0.95f, 0.95f, 0.95f, alpha));
            GUI.Label(new Rect(barRect.x + 180, barRect.y, barRect.width - 195, 36), _radioMessage, msgStyle);
        }

        private string GetStageRadioStart(int stage)
        {
            switch (stage)
            {
                case 1: return "아스트로-1, 전장 진입 확인. 침착하게 탄막 틈을 파고드세요.";
                case 2: return "잔해 지대 진입. 사선 교차 사격에 주의하여 중앙을 벗어나세요.";
                case 3: return "심홍 성운 돌파 시작. 바닥 붉은 경고가 뜨면 즉시 고도를 높이세요!";
                case 4: return "최종 구역 돌입. 위아래 양방향 탄막 협공에 주의하세요!";
                default: return "전장 진입 확인. 침착하게 회피하십시오.";
            }
        }

        private string GetStageRadioHazard(int stage)
        {
            switch (stage)
            {
                case 1: return "주의! 소행성 암석 파편 난반사 시작! 무빙 라인을 넓히세요!";
                case 2: return "경고! 순항형 거대 잔해 진입! 좌우 압박과 하향 파편 폭발에 주의하세요!";
                case 3: return "주의! 중력 왜곡 블랙홀 발생! 바닥 플라즈마를 피해 부스터를 가동하세요!";
                case 4: return "경고! 전자기 레이저 격벽 가동! 붉은 경고선을 피해 안전 통로로 이동하세요!";
                default: return "구역 고유 장애물 가동! 궤도를 우회하십시오!";
            }
        }

        private string GetStageRadioBoss(int stage)
        {
            switch (stage)
            {
                case 1: return "WARNING! 파쇄 모함 접근! 정면 드릴 빔포 사선을 피하세요!";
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
            // 상단
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), Texture2D.whiteTexture);
            // 하단
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), Texture2D.whiteTexture);
            // 좌측
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            // 우측
            GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawHorizontalLine(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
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
