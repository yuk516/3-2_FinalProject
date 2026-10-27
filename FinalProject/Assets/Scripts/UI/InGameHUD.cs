using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using FallingDodger.Core;
using FallingDodger.Player;

namespace FallingDodger.UI
{
    /// <summary>
    /// 모던 아케이드 UI 시스템
    /// [인게임 상단 3단 레이아웃]
    /// - 좌측 상단: 골드(재화) 배지
    /// - 중앙 상단: 시간 경과 좌->우 스크롤 게이지 바 (Progress Bar)
    /// - 우측 상단: 생명력(하트/라이프 아이콘)
    /// [타이틀 Red창 / 스테이지 Blue창 / 일시정지 Green창 / 클리어 별 3개 연출]
    /// </summary>
    public class InGameHUD : MonoBehaviour
    {
        private PlayerStats _playerStats;
        private GameManager _gameManager;

        // Kenney 리소스 캐시
        private Texture2D _redBtnTex;
        private Texture2D _blueBtnTex;
        private Texture2D _greenBtnTex;
        private Texture2D _greyBtnTex;
        private Texture2D _panelTex;
        private Texture2D _starFilledTex;
        private Texture2D _starEmptyTex;
        private Texture2D _lifeIconTex;
        private Font _kenneyFont;

        // 스타일 캐시
        private GUIStyle _redBtnStyle;
        private GUIStyle _blueBtnStyle;
        private GUIStyle _greenBtnStyle;
        private GUIStyle _greyBtnStyle;
        private GUIStyle _panelStyle;
        private GUIStyle _trackStyle;
        private GUIStyle _fillStyle;
        private bool _isInitialized = false;

        private void Start()
        {
            _playerStats = FindAnyObjectByType<PlayerStats>();
            _gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();

            LoadKenneyTextures();
        }

        private void LoadKenneyTextures()
        {
#if UNITY_EDITOR
            _redBtnTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Red/Default/button_rectangle_depth_flat.png");
            _blueBtnTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Blue/Default/button_rectangle_depth_flat.png");
            _greenBtnTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Green/Default/button_rectangle_depth_flat.png");
            _greyBtnTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Grey/Default/button_rectangle_depth_flat.png");
            _panelTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Grey/Default/button_rectangle_flat.png");
            _starFilledTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Blue/Default/star.png");
            _starEmptyTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/kenney_ui-pack/PNG/Blue/Default/star_outline.png");
            _lifeIconTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Kenney_SpaceShooter/PNG/UI/playerLife1_blue.png");
            _kenneyFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Sprites/kenney_ui-pack/Font/Kenney Future.ttf");
#endif
        }

        private void InitStyles()
        {
            if (_isInitialized) return;

            _redBtnStyle = Create9SliceStyle(_redBtnTex, Color.white);
            _blueBtnStyle = Create9SliceStyle(_blueBtnTex, Color.white);
            _greenBtnStyle = Create9SliceStyle(_greenBtnTex, Color.white);
            _greyBtnStyle = Create9SliceStyle(_greyBtnTex, new Color(0.2f, 0.2f, 0.2f));

            _panelStyle = new GUIStyle();
            _panelStyle.normal.background = _panelTex;
            _panelStyle.border = new RectOffset(16, 16, 16, 16);

            // 게이지 바 트랙(배경) 스타일
            _trackStyle = new GUIStyle();
            _trackStyle.normal.background = _panelTex;
            _trackStyle.border = new RectOffset(12, 12, 12, 12);

            // 게이지 바 채움(Fill) 스타일
            _fillStyle = new GUIStyle();
            _fillStyle.normal.background = _redBtnTex;
            _fillStyle.border = new RectOffset(14, 14, 14, 14);

            _isInitialized = true;
        }

        private GUIStyle Create9SliceStyle(Texture2D tex, Color textColor)
        {
            GUIStyle style = new GUIStyle();
            style.normal.background = tex;
            style.active.background = tex;
            style.border = new RectOffset(16, 16, 14, 18);
            style.alignment = TextAnchor.MiddleCenter;
            style.fontStyle = FontStyle.Bold;
            style.fontSize = 12;
            style.normal.textColor = textColor;
            style.active.textColor = textColor;
            return style;
        }

