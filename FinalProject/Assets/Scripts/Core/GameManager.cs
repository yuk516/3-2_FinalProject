using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using FallingDodger.Player;
using FallingDodger.Patterns;

namespace FallingDodger.Core
{
    public enum GameState
    {
        Title,          // 메인 타이틀 화면
        StageSelect,    // 스테이지(1~4단계) 선택 화면
        Playing,        // 실제 인게임 플레이
        Paused,         // ESC 일시정지
        GameOver,       // 탈락 화면
        StageClear      // 스테이지 클리어 화면
    }

    /// <summary>
    /// 게임 전체 상태 루프, ESC 일시정지, 별 1~3개 판정 및 최초/경신 보상 관리
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("스테이지 및 재화 설정")]
        [SerializeField] private int _currentStage = 1;
        [SerializeField] private float _stageClearTime = 30f; // 스테이지당 목표 생존 시간(초)
        [SerializeField] private int _goldPerSecond = 1;
        [SerializeField] private int _goldPerNewStar = 100;    // 새로 획득한 별 1개당 지급 보너스 골드

        private GameState _currentState = GameState.Title;
        private float _survivalTime = 0f;
        private int _currentGold = 0;
        private float _goldTimer = 0f;

        // 클리어 결과 캐시
        private int _lastEarnedStars = 0;
        private int _lastAwardedGold = 0;
        private bool _isNewStarRecord = false;

        private PlayerStats _playerStats;
        private PlayerController _playerController;
        private StagePatternSpawner _spawner;

        // 이벤트
        public event Action<GameState> OnGameStateChanged;
        public event Action<float> OnSurvivalTimeChanged;
        public event Action<int> OnGoldChanged;
        public event Action<int> OnStageChanged;

        public GameState CurrentState => _currentState;
        public float SurvivalTime => _survivalTime;
        public int CurrentGold => _currentGold;
        public int CurrentStage => _currentStage;
        public float StageClearTime => _stageClearTime;
        public int LastEarnedStars => _lastEarnedStars;
        public int LastAwardedGold => _lastAwardedGold;
        public bool IsNewStarRecord => _isNewStarRecord;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            // 저장된 골드 로드
            _currentGold = PlayerPrefs.GetInt("Player_Gold", 0);
        }

        private void Start()
        {
            InitializeReferences();
            GoToTitle();
        }

        private void InitializeReferences()
        {
            if (_playerStats == null)
            {
                _playerStats = FindAnyObjectByType<PlayerStats>();
                if (_playerStats != null)
                {
                    _playerStats.OnPlayerDied += HandlePlayerDied;
                }
            }

            if (_playerController == null)
            {
                _playerController = FindAnyObjectByType<PlayerController>();
            }

            if (_spawner == null)
            {
                _spawner = FindAnyObjectByType<StagePatternSpawner>();
            }
        }

        private void Update()
        {
            CheckPauseInput();

            if (_currentState != GameState.Playing) return;

            // 생존 시간 누적
            _survivalTime += Time.deltaTime;
            OnSurvivalTimeChanged?.Invoke(_survivalTime);

            // 시간 경과에 따른 골드 누적
            _goldTimer += Time.deltaTime;
            if (_goldTimer >= 1f)
            {
                AddGold(_goldPerSecond);
                _goldTimer = 0f;
            }

            // 스테이지 목표 시간 달성 검사
            if (_survivalTime >= _stageClearTime)
            {
                ClearStage();
            }
        }

        /// <summary>
        /// ESC 키로 일시정지 / 재개 토글
        /// </summary>
        private void CheckPauseInput()
        {
            bool escPressed = false;

#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                escPressed = true;
            }
