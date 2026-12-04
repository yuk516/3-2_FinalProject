using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using FallingDodger.Player;
using FallingDodger.Patterns;
using FallingDodger.Utils;
using FallingDodger.Boss;
using FallingDodger.UI;

namespace FallingDodger.Core
{
    public enum GameState
    {
        Title,          // 메인 타이틀 화면
        StageSelect,    // 스테이지(1~4단계) 선택 화면
        Briefing,       // [신규] 작전 브리핑 화면 (출격 전 레벨 기믹 및 보스 정보 안내)
        Shop,           // 인크레멘탈 상점 화면
        ShipSelect,     // 비행기(캐릭터) 외형 선택 화면
        Options,        // 옵션/설정 화면
        Playing,        // 인게임 플레이
        Paused,         // ESC 일시정지
        GameOver,       // 탈락 화면
        StageClear      // 스테이지 클리어 화면
    }

    /// <summary>
    /// 게임 전체 상태 제어, 1280x720 해상도 강제, ESC 일시정지, 골드/별점 정산, 상점 및 비행기 선택 연동 매니저
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const float DESIGN_WIDTH = 1280f;
        public const float DESIGN_HEIGHT = 720f;

        [Header("스테이지 및 재화 설정")]
        [SerializeField] private int _currentStage = 1;
        [SerializeField] private float _stageClearTime = 30f; // 스테이지 목표 생존 시간(초)
        [SerializeField] private int _goldPerSecond = 1;
        [SerializeField] private int _goldPerNewStar = 100;    // 신규 획득 별 1개당 보너스 골드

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

        // 보스전 상태 관리
        private bool _isBossPhase = false;
        private BossBase _currentBoss;
        private Coroutine _gameOverDelayCoroutine;

        // 이벤트
        public event Action<GameState> OnGameStateChanged;
        public event Action<float> OnSurvivalTimeChanged;
        public event Action<int> OnGoldChanged;
        public event Action<int> OnBonusGoldEarned;
        public event Action<int> OnStageChanged;

        public GameState CurrentState => _currentState;
        public float SurvivalTime => _survivalTime;
        public int CurrentGold => _currentGold;
        public int CurrentStage => _currentStage;
        public float StageClearTime => _stageClearTime;
        public int LastEarnedStars => _lastEarnedStars;
        public int LastAwardedGold => _lastAwardedGold;
        public bool IsNewStarRecord => _isNewStarRecord;
        public bool IsBossPhase => _isBossPhase;
        public BossBase CurrentBoss => _currentBoss;
        public bool IsDeveloperMode => SaveDataManager.IsDeveloperMode;

        public void SetDeveloperMode(bool isDeveloperMode)
        {
            SaveDataManager.IsDeveloperMode = isDeveloperMode;
            if (isDeveloperMode)
            {
                _currentGold = Mathf.Min(_currentGold + 50000, 999999);
                SaveDataManager.Data.gold = _currentGold;
                SaveDataManager.Save();
                OnGoldChanged?.Invoke(_currentGold);
            }
            else
            {
                if (!IsStageUnlocked(_currentStage))
                {
                    _currentStage = 1;
                }
                if (UpgradeManager.Instance != null)
                {
                    UpgradeManager.Instance.EnsureEquippedShipUnlocked(this);
                }
            }
            Debug.Log($"[GameManager] 게임 모드 전환: {(isDeveloperMode ? "개발자 모드 (DEV MODE)" : "플레이 모드 (PLAY MODE)")}");
        }

        public bool IsStageUnlocked(int stageNumber)
        {
            int clamped = Mathf.Clamp(stageNumber, 1, 4);
            if (clamped <= 1) return true;
            if (IsDeveloperMode) return true;
            return GetBestStars(clamped - 1) >= 1;
        }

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

            // [기획서 반영] 1280 x 720 고정 해상도 강제
            Screen.SetResolution((int)DESIGN_WIDTH, (int)DESIGN_HEIGHT, FullScreenMode.Windowed);

            // 오디오 매니저 자동 생성 보장
            if (FallingDodger.Audio.AudioManager.Instance == null)
            {
                GameObject audioObj = new GameObject("AudioManager");
                audioObj.AddComponent<FallingDodger.Audio.AudioManager>();
            }

