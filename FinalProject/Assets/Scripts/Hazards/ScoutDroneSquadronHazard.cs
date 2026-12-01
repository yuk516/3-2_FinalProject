using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Obstacles;
using FallingDodger.Player;
using FallingDodger.Utils;

namespace FallingDodger.Hazards
{
    /// <summary>
    /// [1단계 레벨 기믹] 선봉 정찰 드론 편대 (Scout Drone Squadron)
    /// - 15초 시점에 3기 V자 편대(리더 1기 + 양익 호위 2기)로 상단 진입
    /// - 약 6.5초간 부드럽게 좌우 선회 순항하며 기체 뱅킹(기울기) 연출
    /// - 총 3회 발사 전 기수(코어) 점멸 예고 후 일제 하향 레이저 사격
    /// - 25초 보스 경보 직전 상단으로 전술 이탈
    /// </summary>
    public class ScoutDroneSquadronHazard : MonoBehaviour
    {
        [Header("정찰 드론 스프라이트 리소스")]
        [SerializeField] private Sprite _leaderHullSprite;
        [SerializeField] private Sprite _wingmanHullSprite;
        [SerializeField] private Sprite _thrusterSprite;
        [SerializeField] private Sprite _laserBoltSprite;
        [SerializeField] private Sprite _chargeCoreSprite;

        [Header("편대 비행 파라미터")]
        [SerializeField] private float _patrolY = 2.65f;
        [SerializeField] private float _swayRange = 2.3f;
        [SerializeField] private float _swaySpeed = 1.25f;
        [SerializeField] private float _patrolDuration = 6.6f;

        private class DroneUnit
        {
            public Transform Root;
            public SpriteRenderer HullSr;
            public SpriteRenderer ChargeCoreSr;
            public Transform Thruster;
            public Vector3 LocalOffset;
        }

        private readonly List<DroneUnit> _drones = new List<DroneUnit>();
        private bool _isExiting = false;
        private float _lastX = 0f;

        private void Awake()
        {
            LoadSprites();
            BuildSquadronVisuals();
        }

        private void Start()
        {
            StartCoroutine(SquadronLifecycleRoutine());
            StartCoroutine(SynchronizedVolleyRoutine());
        }

        private void LoadSprites()
        {
#if UNITY_EDITOR
            if (_leaderHullSprite == null)
                _leaderHullSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Enemies/enemyBlack2.png");
            if (_wingmanHullSprite == null)
                _wingmanHullSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Enemies/enemyBlack1.png");
            if (_thrusterSprite == null)
                _thrusterSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/fire14.png")
                                  ?? LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Effects/fire01.png");
            if (_laserBoltSprite == null)
                _laserBoltSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed01.png")
                                   ?? LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed02.png");
            if (_chargeCoreSprite == null)
                _chargeCoreSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed08.png");
#endif
        }

        private static Sprite LoadSpriteSafe(string path)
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

        private void BuildSquadronVisuals()
        {
            // V자 편대 배치: 중앙 선봉 리더(앞), 좌/우 호위 드론(뒤 양옆)
            CreateDroneUnit("ScoutLeader", new Vector3(0f, -0.35f, 0f), _leaderHullSprite, 1.05f, new Color(0.95f, 0.95f, 1f));
            CreateDroneUnit("ScoutWing_L", new Vector3(-2.35f, 0.45f, 0f), _wingmanHullSprite, 0.9f, new Color(0.85f, 0.9f, 0.98f));
            CreateDroneUnit("ScoutWing_R", new Vector3(2.35f, 0.45f, 0f), _wingmanHullSprite, 0.9f, new Color(0.85f, 0.9f, 0.98f));
        }

