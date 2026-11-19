using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Obstacles;
using FallingDodger.Player;
using FallingDodger.Utils;

namespace FallingDodger.Boss
{
    /// <summary>
    /// 3단계 보스: 심홍의 요새 [크림슨 리바이어던] (Crimson Leviathan - Bio-Mechanical Fortress)
    /// 30초 생존 후 시네마틱 카메라 인트로(상단 클로즈업 -> 전장 줌아웃)와 함께 강림하며,
    /// 1) 바닥 역류 서지 파동 & 상하 협공 화염 탄막 (총 42발)
    /// 2) 3연속 고속 조준 저격 & 8방향 십자 확산 폭풍 (총 36발)
    /// 3) 3중 거대 팽창 혈염구 & 8방향 혈염 폭풍 (총 47발)
    /// 2배 밀도의 고난도 탄막을 전개하며, 24초간 생존(코어 100% 과열) 시 자멸 대폭발과 함께 대량의 골드(+550G)를 드롭합니다.
    /// </summary>
    public class Stage3BossCrimsonLeviathan : BossBase
    {
        [Header("보스 스프라이트 리소스")]
        [SerializeField] private Sprite _hullSprite;
        [SerializeField] private Sprite _coreSprite;
        [SerializeField] private Sprite _cannonSprite;
        [SerializeField] private Sprite _thrusterSprite;
        [SerializeField] private Sprite _laserBoltSprite;
        [SerializeField] private Sprite _crimsonSphereSprite;
        [SerializeField] private Sprite _starBulletSprite;

        private Transform _outerLeftCannon;
        private Transform _innerLeftCannon;
        private Transform _innerRightCannon;
        private Transform _outerRightCannon;
        private Transform _centerCore;

        private Transform _leftThruster;
        private Transform _rightThruster;

        private void Awake()
        {
            _bossName = "CRIMSON LEVIATHAN";
            _bossTitle = "BIO-MECHANICAL FORTRESS";
            _battleDuration = 24f;
            _rewardGold = 550;
            _spawnPosition = new Vector2(0f, 11f);
            _battlePosition = new Vector2(0f, 4.8f);

            LoadSprites();
            BuildBossVisuals();
        }

        private void LoadSprites()
        {
#if UNITY_EDITOR
            if (_hullSprite == null)
                _hullSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Enemies/enemyRed5.png");
            if (_coreSprite == null)
                _coreSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/ufoRed.png");
            if (_cannonSprite == null)
                _cannonSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Parts/gun08.png");
            if (_thrusterSprite == null)
                _thrusterSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/fire14.png");
            if (_laserBoltSprite == null)
                _laserBoltSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed01.png");
            if (_crimsonSphereSprite == null)
                _crimsonSphereSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/shield1.png");
            if (_starBulletSprite == null)
                _starBulletSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed08.png");
#endif
        }