            // DTO JSON 저장 데이터에서 골드 로드
            _currentGold = SaveDataManager.Data.gold;
        }

        private void OnDestroy()
        {
            if (_playerStats != null)
            {
                _playerStats.OnPlayerDied -= HandlePlayerDied;
            }
            if (_currentBoss != null)
            {
                _currentBoss.OnBossDefeated -= HandleBossDefeated;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            InitializeReferences();
            GoToTitle();

            // 통합 BGM 자동 재생 (Mesmerizing Galaxy Loop)
            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.PlayMainBGM();
            }
        }

        private void InitializeReferences()
        {
            if (_playerStats == null)
            {
                _playerStats = FindAnyObjectByType<PlayerStats>();
                if (_playerStats != null)
                {
                    _playerStats.OnPlayerDied -= HandlePlayerDied;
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

            // UpgradeManager가 씬에 없으면 자동 생성
            if (UpgradeManager.Instance == null)
            {
                GameObject umObj = new GameObject("UpgradeManager");
                umObj.AddComponent<UpgradeManager>();
            }

            // CameraShake가 없으면 메인 카메라에 자동 부착
            if (CameraShake.Instance == null)
            {
                Camera cam = Camera.main;
                if (cam != null && cam.GetComponent<CameraShake>() == null)
                {
                    cam.gameObject.AddComponent<CameraShake>();
                }
            }
        }

        private void Update()
        {
            CheckPauseInput();

            if (_currentState != GameState.Playing) return;

            // 생존 시간 누적
            _survivalTime += Time.deltaTime;
            OnSurvivalTimeChanged?.Invoke(_survivalTime);

            // 시간 경과 골드 획득
            _goldTimer += Time.deltaTime;
            if (_goldTimer >= 1f)
            {
                AddGold(_goldPerSecond);
                _goldTimer = 0f;
            }

            // 스테이지 목표 시간(30초) 생존 달성 시 보스전 페이즈 진입
            if (_survivalTime >= _stageClearTime && !_isBossPhase)
            {
                StartBossPhase();
            }
        }

        /// <summary>
        /// ESC 키로 일시정지 / 뒤로가기 제어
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
                else if (_currentState == GameState.StageSelect || _currentState == GameState.Shop ||
                         _currentState == GameState.ShipSelect || _currentState == GameState.Options ||
                         _currentState == GameState.Briefing)
                {
                    GoToTitle();
                }
            }

            // [개발자 모드 전용 단축키] 개발자 모드에서만 스페이스바/1/Enter로 30초 대기 없이 즉시 보스전 진입
            // 플레이 모드(PLAY MODE)에서는 보스 스킵 단축키가 완전히 비활성화됩니다.
            if (IsDeveloperMode)
            {
                bool bossTestPressed = false;
#if ENABLE_INPUT_SYSTEM
                if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame ||
                                         keyboard.numpad1Key.wasPressedThisFrame ||
                                         keyboard.digit1Key.wasPressedThisFrame ||
                                         keyboard.numpadEnterKey.wasPressedThisFrame))
                {
                    bossTestPressed = true;
                }
