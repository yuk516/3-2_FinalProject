using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Obstacles;
using FallingDodger.Player;
using FallingDodger.Utils;

namespace FallingDodger.Boss
{
    /// <summary>
    /// 1단계 보스: 소행성 파쇄 모함 [에이펙스 스카우트] (Apex Scout - Asteroid Dredger)
    /// 30초 생존 후 카메라 줌아웃(5.0 -> 7.2)과 함께 등장하며,
    /// 1) 소행성 파편 부채꼴 산탄
    /// 2) 1.2초 경고 후 정면 거대 플라즈마 드릴 레이저 빔
    /// 3) 양현 교차 에너지 플라즈마구 사격
    /// 패턴을 전개하며, 20초간 생존(코어 100% 과열) 시 자멸 대폭발과 함께 대량의 골드를 드롭합니다.
    /// </summary>
    public class Stage1BossApexScout : BossBase
    {
        [Header("보스 스프라이트 리소스")]
        [SerializeField] private Sprite _hullSprite;
        [SerializeField] private Sprite _thrusterSprite;
        [SerializeField] private Sprite _cannonSprite;
        [SerializeField] private Sprite _laserBeamSprite;
        [SerializeField] private Sprite _energyBallSprite;
        [SerializeField] private Sprite _starBulletSprite;
        [SerializeField] private Sprite _meteorSprite;

        private Transform _leftCannon;
        private Transform _rightCannon;
        private Transform _centerLaserPort;
        private Transform _leftThruster;
        private Transform _rightThruster;

        private GameObject _laserWarningObject;
        private GameObject _activeLaserBeamObject;
        private GameObject _topChargeCoreObject;

        private void Awake()
        {
            _bossName = "APEX SCOUT";
            _bossTitle = "ASTEROID DREDGER";
            _battleDuration = 20f;
            _rewardGold = 350;
            _spawnPosition = new Vector2(0f, 11f);
            _battlePosition = new Vector2(0f, 5.0f);

            LoadSprites();
            BuildBossVisuals();
        }

        private void LoadSprites()
        {
            if (_hullSprite == null)
                _hullSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Enemies/enemyBlack3");
            if (_thrusterSprite == null)
                _thrusterSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Effects/fire14");
            if (_cannonSprite == null)
                _cannonSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed08");
            if (_laserBeamSprite == null)
                _laserBeamSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed02");
            if (_energyBallSprite == null)
                _energyBallSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed08");
            if (_starBulletSprite == null)
                _starBulletSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Effects/star1");
            if (_meteorSprite == null)
                _meteorSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Meteors/meteorBrown_small1");
        }

        private void BuildBossVisuals()
        {
            // 1. 거대 보스 선체 (SpriteRenderer)
            SpriteRenderer hullRenderer = gameObject.AddComponent<SpriteRenderer>();
            hullRenderer.sprite = _hullSprite;
            hullRenderer.sortingOrder = 5;
            transform.localScale = new Vector3(3.2f, 3.2f, 1f);
            transform.rotation = Quaternion.Euler(0f, 0f, 180f); // 전방(플레이어 쪽)을 향하도록 회전

            // 2. 좌우 포탑 마운트 생성
            _leftCannon = CreateChildPart("LeftCannon", new Vector3(-0.95f, -0.3f, 0f), _cannonSprite, new Vector3(0.9f, 0.9f, 1f), new Color(1f, 0.4f, 0.4f));
            _rightCannon = CreateChildPart("RightCannon", new Vector3(0.95f, -0.3f, 0f), _cannonSprite, new Vector3(0.9f, 0.9f, 1f), new Color(1f, 0.4f, 0.4f));

            // 3. 중앙 굴착 레이저 포트
            _centerLaserPort = CreateChildPart("CenterLaserPort", new Vector3(0f, -0.6f, 0f), null, Vector3.one, Color.white);

            // 4. 후방 듀얼 추진기 화염
            _leftThruster = CreateChildPart("LeftThruster", new Vector3(-0.45f, 0.65f, 0f), _thrusterSprite, new Vector3(0.8f, 0.8f, 1f), Color.white);
            _rightThruster = CreateChildPart("RightThruster", new Vector3(0.45f, 0.65f, 0f), _thrusterSprite, new Vector3(0.8f, 0.8f, 1f), Color.white);
        }

        private Transform CreateChildPart(string name, Vector3 localPos, Sprite sprite, Vector3 localScale, Color color)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(transform, false);
            child.transform.localPosition = localPos;
            child.transform.localScale = localScale;

            if (sprite != null)
            {
                SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = 6;
                sr.color = color;
            }
            return child.transform;
        }