        private void BuildBossVisuals()
        {
            // 1. 거대 붉은 요새 선체 (SpriteRenderer)
            SpriteRenderer hullRenderer = gameObject.AddComponent<SpriteRenderer>();
            hullRenderer.sprite = _hullSprite;
            hullRenderer.sortingOrder = 5;
            transform.localScale = new Vector3(3.8f, 3.8f, 1f);
            transform.rotation = Quaternion.Euler(0f, 0f, 180f);

            // 2. 중앙 심홍 플라즈마 융해로 코어
            _centerCore = CreateChildPart("CenterCore", Vector3.zero, _coreSprite, new Vector3(0.85f, 0.85f, 1f), new Color(1f, 0.25f, 0.25f, 0.95f));

            // 3. 4중 헤비 포탑 마운트
            _outerLeftCannon = CreateChildPart("OuterLeftCannon", new Vector3(-1.4f, -0.25f, 0f), _cannonSprite, new Vector3(0.95f, 0.95f, 1f), new Color(1f, 0.4f, 0.4f));
            _innerLeftCannon = CreateChildPart("InnerLeftCannon", new Vector3(-0.65f, -0.6f, 0f), _cannonSprite, new Vector3(0.95f, 0.95f, 1f), new Color(1f, 0.4f, 0.4f));
            _innerRightCannon = CreateChildPart("InnerRightCannon", new Vector3(0.65f, -0.6f, 0f), _cannonSprite, new Vector3(0.95f, 0.95f, 1f), new Color(1f, 0.4f, 0.4f));
            _outerRightCannon = CreateChildPart("OuterRightCannon", new Vector3(1.4f, -0.25f, 0f), _cannonSprite, new Vector3(0.95f, 0.95f, 1f), new Color(1f, 0.4f, 0.4f));

            // 4. 후방 듀얼 거대 추진기 화염
            _leftThruster = CreateChildPart("LeftThruster", new Vector3(-0.65f, 0.7f, 0f), _thrusterSprite, new Vector3(0.85f, 0.85f, 1f), Color.white);
            _rightThruster = CreateChildPart("RightThruster", new Vector3(0.65f, 0.7f, 0f), _thrusterSprite, new Vector3(0.85f, 0.85f, 1f), Color.white);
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

            // 융해로 코어 회전 및 강렬한 붉은 펄스
            if (_centerCore != null)
            {
                _centerCore.Rotate(Vector3.forward, -120f * Time.deltaTime);
                float corePulse = 0.85f + Mathf.PingPong(Time.time * 4f, 0.2f);
                _centerCore.localScale = new Vector3(corePulse, corePulse, 1f);
            }

            // 추진기 화염 펄스
            float pulse = 0.85f + Mathf.PingPong(Time.time * 6f, 0.35f);
            if (_leftThruster != null) _leftThruster.localScale = new Vector3(0.85f, pulse, 1f);
            if (_rightThruster != null) _rightThruster.localScale = new Vector3(0.85f, pulse, 1f);

            // 좌우 부유 이동 연출
            if (_state == BossState.Active)
            {
                float swayX = Mathf.Sin(Time.time * 1.5f) * 2.0f;
                transform.position = new Vector3(swayX, _battlePosition.y, 0f);
            }
        }

        protected override IEnumerator BattleRoutine()
        {
            yield return new WaitForSeconds(0.6f);

            while (_state == BossState.Active)
            {
                // [패턴 1]: 바닥 역류 서지 파동 & 상하 협공 화염 탄막 (총 42발)
                yield return StartCoroutine(Pattern1_FloorSurgeAndDownwardBarrage());
                yield return new WaitForSeconds(1.6f);

                if (_state != BossState.Active) break;

                // [패턴 2]: 3연속 고속 조준 저격 & 8방향 십자 확산 폭풍 (총 36발)
                yield return StartCoroutine(Pattern2_AimedSniperAndCrossburst());
                yield return new WaitForSeconds(1.8f);

                if (_state != BossState.Active) break;

                // [패턴 3]: 3중 거대 팽창 혈염구 & 8방향 혈염 폭풍 (총 47발)
                yield return StartCoroutine(Pattern3_TripleExpandingNovaAndStarstorm());
                yield return new WaitForSeconds(2.0f);
            }
        }

        #region 공격 패턴 구현

