using System;
using UnityEngine;
using FallingDodger.Player;

namespace FallingDodger.Core
{
    public enum UpgradeType
    {
        MaxHealth,      // 최대 체력
        MoveSpeed,      // 이동 속도
        Invincibility,  // 무적 시간
        MaxShield,      // 임시 체력(보호막)
        DodgeChance,    // 피격 회피율
        GoldMultiplier  // 골드 획득 배율
    }

    /// <summary>
    /// 인크레멘탈 상점 스탯 강화 및 데이터 영구 저장(PlayerPrefs), 비행기 외형 색상 관리 매니저
    /// </summary>
    public class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        public const string PREF_SHIP_COLOR = "Selected_Ship_Color";
        public const string PREF_UPGRADE_PREFIX = "Upgrade_Lv_";

        [Header("기본 스탯 기준값")]
        [SerializeField] private int _baseHealth = 3;
        [SerializeField] private float _baseSpeed = 8.0f;
        [SerializeField] private float _baseInvincibility = 1.5f;
        [SerializeField] private int _baseShield = 0;
        [SerializeField] private float _baseDodgeChance = 0f;
        [SerializeField] private float _baseGoldMultiplier = 1.0f;

        // 비행기 색상 목록 (파랑, 초록, 주황, 빨강)
        public static readonly string[] SHIP_COLORS = { "blue", "green", "orange", "red" };
        public static readonly string[] SHIP_NAMES = { "Astro Blue", "Emerald Star", "Solar Flame", "Crimson Comet" };

        public event Action OnUpgradeChanged;
        public event Action<string> OnShipColorChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        #region 스탯 레벨 및 수치 계산
        public int GetLevel(UpgradeType type)
        {
            return PlayerPrefs.GetInt(PREF_UPGRADE_PREFIX + type.ToString(), 0);
        }

