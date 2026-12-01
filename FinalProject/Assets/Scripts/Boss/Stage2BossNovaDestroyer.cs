using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Obstacles;
using FallingDodger.Player;
using FallingDodger.Utils;

namespace FallingDodger.Boss
{
    /// <summary>
    /// 2단계 보스: 성단 순양함 [노바 디스트로이어] (Nova Destroyer - Starship Cruiser)
    /// 30초 생존 후 카메라 줌아웃(5.0 -> 7.2)과 함께 전장에 진입하며,
    /// 1) 4중 사선 교차 레이저 폭풍 (Crossfire Diagonal Laser Storm, 20발)
    /// 2) 점진적 팽창 거대 노바 플라즈마구 & 양현 개틀링 견제탄 (Growing Nova Sphere & Flank Volley)
    /// 3) 4중 포탑 연쇄 집중 포격 & 7방향 성단 방사포 (Quad Gatling Sweep & 7-Way Radial Burst, 23발)
    /// 패턴을 전개하며, 22초간 생존(코어 100% 과열) 시 자멸 대폭발과 함께 대량의 골드(+450G)를 드롭합니다.
    /// </summary>
    public class Stage2BossNovaDestroyer : BossBase
    {
        [Header("보스 스프라이트 리소스")]
        [SerializeField] private Sprite _hullSprite;
        [SerializeField] private Sprite _coreSprite;
        [SerializeField] private Sprite _cannonSprite;
        [SerializeField] private Sprite _thrusterSprite;
        [SerializeField] private Sprite _laserBoltSprite;
        [SerializeField] private Sprite _novaSphereSprite;
        [SerializeField] private Sprite _starBulletSprite;

        private Transform _outerLeftCannon;
        private Transform _innerLeftCannon;
        private Transform _innerRightCannon;
        private Transform _outerRightCannon;
        private Transform _centerCore;

        private Transform _leftThruster;
        private Transform _centerThruster;
        private Transform _rightThruster;

        private void Awake()
        {
            _bossName = "NOVA DESTROYER";
            _bossTitle = "STARSHIP CRUISER";
            _battleDuration = 22f;
            _rewardGold = 450;
            _spawnPosition = new Vector2(0f, 11f);
            _battlePosition = new Vector2(0f, 4.8f);

            LoadSprites();
            BuildBossVisuals();
        }

        private void LoadSprites()
        {
#if UNITY_EDITOR
            if (_hullSprite == null)
                _hullSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Enemies/enemyBlue5.png");
            if (_coreSprite == null)
                _coreSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/ufoBlue.png");
            if (_cannonSprite == null)
                _cannonSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Parts/gun00.png");
            if (_thrusterSprite == null)
                _thrusterSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/fire01.png");
            if (_laserBoltSprite == null)
                _laserBoltSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserBlue01.png");
            if (_novaSphereSprite == null)
                _novaSphereSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/shield2.png");
            if (_starBulletSprite == null)
                _starBulletSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserBlue08.png");
#endif
        }

