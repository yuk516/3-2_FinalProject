using System;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Core;
using FallingDodger.Player;

namespace FallingDodger.UI
{
    public partial class InGameHUD : MonoBehaviour
    {
        private void InitStyles()
        {
            if (_isInitialized) return;

            _roundedPanelTex = GenerateRoundedRectTexture(64, 12, false);
            _roundedBorderTex = GenerateRoundedRectTexture(64, 12, true);
            _gradientVTex = GenerateVerticalGradientTexture(64);
            _vignetteTex = GenerateEdgeVignetteTexture(128);

            _roundedPanelStyle = new GUIStyle();
            _roundedPanelStyle.normal.background = _roundedPanelTex;
            _roundedPanelStyle.border = new RectOffset(14, 14, 14, 14);

            _roundedBorderStyle = new GUIStyle();
            _roundedBorderStyle.normal.background = _roundedBorderTex;
            _roundedBorderStyle.border = new RectOffset(14, 14, 14, 14);

            _labelBaseStyle = new GUIStyle(GUI.skin.label);
            SetTextColor(_labelBaseStyle, COL_TEXT_PRIMARY);

            // GC 최적화: 프레임당 수십 회 발생하던 new GUIStyle 할당을 제거하기 위한 재사용 스타일 캐시
            _shadowLabelStyle = new GUIStyle(GUI.skin.label);
            _measureStyle = new GUIStyle(GUI.skin.label);

            _isInitialized = true;
        }

