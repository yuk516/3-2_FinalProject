using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using FallingDodger.Player;
using FallingDodger.Patterns;

namespace FallingDodger.Core
{
    public enum GameState
    {
        Ready,
        Playing,
        GameOver,
        StageClear
    }

    /// <summary>
    /// 게임 전체 상태 루프, 생존 시간, 재화(골드) 및 스테이지 흐름을 총괄하는 중앙 매니저
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("스테이지 및 재화 설정")]
        [SerializeField] private int _currentStage = 1;
        [SerializeField] private float _stageClearTime = 30f; // 스테이지당 목표 생존 시간(초)
        [SerializeField] private int _goldPerSecond = 1;
        [SerializeField] private int _stageClearGoldBonus = 50;

        private GameState _currentState = GameState.Ready;
        private float _survivalTime = 0f;
        private int _currentGold = 0;
        private float _goldTimer = 0f;

        private PlayerStats _playerStats;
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
        }

        private void Start()
        {
            InitializeReferences();
            StartGame();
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

            if (_spawner == null)
            {
                _spawner = FindAnyObjectByType<StagePatternSpawner>();
            }
        }

        private void Update()
        {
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

        public void StartGame()
        {
            _survivalTime = 0f;
            _goldTimer = 0f;
            _currentState = GameState.Playing;

            if (_spawner != null)
            {
                _spawner.CurrentStage = _currentStage;
                _spawner.StartSpawning();
            }

            OnGameStateChanged?.Invoke(_currentState);
            OnStageChanged?.Invoke(_currentStage);
            Debug.Log($"[GameManager] 스테이지 {_currentStage} 시작!");
        }

        public void AddGold(int amount)
        {
            _currentGold += amount;
            OnGoldChanged?.Invoke(_currentGold);
        }

        private void ClearStage()
        {
            _currentState = GameState.StageClear;
            if (_spawner != null) _spawner.StopSpawning();

            AddGold(_stageClearGoldBonus);
            OnGameStateChanged?.Invoke(_currentState);
            Debug.Log($"[GameManager] 스테이지 {_currentStage} 클리어! 보너스 골드 {_stageClearGoldBonus} 획득.");
        }

        private void HandlePlayerDied()
        {
            _currentState = GameState.GameOver;
            if (_spawner != null) _spawner.StopSpawning();

            OnGameStateChanged?.Invoke(_currentState);
            Debug.Log("[GameManager] 게임 오버!");
        }

        /// <summary>
        /// 다음 스테이지로 진행
        /// </summary>
        public void NextStage()
        {
            if (_currentStage < 4)
            {
                _currentStage++;
            }
            StartGame();
        }

        /// <summary>
        /// 현재 씬 재시작
        /// </summary>
        public void RestartGame()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