        private void BuildBossVisuals()
        {
            // 1. 거대 전함 선체 (SpriteRenderer)
            SpriteRenderer hullRenderer = gameObject.AddComponent<SpriteRenderer>();
            hullRenderer.sprite = _hullSprite;
            hullRenderer.sortingOrder = 5;
            transform.localScale = new Vector3(3.6f, 3.6f, 1f);
            transform.rotation = Quaternion.Euler(0f, 0f, 180f); // 플레이어 방향을 향하도록 회전

            // 2. 중앙 플라즈마 에너지 반응로 코어
            _centerCore = CreateChildPart("CenterCore", Vector3.zero, _coreSprite, new Vector3(0.75f, 0.75f, 1f), new Color(0.2f, 0.85f, 1f, 0.95f));

            // 3. 4중 포탑 마운트 생성 (외측 좌/우, 내측 좌/우)
            _outerLeftCannon = CreateChildPart("OuterLeftCannon", new Vector3(-1.35f, -0.2f, 0f), _cannonSprite, new Vector3(0.9f, 0.9f, 1f), new Color(0.35f, 0.85f, 1f));
            _innerLeftCannon = CreateChildPart("InnerLeftCannon", new Vector3(-0.65f, -0.55f, 0f), _cannonSprite, new Vector3(0.9f, 0.9f, 1f), new Color(0.35f, 0.85f, 1f));
            _innerRightCannon = CreateChildPart("InnerRightCannon", new Vector3(0.65f, -0.55f, 0f), _cannonSprite, new Vector3(0.9f, 0.9f, 1f), new Color(0.35f, 0.85f, 1f));
            _outerRightCannon = CreateChildPart("OuterRightCannon", new Vector3(1.35f, -0.2f, 0f), _cannonSprite, new Vector3(0.9f, 0.9f, 1f), new Color(0.35f, 0.85f, 1f));

            // 4. 후방 트리플 추진기 화염
            _leftThruster = CreateChildPart("LeftThruster", new Vector3(-0.65f, 0.7f, 0f), _thrusterSprite, new Vector3(0.75f, 0.75f, 1f), Color.white);
            _centerThruster = CreateChildPart("CenterThruster", new Vector3(0f, 0.8f, 0f), _thrusterSprite, new Vector3(0.95f, 0.95f, 1f), Color.white);
            _rightThruster = CreateChildPart("RightThruster", new Vector3(0.65f, 0.7f, 0f), _thrusterSprite, new Vector3(0.75f, 0.75f, 1f), Color.white);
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

            // 반응로 코어 회전 및 미세 펄스 연출
            if (_centerCore != null)
            {
                _centerCore.Rotate(Vector3.forward, 90f * Time.deltaTime);
                float corePulse = 0.75f + Mathf.PingPong(Time.time * 3f, 0.15f);
                _centerCore.localScale = new Vector3(corePulse, corePulse, 1f);
            }

            // 추진기 화염 펄스 연출
            float pulse = 0.75f + Mathf.PingPong(Time.time * 5f, 0.35f);
            if (_leftThruster != null) _leftThruster.localScale = new Vector3(0.75f, pulse, 1f);
            if (_centerThruster != null) _centerThruster.localScale = new Vector3(0.95f, pulse * 1.15f, 1f);
            if (_rightThruster != null) _rightThruster.localScale = new Vector3(0.75f, pulse, 1f);

            // 순양함 부유 좌우 순항(Patrol Sway) 이동 연출
            if (_state == BossState.Active)
            {
                float swayX = Mathf.Sin(Time.time * 1.6f) * 2.2f;
                transform.position = new Vector3(swayX, _battlePosition.y, 0f);
            }
        }

        protected override IEnumerator BattleRoutine()
        {
            yield return new WaitForSeconds(0.8f);

            while (_state == BossState.Active)
            {
                // [패턴 1]: 4중 사선 교차 레이저 폭풍 (총 20발)
                yield return StartCoroutine(Pattern1_CrossfireLaserStorm());
                yield return new WaitForSeconds(1.6f);

                if (_state != BossState.Active) break;

                // [패턴 2]: 거대 팽창 노바 플라즈마구 & 양현 개틀링 견제탄
                yield return StartCoroutine(Pattern2_GrowingNovaSphere());
                yield return new WaitForSeconds(1.8f);

                if (_state != BossState.Active) break;

                // [패턴 3]: 4중 포탑 연쇄 집중 포격 & 7방향 성단 방사포 (총 23발)
                yield return StartCoroutine(Pattern3_QuadGatlingAndRadialBurst());
                yield return new WaitForSeconds(2.0f);
            }
        }

        #region 공격 패턴 구현