#endif
                if (!bossTestPressed)
                {
                    try
                    {
                        if (Input.GetKeyDown(KeyCode.Space) ||
                            Input.GetKeyDown(KeyCode.Keypad1) ||
                            Input.GetKeyDown(KeyCode.Alpha1) ||
                            Input.GetKeyDown(KeyCode.KeypadEnter))
                        {
                            bossTestPressed = true;
                        }
                    }
                    catch { }
                }
                if (bossTestPressed && _currentState == GameState.Playing && !_isBossPhase)
                {
                    _survivalTime = _stageClearTime;
                    StartBossPhase();
                }
            }
        }

        public void PauseGame()
        {
            if (_currentState != GameState.Playing) return;

            _currentState = GameState.Paused;
            Time.timeScale = 0f;
            OnGameStateChanged?.Invoke(_currentState);
        }

        public void ResumeGame()
        {
            if (_currentState != GameState.Paused) return;

            _currentState = GameState.Playing;
            Time.timeScale = 1f;
            OnGameStateChanged?.Invoke(_currentState);
        }

        public void GoToTitle()
        {
            CancelGameOverDelay();
            Time.timeScale = 1f;
            _currentState = GameState.Title;
            StopBossIfActive();
            if (_spawner != null)
            {
                _spawner.StopSpawning();
                _spawner.ClearAllObstacles();
            }

            ResetPlayer(isActive: false);

            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.EnsureEquippedShipUnlocked(this);
                UpgradeManager.Instance.ApplyToPlayer();
                UpgradeManager.Instance.ApplyShipVisual();
            }

            OnGameStateChanged?.Invoke(_currentState);
        }

        public void OpenStageSelect()
        {
            Time.timeScale = 1f;
            _currentState = GameState.StageSelect;
            StopBossIfActive();
            if (_spawner != null)
            {
                _spawner.StopSpawning();
                _spawner.ClearAllObstacles();
            }

            ResetPlayer(isActive: false);
            OnGameStateChanged?.Invoke(_currentState);
        }

        public void OpenBriefing(int stageNumber)
        {
            int clamped = Mathf.Clamp(stageNumber, 1, 4);
            if (!IsStageUnlocked(clamped)) return;

            Time.timeScale = 1f;
            _currentStage = clamped;
            _currentState = GameState.Briefing;
            StopBossIfActive();
            if (_spawner != null)
            {
                _spawner.StopSpawning();
                _spawner.ClearAllObstacles();
            }

            ResetPlayer(isActive: false);
            OnGameStateChanged?.Invoke(_currentState);
            OnStageChanged?.Invoke(_currentStage);
        }

        public void OpenShop()
        {
            Time.timeScale = 1f;
            _currentState = GameState.Shop;
            ResetPlayer(isActive: false);
            OnGameStateChanged?.Invoke(_currentState);
        }

        public void OpenShipSelect()
        {
            Time.timeScale = 1f;
            _currentState = GameState.ShipSelect;
            ResetPlayer(isActive: false);
            OnGameStateChanged?.Invoke(_currentState);
        }

        public void OpenOptions()
        {
            Time.timeScale = 1f;
            _currentState = GameState.Options;
            ResetPlayer(isActive: false);
            OnGameStateChanged?.Invoke(_currentState);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void StartStage(int stageNumber)
        {
            int clamped = Mathf.Clamp(stageNumber, 1, 4);
            if (!IsStageUnlocked(clamped)) return;

            CancelGameOverDelay();
            Time.timeScale = 1f;
            _currentStage = clamped;
            _survivalTime = 0f;
            _goldTimer = 0f;
            _currentState = GameState.Playing;
            StopBossIfActive();

            ResetPlayer(isActive: true);

            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.EnsureEquippedShipUnlocked(this);
                UpgradeManager.Instance.ApplyToPlayer();
                UpgradeManager.Instance.ApplyShipVisual();
            }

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

            SaveDataManager.Data.gold = _currentGold;
            SaveDataManager.Save();

            // 보너스 및 대량 골드 획득 시 맑은 골드 획득음 재생 및 보너스 이벤트 발행
            if (amount > 1)
            {
                if (FallingDodger.Audio.AudioManager.Instance != null)
                {
                    FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.GoldPickup);
                }
                OnBonusGoldEarned?.Invoke(finalAmount);
            }

            OnGoldChanged?.Invoke(_currentGold);
        }

        public bool SpendGold(int amount)
        {
            if (_currentGold < amount) return false;

            _currentGold -= amount;
            SaveDataManager.Data.gold = _currentGold;
            SaveDataManager.Save();

            OnGoldChanged?.Invoke(_currentGold);
            return true;
        }

        #region 보스전 페이즈 관리
        /// <summary>
        /// 30초 생존 완료 시 호출: 일반 스폰 정지, 카메라 줌아웃(5.0 -> 7.2), 보스 기함 출현
        /// </summary>
        public void StartBossPhase()
        {
            _isBossPhase = true;

            // 일반 웨이브 스폰 중지 및 잔여 장애물 소거
            if (_spawner != null)
            {
                _spawner.StopSpawning();
                _spawner.ClearAllObstacles();
            }

            // 오퍼레이터 비상 경보 무전
            InGameHUD hud = FindAnyObjectByType<InGameHUD>();
            if (hud != null)
            {
                hud.TriggerRadio("CRITICAL ALERT // ELENA", "WARNING! 적 기함 진입! 카메라 시야 확장 완료, 패턴을 회피하세요!", 4.5f);
            }

            // 스테이지별 보스 스폰 (보스 인트로 루틴에서 상단 클로즈업 -> 전장 줌아웃 시네마틱 카메라 자동 실행)
            SpawnStageBoss(_currentStage);

            Debug.Log($"[GameManager] 스테이지 {_currentStage} 보스전 돌입!");
        }

        private void SpawnStageBoss(int stage)
        {
            StopBossIfActive();
            _isBossPhase = true;

            GameObject bossObj = new GameObject($"Boss_Stage_{stage}");
            switch (stage)
            {
                case 1:
                    _currentBoss = bossObj.AddComponent<Stage1BossApexScout>();
                    break;
                case 2:
                    _currentBoss = bossObj.AddComponent<Stage2BossNovaDestroyer>();
                    break;
                case 3:
                    _currentBoss = bossObj.AddComponent<Stage3BossCrimsonLeviathan>();
                    break;
                case 4:
                    _currentBoss = bossObj.AddComponent<Stage4BossChaosEmperor>();
                    break;
                default:
                    _currentBoss = bossObj.AddComponent<Stage1BossApexScout>();
                    break;
            }

            if (_currentBoss != null)
            {
                _currentBoss.OnBossDefeated -= HandleBossDefeated;
                _currentBoss.OnBossDefeated += HandleBossDefeated;
            }
        }

        private void HandleBossDefeated()
        {
            int reward = _currentBoss != null ? _currentBoss.RewardGold : 350;
            AddGold(reward);
            _currentBoss = null;
            _isBossPhase = false;

            // 카메라 줌 복원 (7.2 -> 5.0)
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.ResetCameraZoom(1.2f);
            }

            InGameHUD hud = FindAnyObjectByType<InGameHUD>();
            if (hud != null)
            {
                hud.TriggerRadio("HQ // ELENA", $"보스 모함 격침 확인! 대량의 전리품 골드(+{reward}G)를 확보했습니다!", 4.0f);
            }

            // 최종 클리어 처리
            ClearStage();
        }

        public void StopBossIfActive()
        {
            if (_currentBoss != null)
            {
                _currentBoss.OnBossDefeated -= HandleBossDefeated;
                _currentBoss.StopBoss();
                _currentBoss = null;
            }
            _isBossPhase = false;

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.ResetCameraZoom(0.5f);
            }
        }
        #endregion

        /// <summary>
        /// [기획서 반영] 잔여 체력에 따른 별(1~3성) 판정 및 최고 기록 경신 시에만 보너스 골드 지급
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

            // 1. 잔여 체력에 따른 1~3성 별 판정 (체력 1 = 1성, 체력 2 = 2성, 체력 3 이상 = 3성)
            int hp = _playerStats != null ? _playerStats.CurrentHealth : 1;
            _lastEarnedStars = Mathf.Clamp(hp, 1, 3);

            // 2. 이전에 해당 스테이지에서 획득했던 최고 별점 기록 확인 (DTO JSON)
            int prevBestStars = SaveDataManager.GetStageBestStars(_currentStage);

            _lastAwardedGold = 0;
            _isNewStarRecord = false;

            if (_lastEarnedStars > prevBestStars)
            {
                // 새롭게 달성한 별 개수만큼만 보너스 골드 지급 (예: 1성->3성 달성 시 2개분 지급)
                int newStarsCount = _lastEarnedStars - prevBestStars;
                _lastAwardedGold = newStarsCount * _goldPerNewStar;
                _isNewStarRecord = true;

                SaveDataManager.SetStageBestStars(_currentStage, _lastEarnedStars);

                AddGold(_lastAwardedGold);
                Debug.Log($"[GameManager] 별점 최고 기록 경신! 별 {_lastEarnedStars}개 달성! 신규 별 {newStarsCount}개 보너스 +{_lastAwardedGold}G");
            }
            else
            {
                Debug.Log($"[GameManager] 스테이지 클리어! 별 {_lastEarnedStars}개 (기존 최고 별점: {prevBestStars}개 - 중복 보너스 제외)");
            }

            OnGameStateChanged?.Invoke(_currentState);
        }

        private void CancelGameOverDelay()
        {
            if (_gameOverDelayCoroutine != null)
            {
                StopCoroutine(_gameOverDelayCoroutine);
                _gameOverDelayCoroutine = null;
            }
        }

        private void HandlePlayerDied()
        {
            if (_currentState != GameState.Playing) return;

            Time.timeScale = 1f;
            if (_spawner != null) _spawner.StopSpawning();
            CancelGameOverDelay();
            _gameOverDelayCoroutine = StartCoroutine(GameOverDelayRoutine());
        }

        /// <summary>
        /// 플레이어 폭발 연출(0.65초)을 보여준 뒤 게임오버 화면으로 자연스럽게 전환
        /// </summary>
        private IEnumerator GameOverDelayRoutine()
        {
            yield return new WaitForSecondsRealtime(0.65f);
            _gameOverDelayCoroutine = null;

            if (_currentState != GameState.Playing) yield break;

            _currentState = GameState.GameOver;
            StopBossIfActive();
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
            return SaveDataManager.GetStageBestStars(stage);
        }

        /// <summary>
        /// 게임 진행 데이터 전체 초기화 (JSON DTO 파일 + PlayerPrefs 모두 초기화)
        /// </summary>
        public void ResetAllGameData()
        {
            SaveDataManager.ResetAllData();

            _currentGold = 0;
            _lastEarnedStars = 0;
            _lastAwardedGold = 0;
            _isNewStarRecord = false;
            OnGoldChanged?.Invoke(_currentGold);

            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.EnsureEquippedShipUnlocked(this);
                UpgradeManager.Instance.ApplyToPlayer();
                UpgradeManager.Instance.ApplyShipVisual();
            }

            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.LoadVolumeSettings();
            }

            Debug.Log("[GameManager] 게임 저장 데이터(JSON DTO + PlayerPrefs)가 성공적으로 초기화되었습니다!");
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

            if (_playerController != null)
            {
                _playerController.IsInputLocked = false;
                _playerController.ResetBaseline();
                _playerController.SnapToBaseline();
            }
        }
    }
}
