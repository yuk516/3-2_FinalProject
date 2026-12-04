using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using FallingDodger.Utils;

namespace FallingDodger.Player
{
    /// <summary>
    /// 플레이어 이동 조작, 화면 경계 제한 및 비행기 외형(스프라이트) 변경 컨트롤러
    /// (New Input System과 Legacy Input을 동시 지원하여 오류 없이 동작)
    /// </summary>
    [RequireComponent(typeof(PlayerStats))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("이동 설정")]
        [Tooltip("화면 좌우 여백 패딩")]
        [SerializeField] private float _paddingX = 0.6f;

        [Tooltip("화면 상하 여백 (기본값: 바닥 근처 고정)")]
        [SerializeField] private float _paddingY = 0.6f;

        [Tooltip("상하 이동 허용 여부 (기본: 좌우 이동 전용)")]
        [SerializeField] private bool _allowVerticalMovement = false;

        [Header("틸트 연출 (기울기)")]
        [Tooltip("좌우 이동 시 비행기 뱅킹(회전) 최대 각도")]
        [SerializeField] private float _tiltAngle = 12f;

        [Tooltip("뱅킹 회전 복원 부드러움")]
        [SerializeField] private float _tiltSpeed = 10f;

        [Header("외형 비행기 스프라이트")]
        [SerializeField] private Sprite _shipBlue;
        [SerializeField] private Sprite _shipGreen;
        [SerializeField] private Sprite _shipOrange;
        [SerializeField] private Sprite _shipRed;

        private PlayerStats _stats;
        private Rigidbody2D _rb;
        private SpriteRenderer _spriteRenderer;
        private float _horizontalInput;
        private float _verticalInput;
        private Vector2 _targetVelocity;

        [Header("기준 Y 위치 및 입력 잠금 제어")]
        [SerializeField] private float _baselineY = -3.5f;
        private float _defaultBaselineY = -3.5f;
        private bool _isInputLocked = false;

        public bool IsInputLocked
        {
            get => _isInputLocked;
            set => _isInputLocked = value;
        }

        public float BaselineY => _baselineY;

        /// <summary>
        /// 보스전 화각 확대 시 플레이어 바닥 기준선 Y좌표 변경 (-3.5f -> -5.3f)
        /// </summary>
        public void SetTargetBaselineY(float targetY)
        {
            _baselineY = targetY;
        }

        /// <summary>
        /// 일반 스테이지 기본 바닥 기준선(-3.5f)으로 복원
        /// </summary>
        public void ResetBaseline()
        {
            _baselineY = _defaultBaselineY;
        }

        private void Awake()
        {
            _stats = GetComponent<PlayerStats>();
            _rb = GetComponent<Rigidbody2D>();
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            // 2D 물리 기본 세팅
            _rb.gravityScale = 0f;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // 탄막 회피 공정성 보정: 날개 끝까지 감싸는 PolygonCollider2D 대신 콕핏 중심 소형 CircleCollider2D 사용
            PolygonCollider2D polyCol = GetComponent<PolygonCollider2D>();
            if (polyCol != null)
            {
                polyCol.enabled = false;
            }
            CircleCollider2D coreCol = GetComponent<CircleCollider2D>();
            if (coreCol == null)
            {
                coreCol = gameObject.AddComponent<CircleCollider2D>();
            }
            coreCol.isTrigger = false;
            coreCol.radius = 0.28f;
            coreCol.offset = Vector2.zero;

            // 기준 바닥 Y좌표 캐싱 (-2.0보다 높은 비정상 위치일 경우 -3.5로 기본 보정)
            _baselineY = transform.position.y;
            if (_baselineY > -2.0f) _baselineY = -3.5f;

            LoadShipSprites();
        }