        protected override void Update()
        {
            base.Update();

            // 추진기 화염 펄스 애니메이션
            float pulse = 0.8f + Mathf.PingPong(Time.time * 4f, 0.35f);
            if (_leftThruster != null) _leftThruster.localScale = new Vector3(0.8f, pulse, 1f);
            if (_rightThruster != null) _rightThruster.localScale = new Vector3(0.8f, pulse, 1f);

            // 보스 좌우 부유(Sway) 이동 연출
            if (_state == BossState.Active)
            {
                float swayX = Mathf.Sin(Time.time * 1.5f) * 1.8f;
                transform.position = new Vector3(swayX, _battlePosition.y, 0f);
            }
        }

        protected override IEnumerator BattleRoutine()
        {
            yield return new WaitForSeconds(0.8f);

            while (_state == BossState.Active)
            {
                // [패턴 1]: 소행성 파편 부채꼴 산탄
                yield return StartCoroutine(Pattern1_AsteroidBurst());
                yield return new WaitForSeconds(1.8f);

                if (_state != BossState.Active) break;

                // [패턴 2]: 정면 굴착 플라즈마 드릴 레이저 (경고선 후 거대 발사)
                yield return StartCoroutine(Pattern2_PlasmaDrillLaser());
                yield return new WaitForSeconds(1.6f);

                if (_state != BossState.Active) break;

                // [패턴 3]: 양현 교차 에너지 플라즈마구 사격
                yield return StartCoroutine(Pattern3_FlankEnergyVolley());
                yield return new WaitForSeconds(2.0f);
            }
        }

        #region 공격 패턴 구현

        /// <summary>
        /// 패턴 1: 소행성 파편 부채꼴 2연속 방사 x 2세트 (3배 증강: 총 60발)
        /// 1세트: 15발 부채꼴 -> 0.28초 후 엇갈린 15발 부채꼴
        /// 0.65초 후
        /// 2세트: 15발 부채꼴 -> 0.28초 후 엇갈린 15발 부채꼴
        /// </summary>
        private IEnumerator Pattern1_AsteroidBurst()
        {
            for (int set = 0; set < 2; set++)
            {
                if (_state != BossState.Active) break;

                // 1차 부채꼴 15발 (-56도 ~ +56도, 3배 증강)
                FireAsteroidFan(15, -56f, 56f, speed: 6.2f, scale: 1.3f);

                yield return new WaitForSeconds(0.28f);

                if (_state != BossState.Active) break;

                // 2차 부채꼴 15발 (엇갈린 각도 -62도 ~ +62도, 3배 증강)
                FireAsteroidFan(15, -62f, 62f, speed: 6.8f, scale: 1.35f);

                // 세트 사이 텀 (첫 번째 세트 끝난 후 두 번째 세트 진입 전)
                if (set == 0)
                {
                    yield return new WaitForSeconds(0.65f);
                }
            }
        }

