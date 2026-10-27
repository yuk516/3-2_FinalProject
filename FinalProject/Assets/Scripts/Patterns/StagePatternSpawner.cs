using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Obstacles;
using FallingDodger.Utils;

namespace FallingDodger.Patterns
{
    /// <summary>
    /// 3주차: 탄막 수 2배 증강 + 누적형 4단계 진화 패턴 스포너
    /// 1단계: 고밀도 수직 낙하
    /// 2단계: 사선 낙하 + 실시간 크기 팽창
    /// 3단계: 3초 전 경고 표시 + 하단 역류 + 초고속 탄막
    /// 4단계: 거대 탄막 + 추가 팽창 + 전방위 카오스 폭격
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

        public int CurrentStage
        {
            get => _currentStage;
            set => _currentStage = Mathf.Clamp(value, 1, 4);
        }

        public bool IsSpawning => _isSpawning;

        public void StartSpawning()
        {
            if (_isSpawning) StopSpawning();
            _isSpawning = true;
            _spawnCoroutine = StartCoroutine(SpawnRoutine());
        }

        public void StopSpawning()
        {
            _isSpawning = false;
            if (_spawnCoroutine != null)
            {
                StopCoroutine(_spawnCoroutine);
                _spawnCoroutine = null;
            }
            StopAllCoroutines();
        }

        public void ClearAllObstacles()
        {
            ObstacleBase[] existing = FindObjectsByType<ObstacleBase>(FindObjectsSortMode.None);
            foreach (var obs in existing)
            {
                if (obs != null) Destroy(obs.gameObject);
            }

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
        private void SpawnStage2_DiagonalGrowing()
        {
            Vector2 spawnPos = ScreenBounds.GetRandomTopSpawnPosition(spawnOffsetY: 1.0f, paddingX: 0.6f);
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
        /// [3단계: 3초 전 경고 표시 + 하단 역류 또는 초고속 탄막]
        /// </summary>
        private IEnumerator SpawnWarningReverseOrFastMeteorRoutine()
        {
            Bounds2D bounds = ScreenBounds.GetWorldBounds();
            float randomX = Random.Range(bounds.MinX + 1.0f, bounds.MaxX - 1.0f);
            bool isReverse = Random.value < 0.5f;

            Vector2 warningPos = isReverse ? new Vector2(randomX, bounds.MinY + 0.5f) : new Vector2(randomX, bounds.MaxY - 0.5f);

            // 1. 화면에 3초 동안 깜빡이는 경고 마커 생성
            GameObject warningObj = new GameObject("Warning_Indicator");
            warningObj.tag = "Respawn";
            warningObj.transform.position = warningPos;

            SpriteRenderer sr = warningObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 20;

            // 기본 원형/십자 스프라이트 또는 Kenney 에셋 사용
            if (_meteorSprites != null && _meteorSprites.Count > 0)
            {
                sr.sprite = _meteorSprites[0];
            }
            sr.color = new Color(1f, 0.2f, 0.2f, 0.8f);
            warningObj.transform.localScale = new Vector3(0.4f, 0.4f, 1f);

            // 2. 2.5 ~ 3초 동안 깜빡임 연출
            float elapsed = 0f;
            float totalWarningTime = 2.5f;
            while (elapsed < totalWarningTime)
            {
                if (!_isSpawning)
                {
                    Destroy(warningObj);
                    yield break;
                }

                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = c.a > 0.4f ? 0.2f : 0.9f;
                    sr.color = c;
                }

                yield return new WaitForSeconds(0.15f);
                elapsed += 0.15f;
            }

            Destroy(warningObj);
            if (!_isSpawning) yield break;

            // 3. 3초 경고 종료 즉시 맹렬한 속도(8~11f)로 역류 또는 하강 탄막 발사!
            Vector2 launchPos = isReverse ? new Vector2(randomX, bounds.MinY - 1.0f) : new Vector2(randomX, bounds.MaxY + 1.0f);
            Vector2 dir = isReverse ? Vector2.up : Vector2.down;
            float speed = Random.Range(8.5f, 11.0f);

            GameObject meteor = CreateObstacleInstance(launchPos, dir, speed);
            SpriteRenderer meteorSr = meteor.GetComponent<SpriteRenderer>();
            if (meteorSr != null)
            {
                meteorSr.color = new Color(1f, 0.35f, 0.35f); // 붉은색 고속 특수 운석
            }
        }

        /// <summary>
        /// [4단계: 거대 탄막 + 추가 팽창 + 전방위 카오스 폭격]
        /// </summary>
        private void SpawnStage4_GiantChaosBarrage()
        {
            float roll = Random.value;

            // 30% 확률로 3방향 거대 부채꼴 탄막
            if (roll < 0.3f)
            {
                Vector2 centerPos = ScreenBounds.GetRandomTopSpawnPosition(spawnOffsetY: 1.2f, paddingX: 2.0f);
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
                SpawnStage2_DiagonalGrowing();
            }
        }

        private GameObject CreateObstacleInstance(Vector2 position, Vector2 direction, float speed)
        {
            GameObject obj;

            if (_obstaclePrefab != null)
            {
                obj = Instantiate(_obstaclePrefab, position, Quaternion.identity);
            }
            else
            {
                obj = new GameObject("FallingMeteor");
                obj.transform.position = position;

                SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 5;

                if (_meteorSprites != null && _meteorSprites.Count > 0)
                {
                    sr.sprite = _meteorSprites[Random.Range(0, _meteorSprites.Count)];
                }

                CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
                col.isTrigger = true;

                obj.AddComponent<FallingObstacle>();
                obj.tag = "Obstacle";
            }

            ObstacleBase obstacle = obj.GetComponent<ObstacleBase>();
            if (obstacle != null)
            {
                obstacle.Initialize(direction, speed, damage: 1);
            }

            return obj;
        }
    }
}