        private void Update()
        {
            if (_gameManager == null) return;

            bool isRestartPressed = false;

#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                isRestartPressed = true;
            }
#endif
            if (!isRestartPressed)
            {
                try { if (Input.GetKeyDown(KeyCode.R)) isRestartPressed = true; } catch { }
            }

            if (isRestartPressed && (_gameManager.CurrentState == GameState.Playing || 
                                     _gameManager.CurrentState == GameState.GameOver || 
                                     _gameManager.CurrentState == GameState.StageClear))
            {
                _gameManager.RestartCurrentStage();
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

            switch (_gameManager.CurrentState)
            {
                case GameState.Title:
                    RenderTitleWindow();
                    break;
                case GameState.StageSelect:
                    RenderStageSelectWindow();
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
        }

        #region Kenney 창 프레임 렌더러
        private void DrawKenneyWindow(Rect rect, string headerTitle, Color headerColor)
        {
            // 그림자
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            if (_panelTex != null)
                GUI.DrawTexture(new Rect(rect.x + 5, rect.y + 6, rect.width, rect.height), _panelTex);

            // 바디 패널
            GUI.color = Color.white;
            if (_panelStyle.normal.background != null)
                GUI.Box(rect, "", _panelStyle);
            else
                GUI.Box(rect, "");

            // 헤더 배너
            Rect headerRect = new Rect(rect.x, rect.y, rect.width, 38);
            GUI.color = headerColor;
            if (_panelTex != null)
                GUI.DrawTexture(headerRect, _panelTex);

            // 헤더 텍스트
            GUI.color = Color.white;
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 13
            };
            titleStyle.normal.textColor = Color.white;
            GUI.Label(headerRect, headerTitle, titleStyle);
        }
        #endregion

        #region [요청 반영] 인게임 상단 3단 HUD (좌: 골드, 중: 프로그레스바, 우: 하트)
        private void RenderInGameHUD()
        {
            int hp = _playerStats != null ? _playerStats.CurrentHealth : 0;
            int maxHp = _playerStats != null ? _playerStats.MaxHealth : 3;
            int shield = _playerStats != null ? _playerStats.CurrentShield : 0;
            float time = _gameManager.SurvivalTime;
            float clearTime = _gameManager.StageClearTime;
            int gold = _gameManager.CurrentGold;
            int stage = _gameManager.CurrentStage;

            float marginY = 8f;
            float hudH = 26f;

            // -------------------------------------------------------------
            // 1. [좌측 상단] 골드 표시 배지 (글자 길이에 맞춘 슬림 반투명 다크 필)
            // -------------------------------------------------------------
            GUIStyle goldStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 11
            };
            goldStyle.normal.textColor = new Color(1f, 0.92f, 0.35f);
            string goldText = $"💰 {gold} G";
            Vector2 goldSize = goldStyle.CalcSize(new GUIContent(goldText));
            float goldW = Mathf.Max(74f, goldSize.x + 14f);
            Rect goldRect = new Rect(10f, marginY, goldW, hudH);

            // 반투명 다크 네이비 배경 (투명도 0.65)
            GUI.color = new Color(0.04f, 0.08f, 0.16f, 0.65f);
            if (_panelTex != null)
                GUI.DrawTexture(goldRect, _panelTex);
            else
                GUI.Box(goldRect, "");

            // 골드 텍스트 렌더링
            GUI.color = Color.white;
            GUI.Label(goldRect, goldText, goldStyle);

            // -------------------------------------------------------------
            // 3. [우측 상단] 하트 (생명력) 표시 배지 (마진 제거, 슬림 반투명 다크 핑크 필)
            // -------------------------------------------------------------
            GUIStyle heartStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 12
            };
            heartStyle.normal.textColor = new Color(1f, 0.35f, 0.45f);

            string heartsDisplay = "";
            for (int i = 0; i < maxHp; i++)
            {
                heartsDisplay += (i < hp) ? "♥ " : "♡ ";
            }
            if (shield > 0)
            {
                heartsDisplay += $"🛡{shield}";
            }
            heartsDisplay = heartsDisplay.Trim();
            Vector2 hpSize = heartStyle.CalcSize(new GUIContent(heartsDisplay));
            float hpW = Mathf.Max(66f, hpSize.x + 12f);
            float hpX = Screen.width - hpW - 10f;
            Rect hpRect = new Rect(hpX, marginY, hpW, hudH);

