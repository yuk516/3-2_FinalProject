using System.Collections;
using UnityEngine;
using FallingDodger.Player;
using FallingDodger.Utils;

namespace FallingDodger.Hazards
{
    /// <summary>
    /// [3단계 레벨 기믹] 소형 중력 왜곡 블랙홀 (Gravity Hazard)
    /// - 전장 전체에 걸친 강력한 횡방향 중력 흡인 (초당 4.0~7.0m/s): 가만히 있으면 블랙홀로 끌려감
    /// - 주기적 중력 파동 펄스 링 방출 및 시각적 왜곡 소용돌이 연출
    /// - 중심부 인근 접근 시 시공간 분쇄 데미지
    /// </summary>
    public class GravityHazard : MonoBehaviour
    {
        [Header("블랙홀 스프라이트 리소스")]
        [SerializeField] private Sprite _coreSprite;
        [SerializeField] private Sprite _vortexSprite;
        [SerializeField] private Sprite _particleSprite;
        [SerializeField] private Sprite _waveSprite;

        [Header("중력장 파라미터")]
        [SerializeField] private float _maxPullForce = 7.0f;
        [SerializeField] private float _minPullForce = 4.0f;
        [SerializeField] private float _lifeDuration = 8.5f;

        private Transform _vortexRing;
        private Transform _coreTransform;
        private CircleCollider2D _collider;
        private PlayerController _player;
        private bool _isCollapsing = false;

        private void Awake()
        {
            tag = "Obstacle";
            LoadSprites();
            BuildVisuals();

            _collider = gameObject.AddComponent<CircleCollider2D>();
            _collider.isTrigger = true;
            _collider.radius = 1.1f;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController>();
            StartCoroutine(GravityHazardRoutine());
            StartCoroutine(GravityWavePulseRoutine());
        }

        private void LoadSprites()
        {
#if UNITY_EDITOR
            if (_coreSprite == null)
                _coreSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserBlue08.png");
            if (_vortexSprite == null)
                _vortexSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/shield3.png");
            if (_particleSprite == null)
                _particleSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/star1.png");
            if (_waveSprite == null)
                _waveSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/shield1.png")
                              ?? _vortexSprite;
#endif
        }

        private Sprite LoadSpriteSafe(string path)
        {
#if UNITY_EDITOR
            Sprite s = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s != null) return s;

            Object[] all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
            if (all != null)
            {
                foreach (var obj in all)
                {
                    if (obj is Sprite sp) return sp;
                }
            }
#endif
            return null;
        }

