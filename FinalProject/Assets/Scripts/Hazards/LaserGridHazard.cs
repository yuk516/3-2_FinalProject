using System.Collections;
using UnityEngine;
using FallingDodger.Player;
using FallingDodger.Utils;

namespace FallingDodger.Hazards
{
    /// <summary>
    /// [4단계 레벨 기믹] 전자기 레이저 격벽 (Laser Grid)
    /// - 지정된 X 좌표 라인에 1.4초간 붉은 경고 가이드선 점멸
    /// - 2.0초간 전장을 종단하는 2중 네온/코어 고압 레이저 격벽 방출 및 안전 구역 선점 유도
    /// </summary>
    public class LaserGridHazard : MonoBehaviour
    {
        [Header("레이저 격벽 스프라이트 리소스")]
        [SerializeField] private Sprite _generatorSprite;
        [SerializeField] private Sprite _beamSprite;
        [SerializeField] private Sprite _warningSprite;

        [Header("격벽 시퀀스 시간")]
        [SerializeField] private float _warningDuration = 1.4f;
        [SerializeField] private float _activeDuration = 2.0f;

        private GameObject _topNode;
        private GameObject _bottomNode;
        private GameObject _warningLineObj;
        private GameObject _activeBeamObj;
        private GameObject _coreBeamObj;
        private BoxCollider2D _collider;

        public void Initialize(float targetX, float warningDuration = 1.4f, float activeDuration = 2.0f)
        {
            transform.position = new Vector3(targetX, 0f, 0f);
            _warningDuration = warningDuration;
            _activeDuration = activeDuration;
        }

        private void Awake()
        {
            tag = "Obstacle";
            LoadSprites();
            BuildVisuals();

            _collider = gameObject.AddComponent<BoxCollider2D>();
            _collider.isTrigger = true;
            _collider.size = new Vector2(0.75f, 14.5f);
            _collider.enabled = false; // 경고 단계에서는 데미지 판정 없음
        }

        private void Start()
        {
            StartCoroutine(LaserSequenceRoutine());
        }

