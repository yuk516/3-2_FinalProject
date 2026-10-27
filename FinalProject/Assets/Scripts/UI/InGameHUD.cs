using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using FallingDodger.Core;
using FallingDodger.Player;

namespace FallingDodger.UI
{
    /// <summary>
    /// 인게임 정보(체력, 생존 시간, 획득 골드, 스테이지) 표시 및 게임 오버/클리어 UI 제어
    /// (New Input System과 Legacy Input을 모두 지원하여 R키 재시작을 보장합니다)
    /// </summary>
    public class InGameHUD : MonoBehaviour
    {
        private PlayerStats _playerStats;
        private GameManager _gameManager;

        private void Start()
        {
            _playerStats = FindAnyObjectByType<PlayerStats>();
            _gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        }

        private void Update()
        {
            bool isRestartPressed = false;

            // 1. New Input System 키보드 체크
            #if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                isRestartPressed = true;
            }
            #endif

            // 2. Legacy Input Fallback
            if (!isRestartPressed)
            {
                try
                {
                    if (Input.GetKeyDown(KeyCode.R))
                    {
                        isRestartPressed = true;
                    }
                }
                catch
                {
                    // Legacy input 예외 무시
                }
            }

            // R키로 간편 재시작 실행
            if (isRestartPressed && _gameManager != null)
            {
                _gameManager.RestartGame();
            }
        }

        private void OnGUI()
        {
            int hp = _playerStats != null ? _playerStats.CurrentHealth : 0;
            int maxHp = _playerStats != null ? _playerStats.MaxHealth : 0;
            float time = _gameManager != null ? _gameManager.SurvivalTime : 0f;
            float clearTime = _gameManager != null ? _gameManager.StageClearTime : 30f;
            int gold = _gameManager != null ? _gameManager.CurrentGold : 0;
            int stage = _gameManager != null ? _gameManager.CurrentStage : 1;

            // 우측 상단 앵커 고정 및 컴팩트 크기 설정
            float panelWidth = 190f;
            float panelHeight = 88f;
            float margin = 15f;
            float posX = Screen.width - panelWidth - margin;
            float posY = margin;

            // 상단 컴팩트 정보 패널 출력
            GUILayout.BeginArea(new Rect(posX, posY, panelWidth, panelHeight), GUI.skin.window);
            GUILayout.Label($"★ STAGE {stage}   ⏱ {time:F1}s / {clearTime:F0}s", GUILayout.Height(18));
            GUILayout.Label($"♥ HP: {hp} / {maxHp}", GUILayout.Height(18));
            GUILayout.Label($"💰 GOLD: {gold} G", GUILayout.Height(18));
            GUILayout.EndArea();

            // 게임 오버 상태일 때 팝업
            if (_gameManager != null && _gameManager.CurrentState == GameState.GameOver)
            {
                RenderGameOverPopup(gold, time);
            }
            // 스테이지 클리어 상태일 때 팝업
            else if (_gameManager != null && _gameManager.CurrentState == GameState.StageClear)
            {
                RenderStageClearPopup(stage, gold);
            }
        }

        private void RenderGameOverPopup(int gold, float survivalTime)
        {
            // 여백 없는 컴팩트 팝업 (200 x 95)
            float w = 200f;
            float h = 95f;
            float x = (Screen.width - w) / 2;
            float y = (Screen.height - h) / 2;

            GUI.Box(new Rect(x, y, w, h), "GAME OVER");
            GUILayout.BeginArea(new Rect(x + 10, y + 23, w - 20, h - 28));

            GUILayout.Label($"생존: {survivalTime:F1}s  |  골드: +{gold}G", GUILayout.Height(18));
            GUILayout.Space(4);

            if (GUILayout.Button("재도전 (R)", GUILayout.Height(26)))
            {
                _gameManager.RestartGame();
            }

            GUILayout.EndArea();
        }

        private void RenderStageClearPopup(int stage, int gold)
        {
            // 여백 없는 컴팩트 팝업 (220 x 100)
            float w = 220f;
            float h = 100f;
            float x = (Screen.width - w) / 2;
            float y = (Screen.height - h) / 2;

            GUI.Box(new Rect(x, y, w, h), $"STAGE {stage} CLEAR!");
            GUILayout.BeginArea(new Rect(x + 10, y + 23, w - 20, h - 28));

            GUILayout.Label($"스테이지 돌파! (보유: {gold}G)", GUILayout.Height(18));
            GUILayout.Space(4);

            if (stage < 4)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("다음 (▶)", GUILayout.Height(26)))
                {
                    _gameManager.NextStage();
                }
                if (GUILayout.Button("재도전 (R)", GUILayout.Height(26)))
                {
                    _gameManager.RestartGame();
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label("★ 전 스테이지 클리어! ★", GUILayout.Height(18));
                if (GUILayout.Button("처음부터 (R)", GUILayout.Height(26)))
                {
                    _gameManager.RestartGame();
                }
            }

            GUILayout.EndArea();
        }
    }
}
