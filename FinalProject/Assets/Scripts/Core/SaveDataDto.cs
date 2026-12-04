using System;
using System.IO;
using UnityEngine;

namespace FallingDodger.Core
{
    /// <summary>
    /// [아레나 05 DTO 저장·로드]
    /// 영구 유지가 필요한 게임 진행 데이터만 분리해 직렬화하는 순수 데이터 전송 객체(DTO).
    /// - 저장 대상: 보유 골드, 6종 스탯 강화 레벨, 스테이지(1~4) 최고 별점, 선택 기체 색상, 오디오 3채널 볼륨
    /// - 비저장(재계산) 대상: 최종 HP/이동속도/회피율/골드배율 (로드 시 UpgradeManager.ApplyToPlayer에서 재계산)
    /// - 비저장(실행 중 임시) 대상: 현재 전투 체력, 생존 타이머, 활성 탄막/보스 상태 (PlayerStats.ResetStats 초기화)
    /// </summary>
    [Serializable]
    public class GameSaveDataDto
    {
        public int saveVersion = 1;
        public int gold = 0;
        public int[] upgradeLevels = new int[6];
        public int[] shipPassiveLevels = new int[4]; // 0:blue, 1:green, 2:orange, 3:red (최대 3단계)
        public int[] stageBestStars = new int[4];
        public string selectedShipColor = "blue";
        public bool isDeveloperMode = false; // 기본값: 플레이 모드 (옵션에서 개발자 모드로 전환 가능)
        public float masterVolume = 1.0f;
        public float bgmVolume = 0.7f;
        public float sfxVolume = 0.85f;

        /// <summary>
        /// 로드 직후 또는 저장 직전 비정상/손상 값을 안전한 허용 범위로 보정합니다.
        /// </summary>
        public void ValidateAndSanitize()
        {
            if (saveVersion < 1) saveVersion = 1;
            gold = Mathf.Max(0, gold);

            if (upgradeLevels == null || upgradeLevels.Length != 6)
            {
                int[] resized = new int[6];
                if (upgradeLevels != null)
                {
                    int len = Mathf.Min(upgradeLevels.Length, 6);
                    Array.Copy(upgradeLevels, resized, len);
                }
                upgradeLevels = resized;
            }
            for (int i = 0; i < upgradeLevels.Length; i++)
            {
                upgradeLevels[i] = Mathf.Clamp(upgradeLevels[i], 0, 20);
            }

            if (shipPassiveLevels == null || shipPassiveLevels.Length != 4)
            {
                int[] resized = new int[4];
                if (shipPassiveLevels != null)
                {
                    int len = Mathf.Min(shipPassiveLevels.Length, 4);
                    Array.Copy(shipPassiveLevels, resized, len);
                }
                shipPassiveLevels = resized;
            }
            for (int i = 0; i < shipPassiveLevels.Length; i++)
            {
                shipPassiveLevels[i] = Mathf.Clamp(shipPassiveLevels[i], 0, 3);
            }

            if (stageBestStars == null || stageBestStars.Length != 4)
            {
                int[] resized = new int[4];
                if (stageBestStars != null)
                {
                    int len = Mathf.Min(stageBestStars.Length, 4);
                    Array.Copy(stageBestStars, resized, len);
                }
                stageBestStars = resized;
            }
            for (int i = 0; i < stageBestStars.Length; i++)
            {
                stageBestStars[i] = Mathf.Clamp(stageBestStars[i], 0, 3);
            }

            if (string.IsNullOrEmpty(selectedShipColor))
            {
                selectedShipColor = "blue";
            }
            else
            {
                string lower = selectedShipColor.ToLowerInvariant();
                if (lower != "blue" && lower != "green" && lower != "orange" && lower != "red")
                {
                    selectedShipColor = "blue";
                }
                else
                {
                    selectedShipColor = lower;
                }
            }

            masterVolume = Mathf.Clamp01(masterVolume);
            bgmVolume = Mathf.Clamp01(bgmVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
        }
    }

    /// <summary>
    /// GameSaveDataDto를 Application.persistentDataPath 내 JSON 파일로 안전하게 저장·로드하는 매니저.
    /// 기존 PlayerPrefs 데이터가 있을 경우 최초 1회 자동 이관(마이그레이션)을 지원합니다.
    /// </summary>
    public static class SaveDataManager
    {
        private const string SAVE_FILE_NAME = "astro_survivor_save.json";
        private static GameSaveDataDto _cachedData;

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);

        public static GameSaveDataDto Data
        {
            get
            {
                if (_cachedData == null)
                {
                    Load();
                }
                return _cachedData;
            }
        }

        public static GameSaveDataDto Load()
        {
            string path = SaveFilePath;

            if (File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path);
                    GameSaveDataDto loaded = JsonUtility.FromJson<GameSaveDataDto>(json);
                    if (loaded != null)
                    {
                        loaded.ValidateAndSanitize();
                        _cachedData = loaded;
                        return _cachedData;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveDataManager] JSON 로드 실패, 기본값으로 복구합니다: {ex.Message}");
                }
            }

