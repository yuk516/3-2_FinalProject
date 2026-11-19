using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Obstacles;
using FallingDodger.Player;
using FallingDodger.Utils;

namespace FallingDodger.Boss
{
    /// <summary>
    /// 4단계 보스: 차원의 군주 [카오스 엠페러] (Chaos Emperor - Dimensional Overlord)
    /// 30초 생존 후 시네마틱 카메라 인트로(상단 클로즈업 -> 전장 줌아웃)와 함께 강림하며,
    /// 1) 360도 나선 소용돌이 이중 탄막 (총 72발: 시계 36발 + 반시계 36발)
    /// 2) 차원 붕괴 & 상하 중력 협공 탄막 (총 49발: 상하 48발 + 거대 카오스 보이드 구체 1기)
    /// 3) 종말의 삼중 동심원 및 십자 광선 폭풍 (총 64발: 16+18+20 동심원 54발 + 외측 날개 10발)
    /// 2배 밀도의 압도적인 탄막을 전개하며, 25초간 생존(코어 100% 과열) 시 시공간 특이점 붕괴와 함께 대량의 골드(+800G)를 드롭합니다.
    /// </summary>
    public class Stage4BossChaosEmperor : BossBase
    {
        [Header("보스 스프라이트 리소스")]
        [SerializeField] private Sprite _hullSprite;
        [SerializeField] private Sprite _coreSprite;
        [SerializeField] private Sprite _wingCannonSprite;
        [SerializeField] private Sprite _thrusterSprite;
        [SerializeField] private Sprite _laserBoltSprite;
        [SerializeField] private Sprite _voidSphereSprite;
        [SerializeField] private Sprite _chaosStarSprite;

        private Transform _outerLeftWing;
        private Transform _innerLeftWing;
        private Transform _innerRightWing;
        private Transform _outerRightWing;
        private Transform _centerCore;

        private Transform _leftThruster;
        private Transform _rightThruster;

        private void Awake()
        {
            _bossName = "CHAOS EMPEROR";
            _bossTitle = "DIMENSIONAL OVERLORD";
            _battleDuration = 25f;
            _rewardGold = 800;
            _spawnPosition = new Vector2(0f, 11f);
            _battlePosition = new Vector2(0f, 4.8f);

            LoadSprites();
            BuildBossVisuals();
        }

        private void LoadSprites()
        {
#if UNITY_EDITOR
            if (_hullSprite == null)
                _hullSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Enemies/enemyBlack5.png");
            if (_coreSprite == null)
                _coreSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/ufoYellow.png");
            if (_wingCannonSprite == null)
                _wingCannonSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Enemies/enemyBlack1.png");
            if (_thrusterSprite == null)
                _thrusterSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/fire14.png");
            if (_laserBoltSprite == null)
                _laserBoltSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserBlue01.png");
            if (_voidSphereSprite == null)
                _voidSphereSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/shield1.png");
            if (_chaosStarSprite == null)
                _chaosStarSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserBlue08.png");
#endif
        }

        private void BuildBossVisuals()
        {
            // 1. 거대 보스 본체 (Black Dreadnought Hull, Scale 4.0x)
            GameObject hullObj = new GameObject("BossHull_Chaos");
            hullObj.transform.SetParent(transform, false);
            hullObj.transform.localScale = new Vector3(4.0f, 4.0f, 1f);

            SpriteRenderer hullSr = hullObj.AddComponent<SpriteRenderer>();
            hullSr.sprite = _hullSprite;
            hullSr.sortingOrder = 10;
            hullSr.color = new Color(0.85f, 0.85f, 1.0f); // 미세한 보이드 블루 틴트

            // 2. 중심 카오스 코어 (황금/청색 에너지가 교차 회전하는 싱귤래리티)
            GameObject coreObj = new GameObject("ChaosCore");
            coreObj.transform.SetParent(transform, false);
            coreObj.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            coreObj.transform.localScale = new Vector3(1.7f, 1.7f, 1f);

            SpriteRenderer coreSr = coreObj.AddComponent<SpriteRenderer>();
            coreSr.sprite = _coreSprite;
            coreSr.sortingOrder = 12;
            coreSr.color = new Color(1.0f, 0.95f, 0.5f, 0.95f);
            _centerCore = coreObj.transform;

            // 3. 4기의 차원 날개/첨탑 (좌우 대칭 배치)
            _outerLeftWing = CreateWingPart("OuterLeftWing", new Vector3(-2.8f, -0.4f, 0f), 1.1f, -15f);
            _innerLeftWing = CreateWingPart("InnerLeftWing", new Vector3(-1.4f, -0.7f, 0f), 0.95f, -8f);
            _innerRightWing = CreateWingPart("InnerRightWing", new Vector3(1.4f, -0.7f, 0f), 0.95f, 8f);
            _outerRightWing = CreateWingPart("OuterRightWing", new Vector3(2.8f, -0.4f, 0f), 1.1f, 15f);

            // 4. 트윈 보이드 부스터
            _leftThruster = CreateThruster("Thruster_L", new Vector3(-1.0f, 2.3f, 0f));
            _rightThruster = CreateThruster("Thruster_R", new Vector3(1.0f, 2.3f, 0f));
        }

