using System.Collections;
using UnityEngine;
using FallingDodger.Player;

namespace FallingDodger.Utils
{
    /// <summary>
    /// 외부 플러그인 의존성 없이 순수 코루틴으로 동작하는 카메라 셰이크(Camera Shake) 연출 컴포넌트
    /// (DOTween 에셋이 임포트되지 않아도 100% 안전하게 동작)
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        private static CameraShake _instance;
        public static CameraShake Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<CameraShake>();
                    if (_instance == null && Camera.main != null)
                    {
                        _instance = Camera.main.gameObject.AddComponent<CameraShake>();
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        private Vector3 _originalPos;
        private Coroutine _shakeCoroutine;
        private Coroutine _zoomCoroutine;
        private Camera _targetCamera;
        private float _defaultOrthographicSize = 5.0f;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            InitCamera();
        }

        private void InitCamera()
        {
            if (_targetCamera == null)
            {
                _targetCamera = GetComponent<Camera>();
                if (_targetCamera == null) _targetCamera = Camera.main;
            }

            if (_targetCamera != null)
            {
                _originalPos = _targetCamera.transform.localPosition;
            }
            else
            {
                _originalPos = transform.localPosition;
            }
        }

        private void OnEnable()
        {
            StartCoroutine(SubscribePlayerStatsRoutine());
        }

        private IEnumerator SubscribePlayerStatsRoutine()
        {
            PlayerStats stats = null;
            while (stats == null)
            {
                stats = FindAnyObjectByType<PlayerStats>();
                if (stats != null) break;
                yield return null;
            }

            stats.OnPlayerDamaged -= TriggerHitShake;
            stats.OnPlayerDamaged += TriggerHitShake;
        }

        private void OnDisable()
        {
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            if (stats != null)
            {
                stats.OnPlayerDamaged -= TriggerHitShake;
            }
        }

        public void TriggerHitShake()
        {
            Shake(duration: 0.35f, magnitude: 0.45f);
        }

        public void Shake(float duration = 0.35f, float magnitude = 0.45f)
        {
            InitCamera();
            Transform camTransform = _targetCamera != null ? _targetCamera.transform : transform;

            if (_shakeCoroutine != null)
            {
                StopCoroutine(_shakeCoroutine);
                camTransform.localPosition = _originalPos;
            }

            _shakeCoroutine = StartCoroutine(ShakeRoutine(camTransform, duration, magnitude));
        }

        private IEnumerator ShakeRoutine(Transform camTransform, float duration, float magnitude)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float x = Random.Range(-1f, 1f) * magnitude;
                float y = Random.Range(-1f, 1f) * magnitude;

                camTransform.localPosition = new Vector3(_originalPos.x + x, _originalPos.y + y, _originalPos.z);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            camTransform.localPosition = _originalPos;
            _shakeCoroutine = null;
        }

        /// <summary>
        /// [보스 인트로 시네마틱 연출]
        /// 1) 카메라가 상단으로 부드럽게 팬(Pan Up)하며 보스를 화면 중앙에 클로즈업(4.6f)
        /// 2) 0.8초간 보스 외형 및 코어/추진기 감상 (미세 진동)
        /// 3) 카메라가 전장 중앙(Y=0)으로 팬(Pan Down)하며 화각을 5.0 -> 7.5로 줌아웃 (상단 보스, 하단 플레이어 1:1 대치 구도)
        /// 4) 완료 후 실시간 전투 개시 콜백 호출
        /// </summary>
        public void PlayBossCinematicIntro(Vector3 bossFocusPos, System.Action onComplete = null)
        {
            InitCamera();
            if (_targetCamera == null)
            {
                onComplete?.Invoke();
                return;
            }

            if (_zoomCoroutine != null) StopCoroutine(_zoomCoroutine);
            _zoomCoroutine = StartCoroutine(BossCinematicRoutine(bossFocusPos, onComplete));
        }

        private IEnumerator BossCinematicRoutine(Vector3 bossFocusPos, System.Action onComplete)
        {
            Transform camTransform = _targetCamera.transform;
            Vector3 centerPos = new Vector3(_originalPos.x, _originalPos.y, _originalPos.z);
            Vector3 bossPanPos = new Vector3(_originalPos.x, Mathf.Min(bossFocusPos.y - 0.5f, 4.2f), _originalPos.z);

            float initialSize = _defaultOrthographicSize;
            float closeUpSize = 4.6f;
            float battleArenaSize = 7.5f;

            // 1단계: 카메라가 상단으로 팬(Pan Up)하며 보스를 화면 중앙에 클로즈업 (1.1초)
            float elapsed = 0f;
            float panUpDuration = 1.1f;
            while (elapsed < panUpDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / panUpDuration);
                camTransform.localPosition = Vector3.Lerp(centerPos, bossPanPos, t);
                _targetCamera.orthographicSize = Mathf.Lerp(initialSize, closeUpSize, t);
                yield return null;
            }

            // 보스 정면 쇼케이스 감상 (0.8초) + 미세한 위압감 진동
            Shake(duration: 0.8f, magnitude: 0.08f);
            yield return new WaitForSecondsRealtime(0.8f);

            // 2단계: 카메라가 중앙(Y=0)으로 팬(Pan Down)하며 화각을 7.5로 대폭 줌아웃 (1.3초)
            // 상단: 보스, 하단: 플레이어, 중앙: 광활한 회피 전장이 완성됨!
            elapsed = 0f;
            float panDownDuration = 1.3f;
            while (elapsed < panDownDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / panDownDuration);
                camTransform.localPosition = Vector3.Lerp(bossPanPos, centerPos, t);
                _targetCamera.orthographicSize = Mathf.Lerp(closeUpSize, battleArenaSize, t);
                yield return null;
            }

            camTransform.localPosition = centerPos;
            _targetCamera.orthographicSize = battleArenaSize;
            _zoomCoroutine = null;

            // 3단계: 인트로 완료 -> 실시간 보스전 탄막 개시!
            onComplete?.Invoke();
        }

        /// <summary>
        /// 보스전 진입/종료 시 카메라 시야(Orthographic Size)를 부드럽게 줌인/줌아웃
        /// (기본 5.0f -> 보스전 7.2f 확대)
        /// </summary>
        public void SmoothZoom(float targetSize, float duration = 1.5f)
        {
            InitCamera();
            if (_targetCamera == null) return;

            if (_zoomCoroutine != null)
            {
                StopCoroutine(_zoomCoroutine);
            }
            _zoomCoroutine = StartCoroutine(ZoomRoutine(targetSize, duration));
        }

        public void ResetCameraZoom(float duration = 1.0f)
        {
            SmoothZoom(_defaultOrthographicSize, duration);
        }

        private IEnumerator ZoomRoutine(float targetSize, float duration)
        {
            float startSize = _targetCamera.orthographicSize;
            Vector3 startPos = _targetCamera.transform.localPosition;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                _targetCamera.orthographicSize = Mathf.Lerp(startSize, targetSize, t);
                _targetCamera.transform.localPosition = Vector3.Lerp(startPos, _originalPos, t);
                yield return null;
            }

            _targetCamera.orthographicSize = targetSize;
            _targetCamera.transform.localPosition = _originalPos;
            _zoomCoroutine = null;
        }
    }
}
