using System.Collections.Generic;
using UnityEngine;

namespace FallingDodger.Utils
{
    /// <summary>
    /// [빌드 완전 호환 리소스 로더]
    /// - UnityEditor.AssetDatabase 의존성을 완전히 제거하여 에디터·Standalone(.exe)·타 PC 빌드 모두에서 100% 동일 작동
    /// - Multiple 스프라이트 모드(Kenney 에셋) 자동 폴백 및 메모리 캐싱으로 런타임 부하 최소화
    /// </summary>
    public static class ResourceAssetLoader
    {
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Texture2D> _textureCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, AudioClip> _audioCache = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, Font> _fontCache = new Dictionary<string, Font>();

        public static Sprite LoadSprite(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            if (_spriteCache.TryGetValue(resourcePath, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Sprite s = Resources.Load<Sprite>(resourcePath);
            if (s == null)
            {
                Sprite[] all = Resources.LoadAll<Sprite>(resourcePath);
                if (all != null && all.Length > 0)
                {
                    s = all[0];
                }
            }

            if (s != null)
            {
                _spriteCache[resourcePath] = s;
            }
            return s;
        }

        public static Texture2D LoadTexture(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            if (_textureCache.TryGetValue(resourcePath, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                _textureCache[resourcePath] = tex;
            }
            return tex;
        }

        public static AudioClip LoadAudioClip(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            if (_audioCache.TryGetValue(resourcePath, out AudioClip cached) && cached != null)
            {
                return cached;
            }

            AudioClip clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null)
            {
                _audioCache[resourcePath] = clip;
            }
            return clip;
        }

        public static Font LoadFont(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;

            if (_fontCache.TryGetValue(resourcePath, out Font cached) && cached != null)
            {
                return cached;
            }

            Font font = Resources.Load<Font>(resourcePath);
            if (font != null)
            {
                _fontCache[resourcePath] = font;
            }
            return font;
        }
    }
}
