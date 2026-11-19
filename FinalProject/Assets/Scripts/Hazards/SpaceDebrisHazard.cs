using System.Collections;
using UnityEngine;
using FallingDodger.Obstacles;
using FallingDodger.Player;
using FallingDodger.Utils;

namespace FallingDodger.Hazards
{
    /// <summary>
    /// [2단계 레벨 기믹] 순항형 외계 대형 순양함 잔해 요새 (Space Debris)
    /// - Y=0.85 고도 침투 및 X: -3.6 ~ +3.6 좌우 왕복 순항
    /// - 묵직한 거대 전함의 무중력 표류 틸팅 연출 (Listing in Zero-G)
    /// - 노출된 융합로 코어와 트윈 중입자 레일건 포탑 장착
    /// - 3초마다 선체/코어 경고 점멸 후 하향 3방향 고에너지 플라즈마 레이저탄(Neon Laser Bolts) 발사
    /// </summary>
    public class SpaceDebrisHazard : MonoBehaviour
    {
        [Header("잔해 스프라이트 리소스")]
        [SerializeField] private Sprite _hullSprite;
        [SerializeField] private Sprite _turretBaseSprite;
        [SerializeField] private Sprite _cannonSprite;
        [SerializeField] private Sprite _wingSprite;
        [SerializeField] private Sprite _scratchSprite;
        [SerializeField] private Sprite _coreGlowSprite;
        [SerializeField] private Sprite _fireSprite;
        [SerializeField] private Sprite _laserBoltSprite;

        [Header("동작 파라미터")]
        [SerializeField] private float _targetY = 0.85f;
        [SerializeField] private float _swayRange = 3.6f;
        [SerializeField] private float _swaySpeed = 0.9f;
        [SerializeField] private float _lifeDuration = 12.5f;

        private GameObject _visualObj;
        private SpriteRenderer _hullSr;
        private SpriteRenderer _coreSr;
        private Transform _fire1Transform;
        private Transform _fire2Transform;
        private CircleCollider2D _collider;
        private bool _isExiting = false;

        private void Awake()
        {
            tag = "Obstacle";
            LoadSprites();
            BuildVisuals();

            _collider = gameObject.AddComponent<CircleCollider2D>();
            _collider.isTrigger = true;
            _collider.radius = 1.5f;
        }

        private void Start()
        {
            StartCoroutine(DebrisLifecycleRoutine());
            StartCoroutine(PlasmaBurstRoutine());
        }

