using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Obstacles;
using FallingDodger.Utils;

namespace FallingDodger.Patterns
{
    /// <summary>
    /// 단계별 패턴에 따라 장애물을 생성하는 스포너
    /// (1단계: 수직 무작위 낙하, 2단계: 사선 각도 낙하, 3단계: 하단 역류, 4단계: 탄막/반전 확장 가능)
    /// </summary>
    public class StagePatternSpawner : MonoBehaviour
    {
        [Header("스폰 설정")]
        [Tooltip("현재 진행 중인 스테이지 번호 (1~4)")]
        [SerializeField] private int _currentStage = 1;

        [Tooltip("기본 스폰 주기 (초)")]
        [SerializeField] private float _spawnInterval = 0.8f;

        [Tooltip("장애물 최소 낙하 속도")]
        [SerializeField] private float _minSpeed = 4.0f;

        [Tooltip("장애물 최대 낙하 속도")]
        [SerializeField] private float _maxSpeed = 7.0f;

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

        private void Start()
        {
            StartSpawning();
        }

        public void StartSpawning()
        {
            if (_isSpawning) return;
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
        }

        /// <summary>
        /// 스폰 루프
        /// </summary>
        private IEnumerator SpawnRoutine()
        {
            // 게임 시작 전 잠시 대기
            yield return new WaitForSeconds(0.5f);

            while (_isSpawning)
            {
                SpawnObstacleForCurrentStage();

                // 난이도에 따른 스폰 간격 조절
                float interval = Mathf.Max(0.2f, _spawnInterval - (_currentStage - 1) * 0.15f);
                yield return new WaitForSeconds(interval);
            }
        }

        /// <summary>
        /// 현재 스테이지 패턴에 따른 장애물 생성
        /// </summary>
        private void SpawnObstacleForCurrentStage()
        {
            switch (_currentStage)
            {
                case 1:
                    SpawnStage1Vertical();
                    break;
                case 2:
                    SpawnStage2Diagonal();
                    break;
                case 3:
                    SpawnStage3ReverseFlow();
                    break;
                case 4:
                    SpawnStage4BarragePattern();
                    break;
                default:
                    SpawnStage1Vertical();
                    break;
            }
        }

        /// <summary>
        /// [1단계] 화면 상단에서 수직 낙하
        /// </summary>
        private void SpawnStage1Vertical()
        {
            Vector2 spawnPos = ScreenBounds.GetRandomTopSpawnPosition(spawnOffsetY: 1.0f, paddingX: 0.8f);
            float speed = Random.Range(_minSpeed, _maxSpeed);

            CreateObstacleInstance(spawnPos, Vector2.down, speed);
        }

        /// <summary>
        /// [2단계] 사선 낙하 (좌우에서 비스듬히 낙하)
        /// </summary>
        private void SpawnStage2Diagonal()
        {
            Vector2 spawnPos = ScreenBounds.GetRandomTopSpawnPosition(spawnOffsetY: 1.0f, paddingX: 0.8f);
            float speed = Random.Range(_minSpeed + 1f, _maxSpeed + 1.5f);

            // 좌우 사선 각도 (-0.4 ~ +0.4)
            float angleX = Random.Range(-0.4f, 0.4f);
            Vector2 direction = new Vector2(angleX, -1f).normalized;

            CreateObstacleInstance(spawnPos, direction, speed);
        }

        /// <summary>
        /// [3단계] 하단 역류 (바닥에서 위로 솟구치는 장애물 혼합)
        /// </summary>
        private void SpawnStage3ReverseFlow()
        {
            bool isReverse = Random.value < 0.35f; // 35% 확률로 바닥에서 솟구침
            Bounds2D bounds = ScreenBounds.GetWorldBounds();

            if (isReverse)
            {
                float randomX = Random.Range(bounds.MinX + 0.8f, bounds.MaxX - 0.8f);
                Vector2 spawnPos = new Vector2(randomX, bounds.MinY - 1.0f);
                float speed = Random.Range(_minSpeed + 0.5f, _maxSpeed);
                CreateObstacleInstance(spawnPos, Vector2.up, speed);
            }
            else
            {
                SpawnStage1Vertical();
            }
        }

        /// <summary>
        /// [4단계] 상하 반전 및 복합 패턴
        /// </summary>
        private void SpawnStage4BarragePattern()
        {
            float roll = Random.value;
            if (roll < 0.4f)
            {
                SpawnStage2Diagonal();
            }
            else if (roll < 0.7f)
            {
                SpawnStage3ReverseFlow();
            }
            else
            {
                SpawnStage1Vertical();
            }
        }

        /// <summary>
        /// 장애물 인스턴스 생성 및 초기화
        /// </summary>
        private GameObject CreateObstacleInstance(Vector2 position, Vector2 direction, float speed)
        {
            GameObject obj;

            if (_obstaclePrefab != null)
            {
                obj = Instantiate(_obstaclePrefab, position, Quaternion.identity);
            }
            else
            {
                // 프리팹이 없을 경우 동적으로 생성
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
