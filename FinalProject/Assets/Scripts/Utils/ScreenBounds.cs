using UnityEngine;

namespace FallingDodger.Utils
{
    /// <summary>
    /// 2D 직교(Orthographic) 카메라 기반 화면 월드 경계 계산 및 위치 제어 유틸리티
    /// </summary>
    public static class ScreenBounds
    {
        private static Camera _mainCamera;

        public static Camera MainCamera
        {
            get
            {
                if (_mainCamera == null)
                {
                    _mainCamera = Camera.main;
                }
                return _mainCamera;
            }
        }

        /// <summary>
        /// 현재 카메라의 월드 좌표 기준 경계 반환
        /// </summary>
        public static Bounds2D GetWorldBounds(Camera camera = null)
        {
            Camera cam = camera != null ? camera : MainCamera;
            if (cam == null)
            {
                Debug.LogWarning("[ScreenBounds] Main Camera를 찾을 수 없습니다. 기본 경계(-5 ~ 5)를 반환합니다.");
                return new Bounds2D(-5f, 5f, -5f, 5f);
            }

            float verticalSize = cam.orthographicSize;
            float horizontalSize = verticalSize * cam.aspect;
            Vector3 camPos = cam.transform.position;

            return new Bounds2D(
                minX: camPos.x - horizontalSize,
                maxX: camPos.x + horizontalSize,
                minY: camPos.y - verticalSize,
                maxY: camPos.y + verticalSize
            );
        }

        /// <summary>
        /// 월드 위치를 화면 경계 안으로 제한 (여백 설정 가능)
        /// </summary>
        public static Vector2 ClampPosition(Vector2 position, float paddingX = 0.5f, float paddingY = 0.5f)
        {
            Bounds2D bounds = GetWorldBounds();
            float clampedX = Mathf.Clamp(position.x, bounds.MinX + paddingX, bounds.MaxX - paddingX);
            float clampedY = Mathf.Clamp(position.y, bounds.MinY + paddingY, bounds.MaxY - paddingY);
            return new Vector2(clampedX, clampedY);
        }

        /// <summary>
        /// 오브젝트가 화면 아래(낙하 완료 지점)를 벗어났는지 확인
        /// </summary>
        public static bool IsBelowScreen(Vector2 position, float threshold = 1.0f)
        {
            Bounds2D bounds = GetWorldBounds();
            return position.y < (bounds.MinY - threshold);
        }

        /// <summary>
        /// 화면 상단 스폰을 위한 무작위 X 좌표 및 스폰 위치 생성
        /// </summary>
        public static Vector2 GetRandomTopSpawnPosition(float spawnOffsetY = 1.0f, float paddingX = 0.5f)
        {
            Bounds2D bounds = GetWorldBounds();
            float randomX = Random.Range(bounds.MinX + paddingX, bounds.MaxX - paddingX);
            float spawnY = bounds.MaxY + spawnOffsetY;
            return new Vector2(randomX, spawnY);
        }
    }

    public readonly struct Bounds2D
    {
        public float MinX { get; }
        public float MaxX { get; }
        public float MinY { get; }
        public float MaxY { get; }

        public float Width => MaxX - MinX;
        public float Height => MaxY - MinY;

        public Bounds2D(float minX, float maxX, float minY, float maxY)
        {
            MinX = minX;
            MaxX = maxX;
            MinY = minY;
            MaxY = maxY;
        }
    }
}