        /// <summary>
        /// 패턴 1: 바닥 역류 서지 파동 & 상하 협공 화염 탄막 (총 40발)
        /// 1) 화면 하단 밖(Y: -8.5)에서 솟구치는 상향 역류 탄환 6발 (중앙 및 측면 안전 통로 확보)
        /// 2) 보스 상단에서 쏟아지는 부채꼴 2단 화염탄 28발 (14발 + 14발)
        /// 3) 중앙 융해로 집중 탄환 6발
        /// </summary>
        private IEnumerator Pattern1_FloorSurgeAndDownwardBarrage()
        {
            // 1단계: 화면 최하단 바닥(-8.5f)에서 솟구치는 상향 역류 탄환 (중앙 및 측면 안전 통로 확보)
            // 플레이어가 -5.3f 부근에 위치하므로, 화면 밖(-8.5f)에서 여유로운 속도로 올라와 충분한 인지 및 회피 시간 제공
            float[] surgeLanes = new float[] { -4.6f, -3.3f, -2.0f, 2.0f, 3.3f, 4.6f }; // 중앙 (-2.0f ~ 2.0f, 폭 4.0m) 안전 통로
            for (int i = 0; i < surgeLanes.Length; i++)
            {
                Vector2 spawnPos = new Vector2(surgeLanes[i], -8.5f);
                SpawnProjectile(spawnPos, Vector2.up, speed: 5.2f, sprite: _starBulletSprite, scale: 1.35f, isRot: true);
            }

            yield return new WaitForSeconds(0.45f);

            if (_state != BossState.Active) yield break;

            // 2단계: 상단 보스에서 쏟아지는 부채꼴 1차 14발 (-45도 ~ +45도)
            Vector3 origin = _centerCore != null ? _centerCore.position : transform.position;
            FireFan(origin, 14, -45f, 45f, speed: 7.2f, scale: 1.4f);

            yield return new WaitForSeconds(0.24f);

            if (_state != BossState.Active) yield break;

            // 3단계: 부채꼴 2차 엇갈린 14발 (-50도 ~ +50도)
            FireFan(origin, 14, -50f, 50f, speed: 7.8f, scale: 1.45f);

            yield return new WaitForSeconds(0.28f);

            if (_state != BossState.Active) yield break;

            // 4단계: 중앙 융해로 고속 집중 6연사
            for (int i = 0; i < 6; i++)
            {
                if (_state != BossState.Active) yield break;
                float angle = Random.Range(-12f, 12f);
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.down;
                SpawnProjectile(origin, dir, speed: 8.5f, sprite: _laserBoltSprite, scale: 1.45f, isRot: false);
                yield return new WaitForSeconds(0.08f);
            }
        }