        /// <summary>
        /// 패턴 1: 4중 사선 교차 레이저 폭풍 (3배 탄막 증강: 총 120발)
        /// </summary>
        private IEnumerator Pattern1_CrossfireLaserStorm()
        {
            float[] tripleSpread = { -11f, 0f, 11f };

            // 1단계: 외측 포탑 광각 교차 사격 (6연속 x 각 포탑 3갈래 = 36발)
            for (int i = 0; i < 6; i++)
            {
                if (_state != BossState.Active) yield break;

                Vector2 baseLeft = new Vector2(0.46f, -1f).normalized;
                Vector2 baseRight = new Vector2(-0.46f, -1f).normalized;

                foreach (float deg in tripleSpread)
                {
                    if (_outerLeftCannon != null)
                        SpawnProjectile(_outerLeftCannon.position, Quaternion.Euler(0f, 0f, deg) * baseLeft, speed: 7.8f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);
                    if (_outerRightCannon != null)
                        SpawnProjectile(_outerRightCannon.position, Quaternion.Euler(0f, 0f, deg) * baseRight, speed: 7.8f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);
                }

                yield return new WaitForSeconds(0.15f);
            }

            yield return new WaitForSeconds(0.28f);

            if (_state != BossState.Active) yield break;

            // 2단계: 내측 포탑 협각 교차 사격 (6연속 x 각 포탑 3갈래 = 36발)
            for (int i = 0; i < 6; i++)
            {
                if (_state != BossState.Active) yield break;

                Vector2 baseLeft = new Vector2(0.22f, -1f).normalized;
                Vector2 baseRight = new Vector2(-0.22f, -1f).normalized;

                foreach (float deg in tripleSpread)
                {
                    if (_innerLeftCannon != null)
                        SpawnProjectile(_innerLeftCannon.position, Quaternion.Euler(0f, 0f, deg) * baseLeft, speed: 8.0f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);
                    if (_innerRightCannon != null)
                        SpawnProjectile(_innerRightCannon.position, Quaternion.Euler(0f, 0f, deg) * baseRight, speed: 8.0f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);
                }

                yield return new WaitForSeconds(0.15f);
            }

            yield return new WaitForSeconds(0.25f);

            if (_state != BossState.Active) yield break;

            // 3단계: 4개 포탑 동시 1차/2차 연속 일제 방사 (각 포탑 3갈래 x 2회 = 24발)
            Transform[] cannons = { _outerLeftCannon, _innerLeftCannon, _innerRightCannon, _outerRightCannon };
            float[] volleyAngles1 = { -32f, -12f, 12f, 32f };
            float[] volleyAngles2 = { -22f, -6f, 6f, 22f };

            for (int i = 0; i < cannons.Length; i++)
            {
                if (cannons[i] != null)
                {
                    foreach (float deg in tripleSpread)
                    {
                        Vector2 dir = Quaternion.Euler(0f, 0f, volleyAngles1[i] + deg * 0.7f) * Vector2.down;
                        SpawnProjectile(cannons[i].position, dir, speed: 8.2f, sprite: _starBulletSprite, scale: 1.35f, isRot: true);
                    }
                }
            }

            yield return new WaitForSeconds(0.24f);

            if (_state != BossState.Active) yield break;

            for (int i = 0; i < cannons.Length; i++)
            {
                if (cannons[i] != null)
                {
                    foreach (float deg in tripleSpread)
                    {
                        Vector2 dir = Quaternion.Euler(0f, 0f, volleyAngles2[i] + deg * 0.7f) * Vector2.down;
                        SpawnProjectile(cannons[i].position, dir, speed: 8.5f, sprite: _starBulletSprite, scale: 1.35f, isRot: true);
                    }
                }
            }

            yield return new WaitForSeconds(0.25f);

            if (_state != BossState.Active) yield break;

            // 4단계: 마무리 4쌍 X자 교차 폭격 (각 포탑 3갈래 = 24발)
            for (int i = 0; i < 4; i++)
            {
                if (_state != BossState.Active) yield break;

                float offsetX = 0.35f + (i * 0.08f);
                Vector2 baseL = new Vector2(offsetX, -1f).normalized;
                Vector2 baseR = new Vector2(-offsetX, -1f).normalized;
                foreach (float deg in tripleSpread)
                {
                    if (_outerLeftCannon != null)
                        SpawnProjectile(_outerLeftCannon.position, Quaternion.Euler(0f, 0f, deg) * baseL, 7.8f, _laserBoltSprite, 1.3f, false);
                    if (_outerRightCannon != null)
                        SpawnProjectile(_outerRightCannon.position, Quaternion.Euler(0f, 0f, deg) * baseR, 7.8f, _laserBoltSprite, 1.3f, false);
                }

                yield return new WaitForSeconds(0.14f);
            }
        }

