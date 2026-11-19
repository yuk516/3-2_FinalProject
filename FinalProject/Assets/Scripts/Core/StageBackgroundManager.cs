using UnityEngine;
using FallingDodger.Utils;

namespace FallingDodger.Core
{
    /// <summary>
    /// 스테이지 번호(1~4단계)에 따라 씬의 배경 이미지를 자동으로 교체하고 16:9 화면에 맞게 스케일을 보정하는 매니저
    /// </summary>
    public class StageBackgroundManager : MonoBehaviour
    {
        [Header("스테이지별 배경 스프라이트")]
        [SerializeField] private Sprite _stage1Background;
        [SerializeField] private Sprite _stage2Background;
        [SerializeField] private Sprite _stage3Background;
        [SerializeField] private Sprite _stage4Background;

        private SpriteRenderer _backgroundRenderer;

        private void Awake()
        {
            FindBackgroundRenderer();
            LoadBackgroundSprites();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStageChanged += UpdateStageBackground;
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;

                // 초기 타이틀/1단계 배경 설정
                UpdateStageBackground(GameManager.Instance.CurrentStage);
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStageChanged -= UpdateStageBackground;
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        private void FindBackgroundRenderer()
        {
            if (_backgroundRenderer == null)
            {
                GameObject bgObj = GameObject.Find("Background");
                if (bgObj != null)
                {
                    _backgroundRenderer = bgObj.GetComponent<SpriteRenderer>();
                }
            }
        }

        public void LoadBackgroundSprites()
        {
#if UNITY_EDITOR
            if (_stage1Background == null)
                _stage1Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Backgrounds/Stage1_Background.png");

            if (_stage2Background == null)
                _stage2Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Backgrounds/Stage2_Background.png");

            if (_stage3Background == null)
                _stage3Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Backgrounds/Stage3_Background.png");

            if (_stage4Background == null)
                _stage4Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Backgrounds/Stage4_Background.png");
#endif
        }

#if UNITY_EDITOR
        public void AutoAssignEditorSprites()
        {
            _stage1Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Backgrounds/Stage1_Background.png");
            _stage2Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Backgrounds/Stage2_Background.png");
            _stage3Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Backgrounds/Stage3_Background.png");
            _stage4Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Backgrounds/Stage4_Background.png");
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.Title || state == GameState.StageSelect)
            {
                SetBackgroundSprite(_stage1Background);
            }
        }

        public void UpdateStageBackground(int stage)
        {
            FindBackgroundRenderer();
            if (_backgroundRenderer == null) return;

            Sprite targetSprite = _stage1Background;
            switch (stage)
            {
                case 1: targetSprite = _stage1Background; break;
                case 2: targetSprite = _stage2Background; break;
                case 3: targetSprite = _stage3Background; break;
                case 4: targetSprite = _stage4Background != null ? _stage4Background : _stage3Background; break;
            }

            SetBackgroundSprite(targetSprite);
        }

        private void SetBackgroundSprite(Sprite sprite)
        {
            if (_backgroundRenderer == null || sprite == null) return;

            _backgroundRenderer.sprite = sprite;
            _backgroundRenderer.drawMode = SpriteDrawMode.Simple;
            _backgroundRenderer.sortingOrder = -10;

            // 보스전 카메라 시네마틱(상단 팬업 Y=4.2 및 7.5 대형 줌아웃)에도 빈틈없이 덮도록 스케일 대폭 확장
            float spriteHeight = sprite.rect.height / sprite.pixelsPerUnit;
            float spriteWidth = sprite.rect.width / sprite.pixelsPerUnit;

            float targetHeight = 32.0f;
            float targetWidth = 46.0f;
            float scaleY = targetHeight / spriteHeight;
            float scaleX = targetWidth / spriteWidth;
            float finalScale = Mathf.Max(scaleX, scaleY);

            _backgroundRenderer.transform.localScale = new Vector3(finalScale, finalScale, 1f);
            _backgroundRenderer.transform.position = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (_backgroundRenderer == null) return;

            Camera cam = Camera.main;
            if (cam != null)
            {
                // 카메라 이동 시 배경이 카메라 위치의 50%를 부드럽게 추종하여 원근감(Parallax) 부여 및 시야 이탈 원천 차단
                Vector3 camPos = cam.transform.position;
                _backgroundRenderer.transform.position = new Vector3(camPos.x * 0.4f, camPos.y * 0.5f, 0f);
            }
        }
    }
}
