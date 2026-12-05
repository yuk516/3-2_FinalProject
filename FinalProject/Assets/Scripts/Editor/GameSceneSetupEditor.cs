using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using FallingDodger.Core;
using FallingDodger.Player;
using FallingDodger.Patterns;
using FallingDodger.UI;
using FallingDodger.Utils;

namespace FallingDodger.EditorTools
{
    /// <summary>
    /// 단 한 번의 클릭으로 하이어라키 오브젝트와 인스펙터 연결을 100% 자동 완성해 주는 에디터 도구
    /// </summary>
    public static class GameSceneSetupEditor
    {
        [MenuItem("Tools/Falling Dodger/🎮 회피 게임 씬 자동 구성 (One-Click Setup)", false, 1)]
        public static void SetupGameScene()
        {
            // 1. 카메라 설정
            SetupCamera();

            // 2. 우주 배경 배치
            SetupBackground();

            // 3. 플레이어 우주선 생성 및 컴포넌트 연결
            GameObject player = SetupPlayer();

            // 4. 스포너 및 운석 스프라이트 연결
            SetupPatternSpawner();

            // 5. 게임 매니저 및 인게임 HUD 생성
            SetupGameManager();

            // 씬 변경 사항 저장 표시
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            EditorUtility.DisplayDialog(
                "구성 완료!",
                "우주선 회피 게임의 기본 씬 구성이 100% 완료되었습니다!\n\n" +
                "• 플레이어: Kenney 우주선 + 이동/체력 시스템 장착\n" +
                "• 장애물: 운석 스프라이트 자동 로드 및 스포너 연결\n" +
                "• HUD: 체력, 시간, 골드 실시간 표시\n\n" +
                "지금 바로 상단의 플레이(▶) 버튼을 누르고 방향키(또는 A/D)로 플레이해 보세요!",
                "확인"
            );
        }

        private static void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                cam = camObj.AddComponent<Camera>();
                camObj.tag = "MainCamera";
                camObj.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.backgroundColor = new Color(0.04f, 0.04f, 0.08f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            // 카메라 셰이크 연출 컴포넌트 자동 부착
            if (cam.GetComponent<CameraShake>() == null)
            {
                cam.gameObject.AddComponent<CameraShake>();
            }
        }

        private static void SetupBackground()
        {
            GameObject bgObj = GameObject.Find("Background");
            if (bgObj == null)
            {
                bgObj = new GameObject("Background");
            }

            SpriteRenderer sr = bgObj.GetComponent<SpriteRenderer>();
            if (sr == null) sr = bgObj.AddComponent<SpriteRenderer>();

            sr.sortingOrder = -10;

            // 1. 스테이지 1~4 배경 텍스처 임포터 자동 설정
            string[] bgPaths = new string[]
            {
                "Assets/Resources/Sprites/Backgrounds/Stage1_Background.png",
                "Assets/Resources/Sprites/Backgrounds/Stage2_Background.png",
                "Assets/Resources/Sprites/Backgrounds/Stage3_Background.png",
                "Assets/Resources/Sprites/Backgrounds/Stage4_Background.png"
            };

            foreach (string p in bgPaths)
            {
                TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.Sprite)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.SaveAndReimport();
                }
            }

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/Backgrounds/Stage1_Background.png");
            if (bgSprite != null)
            {
                sr.sprite = bgSprite;
                sr.drawMode = SpriteDrawMode.Simple;

                float spriteHeight = bgSprite.rect.height / bgSprite.pixelsPerUnit;
                float spriteWidth = bgSprite.rect.width / bgSprite.pixelsPerUnit;
                float scaleY = 10.5f / spriteHeight;
                float scaleX = 18.5f / spriteWidth;
                float finalScale = Mathf.Max(scaleX, scaleY);

                bgObj.transform.localScale = new Vector3(finalScale, finalScale, 1f);
                bgObj.transform.position = Vector3.zero;
                return;
            }

