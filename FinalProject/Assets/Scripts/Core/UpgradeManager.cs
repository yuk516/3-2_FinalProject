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
            return SaveDataManager.GetUpgradeLevel(type);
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

            // 레벨 상승 및 DTO JSON 저장
            SaveDataManager.SetUpgradeLevel(type, lv + 1);

            // 플레이어 스탯 실시간 갱신
            ApplyToPlayer();

            OnUpgradeChanged?.Invoke();
            return true;
        }

        #region 캐릭터 해금, 고유 패시브 및 전용 패시브 3단계 강화
        public const int MAX_SHIP_PASSIVE_LEVEL = 3;
        private static readonly int[] SHIP_PASSIVE_COSTS = { 300, 600, 1000 };

        /// <summary>
        /// 플레이 모드 기준 기체 해금에 필요한 선행 클리어 스테이지 번호 (0 = 기본 해금)
        /// </summary>
        public int GetShipUnlockStageRequirement(string shipColor)
        {
            if (string.IsNullOrEmpty(shipColor)) return 0;
            switch (shipColor.ToLowerInvariant())
            {
                case "blue": return 0;
                case "green": return 1;  // 1단계 클리어 시 해금
                case "orange": return 2; // 2단계 클리어 시 해금
                case "red": return 3;    // 3단계 클리어 시 해금
                default: return 0;
            }
        }

        /// <summary>
        /// 현재 모드(개발자 모드/플레이 모드)와 스테이지 클리어 기록에 따른 기체 해금 여부
        /// </summary>
        public bool IsShipUnlocked(string shipColor, GameManager gm)
        {
            int reqStage = GetShipUnlockStageRequirement(shipColor);
            if (reqStage <= 0) return true;
            if (gm == null) return SaveDataManager.IsDeveloperMode || SaveDataManager.GetStageBestStars(reqStage) >= 1;
            if (gm.IsDeveloperMode) return true;
            return gm.GetBestStars(reqStage) >= 1;
        }

        public void EnsureEquippedShipUnlocked(GameManager gm)
        {
            if (!IsShipUnlocked(CurrentShipColor, gm))
            {
                CurrentShipColor = "blue";
            }
        }

        public int GetShipPassiveLevel(string shipColor)
        {
            return SaveDataManager.GetShipPassiveLevel(shipColor);
        }

        public int GetShipPassiveUpgradeCost(string shipColor)
        {
            int lv = GetShipPassiveLevel(shipColor);
            if (lv < 0 || lv >= SHIP_PASSIVE_COSTS.Length) return 0;
            return SHIP_PASSIVE_COSTS[lv];
        }

        public bool TryUpgradeShipPassive(string shipColor, GameManager gm)
        {
            if (!IsShipUnlocked(shipColor, gm)) return false;

            int lv = GetShipPassiveLevel(shipColor);
            if (lv >= MAX_SHIP_PASSIVE_LEVEL) return false;

            int cost = GetShipPassiveUpgradeCost(shipColor);
            if (gm == null || gm.CurrentGold < cost) return false;

            gm.SpendGold(cost);
            SaveDataManager.SetShipPassiveLevel(shipColor, lv + 1);
            ApplyToPlayer();
            OnUpgradeChanged?.Invoke();
            return true;
        }

        public string GetShipPassiveTitle(string shipColor)
        {
            switch ((shipColor ?? "blue").ToLowerInvariant())
            {
                case "green": return "나노 아머";
                case "orange": return "오버드라이브";
                case "red": return "위상 왜곡 코어";
                default: return "골드 서지";
            }
        }

        public string GetShipPassiveEffectSummary(string shipColor)
        {
            string key = (shipColor ?? "blue").ToLowerInvariant();
            int lv = GetShipPassiveLevel(key);
            switch (key)
            {
                case "green":
                {
                    int hpBonus = GetShipPassiveBonusHealth(key);
                    float invBonus = GetShipPassiveBonusInvincibility(key);
                    return invBonus > 0f ? $"최대 체력 +{hpBonus} / 무적 +{invBonus:F1}s" : $"최대 체력 +{hpBonus}";
                }
                case "orange":
                    return $"이동속도 +{GetShipPassiveBonusSpeed(key):F1} m/s";
                case "red":
                    return $"회피율 +{Mathf.RoundToInt(GetShipPassiveBonusDodge(key) * 100f)}%";
                default:
                    return lv > 0 ? $"골드 배율 +{GetShipPassiveBonusGold(key):F1}x" : "표준 사양 (강화 시 골드↑)";
            }
        }

        public string GetShipPassiveNextEffectText(string shipColor)
        {
            string key = (shipColor ?? "blue").ToLowerInvariant();
            int lv = GetShipPassiveLevel(key);
            if (lv >= MAX_SHIP_PASSIVE_LEVEL) return "전용 패시브 최대 강화 완료";

            switch (key)
            {
                case "green":
                    if (lv == 0) return "다음: 무적 시간 +0.2s";
                    if (lv == 1) return "다음: 최대 체력 +1 추가";
                    return "다음: 무적 시간 +0.2s 추가";
                case "orange":
                    if (lv == 0) return "다음: 이동속도 +0.3 m/s";
                    if (lv == 1) return "다음: 이동속도 +0.3 m/s";
                    return "다음: 이동속도 +0.4 m/s";
                case "red":
                    if (lv == 0) return "다음: 회피율 +3%";
                    if (lv == 1) return "다음: 회피율 +3%";
                    return "다음: 회피율 +4%";
                default:
                    return "다음: 골드 배율 +0.1x";
            }
        }

        public int GetShipPassiveBonusHealth(string shipColor)
        {
            if (string.IsNullOrEmpty(shipColor) || shipColor.ToLowerInvariant() != "green") return 0;
            int lv = GetShipPassiveLevel("green");
            // 초록 비행기: 기본 +1칸, 나노 아머 Lv.2 이상 시 추가 +1칸 (최대 +2칸)
            return 1 + (lv >= 2 ? 1 : 0);
        }

        public float GetShipPassiveBonusInvincibility(string shipColor)
        {
            if (string.IsNullOrEmpty(shipColor) || shipColor.ToLowerInvariant() != "green") return 0f;
            int lv = GetShipPassiveLevel("green");
            // 초록 비행기 나노 아머: Lv.1~2 +0.2초, Lv.3 +0.4초
            if (lv >= 3) return 0.4f;
            if (lv >= 1) return 0.2f;
            return 0f;
        }

        public float GetShipPassiveBonusSpeed(string shipColor)
        {
            if (string.IsNullOrEmpty(shipColor) || shipColor.ToLowerInvariant() != "orange") return 0f;
            int lv = GetShipPassiveLevel("orange");
            // 주황 비행기: 기본 +1.0 m/s + 오버드라이브 (Lv.1 +0.3, Lv.2 +0.6, Lv.3 +1.0)
            float extra = lv == 1 ? 0.3f : (lv == 2 ? 0.6f : (lv >= 3 ? 1.0f : 0f));
            return 1.0f + extra;
        }

        public float GetShipPassiveBonusDodge(string shipColor)
        {
            if (string.IsNullOrEmpty(shipColor) || shipColor.ToLowerInvariant() != "red") return 0f;
            int lv = GetShipPassiveLevel("red");
            // 빨강 비행기: 기본 +15% + 위상 왜곡 코어 (Lv.1 +3%, Lv.2 +6%, Lv.3 +10% -> 최대 +25%)
            float extra = lv == 1 ? 0.03f : (lv == 2 ? 0.06f : (lv >= 3 ? 0.10f : 0f));
            return 0.15f + extra;
        }

        public float GetShipPassiveBonusGold(string shipColor)
        {
            if (string.IsNullOrEmpty(shipColor) || shipColor.ToLowerInvariant() != "blue") return 0f;
            int lv = GetShipPassiveLevel("blue");
            // 파랑 비행기 골드 서지: Lv.1 +0.1x, Lv.2 +0.2x, Lv.3 +0.3x
            return lv * 0.1f;
        }
        #endregion

        public void ApplyToPlayer()
        {
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            if (stats == null) return;

            string color = CurrentShipColor;

            // 기본 상점 스탯 + 캐릭터 기본/전용 강화 패시브 보너스 합산
            int hp = _baseHealth + GetLevel(UpgradeType.MaxHealth) + GetShipPassiveBonusHealth(color);
            float spd = _baseSpeed + GetLevel(UpgradeType.MoveSpeed) * 0.8f + GetShipPassiveBonusSpeed(color);
            float inv = _baseInvincibility + GetLevel(UpgradeType.Invincibility) * 0.3f + GetShipPassiveBonusInvincibility(color);
            int shd = _baseShield + GetLevel(UpgradeType.MaxShield);

            float shopDodge = _baseDodgeChance + (GetDodgeChanceByLevel(GetLevel(UpgradeType.DodgeChance)) / 100f);
            float totalDodge = Mathf.Clamp(shopDodge + GetShipPassiveBonusDodge(color), 0f, 0.75f);

            float gld = _baseGoldMultiplier + GetLevel(UpgradeType.GoldMultiplier) * 0.2f + GetShipPassiveBonusGold(color);

            stats.ApplyUpgradeStats(hp, spd, inv, shd, totalDodge, gld);
        }
        #endregion

        #region 비행기 색상 외형 관리
        public string CurrentShipColor
        {
            get => SaveDataManager.Data.selectedShipColor;
            set
            {
                SaveDataManager.Data.selectedShipColor = value;
                SaveDataManager.Save();
                ApplyShipVisual();
                ApplyToPlayer();
                OnShipColorChanged?.Invoke(SaveDataManager.Data.selectedShipColor);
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