            // 반투명 다크 와인 배경 (투명도 0.65)
            GUI.color = new Color(0.18f, 0.05f, 0.1f, 0.65f);
            if (_panelTex != null)
                GUI.DrawTexture(hpRect, _panelTex);
            else
                GUI.Box(hpRect, "");

            GUI.color = Color.white;
            GUI.Label(hpRect, heartsDisplay, heartStyle);

            // -------------------------------------------------------------
            // 2. [상단 중앙] 시간 진행도 게이지 바 (반응형 충돌 방지 & 슬림 디자인)
            // -------------------------------------------------------------
            float leftSafeEdge = goldRect.xMax + 10f;
            float rightSafeEdge = hpRect.xMin - 10f;
            float availableMiddleW = rightSafeEdge - leftSafeEdge;

            // 전체 화면 폭의 40%를 기준으로 하되, 남은 공간을 넘지 않도록 자동 조절
            float targetBarW = Mathf.Clamp(Screen.width * 0.42f, 150f, 340f);
            float barW = Mathf.Min(targetBarW, Mathf.Max(80f, availableMiddleW - 8f));
            float barX = (Screen.width - barW) / 2f;

            // 작은 창에서도 좌우 배지와 절대 겹치지 않도록 안전 영역 내 클램핑
            if (barX < leftSafeEdge) barX = leftSafeEdge;
            if (barX + barW > rightSafeEdge) barW = Mathf.Max(60f, rightSafeEdge - barX);

            Rect trackRect = new Rect(barX, marginY, barW, hudH);

            // 트랙 배경 (세련된 반투명 다크 그레이)
            GUI.color = new Color(0.08f, 0.1f, 0.14f, 0.85f);
            if (_panelTex != null)
                GUI.DrawTexture(trackRect, _panelTex);
            else
                GUI.Box(trackRect, "");

            // 진행도 게이지 채움 (왼쪽 -> 오른쪽)
            float progress = Mathf.Clamp01(time / clearTime);
            if (progress > 0.005f)
            {
                float pad = 2.5f;
                float fillW = (barW - pad * 2f) * progress;
                Rect fillRect = new Rect(barX + pad, marginY + pad, fillW, hudH - pad * 2f);

                // 빨간색 게이지 바
                GUI.color = new Color(0.95f, 0.24f, 0.28f, 0.95f);
                if (_redBtnTex != null)
                    GUI.DrawTexture(fillRect, _redBtnTex);
                else
                    GUI.Box(fillRect, "");
            }