        public int GetMaxLevel(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.MaxHealth: return 7;      // 최대 10칸
                case UpgradeType.MoveSpeed: return 8;      // 최대 +6.4 m/s
                case UpgradeType.Invincibility: return 6;  // 최대 +1.8초
                case UpgradeType.MaxShield: return 5;      // 최대 5장
                case UpgradeType.DodgeChance: return 8;    // 최대 50%
                case UpgradeType.GoldMultiplier: return 8; // 최대 2.6배
                default: return 5;
            }
        }

        private int Round10(float val)
        {
            return Mathf.RoundToInt(val / 10f) * 10;
        }

        public int GetCost(UpgradeType type)
        {
            int lv = GetLevel(type);

            switch (type)
            {
                case UpgradeType.MaxHealth:
                    // 기본 250G, 배율 1.5배 (일의 자리 0 단위 절삭)
                    return Round10(250f * Mathf.Pow(1.5f, lv));

                case UpgradeType.MoveSpeed:
                    // 기본 120G, 배율 1.35배
                    return Round10(120f * Mathf.Pow(1.35f, lv));

                case UpgradeType.Invincibility:
                    // 기본 180G, 배율 1.45배
                    return Round10(180f * Mathf.Pow(1.45f, lv));

                case UpgradeType.MaxShield:
                    // 기본 300G, 배율 1.6배
                    return Round10(300f * Mathf.Pow(1.6f, lv));

                case UpgradeType.DodgeChance:
                    // 1~5레벨은 기본 1.5배, 6~8레벨은 위험 엔드 할증 추가 (+600G, +1500G, +3000G)
                    float baseCost = 250f * Mathf.Pow(1.5f, lv);
                    float surcharge = 0f;
                    if (lv == 5) surcharge = 600f;
                    else if (lv == 6) surcharge = 1500f;
                    else if (lv == 7) surcharge = 3000f;
                    return Round10(baseCost + surcharge);

                case UpgradeType.GoldMultiplier:
                    // [피드백 반영] 우선 투자 유도를 위해 기본 80G, 배율 1.28배로 매우 저렴하게 책정
                    return Round10(80f * Mathf.Pow(1.28f, lv));

                default:
                    return 100;
            }
        }

        public string GetUpgradeName(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.MaxHealth: return "최대 체력 (HP)";
                case UpgradeType.MoveSpeed: return "이동 속도 (SPD)";
                case UpgradeType.Invincibility: return "무적 시간 (INV)";
                case UpgradeType.MaxShield: return "임시 보호막 (SHD)";
                case UpgradeType.DodgeChance: return "회피 확률 (DDG)";
                case UpgradeType.GoldMultiplier: return "골드 배율 (GLD)";
                default: return type.ToString();
            }
        }

        /// <summary>
        /// 상점에서 구매한 순수 기본 스탯 수치 문자열 (캐릭터 패시브 제외)
        /// </summary>
        public string GetBaseStatDisplayString(UpgradeType type)
        {
            int lv = GetLevel(type);
            switch (type)
            {
                case UpgradeType.MaxHealth:
                    return $"{_baseHealth + lv} 칸";
                case UpgradeType.MoveSpeed:
                    return $"{(_baseSpeed + lv * 0.8f):F1} m/s";
                case UpgradeType.Invincibility:
                    return $"{(_baseInvincibility + lv * 0.3f):F1} s";
                case UpgradeType.MaxShield:
                    return $"{_baseShield + lv} pt";
                case UpgradeType.DodgeChance:
                    return $"{GetDodgeChanceByLevel(lv)} %";
                case UpgradeType.GoldMultiplier:
                    return $"x{(_baseGoldMultiplier + lv * 0.2f):F1}";
                default:
                    return "";
            }
        }

        /// <summary>
        /// 회피율 레벨별 수치: 1~5레벨(+5%), 6~7레벨(+8%), 8레벨(+9% 최종 50%)
        /// </summary>
        public int GetDodgeChanceByLevel(int lv)
        {
            switch (lv)
            {
                case 0: return 0;
                case 1: return 5;
                case 2: return 10;
                case 3: return 15;
                case 4: return 20;
                case 5: return 25;
                case 6: return 33; // +8% 급상승
                case 7: return 41; // +8% 급상승
                case 8: return 50; // +9% 최종 50% 완성
                default: return 50;
            }
        }

        public string GetStatDisplayString(UpgradeType type)
        {
            return GetBaseStatDisplayString(type);
        }

        public bool TryUpgrade(UpgradeType type, GameManager gm)
        {
            int lv = GetLevel(type);
            int maxLv = GetMaxLevel(type);
            if (lv >= maxLv) return false;

            int cost = GetCost(type);
            if (gm == null || gm.CurrentGold < cost) return false;

            // 골드 차감
            gm.SpendGold(cost);

            // 레벨 상승 및 저장
            PlayerPrefs.SetInt(PREF_UPGRADE_PREFIX + type.ToString(), lv + 1);
            PlayerPrefs.Save();

            // 플레이어 스탯 실시간 갱신
            ApplyToPlayer();

            OnUpgradeChanged?.Invoke();
            return true;
        }

        #region 캐릭터 고유 패시브 보너스 수치
        public int GetShipPassiveBonusHealth(string shipColor)
        {
            // 초록 비행기: 최대 체력 +1 칸
            return shipColor.ToLower() == "green" ? 1 : 0;
        }

        public float GetShipPassiveBonusSpeed(string shipColor)
        {
            // 주황 비행기: 이동 속도 +1.0 m/s
            return shipColor.ToLower() == "orange" ? 1.0f : 0f;
        }

        public float GetShipPassiveBonusDodge(string shipColor)
        {
            // 빨강 비행기: 기본 피격 회피율 +15% (0.15)
            return shipColor.ToLower() == "red" ? 0.15f : 0f;
        }

        public float GetShipPassiveBonusGold(string shipColor)
        {
            // 파랑 비행기: 기본형 (밸런스 기준기)
            return 0f;
        }
        #endregion

        public void ApplyToPlayer()
        {
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            if (stats == null) return;

            string color = CurrentShipColor;

            // 기본 상점 스탯 + 캐릭터 패시브 보너스 합산
            int hp = _baseHealth + GetLevel(UpgradeType.MaxHealth) + GetShipPassiveBonusHealth(color);
            float spd = _baseSpeed + GetLevel(UpgradeType.MoveSpeed) * 0.8f + GetShipPassiveBonusSpeed(color);
            float inv = _baseInvincibility + GetLevel(UpgradeType.Invincibility) * 0.3f;
            int shd = _baseShield + GetLevel(UpgradeType.MaxShield);

            float shopDodge = _baseDodgeChance + (GetDodgeChanceByLevel(GetLevel(UpgradeType.DodgeChance)) / 100f);
            float totalDodge = Mathf.Clamp(shopDodge + GetShipPassiveBonusDodge(color), 0f, 0.7f);

            float gld = _baseGoldMultiplier + GetLevel(UpgradeType.GoldMultiplier) * 0.2f + GetShipPassiveBonusGold(color);

            stats.ApplyUpgradeStats(hp, spd, inv, shd, totalDodge, gld);
        }
        #endregion

        #region 비행기 색상 외형 관리
        public string CurrentShipColor
        {
            get => PlayerPrefs.GetString(PREF_SHIP_COLOR, "blue");
            set
            {
                PlayerPrefs.SetString(PREF_SHIP_COLOR, value);
                PlayerPrefs.Save();
                ApplyShipVisual();
                OnShipColorChanged?.Invoke(value);
            }
        }

        public void ApplyShipVisual()
        {
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            if (controller != null)
            {
                controller.SetShipColor(CurrentShipColor);
            }
        }
        #endregion
    }
}
