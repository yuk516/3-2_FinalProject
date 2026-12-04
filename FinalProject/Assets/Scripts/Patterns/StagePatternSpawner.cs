using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Obstacles;
using FallingDodger.Hazards;
using FallingDodger.Utils;

namespace FallingDodger.Patterns
{
    /// <summary>
    /// 3주차 & 레벨 기믹: 탄막 수 2배 증강 + 누적형 4단계 진화 패턴 및 스테이지별 특이 기믹(잔해, 블랙홀, 레이저격벽) 스포너
    /// 1단계: 고밀도 수직 낙하
    /// 2단계: 사선 낙하 + 실시간 크기 팽창 + [중앙 회전 전함 잔해]
    /// 3단계: 3초 전 경고 표시 + 하단 역류 + [소형 중력 왜곡 블랙홀]
    /// 4단계: 거대 탄막 + 추가 팽창 + 카오스 폭격 + [전자기 레이저 격벽]
    /// </summary>
    public class StagePatternSpawner : MonoBehaviour
    {
        [Header("스폰 설정")]
        [Tooltip("현재 진행 중인 스테이지 번호 (1~4)")]
        [SerializeField] private int _currentStage = 1;

        [Tooltip("1단계 기본 스폰 주기 (2배 증강: 0.35초)")]
        [SerializeField] private float _baseInterval = 0.35f;

        [Header("장애물 프리팹 / 스프라이트")]
        [Tooltip("스폰할 장애물 프리팹 (비어있으면 기본 스프라이트로 자동 생성)")]
        [SerializeField] private GameObject _obstaclePrefab;

        [Tooltip("무작위 적용할 운석 스프라이트 목록")]
        [SerializeField] private List<Sprite> _meteorSprites = new List<Sprite>();

        private bool _isSpawning = false;
        private Coroutine _spawnCoroutine;
        private Coroutine _hazardCoroutine;
        private Coroutine _coinCoroutine;

        // 3단계 바닥/상단 역류 고시인성 경고용 프로시저럴 스프라이트 캐시
        private static Sprite _warningLaneSprite;
        private static Sprite _warningChevronSprite;

        // [아레나 06 오브젝트 풀링] 일반 낙하 운석 재사용 풀 (Instantiate/Destroy GC·CPU 스파이크 절감)
        private const int INITIAL_OBSTACLE_POOL_SIZE = 40;
        private readonly Queue<ObstacleBase> _obstaclePool = new Queue<ObstacleBase>();
        private readonly HashSet<ObstacleBase> _activePooledObstacles = new HashSet<ObstacleBase>();
        private Transform _poolContainer;

        public int CurrentStage
        {
            get => _currentStage;
            set => _currentStage = Mathf.Clamp(value, 1, 4);
        }

        public bool IsSpawning => _isSpawning;

        private void Awake()
        {
            // 빌드 안전장치: 인스펙터 운석 리스트가 비어 있을 경우 Resources에서 자동 로드
            if (_meteorSprites == null || _meteorSprites.Count == 0)
            {
                _meteorSprites = new List<Sprite>();
                string[] paths = {
                    "Sprites/Kenney_SpaceShooter/PNG/Meteors/meteorBrown_big1",
                    "Sprites/Kenney_SpaceShooter/PNG/Meteors/meteorBrown_med1",
                    "Sprites/Kenney_SpaceShooter/PNG/Meteors/meteorBrown_small1",
                    "Sprites/Kenney_SpaceShooter/PNG/Meteors/meteorGrey_big1",
                    "Sprites/Kenney_SpaceShooter/PNG/Meteors/meteorGrey_med1"
                };
                foreach (string p in paths)
                {
                    Sprite s = ResourceAssetLoader.LoadSprite(p);
                    if (s != null) _meteorSprites.Add(s);
                }
            }

            InitializeObstaclePool();
        }

        private void InitializeObstaclePool()
        {
            if (_poolContainer == null)
            {
                GameObject containerObj = new GameObject("ObstaclePool");
                containerObj.transform.SetParent(transform, false);
                _poolContainer = containerObj.transform;
            }

            for (int i = 0; i < INITIAL_OBSTACLE_POOL_SIZE; i++)
            {
                ObstacleBase obs = CreatePooledObstacleShell();
                if (obs != null)
                {
                    obs.gameObject.SetActive(false);
                    _obstaclePool.Enqueue(obs);
                }
            }
        }

