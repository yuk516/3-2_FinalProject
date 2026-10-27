using System;
using System.Collections;
using UnityEngine;

namespace FallingDodger.Player
{
    /// <summary>
    /// 플레이어의 체력, 속도, 무적 시간 등 핵심 스탯을 관리하는 컴포넌트
    /// (향후 인크리멘탈 상점의 업그레이드 수치와 실시간 연동됩니다)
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

        [Header("시각 연출")]
        [Tooltip("무적 상태 시 깜빡임 주기")]
        [SerializeField] private float _flashInterval = 0.1f;

        private int _currentHealth;
        private bool _isInvincible = false;
        private SpriteRenderer _spriteRenderer;

        // 이벤트
        public event Action<int, int> OnHealthChanged; // (현재체력, 최대체력)
        public event Action OnPlayerDamaged;
        public event Action OnPlayerDied;
        public event Action<bool> OnInvincibilityChanged; // (무적 여부)

        public int MaxHealth => _maxHealth;
        public int CurrentHealth => _currentHealth;
        public float MoveSpeed => _moveSpeed;
        public float InvincibilityDuration => _invincibilityDuration;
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
            _isInvincible = false;
            if (_spriteRenderer != null)
            {
                Color color = _spriteRenderer.color;
                color.a = 1f;
                _spriteRenderer.color = color;
            }
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        /// <summary>
        /// 상점 업그레이드 수치 반영용 메서드
        /// </summary>
        public void ApplyUpgradeStats(int maxHealth, float moveSpeed, float invincibilityDuration)
        {
            _maxHealth = Mathf.Max(1, maxHealth);
            _moveSpeed = Mathf.Max(1f, moveSpeed);
            _invincibilityDuration = Mathf.Max(0.2f, invincibilityDuration);

            // 현재 체력이 최대 체력을 초과하지 않도록 보정
            if (_currentHealth > _maxHealth)
            {
                _currentHealth = _maxHealth;
            }
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        /// <summary>
        /// 데미지 피격 처리
        /// </summary>
        public bool TakeDamage(int damage = 1)
        {
            if (_isInvincible || IsDead)
            {
                return false;
            }

            _currentHealth -= damage;
            if (_currentHealth < 0) _currentHealth = 0;

            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
            OnPlayerDamaged?.Invoke();

            if (_currentHealth <= 0)
            {
                Die();
            }
            else
            {
                StartCoroutine(InvincibilityRoutine());
            }

            return true;
        }

        /// <summary>
        /// 체력 회복 처리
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
            Color originalColor = _spriteRenderer != null ? _spriteRenderer.color : Color.white;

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
