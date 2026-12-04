using UnityEngine;

namespace FallingDodger.Obstacles
{
    /// <summary>
    /// 1단계 기본 수직 낙하 장애물 (운석)
    /// 낙하하면서 자연스러운 자전(회전) 연출을 지원합니다.
    /// </summary>
    public class FallingObstacle : ObstacleBase
    {
        [Header("자전 연출")]
        [Tooltip("초당 회전 각도 (-360 ~ 360)")]
        [SerializeField] private float _rotationSpeed = 60f;

        protected virtual void Start()
        {
            // 무작위 회전 방향 및 속도 적용
            _rotationSpeed = Random.Range(-90f, 90f);
        }

        public override void Initialize(Vector2 direction, float speed, int damage = 1)
        {
            base.Initialize(direction, speed, damage);
            // 오브젝트 풀에서 재사용될 때마다 새로운 자전 속도를 부여
            _rotationSpeed = Random.Range(-90f, 90f);
        }

        protected override void Update()
        {
            base.Update();

            if (_isActive)
            {
                // 낙하 중 자전
                transform.Rotate(Vector3.forward * (_rotationSpeed * Time.deltaTime));
            }
        }
    }
}