        private Transform CreateWingPart(string name, Vector3 localPos, float scale, float rotZ)
        {
            GameObject wing = new GameObject(name);
            wing.transform.SetParent(transform, false);
            wing.transform.localPosition = localPos;
            wing.transform.localScale = new Vector3(scale, scale, 1f);
            wing.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);

            SpriteRenderer sr = wing.AddComponent<SpriteRenderer>();
            sr.sprite = _wingCannonSprite;
            sr.sortingOrder = 11;
            sr.color = new Color(0.7f, 0.75f, 0.9f);
            return wing.transform;
        }

        private Transform CreateThruster(string name, Vector3 localPos)
        {
            GameObject thruster = new GameObject(name);
            thruster.transform.SetParent(transform, false);
            thruster.transform.localPosition = localPos;
            thruster.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            thruster.transform.localScale = new Vector3(1.6f, 2.2f, 1f);

            SpriteRenderer sr = thruster.AddComponent<SpriteRenderer>();
            sr.sprite = _thrusterSprite;
            sr.sortingOrder = 9;
            sr.color = new Color(0.3f, 0.8f, 1.0f, 0.9f); // 네온 시안/보이드 불꽃
            return thruster.transform;
        }

        protected override void Update()
        {
            base.Update();

            if (_centerCore != null)
            {
                // 코어의 고속 회전 및 위상 파동
                _centerCore.Rotate(0f, 0f, 90f * Time.deltaTime);
                float pulse = 1.6f + Mathf.Sin(Time.time * 6f) * 0.15f;
                _centerCore.localScale = new Vector3(pulse, pulse, 1f);
            }

            if (_leftThruster != null && _rightThruster != null)
            {
                float tScale = 2.0f + Mathf.PingPong(Time.time * 7f, 0.5f);
                _leftThruster.localScale = new Vector3(1.6f, tScale, 1f);
                _rightThruster.localScale = new Vector3(1.6f, tScale, 1f);
            }
        }

        protected override IEnumerator BattleRoutine()
        {
            int patternIndex = 0;

            while (_state == BossState.Active)
            {
                switch (patternIndex)
                {
                    case 0:
                        yield return StartCoroutine(Pattern1_OmniSpiralVortex());
                        break;
                    case 1:
                        yield return StartCoroutine(Pattern2_GravityCollapseAndDualBarrage());
                        break;
                    case 2:
                        yield return StartCoroutine(Pattern3_ChaosApocalypseConcentricRings());
                        break;
                }

                if (_state != BossState.Active) yield break;

                // 다음 패턴 전 쿨다운
                yield return new WaitForSeconds(1.1f);
                patternIndex = (patternIndex + 1) % 3;
            }
        }

        /// <summary>
        /// 패턴 1: 360도 나선 소용돌이 이중 탄막 (총 72발)
        /// 중앙 코어에서 시계 방향 36발 + 반시계 방향 36발이 고속으로 꼬이며 회전 방출
        /// 회피 틈새를 찾아 파고들어야 하는 정통 탄막 패턴
        /// </summary>
        private IEnumerator Pattern1_OmniSpiralVortex()
        {
            Vector3 origin = _centerCore != null ? _centerCore.position : transform.position;

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(duration: 0.35f, magnitude: 0.15f);
            }

            int waves = 18; // 18회 x 4발 = 72발
            float cwAngle = 0f;
            float ccwAngle = 180f;

