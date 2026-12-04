using UnityEngine;
using FallingDodger.Core;
using FallingDodger.Utils;

namespace FallingDodger.Obstacles
{
    /// <summary>
    /// [필드 골드 코인 픽업]
    /// 웨이브 중 주기적으로 낙하하며, 플레이어가 능동적으로 이동해 획득하면 보너스 골드를 지급합니다.
    /// (초반 인크레멘탈 성장 체감 개선 및 리스크-리턴 이동 유도)
    /// </summary>
    public class GoldCoinPickup : MonoBehaviour
    {
        private static Sprite _cachedCoinSprite;

        [SerializeField] private float _fallSpeed = 3.4f;
        [SerializeField] private int _baseGoldValue = 15;
        private bool _collected = false;
        private float _spawnTime;

        private void Awake()
        {
            _spawnTime = Time.time;
            if (_cachedCoinSprite == null)
            {
                _cachedCoinSprite = CreateCoinSprite();
            }

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = _cachedCoinSprite;
            sr.sortingOrder = 7;

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;

            transform.localScale = Vector3.one * 0.62f;
        }

        public void Initialize(int baseGoldValue, float fallSpeed)
        {
            _baseGoldValue = Mathf.Max(1, baseGoldValue);
            _fallSpeed = Mathf.Max(1.5f, fallSpeed);
        }

        private void Update()
        {
            if (_collected) return;

            transform.Translate(Vector3.down * (_fallSpeed * Time.deltaTime), Space.World);

            // 경쾌한 펄스 & 살짝 좌우 반짝임 연출
            float pulse = 0.60f + Mathf.Sin((Time.time - _spawnTime) * 6.5f) * 0.06f;
            float spinX = 0.72f + Mathf.Abs(Mathf.Cos((Time.time - _spawnTime) * 3.8f)) * 0.28f;
            transform.localScale = new Vector3(pulse * spinX, pulse, 1f);

            Bounds2D bounds = ScreenBounds.GetWorldBounds();
            if (transform.position.y < bounds.MinY - 1.5f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;
            if (!other.CompareTag("Player")) return;

            _collected = true;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddGold(_baseGoldValue);
            }
            Destroy(gameObject);
        }

        private static Sprite CreateCoinSprite()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1.0f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // 외곽 글로우
                    if (r > 0.76f)
                    {
                        float glowA = Mathf.Clamp01((1.0f - r) / 0.24f) * 0.55f;
                        pixels[y * size + x] = new Color(1f, 0.85f, 0.25f, glowA);
                        continue;
                    }

                    // 코인 테두리 링
                    if (r > 0.62f)
                    {
                        pixels[y * size + x] = new Color(1f, 0.72f, 0.10f, 1f);
                        continue;
                    }

                    // 내부 광택 골드 + 중앙 다이아몬드 하이라이트
                    float diamond = Mathf.Abs(dx) + Mathf.Abs(dy);
                    if (diamond < 0.34f)
                    {
                        pixels[y * size + x] = new Color(1f, 0.98f, 0.78f, 1f);
                    }
                    else
                    {
                        pixels[y * size + x] = new Color(1f, 0.84f, 0.22f, 1f);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}