        private void CreateDroneUnit(string unitName, Vector3 localOffset, Sprite hullSprite, float scale, Color hullTint)
        {
            GameObject unitObj = new GameObject(unitName);
            unitObj.tag = "Obstacle";
            unitObj.transform.SetParent(transform, false);
            unitObj.transform.localPosition = localOffset;

            // 1. 드론 선체 (하향 플레이어 방향 조준)
            GameObject hullObj = new GameObject("Hull");
            hullObj.transform.SetParent(unitObj.transform, false);
            hullObj.transform.localScale = Vector3.one * scale;
            hullObj.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            SpriteRenderer hullSr = hullObj.AddComponent<SpriteRenderer>();
            hullSr.sprite = hullSprite;
            hullSr.sortingOrder = 7;
            hullSr.color = hullTint;

            // 2. 후방 추진기 불꽃 (상단 꼬리)
            Transform thrusterTr = null;
            if (_thrusterSprite != null)
            {
                GameObject thrustObj = new GameObject("Thruster");
                thrustObj.transform.SetParent(unitObj.transform, false);
                thrustObj.transform.localPosition = new Vector3(0f, 0.55f * scale, 0f);
                thrustObj.transform.localScale = Vector3.one * (0.75f * scale);
                thrustObj.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
                SpriteRenderer thrustSr = thrustObj.AddComponent<SpriteRenderer>();
                thrustSr.sprite = _thrusterSprite;
                thrustSr.sortingOrder = 6;
                thrustSr.color = new Color(0.35f, 0.85f, 1f, 0.9f); // 세련된 플라즈마 블루 추진 불꽃
                thrusterTr = thrustObj.transform;
            }

            // 3. 전방 기수 레이저 충전 코어 (사격 직전 붉게 발광)
            SpriteRenderer chargeSr = null;
            if (_chargeCoreSprite != null)
            {
                GameObject chargeObj = new GameObject("ChargeCore");
                chargeObj.transform.SetParent(unitObj.transform, false);
                chargeObj.transform.localPosition = new Vector3(0f, -0.52f * scale, 0f);
                chargeObj.transform.localScale = Vector3.one * 0.45f;
                chargeSr = chargeObj.AddComponent<SpriteRenderer>();
                chargeSr.sprite = _chargeCoreSprite;
                chargeSr.sortingOrder = 8;
                chargeSr.color = new Color(1f, 0.35f, 0.2f, 0f); // 평소 비활성(투명)
            }

            // 충돌 판정 (드론 본체 접촉 시 데미지)
            CircleCollider2D col = unitObj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f * scale;
            unitObj.AddComponent<DroneContactDamage>();

            _drones.Add(new DroneUnit
            {
                Root = unitObj.transform,
                HullSr = hullSr,
                ChargeCoreSr = chargeSr,
                Thruster = thrusterTr,
                LocalOffset = localOffset
            });
        }

        private void Update()
        {
            // 편대 이동 속도에 맞춘 자연스러운 기체 뱅킹(기울기) + 추진기 펄스 연출
            float vx = (transform.position.x - _lastX) / Mathf.Max(Time.deltaTime, 0.0001f);
            _lastX = transform.position.x;
            float targetBankZ = Mathf.Clamp(-vx * 3.5f, -14f, 14f);

            for (int i = 0; i < _drones.Count; i++)
            {
                DroneUnit unit = _drones[i];
                if (unit.Root == null) continue;

                // 부드러운 뱅킹 회전 및 각 기체 미세 호버링
                float hoverY = Mathf.Sin(Time.time * 3.2f + i * 1.4f) * 0.08f;
                unit.Root.localPosition = unit.LocalOffset + new Vector3(0f, hoverY, 0f);
                Quaternion targetRot = Quaternion.Euler(0f, 0f, targetBankZ);
                unit.Root.localRotation = Quaternion.Lerp(unit.Root.localRotation, targetRot, Time.deltaTime * 8f);

                if (unit.Thruster != null)
                {
                    float pulse = 0.72f + Mathf.PingPong(Time.time * 10f + i, 0.28f);
                    unit.Thruster.localScale = new Vector3(0.65f, pulse, 1f);
                }
            }
        }

        private IEnumerator SquadronLifecycleRoutine()
        {
            Vector3 enterStart = new Vector3(0f, 6.8f, 0f);
            Vector3 enterTarget = new Vector3(0f, _patrolY, 0f);
            transform.position = enterStart;
            _lastX = enterStart.x;

            // 1. V자 편대 상단 진입 (1.3초)
            float elapsed = 0f;
            float enterDuration = 1.3f;
            while (elapsed < enterDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / enterDuration);
                transform.position = Vector3.Lerp(enterStart, enterTarget, t);
                yield return null;
            }

