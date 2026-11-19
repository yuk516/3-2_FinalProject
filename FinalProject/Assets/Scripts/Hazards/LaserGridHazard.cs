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
            _collider.size = new Vector2(1.3f, 14.5f);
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
            if (_beamSprite == null)
                _beamSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed02.png")
                              ?? LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Parts/beamLong1.png");
            if (_warningSprite == null)
                _warningSprite = LoadSpriteSafe("Assets/Sprites/Kenney_SpaceShooter/PNG/Lasers/laserRed14.png")
                                 ?? _beamSprite;
#endif
            if (_beamSprite == null)
            {
                _beamSprite = CreateFallbackBeamSprite();
            }
            if (_warningSprite == null)
            {
                _warningSprite = _beamSprite;
            }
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
            Texture2D tex = new Texture2D(32, 64);
            Color[] colors = new Color[32 * 64];
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dist = Mathf.Abs(x - 16f) / 16f;
                    colors[y * 32 + x] = dist < 0.35f ? Color.white : new Color(1f, 0.25f, 0.25f, 0.95f);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 64), new Vector2(0.5f, 0.5f), 32);
        }

        private void BuildVisuals()
        {
            // 1. 상/하단 전자기 방출 노드 (발전기 타워)
            _topNode = new GameObject("Top_Node");
            _topNode.transform.SetParent(transform, false);
            _topNode.transform.localPosition = new Vector3(0f, 5.3f, 0f);
            _topNode.transform.localScale = Vector3.one * 1.3f;
            SpriteRenderer topSr = _topNode.AddComponent<SpriteRenderer>();
            topSr.sprite = _generatorSprite ?? _beamSprite;
            topSr.sortingOrder = 9;
            topSr.color = new Color(1f, 0.35f, 0.35f);

            _bottomNode = new GameObject("Bottom_Node");
            _bottomNode.transform.SetParent(transform, false);
            _bottomNode.transform.localPosition = new Vector3(0f, -5.3f, 0f);
            _bottomNode.transform.localScale = new Vector3(1.3f, -1.3f, 1f);
            SpriteRenderer btmSr = _bottomNode.AddComponent<SpriteRenderer>();
            btmSr.sprite = _generatorSprite ?? _beamSprite;
            btmSr.sortingOrder = 9;
            btmSr.color = new Color(1f, 0.35f, 0.35f);

            // 2. 사전 경고 점멸선 (Warning Line)
            _warningLineObj = new GameObject("Warning_Line");
            _warningLineObj.transform.SetParent(transform, false);
            _warningLineObj.transform.localPosition = Vector3.zero;
            _warningLineObj.transform.localScale = new Vector3(0.45f, 14.5f, 1f);
            SpriteRenderer warnSr = _warningLineObj.AddComponent<SpriteRenderer>();
            warnSr.sprite = _warningSprite;
            warnSr.sortingOrder = 7;
            warnSr.color = new Color(1f, 0.2f, 0.2f, 0.85f);

            // 3. 고압 레이저 외곽 네온 기둥 (Outer Active Beam)
            _activeBeamObj = new GameObject("Active_Beam");
            _activeBeamObj.transform.SetParent(transform, false);
            _activeBeamObj.transform.localPosition = Vector3.zero;
            _activeBeamObj.transform.localScale = new Vector3(1.5f, 14.5f, 1f);
            SpriteRenderer beamSr = _activeBeamObj.AddComponent<SpriteRenderer>();
            beamSr.sprite = _beamSprite;
            beamSr.sortingOrder = 8;
            beamSr.color = new Color(1f, 0.2f, 0.2f, 0.95f);
            _activeBeamObj.SetActive(false);

            // 4. 고압 레이저 중앙 고열 코어 (Inner Hot Core)
            _coreBeamObj = new GameObject("Core_Beam");
            _coreBeamObj.transform.SetParent(transform, false);
            _coreBeamObj.transform.localPosition = Vector3.zero;
            _coreBeamObj.transform.localScale = new Vector3(0.55f, 14.5f, 1f);
            SpriteRenderer coreSr = _coreBeamObj.AddComponent<SpriteRenderer>();
            coreSr.sprite = _beamSprite;
            coreSr.sortingOrder = 9;
            coreSr.color = new Color(1f, 1f, 0.8f, 0.98f);
            _coreBeamObj.SetActive(false);
        }

        private IEnumerator LaserSequenceRoutine()
        {
            // [페이즈 1] 경고 점멸 (1.4초)
            SpriteRenderer warnSr = _warningLineObj.GetComponent<SpriteRenderer>();
            float warnElapsed = 0f;
            while (warnElapsed < _warningDuration)
            {
                if (warnSr != null)
                {
                    Color c = warnSr.color;
                    c.a = c.a > 0.4f ? 0.15f : 0.95f;
                    warnSr.color = c;
                }
                yield return new WaitForSeconds(0.1f);
                warnElapsed += 0.1f;
            }

            // 경고선 종료 후 고압 레이저 격벽 가동
            if (_warningLineObj != null) _warningLineObj.SetActive(false);
            if (_activeBeamObj != null) _activeBeamObj.SetActive(true);
            if (_coreBeamObj != null) _coreBeamObj.SetActive(true);
            if (_collider != null) _collider.enabled = true;

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.06f, 0.1f);
            }

            // [페이즈 2] 고압 레이저 방출 유지 (2.0초) 및 맥동
            float activeElapsed = 0f;
            while (activeElapsed < _activeDuration)
            {
                activeElapsed += Time.deltaTime;
                float pulse = 1.4f + 0.25f * Mathf.Sin(Time.time * 26f);
                if (_activeBeamObj != null) _activeBeamObj.transform.localScale = new Vector3(pulse, 14.5f, 1f);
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
