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

        // 임시 보호막(실드) 보유 시 기체를 감싸는 프로시저럴 하얀 반투명 원형 쉴드 비주얼
        private static Sprite _cachedShieldBubbleSprite;
        private static Sprite _cachedSparkSprite;
        private GameObject _shieldVisualObj;
        private SpriteRenderer _shieldVisualSr;
        private float _shieldHitFlashTimer = 0f;
        private const float SHIELD_BASE_SCALE = 0.78f;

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
            EnsureShieldVisual();
            ResetStats();
        }

        private void Update()
        {
            if (_shieldVisualObj == null || !_shieldVisualObj.activeSelf || _shieldVisualSr == null)
                return;

            float pulse = Mathf.Sin(Time.time * 3.5f) * 0.022f;
            float hitBoost = 0f;

            if (_shieldHitFlashTimer > 0f)
            {
                _shieldHitFlashTimer = Mathf.Max(0f, _shieldHitFlashTimer - Time.deltaTime);
                hitBoost = _shieldHitFlashTimer / 0.22f;
            }

            float scale = SHIELD_BASE_SCALE + pulse + (hitBoost * 0.12f);
            _shieldVisualObj.transform.localScale = new Vector3(scale, scale, 1f);

            // 잔여 실드가 많을수록 살짝 더 단단한 불투명도, 피격 시 순간 하얗게 번쩍임
            float strengthRatio = _maxShield > 0 ? Mathf.Clamp01((float)_currentShield / _maxShield) : 1f;
            float alpha = Mathf.Lerp(0.72f, 0.94f, strengthRatio) + (hitBoost * 0.25f);
            _shieldVisualSr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        }

        private void EnsureShieldVisual()
        {
            if (_shieldVisualObj != null) return;

            if (_cachedShieldBubbleSprite == null)
            {
                _cachedShieldBubbleSprite = CreateProceduralShieldBubbleSprite();
            }

            _shieldVisualObj = new GameObject("ShieldBubbleVisual");
            _shieldVisualObj.transform.SetParent(transform, false);
            _shieldVisualObj.transform.localPosition = Vector3.zero;
            _shieldVisualObj.transform.localScale = Vector3.one * SHIELD_BASE_SCALE;

            _shieldVisualSr = _shieldVisualObj.AddComponent<SpriteRenderer>();
            _shieldVisualSr.sprite = _cachedShieldBubbleSprite;
            _shieldVisualSr.sortingOrder = (_spriteRenderer != null ? _spriteRenderer.sortingOrder : 5) + 4;
            _shieldVisualSr.color = new Color(1f, 1f, 1f, 0.88f);
            _shieldVisualObj.SetActive(false);
        }

        private void UpdateShieldVisualVisibility()
        {
            EnsureShieldVisual();
            if (_shieldVisualObj != null)
            {
                _shieldVisualObj.SetActive(_currentShield > 0 && !IsDead);
            }
        }

        /// <summary>
        /// 외부 이미지 에셋 없이 코드로 생성하는 고해상도 반투명 하얀색 원형 보호막 스프라이트 (최초 1회 캐싱)
        /// </summary>
        private static Sprite CreateProceduralShieldBubbleSprite()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    if (r >= 1.0f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // 테두리 링 없이 부드럽고 균일한 반투명 하얀 원형 막 (외곽만 살짝 안티앨리어싱 페이드)
                    float domeAlpha = 0.24f + 0.14f * Mathf.Pow(Mathf.Clamp01(r / 0.90f), 2.0f);
                    float edgeFade = r > 0.86f ? Mathf.Clamp01((1.0f - r) / 0.14f) : 1.0f;

                    float finalAlpha = Mathf.Clamp01(domeAlpha * edgeFade);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, finalAlpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }

        /// <summary>
        /// 게임 시작 및 재시작 시 스탯 초기화
        /// </summary>
        public void ResetStats()
        {
            _currentHealth = _maxHealth;
            _currentShield = _maxShield;
            _isInvincible = false;
            _shieldHitFlashTimer = 0f;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.enabled = true;
                Color color = _spriteRenderer.color;
                color.a = 1f;
                _spriteRenderer.color = color;
            }
            UpdateShieldVisualVisibility();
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

            UpdateShieldVisualVisibility();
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
                if (FallingDodger.Audio.AudioManager.Instance != null)
                {
                    FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.UIClick, 1.0f);
                }
                StartCoroutine(DodgeGraceRoutine());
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

                _shieldHitFlashTimer = 0.22f;
                UpdateShieldVisualVisibility();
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
            UpdateShieldVisualVisibility();

            if (_spriteRenderer != null)
            {
                _spriteRenderer.enabled = false;
            }

            if (FallingDodger.Utils.CameraShake.Instance != null)
            {
                FallingDodger.Utils.CameraShake.Instance.Shake(0.32f, 0.42f);
            }
            SpawnDeathExplosionVFX();

            OnPlayerDied?.Invoke();
            Debug.Log("[PlayerStats] 플레이어 사망!");
        }

        /// <summary>
        /// 회피(DODGE) 성공 시 연속 프레임 피격(레이저 등) 방지용 0.25초 짧은 회피 유예 무적
        /// </summary>
        private IEnumerator DodgeGraceRoutine()
        {
            _isInvincible = true;
            if (_spriteRenderer != null)
            {
                Color orig = _spriteRenderer.color;
                _spriteRenderer.color = new Color(1f, 0.55f, 0.55f, 0.72f);
                yield return new WaitForSeconds(0.25f);
                if (!IsDead && _spriteRenderer != null)
                {
                    _spriteRenderer.color = new Color(orig.r, orig.g, orig.b, 1f);
                }
            }
            else
            {
                yield return new WaitForSeconds(0.25f);
            }
            _isInvincible = false;
        }

        /// <summary>
        /// 플레이어 기체 격추 시 프로시저럴 파편·충격파 폭발 연출 생성 (외부 에셋 불필요)
        /// </summary>
        private void SpawnDeathExplosionVFX()
        {
            if (_cachedSparkSprite == null)
            {
                _cachedSparkSprite = CreateProceduralSparkSprite();
            }

            GameObject fxRoot = new GameObject("PlayerDeathExplosionVFX");
            fxRoot.transform.position = transform.position;
            PlayerDeathExplosionEffect fx = fxRoot.AddComponent<PlayerDeathExplosionEffect>();
            fx.Launch(_cachedSparkSprite, _cachedShieldBubbleSprite);
        }

        private static Sprite CreateProceduralSparkSprite()
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = r < 1f ? Mathf.Pow(1f - r, 1.8f) : 0f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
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

    /// <summary>
    /// 플레이어 사망 시 자가 소멸하는 경량 프로시저럴 폭발 이펙트 (14개 파편 + 충격파 링)
    /// </summary>
    internal class PlayerDeathExplosionEffect : MonoBehaviour
    {
        private readonly Transform[] _sparks = new Transform[14];
        private readonly SpriteRenderer[] _sparkSrs = new SpriteRenderer[14];
        private readonly Vector2[] _velocities = new Vector2[14];
        private SpriteRenderer _ringSr;
        private Transform _ringTr;
        private float _elapsed = 0f;
        private const float DURATION = 0.65f;

        public void Launch(Sprite sparkSprite, Sprite ringSprite)
        {
            Color[] palette =
            {
                new Color(1f, 0.95f, 0.7f, 1f),
                new Color(1f, 0.55f, 0.15f, 1f),
                new Color(1f, 0.25f, 0.2f, 1f)
            };

            for (int i = 0; i < _sparks.Length; i++)
            {
                GameObject p = new GameObject($"Spark_{i}");
                p.transform.SetParent(transform, false);
                float angle = (360f / _sparks.Length) * i + UnityEngine.Random.Range(-14f, 14f);
                float speed = UnityEngine.Random.Range(2.4f, 6.2f);
                float rad = angle * Mathf.Deg2Rad;
                _velocities[i] = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * speed;

                float s = UnityEngine.Random.Range(0.28f, 0.62f);
                p.transform.localScale = Vector3.one * s;

                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = sparkSprite;
                sr.sortingOrder = 18;
                sr.color = palette[i % palette.Length];

                _sparks[i] = p.transform;
                _sparkSrs[i] = sr;
            }

            if (ringSprite != null)
            {
                GameObject ring = new GameObject("ShockwaveRing");
                ring.transform.SetParent(transform, false);
                ring.transform.localScale = Vector3.one * 0.25f;
                _ringSr = ring.AddComponent<SpriteRenderer>();
                _ringSr.sprite = ringSprite;
                _ringSr.sortingOrder = 17;
                _ringSr.color = new Color(1f, 0.5f, 0.25f, 0.9f);
                _ringTr = ring.transform;
            }
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / DURATION);

            for (int i = 0; i < _sparks.Length; i++)
            {
                if (_sparks[i] == null) continue;
                _sparks[i].localPosition += (Vector3)(_velocities[i] * Time.unscaledDeltaTime * (1f - t * 0.65f));
                Color c = _sparkSrs[i].color;
                c.a = 1f - t;
                _sparkSrs[i].color = c;
            }

            if (_ringTr != null && _ringSr != null)
            {
                float ringScale = Mathf.Lerp(0.25f, 2.1f, 1f - Mathf.Pow(1f - t, 2f));
                _ringTr.localScale = Vector3.one * ringScale;
                _ringSr.color = new Color(1f, 0.45f, 0.2f, (1f - t) * 0.85f);
            }

            if (_elapsed >= DURATION)
            {
                Destroy(gameObject);
            }
        }
    }
}