        /// <summary>
        /// 패턴 2: 트윈 거대 팽창 노바 플라즈마구 & 4중 개틀링 견제탄 (총 18개)
        /// 중앙 코어에서 좌우로 벌어지는 트윈 거대 노바 구체(각각 최대 3.6배 팽창)를 사출하고,
        /// 하강하는 동안 4개 포탑에서 양현 및 중앙 견제탄 16발을 쏟아내어 회피를 압박합니다.
        /// </summary>
        private IEnumerator Pattern2_GrowingNovaSphere()
        {
            Vector3 corePos = _centerCore != null ? _centerCore.position : transform.position;

            // 충전 연출 (0.7초간 코어 발광 팽창)
            float chargeElapsed = 0f;
            while (chargeElapsed < 0.7f)
            {
                chargeElapsed += Time.deltaTime;
                if (_centerCore != null)
                {
                    float s = 0.75f + (chargeElapsed / 0.7f) * 0.75f;
                    _centerCore.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }

            if (_state != BossState.Active) yield break;

            // [핵심]: 좌우로 서서히 벌어지며 최대 3.6배까지 거대하게 팽창하는 트윈 노바 구체 사출!
            Vector2 twinLeftDir = new Vector2(-0.22f, -1f).normalized;
            Vector2 twinRightDir = new Vector2(0.22f, -1f).normalized;

            SpawnProjectile(corePos, twinLeftDir, speed: 3.4f, sprite: _novaSphereSprite, scale: 1.4f, isRot: true, growthRate: 0.65f, maxScale: 3.6f);
            SpawnProjectile(corePos, twinRightDir, speed: 3.4f, sprite: _novaSphereSprite, scale: 1.4f, isRot: true, growthRate: 0.65f, maxScale: 3.6f);

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(duration: 0.9f, magnitude: 0.22f);
            }

            // 구체(반월 모양 2발)는 유지하고, 견제탄만 3배 증강 (총 48발)
            yield return new WaitForSeconds(0.35f);
            float[] tripleSpread = { -11f, 0f, 11f };

            for (int i = 0; i < 4; i++)
            {
                if (_state != BossState.Active) yield break;

                // 좌측 외곽 견제 (4회 x 3갈래 = 12발)
                if (_outerLeftCannon != null)
                {
                    Vector2 leftFlank = new Vector2(-0.25f - (i * 0.08f), -1f).normalized;
                    foreach (float deg in tripleSpread)
                        SpawnProjectile(_outerLeftCannon.position, Quaternion.Euler(0f, 0f, deg) * leftFlank, speed: 7.2f, sprite: _laserBoltSprite, scale: 1.25f, isRot: false);
                }
                // 우측 외곽 견제 (4회 x 3갈래 = 12발)
                if (_outerRightCannon != null)
                {
                    Vector2 rightFlank = new Vector2(0.25f + (i * 0.08f), -1f).normalized;
                    foreach (float deg in tripleSpread)
                        SpawnProjectile(_outerRightCannon.position, Quaternion.Euler(0f, 0f, deg) * rightFlank, speed: 7.2f, sprite: _laserBoltSprite, scale: 1.25f, isRot: false);
                }
                yield return new WaitForSeconds(0.18f);
            }

            yield return new WaitForSeconds(0.18f);

            // 중앙 틈새를 가로지르는 내측 포탑 2차 지원 사격 (4회 x 6발 = 24발)
            for (int i = 0; i < 4; i++)
            {
                if (_state != BossState.Active) yield break;

                foreach (float deg in tripleSpread)
                {
                    if (_innerLeftCannon != null)
                        SpawnProjectile(_innerLeftCannon.position, Quaternion.Euler(0f, 0f, deg) * new Vector2(0.15f, -1f).normalized, speed: 7.5f, sprite: _starBulletSprite, scale: 1.3f, isRot: true);
                    if (_innerRightCannon != null)
                        SpawnProjectile(_innerRightCannon.position, Quaternion.Euler(0f, 0f, deg) * new Vector2(-0.15f, -1f).normalized, speed: 7.5f, sprite: _starBulletSprite, scale: 1.3f, isRot: true);
                }

                yield return new WaitForSeconds(0.16f);
            }
        }