        private ObstacleBase CreatePooledObstacleShell()
        {
            GameObject obj;
            if (_obstaclePrefab != null)
            {
                obj = Instantiate(_obstaclePrefab, _poolContainer);
            }
            else
            {
                obj = new GameObject("FallingMeteor_Pooled");
                obj.transform.SetParent(_poolContainer, false);

                SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 5;

                CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
                col.isTrigger = true;

                obj.AddComponent<FallingObstacle>();
                obj.tag = "Obstacle";
            }

            ObstacleBase obs = obj.GetComponent<ObstacleBase>();
            if (obs == null)
            {
                obs = obj.AddComponent<FallingObstacle>();
            }
            obs.SetPoolRelease(ReturnObstacleToPool);
            obs.ResetForPool();
            return obs;
        }

        private void ReturnObstacleToPool(ObstacleBase obs)
        {
            if (obs == null) return;
            _activePooledObstacles.Remove(obs);
            obs.ResetForPool();
            obs.gameObject.SetActive(false);
            if (!_obstaclePool.Contains(obs))
            {
                _obstaclePool.Enqueue(obs);
            }
        }

        public void StartSpawning()
        {
            if (_isSpawning) StopSpawning();
            _isSpawning = true;
            _spawnCoroutine = StartCoroutine(SpawnRoutine());
            _hazardCoroutine = StartCoroutine(HazardRoutine());
            _coinCoroutine = StartCoroutine(GoldCoinSpawnRoutine());
        }

        public void StopSpawning()
        {
            _isSpawning = false;
            if (_spawnCoroutine != null)
            {
                StopCoroutine(_spawnCoroutine);
                _spawnCoroutine = null;
            }
            if (_hazardCoroutine != null)
            {
                StopCoroutine(_hazardCoroutine);
                _hazardCoroutine = null;
            }
            if (_coinCoroutine != null)
            {
                StopCoroutine(_coinCoroutine);
                _coinCoroutine = null;
            }
            StopAllCoroutines();
        }

        /// <summary>
        /// 웨이브 중 주기적으로 필드 골드 코인 낙하 (능동적 이동 유도 & 초반 성장 체감 개선)
        /// </summary>
        private IEnumerator GoldCoinSpawnRoutine()
        {
            yield return new WaitForSeconds(3.2f);
            while (_isSpawning)
            {
                Vector2 spawnPos = ScreenBounds.GetRandomTopSpawnPosition(spawnOffsetY: 1.0f, paddingX: 1.0f);
                GameObject coinObj = new GameObject("Field_GoldCoin");
                coinObj.transform.position = spawnPos;
                GoldCoinPickup pickup = coinObj.AddComponent<GoldCoinPickup>();
                int coinValue = 15 + (_currentStage - 1) * 5; // 1단계 15G ~ 4단계 30G
                pickup.Initialize(coinValue, 3.4f);

                yield return new WaitForSeconds(4.8f);
            }
        }

        public void ClearAllObstacles()
        {
            // 풀 소속 활성 운석은 파괴하지 않고 풀로 안전 반환
            if (_activePooledObstacles.Count > 0)
            {
                ObstacleBase[] activeSnapshot = new ObstacleBase[_activePooledObstacles.Count];
                _activePooledObstacles.CopyTo(activeSnapshot);
                foreach (var pooled in activeSnapshot)
                {
                    if (pooled != null) ReturnObstacleToPool(pooled);
                }
            }

            // 비풀(보스 탄막 등) 활성 장애물은 기존대로 정리
            ObstacleBase[] existing = FindObjectsByType<ObstacleBase>(FindObjectsSortMode.None);
            foreach (var obs in existing)
            {
                if (obs == null) continue;
                if (obs.IsPooled)
                {
                    ReturnObstacleToPool(obs);
                }
                else
                {
                    Destroy(obs.gameObject);
                }
            }

            // 기믹 오브젝트 제거
            foreach (var h in FindObjectsByType<ScoutDroneSquadronHazard>(FindObjectsSortMode.None))
                if (h != null) Destroy(h.gameObject);
            foreach (var h in FindObjectsByType<SpaceDebrisHazard>(FindObjectsSortMode.None))
                if (h != null) Destroy(h.gameObject);
            foreach (var h in FindObjectsByType<GravityHazard>(FindObjectsSortMode.None))
                if (h != null) Destroy(h.gameObject);
            foreach (var h in FindObjectsByType<LaserGridHazard>(FindObjectsSortMode.None))
                if (h != null) Destroy(h.gameObject);

            // 남아있는 필드 골드 코인 제거
            foreach (var c in FindObjectsByType<GoldCoinPickup>(FindObjectsSortMode.None))
                if (c != null) Destroy(c.gameObject);

            // 남아있는 경고 마커 제거
            GameObject[] warnings = GameObject.FindGameObjectsWithTag("Respawn");
            foreach (var w in warnings)
            {
                if (w != null && w.name.StartsWith("Warning_")) Destroy(w);
            }
        }