        private static Texture2D GenerateRoundedRectTexture(int size, int radius, bool borderOnly)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            float r = radius;
            float borderThickness = 2.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (size - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (size - 1 - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    float outerAlpha = Mathf.Clamp01(r - dist + 0.5f);
                    if (borderOnly)
                    {
                        float innerAlpha = Mathf.Clamp01((r - borderThickness) - dist + 0.5f);
                        float edgeAlpha = Mathf.Clamp01(outerAlpha - innerAlpha);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, edgeAlpha);
                    }
                    else
                    {
                        pixels[y * size + x] = new Color(1f, 1f, 1f, outerAlpha);
                    }
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateVerticalGradientTexture(int height)
        {
            Texture2D tex = new Texture2D(2, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[2 * height];
            for (int y = 0; y < height; y++)
            {
                // Unity Texture2D y=0 is bottom, y=height-1 is top
                float t = (float)y / (height - 1);
                float shade = Mathf.Lerp(0.76f, 1.12f, t);
                Color c = new Color(shade, shade, shade, 1f);
                pixels[y * 2] = c;
                pixels[y * 2 + 1] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateEdgeVignetteTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float alpha = Mathf.Pow(Mathf.Clamp01((edge - 0.52f) / 0.48f), 2.1f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private void SetTextColor(GUIStyle style, Color color)
        {
            if (style == null) return;
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
            style.onNormal.textColor = color;
            style.onHover.textColor = color;
            style.onActive.textColor = color;
            style.onFocused.textColor = color;
        }


        #region 핵심 디자인 시스템 프리미티브 (Glassmorphism, Juicy Buttons, Shadow Typography)

        private void DrawModalScrim()
        {
            float ease = GetModalEase();
            GUI.color = new Color(COL_BG_SCRIM.r, COL_BG_SCRIM.g, COL_BG_SCRIM.b, COL_BG_SCRIM.a * ease);
            GUI.DrawTexture(new Rect(0, 0, DESIGN_WIDTH, DESIGN_HEIGHT), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        /// <summary>
        /// 깊이감 있는 Sci-Fi 다크 글래스 패널 (라운드 코너 + 그림자 + 상단 스페큘러 + 네온 테두리 + 코너 브래킷)
        /// </summary>
        private void DrawGlassPanel(Rect rect, Color fillColor, Color accentBorder, bool withCornerBrackets = true)
        {
            // 1. 소프트 드롭 섀도우
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.Box(new Rect(rect.x + 4, rect.y + 6, rect.width, rect.height), "", _roundedPanelStyle);

            // 2. 글래스 바디
            GUI.color = fillColor;
            GUI.Box(rect, "", _roundedPanelStyle);

            // 3. 상단 1px 미세 광택 하이라이트 (입체감)
            GUI.color = new Color(1f, 1f, 1f, 0.08f);
            GUI.DrawTexture(new Rect(rect.x + 12, rect.y + 2, rect.width - 24, 2), Texture2D.whiteTexture);

            // 4. 네온 외곽선
            GUI.color = accentBorder;
            GUI.Box(rect, "", _roundedBorderStyle);

            // 5. 전술 코너 브래킷 장식 (SF 조종석 감성)
            if (withCornerBrackets)
            {
                float bLen = 14f;
                float bTh = 2.5f;
                GUI.color = new Color(accentBorder.r, accentBorder.g, accentBorder.b, Mathf.Min(1f, accentBorder.a + 0.35f));
                // 좌상단
                GUI.DrawTexture(new Rect(rect.x - 1, rect.y - 1, bLen, bTh), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x - 1, rect.y - 1, bTh, bLen), Texture2D.whiteTexture);
                // 우상단
                GUI.DrawTexture(new Rect(rect.x + rect.width - bLen + 1, rect.y - 1, bLen, bTh), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x + rect.width - bTh + 1, rect.y - 1, bTh, bLen), Texture2D.whiteTexture);
                // 좌하단
                GUI.DrawTexture(new Rect(rect.x - 1, rect.y + rect.height - bTh + 1, bLen, bTh), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x - 1, rect.y + rect.height - bLen + 1, bTh, bLen), Texture2D.whiteTexture);
                // 우하단
                GUI.DrawTexture(new Rect(rect.x + rect.width - bLen + 1, rect.y + rect.height - bTh + 1, bLen, bTh), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x + rect.width - bTh + 1, rect.y + rect.height - bLen + 1, bTh, bLen), Texture2D.whiteTexture);
            }

            GUI.color = Color.white;
        }

        /// <summary>
        /// 표준 다크 글래스 모달 프레임 (헤더 바 + 액센트 라인 + 타이틀 드롭섀도우)
        /// </summary>
        private Rect DrawTacticalModal(Rect baseRect, string title, string subtitle, Color accentColor)
        {
            float ease = GetModalEase();
            float slideOffset = (1f - ease) * 18f;
            Rect rect = new Rect(baseRect.x, baseRect.y + slideOffset, baseRect.width, baseRect.height);

            DrawGlassPanel(rect, COL_PANEL_DEEP, new Color(accentColor.r, accentColor.g, accentColor.b, 0.75f), true);

            // 헤더 영역 (높이 56px — 8px 그리드 준수)
            Rect headerRect = new Rect(rect.x + 2, rect.y + 2, rect.width - 4, 54);
            GUI.color = COL_PANEL_HEADER;
            GUI.Box(headerRect, "", _roundedPanelStyle);

            // 헤더 하단 네온 디바이더
            GUI.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.85f);
            GUI.DrawTexture(new Rect(rect.x + 16, rect.y + 54, rect.width - 32, 2), Texture2D.whiteTexture);

            // 좌측 액센트 필 바
            GUI.DrawTexture(new Rect(rect.x + 24, rect.y + 15, 5, 26), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 메인 타이틀 (좌측 정렬, 선명한 그림자)
            DrawShadowLabel(new Rect(rect.x + 40, rect.y + 10, rect.width - 240, 36), title, 18, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_PRIMARY);

            // 우측 서브태그
            if (!string.IsNullOrEmpty(subtitle))
            {
                DrawShadowLabel(new Rect(rect.x + rect.width - 280, rect.y + 12, 256, 32), subtitle, 11, FontStyle.Bold, TextAnchor.MiddleRight, accentColor);
            }

            return rect;
        }

        /// <summary>
        /// 높은 가독성을 보장하는 드롭섀도우 텍스트 렌더러 (GC Zero 캐시 스타일 재사용)
        /// </summary>
        private void DrawShadowLabel(Rect rect, string text, int fontSize, FontStyle fontStyle, TextAnchor align, Color color, bool wordWrap = false, bool richText = false)
        {
            _shadowLabelStyle.font = _kenneyFont != null ? _kenneyFont : GUI.skin.font;
            _shadowLabelStyle.fontSize = fontSize;
            _shadowLabelStyle.fontStyle = fontStyle;
            _shadowLabelStyle.alignment = align;
            _shadowLabelStyle.wordWrap = wordWrap;
            _shadowLabelStyle.richText = richText;

            // 다크 드롭 섀도우 (게임 배경 위에서도 뚜렷한 대비 보장)
            if (!richText)
            {
                SetTextColor(_shadowLabelStyle, new Color(0f, 0f, 0f, 0.72f * color.a));
                GUI.Label(new Rect(rect.x + 1.5f, rect.y + 2f, rect.width, rect.height), text, _shadowLabelStyle);
            }

            SetTextColor(_shadowLabelStyle, color);
            GUI.Label(rect, text, _shadowLabelStyle);
        }

        /// <summary>
        /// Game Feel & Juiciness 적용 전술 버튼
        /// - 호버 시 부드러운 확장/네온 발광, 클릭 시 눌림 피드백, 비활성 상태 지원
        /// </summary>
        private bool DrawTacticalButton(Rect rect, string label, string id, Color accentColor, int fontSize = 18, bool isPrimary = false, bool isDisabled = false, string subLabel = null)
        {
            Vector2 mousePos = Event.current.mousePosition;
            bool isHover = !isDisabled && rect.Contains(mousePos);
            bool isPressed = isHover && _isMouseHeld;

            if (!_hoverStates.TryGetValue(id, out float hoverT)) hoverT = 0f;
            if (Event.current.type == EventType.Repaint)
            {
                float targetHover = isHover ? 1f : 0f;
                hoverT = Mathf.MoveTowards(hoverT, targetHover, Time.unscaledDeltaTime * 9f);
                _hoverStates[id] = hoverT;
            }

            // 호버 리프트 & 클릭 눌림 오프셋
            float expand = hoverT * 2.5f;
            float pressY = isPressed ? 2.5f : -hoverT * 1.5f;
            Rect drawRect = new Rect(rect.x - expand, rect.y + pressY - expand * 0.5f, rect.width + expand * 2f, rect.height + expand);

            // 1. 버튼 그림자 (클릭 시 얕아짐)
            float shadowY = isPressed ? 2f : 5f + hoverT * 2f;
            GUI.color = new Color(0f, 0f, 0f, isDisabled ? 0.25f : 0.55f);
            GUI.Box(new Rect(drawRect.x + 2, drawRect.y + shadowY, drawRect.width, drawRect.height), "", _roundedPanelStyle);

            // 2. 호버 외곽 글로우
            if (hoverT > 0.01f && !isDisabled)
            {
                GUI.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.22f * hoverT);
                GUI.Box(new Rect(drawRect.x - 4, drawRect.y - 4, drawRect.width + 8, drawRect.height + 8), "", _roundedPanelStyle);
            }

            // 3. 버튼 배경 필
            Color fillCol;
            if (isDisabled)
            {
                fillCol = new Color(0.12f, 0.15f, 0.20f, 0.75f);
            }
            else if (isPrimary)
            {
                fillCol = Color.Lerp(
                    new Color(accentColor.r * 0.82f, accentColor.g * 0.82f, accentColor.b * 0.82f, 0.96f),
                    new Color(Mathf.Min(1f, accentColor.r * 1.12f), Mathf.Min(1f, accentColor.g * 1.12f), Mathf.Min(1f, accentColor.b * 1.12f), 1f),
                    hoverT);
            }
            else
            {
                fillCol = Color.Lerp(
                    new Color(0.09f, 0.135f, 0.22f, 0.94f),
                    new Color(Mathf.Lerp(0.11f, accentColor.r * 0.42f, 0.85f), Mathf.Lerp(0.16f, accentColor.g * 0.42f, 0.85f), Mathf.Lerp(0.26f, accentColor.b * 0.42f, 0.85f), 0.98f),
                    hoverT);
            }

            GUI.color = fillCol;
            GUI.Box(drawRect, "", _roundedPanelStyle);

            // 4. 상단 광택 베벨 & 하단 깊이 립
            if (!isDisabled)
            {
                GUI.color = new Color(1f, 1f, 1f, isPrimary ? 0.26f : 0.12f + hoverT * 0.1f);
                GUI.DrawTexture(new Rect(drawRect.x + 12, drawRect.y + 2, drawRect.width - 24, 2), Texture2D.whiteTexture);

                GUI.color = new Color(0f, 0f, 0f, 0.28f);
                GUI.DrawTexture(new Rect(drawRect.x + 10, drawRect.y + drawRect.height - 4, drawRect.width - 20, 3), Texture2D.whiteTexture);
            }

            // 5. 네온 테두리
            Color borderCol = isDisabled
                ? new Color(0.28f, 0.33f, 0.40f, 0.55f)
                : new Color(accentColor.r, accentColor.g, accentColor.b, isPrimary ? 0.95f : (0.55f + hoverT * 0.45f));
            GUI.color = borderCol;
            GUI.Box(drawRect, "", _roundedBorderStyle);

            // 6. 좌우 호버 에너지 사이드바
            if (!isDisabled && hoverT > 0.05f)
            {
                float barH = (drawRect.height - 16f) * hoverT;
                float barY = drawRect.y + (drawRect.height - barH) * 0.5f;
                GUI.color = new Color(1f, 1f, 1f, 0.85f * hoverT);
                GUI.DrawTexture(new Rect(drawRect.x + 5, barY, 3, barH), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(drawRect.x + drawRect.width - 8, barY, 3, barH), Texture2D.whiteTexture);
            }

            GUI.color = Color.white;

            // 7. 텍스트 렌더링 (Primary 밝은 노랑/시안 계통도 고대비 보장)
            Color textCol = isDisabled ? COL_TEXT_MUTED : COL_TEXT_PRIMARY;
            if (string.IsNullOrEmpty(subLabel))
            {
                DrawShadowLabel(drawRect, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, textCol);
            }
            else
            {
                DrawShadowLabel(new Rect(drawRect.x, drawRect.y + 4, drawRect.width, drawRect.height * 0.54f), label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, textCol);
                DrawShadowLabel(new Rect(drawRect.x, drawRect.y + drawRect.height * 0.48f, drawRect.width, drawRect.height * 0.44f), subLabel, Mathf.Max(11, fontSize - 6), FontStyle.Bold, TextAnchor.MiddleCenter, isDisabled ? COL_TEXT_MUTED : new Color(0.95f, 0.97f, 1f, 0.85f));
            }

            // 8. 투명 히트 버튼으로 클릭 이벤트 수신
            if (isDisabled) return false;
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        /// <summary>
        /// 세그먼트 게이지 바 (스탯 레벨 / 체력 칸 / 실드 칸 시각화)
        /// </summary>
        private void DrawSegmentedBar(Rect rect, int current, int max, Color filledColor, Color emptyColor, float gap = 4f)
        {
            if (max <= 0) return;
            int clampedMax = Mathf.Clamp(max, 1, 16);
            float segW = (rect.width - gap * (clampedMax - 1)) / clampedMax;

            for (int i = 0; i < clampedMax; i++)
            {
                Rect segRect = new Rect(rect.x + i * (segW + gap), rect.y, segW, rect.height);
                bool filled = i < current;
                GUI.color = filled ? filledColor : emptyColor;
                GUI.DrawTexture(segRect, Texture2D.whiteTexture);

                if (filled)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.35f);
                    GUI.DrawTexture(new Rect(segRect.x, segRect.y, segRect.width, 2f), Texture2D.whiteTexture);
                }
            }
            GUI.color = Color.white;
        }

        /// <summary>
        /// 커스텀 Sci-Fi 글로우 슬라이더 (옵션 볼륨 조절용)
        /// </summary>
        private float DrawTacticalSlider(Rect rect, string label, float value, Color accentColor)
        {
            // 상단 라벨 & 우측 퍼센트 배지
            DrawShadowLabel(new Rect(rect.x, rect.y, rect.width - 80, 22), label, 13, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_PRIMARY);
            DrawShadowLabel(new Rect(rect.x + rect.width - 80, rect.y, 80, 22), $"{Mathf.RoundToInt(value * 100)}%", 14, FontStyle.Bold, TextAnchor.MiddleRight, accentColor);

            // 슬라이더 트랙 영역
            Rect trackRect = new Rect(rect.x, rect.y + 28, rect.width, 12);
            GUI.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);
            GUI.DrawTexture(trackRect, Texture2D.whiteTexture);
            DrawBorder(trackRect, new Color(0.25f, 0.35f, 0.48f, 0.7f), 1);

            // 채워진 게이지
            float fillW = Mathf.Clamp01(value) * (trackRect.width - 2);
            if (fillW > 1f)
            {
                GUI.color = accentColor;
                GUI.DrawTexture(new Rect(trackRect.x + 1, trackRect.y + 1, fillW, trackRect.height - 2), Texture2D.whiteTexture);
            }

            // 마우스 드래그/클릭 처리
            Rect hitRect = new Rect(trackRect.x - 8, trackRect.y - 8, trackRect.width + 16, trackRect.height + 16);
            float newValue = value;
            Event e = Event.current;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && hitRect.Contains(e.mousePosition))
            {
                newValue = Mathf.Clamp01((e.mousePosition.x - trackRect.x) / trackRect.width);
                e.Use();
            }