        private void BuildVisuals()
        {
            // 1. 블랙홀 코어 (암자색/심홍빛 구체)
            GameObject core = new GameObject("BlackHole_Core");
            core.transform.SetParent(transform, false);
            core.transform.localScale = Vector3.one * 1.5f;
            SpriteRenderer coreSr = core.AddComponent<SpriteRenderer>();
            coreSr.sprite = _coreSprite;
            coreSr.sortingOrder = 7;
            coreSr.color = new Color(0.2f, 0.04f, 0.32f, 0.98f);
            _coreTransform = core.transform;

            // 2. 소용돌이 왜곡 링 (외부 고속 회전)
            if (_vortexSprite != null)
            {
                GameObject vortex = new GameObject("Vortex_Ring");
                vortex.transform.SetParent(transform, false);
                vortex.transform.localScale = Vector3.one * 2.5f;
                SpriteRenderer vortexSr = vortex.AddComponent<SpriteRenderer>();
                vortexSr.sprite = _vortexSprite;
                vortexSr.sortingOrder = 6;
                vortexSr.color = new Color(0.85f, 0.2f, 1f, 0.75f);
                _vortexRing = vortex.transform;
            }

            // 3. 내부로 빨려 들어가는 궤도 파티클 4기
            if (_particleSprite != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    GameObject p = new GameObject($"Particle_{i}");
                    p.transform.SetParent(transform, false);
                    float ang = i * 90f * Mathf.Deg2Rad;
                    p.transform.localPosition = new Vector3(Mathf.Cos(ang) * 1.6f, Mathf.Sin(ang) * 1.6f, 0f);
                    p.transform.localScale = Vector3.one * 0.45f;
                    SpriteRenderer pSr = p.AddComponent<SpriteRenderer>();
                    pSr.sprite = _particleSprite;
                    pSr.sortingOrder = 8;
                    pSr.color = new Color(1f, 0.4f, 0.85f, 0.9f);
                }
            }
        }

        private void Update()
        {
            if (_vortexRing != null)
            {
                _vortexRing.Rotate(0, 0, -220f * Time.deltaTime);
                float pulse = 2.4f + 0.3f * Mathf.Sin(Time.time * 7f);
                _vortexRing.localScale = new Vector3(pulse, pulse, 1f);
            }

            if (_coreTransform != null)
            {
                float corePulse = 1.5f + 0.15f * Mathf.Sin(Time.time * 9f);
                _coreTransform.localScale = new Vector3(corePulse, corePulse, 1f);
            }
        }

        /// <summary>
        /// 물리 FixedUpdate에서 전장에 강력한 횡방향 중력 흡인력 전달
        /// </summary>
        private void FixedUpdate()
        {
            if (_isCollapsing) return;

            if (_player == null)
            {
                _player = FindAnyObjectByType<PlayerController>();
                if (_player == null) return;
            }

            // 플레이어와의 X축 거리 계산
            float dx = transform.position.x - _player.transform.position.x;
            float horizontalDist = Mathf.Abs(dx);

            // 전장 어디에 있든 블랙홀 방향으로 강한 횡방향 끌림 발생
            float pullDirX = Mathf.Sign(dx);
            float pullStrength = Mathf.Lerp(_maxPullForce, _minPullForce, Mathf.Clamp01(horizontalDist / 8.5f));

            // 플레이어에게 외부 물리 힘 주입 (반대 방향으로 계속 부스터를 밟아야만 탈출 가능!)
            _player.AddExternalForce(new Vector2(pullDirX * pullStrength, 0f));
        }

        /// <summary>
        /// 1.8초마다 시각적 중력 충격파 링 방출
        /// </summary>
        private IEnumerator GravityWavePulseRoutine()
        {
            while (!_isCollapsing)
            {
                yield return new WaitForSeconds(1.8f);
                if (_isCollapsing) yield break;

                StartCoroutine(EmitWaveRoutine());
            }
        }

        private IEnumerator EmitWaveRoutine()
        {
            GameObject wave = new GameObject("Gravity_PulseWave");
            wave.transform.position = transform.position;
            wave.transform.localScale = Vector3.one * 0.8f;

            SpriteRenderer sr = wave.AddComponent<SpriteRenderer>();
            sr.sprite = _waveSprite ?? _vortexSprite;
            sr.sortingOrder = 5;
            Color initColor = new Color(0.9f, 0.3f, 1f, 0.75f);
            sr.color = initColor;

            float elapsed = 0f;
            float duration = 1.0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                wave.transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 5.0f, t);
                sr.color = Color.Lerp(initColor, new Color(initColor.r, initColor.g, initColor.b, 0f), t);
                yield return null;
            }

            Destroy(wave);
        }

        private IEnumerator GravityHazardRoutine()
        {
            transform.localScale = Vector3.zero;

            // 1. 탄생 팽창 (1.0초)
            float elapsed = 0f;
            while (elapsed < 1.0f)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, elapsed / 1.0f);
                yield return null;
            }

            // 2. 안정 유지
            yield return new WaitForSeconds(_lifeDuration);

            // 3. 붕괴 축소
            _isCollapsing = true;
            elapsed = 0f;
            while (elapsed < 0.7f)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.one * Mathf.Lerp(1f, 0f, elapsed / 0.7f);
                yield return null;
            }

            Destroy(gameObject);
        }

        private void OnTriggerStay2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                PlayerStats stats = collision.GetComponent<PlayerStats>() ?? collision.GetComponentInParent<PlayerStats>();
                if (stats != null)
                {
                    stats.TakeDamage(1);
                }
            }
        }
    }
}