        private void FireFan(Vector3 origin, int count, float minAngle, float maxAngle, float speed, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);
                float angle = Mathf.Lerp(minAngle, maxAngle, t);
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.down;
                SpawnProjectile(origin, dir, speed, sprite: _starBulletSprite, scale: scale, isRot: true);
            }
        }

        /// <summary>
        /// 패턴 2: 3연속 고속 조준 저격 & 8방향 십자 확산 폭풍 (총 36발)
        /// 플레이어 위치를 3연속 조준하여 고속 저격탄을 발사하며, 각 저격 순간마다 8방향 확산탄이 폭발 (24발)
        /// 외측 포탑에서 12발의 양현 교차 견제탄 발사
        /// </summary>
        private IEnumerator Pattern2_AimedSniperAndCrossburst()
        {
            Vector3 corePos = _centerCore != null ? _centerCore.position : transform.position;

            for (int shot = 0; shot < 3; shot++)
            {
                if (_state != BossState.Active) yield break;

                PlayerController player = FindAnyObjectByType<PlayerController>();
                Vector2 targetPos = player != null ? (Vector2)player.transform.position : Vector2.down * 4f;
                Vector2 aimDir = (targetPos - (Vector2)corePos).normalized;

                // 조준 저격탄 발사
                SpawnProjectile(corePos, aimDir, speed: 9.2f, sprite: _laserBoltSprite, scale: 1.6f, isRot: false);

                // 저격 순간 코어 주변에서 8방향 십자 확산탄 폭발 (총 8발)
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f;
                    Vector2 burstDir = Quaternion.Euler(0f, 0f, angle) * Vector2.down;
                    SpawnProjectile(corePos, burstDir, speed: 6.5f, sprite: _starBulletSprite, scale: 1.35f, isRot: true);
                }

                // 양 날개 포탑에서 4발씩 견제 사격
                if (_outerLeftCannon != null)
                    SpawnProjectile(_outerLeftCannon.position, new Vector2(0.2f, -1f).normalized, speed: 7.4f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);
                if (_outerRightCannon != null)
                    SpawnProjectile(_outerRightCannon.position, new Vector2(-0.2f, -1f).normalized, speed: 7.4f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);
                if (_innerLeftCannon != null)
                    SpawnProjectile(_innerLeftCannon.position, new Vector2(0.35f, -1f).normalized, speed: 7.4f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);
                if (_innerRightCannon != null)
                    SpawnProjectile(_innerRightCannon.position, new Vector2(-0.35f, -1f).normalized, speed: 7.4f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);

                if (CameraShake.Instance != null)
                {
                    CameraShake.Instance.Shake(duration: 0.3f, magnitude: 0.15f);
                }

                yield return new WaitForSeconds(0.42f);
            }
        }

        /// <summary>
        /// 패턴 3: 3중 거대 팽창 혈염구 & 8방향 혈염 폭풍 (총 47발)
        /// 좌/중/우 3방향으로 최대 3.5배까지 커지는 붉은 팽창 구체 3발을 동시 사출하고,
        /// 하강하는 동안 8방향 혈염 방사탄 4회(32발) + 양현 교차탄(12발)을 쏟아붓습니다.
        /// </summary>
        private IEnumerator Pattern3_TripleExpandingNovaAndStarstorm()
        {
            Vector3 corePos = _centerCore != null ? _centerCore.position : transform.position;

            // 1단계: 3중 팽창 혈염 구체 사출 (좌, 중앙, 우)
            Vector2 leftDir = new Vector2(-0.28f, -1f).normalized;
            Vector2 centerDir = Vector2.down;
            Vector2 rightDir = new Vector2(0.28f, -1f).normalized;

            SpawnProjectile(corePos, leftDir, speed: 3.2f, sprite: _crimsonSphereSprite, scale: 1.3f, isRot: true, growthRate: 0.6f, maxScale: 3.5f);
            SpawnProjectile(corePos, centerDir, speed: 3.2f, sprite: _crimsonSphereSprite, scale: 1.3f, isRot: true, growthRate: 0.6f, maxScale: 3.5f);
            SpawnProjectile(corePos, rightDir, speed: 3.2f, sprite: _crimsonSphereSprite, scale: 1.3f, isRot: true, growthRate: 0.6f, maxScale: 3.5f);

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(duration: 0.8f, magnitude: 0.22f);
            }

            yield return new WaitForSeconds(0.35f);

            // 2단계: 구체 하강 도중 8방향 혈염 폭풍 4회 연속 방사 (8 x 4 = 32발)
            for (int wave = 0; wave < 4; wave++)
            {
                if (_state != BossState.Active) yield break;

                float offsetAngle = wave * 22.5f;
                for (int i = 0; i < 8; i++)
                {
                    float angle = (i * 45f) + offsetAngle;
                    Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.down;
                    SpawnProjectile(corePos, dir, speed: 6.8f, sprite: _starBulletSprite, scale: 1.4f, isRot: true);
                }

                // 양현 포탑 교차탄 (회당 3발 = 12발)
                if (_outerLeftCannon != null)
                    SpawnProjectile(_outerLeftCannon.position, new Vector2(0.3f, -1f).normalized, speed: 7.2f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);
                if (_outerRightCannon != null)
                    SpawnProjectile(_outerRightCannon.position, new Vector2(-0.3f, -1f).normalized, speed: 7.2f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);
                if (_innerLeftCannon != null)
                    SpawnProjectile(_innerLeftCannon.position, Vector2.down, speed: 7.2f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);

                yield return new WaitForSeconds(0.24f);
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

            if (growthRate > 0f) obs.SetGrowth(growthRate, maxScale);
            if (isRot) projObj.AddComponent<SimpleRotate>();
        }

        #endregion

        protected override void OnDestroy()
        {
            base.OnDestroy();
        }
    }
}