        private void FireAsteroidFan(int count, float minAngle, float maxAngle, float speed, float scale)
        {
            Vector3 origin = _centerLaserPort != null ? _centerLaserPort.position : transform.position;
            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? (float)i / (count - 1) : 0.5f;
                float angle = Mathf.Lerp(minAngle, maxAngle, t);
                Quaternion rot = Quaternion.Euler(0f, 0f, angle);
                Vector2 dir = rot * Vector2.down;

                SpawnProjectile(origin, dir, speed, sprite: _meteorSprite, scale: scale, isRot: true);
            }
        }

        /// <summary>
        /// 패턴 2: 화면 상단 에너지 집속 후 거대 하향 드릴 빔포 발사
        /// 화면 상단(Y = 6.5f)에서 1.3초간 플라즈마 코어를 모으며 경고선을 점멸.
        /// (집속 도중 보스 양현 포탑에서 견제용 에너지 구체 2발 사격 연계)
        /// 충전 완료 시 화면 최상단에서 바닥까지 폭 2.8의 거대 플라즈마 빔 폭풍 전개!
        /// </summary>
        private IEnumerator Pattern2_PlasmaDrillLaser()
        {
            PlayerController player = GetPlayer();
            float targetX = player != null ? Mathf.Clamp(player.transform.position.x, -4.5f, 4.5f) : 0f;
            Vector3 gatherPos = new Vector3(targetX, 6.5f, 0f);
            float beamWidth = 2.8f;
            float beamLength = 18f;

            // 1단계: 화면 상단 에너지 집속 코어 & 하향 경고 궤적선 생성
            _topChargeCoreObject = new GameObject("TopScreen_Energy_Core");
            _topChargeCoreObject.transform.position = gatherPos;
            SpriteRenderer coreSr = _topChargeCoreObject.AddComponent<SpriteRenderer>();
            coreSr.sprite = _energyBallSprite != null ? _energyBallSprite : _cannonSprite;
            coreSr.sortingOrder = 8;
            coreSr.color = new Color(1f, 0.35f, 0.35f, 0.95f);
            _topChargeCoreObject.transform.localScale = Vector3.one * 0.3f;

            _laserWarningObject = new GameObject("Laser_Warning_Guide");
            _laserWarningObject.transform.position = new Vector3(targetX, gatherPos.y - (beamLength * 0.5f), 0f);
            SpriteRenderer warnRenderer = _laserWarningObject.AddComponent<SpriteRenderer>();
            warnRenderer.sprite = _laserBeamSprite;
            warnRenderer.sortingOrder = 4;
            warnRenderer.color = new Color(1f, 0.15f, 0.15f, 0.25f);
            _laserWarningObject.transform.localScale = new Vector3(beamWidth * 0.35f, beamLength, 1f);

            // 집속 시간 1.3초 동안 충전 팽창 & 경고선 깜빡임 & 양현 포탑에서 견제 에너지 스타 2발 발사
            float chargeTime = 1.3f;
            float elapsed = 0f;
            bool firedFlankStars = false;

            while (elapsed < chargeTime)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / chargeTime;

                // 코어 크기 점진적 팽창 (0.3 -> 2.4) 및 회전
                if (_topChargeCoreObject != null)
                {
                    float coreScale = Mathf.Lerp(0.3f, 2.4f, progress) + Mathf.PingPong(elapsed * 5f, 0.2f);
                    _topChargeCoreObject.transform.localScale = Vector3.one * coreScale;
                    _topChargeCoreObject.transform.Rotate(Vector3.forward, 360f * Time.deltaTime);
                }

                // 경고선 펄스 점멸
                if (warnRenderer != null)
                {
                    float alpha = 0.2f + Mathf.PingPong(elapsed * 7f, 0.45f);
                    warnRenderer.color = new Color(1f, 0.12f, 0.12f, alpha);
                }

                // 집속 중반(0.4초 시점) 보스 날개 포탑에서 견제용 에너지 구체 3배 증강 (좌3 + 우3 = 6발)
                if (!firedFlankStars && elapsed >= 0.4f)
                {
                    firedFlankStars = true;
                    float[] spreadOffsets = { -14f, 0f, 14f };
                    foreach (float deg in spreadOffsets)
                    {
                        if (_leftCannon != null)
                        {
                            Vector2 dirL = Quaternion.Euler(0f, 0f, deg) * new Vector2(0.3f, -1f).normalized;
                            SpawnProjectile(_leftCannon.position, dirL, 6.2f, _energyBallSprite, 1.35f, false);
                        }
                        if (_rightCannon != null)
                        {
                            Vector2 dirR = Quaternion.Euler(0f, 0f, deg) * new Vector2(-0.3f, -1f).normalized;
                            SpawnProjectile(_rightCannon.position, dirR, 6.2f, _energyBallSprite, 1.35f, false);
                        }
                    }
                }

                yield return null;
            }

            if (_laserWarningObject != null) Destroy(_laserWarningObject);

            // 2단계: 화면 상단에서 일직선으로 쏟아지는 거대한 하향 레이저 빔 발사 (1.8초 지속)
            _activeLaserBeamObject = new GameObject("Active_Top_Plasma_Beam");
            _activeLaserBeamObject.transform.position = new Vector3(targetX, gatherPos.y - (beamLength * 0.5f), 0f);
            _activeLaserBeamObject.transform.localScale = new Vector3(beamWidth, beamLength, 1f);

            SpriteRenderer beamRenderer = _activeLaserBeamObject.AddComponent<SpriteRenderer>();
            beamRenderer.sprite = _laserBeamSprite;
            beamRenderer.sortingOrder = 7;
            beamRenderer.color = new Color(1f, 0.25f, 0.25f, 0.95f);

            BoxCollider2D col = _activeLaserBeamObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            _activeLaserBeamObject.AddComponent<LaserDamageArea>();

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(duration: 1.8f, magnitude: 0.26f);
            }

            float fireDuration = 1.8f;
            float fireElapsed = 0f;
            while (fireElapsed < fireDuration)
            {
                fireElapsed += Time.deltaTime;
                float currentWidth = beamWidth * (0.92f + Mathf.PingPong(fireElapsed * 12f, 0.25f));
                if (_activeLaserBeamObject != null)
                    _activeLaserBeamObject.transform.localScale = new Vector3(currentWidth, beamLength, 1f);

                if (_topChargeCoreObject != null)
                {
                    float coreScale = 2.4f + Mathf.PingPong(fireElapsed * 8f, 0.4f);
                    _topChargeCoreObject.transform.localScale = Vector3.one * coreScale;
                    _topChargeCoreObject.transform.Rotate(Vector3.forward, 500f * Time.deltaTime);
                }

                yield return null;
            }

            if (_topChargeCoreObject != null) Destroy(_topChargeCoreObject);
            if (_activeLaserBeamObject != null) Destroy(_activeLaserBeamObject);
        }

        /// <summary>
        /// 패턴 3: 양현 및 중앙 다연장 교차 에너지 스타 / 플라즈마구 사격 (대폭 증강된 십자 교차 탄막 20발)
        /// 1) 좌우 양현 동시 3연발 사선 교차 사격 (6발)
        /// 2) 중앙 3방향 방사 (3발)
        /// 3) 좌우 양현 2차 광각 교차 사격 (6발)
        /// 4) 중앙 5방향 마무리 부채꼴 사격 (5발)
        /// </summary>
        private IEnumerator Pattern3_FlankEnergyVolley()
        {
            // 1단계: 좌우 양현 동시 사선 교차 사격 (3연발 x 각 포탑 3갈래 = 18발, 비타겟팅 3배 증강)
            float[] tripleOffsets = { -12f, 0f, 12f };
            for (int i = 0; i < 3; i++)
            {
                foreach (float deg in tripleOffsets)
                {
                    if (_leftCannon != null)
                    {
                        Vector2 leftDir = Quaternion.Euler(0f, 0f, deg) * new Vector2(0.38f + (i * 0.08f), -1f).normalized;
                        SpawnProjectile(_leftCannon.position, leftDir, speed: 6.8f, sprite: _energyBallSprite, scale: 1.35f, isRot: false);
                    }
                    if (_rightCannon != null)
                    {
                        Vector2 rightDir = Quaternion.Euler(0f, 0f, deg) * new Vector2(-0.38f - (i * 0.08f), -1f).normalized;
                        SpawnProjectile(_rightCannon.position, rightDir, speed: 6.8f, sprite: _energyBallSprite, scale: 1.35f, isRot: false);
                    }
                }
                yield return new WaitForSeconds(0.22f);
            }

            yield return new WaitForSeconds(0.35f);

            if (_state != BossState.Active) yield break;

            // 2단계: 중앙 3방향 방사 사격 (타겟팅 유도탄 -> 기존 3발 유지)
            Vector3 centerPos = _centerLaserPort != null ? _centerLaserPort.position : transform.position;
            float[] centerAngles = { -22f, 0f, 22f };
            for (int i = 0; i < centerAngles.Length; i++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, centerAngles[i]) * Vector2.down;
                SpawnHomingStarProjectile(centerPos, dir, speed: 5.6f, scale: 1.55f);
            }

            yield return new WaitForSeconds(0.45f);

            if (_state != BossState.Active) yield break;

            // 3단계: 좌우 양현 2차 광각 교차 사격 (3연발 x 각 포탑 3갈래 = 18발, 비타겟팅 3배 증강)
            for (int i = 0; i < 3; i++)
            {
                foreach (float deg in tripleOffsets)
                {
                    if (_leftCannon != null)
                    {
                        Vector2 leftDir = Quaternion.Euler(0f, 0f, deg) * new Vector2(0.25f + (i * 0.12f), -1f).normalized;
                        SpawnProjectile(_leftCannon.position, leftDir, speed: 7.0f, sprite: _energyBallSprite, scale: 1.35f, isRot: false);
                    }
                    if (_rightCannon != null)
                    {
                        Vector2 rightDir = Quaternion.Euler(0f, 0f, deg) * new Vector2(-0.25f - (i * 0.12f), -1f).normalized;
                        SpawnProjectile(_rightCannon.position, rightDir, speed: 7.0f, sprite: _energyBallSprite, scale: 1.35f, isRot: false);
                    }
                }
                yield return new WaitForSeconds(0.2f);
            }

            yield return new WaitForSeconds(0.3f);

            if (_state != BossState.Active) yield break;

            // 4단계: 중앙 5방향 마무리 부채꼴 사격 (마름모 별 완만한 유도 추적)
            float[] finalAngles = { -32f, -16f, 0f, 16f, 32f };
            for (int i = 0; i < finalAngles.Length; i++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, finalAngles[i]) * Vector2.down;
                SpawnHomingStarProjectile(centerPos, dir, speed: 5.8f, scale: 1.6f);
            }
        }

        private void SpawnHomingStarProjectile(Vector2 pos, Vector2 dir, float speed, float scale)
        {
            GameObject projObj = new GameObject("Boss_HomingStar");
            projObj.transform.position = pos;
            projObj.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = projObj.AddComponent<SpriteRenderer>();
            sr.sprite = _starBulletSprite != null ? _starBulletSprite : _energyBallSprite;
            sr.sortingOrder = 7;
            sr.color = new Color(1f, 0.9f, 0.35f, 0.95f); // 빛나는 황금빛 마름모 별

            CircleCollider2D col = projObj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;

            HomingStarProjectile homing = projObj.AddComponent<HomingStarProjectile>();
            PlayerController cachedPlayer = GetPlayer();
            if (cachedPlayer != null) homing.SetTarget(cachedPlayer.transform);
            homing.Initialize(dir, speed, damage: 1);
        }

        private void SpawnProjectile(Vector2 pos, Vector2 dir, float speed, Sprite sprite, float scale, bool isRot)
        {
            GameObject projObj = new GameObject("Boss_Projectile");
            projObj.transform.position = pos;
            projObj.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = projObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 6;

            CircleCollider2D col = projObj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;

            FallingObstacle obs = projObj.AddComponent<FallingObstacle>();
            obs.Initialize(dir, speed, damage: 1);

            if (isRot)
            {
                projObj.AddComponent<SimpleRotate>();
            }
        }

        #endregion

        protected override void OnDestroy()
        {
            if (_laserWarningObject != null) Destroy(_laserWarningObject);
            if (_activeLaserBeamObject != null) Destroy(_activeLaserBeamObject);
            if (_topChargeCoreObject != null) Destroy(_topChargeCoreObject);
            base.OnDestroy();
        }
    }

    /// <summary>
    /// 레이저 영역 내 플레이어 피격 처리 컴포넌트
    /// </summary>
    public class LaserDamageArea : MonoBehaviour
    {
        private float _damageCooldown = 0.4f;
        private float _lastDamageTime = 0f;

        private void OnTriggerStay2D(Collider2D other)
        {
            if (Time.time - _lastDamageTime < _damageCooldown) return;

            PlayerStats stats = other.GetComponent<PlayerStats>();
            if (stats == null) stats = other.GetComponentInParent<PlayerStats>();

            if (stats != null && !stats.IsDead && !stats.IsInvincible)
            {
                stats.TakeDamage(1);
                _lastDamageTime = Time.time;
            }
        }
    }

    public class SimpleRotate : MonoBehaviour
    {
        private float _speed;
        private void Start() => _speed = Random.Range(-120f, 120f);
        private void Update() => transform.Rotate(Vector3.forward, _speed * Time.deltaTime);
    }

    /// <summary>
    /// [1단계 보스 시그니처] 플레이어를 완만하게 유도 추적하는 마름모 별 탄막
    /// (너무 빠르지 않은 회전율(1.6f)로 곡선을 그리며 유도되어 실력으로 회피 가능한 궤적 제공)
    /// </summary>
    public class HomingStarProjectile : FallingDodger.Obstacles.ObstacleBase
    {
        [SerializeField] private float _turnRate = 1.6f; // 완만한 유도 회전율 (너무 빠르지 않게)
        [SerializeField] private float _trackingDuration = 2.4f; // 2.4초간 유도 후 직선 비행

        private Transform _playerTransform;
        private float _elapsed = 0f;

        /// <summary>
        /// 보스가 캐싱한 플레이어 Transform을 주입해 투사체별 FindAnyObjectByType 반복 탐색을 제거합니다.
        /// </summary>
        public void SetTarget(Transform target)
        {
            _playerTransform = target;
        }

        protected virtual void Start()
        {
            if (_playerTransform == null)
            {
                var player = FindAnyObjectByType<FallingDodger.Player.PlayerController>();
                if (player != null)
                {
                    _playerTransform = player.transform;
                }
            }
        }

        protected override void Update()
        {
            if (!_isActive) return;

            _elapsed += Time.deltaTime;

            // 2.4초간 플레이어 위치를 향해 부드럽게 유도 궤적 형성
            if (_elapsed < _trackingDuration && _playerTransform != null)
            {
                Vector2 toPlayer = ((Vector2)_playerTransform.position - (Vector2)transform.position).normalized;
                _direction = Vector2.Lerp(_direction, toPlayer, _turnRate * Time.deltaTime).normalized;
            }

            transform.Translate(_direction * (_speed * Time.deltaTime), Space.World);
            transform.Rotate(Vector3.forward, 140f * Time.deltaTime);

            CheckScreenBounds();
        }
    }
}