            // 네온 노브 핸들
            float knobX = trackRect.x + Mathf.Clamp01(newValue) * trackRect.width - 7f;
            Rect knobRect = new Rect(knobX, trackRect.y - 4f, 14f, 20f);
            GUI.color = COL_TEXT_PRIMARY;
            GUI.Box(knobRect, "", _roundedPanelStyle);
            GUI.color = accentColor;
            GUI.Box(knobRect, "", _roundedBorderStyle);
            GUI.color = Color.white;

            return newValue;
        }
        #endregion

        #region 그래픽 보조 유틸리티
        private void DrawBorder(Rect rect, Color color, int thickness)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private Texture2D GetShipTexture(string colorKey)
        {
            switch (colorKey.ToLower())
            {
                case "green": return _shipGreenTex;
                case "orange": return _shipOrangeTex;
                case "red": return _shipRedTex;
                case "blue":
                default: return _shipBlueTex;
            }
        }

        private string GetShipDisplayName(string colorKey)
        {
            switch (colorKey.ToLower())
            {
                case "green": return "Emerald Star (Green)";
                case "orange": return "Solar Flame (Orange)";
                case "red": return "Crimson Comet (Red)";
                case "blue":
                default: return "Astro Blue (Cruiser)";
            }
        }
        #endregion
    }
}