        private IEnumerator SpawnRoutine()
        {
            yield return new WaitForSeconds(0.3f);

            while (_isSpawning)
            {
                SpawnObstacleForStage();

                // 2배 이상 빠른 난이도별 스폰 쿨타임 (1단계 0.35s -> 4단계 0.14s)
                float interval = _baseInterval;
                switch (_currentStage)
                {
                    case 1: interval = 0.35f; break; // 2배 밀도
                    case 2: interval = 0.26f; break;
                    case 3: interval = 0.20f; break;
                    case 4: interval = 0.14f; break; // 초고밀도
                }

                yield return new WaitForSeconds(interval);
            }
        }

        /// <summary>
        /// 1, 2, 3, 4단계 레벨 디자인 기믹 생명주기 관리 코루틴
        /// </summary>
        private IEnumerator HazardRoutine()
        {
            switch (_currentStage)
            {
                case 1:
                    // 1단계: 15초에 선봉 정찰 드론 3기 V자 편대 출현 (6.6초 순항 후 보스 직전 이탈)
                    yield return new WaitForSeconds(15.0f);
                    if (!_isSpawning) yield break;

                    GameObject squadron = new GameObject("Hazard_ScoutDroneSquadron");
                    squadron.AddComponent<ScoutDroneSquadronHazard>();
                    break;

                case 2:
                    // 2단계: 12초에 중앙 회전 우주선 잔해 출현
                    yield return new WaitForSeconds(12.0f);
                    if (!_isSpawning) yield break;

                    GameObject debris = new GameObject("Hazard_SpaceDebris");
                    debris.AddComponent<SpaceDebrisHazard>();
                    break;

                case 3:
                    // 3단계: 10초에 1차 중력 왜곡 블랙홀 생성 (X: -2.8, Y: 1.0)
                    yield return new WaitForSeconds(10.0f);
                    if (!_isSpawning) yield break;

                    GameObject hole1 = new GameObject("Hazard_GravityHole_1");
                    hole1.transform.position = new Vector3(-2.8f, 1.0f, 0f);
                    hole1.AddComponent<GravityHazard>();

                    // 9.0초 후 2차 블랙홀 생성 (반대편 X: +2.8)
                    yield return new WaitForSeconds(9.0f);
                    if (!_isSpawning) yield break;

                    GameObject hole2 = new GameObject("Hazard_GravityHole_2");
                    hole2.transform.position = new Vector3(2.8f, 1.0f, 0f);
                    hole2.AddComponent<GravityHazard>();
                    break;

                case 4:
                    // 4단계: 5초부터 주기적 전자기 레이저 격벽 가동 (총 4사이클 순환)
                    yield return new WaitForSeconds(5.0f);
                    if (!_isSpawning) yield break;

                    // 1차 (5초): 좌/우 격벽 동시 가동 -> 중앙 안전지대
                    SpawnLaserGrid(-3.5f);
                    SpawnLaserGrid(3.5f);

                    yield return new WaitForSeconds(6.0f);
                    if (!_isSpawning) yield break;

                    // 2차 (11초): 중앙 격벽 가동 -> 좌/우 안전지대
                    SpawnLaserGrid(0f);

                    yield return new WaitForSeconds(6.0f);
                    if (!_isSpawning) yield break;

                    // 3차 (17초): 좌/중앙 격벽 가동 -> 우측 안전지대
                    SpawnLaserGrid(-3.5f);
                    SpawnLaserGrid(0f);

                    yield return new WaitForSeconds(6.0f);
                    if (!_isSpawning) yield break;

                    // 4차 (23초): 우/중앙 격벽 가동 -> 좌측 안전지대
                    SpawnLaserGrid(3.5f);
                    SpawnLaserGrid(0f);
                    break;
            }
        }