        private void LoadSprites()
        {
#if UNITY_EDITOR
            if (_generatorSprite == null)
                _generatorSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Parts/engine5.png")
                                   ?? LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Parts/turretBase_small.png");
#endif
            // 주의: Kenney laserRed02.png는 9x37px로 매우 작아 스케일링 시 얇고 짧아 화면에 잘 보이지 않음.
            // 전장 최상단~최하단을 꽉 채우는 고시인성 풀스크린 레이저 격벽을 위해 전용 프로시저럴 네온 빔 텍스처(1x1 유닛) 사용.
            _beamSprite = CreateFallbackBeamSprite();
            _warningSprite = CreateFallbackWarningSprite();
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

        private static Sprite CreateFallbackBeamSprite()
        {
            Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            Color[] colors = new Color[32 * 32];
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dist = Mathf.Abs(x - 15.5f) / 15.5f;
                    float alpha = Mathf.Pow(1f - dist, 1.4f);
                    colors[y * 32 + x] = dist < 0.35f
                        ? new Color(1f, 1f, 1f, 1f)
                        : new Color(1f, 0.25f, 0.35f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite CreateFallbackWarningSprite()
        {
            Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            Color[] colors = new Color[32 * 32];
            for (int y = 0; y < 32; y++)
            {
                bool dash = (y % 8) < 5;
                for (int x = 0; x < 32; x++)
                {
                    float dist = Mathf.Abs(x - 15.5f) / 15.5f;
                    float alpha = 0f;
                    if (dist < 0.25f) alpha = dash ? 1.0f : 0.35f;
                    else if (dist < 0.9f) alpha = (1f - dist) * (dash ? 0.65f : 0.2f);
                    colors[y * 32 + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        private void BuildVisuals()
        {
            // 1. 상/하단 전자기 방출 노드 (시야 방해 없는 슬림 사이즈로 ±4.75 배치)
            _topNode = new GameObject("Top_Node");
            _topNode.transform.SetParent(transform, false);
            _topNode.transform.localPosition = new Vector3(0f, 4.75f, 0f);
            _topNode.transform.localScale = Vector3.one * 0.95f;
            SpriteRenderer topSr = _topNode.AddComponent<SpriteRenderer>();
            topSr.sprite = _generatorSprite ?? _beamSprite;
            topSr.sortingOrder = 14;
            topSr.color = new Color(1f, 0.85f, 0.2f);

            _bottomNode = new GameObject("Bottom_Node");
            _bottomNode.transform.SetParent(transform, false);
            _bottomNode.transform.localPosition = new Vector3(0f, -4.75f, 0f);
            _bottomNode.transform.localScale = new Vector3(0.95f, -0.95f, 1f);
            SpriteRenderer btmSr = _bottomNode.AddComponent<SpriteRenderer>();
            btmSr.sprite = _generatorSprite ?? _beamSprite;
            btmSr.sortingOrder = 14;
            btmSr.color = new Color(1f, 0.85f, 0.2f);

            // 2. 사전 경고 점멸선 (시야를 가리지 않는 슬림한 네온 가이드선)
            _warningLineObj = new GameObject("Warning_Line");
            _warningLineObj.transform.SetParent(transform, false);
            _warningLineObj.transform.localPosition = Vector3.zero;
            _warningLineObj.transform.localScale = new Vector3(0.22f, 16.0f, 1f);
            SpriteRenderer warnSr = _warningLineObj.AddComponent<SpriteRenderer>();
            warnSr.sprite = _warningSprite;
            warnSr.sortingOrder = 12;
            warnSr.color = new Color(1f, 0.9f, 0.15f, 0.5f);

            // 3. 고압 레이저 외곽 네온 기둥 (날렵하고 선명한 고압 빔)
            _activeBeamObj = new GameObject("Active_Beam");
            _activeBeamObj.transform.SetParent(transform, false);
            _activeBeamObj.transform.localPosition = Vector3.zero;
            _activeBeamObj.transform.localScale = new Vector3(0.75f, 16.0f, 1f);
            SpriteRenderer beamSr = _activeBeamObj.AddComponent<SpriteRenderer>();
            beamSr.sprite = _beamSprite;
            beamSr.sortingOrder = 13;
            beamSr.color = new Color(1f, 0.15f, 0.35f, 0.92f);
            _activeBeamObj.SetActive(false);

            // 4. 고압 레이저 중앙 고열 코어
            _coreBeamObj = new GameObject("Core_Beam");
            _coreBeamObj.transform.SetParent(transform, false);
            _coreBeamObj.transform.localPosition = Vector3.zero;
            _coreBeamObj.transform.localScale = new Vector3(0.26f, 16.0f, 1f);
            SpriteRenderer coreSr = _coreBeamObj.AddComponent<SpriteRenderer>();
            coreSr.sprite = _beamSprite;
            coreSr.sortingOrder = 14;
            coreSr.color = new Color(1f, 1f, 0.85f, 0.98f);
            _coreBeamObj.SetActive(false);
        }

        private IEnumerator LaserSequenceRoutine()
        {
            // [페이즈 1] 경고 점멸 (1.4초, 네온 노랑 <-> 빨강 깔끔한 점멸)
            SpriteRenderer warnSr = _warningLineObj.GetComponent<SpriteRenderer>();
            float warnElapsed = 0f;
            bool toggle = false;
            while (warnElapsed < _warningDuration)
            {
                toggle = !toggle;
                if (warnSr != null)
                {
                    warnSr.color = toggle
                        ? new Color(1f, 0.95f, 0.15f, 0.55f)
                        : new Color(1f, 0.15f, 0.1f, 0.25f);
                }
                yield return new WaitForSeconds(0.1f);
                warnElapsed += 0.1f;
            }

            // 경고선 종료 후 고압 레이저 격벽 가동 + 효과음
            if (_warningLineObj != null) _warningLineObj.SetActive(false);
            if (_activeBeamObj != null) _activeBeamObj.SetActive(true);
            if (_coreBeamObj != null) _coreBeamObj.SetActive(true);
            if (_collider != null) _collider.enabled = true;

            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.PlaySFX(FallingDodger.Audio.SFXType.HazardPulse, 1.15f);
            }

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.08f, 0.14f);
            }

            // [페이즈 2] 고압 레이저 방출 유지 (2.0초) 및 맥동
            float activeElapsed = 0f;
            while (activeElapsed < _activeDuration)
            {
                activeElapsed += Time.deltaTime;
                float pulse = 0.75f + 0.14f * Mathf.Sin(Time.time * 26f);
                if (_activeBeamObj != null) _activeBeamObj.transform.localScale = new Vector3(pulse, 16.0f, 1f);
                yield return null;
            }

            // [페이즈 3] 감쇠 및 방전 종료
            if (_collider != null) _collider.enabled = false;
            float fadeElapsed = 0f;
            SpriteRenderer beamSr = _activeBeamObj != null ? _activeBeamObj.GetComponent<SpriteRenderer>() : null;
            SpriteRenderer coreSr = _coreBeamObj != null ? _coreBeamObj.GetComponent<SpriteRenderer>() : null;

            while (fadeElapsed < 0.35f)
            {
                fadeElapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(1f, 0f, fadeElapsed / 0.35f);
                if (beamSr != null) beamSr.color = new Color(1f, 0.2f, 0.2f, alpha * 0.95f);
                if (coreSr != null) coreSr.color = new Color(1f, 1f, 0.8f, alpha * 0.98f);
                yield return null;
            }

            Destroy(gameObject);
        }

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
