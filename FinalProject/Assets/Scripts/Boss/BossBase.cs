using System;
using System.Collections;
using UnityEngine;
using FallingDodger.Player;
using FallingDodger.Utils;

namespace FallingDodger.Boss
{
    public enum BossState
    {
        Spawning,   // 위에서 서서히 하강 진입
        Active,     // 시그니처 공격 패턴 및 코어 과열 가동
        Dying,      // 과열 100% 도달 후 연쇄 폭발
        Defeated    // 격퇴 완료 및 클리어 호출
    }

    /// <summary>
    /// 모든 스테이지 보스의 기본 추상 클래스
    /// (진입 애니메이션, 코어 과열 게이지, 연쇄 폭발 연출, 보상 골드 정산)
    /// </summary>
    public abstract class BossBase : MonoBehaviour
    {
        [Header("보스 기본 정보")]
        [SerializeField] protected string _bossName = "STAGE BOSS";
        [SerializeField] protected string _bossTitle = "FLAGSHIP";
        [SerializeField] protected float _battleDuration = 20f; // 생존 회피 목표 시간(초)
        [SerializeField] protected int _rewardGold = 300;       // 격파 시 지급 골드

        [Header("진입 및 위치 설정")]
        [SerializeField] protected Vector2 _spawnPosition = new Vector2(0f, 10.5f);
        [SerializeField] protected Vector2 _battlePosition = new Vector2(0f, 4.8f);
        [SerializeField] protected float _introDuration = 2.0f;

        protected BossState _state = BossState.Spawning;
        protected float _timer = 0f;
        protected Coroutine _battleCoroutine;
        protected PlayerController _cachedPlayer;

        protected PlayerController GetPlayer()
        {
            if (_cachedPlayer == null)
            {
                _cachedPlayer = FindAnyObjectByType<PlayerController>();
            }
            return _cachedPlayer;
        }

        public string BossName => _bossName;
        public string BossTitle => _bossTitle;
        public float BattleDuration => _battleDuration;
        public float Timer => _timer;
        public float OverheatRatio => Mathf.Clamp01(_timer / _battleDuration);
        public BossState State => _state;
        public int RewardGold => _rewardGold;

        public event Action<float> OnOverheatChanged;
        public event Action OnBossDefeated;

        protected virtual void Start()
        {
            transform.position = _spawnPosition;
            StartCoroutine(IntroRoutine());
        }

        protected virtual IEnumerator IntroRoutine()
        {
            _state = BossState.Spawning;
            float elapsed = 0f;

            // 1단계: 보스가 상단에서 배틀 포지션으로 하강 진입
            while (elapsed < _introDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / _introDuration);
                transform.position = Vector2.Lerp(_spawnPosition, _battlePosition, t);
                yield return null;
            }

            transform.position = _battlePosition;

            // 보스 경보 사이렌 효과음 재생
            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.BossWarning);
            }

            // 2단계: 카메라 시네마틱 연출 (상단 보스 클로즈업 -> 전장 줌아웃 & 상단 보스/하단 플레이어 대치 구도)
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                player.IsInputLocked = true;
                // 보스전 7.5 줌아웃 화각에 맞춰 플레이어 기준선을 화면 하단 바닥(-5.3f)으로 부드럽게 재배치
                player.SetTargetBaselineY(-5.3f);
            }

            bool cinematicDone = false;
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.PlayBossCinematicIntro(_battlePosition, () => cinematicDone = true);
                while (!cinematicDone)
                {
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(1.0f);
            }

            if (player != null)
            {
                player.IsInputLocked = false;
            }

            _state = BossState.Active;
            _timer = 0f;

            // 3단계: 실시간 공격 패턴 시작
            _battleCoroutine = StartCoroutine(BattleRoutine());
        }

        protected virtual void Update()
        {
            if (_state != BossState.Active) return;

            _timer += Time.deltaTime;
            OnOverheatChanged?.Invoke(OverheatRatio);

            if (_timer >= _battleDuration)
            {
                StartCoroutine(DefeatSequenceRoutine());
            }
        }

        protected abstract IEnumerator BattleRoutine();

        /// <summary>
        /// 과열 100% 도달 시 연쇄 폭발 및 자멸 연출
        /// </summary>
        protected virtual IEnumerator DefeatSequenceRoutine()
        {
            _state = BossState.Dying;

            if (_battleCoroutine != null)
            {
                StopCoroutine(_battleCoroutine);
                _battleCoroutine = null;
            }

            // 카메라 강력 진동 및 보스 점멸 연출
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(2.0f, 0.4f);
            }

            // 보스 초대형 자멸 폭발음 (저주파 굉음 + 크런치 파열음 동시 레이어로 강력한 타격감)
            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.BossExplosion, 1.15f);
                FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.PlayerExplosion, 0.95f);
            }

            // 보스 몸체 스프라이트 붉은색/하얀색 격렬한 깜빡임 + 연쇄 폭발음
            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
            for (int i = 0; i < 8; i++)
            {
                Color flashColor = (i % 2 == 0) ? Color.white : new Color(1f, 0.2f, 0.2f);
                foreach (var r in renderers)
                {
                    if (r != null) r.color = flashColor;
                }

                if (FallingDodger.Audio.AudioManager.Instance != null)
                {
                    if (i == 2 || i == 4)
                    {
                        FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.PlayerExplosion, 0.85f);
                        FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.BossExplosion, 0.9f);
                    }
                    else if (i == 7)
                    {
                        // 최종 격침 대폭발 피날레
                        FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.BossExplosion, 1.2f);
                        FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.PlayerExplosion, 1.15f);
                    }
                }

                yield return new WaitForSeconds(0.15f);
            }

            _state = BossState.Defeated;
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null) player.ResetBaseline();

            OnBossDefeated?.Invoke();

            // 파괴 완료 후 오브젝트 제거
            Destroy(gameObject, 0.2f);
        }

        public virtual void StopBoss()
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null) player.ResetBaseline();

            StopAllCoroutines();
            if (gameObject != null) Destroy(gameObject);
        }

        protected virtual void OnDestroy()
        {
            StopAllCoroutines();
        }
    }
}