        /// <summary>
        /// 패턴 3: 4중 포탑 연쇄 집중 포격 & 2중 성단 방사포 (2배 탄막 증강: 총 47발)
        /// 1) 외측 좌 -> 내측 좌 -> 내측 우 -> 외측 우 순서로 빠른 연쇄 개틀링 3사이클 (36발)
        /// 2) 중앙 코어에서 1차 6방향 + 2차 엇갈린 5방향 2중 성단 방사포 연속 사출 (11발)
        /// </summary>
        private IEnumerator Pattern3_QuadGatlingAndRadialBurst()
        {
            Transform[] cannonOrder = { _outerLeftCannon, _innerLeftCannon, _innerRightCannon, _outerRightCannon };

            // 1단계: 4중 포탑 연쇄 개틀링 사격 (3사이클 x 12발 = 36발)
            for (int cycle = 0; cycle < 3; cycle++)
            {
                for (int i = 0; i < cannonOrder.Length; i++)
                {
                    if (_state != BossState.Active) yield break;

                    PlayerController player = FindAnyObjectByType<PlayerController>();
                    Vector2 targetPos = player != null ? (Vector2)player.transform.position : Vector2.down * 5f;

                    if (cannonOrder[i] != null)
                    {
                        Vector2 dir = (targetPos - (Vector2)cannonOrder[i].position).normalized;
                        // 3점사
                        SpawnProjectile(cannonOrder[i].position, dir, speed: 7.4f, sprite: _laserBoltSprite, scale: 1.35f, isRot: false);
                        yield return new WaitForSeconds(0.05f);
                        SpawnProjectile(cannonOrder[i].position, dir, speed: 7.8f, sprite: _laserBoltSprite, scale: 1.35f, isRot: false);
                        yield return new WaitForSeconds(0.05f);
                        SpawnProjectile(cannonOrder[i].position, dir, speed: 8.2f, sprite: _laserBoltSprite, scale: 1.35f, isRot: false);
                    }
                    yield return new WaitForSeconds(0.08f);
                }
                yield return new WaitForSeconds(0.18f);
            }

            yield return new WaitForSeconds(0.35f);

            if (_state != BossState.Active) yield break;

            // 2단계: 중앙 코어 2중 성단 방사포 사격 (비타겟팅 3배 증강: 1차 18발 + 2차 15발 = 33발)
            Vector3 corePos = _centerCore != null ? _centerCore.position : transform.position;

            // 1차 링: 18방향 (-65도 ~ +65도)
            int ring1Count = 18;
            for (int i = 0; i < ring1Count; i++)
            {
                float t = (float)i / (ring1Count - 1);
                float angle = Mathf.Lerp(-65f, 65f, t);
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.down;
                SpawnProjectile(corePos, dir, speed: 7.2f, sprite: _starBulletSprite, scale: 1.35f, isRot: true);
            }

            yield return new WaitForSeconds(0.22f);

            if (_state != BossState.Active) yield break;

            // 2차 링: 엇갈린 15방향 (-60도 ~ +60도)
            int ring2Count = 15;
            for (int i = 0; i < ring2Count; i++)
            {
                float t = (float)i / (ring2Count - 1);
                float angle = Mathf.Lerp(-60f, 60f, t);
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.down;
                SpawnProjectile(corePos, dir, speed: 7.7f, sprite: _starBulletSprite, scale: 1.4f, isRot: true);
            }
        }

        private void SpawnProjectile(Vector2 pos, Vector2 dir, float speed, Sprite sprite, float scale, bool isRot, float growthRate = 0f, float maxScale = 3.5f)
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

            if (growthRate > 0f)
            {
                obs.SetGrowth(growthRate, maxScale);
            }

            if (isRot)
            {
                projObj.AddComponent<SimpleRotate>();
            }
        }

        #endregion

        protected override void OnDestroy()
        {
            base.OnDestroy();
        }
    }
}