            // 2. 좌우 전술 순항 (6.6초)
            float patrolElapsed = 0f;
            while (patrolElapsed < _patrolDuration && !_isExiting)
            {
                patrolElapsed += Time.deltaTime;
                float currentX = Mathf.Sin(patrolElapsed * _swaySpeed) * _swayRange;
                float bobY = _patrolY + Mathf.Sin(patrolElapsed * 2.1f) * 0.22f;
                transform.position = new Vector3(currentX, bobY, 0f);
                yield return null;
            }

            // 3. 상단 전술 이탈 (1.2초, 25초 보스 경보 직전 깔끔하게 퇴장)
            _isExiting = true;
            elapsed = 0f;
            Vector3 exitStart = transform.position;
            Vector3 exitTarget = new Vector3(exitStart.x, 8.2f, 0f);
            while (elapsed < 1.2f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / 1.2f;
                transform.position = Vector3.Lerp(exitStart, exitTarget, t * t); // 가속 이탈
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator SynchronizedVolleyRoutine()
        {
            // 편대 진입 완료 후 첫 사격 준비
            yield return new WaitForSeconds(1.6f);

            int volleyCount = 3;
            for (int v = 0; v < volleyCount; v++)
            {
                if (_isExiting) yield break;

                // 0.35초간 기수 레이저 충전 예고 점멸
                float chargeTime = 0.35f;
                float cElapsed = 0f;
                while (cElapsed < chargeTime)
                {
                    if (_isExiting) yield break;
                    cElapsed += Time.deltaTime;
                    float ratio = cElapsed / chargeTime;
                    foreach (var unit in _drones)
                    {
                        if (unit.ChargeCoreSr != null)
                        {
                            unit.ChargeCoreSr.color = new Color(1f, 0.9f - ratio * 0.55f, 0.2f, ratio);
                            unit.ChargeCoreSr.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 0.95f, ratio);
                        }
                    }
                    yield return null;
                }

                // 3기 일제 정면 하향 레이저 발사!
                FireSquadronVolley();

                foreach (var unit in _drones)
                {
                    if (unit.ChargeCoreSr != null)
                    {
                        unit.ChargeCoreSr.color = new Color(1f, 0.35f, 0.2f, 0f);
                    }
                }

                if (v < volleyCount - 1)
                {
                    yield return new WaitForSeconds(1.85f);
                }
            }
        }

        private void FireSquadronVolley()
        {
            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.BossBeam, 0.45f);
            }

            foreach (var unit in _drones)
            {
                if (unit.Root == null) continue;

                Vector3 firePos = unit.Root.position + Vector3.down * 0.55f;
                GameObject bolt = new GameObject("ScoutDrone_Laser");
                bolt.tag = "Obstacle";
                bolt.transform.position = firePos;
                bolt.transform.localScale = new Vector3(1.15f, 1.4f, 1f);

                SpriteRenderer sr = bolt.AddComponent<SpriteRenderer>();
                sr.sprite = _laserBoltSprite;
                sr.sortingOrder = 7;
                sr.color = new Color(1f, 0.3f, 0.25f, 1f);

                if (_chargeCoreSprite != null)
                {
                    GameObject core = new GameObject("BoltCore");
                    core.transform.SetParent(bolt.transform, false);
                    core.transform.localPosition = Vector3.zero;
                    core.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                    SpriteRenderer coreSr = core.AddComponent<SpriteRenderer>();
                    coreSr.sprite = _chargeCoreSprite;
                    coreSr.sortingOrder = 8;
                    coreSr.color = new Color(1f, 0.95f, 0.55f, 0.95f);
                }

                CircleCollider2D col = bolt.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.28f;

                FallingObstacle obs = bolt.AddComponent<FallingObstacle>();
                obs.Initialize(Vector2.down, speed: 7.2f, damage: 1);
            }
        }
    }

    /// <summary>
    /// 정찰 드론 본체 접촉 시 피격 처리 컴포넌트
    /// </summary>
    public class DroneContactDamage : MonoBehaviour
    {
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