            // JSON 파일이 아직 없으면 기존 PlayerPrefs 기록이 있는지 확인 후 1회 이관
            _cachedData = TryMigrateFromLegacyPlayerPrefs();
            _cachedData.ValidateAndSanitize();
            return _cachedData;
        }

        public static void Save()
        {
            if (_cachedData == null)
            {
                _cachedData = new GameSaveDataDto();
            }

            _cachedData.ValidateAndSanitize();

            try
            {
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(_cachedData, true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveDataManager] JSON 저장 실패: {ex.Message}");
            }
        }

        public static void ResetAllData()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveDataManager] JSON 파일 삭제 실패: {ex.Message}");
            }

            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            _cachedData = new GameSaveDataDto();
            _cachedData.ValidateAndSanitize();
        }

        public static int GetUpgradeLevel(UpgradeType type)
        {
            int idx = (int)type;
            GameSaveDataDto dto = Data;
            if (idx < 0 || idx >= dto.upgradeLevels.Length) return 0;
            return dto.upgradeLevels[idx];
        }

        public static void SetUpgradeLevel(UpgradeType type, int level)
        {
            int idx = (int)type;
            GameSaveDataDto dto = Data;
            if (idx < 0 || idx >= dto.upgradeLevels.Length) return;
            dto.upgradeLevels[idx] = Mathf.Max(0, level);
            Save();
        }

        public static int GetStageBestStars(int stage)
        {
            int idx = stage - 1;
            GameSaveDataDto dto = Data;
            if (idx < 0 || idx >= dto.stageBestStars.Length) return 0;
            return dto.stageBestStars[idx];
        }

        public static void SetStageBestStars(int stage, int stars)
        {
            int idx = stage - 1;
            GameSaveDataDto dto = Data;
            if (idx < 0 || idx >= dto.stageBestStars.Length) return;
            dto.stageBestStars[idx] = Mathf.Clamp(stars, 0, 3);
            Save();
        }

        public static int GetShipColorIndex(string shipColor)
        {
            if (string.IsNullOrEmpty(shipColor)) return 0;
            switch (shipColor.ToLowerInvariant())
            {
                case "blue": return 0;
                case "green": return 1;
                case "orange": return 2;
                case "red": return 3;
                default: return 0;
            }
        }

        public static int GetShipPassiveLevel(string shipColor)
        {
            int idx = GetShipColorIndex(shipColor);
            GameSaveDataDto dto = Data;
            if (dto.shipPassiveLevels == null || idx < 0 || idx >= dto.shipPassiveLevels.Length) return 0;
            return dto.shipPassiveLevels[idx];
        }

        public static void SetShipPassiveLevel(string shipColor, int level)
        {
            int idx = GetShipColorIndex(shipColor);
            GameSaveDataDto dto = Data;
            if (dto.shipPassiveLevels == null || idx < 0 || idx >= dto.shipPassiveLevels.Length) return;
            dto.shipPassiveLevels[idx] = Mathf.Clamp(level, 0, 3);
            Save();
        }

        public static bool IsDeveloperMode
        {
            get => Data.isDeveloperMode;
            set
            {
                Data.isDeveloperMode = value;
                Save();
            }
        }

        private static GameSaveDataDto TryMigrateFromLegacyPlayerPrefs()
        {
            GameSaveDataDto dto = new GameSaveDataDto();
            bool hasLegacy = PlayerPrefs.HasKey("Player_Gold")
                             || PlayerPrefs.HasKey("Selected_Ship_Color")
                             || PlayerPrefs.HasKey("Audio_MasterVolume")
                             || PlayerPrefs.HasKey("Stage_1_Stars");

            if (!hasLegacy)
            {
                foreach (UpgradeType t in Enum.GetValues(typeof(UpgradeType)))
                {
                    if (PlayerPrefs.HasKey("Upgrade_Lv_" + t.ToString()))
                    {
                        hasLegacy = true;
                        break;
                    }
                }
            }

            if (!hasLegacy)
            {
                return dto;
            }

            dto.gold = PlayerPrefs.GetInt("Player_Gold", 0);
            dto.selectedShipColor = PlayerPrefs.GetString("Selected_Ship_Color", "blue");
            dto.masterVolume = PlayerPrefs.GetFloat("Audio_MasterVolume", 1.0f);
            dto.bgmVolume = PlayerPrefs.GetFloat("Audio_BGMVolume", 0.7f);
            dto.sfxVolume = PlayerPrefs.GetFloat("Audio_SFXVolume", 0.85f);

            foreach (UpgradeType t in Enum.GetValues(typeof(UpgradeType)))
            {
                int idx = (int)t;
                if (idx >= 0 && idx < dto.upgradeLevels.Length)
                {
                    dto.upgradeLevels[idx] = PlayerPrefs.GetInt("Upgrade_Lv_" + t.ToString(), 0);
                }
            }

            for (int s = 1; s <= 4; s++)
            {
                dto.stageBestStars[s - 1] = PlayerPrefs.GetInt($"Stage_{s}_Stars", 0);
            }

            dto.ValidateAndSanitize();
            _cachedData = dto;
            Save();
            Debug.Log($"[SaveDataManager] 기존 PlayerPrefs 데이터를 JSON DTO로 이관 완료: {SaveFilePath}");
            return dto;
        }
    }
}