            // 2. Kenney 기본 타일 배경 Fallback
            Sprite fallbackSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/Kenney_SpaceShooter/Backgrounds/darkPurple.png");
            if (fallbackSprite != null)
            {
                sr.sprite = fallbackSprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(20f, 12f);
                bgObj.transform.localScale = Vector3.one;
                bgObj.transform.position = Vector3.zero;
            }
        }

        private static GameObject SetupPlayer()
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                player = GameObject.Find("Player");
            }
            if (player == null)
            {
                player = new GameObject("Player");
            }

            player.tag = "Player";
            player.transform.position = new Vector3(0f, -3.5f, 0f);

            // 스프라이트 렌더러
            SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
            if (sr == null) sr = player.AddComponent<SpriteRenderer>();

            Sprite shipSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/Kenney_SpaceShooter/PNG/playerShip1_blue.png");
            if (shipSprite != null)
            {
                sr.sprite = shipSprite;
            }
            sr.sortingOrder = 10;

            // 충돌체 (콜라이더)
            PolygonCollider2D col = player.GetComponent<PolygonCollider2D>();
            if (col == null)
            {
                col = player.AddComponent<PolygonCollider2D>();
            }

            // 리지드바디2D
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb == null) rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            // 스탯 및 컨트롤러
            if (player.GetComponent<PlayerStats>() == null) player.AddComponent<PlayerStats>();
            if (player.GetComponent<PlayerController>() == null) player.AddComponent<PlayerController>();

            return player;
        }

        private static void SetupPatternSpawner()
        {
            GameObject spawnerObj = GameObject.Find("_PatternSpawner");
            if (spawnerObj == null)
            {
                spawnerObj = new GameObject("_PatternSpawner");
            }

            StagePatternSpawner spawner = spawnerObj.GetComponent<StagePatternSpawner>();
            if (spawner == null)
            {
                spawner = spawnerObj.AddComponent<StagePatternSpawner>();
            }

            // 운석 스프라이트 목록 불러오기
            string[] meteorPaths = new string[]
            {
                "Assets/Resources/Sprites/Kenney_SpaceShooter/PNG/Meteors/meteorBrown_big1.png",
                "Assets/Resources/Sprites/Kenney_SpaceShooter/PNG/Meteors/meteorBrown_med1.png",
                "Assets/Resources/Sprites/Kenney_SpaceShooter/PNG/Meteors/meteorBrown_small1.png",
                "Assets/Resources/Sprites/Kenney_SpaceShooter/PNG/Meteors/meteorGrey_big1.png",
                "Assets/Resources/Sprites/Kenney_SpaceShooter/PNG/Meteors/meteorGrey_med1.png"
            };

            List<Sprite> sprites = new List<Sprite>();
            foreach (string path in meteorPaths)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s != null) sprites.Add(s);
            }

            // SerializedObject를 통해 프라이빗 리스트에 안전하게 주입
            SerializedObject so = new SerializedObject(spawner);
            SerializedProperty prop = so.FindProperty("_meteorSprites");
            if (prop != null)
            {
                prop.ClearArray();
                for (int i = 0; i < sprites.Count; i++)
                {
                    prop.InsertArrayElementAtIndex(i);
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
                }
                so.ApplyModifiedProperties();
            }
        }

        private static void SetupGameManager()
        {
            GameObject gmObj = GameObject.Find("_GameManager");
            if (gmObj == null)
            {
                gmObj = new GameObject("_GameManager");
            }

            if (gmObj.GetComponent<GameManager>() == null)
            {
                gmObj.AddComponent<GameManager>();
            }

            if (gmObj.GetComponent<InGameHUD>() == null)
            {
                gmObj.AddComponent<InGameHUD>();
            }

            if (gmObj.GetComponent<UpgradeManager>() == null)
            {
                gmObj.AddComponent<UpgradeManager>();
            }

            StageBackgroundManager sbm = gmObj.GetComponent<StageBackgroundManager>();
            if (sbm == null)
            {
                sbm = gmObj.AddComponent<StageBackgroundManager>();
            }
            sbm.AutoAssignEditorSprites();
        }

        [MenuItem("Tools/Falling Dodger/🚀 앱 아이콘 자동 적용 (Apply App Icon)", false, 15)]
        public static void ApplyAppIcon()
        {
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/AppIcon.png");
            if (icon == null)
            {
                EditorUtility.DisplayDialog("오류", "Assets/Sprites/AppIcon.png 파일을 찾을 수 없습니다.", "확인");
                return;
            }

            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new Texture2D[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameSceneSetupEditor] AppIcon.png를 PlayerSettings Default Icon으로 적용 완료!");
            EditorUtility.DisplayDialog("적용 완료", "AppIcon.png가 게임 기본 실행 아이콘(Default Icon)으로 적용되었습니다.\n이제 Windows 빌드를 진행하면 .exe 아이콘에 바로 반영됩니다.", "확인");
        }

        [MenuItem("Tools/Falling Dodger/🗑️ 게임 저장 데이터 초기화 (Reset Save Data)", false, 20)]
        public static void ResetGameSaveData()
        {
            SaveDataManager.ResetAllData();

            EditorUtility.DisplayDialog(
                "초기화 완료!",
                "게임 플레이 진행 데이터(JSON DTO 및 PlayerPrefs)가 모두 초기화되었습니다.\n\n" +
                "• 보유 골드: 0 G\n" +
                "• 스탯 업그레이드 레벨: 0\n" +
                "• 비행기 색상: 기본값(blue)\n" +
                "• 스테이지별 별점 기록: 초기화",
                "확인"
            );
            Debug.Log("[GameSceneSetupEditor] 게임 저장 데이터(JSON DTO + PlayerPrefs) 전체 초기화 완료!");
        }
    }
}