        private void SpawnLaserGrid(float targetX)
        {
            GameObject grid = new GameObject($"Hazard_LaserGrid_{targetX:F1}");
            LaserGridHazard hazard = grid.AddComponent<LaserGridHazard>();
            hazard.Initialize(targetX);
        }

        private void SpawnObstacleForStage()
        {
            switch (_currentStage)
            {
                case 1:
                    // 1단계: 순수 수직 고밀도 낙하 (가끔 2개 동시)
                    SpawnStage1_Vertical();
                    if (Random.value < 0.2f) SpawnStage1_Vertical();
                    break;

                case 2:
                    // 2단계: 1단계 수직 + 사선 낙하 + 실시간 크기 팽창
                    if (Random.value < 0.6f)
                        SpawnStage2_DiagonalGrowing();
                    else
                        SpawnStage1_Vertical();
                    break;

                case 3:
                    // 3단계: 1, 2단계 누적 + 3초 전 경고 고속/역류 탄막
                    float roll3 = Random.value;
                    if (roll3 < 0.35f)
                    {
                        StartCoroutine(SpawnWarningReverseOrFastMeteorRoutine());
                    }
                    else if (roll3 < 0.7f)
                    {
                        SpawnStage2_DiagonalGrowing();
                    }
                    else
                    {
                        SpawnStage1_Vertical();
                    }
                    break;

                case 4:
                    // 4단계: 모든 단계 누적 + 거대 탄막 + 추가 팽창 + 전방위 카오스 폭격
                    SpawnStage4_GiantChaosBarrage();
                    break;
            }
        }

        /// <summary>
        /// [1단계: 수직 낙하] 기본 속도와 고밀도
        /// </summary>
        private void SpawnStage1_Vertical()
        {
            Vector2 spawnPos = ScreenBounds.GetRandomTopSpawnPosition(spawnOffsetY: 1.0f, paddingX: 0.6f);
            float speed = Random.Range(4.5f, 6.5f);
            CreateObstacleInstance(spawnPos, Vector2.down, speed);
        }

        /// <summary>
        /// [2단계: 사선 낙하 + 점점 커지는 탄막]
        /// </summary>
        private void SpawnStage2_DiagonalGrowing(float offsetY = 1.0f)
        {
            Vector2 spawnPos = ScreenBounds.GetRandomTopSpawnPosition(spawnOffsetY: offsetY, paddingX: 0.6f);
            float speed = Random.Range(5.0f, 7.5f);

            float angleX = Random.Range(-0.45f, 0.45f);
            Vector2 direction = new Vector2(angleX, -1f).normalized;

            GameObject obj = CreateObstacleInstance(spawnPos, direction, speed);
            ObstacleBase obs = obj.GetComponent<ObstacleBase>();
            if (obs != null)
            {
                // 내려오면서 초당 0.25배씩 최대 2.2배까지 팽창
                obs.SetGrowth(growthRate: 0.25f, maxScale: 2.2f);
            }
        }