        private void LoadSprites()
        {
#if UNITY_EDITOR
            if (_hullSprite == null)
                _hullSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Enemies/enemyBlack4.png");
            if (_turretBaseSprite == null)
                _turretBaseSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Parts/turretBase_big.png");
            if (_cannonSprite == null)
                _cannonSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Parts/gun09.png");
            if (_wingSprite == null)
                _wingSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Parts/wingRed_4.png");
            if (_scratchSprite == null)
                _scratchSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Parts/scratch2.png");
            if (_coreGlowSprite == null)
                _coreGlowSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed08.png");
            if (_fireSprite == null)
                _fireSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/fire01.png");
            if (_laserBoltSprite == null)
                _laserBoltSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed02.png")
                                   ?? LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed01.png");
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
            _visualObj = new GameObject("Debris_Visual");
            _visualObj.transform.SetParent(transform, false);

            // 1. 대형 외계 주력함 파괴 선체 (Heavy Dreadnought Hull, 2.5x 스케일)
            GameObject hull = new GameObject("Hull");
            hull.transform.SetParent(_visualObj.transform, false);
            hull.transform.localScale = Vector3.one * 2.5f;
            hull.transform.localRotation = Quaternion.Euler(0, 0, 180f); // 하향 지향
            _hullSr = hull.AddComponent<SpriteRenderer>();
            _hullSr.sprite = _hullSprite;
            _hullSr.sortingOrder = 6;
            _hullSr.color = new Color(0.6f, 0.62f, 0.68f); // 묵직한 건메탈 다크 그레이

            // 2. 중앙 요새형 포탑 베이스 (Fortress Battery Hub)
            if (_turretBaseSprite != null)
            {
                GameObject hub = new GameObject("FortressHub");
                hub.transform.SetParent(_visualObj.transform, false);
                hub.transform.localPosition = new Vector3(0f, -0.1f, 0f);
                hub.transform.localScale = Vector3.one * 1.5f;
                SpriteRenderer hubSr = hub.AddComponent<SpriteRenderer>();
                hubSr.sprite = _turretBaseSprite;
                hubSr.sortingOrder = 7;
                hubSr.color = new Color(0.42f, 0.44f, 0.5f);
            }

            // 3. 하향 트윈 중입자 레일건 주포 (Twin Heavy Particle Cannons)
            if (_cannonSprite != null)
            {
                // 좌측 주포
                GameObject gunL = new GameObject("HeavyGun_L");
                gunL.transform.SetParent(_visualObj.transform, false);
                gunL.transform.localPosition = new Vector3(-0.65f, -0.55f, 0f);
                gunL.transform.localScale = Vector3.one * 1.35f;
                gunL.transform.localRotation = Quaternion.Euler(0, 0, 180f);
                SpriteRenderer gunSrL = gunL.AddComponent<SpriteRenderer>();
                gunSrL.sprite = _cannonSprite;
                gunSrL.sortingOrder = 8;
                gunSrL.color = new Color(0.85f, 0.85f, 0.9f);

                // 우측 주포
                GameObject gunR = new GameObject("HeavyGun_R");
                gunR.transform.SetParent(_visualObj.transform, false);
                gunR.transform.localPosition = new Vector3(0.65f, -0.55f, 0f);
                gunR.transform.localScale = Vector3.one * 1.35f;
                gunR.transform.localRotation = Quaternion.Euler(0, 0, 180f);
                SpriteRenderer gunSrR = gunR.AddComponent<SpriteRenderer>();
                gunSrR.sprite = _cannonSprite;
                gunSrR.sortingOrder = 8;
                gunSrR.color = new Color(0.85f, 0.85f, 0.9f);
            }

            // 4. 측면 파열된 잔해 장갑 날개 (Severed Armor Wing)
            if (_wingSprite != null)
            {
                GameObject wing = new GameObject("SeveredWing");
                wing.transform.SetParent(_visualObj.transform, false);
                wing.transform.localPosition = new Vector3(-1.35f, 0.25f, 0f);
                wing.transform.localScale = Vector3.one * 1.3f;
                wing.transform.localRotation = Quaternion.Euler(0, 0, 32f);
                SpriteRenderer wingSr = wing.AddComponent<SpriteRenderer>();
                wingSr.sprite = _wingSprite;
                wingSr.sortingOrder = 5;
                wingSr.color = new Color(0.55f, 0.35f, 0.35f, 0.95f); // 그을린 장갑판
            }

            // 5. 선체 균열 스크래치 데칼
            if (_scratchSprite != null)
            {
                GameObject scratch = new GameObject("HullFracture");
                scratch.transform.SetParent(_visualObj.transform, false);
                scratch.transform.localPosition = new Vector3(0.35f, 0.4f, 0f);
                scratch.transform.localScale = Vector3.one * 1.6f;
                scratch.transform.localRotation = Quaternion.Euler(0, 0, -25f);
                SpriteRenderer scratchSr = scratch.AddComponent<SpriteRenderer>();
                scratchSr.sprite = _scratchSprite;
                scratchSr.sortingOrder = 8;
                scratchSr.color = new Color(1f, 0.4f, 0.2f, 0.8f);
            }

            // 6. 중앙 노출된 초고열 융합로 코어 (Exposed Pulsing Core)
            if (_coreGlowSprite != null)
            {
                GameObject core = new GameObject("ReactorCore");
                core.transform.SetParent(_visualObj.transform, false);
                core.transform.localPosition = new Vector3(0f, -0.1f, 0f);
                core.transform.localScale = Vector3.one * 1.2f;
                _coreSr = core.AddComponent<SpriteRenderer>();
                _coreSr.sprite = _coreGlowSprite;
                _coreSr.sortingOrder = 9;
                _coreSr.color = new Color(1f, 0.3f, 0.15f, 0.95f);
            }

            // 7. 파손 부위 화재 이펙트 2기
            if (_fireSprite != null)
            {
                GameObject fire1 = new GameObject("BurningFire_1");
                fire1.transform.SetParent(_visualObj.transform, false);
                fire1.transform.localPosition = new Vector3(-0.95f, 0.35f, 0f);
                fire1.transform.localScale = Vector3.one * 1.4f;
                SpriteRenderer fireSr1 = fire1.AddComponent<SpriteRenderer>();
                fireSr1.sprite = _fireSprite;
                fireSr1.sortingOrder = 10;
                fireSr1.color = new Color(1f, 0.65f, 0.15f, 0.95f);
                _fire1Transform = fire1.transform;

                GameObject fire2 = new GameObject("BurningFire_2");
                fire2.transform.SetParent(_visualObj.transform, false);
                fire2.transform.localPosition = new Vector3(0.7f, 0.5f, 0f);
                fire2.transform.localScale = Vector3.one * 1.1f;
                SpriteRenderer fireSr2 = fire2.AddComponent<SpriteRenderer>();
                fireSr2.sprite = _fireSprite;
                fireSr2.sortingOrder = 10;
                fireSr2.color = new Color(1f, 0.35f, 0.1f, 0.9f);
                _fire2Transform = fire2.transform;
            }
        }

        private void Update()
        {
            // 거대 중순양함의 묵직한 좌우 표류 및 흔들림 (Listing & Tilting in Zero-G)
            if (_visualObj != null)
            {
                float tiltZ = Mathf.Sin(Time.time * 1.8f) * 7.5f;
                _visualObj.transform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            }

            // 코어 펄스
            if (_coreSr != null)
            {
                float coreScale = 1.15f + Mathf.PingPong(Time.time * 3.5f, 0.3f);
                _coreSr.transform.localScale = new Vector3(coreScale, coreScale, 1f);
            }

            // 화염 펄스
            if (_fire1Transform != null)
            {
                float p1 = 1.2f + 0.25f * Mathf.Sin(Time.time * 14f);
                _fire1Transform.localScale = new Vector3(p1, p1, 1f);
            }
            if (_fire2Transform != null)
            {
                float p2 = 0.95f + 0.2f * Mathf.Cos(Time.time * 16f);
                _fire2Transform.localScale = new Vector3(p2, p2, 1f);
            }
        }