        private void LoadShipSprites()
        {
            if (_shipBlue == null)
                _shipBlue = FallingDodger.Utils.ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/playerShip1_blue");
            if (_shipGreen == null)
                _shipGreen = FallingDodger.Utils.ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/playerShip1_green");
            if (_shipOrange == null)
                _shipOrange = FallingDodger.Utils.ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/playerShip1_orange");
            if (_shipRed == null)
                _shipRed = FallingDodger.Utils.ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/playerShip1_red");
        }

        /// <summary>
        /// 비행기 색상에 맞춰 스프라이트 교체
        /// </summary>
        public void SetShipColor(string colorName)
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
            if (_spriteRenderer == null) return;

            Sprite target = _shipBlue;
            switch (colorName.ToLower())
            {
                case "green":
                    target = _shipGreen != null ? _shipGreen : _shipBlue;
                    break;
                case "orange":
                    target = _shipOrange != null ? _shipOrange : _shipBlue;
                    break;
                case "red":
                    target = _shipRed != null ? _shipRed : _shipBlue;
                    break;
                case "blue":
                default:
                    target = _shipBlue;
                    break;
            }

            if (target == null)
            {
                string path = $"Sprites/Kenney_SpaceShooter/PNG/playerShip1_{colorName.ToLower()}";
                target = FallingDodger.Utils.ResourceAssetLoader.LoadSprite(path);
            }
            if (target != null)
            {
                _spriteRenderer.sprite = target;
            }
        }

        private void Update()
        {
            if (_stats.IsDead || _isInputLocked)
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
        /// WASD 및 방향키 입력 감지 (New Input System & Legacy 동시 지원)
        /// </summary>
        private void ReadInput()
        {
            float h = 0f;
            float v = 0f;

            // 1. New Input System 키보드 체크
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

            // 2. Legacy Input Fallback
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

        private Vector2 _externalForce = Vector2.zero;

        /// <summary>
        /// 블랙홀 중력 인력 등 외부 물리 힘 적용
        /// </summary>
        public void AddExternalForce(Vector2 force)
        {
            _externalForce += force;
        }

        /// <summary>
        /// 이동 속도 적용
        /// </summary>
        private void Move()
        {
            Vector2 direction = new Vector2(_horizontalInput, _verticalInput).normalized;
            _targetVelocity = direction * _stats.MoveSpeed;
            _rb.linearVelocity = _targetVelocity + _externalForce;
            _externalForce = Vector2.zero;
        }

        /// <summary>
        /// 화면 경계 밖으로 나가지 않도록 ScreenBounds 기반 좌표 제한
        /// </summary>
        private void ClampToScreen()
        {
            Vector2 currentPos = _rb.position;
            Vector2 clampedPos = ScreenBounds.ClampPosition(currentPos, _paddingX, _paddingY);

            if (!_allowVerticalMovement)
            {
                // 상하 이동이 비활성화된 경우, 플레이어는 기본 기준선 Y좌표(-3.5f)를 안정적으로 유지
                // 카메라가 보스 인트로 연출 등으로 상단으로 이동하더라도 위로 끌려 올라가지 않음
                clampedPos.y = Mathf.MoveTowards(currentPos.y, _baselineY, 15.0f * Time.fixedDeltaTime);
            }

            if (Mathf.Abs(currentPos.x - clampedPos.x) > 0.01f)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            }

            _rb.position = clampedPos;
        }

        /// <summary>
        /// 위치를 기본 바닥 Y좌표로 즉시 복원
        /// </summary>
        public void SnapToBaseline()
        {
            if (_rb != null)
            {
                _rb.position = new Vector2(_rb.position.x, _baselineY);
                _rb.linearVelocity = Vector2.zero;
            }
        }

        /// <summary>
        /// 좌우 이동 방향에 따른 비행기 뱅킹 연출
        /// </summary>
        private void HandleTilt()
        {
            float targetZRotation = -_horizontalInput * _tiltAngle;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetZRotation);
            transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, Time.deltaTime * _tiltSpeed);
        }
    }
}
