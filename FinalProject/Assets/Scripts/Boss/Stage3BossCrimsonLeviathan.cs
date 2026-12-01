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

        // 바닥 역류 고시인성 사전 경고 오브젝트 및 프로시저럴 스프라이트 캐시
        private readonly List<GameObject> _activeSurgeWarnings = new List<GameObject>();
        private static Sprite _surgeWarnLaneSprite;
        private static Sprite _surgeWarnChevronSprite;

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
        /// 패턴 1: 고시인성 사전 경고 바닥 역류 서지 파동 & 3배 증강 상하 협공 화염 탄막
        /// 1) 1.0초간 네온 옐로우/레드 수직 경고 레인 + 상향 화살표 비콘 점멸 후 6개 레인 x 3연발(18발) 역류
        /// 2) 보스 상단에서 쏟아지는 부채꼴 3연속 x 2단계 (42발 + 42발 = 84발)
        /// 3) 중앙 융해로 3갈래 집중 연사 (6회 x 3발 = 18발)
        /// </summary>
        private IEnumerator Pattern1_FloorSurgeAndDownwardBarrage()
        {
            // 1단계: 바닥 역류 6개 레인 사전 고시인성 경고 연출 (1.0초) -> 중앙(-2.0f ~ 2.0f, 폭 4.0m) 안전 통로 명확화
            float[] surgeLanes = new float[] { -4.6f, -3.3f, -2.0f, 2.0f, 3.3f, 4.6f };
            yield return StartCoroutine(ShowFloorSurgeWarningsRoutine(surgeLanes, warningDuration: 1.0f));

            if (_state != BossState.Active) yield break;

            // 경고 종료 즉시 각 경고 레인에서 3연발(3배 증강 = 총 18발) 역류 탄환 발사
            for (int burst = 0; burst < 3; burst++)
            {
                if (_state != BossState.Active) yield break;

                for (int i = 0; i < surgeLanes.Length; i++)
                {
                    Vector2 spawnPos = new Vector2(surgeLanes[i], -8.5f);
                    SpawnProjectile(spawnPos, Vector2.up, speed: 5.5f + burst * 0.35f, sprite: _starBulletSprite, scale: 1.3f, isRot: true);
                }

                if (burst < 2) yield return new WaitForSeconds(0.16f);
            }

            yield return new WaitForSeconds(0.35f);

            if (_state != BossState.Active) yield break;

            // 2단계: 상단 보스에서 쏟아지는 1차 부채꼴 3연속 파동 (14발 x 3 = 42발, 3배 증강)
            Vector3 origin = _centerCore != null ? _centerCore.position : transform.position;
            for (int wave = 0; wave < 3; wave++)
            {
                if (_state != BossState.Active) yield break;
                float shift = (wave - 1) * 4f;
                FireFan(origin, 14, -48f + shift, 48f + shift, speed: 7.0f + wave * 0.3f, scale: 1.3f);
                yield return new WaitForSeconds(0.13f);
            }

            yield return new WaitForSeconds(0.18f);

            if (_state != BossState.Active) yield break;

            // 3단계: 2차 엇갈린 부채꼴 3연속 파동 (14발 x 3 = 42발, 3배 증강)
            for (int wave = 0; wave < 3; wave++)
            {
                if (_state != BossState.Active) yield break;
                float shift = (wave - 1) * 5f;
                FireFan(origin, 14, -54f + shift, 54f + shift, speed: 7.5f + wave * 0.3f, scale: 1.35f);
                yield return new WaitForSeconds(0.13f);
            }

            yield return new WaitForSeconds(0.24f);

            if (_state != BossState.Active) yield break;

            // 4단계: 중앙 융해로 고속 집중 6연사 x 3갈래 (총 18발, 3배 증강)
            float[] focusSpread = { -10f, 0f, 10f };
            for (int i = 0; i < 6; i++)
            {
                if (_state != BossState.Active) yield break;
                float baseAngle = Random.Range(-12f, 12f);
                foreach (float deg in focusSpread)
                {
                    Vector2 dir = Quaternion.Euler(0f, 0f, baseAngle + deg) * Vector2.down;
                    SpawnProjectile(origin, dir, speed: 8.5f, sprite: _laserBoltSprite, scale: 1.35f, isRot: false);
                }
                yield return new WaitForSeconds(0.09f);
            }
        }

        private IEnumerator ShowFloorSurgeWarningsRoutine(float[] lanes, float warningDuration)
        {
            ClearSurgeWarnings();
            EnsureSurgeWarningSprites();

            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.HazardPulse, 1.0f);
            }

            List<SpriteRenderer> laneRenderers = new List<SpriteRenderer>();
            List<SpriteRenderer> beaconRenderers = new List<SpriteRenderer>();
            List<Transform> beaconTransforms = new List<Transform>();

            for (int i = 0; i < lanes.Length; i++)
            {
                float x = lanes[i];

                GameObject root = new GameObject($"Boss_FloorSurgeWarn_{i}");
                root.transform.position = new Vector3(x, 0f, 0f);
                _activeSurgeWarnings.Add(root);

                // 얇고 깔끔한 수직 위험 가이드선 (플레이 시야 방해 최소화)
                GameObject laneObj = new GameObject("WarnLane");
                laneObj.transform.SetParent(root.transform, false);
                laneObj.transform.localPosition = Vector3.zero;
                laneObj.transform.localScale = new Vector3(0.18f, 16.5f, 1f);
                SpriteRenderer laneSr = laneObj.AddComponent<SpriteRenderer>();
                laneSr.sprite = _surgeWarnLaneSprite;
                laneSr.sortingOrder = 19;
                laneSr.color = new Color(1f, 0.9f, 0.15f, 0.28f);
                laneRenderers.Add(laneSr);

                // 바닥 상향 컴팩트 화살표 비콘 (플레이어 아래 Y=-6.6에 깔끔하게 점멸)
                GameObject beaconObj = new GameObject("WarnBeacon");
                beaconObj.transform.SetParent(root.transform, false);
                beaconObj.transform.localPosition = new Vector3(0f, -6.6f, 0f);
                beaconObj.transform.localScale = Vector3.one * 0.68f;
                SpriteRenderer beaconSr = beaconObj.AddComponent<SpriteRenderer>();
                beaconSr.sprite = _surgeWarnChevronSprite;
                beaconSr.sortingOrder = 21;
                beaconSr.color = new Color(1f, 0.98f, 0.2f, 0.95f);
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
                float scale = Mathf.Lerp(0.65f, 0.84f, progress) * (flash ? 1.06f : 0.94f);

                for (int i = 0; i < laneRenderers.Count; i++)
                {
                    if (laneRenderers[i] != null)
                    {
                        laneRenderers[i].color = flash
                            ? new Color(1f, 0.95f, 0.15f, 0.30f)
                            : new Color(1f, 0.18f, 0.08f, 0.14f);
                    }
                    if (beaconRenderers[i] != null)
                    {
                        beaconRenderers[i].color = flash
                            ? new Color(1f, 1f, 0.25f, 0.95f)
                            : new Color(1f, 0.2f, 0.05f, 0.85f);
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
                        if (dist < 0.25f) alpha = dash ? 1.0f : 0.45f;
                        else if (dist < 0.88f) alpha = (1f - dist) * (dash ? 0.6f : 0.25f);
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

                // 조준 저격탄 발사 (캐릭터 타겟팅 탄막 -> 기존 1발 유지)
                SpawnProjectile(corePos, aimDir, speed: 9.2f, sprite: _laserBoltSprite, scale: 1.6f, isRot: false);

                // 저격 순간 코어 주변에서 24방향 확산탄 폭발 (비타겟팅 3배 증강: 8발 -> 24발)
                for (int i = 0; i < 24; i++)
                {
                    float angle = i * 15f;
                    Vector2 burstDir = Quaternion.Euler(0f, 0f, angle) * Vector2.down;
                    SpawnProjectile(corePos, burstDir, speed: 6.5f, sprite: _starBulletSprite, scale: 1.25f, isRot: true);
                }

                // 양 날개 포탑에서 각 3갈래 견제 사격 (비타겟팅 3배 증강: 4발 -> 12발)
                float[] wingSpread = { -11f, 0f, 11f };
                foreach (float deg in wingSpread)
                {
                    if (_outerLeftCannon != null)
                        SpawnProjectile(_outerLeftCannon.position, Quaternion.Euler(0f, 0f, deg) * new Vector2(0.2f, -1f).normalized, speed: 7.4f, sprite: _laserBoltSprite, scale: 1.25f, isRot: false);
                    if (_outerRightCannon != null)
                        SpawnProjectile(_outerRightCannon.position, Quaternion.Euler(0f, 0f, deg) * new Vector2(-0.2f, -1f).normalized, speed: 7.4f, sprite: _laserBoltSprite, scale: 1.25f, isRot: false);
                    if (_innerLeftCannon != null)
                        SpawnProjectile(_innerLeftCannon.position, Quaternion.Euler(0f, 0f, deg) * new Vector2(0.35f, -1f).normalized, speed: 7.4f, sprite: _laserBoltSprite, scale: 1.25f, isRot: false);
                    if (_innerRightCannon != null)
                        SpawnProjectile(_innerRightCannon.position, Quaternion.Euler(0f, 0f, deg) * new Vector2(-0.35f, -1f).normalized, speed: 7.4f, sprite: _laserBoltSprite, scale: 1.25f, isRot: false);
                }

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

            // 2단계: 구체 하강 도중 24방향 혈염 폭풍 4회 연속 방사 (비타겟팅 3배 증강: 24 x 4 = 96발)
            float[] flankSpread = { -11f, 0f, 11f };
            for (int wave = 0; wave < 4; wave++)
            {
                if (_state != BossState.Active) yield break;

                float offsetAngle = wave * 7.5f;
                for (int i = 0; i < 24; i++)
                {
                    float angle = (i * 15f) + offsetAngle;
                    Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.down;
                    SpawnProjectile(corePos, dir, speed: 6.8f, sprite: _starBulletSprite, scale: 1.3f, isRot: true);
                }

                // 양현 포탑 교차탄 (비타겟팅 3배 증강: 회당 9발 x 4 = 36발)
                foreach (float deg in flankSpread)
                {
                    if (_outerLeftCannon != null)
                        SpawnProjectile(_outerLeftCannon.position, Quaternion.Euler(0f, 0f, deg) * new Vector2(0.3f, -1f).normalized, speed: 7.2f, sprite: _laserBoltSprite, scale: 1.25f, isRot: false);
                    if (_outerRightCannon != null)
                        SpawnProjectile(_outerRightCannon.position, Quaternion.Euler(0f, 0f, deg) * new Vector2(-0.3f, -1f).normalized, speed: 7.2f, sprite: _laserBoltSprite, scale: 1.25f, isRot: false);
                    if (_innerLeftCannon != null)
                        SpawnProjectile(_innerLeftCannon.position, Quaternion.Euler(0f, 0f, deg) * Vector2.down, speed: 7.2f, sprite: _laserBoltSprite, scale: 1.25f, isRot: false);
                }

                yield return new WaitForSeconds(0.28f);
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
}
