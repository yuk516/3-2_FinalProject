using System;
using System.Collections;
using UnityEngine;

namespace FallingDodger.Player
{
    /// <summary>
    /// 플레이어의 체력, 임시 실드, 이동속도, 회피율, 무적 시간, 골드 배율 등 핵심 스탯을 총괄 관리하는 컴포넌트
    /// (기말 프로젝트 설정 문서의 인크리멘탈 상점 업그레이드 항목과 100% 연동됩니다)
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        [Header("기본 스탯")]
        [Tooltip("최대 체력 (하트 개수)")]
        [SerializeField] private int _maxHealth = 3;

        [Tooltip("이동 속도 (유닛/초)")]
        [SerializeField] private float _moveSpeed = 8.0f;

        [Tooltip("피격 시 무적 지속 시간 (초)")]
        [SerializeField] private float _invincibilityDuration = 1.5f;

        [Header("인크리멘탈 강화 스탯")]
        [Tooltip("임시 체력(실드): 피격 시 본체 체력 대신 먼저 차감")]
        [SerializeField] private int _maxShield = 0;

        [Tooltip("회피율 (0~100%): 피격을 확률적으로 완전 무효화")]
        [Range(0f, 0.8f)]
        [SerializeField] private float _dodgeChance = 0f;

        [Tooltip("골드 획득 배율")]
        [SerializeField] private float _goldMultiplier = 1.0f;

        [Header("시각 연출")]
        [Tooltip("무적 상태 시 깜빡임 주기")]
        [SerializeField] private float _flashInterval = 0.1f;

        private int _currentHealth;
        private int _currentShield;
        private bool _isInvincible = false;
        private SpriteRenderer _spriteRenderer;

        // 이벤트
        public event Action<int, int> OnHealthChanged; // (현재체력, 최대체력)
        public event Action<int, int> OnShieldChanged; // (현재실드, 최대실드)
        public event Action OnPlayerDamaged;
        public event Action OnPlayerDodged;
        public event Action OnPlayerDied;
        public event Action<bool> OnInvincibilityChanged; // (무적 여부)

        public int MaxHealth => _maxHealth;
        public int CurrentHealth => _currentHealth;
        public int MaxShield => _maxShield;
        public int CurrentShield => _currentShield;
        public float MoveSpeed => _moveSpeed;
        public float InvincibilityDuration => _invincibilityDuration;
        public float DodgeChance => _dodgeChance;
        public float GoldMultiplier => _goldMultiplier;
        public bool IsInvincible => _isInvincible;
        public bool IsDead => _currentHealth <= 0;

        private void Awake()
        {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            ResetStats();
        }

        /// <summary>
        /// 게임 시작 및 재시작 시 스탯 초기화
        /// </summary>
        public void ResetStats()
        {
            _currentHealth = _maxHealth;
            _currentShield = _maxShield;
            _isInvincible = false;
            if (_spriteRenderer != null)
            {
                Color color = _spriteRenderer.color;
                color.a = 1f;
                _spriteRenderer.color = color;
            }
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
            OnShieldChanged?.Invoke(_currentShield, _maxShield);
        }

        /// <summary>
        /// 상점 업그레이드 수치 반영용 메서드
        /// </summary>
        public void ApplyUpgradeStats(int maxHealth, float moveSpeed, float invincibilityDuration, int maxShield, float dodgeChance, float goldMultiplier)
        {
            _maxHealth = Mathf.Max(1, maxHealth);
            _moveSpeed = Mathf.Max(1f, moveSpeed);
            _invincibilityDuration = Mathf.Max(0.2f, invincibilityDuration);
            _maxShield = Mathf.Max(0, maxShield);
            _dodgeChance = Mathf.Clamp(dodgeChance, 0f, 0.8f);
            _goldMultiplier = Mathf.Max(1.0f, goldMultiplier);

            if (_currentHealth > _maxHealth) _currentHealth = _maxHealth;
            _currentShield = _maxShield;

            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
            OnShieldChanged?.Invoke(_currentShield, _maxShield);
        }

        /// <summary>
        /// 데미지 피격 처리 (회피율 및 임시 실드 우선 차감)
        /// </summary>
        public bool TakeDamage(int damage = 1)
        {
            if (_isInvincible || IsDead)
            {
                return false;
            }

            // 1. 회피율(Dodge Chance) 판정
            if (_dodgeChance > 0f && UnityEngine.Random.value < _dodgeChance)
            {
                OnPlayerDodged?.Invoke();
                Debug.Log("[PlayerStats] 피격 회피 성공! (DODGE)");
                return false;
            }

            // 2. 임시 실드(Shield) 우선 차감
            if (_currentShield > 0)
            {
                _currentShield -= damage;
                if (_currentShield <= 0)
                {
                    _currentShield = 0;
                    if (FallingDodger.Audio.AudioManager.Instance != null)
                        FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.PlayerShieldBreak);
                }
                else
                {
                    if (FallingDodger.Audio.AudioManager.Instance != null)
                        FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.PlayerShieldHit);
                }

                OnShieldChanged?.Invoke(_currentShield, _maxShield);
                OnPlayerDamaged?.Invoke();
                StartCoroutine(InvincibilityRoutine());
                Debug.Log($"[PlayerStats] 실드 흡수! 남은 실드: {_currentShield}");
                return true;
            }

            // 3. 본체 체력 차감
            _currentHealth -= damage;
            if (_currentHealth < 0) _currentHealth = 0;

            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
            OnPlayerDamaged?.Invoke();

            if (_currentHealth <= 0)
            {
                if (FallingDodger.Audio.AudioManager.Instance != null)
                {
                    FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.PlayerExplosion, 1.2f);
                    FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.GameOver, 1.0f);
                }
                Die();
            }
            else
            {
                if (FallingDodger.Audio.AudioManager.Instance != null)
                {
                    // 금속 충돌음 + 묵직한 타격 크런치 레이어로 선명하고 큰 피격음 구현
                    FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.PlayerHit, 1.15f);
                    FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.PlayerExplosion, 0.45f);
                }

                StartCoroutine(InvincibilityRoutine());
            }

            return true;
        }

        /// <summary>
        /// 체력 회복
        /// </summary>
        public void Heal(int amount)
        {
            if (IsDead) return;

            _currentHealth = Mathf.Min(_currentHealth + amount, _maxHealth);
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        private void Die()
        {
            StopAllCoroutines();
            _isInvincible = false;
            OnPlayerDied?.Invoke();
            Debug.Log("[PlayerStats] 플레이어 사망!");
        }

        /// <summary>
        /// 피격 시 무적 및 스프라이트 깜빡임 코루틴
        /// </summary>
        private IEnumerator InvincibilityRoutine()
        {
            _isInvincible = true;
            OnInvincibilityChanged?.Invoke(true);

            float elapsed = 0f;

            while (elapsed < _invincibilityDuration)
            {
                if (_spriteRenderer != null)
                {
                    Color c = _spriteRenderer.color;
                    c.a = c.a > 0.5f ? 0.3f : 1.0f;
                    _spriteRenderer.color = c;
                }

                yield return new WaitForSeconds(_flashInterval);
                elapsed += _flashInterval;
            }

            if (_spriteRenderer != null)
            {
                Color c = _spriteRenderer.color;
                c.a = 1.0f;
                _spriteRenderer.color = c;
            }

            _isInvincible = false;
            OnInvincibilityChanged?.Invoke(false);
        }
    }
}