#endif
            if (!escPressed)
            {
                try { if (Input.GetKeyDown(KeyCode.Escape)) escPressed = true; } catch { }
            }

            if (escPressed)
            {
                if (_currentState == GameState.Playing)
                {
                    PauseGame();
                }
                else if (_currentState == GameState.Paused)
                {
                    ResumeGame();
                }
            }
        }

        public void PauseGame()
        {
            _currentState = GameState.Paused;
            Time.timeScale = 0f;
            OnGameStateChanged?.Invoke(_currentState);
            Debug.Log("[GameManager] 게임 일시정지 (Paused)");
        }

        public void ResumeGame()
        {
            _currentState = GameState.Playing;
            Time.timeScale = 1f;
            OnGameStateChanged?.Invoke(_currentState);
            Debug.Log("[GameManager] 게임 재개 (Resumed)");
        }

        public void GoToTitle()
        {
            Time.timeScale = 1f;
            _currentState = GameState.Title;
            if (_spawner != null)
            {
                _spawner.StopSpawning();
                _spawner.ClearAllObstacles();
            }

            ResetPlayer(isActive: false);
            OnGameStateChanged?.Invoke(_currentState);
        }

        public void OpenStageSelect()
        {
            Time.timeScale = 1f;
            _currentState = GameState.StageSelect;
            if (_spawner != null)
            {
                _spawner.StopSpawning();
                _spawner.ClearAllObstacles();
            }

            ResetPlayer(isActive: false);
            OnGameStateChanged?.Invoke(_currentState);
        }

        public void StartStage(int stageNumber)
        {
            Time.timeScale = 1f;
            _currentStage = Mathf.Clamp(stageNumber, 1, 4);
            _survivalTime = 0f;
            _goldTimer = 0f;
            _currentState = GameState.Playing;

            ResetPlayer(isActive: true);

            if (_spawner != null)
            {
                _spawner.ClearAllObstacles();
                _spawner.CurrentStage = _currentStage;
                _spawner.StartSpawning();
            }

            OnGameStateChanged?.Invoke(_currentState);
            OnStageChanged?.Invoke(_currentStage);
            Debug.Log($"[GameManager] 스테이지 {_currentStage} 시작!");
        }

        public void AddGold(int amount)
        {
            float mult = _playerStats != null ? _playerStats.GoldMultiplier : 1.0f;
            int finalAmount = Mathf.RoundToInt(amount * mult);
            _currentGold += finalAmount;

            PlayerPrefs.SetInt("Player_Gold", _currentGold);
            PlayerPrefs.Save();

            OnGoldChanged?.Invoke(_currentGold);
        }

        /// <summary>
        /// [기획서 반영] 남은 체력에 따른 별(1~3개) 판정 및 최고 기록 경신 시에만 비례 추가 골드 지급
        /// </summary>
        private void ClearStage()
        {
            Time.timeScale = 1f;
            _currentState = GameState.StageClear;
            if (_spawner != null)
            {
                _spawner.StopSpawning();
                _spawner.ClearAllObstacles();
            }

            // 1. 남은 체력에 따라 1~3개 별 등급 산출 (체력 1 = 1성, 체력 2 = 2성, 체력 3(풀피) = 3성)
            int hp = _playerStats != null ? _playerStats.CurrentHealth : 1;
            _lastEarnedStars = Mathf.Clamp(hp, 1, 3);

            // 2. 이전에 해당 스테이지에서 획득했던 최고 별 기록 확인
            string key = $"Stage_{_currentStage}_Stars";
            int prevBestStars = PlayerPrefs.GetInt(key, 0);

            _lastAwardedGold = 0;
            _isNewStarRecord = false;

            if (_lastEarnedStars > prevBestStars)
            {
                // 새롭게 달성한 별 개수만큼 비례 보너스 지급 (예: 1성->3성 달성 시 2개분 지급)
                int newStarsCount = _lastEarnedStars - prevBestStars;
                _lastAwardedGold = newStarsCount * _goldPerNewStar;
                _isNewStarRecord = true;

                PlayerPrefs.SetInt(key, _lastEarnedStars);
                PlayerPrefs.Save();

                AddGold(_lastAwardedGold);
                Debug.Log($"[GameManager] ★ 최고 기록 경신! 별 {_lastEarnedStars}개 달성! 신규 별 {newStarsCount}개 보너스 +{_lastAwardedGold}G");
            }
            else
            {
                Debug.Log($"[GameManager] 스테이지 클리어! 별 {_lastEarnedStars}개 (기존 최고 기록: {prevBestStars}개 - 중복 보너스 없음)");
            }

            OnGameStateChanged?.Invoke(_currentState);
        }

        private void HandlePlayerDied()
        {
            Time.timeScale = 1f;
            _currentState = GameState.GameOver;
            if (_spawner != null) _spawner.StopSpawning();

            OnGameStateChanged?.Invoke(_currentState);
            Debug.Log("[GameManager] 게임 오버!");
        }

        public void NextStage()
        {
            if (_currentStage < 4)
            {
                StartStage(_currentStage + 1);
            }
            else
            {
                OpenStageSelect();
            }
        }

        public void RestartCurrentStage()
        {
            StartStage(_currentStage);
        }

        public int GetBestStars(int stage)
        {
            return PlayerPrefs.GetInt($"Stage_{stage}_Stars", 0);
        }

        private void ResetPlayer(bool isActive)
        {
            if (_playerStats == null) _playerStats = FindAnyObjectByType<PlayerStats>();
            if (_playerController == null) _playerController = FindAnyObjectByType<PlayerController>();

            if (_playerStats != null)
            {
                _playerStats.ResetStats();
                _playerStats.gameObject.SetActive(isActive);
                _playerStats.transform.position = new Vector3(0f, -3.5f, 0f);
                _playerStats.transform.rotation = Quaternion.identity;
            }
        }
    }
}