            for (int w = 0; w < waves; w++)
            {
                if (_state != BossState.Active) yield break;

                // 시계 방향 스트림 2갈래 (각도 + 180도 대칭)
                Vector2 cwDir1 = Quaternion.Euler(0f, 0f, cwAngle) * Vector2.down;
                Vector2 cwDir2 = Quaternion.Euler(0f, 0f, cwAngle + 180f) * Vector2.down;
                SpawnProjectile(origin, cwDir1, speed: 7.0f, sprite: _laserBoltSprite, scale: 1.4f, isRot: false);
                SpawnProjectile(origin, cwDir2, speed: 7.0f, sprite: _laserBoltSprite, scale: 1.4f, isRot: false);

                // 반시계 방향 스트림 2갈래 (각도 + 180도 대칭)
                Vector2 ccwDir1 = Quaternion.Euler(0f, 0f, ccwAngle) * Vector2.down;
                Vector2 ccwDir2 = Quaternion.Euler(0f, 0f, ccwAngle + 180f) * Vector2.down;
                SpawnProjectile(origin, ccwDir1, speed: 6.5f, sprite: _chaosStarSprite, scale: 1.4f, isRot: true);
                SpawnProjectile(origin, ccwDir2, speed: 6.5f, sprite: _chaosStarSprite, scale: 1.4f, isRot: true);

                cwAngle += 22f;
                ccwAngle -= 22f;

                yield return new WaitForSeconds(0.085f);
            }
        }

        /// <summary>
        /// 패턴 2: 차원 붕괴 & 상하 중력 협공 탄막
        /// 1) 상단 보스 첨탑에서 하향 24발의 중력 레이저 융단 폭격
        /// 2) 하단 화면 밖(Y: -8.5)에서 상향 왜곡 탄환 역류 (중앙 및 측면 안전 통로 확보)
        /// 3) 중앙에서 서서히 팽창(1.4x -> 3.8x)하며 낙하하는 카오스 보이드 싱귤래리티 1기
        /// </summary>
        private IEnumerator Pattern2_GravityCollapseAndDualBarrage()
        {
            Vector3 origin = _centerCore != null ? _centerCore.position : transform.position;

            // 1단계: 중심 카오스 보이드 싱귤래리티 생성 (팽창형 구체: 1.4x -> 3.8x)
            SpawnProjectile(origin, Vector2.down, speed: 2.4f, sprite: _voidSphereSprite, scale: 1.4f, isRot: true, growthRate: 0.65f, maxScale: 3.8f, tint: new Color(0.2f, 0.4f, 1.0f, 0.85f));

            yield return new WaitForSeconds(0.35f);

            if (_state != BossState.Active) yield break;

            // 2단계: 하단 역류 탄막 (화면 밖 Y: -8.5f에서 올라오며, 반응 및 회피 가능한 안전 통로 형성)
            for (int i = 0; i < 24; i++)
            {
                if (_state != BossState.Active) yield break;

                // 안전 통로 (Gaps): 중앙 통로 (i: 10, 11, 12, 13 = 폭 2.2m 이상) 및 좌우 회피 통로 (i: 4, 5 및 18, 19)
                if ((i >= 10 && i <= 13) || i == 4 || i == 5 || i == 18 || i == 19)
                {
                    continue; // 빈 공간 형성으로 회피 기동 가능
                }

                float startX = Mathf.Lerp(-6.2f, 6.2f, (float)i / 23f);
                Vector3 bottomPos = new Vector3(startX, -8.5f, 0f);
                Vector2 upDir = Vector2.up;
                SpawnProjectile(bottomPos, upDir, speed: 5.2f, sprite: _chaosStarSprite, scale: 1.35f, isRot: true);

                if (i % 5 == 0) yield return new WaitForSeconds(0.045f);
            }

            yield return new WaitForSeconds(0.25f);

            if (_state != BossState.Active) yield break;

            // 3단계: 상단 4개 날개 포탑에서 하향 교차 24발 (6발 x 4개 날개)
            Transform[] wings = new Transform[] { _outerLeftWing, _innerLeftWing, _innerRightWing, _outerRightWing };
            for (int burst = 0; burst < 6; burst++)
            {
                if (_state != BossState.Active) yield break;

                for (int w = 0; w < wings.Length; w++)
                {
                    if (wings[w] != null)
                    {
                        float angleOffset = (burst % 2 == 0 ? 1 : -1) * (10f + w * 4f);
                        Vector2 downDir = Quaternion.Euler(0f, 0f, angleOffset) * Vector2.down;
                        SpawnProjectile(wings[w].position, downDir, speed: 7.6f, sprite: _laserBoltSprite, scale: 1.4f, isRot: false);
                    }
                }
                yield return new WaitForSeconds(0.12f);
            }
        }

        /// <summary>
        /// 패턴 3: 종말의 삼중 동심원 및 십자 광선 폭풍 (총 64발)
        /// 1) 1차 동심원 16방향 확산 (16발)
        /// 2) 2차 동심원 18방향 위상 엇갈림 확산 (18발)
        /// 3) 3차 동심원 20방향 전방위 고속 폭풍 (20발)
        /// 4) 외측 첨탑에서 플레이어 둘레를 조준하는 십자 포격 10발 (총 64발)
        /// </summary>
        private IEnumerator Pattern3_ChaosApocalypseConcentricRings()
        {
            Vector3 origin = _centerCore != null ? _centerCore.position : transform.position;

            // 1단계: 1차 동심원 (16발, 속도 6.2f)
            FireRadialRing(origin, 16, 0f, 6.2f, _chaosStarSprite, 1.35f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.25f, 0.12f);

            yield return new WaitForSeconds(0.35f);

            if (_state != BossState.Active) yield break;

            // 2단계: 2차 동심원 (18발, 각도 오프셋 10도, 속도 7.0f)
            FireRadialRing(origin, 18, 10f, 7.0f, _laserBoltSprite, 1.45f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.25f, 0.14f);

            yield return new WaitForSeconds(0.35f);

            if (_state != BossState.Active) yield break;

            // 3단계: 3차 동심원 (20발, 각도 오프셋 20도, 속도 7.8f)
            FireRadialRing(origin, 20, 20f, 7.8f, _chaosStarSprite, 1.5f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.35f, 0.18f);

            yield return new WaitForSeconds(0.25f);

            if (_state != BossState.Active) yield break;

            // 4단계: 외측 첨탑 십자 포격 10발 (외측 좌/우 각 5발)
            for (int i = 0; i < 5; i++)
            {
                if (_state != BossState.Active) yield break;

                if (_outerLeftWing != null)
                {
                    Vector2 lDir = Quaternion.Euler(0f, 0f, -25f + i * 12f) * Vector2.down;
                    SpawnProjectile(_outerLeftWing.position, lDir, speed: 8.2f, sprite: _laserBoltSprite, scale: 1.4f, isRot: false);
                }

                if (_outerRightWing != null)
                {
                    Vector2 rDir = Quaternion.Euler(0f, 0f, 25f - i * 12f) * Vector2.down;
                    SpawnProjectile(_outerRightWing.position, rDir, speed: 8.2f, sprite: _laserBoltSprite, scale: 1.4f, isRot: false);
                }

                yield return new WaitForSeconds(0.08f);
            }
        }

        private void FireRadialRing(Vector3 origin, int count, float offsetAngle, float speed, Sprite sprite, float scale)
        {
            float step = 360f / count;
            for (int i = 0; i < count; i++)
            {
                float angle = offsetAngle + i * step;
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.down;
                SpawnProjectile(origin, dir, speed, sprite, scale, isRot: true);
            }
        }

        private void SpawnProjectile(Vector2 pos, Vector2 dir, float speed, Sprite sprite, float scale, bool isRot, float growthRate = 0f, float maxScale = 3.8f, Color? tint = null)
        {
            GameObject projObj = new GameObject("Boss_Projectile");
            projObj.transform.position = pos;
            projObj.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = projObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 6;
            if (tint.HasValue)
            {
                sr.color = tint.Value;
            }

            CircleCollider2D col = projObj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;

            FallingObstacle obs = projObj.AddComponent<FallingObstacle>();
            obs.Initialize(dir.normalized, speed, damage: 1);

            if (growthRate > 0f)
            {
                obs.SetGrowth(growthRate, maxScale);
            }

            if (isRot)
            {
                projObj.AddComponent<SimpleRotate>();
            }
        }
    }
}
