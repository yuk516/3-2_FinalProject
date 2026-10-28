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
                case UpgradeType.DodgeChance: return 8;    // 최대 40%
                case UpgradeType.GoldMultiplier: return 8; // 최대 2.6배
                default: return 5;
            }
        }

        public int GetCost(UpgradeType type)
        {
            int lv = GetLevel(type);
            int baseCost = 100;
            float multiplier = 1.4f;

            switch (type)
            {
                case UpgradeType.MaxHealth:
                    baseCost = 250;
                    multiplier = 1.5f;
                    break;
                case UpgradeType.MoveSpeed:
                    baseCost = 120;
                    multiplier = 1.35f;
                    break;
                case UpgradeType.Invincibility:
                    baseCost = 180;
                    multiplier = 1.45f;
                    break;
                case UpgradeType.MaxShield:
                    baseCost = 300;
                    multiplier = 1.6f;
                    break;
                case UpgradeType.DodgeChance:
                    baseCost = 220;
                    multiplier = 1.5f;
                    break;
                case UpgradeType.GoldMultiplier:
                    baseCost = 150;
                    multiplier = 1.4f;
                    break;
            }

            return Mathf.RoundToInt(baseCost * Mathf.Pow(multiplier, lv));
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

        public string GetStatDisplayString(UpgradeType type)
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
                    return $"{Mathf.RoundToInt((_baseDodgeChance + lv * 0.05f) * 100)} %";
                case UpgradeType.GoldMultiplier:
                    return $"x{(_baseGoldMultiplier + lv * 0.2f):F1}";
                default:
                    return "";
            }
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

        public void ApplyToPlayer()
        {
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            if (stats == null) return;

            int hp = _baseHealth + GetLevel(UpgradeType.MaxHealth);
            float spd = _baseSpeed + GetLevel(UpgradeType.MoveSpeed) * 0.8f;
            float inv = _baseInvincibility + GetLevel(UpgradeType.Invincibility) * 0.3f;
            int shd = _baseShield + GetLevel(UpgradeType.MaxShield);
            float ddg = Mathf.Clamp(_baseDodgeChance + GetLevel(UpgradeType.DodgeChance) * 0.05f, 0f, 0.6f);
            float gld = _baseGoldMultiplier + GetLevel(UpgradeType.GoldMultiplier) * 0.2f;

            stats.ApplyUpgradeStats(hp, spd, inv, shd, ddg, gld);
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
