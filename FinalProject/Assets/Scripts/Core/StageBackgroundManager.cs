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
        private Camera _cachedMainCamera;

        // 카메라 뷰포트 대비 6% 여유 마진 (일러스트 전체 약 94% 구도 보존 + 보스 줌인/줌아웃·진동 시 빈틈 0%)
        private const float CAMERA_OVERFILL_MARGIN = 1.06f;

        private void Awake()
        {
            FindBackgroundRenderer();
            LoadBackgroundSprites();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStageChanged -= UpdateStageBackground;
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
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
            if (_stage1Background == null)
                _stage1Background = FallingDodger.Utils.ResourceAssetLoader.LoadSprite("Sprites/Backgrounds/Stage1_Background");

            if (_stage2Background == null)
                _stage2Background = FallingDodger.Utils.ResourceAssetLoader.LoadSprite("Sprites/Backgrounds/Stage2_Background");

            if (_stage3Background == null)
                _stage3Background = FallingDodger.Utils.ResourceAssetLoader.LoadSprite("Sprites/Backgrounds/Stage3_Background");

            if (_stage4Background == null)
                _stage4Background = FallingDodger.Utils.ResourceAssetLoader.LoadSprite("Sprites/Backgrounds/Stage4_Background");
        }

#if UNITY_EDITOR
        public void AutoAssignEditorSprites()
        {
            _stage1Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/Backgrounds/Stage1_Background.png");
            _stage2Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/Backgrounds/Stage2_Background.png");
            _stage3Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/Backgrounds/Stage3_Background.png");
            _stage4Background = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/Backgrounds/Stage4_Background.png");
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

            FitBackgroundToCamera();
        }

        private void LateUpdate()
        {
            FitBackgroundToCamera();
        }

        /// <summary>
        /// 현재 메인 카메라의 화각(Orthographic Size)과 위치에 맞춰 배경 크기·위치를 실시간 동기화합니다.
        /// 일반 스테이지(Size 5.0), 보스 인트로 클로즈업(Size 4.6, Y=4.2), 보스 줌아웃(Size 7.5),
        /// 격퇴 후 줌인 복귀(7.5 -> 5.0) 전 구간에서 배경 원본 구도를 최대한 살리면서 검은 여백을 원천 차단합니다.
        /// </summary>
        private void FitBackgroundToCamera()
        {
            if (_backgroundRenderer == null || _backgroundRenderer.sprite == null) return;

            if (_cachedMainCamera == null)
            {
                _cachedMainCamera = Camera.main;
            }
            if (_cachedMainCamera == null) return;

            Sprite sprite = _backgroundRenderer.sprite;
            float spriteHeight = sprite.rect.height / sprite.pixelsPerUnit;
            float spriteWidth = sprite.rect.width / sprite.pixelsPerUnit;
            if (spriteHeight <= 0.0001f || spriteWidth <= 0.0001f) return;

            float camHeight = _cachedMainCamera.orthographicSize * 2f;
            float camWidth = camHeight * _cachedMainCamera.aspect;

            float scaleY = (camHeight * CAMERA_OVERFILL_MARGIN) / spriteHeight;
            float scaleX = (camWidth * CAMERA_OVERFILL_MARGIN) / spriteWidth;
            float finalScale = Mathf.Max(scaleX, scaleY);

            _backgroundRenderer.transform.localScale = new Vector3(finalScale, finalScale, 1f);
            Vector3 camPos = _cachedMainCamera.transform.position;
            _backgroundRenderer.transform.position = new Vector3(camPos.x, camPos.y, 0f);
        }
    }
}
