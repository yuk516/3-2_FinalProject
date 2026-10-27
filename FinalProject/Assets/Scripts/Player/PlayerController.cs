using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using FallingDodger.Utils;

namespace FallingDodger.Player
{
    /// <summary>
    /// 플레이어 이동 조작, 화면 경계 제한 및 비행 연출 제어
    /// (New Input System과 Legacy Input을 모두 지원하여 프로젝트 설정에 구애받지 않고 즉시 작동합니다)
    /// </summary>
    [RequireComponent(typeof(PlayerStats))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("이동 설정")]
        [Tooltip("화면 좌우 외곽 여백")]
        [SerializeField] private float _paddingX = 0.6f;

        [Tooltip("화면 상하 여백 (기본값: 바닥 고정 또는 제한)")]
        [SerializeField] private float _paddingY = 0.6f;

        [Tooltip("상하 이동 허용 여부 (기본: 좌우 이동 전용)")]
        [SerializeField] private bool _allowVerticalMovement = false;

        [Header("비행 연출 (기울기)")]
        [Tooltip("좌우 이동 시 비행기 뱅킹(기울기) 최대 각도")]
        [SerializeField] private float _tiltAngle = 12f;

        [Tooltip("기울기 회전 부드러움")]
        [SerializeField] private float _tiltSpeed = 10f;

        private PlayerStats _stats;
        private Rigidbody2D _rb;
        private float _horizontalInput;
        private float _verticalInput;
        private Vector2 _targetVelocity;

        private void Awake()
        {
            _stats = GetComponent<PlayerStats>();
            _rb = GetComponent<Rigidbody2D>();

            // 2D 물리 기본 설정
            _rb.gravityScale = 0f;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void Update()
        {
            if (_stats.IsDead)
            {
                _horizontalInput = 0f;
                _verticalInput = 0f;
                return;
            }

            ReadInput();
            HandleTilt();
        }

        private void FixedUpdate()
        {
            if (_stats.IsDead)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            Move();
            ClampToScreen();
        }

        /// <summary>
        /// WASD 및 방향키 입력 수신 (New Input System & Legacy 완벽 지원)
        /// </summary>
        private void ReadInput()
        {
            float h = 0f;
            float v = 0f;

            // 1. New Input System 키보드 체크 (Unity 6 기본값 대응)
            #if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) h -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) h += 1f;

                if (_allowVerticalMovement)
                {
                    if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) v += 1f;
                    if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) v -= 1f;
                }

                _horizontalInput = h;
                _verticalInput = v;
                return;
            }
            #endif

            // 2. Legacy Input Fallback (기존 Input 매니저 대응)
            try
            {
                _horizontalInput = Input.GetAxisRaw("Horizontal");
                _verticalInput = _allowVerticalMovement ? Input.GetAxisRaw("Vertical") : 0f;
            }
            catch
            {
                _horizontalInput = 0f;
                _verticalInput = 0f;
            }
        }

        /// <summary>
        /// 물리 기반 부드러운 이동
        /// </summary>
        private void Move()
        {
            Vector2 direction = new Vector2(_horizontalInput, _verticalInput).normalized;
            _targetVelocity = direction * _stats.MoveSpeed;
            _rb.linearVelocity = _targetVelocity;
        }

        /// <summary>
        /// 화면 밖으로 이탈하지 않도록 ScreenBounds 기반 좌표 보정
        /// </summary>
        private void ClampToScreen()
        {
            Vector2 currentPos = _rb.position;
            Vector2 clampedPos = ScreenBounds.ClampPosition(currentPos, _paddingX, _paddingY);

            // 좌우 끝에 부딪혔을 때 속도 초기화
            if (Mathf.Abs(currentPos.x - clampedPos.x) > 0.01f)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            }

            _rb.position = clampedPos;
        }

        /// <summary>
        /// 좌우 이동 방향에 따른 비행기 기울기 연출
        /// </summary>
        private void HandleTilt()
        {
            float targetZRotation = -_horizontalInput * _tiltAngle;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetZRotation);
            transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, Time.deltaTime * _tiltSpeed);
        }
    }
}
