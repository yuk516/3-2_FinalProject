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
        public static CameraShake Instance { get; private set; }

        private Vector3 _originalPos;
        private Coroutine _shakeCoroutine;
        private Camera _targetCamera;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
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
    }
}