            // 게이지 바 텍스트 (그림자 효과로 시인성 확보)
            GUIStyle barTextStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 10
            };
            string progressText = $"STAGE {stage} : {time:F1}s / {clearTime:F0}s ({progress * 100:F0}%)";

            // 텍스트 드롭 섀도우
            barTextStyle.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(trackRect.x + 1f, trackRect.y + 1f, trackRect.width, trackRect.height), progressText, barTextStyle);

            // 본문 텍스트
            barTextStyle.normal.textColor = Color.white;
            GUI.Label(trackRect, progressText, barTextStyle);
        }
        #endregion

        #region 1. 메인 타이틀 화면 (Red Window)
        private void RenderTitleWindow()
        {
            float w = 320f;
            float h = 260f;
            float x = (Screen.width - w) / 2;
            float y = (Screen.height - h) / 2;
            Rect rect = new Rect(x, y, w, h);

            DrawKenneyWindow(rect, "GAME TITLE", new Color(0.88f, 0.22f, 0.25f));

            GUILayout.BeginArea(new Rect(x + 20, y + 48, w - 40, h - 55));

            GUIStyle mainTitle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 14
            };
            mainTitle.normal.textColor = new Color(0.15f, 0.15f, 0.15f);
            GUILayout.Label("FALLING DODGER", mainTitle);

            GUIStyle subTitle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10
            };
            subTitle.normal.textColor = Color.gray;
            GUILayout.Label("Evolution & Upgrade", subTitle);
            GUILayout.Space(14);

            if (GUILayout.Button("Start game", _redBtnStyle, GUILayout.Height(42)))
            {
                _gameManager.OpenStageSelect();
            }
            GUILayout.Space(6);

            if (GUILayout.Button("Stage Select", _greyBtnStyle, GUILayout.Height(34)))
            {
                _gameManager.OpenStageSelect();
            }
            GUILayout.Space(8);

            GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10
            };
            hintStyle.normal.textColor = new Color(0.3f, 0.3f, 0.3f);
            GUILayout.Label("A / D 이동  |  ESC 일시정지", hintStyle);

            GUILayout.EndArea();
        }
        #endregion

        #region 2. 스테이지 선택 화면 (Blue Window)
        private void RenderStageSelectWindow()
        {
            float w = 360f;
            float h = 320f;
            float x = (Screen.width - w) / 2;
            float y = (Screen.height - h) / 2;
            Rect rect = new Rect(x, y, w, h);

            DrawKenneyWindow(rect, "SELECT STAGE", new Color(0.18f, 0.55f, 0.88f));

            GUILayout.BeginArea(new Rect(x + 18, y + 46, w - 36, h - 55));

            GUIStyle goldStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                fontStyle = FontStyle.Bold,
                fontSize = 11
            };
            goldStyle.normal.textColor = new Color(0.85f, 0.65f, 0.1f);
            GUILayout.Label($"GOLD: {_gameManager.CurrentGold} G", goldStyle);
            GUILayout.Space(6);

            string s1Stars = GetStarString(1);
            if (GUILayout.Button($"Stage 1 : Normal  {s1Stars}", _blueBtnStyle, GUILayout.Height(36)))
            {
                _gameManager.StartStage(1);
            }
            GUILayout.Space(4);

            string s2Stars = GetStarString(2);
            if (GUILayout.Button($"Stage 2 : Diagonal  {s2Stars}", _blueBtnStyle, GUILayout.Height(36)))
            {
                _gameManager.StartStage(2);
            }
            GUILayout.Space(4);

            string s3Stars = GetStarString(3);
            if (GUILayout.Button($"Stage 3 : Reverse  {s3Stars}", _blueBtnStyle, GUILayout.Height(36)))
            {
                _gameManager.StartStage(3);
            }
            GUILayout.Space(4);

            string s4Stars = GetStarString(4);
            if (GUILayout.Button($"Stage 4 : Chaos  {s4Stars}", _redBtnStyle, GUILayout.Height(36)))
            {
                _gameManager.StartStage(4);
            }
            GUILayout.Space(8);

            if (GUILayout.Button("Cancel", _greyBtnStyle, GUILayout.Height(30)))
            {
                _gameManager.GoToTitle();
            }

            GUILayout.EndArea();
        }

        private string GetStarString(int stage)
        {
            int stars = _gameManager.GetBestStars(stage);
            switch (stars)
            {
                case 3: return "[★★★]";
                case 2: return "[★★☆]";
                case 1: return "[★☆☆]";
                default: return "[☆☆☆]";
            }
        }
        #endregion

        #region 3. 일시정지 화면 (Green Options Window)
        private void RenderPauseWindow()
        {
            float w = 280f;
            float h = 230f;
            float x = (Screen.width - w) / 2;
            float y = (Screen.height - h) / 2;
            Rect rect = new Rect(x, y, w, h);

            DrawKenneyWindow(rect, "PAUSED", new Color(0.25f, 0.72f, 0.42f));

            GUILayout.BeginArea(new Rect(x + 20, y + 50, w - 40, h - 60));

            if (GUILayout.Button("Resume", _greenBtnStyle, GUILayout.Height(38)))
            {
                _gameManager.ResumeGame();
            }
            GUILayout.Space(6);

            if (GUILayout.Button("Stage Select", _blueBtnStyle, GUILayout.Height(34)))
            {
                _gameManager.OpenStageSelect();
            }
            GUILayout.Space(6);

            if (GUILayout.Button("Quit to Title", _greyBtnStyle, GUILayout.Height(32)))
            {
                _gameManager.GoToTitle();
            }

            GUILayout.EndArea();
        }
        #endregion

        #region 4. 스테이지 클리어 팝업 (Level Reward 별 3개 연출)
        private void RenderStageClearWindow()
        {
            float w = 290f;
            float h = 220f;
            float x = (Screen.width - w) / 2;
            float y = (Screen.height - h) / 2;
            Rect rect = new Rect(x, y, w, h);

            // 상단 별 3개 아이콘 (창 위로 돌출 배치)
            float starY = y - 26;
            int earnedStars = _gameManager.LastEarnedStars;

            DrawStarIcon(new Rect(x + (w / 2) - 44, starY + 6, 28, 28), earnedStars >= 1);
            DrawStarIcon(new Rect(x + (w / 2) - 17, starY, 34, 34), earnedStars >= 2);
            DrawStarIcon(new Rect(x + (w / 2) + 16, starY + 6, 28, 28), earnedStars >= 3);

            DrawKenneyWindow(rect, $"STAGE {_gameManager.CurrentStage} CLEAR!", new Color(0.18f, 0.55f, 0.88f));

            GUILayout.BeginArea(new Rect(x + 18, y + 46, w - 36, h - 55));

            GUIStyle rewardBox = new GUIStyle(GUI.skin.box);
            rewardBox.normal.textColor = new Color(0.1f, 0.1f, 0.1f);
            rewardBox.fontStyle = FontStyle.Bold;
            rewardBox.alignment = TextAnchor.MiddleCenter;

            string rewardMsg = $"Your reward\n+{_gameManager.LastAwardedGold} PTS / GOLD";
            if (_gameManager.IsNewStarRecord)
            {
                rewardMsg = $"★ NEW RECORD! ★\n+{_gameManager.LastAwardedGold} BONUS GOLD!";
            }
            else if (_gameManager.LastAwardedGold == 0)
            {
                rewardMsg = $"Clear Complete!\n(Previous Record: {GetStarString(_gameManager.CurrentStage)})";
            }

            GUILayout.Box(rewardMsg, rewardBox, GUILayout.Height(46));
            GUILayout.Space(8);

            if (_gameManager.CurrentStage < 4)
            {
                if (GUILayout.Button("Next Stage (▶)", _greenBtnStyle, GUILayout.Height(34)))
                {
                    _gameManager.NextStage();
                }
            }
            else
            {
                GUIStyle allClearStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = 11
                };
                allClearStyle.normal.textColor = new Color(0.85f, 0.65f, 0.1f);
                GUILayout.Label("ALL STAGES CONQUERED!", allClearStyle);
            }
            GUILayout.Space(4);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Retry (R)", _greyBtnStyle, GUILayout.Height(28)))
            {
                _gameManager.RestartCurrentStage();
            }
            if (GUILayout.Button("Stage Select", _blueBtnStyle, GUILayout.Height(28)))
            {
                _gameManager.OpenStageSelect();
            }
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        private void DrawStarIcon(Rect starRect, bool isFilled)
        {
            GUI.color = Color.white;
            Texture2D tex = isFilled ? _starFilledTex : _starEmptyTex;
            if (tex != null)
            {
                GUI.DrawTexture(starRect, tex, ScaleMode.ScaleToFit);
            }
            else
            {
                GUIStyle st = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 20
                };
                st.normal.textColor = isFilled ? Color.yellow : Color.gray;
                GUI.Label(starRect, "★", st);
            }
        }
        #endregion

        #region 5. 게임 오버 팝업 (Red Window)
        private void RenderGameOverWindow()
        {
            float w = 260f;
            float h = 180f;
            float x = (Screen.width - w) / 2;
            float y = (Screen.height - h) / 2;
            Rect rect = new Rect(x, y, w, h);

            DrawKenneyWindow(rect, "GAME OVER", new Color(0.88f, 0.22f, 0.25f));

            GUILayout.BeginArea(new Rect(x + 18, y + 46, w - 36, h - 55));

            GUIStyle infoStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                fontStyle = FontStyle.Bold
            };
            infoStyle.normal.textColor = new Color(0.2f, 0.2f, 0.2f);
            GUILayout.Label($"Survival: {_gameManager.SurvivalTime:F1}s", infoStyle);
            GUILayout.Label($"Total Gold: {_gameManager.CurrentGold} G", infoStyle);
            GUILayout.Space(10);

            if (GUILayout.Button("Retry (R)", _redBtnStyle, GUILayout.Height(34)))
            {
                _gameManager.RestartCurrentStage();
            }
            GUILayout.Space(4);

            if (GUILayout.Button("Stage Select", _greyBtnStyle, GUILayout.Height(28)))
            {
                _gameManager.OpenStageSelect();
            }

            GUILayout.EndArea();
        }
        #endregion
    }
}
