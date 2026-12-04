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

        // 하단 역류 사전 경고 오브젝트 및 프로시저럴 스프라이트 캐시
        private readonly List<GameObject> _activeSurgeWarnings = new List<GameObject>();
        private static Sprite _surgeWarnLaneSprite;
        private static Sprite _surgeWarnChevronSprite;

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
            if (_hullSprite == null)
                _hullSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Enemies/enemyBlack5");
            if (_coreSprite == null)
                _coreSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/ufoYellow");
            if (_wingCannonSprite == null)
                _wingCannonSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Enemies/enemyBlack1");
            if (_thrusterSprite == null)
                _thrusterSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Effects/fire14");
            if (_laserBoltSprite == null)
                _laserBoltSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Lasers/laserBlue01");
            if (_voidSphereSprite == null)
                _voidSphereSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Effects/shield1");
            if (_chaosStarSprite == null)
                _chaosStarSprite = ResourceAssetLoader.LoadSprite("Sprites/Kenney_SpaceShooter/PNG/Lasers/laserBlue08");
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
        /// 패턴 1: 360도 나선 소용돌이 4중 교차 탄막 (2배 증강: 총 144발)
        /// 중앙 코어에서 시계 방향 4갈래(72발) + 반시계 방향 4갈래(72발)가 고속으로 꼬이며 회전 방출
        /// </summary>
        private IEnumerator Pattern1_OmniSpiralVortex()
        {
            Vector3 origin = _centerCore != null ? _centerCore.position : transform.position;

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(duration: 0.35f, magnitude: 0.15f);
            }

            int waves = 18; // 18회 x 8발 = 144발 (기존 72발의 2배)
            float cwAngle = 0f;
            float ccwAngle = 45f;

            for (int w = 0; w < waves; w++)
            {
                if (_state != BossState.Active) yield break;

                // 시계 방향 스트림 4갈래 (90도 등간격 대칭)
                for (int arm = 0; arm < 4; arm++)
                {
                    Vector2 cwDir = Quaternion.Euler(0f, 0f, cwAngle + arm * 90f) * Vector2.down;
                    SpawnProjectile(origin, cwDir, speed: 7.0f, sprite: _laserBoltSprite, scale: 1.3f, isRot: false);
                }

                // 반시계 방향 스트림 4갈래 (90도 등간격 대칭)
                for (int arm = 0; arm < 4; arm++)
                {
                    Vector2 ccwDir = Quaternion.Euler(0f, 0f, ccwAngle + arm * 90f) * Vector2.down;
                    SpawnProjectile(origin, ccwDir, speed: 6.5f, sprite: _chaosStarSprite, scale: 1.3f, isRot: true);
                }

                cwAngle += 18f;
                ccwAngle -= 18f;

                yield return new WaitForSeconds(0.09f);
            }
        }

        /// <summary>
        /// 패턴 2: 차원 붕괴 & 사전 경고 역류(보스 앞 일제 정지 -> 1초 뒤 플레이어 추격) & 상단 교차 폭격
        /// 1) 중심 카오스 보이드 싱귤래리티 1기 사출
        /// 2) 0.95초간 슬림 고시인성 사전 경고 후 하단 역류 탄막 16발 일제 상승
        ///    -> 보스 탄막 생성 지점(origin.y) 도달 시 일제 정지 -> 1.0초 록온 점멸 후 플레이어를 향해 추격 돌진!
        /// 3) 상단 4개 날개 포탑에서 하향 교차 24발
        /// </summary>
        private IEnumerator Pattern2_GravityCollapseAndDualBarrage()
        {
            Vector3 origin = _centerCore != null ? _centerCore.position : transform.position;
            float stopLineY = origin.y; // 보스 탄막 생성 지점 Y를 정지 기준선으로 사용

            // 1단계: 중심 카오스 보이드 싱귤래리티 생성 (팽창형 구체: 1.4x -> 3.8x)
            SpawnProjectile(origin, Vector2.down, speed: 2.4f, sprite: _voidSphereSprite, scale: 1.4f, isRot: true, growthRate: 0.65f, maxScale: 3.8f, tint: new Color(0.2f, 0.4f, 1.0f, 0.85f));

            yield return new WaitForSeconds(0.25f);

            if (_state != BossState.Active) yield break;

            // 2단계: 하단 역류 레인 산출 (중앙 i:10~13, 좌우 i:4~5 / 18~19 안전 통로 확보)
            List<float> activeLanes = new List<float>();
            for (int i = 0; i < 24; i++)
            {
                if ((i >= 10 && i <= 13) || i == 4 || i == 5 || i == 18 || i == 19)
                {
                    continue;
                }
                activeLanes.Add(Mathf.Lerp(-6.2f, 6.2f, (float)i / 23f));
            }

            // 사전 고시인성 슬림 경고선 & 바닥 화살표 0.95초 표시
            yield return StartCoroutine(ShowFloorSurgeWarningsRoutine(activeLanes, warningDuration: 0.95f));

            if (_state != BossState.Active) yield break;

            // 16발 일제 발사 -> 모두 동일한 속도(6.2f)로 상승하여 보스 탄막 생성선(stopLineY)에서 일제히 정지 -> 1.0초 후 플레이어 추격!
            for (int i = 0; i < activeLanes.Count; i++)
            {
                Vector3 bottomPos = new Vector3(activeLanes[i], -8.5f, 0f);
                SpawnReverseStopAndChaseProjectile(bottomPos, stopLineY, riseSpeed: 6.2f, pauseDuration: 1.0f, chaseSpeed: 6.8f, scale: 1.35f);
            }

            yield return new WaitForSeconds(0.4f);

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

        private IEnumerator ShowFloorSurgeWarningsRoutine(List<float> lanes, float warningDuration)
        {
            ClearSurgeWarnings();
            EnsureSurgeWarningSprites();

            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.HazardPulse, 0.95f);
            }

            List<SpriteRenderer> laneRenderers = new List<SpriteRenderer>();
            List<SpriteRenderer> beaconRenderers = new List<SpriteRenderer>();
            List<Transform> beaconTransforms = new List<Transform>();

            for (int i = 0; i < lanes.Count; i++)
            {
                float x = lanes[i];

                GameObject root = new GameObject($"Boss4_FloorSurgeWarn_{i}");
                root.transform.position = new Vector3(x, 0f, 0f);
                _activeSurgeWarnings.Add(root);

                // 시야 방해 없는 슬림 수직 가이드선
                GameObject laneObj = new GameObject("WarnLane");
                laneObj.transform.SetParent(root.transform, false);
                laneObj.transform.localPosition = Vector3.zero;
                laneObj.transform.localScale = new Vector3(0.14f, 16.5f, 1f);
                SpriteRenderer laneSr = laneObj.AddComponent<SpriteRenderer>();
                laneSr.sprite = _surgeWarnLaneSprite;
                laneSr.sortingOrder = 19;
                laneSr.color = new Color(0.55f, 0.9f, 1f, 0.24f);
                laneRenderers.Add(laneSr);

                // 바닥 상향 컴팩트 화살표 비콘
                GameObject beaconObj = new GameObject("WarnBeacon");
                beaconObj.transform.SetParent(root.transform, false);
                beaconObj.transform.localPosition = new Vector3(0f, -6.6f, 0f);
                beaconObj.transform.localScale = Vector3.one * 0.62f;
                SpriteRenderer beaconSr = beaconObj.AddComponent<SpriteRenderer>();
                beaconSr.sprite = _surgeWarnChevronSprite;
                beaconSr.sortingOrder = 21;
                beaconSr.color = new Color(1f, 0.95f, 0.25f, 0.95f);
                beaconRenderers.Add(beaconSr);
                beaconTransforms.Add(beaconObj.transform);
            }

            float elapsed = 0f;
            bool flash = false;
            while (elapsed < warningDuration)
            {
                if (_state != BossState.Active)
                {
                    ClearSurgeWarnings();
                    yield break;
                }

                flash = !flash;
                float progress = elapsed / warningDuration;
                float scale = Mathf.Lerp(0.58f, 0.76f, progress) * (flash ? 1.06f : 0.94f);

                for (int i = 0; i < laneRenderers.Count; i++)
                {
                    if (laneRenderers[i] != null)
                    {
                        laneRenderers[i].color = flash
                            ? new Color(1f, 0.92f, 0.2f, 0.26f)
                            : new Color(0.45f, 0.25f, 1f, 0.12f);
                    }
                    if (beaconRenderers[i] != null)
                    {
                        beaconRenderers[i].color = flash
                            ? new Color(1f, 0.98f, 0.25f, 0.95f)
                            : new Color(1f, 0.25f, 0.2f, 0.85f);
                    }
                    if (beaconTransforms[i] != null)
                    {
                        beaconTransforms[i].localScale = Vector3.one * scale;
                    }
                }

                float step = progress > 0.65f ? 0.065f : 0.11f;
                yield return new WaitForSeconds(step);
                elapsed += step;
            }

            ClearSurgeWarnings();
        }

        private void ClearSurgeWarnings()
        {
            for (int i = 0; i < _activeSurgeWarnings.Count; i++)
            {
                if (_activeSurgeWarnings[i] != null)
                {
                    Destroy(_activeSurgeWarnings[i]);
                }
            }
            _activeSurgeWarnings.Clear();
        }

        private static void EnsureSurgeWarningSprites()
        {
            if (_surgeWarnLaneSprite == null)
            {
                Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[32 * 32];
                for (int y = 0; y < 32; y++)
                {
                    bool dash = (y % 8) < 5;
                    for (int x = 0; x < 32; x++)
                    {
                        float dist = Mathf.Abs(x - 15.5f) / 15.5f;
                        float alpha = 0f;
                        if (dist < 0.25f) alpha = dash ? 1.0f : 0.4f;
                        else if (dist < 0.88f) alpha = (1f - dist) * (dash ? 0.55f : 0.22f);
                        pixels[y * 32 + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                _surgeWarnLaneSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
            }

            if (_surgeWarnChevronSprite == null)
            {
                int size = 64;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float nx = (x - size * 0.5f) / (size * 0.5f);
                        float ny = (y - size * 0.5f) / (size * 0.5f);
                        float absX = Mathf.Abs(nx);

                        bool upperArrow = (ny <= 0.85f - absX * 0.95f) && (ny >= 0.45f - absX * 0.95f) && absX < 0.85f;
                        bool lowerArrow = (ny <= 0.20f - absX * 0.95f) && (ny >= -0.20f - absX * 0.95f) && absX < 0.72f;
                        bool outline = (!upperArrow && !lowerArrow) &&
                                       (((ny <= 0.93f - absX * 0.95f) && (ny >= 0.37f - absX * 0.95f) && absX < 0.92f) ||
                                        ((ny <= 0.28f - absX * 0.95f) && (ny >= -0.28f - absX * 0.95f) && absX < 0.80f));

                        if (upperArrow || lowerArrow)
                            pixels[y * size + x] = Color.white;
                        else if (outline)
                            pixels[y * size + x] = new Color(0.05f, 0.05f, 0.05f, 0.92f);
                        else
                            pixels[y * size + x] = Color.clear;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                _surgeWarnChevronSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            }
        }

        private void SpawnReverseStopAndChaseProjectile(Vector2 pos, float stopY, float riseSpeed, float pauseDuration, float chaseSpeed, float scale)
        {
            GameObject projObj = new GameObject("Boss4_ReverseStopChase");
            projObj.transform.position = pos;
            projObj.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = projObj.AddComponent<SpriteRenderer>();
            sr.sprite = _chaosStarSprite;
            sr.sortingOrder = 7;
            sr.color = new Color(0.75f, 0.45f, 1f, 0.95f);

            CircleCollider2D col = projObj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;

            ReverseStopAndChaseProjectile proj = projObj.AddComponent<ReverseStopAndChaseProjectile>();
            PlayerController cachedPlayer = GetPlayer();
            proj.InitializeStopAndChase(stopY, riseSpeed, pauseDuration, chaseSpeed, damage: 1, targetTransform: cachedPlayer != null ? cachedPlayer.transform : null);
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

        protected override IEnumerator DefeatSequenceRoutine()
        {
            ClearSurgeWarnings();
            yield return base.DefeatSequenceRoutine();
        }

        protected override void OnDestroy()
        {
            ClearSurgeWarnings();
            base.OnDestroy();
        }
    }

    /// <summary>
    /// [4단계 보스 시그니처] 바닥 역류 -> 보스 탄막 생성 지점(stopY)에서 일제 정지 -> 1초 대기 -> 플레이어 추격 전환 탄막
    /// </summary>
    public class ReverseStopAndChaseProjectile : FallingDodger.Obstacles.ObstacleBase
    {
        private enum Phase { Rising, Paused, Chasing }

        private Phase _phase = Phase.Rising;
        private float _stopY = 4.8f;
        private float _pauseDuration = 1.0f;
        private float _chaseSpeed = 6.8f;
        private float _pauseTimer = 0f;
        private float _chaseElapsed = 0f;
        private float _turnRate = 1.65f;
        private float _trackingDuration = 1.6f;

        private Vector3 _baseScale;
        private SpriteRenderer _sr;
        private Transform _playerTransform;

        public void InitializeStopAndChase(float stopY, float riseSpeed, float pauseDuration, float chaseSpeed, int damage = 1, Transform targetTransform = null)
        {
            _stopY = stopY;
            _pauseDuration = pauseDuration;
            _chaseSpeed = chaseSpeed;
            _baseScale = transform.localScale;
            _sr = GetComponent<SpriteRenderer>();
            _playerTransform = targetTransform;

            if (_playerTransform == null)
            {
                var player = FindAnyObjectByType<FallingDodger.Player.PlayerController>();
                if (player != null) _playerTransform = player.transform;
            }

            Initialize(Vector2.up, riseSpeed, damage);
        }

        protected override void Update()
        {
            if (!_isActive) return;

            switch (_phase)
            {
                case Phase.Rising:
                    transform.Translate(Vector2.up * (_speed * Time.deltaTime), Space.World);
                    transform.Rotate(Vector3.forward, 150f * Time.deltaTime);

                    if (transform.position.y >= _stopY)
                    {
                        Vector3 p = transform.position;
                        p.y = _stopY;
                        transform.position = p;
                        _phase = Phase.Paused;
                        _pauseTimer = 0f;
                    }
                    break;

                case Phase.Paused:
                    _pauseTimer += Time.deltaTime;
                    // 일제 정지 1초 동안 고속 회전 + 금색/적색 록온 점멸 연출
                    transform.Rotate(Vector3.forward, 540f * Time.deltaTime);
                    float pulse = 1f + Mathf.PingPong(_pauseTimer * 8f, 0.28f);
                    transform.localScale = _baseScale * pulse;

                    if (_sr != null)
                    {
                        bool flash = Mathf.FloorToInt(_pauseTimer * 12f) % 2 == 0;
                        _sr.color = flash ? new Color(1f, 0.92f, 0.25f, 1f) : new Color(1f, 0.25f, 0.2f, 1f);
                    }

                    if (_pauseTimer >= _pauseDuration)
                    {
                        _phase = Phase.Chasing;
                        _chaseElapsed = 0f;
                        transform.localScale = _baseScale * 1.1f;

                        if (_sr != null)
                        {
                            _sr.color = new Color(1f, 0.35f, 0.2f, 1f);
                        }

                        if (_playerTransform == null)
                        {
                            var player = FindAnyObjectByType<FallingDodger.Player.PlayerController>();
                            if (player != null) _playerTransform = player.transform;
                        }

                        if (_playerTransform != null)
                        {
                            _direction = ((Vector2)_playerTransform.position - (Vector2)transform.position).normalized;
                        }
                        else
                        {
                            _direction = Vector2.down;
                        }
                        _speed = _chaseSpeed;
                    }
                    break;

                case Phase.Chasing:
                    _chaseElapsed += Time.deltaTime;

                    if (_chaseElapsed < _trackingDuration && _playerTransform != null)
                    {
                        Vector2 toPlayer = ((Vector2)_playerTransform.position - (Vector2)transform.position).normalized;
                        _direction = Vector2.Lerp(_direction, toPlayer, _turnRate * Time.deltaTime).normalized;
                    }

                    transform.Translate(_direction * (_speed * Time.deltaTime), Space.World);
                    transform.Rotate(Vector3.forward, 240f * Time.deltaTime);
                    CheckScreenBounds();
                    if (Mathf.Abs(transform.position.x) > 15f) OnOutOfBounds();
                    break;
            }
        }
    }
}