        /// <summary>
        /// [3단계: 고시인성 궤적 경고선 + 화살표 비콘 후 하단 역류 또는 초고속 탄막]
        /// </summary>
        private IEnumerator SpawnWarningReverseOrFastMeteorRoutine()
        {
            Bounds2D bounds = ScreenBounds.GetWorldBounds();
            float randomX = Random.Range(bounds.MinX + 1.0f, bounds.MaxX - 1.0f);
            bool isReverse = Random.value < 0.5f;

            EnsureWarningSprites();

            float camHeight = bounds.MaxY - bounds.MinY;
            float centerY = (bounds.MaxY + bounds.MinY) * 0.5f;
            Vector2 beaconPos = isReverse
                ? new Vector2(randomX, bounds.MinY + 0.55f)
                : new Vector2(randomX, bounds.MaxY - 0.55f);

            // 1. 슬림하고 선명한 경고 루트 오브젝트 (시야를 가리지 않는 얇은 수직 레인 + 컴팩트 화살표)
            GameObject warningObj = new GameObject("Warning_Indicator");
            warningObj.tag = "Respawn";
            warningObj.transform.position = new Vector3(randomX, centerY, 0f);

            // 1-A. 얇고 투명한 수직 경로 가이드선 (플레이 방해 최소화)
            GameObject laneObj = new GameObject("Warning_Lane");
            laneObj.transform.SetParent(warningObj.transform, false);
            laneObj.transform.localPosition = Vector3.zero;
            laneObj.transform.localScale = new Vector3(0.16f, camHeight + 1.0f, 1f);
            SpriteRenderer laneSr = laneObj.AddComponent<SpriteRenderer>();
            laneSr.sprite = _warningLaneSprite;
            laneSr.sortingOrder = 19;
            laneSr.color = new Color(1f, 0.85f, 0.1f, 0.25f);

            // 1-B. 발사 방향을 가리키는 컴팩트 화살표 비콘
            GameObject beaconObj = new GameObject("Warning_Beacon");
            beaconObj.transform.SetParent(warningObj.transform, false);
            beaconObj.transform.position = beaconPos;
            beaconObj.transform.rotation = isReverse ? Quaternion.identity : Quaternion.Euler(0f, 0f, 180f);
            beaconObj.transform.localScale = Vector3.one * 0.58f;
            SpriteRenderer beaconSr = beaconObj.AddComponent<SpriteRenderer>();
            beaconSr.sprite = _warningChevronSprite;
            beaconSr.sortingOrder = 21;
            beaconSr.color = new Color(1f, 0.95f, 0.15f, 0.95f);

            // 2. 2.0초 동안 고대비(노랑 <-> 빨강) 점멸 및 미세 펄스 연출
            float elapsed = 0f;
            float totalWarningTime = 2.0f;
            bool flashToggle = false;
            while (elapsed < totalWarningTime)
            {
                if (!_isSpawning)
                {
                    Destroy(warningObj);
                    yield break;
                }

                flashToggle = !flashToggle;
                float progress = elapsed / totalWarningTime;
                float pulseScale = Mathf.Lerp(0.55f, 0.72f, progress) * (flashToggle ? 1.06f : 0.94f);

                if (beaconSr != null)
                {
                    beaconSr.color = flashToggle
                        ? new Color(1f, 0.98f, 0.2f, 0.95f)
                        : new Color(1f, 0.2f, 0.05f, 0.85f);
                    beaconObj.transform.localScale = Vector3.one * pulseScale;
                }

                if (laneSr != null)
                {
                    laneSr.color = flashToggle
                        ? new Color(1f, 0.9f, 0.15f, 0.28f)
                        : new Color(1f, 0.18f, 0.05f, 0.14f);
                }

                // 발사 직전 0.6초는 더 빠르게 점멸하여 임박 알림
                float step = progress > 0.7f ? 0.07f : 0.13f;
                yield return new WaitForSeconds(step);
                elapsed += step;
            }

            Destroy(warningObj);
            if (!_isSpawning) yield break;

            // 3. 경고 종료 즉시 고속(8.5~11f)으로 역류 또는 하강 탄막 발사!
            Vector2 launchPos = isReverse ? new Vector2(randomX, bounds.MinY - 1.0f) : new Vector2(randomX, bounds.MaxY + 1.0f);
            Vector2 dir = isReverse ? Vector2.up : Vector2.down;
            float speed = Random.Range(8.5f, 11.0f);

            GameObject meteor = CreateObstacleInstance(launchPos, dir, speed);
            SpriteRenderer meteorSr = meteor.GetComponent<SpriteRenderer>();
            if (meteorSr != null)
            {
                meteorSr.color = new Color(1f, 0.8f, 0.2f); // 경고 색상과 통일된 고열 주황-금색 고속 운석
            }
        }