        private IEnumerator DebrisLifecycleRoutine()
        {
            Vector3 startPos = new Vector3(0f, 7.5f, 0f);
            Vector3 targetPos = new Vector3(0f, _targetY, 0f);
            transform.position = startPos;

            // 1. 침투 고도(Y=0.85)로 진입 (2.0초)
            float elapsed = 0f;
            float enterDuration = 2.0f;
            while (elapsed < enterDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / enterDuration);
                transform.position = Vector3.Lerp(startPos, targetPos, t);
                yield return null;
            }

            // 2. 좌우 왕복 순항 (X: -3.6 ~ +3.6)
            float stayElapsed = 0f;
            while (stayElapsed < _lifeDuration && !_isExiting)
            {
                stayElapsed += Time.deltaTime;
                float currentX = Mathf.Sin(stayElapsed * _swaySpeed) * _swayRange;
                float bobY = _targetY + Mathf.Sin(Time.time * 2.5f) * 0.35f;

                transform.position = new Vector3(currentX, bobY, 0f);
                yield return null;
            }

            // 3. 화면 하단으로 퇴장 (1.8초)
            _isExiting = true;
            elapsed = 0f;
            Vector3 exitStart = transform.position;
            Vector3 exitTarget = new Vector3(transform.position.x, -8.5f, 0f);
            while (elapsed < 1.8f)
            {
                elapsed += Time.deltaTime;
                transform.position = Vector3.Lerp(exitStart, exitTarget, elapsed / 1.8f);
                yield return null;
            }

            Destroy(gameObject);
        }

        /// <summary>
        /// [능동적 위협] 3초마다 선체 경고 후 하향 3방향 고에너지 네온 플라즈마 레이저탄 일제 발사
        /// </summary>
        private IEnumerator PlasmaBurstRoutine()
        {
            yield return new WaitForSeconds(2.0f);

            while (!_isExiting)
            {
                // 1. 발사 0.4초 전 선체 및 코어 붉은 경고 점멸
                if (_hullSr != null) _hullSr.color = new Color(1f, 0.35f, 0.35f);
                if (_coreSr != null) _coreSr.color = new Color(1f, 1f, 0.4f, 1f);

                yield return new WaitForSeconds(0.4f);

                if (_hullSr != null) _hullSr.color = new Color(0.6f, 0.62f, 0.68f);
                if (_coreSr != null) _coreSr.color = new Color(1f, 0.3f, 0.15f, 0.95f);

                if (_isExiting) yield break;

                // 2. 고에너지 네온 플라즈마 레이저탄 발사
                FirePlasmaBolts();

                // 3. 2.8초 후 다음 발사 사이클
                yield return new WaitForSeconds(2.8f);
            }
        }

        private void FirePlasmaBolts()
        {
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.04f, 0.08f);
            }

            float[] spreadAngles = new float[] { -22f, 0f, 22f };
            foreach (float ang in spreadAngles)
            {
                float rad = (ang - 90f) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;

                // 날카로운 네온 플라즈마 탄환 생성
                GameObject bolt = new GameObject("Debris_PlasmaBolt");
                bolt.tag = "Obstacle";
                bolt.transform.position = transform.position + (Vector3)(dir * 0.9f);
                bolt.transform.rotation = Quaternion.Euler(0f, 0f, ang); // 비행 방향으로 날카롭게 정렬

                // 1. 메인 고에너지 레이저 빔체 (외곽 네온 레드)
                SpriteRenderer boltSr = bolt.AddComponent<SpriteRenderer>();
                boltSr.sprite = _laserBoltSprite;
                boltSr.sortingOrder = 7;
                boltSr.color = new Color(1f, 0.2f, 0.2f, 1f);
                bolt.transform.localScale = new Vector3(1.3f, 1.6f, 1f);

                // 2. 중앙 고열 발광 코어 (내부 화이트/옐로우 코어 결합)
                if (_coreGlowSprite != null)
                {
                    GameObject core = new GameObject("CoreGlow");
                    core.transform.SetParent(bolt.transform, false);
                    core.transform.localPosition = Vector3.zero;
                    core.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
                    SpriteRenderer coreSr = core.AddComponent<SpriteRenderer>();
                    coreSr.sprite = _coreGlowSprite;
                    coreSr.sortingOrder = 8;
                    coreSr.color = new Color(1f, 0.95f, 0.5f, 0.95f);
                }

                CircleCollider2D col = bolt.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.35f;

                FallingObstacle obs = bolt.AddComponent<FallingObstacle>();
                obs.Initialize(dir, speed: 7.5f, damage: 1);
            }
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
