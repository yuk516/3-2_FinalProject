using UnityEngine;
using FallingDodger.Player;
using FallingDodger.Utils;

namespace FallingDodger.Obstacles
{
    /// <summary>
    /// 모든 낙하/패턴 장애물의 기본 추상 클래스
    /// (1~4단계 모든 패턴 장애물의 공통 동작, 실시간 크기 성장 및 충돌을 처리합니다)
    /// </summary>
    public abstract class ObstacleBase : MonoBehaviour
    {
        [Header("기본 장애물 설정")]
        [SerializeField] protected float _speed = 5f;
        [SerializeField] protected int _damage = 1;
        [SerializeField] protected Vector2 _direction = Vector2.down;
        [SerializeField] protected float _destroyThreshold = 2.0f;

        [Header("크기 성장 (2, 4단계 사양)")]
        [Tooltip("초당 크기 증가율")]
        [SerializeField] protected float _growthRate = 0f;
        [Tooltip("최대 확대 배율")]
        [SerializeField] protected float _maxScale = 3.5f;

        protected bool _isActive = true;

        public float Speed { get => _speed; set => _speed = value; }
        public int Damage { get => _damage; set => _damage = value; }
        public Vector2 Direction { get => _direction; set => _direction = value.normalized; }

        protected virtual void Update()
        {
            if (!_isActive) return;

            UpdateMovement();
            CheckScreenBounds();
        }

        /// <summary>
        /// 초기 스폰 파라미터 주입
        /// </summary>
        public virtual void Initialize(Vector2 direction, float speed, int damage = 1)
        {
            _direction = direction.normalized;
            _speed = speed;
            _damage = damage;
            _isActive = true;
        }

        public void SetGrowth(float growthRate, float maxScale = 3.5f)
        {
            _growthRate = growthRate;
            _maxScale = maxScale;
        }

        public void SetInitialScale(float scale)
        {
            transform.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// 이동 연산 및 실시간 크기 팽창
        /// </summary>
        protected virtual void UpdateMovement()
        {
            transform.Translate(_direction * (_speed * Time.deltaTime), Space.World);

            if (_growthRate > 0f && transform.localScale.x < _maxScale)
            {
                transform.localScale += Vector3.one * (_growthRate * Time.deltaTime);
            }
        }

        /// <summary>
        /// 화면 하단(또는 외부) 이탈 검사
        /// </summary>
        protected virtual void CheckScreenBounds()
        {
            Bounds2D bounds = ScreenBounds.GetWorldBounds();

            // 아래로 떨어지는 경우 (MinY 체크)
            if (_direction.y < 0 && transform.position.y < (bounds.MinY - _destroyThreshold))
            {
                OnOutOfBounds();
            }
            // 위로 솟구치는 경우 (MaxY 체크)
            else if (_direction.y > 0 && transform.position.y > (bounds.MaxY + _destroyThreshold))
            {
                OnOutOfBounds();
            }
        }

        /// <summary>
        /// 화면 밖으로 벗어났을 때 처리
        /// </summary>
        protected virtual void OnOutOfBounds()
        {
            _isActive = false;
            Destroy(gameObject);
        }

        /// <summary>
        /// 플레이어 충돌 판정
        /// </summary>
        protected virtual void OnTriggerEnter2D(Collider2D collision)
        {
            if (!_isActive) return;

            if (collision.CompareTag("Player"))
            {
                PlayerStats stats = collision.GetComponent<PlayerStats>();
                if (stats == null)
                {
                    stats = collision.GetComponentInParent<PlayerStats>();
                }

                if (stats != null)
                {
                    bool wasDamaged = stats.TakeDamage(_damage);
                    if (wasDamaged)
                    {
                        OnHitPlayer();
                    }
                }
            }
        }

        /// <summary>
        /// 플레이어 타격 성공 시 처리
        /// </summary>
        protected virtual void OnHitPlayer()
        {
            _isActive = false;
            Destroy(gameObject);
        }
    }
}