        private static void EnsureWarningSprites()
        {
            if (_warningLaneSprite == null)
            {
                Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[32 * 32];
                for (int y = 0; y < 32; y++)
                {
                    bool isDash = (y % 8) < 5; // 점선 가이드 패턴
                    for (int x = 0; x < 32; x++)
                    {
                        float dist = Mathf.Abs(x - 15.5f) / 15.5f;
                        float alpha = 0f;
                        if (dist < 0.22f) alpha = isDash ? 1.0f : 0.4f;
                        else if (dist < 0.85f) alpha = (1f - dist) * (isDash ? 0.55f : 0.25f);
                        pixels[y * 32 + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                _warningLaneSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
            }

            if (_warningChevronSprite == null)
            {
                int size = 64;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float nx = (x - size * 0.5f) / (size * 0.5f); // -1..1
                        float ny = (y - size * 0.5f) / (size * 0.5f); // -1..1
                        float absX = Mathf.Abs(nx);

                        // 상향 이중 화살표(▲▲) 쉐브론 디자인
                        bool upperArrow = (ny <= 0.85f - absX * 0.95f) && (ny >= 0.45f - absX * 0.95f) && absX < 0.85f;
                        bool lowerArrow = (ny <= 0.20f - absX * 0.95f) && (ny >= -0.20f - absX * 0.95f) && absX < 0.72f;
                        bool outline = (!upperArrow && !lowerArrow) &&
                                       (((ny <= 0.93f - absX * 0.95f) && (ny >= 0.37f - absX * 0.95f) && absX < 0.92f) ||
                                        ((ny <= 0.28f - absX * 0.95f) && (ny >= -0.28f - absX * 0.95f) && absX < 0.80f));

                        if (upperArrow || lowerArrow)
                            pixels[y * size + x] = Color.white;
                        else if (outline)
                            pixels[y * size + x] = new Color(0.05f, 0.05f, 0.05f, 0.9f); // 검정 외곽선으로 가시성 극대화
                        else
                            pixels[y * size + x] = Color.clear;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                _warningChevronSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            }
        }

        /// <summary>
        /// [4단계: 거대 탄막 + 추가 팽창 + 전방위 카오스 폭격]
        /// (피드백 반영: 거대 탄막이 시야 상단 밖(offset: 3.2f)에서 여유 있게 생성되어 내려오도록 수정)
        /// </summary>
        private void SpawnStage4_GiantChaosBarrage()
        {
            float roll = Random.value;

            // 30% 확률로 3방향 거대 부채꼴 탄막 (상단 밖 3.2 유닛 위에서 스폰)
            if (roll < 0.3f)
            {
                Vector2 centerPos = ScreenBounds.GetRandomTopSpawnPosition(spawnOffsetY: 3.2f, paddingX: 2.0f);
                float speed = Random.Range(6.5f, 9.0f);

                float[] angles = new float[] { -0.4f, 0f, 0.4f };
                foreach (float ax in angles)
                {
                    Vector2 dir = new Vector2(ax, -1f).normalized;
                    GameObject m = CreateObstacleInstance(centerPos, dir, speed);
                    ObstacleBase obs = m.GetComponent<ObstacleBase>();
                    if (obs != null)
                    {
                        obs.SetInitialScale(1.6f); // 초기 크기부터 거대함
                        obs.SetGrowth(0.35f, 3.2f); // 내려오면서 더 커짐
                    }
                }
            }
            else if (roll < 0.6f)
            {
                StartCoroutine(SpawnWarningReverseOrFastMeteorRoutine());
            }
            else
            {
                SpawnStage2_DiagonalGrowing(offsetY: 3.0f);
            }
        }

        private GameObject CreateObstacleInstance(Vector2 position, Vector2 direction, float speed)
        {
            ObstacleBase obstacle = null;

            while (_obstaclePool.Count > 0 && obstacle == null)
            {
                obstacle = _obstaclePool.Dequeue();
            }

            if (obstacle == null)
            {
                obstacle = CreatePooledObstacleShell();
            }

            obstacle.ResetForPool();
            GameObject obj = obstacle.gameObject;
            obj.transform.position = position;
            obj.SetActive(true);

            if (_obstaclePrefab == null && _meteorSprites != null && _meteorSprites.Count > 0)
            {
                SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    Sprite chosen = _meteorSprites[Random.Range(0, _meteorSprites.Count)];
                    sr.sprite = chosen;
                    sr.color = Color.white;

                    CircleCollider2D col = obj.GetComponent<CircleCollider2D>();
                    if (col != null && chosen != null)
                    {
                        col.radius = Mathf.Max(chosen.bounds.extents.x, chosen.bounds.extents.y) * 0.85f;
                    }
                }
            }

            obstacle.Initialize(direction, speed, damage: 1);
            _activePooledObstacles.Add(obstacle);

            return obj;
        }
    }
}
