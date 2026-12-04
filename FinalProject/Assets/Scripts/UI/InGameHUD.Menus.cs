using System;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Core;
using FallingDodger.Player;

namespace FallingDodger.UI
{
    public partial class InGameHUD : MonoBehaviour
    {
        #region 1. 타이틀 화면 (Title Window — 8px Grid & Deep-Space Cockpit Layout)
        private void RenderTitleWindow()
        {
            // [A. 좌측 패널]: 파일럿 텔레메트리 상태창 (x:40, y:40, w:368, h:640)
            DrawPilotStatusBox(new Rect(40, 40, 368, 640));

            // [B. 우상단 히어로 배너]: 타이틀 로고 크레스트 (x:440, y:40, w:800, h:208)
            DrawGameTitleBox(new Rect(440, 40, 800, 208));

            // [C. 우하단 메인 액션 메뉴]: 8px 그리드 정렬 4단 전술 메뉴
            float btnX = 520f;
            float btnW = 640f;

            // 1. Hero Primary CTA — GAME START (솔라 오렌지, 펄스 테두리)
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 3.2f);
            Color startGlow = new Color(COL_ORANGE.r, COL_ORANGE.g * pulse, COL_ORANGE.b, 1f);
            if (DrawTacticalButton(new Rect(btnX, 280, btnW, 72), "GAME START", "title_start", startGlow, fontSize: 24, isPrimary: true, subLabel: "출격 구역 선택 (SECTOR SELECT)"))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenStageSelect();
            }

            // 2. 2분할 서브 메뉴 — SHOP & HANGAR
            float halfW = (btnW - 16f) / 2f;
            if (DrawTacticalButton(new Rect(btnX, 368, halfW, 64), "SHOP (상점)", "title_shop", COL_AMBER, fontSize: 18, subLabel: "스탯 영구 강화"))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenShop();
            }

            if (DrawTacticalButton(new Rect(btnX + halfW + 16f, 368, halfW, 64), "HANGAR (격납고)", "title_hangar", COL_CYAN, fontSize: 18, subLabel: "기체 & 패시브 변경"))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenShipSelect();
            }

            // 3. OPTIONS
            if (DrawTacticalButton(new Rect(btnX, 448, btnW, 56), "OPTIONS (환경 설정)", "title_options", COL_EMERALD, fontSize: 17))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenOptions();
            }

            // 4. QUIT GAME
            if (DrawTacticalButton(new Rect(btnX, 520, btnW, 52), "QUIT GAME (종료)", "title_quit", COL_SLATE, fontSize: 15))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.QuitGame();
            }

            // 하단 조작키 텔레메트리 필 바
            Rect guideBar = new Rect(btnX, 600, btnW, 40);
            DrawGlassPanel(guideBar, new Color(0.05f, 0.08f, 0.14f, 0.85f), new Color(0.22f, 0.35f, 0.50f, 0.55f), false);
            DrawShadowLabel(guideBar, "MOVE: A / D  또는  ← / →     |     PAUSE / BACK: ESC", 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_TEXT_SECONDARY);
        }

        private void DrawPilotStatusBox(Rect rect)
        {
            DrawGlassPanel(rect, COL_PANEL_DEEP, new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.65f), true);

            // 헤더 바
            Rect header = new Rect(rect.x + 2, rect.y + 2, rect.width - 4, 44);
            GUI.color = COL_PANEL_HEADER;
            GUI.Box(header, "", _roundedPanelStyle);
            GUI.color = new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.75f);
            GUI.DrawTexture(new Rect(rect.x + 16, rect.y + 44, rect.width - 32, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;
            DrawShadowLabel(header, "PILOT TELEMETRY // ASTRO-1", 13, FontStyle.Bold, TextAnchor.MiddleCenter, COL_CYAN);

            // 기체 홀로그램 받침 카드
            Rect shipPedestal = new Rect(rect.x + 24, rect.y + 56, rect.width - 48, 128);
            DrawGlassPanel(shipPedestal, new Color(0.04f, 0.07f, 0.13f, 0.9f), new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.35f), false);

            string shipColor = UpgradeManager.Instance != null ? UpgradeManager.Instance.CurrentShipColor : "blue";
            Texture2D curShipTex = GetShipTexture(shipColor);
            if (curShipTex != null)
            {
                float hoverBob = Mathf.Sin(Time.unscaledTime * 2.6f) * 4f;
                Rect shipRect = new Rect(shipPedestal.x + (shipPedestal.width - 76) / 2, shipPedestal.y + 12 + hoverBob, 76, 76);
                GUI.DrawTexture(shipRect, curShipTex, ScaleMode.ScaleToFit);
            }
            DrawShadowLabel(new Rect(shipPedestal.x + 8, shipPedestal.y + 96, shipPedestal.width - 16, 24), GetShipDisplayName(shipColor), 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_TEXT_PRIMARY);

            // 골드 보유 필 배지
            int gold = _gameManager != null ? _gameManager.CurrentGold : 0;
            Rect goldPill = new Rect(rect.x + 24, rect.y + 196, rect.width - 48, 40);
            DrawGlassPanel(goldPill, new Color(0.14f, 0.11f, 0.04f, 0.92f), new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.75f), false);
            DrawShadowLabel(goldPill, $"★  {gold:N0}  GOLD", 16, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);

            // 6대 스탯 행 (세그먼트 진행 바 포함, 8px 간격)
            float statY = rect.y + 252;
            float rowH = 54;

            DrawStatRow(rect.x + 24, statY + rowH * 0, rect.width - 48, "최대 체력 (HP)", UpgradeType.MaxHealth, COL_CRIMSON);
            DrawStatRow(rect.x + 24, statY + rowH * 1, rect.width - 48, "이동 속도 (SPD)", UpgradeType.MoveSpeed, COL_CYAN);
            DrawStatRow(rect.x + 24, statY + rowH * 2, rect.width - 48, "무적 시간 (INV)", UpgradeType.Invincibility, COL_AMBER);
            DrawStatRow(rect.x + 24, statY + rowH * 3, rect.width - 48, "임시 실드 (SHD)", UpgradeType.MaxShield, new Color(0.45f, 0.72f, 1f));
            DrawStatRow(rect.x + 24, statY + rowH * 4, rect.width - 48, "회피 확률 (DDG)", UpgradeType.DodgeChance, COL_EMERALD);
            DrawStatRow(rect.x + 24, statY + rowH * 5, rect.width - 48, "골드 배율 (GLD)", UpgradeType.GoldMultiplier, COL_ORANGE);

            // 하단 안내 문구
            DrawShadowLabel(new Rect(rect.x + 16, rect.y + 596, rect.width - 32, 28), "[SHOP]에서 나노 골드로 기체 성능을 영구 강화하세요", 11, FontStyle.Normal, TextAnchor.MiddleCenter, COL_TEXT_SECONDARY);
        }

        private void DrawStatRow(float x, float y, float w, string label, UpgradeType type, Color accentColor)
        {
            int lv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetLevel(type) : 0;
            int maxLv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetMaxLevel(type) : 5;
            string shipColor = UpgradeManager.Instance != null ? UpgradeManager.Instance.CurrentShipColor : "blue";
            string baseValStr = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetBaseStatDisplayString(type) : "-";

            string bonusValStr = "";
            Color bonusColor = Color.white;
            if (UpgradeManager.Instance != null)
            {
                switch (type)
                {
                    case UpgradeType.MaxHealth:
                        int bHp = UpgradeManager.Instance.GetShipPassiveBonusHealth(shipColor);
                        if (bHp > 0) { bonusValStr = $" +{bHp}"; bonusColor = COL_EMERALD; }
                        break;
                    case UpgradeType.MoveSpeed:
                        float bSpd = UpgradeManager.Instance.GetShipPassiveBonusSpeed(shipColor);
                        if (bSpd > 0f) { bonusValStr = $" +{bSpd:F1}"; bonusColor = COL_CYAN; }
                        break;
                    case UpgradeType.Invincibility:
                        float bInv = UpgradeManager.Instance.GetShipPassiveBonusInvincibility(shipColor);
                        if (bInv > 0f) { bonusValStr = $" +{bInv:F1}s"; bonusColor = COL_AMBER; }
                        break;
                    case UpgradeType.DodgeChance:
                        float bDdg = UpgradeManager.Instance.GetShipPassiveBonusDodge(shipColor);
                        if (bDdg > 0f) { bonusValStr = $" +{Mathf.RoundToInt(bDdg * 100)}%"; bonusColor = COL_CRIMSON; }
                        break;
                    case UpgradeType.GoldMultiplier:
                        float bGld = UpgradeManager.Instance.GetShipPassiveBonusGold(shipColor);
                        if (bGld > 0f) { bonusValStr = $" +{bGld:F1}"; bonusColor = COL_AMBER; }
                        break;
                }
            }

            // 상단 텍스트: 좌측 스탯명, 우측 수치 (+패시브 보너스)
            DrawShadowLabel(new Rect(x, y, w * 0.52f, 20), label, 12, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_PRIMARY);

            float valX = x + w * 0.52f;
            float valW = w * 0.48f;
            if (string.IsNullOrEmpty(bonusValStr))
            {
                DrawShadowLabel(new Rect(valX, y, valW, 20), baseValStr, 12, FontStyle.Bold, TextAnchor.MiddleRight, COL_TEXT_PRIMARY);
            }
            else
            {
                _measureStyle.font = _kenneyFont != null ? _kenneyFont : GUI.skin.font;
                _measureStyle.fontSize = 12;
                _measureStyle.fontStyle = FontStyle.Bold;
                _measureContent.text = bonusValStr;
                float bonusW = _measureStyle.CalcSize(_measureContent).x + 4f;
                DrawShadowLabel(new Rect(valX + valW - bonusW, y, bonusW, 20), bonusValStr, 12, FontStyle.Bold, TextAnchor.MiddleRight, bonusColor);
                DrawShadowLabel(new Rect(valX, y, valW - bonusW, 20), baseValStr, 12, FontStyle.Bold, TextAnchor.MiddleRight, COL_TEXT_PRIMARY);
            }

            // 하단: 레벨 태그 + 세그먼트 게이지 바
            DrawShadowLabel(new Rect(x, y + 24, 52, 16), $"Lv.{lv}", 10, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_SECONDARY);
            DrawSegmentedBar(new Rect(x + 54, y + 28, w - 54, 8), lv, maxLv, accentColor, new Color(0.16f, 0.22f, 0.30f, 0.85f), gap: 3f);
        }

        private void DrawGameTitleBox(Rect rect)
        {
            // 심우주 다크 메탈릭 크레스트 + 시안/오렌지 하이테크 글로우
            DrawGlassPanel(rect, new Color(0.06f, 0.09f, 0.17f, 0.94f), new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.72f), true);

            // 상단/하단 얇은 에너지 스트립
            GUI.color = new Color(COL_ORANGE.r, COL_ORANGE.g, COL_ORANGE.b, 0.85f);
            GUI.DrawTexture(new Rect(rect.x + 48, rect.y + 18, rect.width - 96, 2), Texture2D.whiteTexture);
            GUI.color = new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.55f);
            GUI.DrawTexture(new Rect(rect.x + 96, rect.y + rect.height - 20, rect.width - 192, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 메인 타이틀 (미세한 숨쉬는 네온 글로우)
            float glow = 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 2.2f);
            DrawShadowLabel(new Rect(rect.x, rect.y + 34, rect.width, 58), "ASTRO SURVIVOR", 40, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, glow));

            // 서브 타이틀 배지
            DrawShadowLabel(new Rect(rect.x, rect.y + 98, rect.width, 32), "E V O L U T I O N   //   S P A C E   S U R V I V A L", 15, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);

            // 슬로건
            DrawShadowLabel(new Rect(rect.x, rect.y + 142, rect.width, 28), "4단계 패턴 진화형 우주 탄막 회피 & 인크레멘탈 기체 강화 아케이드", 13, FontStyle.Normal, TextAnchor.MiddleCenter, COL_TEXT_SECONDARY);
        }
        #endregion

        #region 2. 상점 화면 (Incremental Shop Window)
        private void RenderShopWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(120, 40, 1040, 640), "INCREMENTAL SHOP", "UPGRADE BAY // NANO-FORGE", COL_AMBER);

            int curGold = _gameManager != null ? _gameManager.CurrentGold : 0;

            // 상단 보유 골드 바
            Rect goldBar = new Rect(rect.x + 32, rect.y + 68, rect.width - 64, 44);
            DrawGlassPanel(goldBar, new Color(0.13f, 0.10f, 0.04f, 0.92f), new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.7f), false);
            DrawShadowLabel(new Rect(goldBar.x + 20, goldBar.y, 260, goldBar.height), "보유 나노 골드 (AVAILABLE GOLD)", 13, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_SECONDARY);
            DrawShadowLabel(new Rect(goldBar.x + 260, goldBar.y, goldBar.width - 280, goldBar.height), $"★  {curGold:N0} G", 20, FontStyle.Bold, TextAnchor.MiddleRight, COL_AMBER);

            // 6개 스탯 업그레이드 카드 (2열 x 3행, 8px 그리드)
            UpgradeType[] types = (UpgradeType[])Enum.GetValues(typeof(UpgradeType));
            Color[] statColors = { COL_CRIMSON, COL_CYAN, COL_AMBER, new Color(0.45f, 0.72f, 1f), COL_EMERALD, COL_ORANGE };
            float startX = rect.x + 32;
            float startY = rect.y + 128;
            float cardW = 476;
            float cardH = 128;
            float gapX = 24;
            float gapY = 16;

            for (int i = 0; i < types.Length; i++)
            {
                UpgradeType t = types[i];
                int col = i % 2;
                int row = i / 2;
                float cx = startX + col * (cardW + gapX);
                float cy = startY + row * (cardH + gapY);

                DrawUpgradeCard(new Rect(cx, cy, cardW, cardH), t, curGold, statColors[i % statColors.Length]);
            }

            // 하단 뒤로가기 버튼
            if (DrawTacticalButton(new Rect(rect.x + (rect.width - 260) / 2, rect.y + 568, 260, 48), "BACK TO TITLE", "shop_back", COL_SLATE, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }

        private void DrawUpgradeCard(Rect cardRect, UpgradeType type, int currentGold, Color statColor)
        {
            int lv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetLevel(type) : 0;
            int maxLv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetMaxLevel(type) : 5;
            int cost = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetCost(type) : 0;
            string uName = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetUpgradeName(type) : type.ToString();
            string curStat = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetStatDisplayString(type) : "-";

            bool isMax = lv >= maxLv;
            bool canAfford = currentGold >= cost && !isMax;
            bool isFlashing = _upgradeFlashTimer > 0f && _lastUpgradedType == type;

            Color borderCol = isFlashing
                ? COL_EMERALD
                : (isMax ? new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.7f) : new Color(statColor.r, statColor.g, statColor.b, 0.45f));
            Color fillCol = isFlashing ? new Color(0.10f, 0.22f, 0.20f, 0.96f) : COL_PANEL_CARD;

            DrawGlassPanel(cardRect, fillCol, borderCol, false);

            // 좌측 컬러 포인트 바
            GUI.color = statColor;
            GUI.DrawTexture(new Rect(cardRect.x + 8, cardRect.y + 16, 4, cardRect.height - 32), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 스탯 이름 & 레벨 태그
            DrawShadowLabel(new Rect(cardRect.x + 24, cardRect.y + 14, 270, 24), uName, 15, FontStyle.Bold, TextAnchor.MiddleLeft, COL_TEXT_PRIMARY);
            string lvText = isMax ? $"MAX LEVEL ({lv})" : $"Lv. {lv} / {maxLv}";
            DrawShadowLabel(new Rect(cardRect.x + 24, cardRect.y + 40, 270, 20), lvText, 12, FontStyle.Bold, TextAnchor.MiddleLeft, isMax ? COL_AMBER : COL_TEXT_SECONDARY);

            // 세그먼트 레벨 게이지 바
            DrawSegmentedBar(new Rect(cardRect.x + 24, cardRect.y + 66, 260, 10), lv, maxLv, statColor, new Color(0.14f, 0.19f, 0.27f, 0.9f), gap: 4f);

            // 현재 수치
            DrawShadowLabel(new Rect(cardRect.x + 24, cardRect.y + 88, 270, 24), $"현재 성능: {curStat}", 13, FontStyle.Bold, TextAnchor.MiddleLeft, COL_EMERALD);

            // 우측 강화 버튼
            Rect btnRect = new Rect(cardRect.x + cardRect.width - 156, cardRect.y + 30, 136, 68);
            if (isMax)
            {
                DrawGlassPanel(btnRect, new Color(0.14f, 0.12f, 0.05f, 0.85f), new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.7f), false);
                DrawShadowLabel(btnRect, "MAX\n최대 강화", 13, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);
            }
            else
            {
                Color btnAccent = canAfford ? COL_AMBER : COL_SLATE;
                if (DrawTacticalButton(btnRect, $"{cost:N0} G", $"shop_upg_{type}", btnAccent, fontSize: 15, isPrimary: canAfford, isDisabled: false, subLabel: canAfford ? "[강화]" : "골드 부족"))
                {
                    if (canAfford && UpgradeManager.Instance != null)
                    {
                        if (UpgradeManager.Instance.TryUpgrade(type, _gameManager))
                        {
                            _lastUpgradedType = type;
                            _upgradeFlashTimer = 0.35f;
                            PlayUISFX(FallingDodger.Audio.SFXType.UIUpgradeSuccess);
                        }
                    }
                    else
                    {
                        PlayUISFX(FallingDodger.Audio.SFXType.UIUpgradeError);
                    }
                }
            }
        }
        #endregion

        #region 3. 비행기 격납고 (Ship Select / Hangar Window — 해금 & 전용 패시브 3단계 강화)
        private void RenderShipSelectWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(110, 44, 1060, 632), "HANGAR BAY", "STARFIGHTER SELECT & PASSIVE UPGRADE", COL_CYAN);

            int curGold = _gameManager != null ? _gameManager.CurrentGold : 0;
            bool isDev = _gameManager != null && _gameManager.IsDeveloperMode;

            // 상단 모드 상태 & 보유 골드 바
            string modeNotice = isDev
                ? "DEV MODE — 전 기체 해금 상태 (전용 패시브는 골드로 3단계까지 영구 강화 가능)"
                : "PLAY MODE — 1~3단계 클리어 시 기체 순차 해금 (전용 패시브 3단계 영구 강화)";
            DrawShadowLabel(new Rect(rect.x + 32, rect.y + 62, 740, 26), modeNotice, 12, FontStyle.Normal, TextAnchor.MiddleLeft, isDev ? COL_CYAN : COL_AMBER);

            Rect goldPill = new Rect(rect.x + rect.width - 248, rect.y + 58, 216, 32);
            DrawGlassPanel(goldPill, new Color(0.14f, 0.11f, 0.04f, 0.94f), new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.78f), false);
            DrawShadowLabel(goldPill, $"★  {curGold:N0}  GOLD", 14, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);

            string currentSelected = UpgradeManager.Instance != null ? UpgradeManager.Instance.CurrentShipColor : "blue";
            Color[] shipAccents = { COL_CYAN, COL_EMERALD, COL_ORANGE, COL_CRIMSON };

            float startX = rect.x + 36;
            float cardW = 232;
            float gap = 20;
            float cardH = 444;
            float startY = rect.y + 100;

            for (int i = 0; i < UpgradeManager.SHIP_COLORS.Length; i++)
            {
                string colorKey = UpgradeManager.SHIP_COLORS[i];
                string name = UpgradeManager.SHIP_NAMES[i];
                Texture2D tex = GetShipTexture(colorKey);
                bool isUnlocked = UpgradeManager.Instance == null || UpgradeManager.Instance.IsShipUnlocked(colorKey, _gameManager);
                bool isSelected = isUnlocked && colorKey.Equals(currentSelected, StringComparison.OrdinalIgnoreCase);

                Rect cardRect = new Rect(startX + i * (cardW + gap), startY, cardW, cardH);
                DrawShipCard(cardRect, colorKey, name, tex, isUnlocked, isSelected, curGold, shipAccents[i % shipAccents.Length]);
            }

            if (DrawTacticalButton(new Rect(rect.x + (rect.width - 260) / 2, rect.y + 564, 260, 48), "BACK TO TITLE", "hangar_back", COL_SLATE, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }

        private void DrawShipCard(Rect cardRect, string colorKey, string name, Texture2D tex, bool isUnlocked, bool isSelected, int curGold, Color accent)
        {
            Color fillCol = !isUnlocked
                ? new Color(0.05f, 0.06f, 0.10f, 0.90f)
                : (isSelected ? new Color(0.08f, 0.17f, 0.28f, 0.96f) : COL_PANEL_CARD);
            Color borderCol = !isUnlocked
                ? new Color(0.24f, 0.28f, 0.36f, 0.55f)
                : (isSelected ? accent : new Color(0.26f, 0.36f, 0.50f, 0.55f));
            DrawGlassPanel(cardRect, fillCol, borderCol, isSelected);

            // 상단 기체 이름
            DrawShadowLabel(new Rect(cardRect.x + 10, cardRect.y + 12, cardRect.width - 20, 24), name, 14, FontStyle.Bold, TextAnchor.MiddleCenter, isUnlocked ? (isSelected ? accent : COL_TEXT_PRIMARY) : COL_TEXT_MUTED);

            // 기체 홀로그램 디스플레이 박스
            Rect bayRect = new Rect(cardRect.x + 18, cardRect.y + 42, cardRect.width - 36, 102);
            DrawGlassPanel(bayRect, new Color(0.04f, 0.07f, 0.13f, 0.92f), new Color(accent.r, accent.g, accent.b, isUnlocked ? (isSelected ? 0.65f : 0.25f) : 0.15f), false);

            if (tex != null)
            {
                float bob = (isUnlocked && isSelected) ? Mathf.Sin(Time.unscaledTime * 3.0f) * 4f : 0f;
                Rect imgRect = new Rect(bayRect.x + (bayRect.width - 78) / 2, bayRect.y + 12 + bob, 78, 78);
                GUI.color = isUnlocked ? Color.white : new Color(0.32f, 0.36f, 0.44f, 0.72f);
                GUI.DrawTexture(imgRect, tex, ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }

            int reqStage = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetShipUnlockStageRequirement(colorKey) : 0;
            if (!isUnlocked)
            {
                Rect lockBadge = new Rect(bayRect.x + 16, bayRect.y + 34, bayRect.width - 32, 32);
                DrawGlassPanel(lockBadge, new Color(0.14f, 0.05f, 0.08f, 0.94f), COL_CRIMSON, false);
                DrawShadowLabel(lockBadge, $"LOCKED · STAGE {reqStage}", 11, FontStyle.Bold, TextAnchor.MiddleCenter, COL_CRIMSON);
            }

            // 역할군 & 현재 누적 패시브 요약
            string roleTitle = "표준 밸런스 / 골드 파밍형";
            Color passiveColor = COL_AMBER;
            switch (colorKey.ToLowerInvariant())
            {
                case "green":
                    roleTitle = "중장갑 방어형 요새기";
                    passiveColor = COL_EMERALD;
                    break;
                case "orange":
                    roleTitle = "고속 기동 인터셉터";
                    passiveColor = COL_CYAN;
                    break;
                case "red":
                    roleTitle = "위상 변위 특수기";
                    passiveColor = COL_CRIMSON;
                    break;
            }

            DrawShadowLabel(new Rect(cardRect.x + 10, cardRect.y + 150, cardRect.width - 20, 20), roleTitle, 11, FontStyle.Bold, TextAnchor.MiddleCenter, isUnlocked ? COL_TEXT_SECONDARY : COL_TEXT_MUTED);

            string effectSummary = UpgradeManager.Instance != null
                ? UpgradeManager.Instance.GetShipPassiveEffectSummary(colorKey)
                : "표준 사양";
            Rect passivePill = new Rect(cardRect.x + 14, cardRect.y + 174, cardRect.width - 28, 34);
            DrawGlassPanel(passivePill, new Color(0.06f, 0.09f, 0.15f, 0.92f), new Color(passiveColor.r, passiveColor.g, passiveColor.b, isUnlocked ? 0.55f : 0.22f), false);
            DrawShadowLabel(passivePill, effectSummary, 11, FontStyle.Bold, TextAnchor.MiddleCenter, isUnlocked ? passiveColor : COL_TEXT_MUTED);

            // 전용 패시브 3단계 강화 카드
            int pLv = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetShipPassiveLevel(colorKey) : 0;
            int pMax = UpgradeManager.MAX_SHIP_PASSIVE_LEVEL;
            int pCost = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetShipPassiveUpgradeCost(colorKey) : 0;
            string pTitle = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetShipPassiveTitle(colorKey) : "전용 패시브";
            string pNext = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetShipPassiveNextEffectText(colorKey) : "";

            Rect upgBox = new Rect(cardRect.x + 14, cardRect.y + 216, cardRect.width - 28, 146);
            DrawGlassPanel(upgBox, new Color(0.05f, 0.08f, 0.14f, 0.92f), new Color(accent.r, accent.g, accent.b, isUnlocked ? 0.35f : 0.18f), false);

            DrawShadowLabel(new Rect(upgBox.x + 10, upgBox.y + 8, upgBox.width - 68, 20), $"[{pTitle}]", 11, FontStyle.Bold, TextAnchor.MiddleLeft, isUnlocked ? accent : COL_TEXT_MUTED);
            DrawShadowLabel(new Rect(upgBox.x + upgBox.width - 64, upgBox.y + 8, 54, 20), $"Lv.{pLv}/{pMax}", 11, FontStyle.Bold, TextAnchor.MiddleRight, isUnlocked ? COL_TEXT_PRIMARY : COL_TEXT_MUTED);

            DrawSegmentedBar(new Rect(upgBox.x + 10, upgBox.y + 34, upgBox.width - 20, 9), pLv, pMax, isUnlocked ? accent : COL_SLATE, new Color(0.14f, 0.18f, 0.26f, 0.9f), gap: 4f);

            string subLine = !isUnlocked ? $"STAGE {reqStage} 클리어 시 해금" : pNext;
            DrawShadowLabel(new Rect(upgBox.x + 8, upgBox.y + 50, upgBox.width - 16, 32), subLine, 10, FontStyle.Normal, TextAnchor.MiddleCenter, isUnlocked ? COL_TEXT_SECONDARY : COL_CRIMSON, wordWrap: true);

            Rect upgBtnRect = new Rect(upgBox.x + 10, upgBox.y + 92, upgBox.width - 20, 42);
            if (!isUnlocked)
            {
                DrawGlassPanel(upgBtnRect, new Color(0.10f, 0.11f, 0.15f, 0.85f), new Color(0.3f, 0.34f, 0.42f, 0.5f), false);
                DrawShadowLabel(upgBtnRect, "해금 후 강화 가능", 11, FontStyle.Bold, TextAnchor.MiddleCenter, COL_TEXT_MUTED);
            }
            else if (pLv >= pMax)
            {
                DrawGlassPanel(upgBtnRect, new Color(0.08f, 0.20f, 0.14f, 0.9f), COL_EMERALD, false);
                DrawShadowLabel(upgBtnRect, "PASSIVE MAX", 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_EMERALD);
            }
            else
            {
                bool canAfford = curGold >= pCost;
                Color btnAccent = canAfford ? COL_AMBER : COL_SLATE;
                string btnLabel = $"패시브 강화  {pCost:N0}G";
                if (DrawTacticalButton(upgBtnRect, btnLabel, $"ship_passive_{colorKey}", btnAccent, fontSize: 12, isPrimary: canAfford))
                {
                    if (UpgradeManager.Instance != null && UpgradeManager.Instance.TryUpgradeShipPassive(colorKey, _gameManager))
                    {
                        PlayUISFX(FallingDodger.Audio.SFXType.UIUpgradeSuccess);
                    }
                    else
                    {
                        PlayUISFX(FallingDodger.Audio.SFXType.UIUpgradeError);
                    }
                }
            }

            // 하단 장착 / 잠금 버튼
            Rect btnRect = new Rect(cardRect.x + 16, cardRect.y + 374, cardRect.width - 32, 52);
            if (!isUnlocked)
            {
                DrawGlassPanel(btnRect, new Color(0.14f, 0.06f, 0.09f, 0.88f), new Color(COL_CRIMSON.r, COL_CRIMSON.g, COL_CRIMSON.b, 0.65f), false);
                DrawShadowLabel(btnRect, $"STAGE {reqStage} 클리어 해금", 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_CRIMSON);
            }
            else if (isSelected)
            {
                DrawGlassPanel(btnRect, new Color(0.08f, 0.22f, 0.16f, 0.92f), COL_EMERALD, false);
                DrawShadowLabel(btnRect, "장착 중 (ACTIVE)", 13, FontStyle.Bold, TextAnchor.MiddleCenter, COL_EMERALD);
            }
            else
            {
                if (DrawTacticalButton(btnRect, "선택하기", $"ship_{colorKey}", accent, fontSize: 14, isPrimary: false))
                {
                    if (UpgradeManager.Instance != null)
                    {
                        UpgradeManager.Instance.CurrentShipColor = colorKey;
                    }
                    PlayUISFX(FallingDodger.Audio.SFXType.UIUpgradeSuccess);
                }
            }
        }
        #endregion

        #region 4. 옵션 화면 (Options Window — Custom Tactical Sliders, Mode Toggle & Dark Credits)
        private void RenderOptionsWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(300, 24, 680, 672), "SYSTEM OPTIONS", "AUDIO, GAME MODE & TELEMETRY", COL_EMERALD);

            float padX = rect.x + 36;
            float contentW = rect.width - 72;
            float curY = rect.y + 62;

            // 1) 오디오 3채널 커스텀 슬라이더 카드
            Rect audioCard = new Rect(padX, curY, contentW, 180);
            DrawGlassPanel(audioCard, COL_PANEL_CARD, new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.45f), false);

            float sX = audioCard.x + 22;
            float sW = audioCard.width - 44;

            float newMaster = DrawTacticalSlider(new Rect(sX, audioCard.y + 12, sW, 46), "전체 음량 (MASTER VOLUME)", _masterVolume, COL_CYAN);
            if (Mathf.Abs(newMaster - _masterVolume) > 0.005f)
            {
                _masterVolume = newMaster;
                if (FallingDodger.Audio.AudioManager.Instance != null)
                    FallingDodger.Audio.AudioManager.Instance.SetMasterVolume(_masterVolume);
            }

            float newBgm = DrawTacticalSlider(new Rect(sX, audioCard.y + 66, sW, 46), "배경음악 (BGM VOLUME)", _bgmVolume, COL_EMERALD);
            if (Mathf.Abs(newBgm - _bgmVolume) > 0.005f)
            {
                _bgmVolume = newBgm;
                if (FallingDodger.Audio.AudioManager.Instance != null)
                    FallingDodger.Audio.AudioManager.Instance.SetBGMVolume(_bgmVolume);
            }

            float newSfx = DrawTacticalSlider(new Rect(sX, audioCard.y + 120, sW, 46), "효과음 (SFX VOLUME)", _sfxVolume, COL_AMBER);
            if (Mathf.Abs(newSfx - _sfxVolume) > 0.005f)
            {
                _sfxVolume = newSfx;
                if (FallingDodger.Audio.AudioManager.Instance != null)
                {
                    FallingDodger.Audio.AudioManager.Instance.SetSFXVolume(_sfxVolume);
                    if (Time.unscaledTime - _lastSfxTestTime > 0.15f)
                    {
                        _lastSfxTestTime = Time.unscaledTime;
                        PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                    }
                }
            }

            curY += 192;

            // 2) 게임 모드 전환 카드 (개발자 모드 vs 플레이 모드)
            bool isDev = _gameManager != null && _gameManager.IsDeveloperMode;
            Rect modeCard = new Rect(padX, curY, contentW, 112);
            DrawGlassPanel(modeCard, COL_PANEL_CARD, isDev ? new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.55f) : new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.55f), false);

            DrawShadowLabel(new Rect(modeCard.x + 20, modeCard.y + 10, modeCard.width - 40, 20),
                isDev ? "GAME MODE  —  현재: 개발자 모드 (DEV MODE)" : "GAME MODE  —  현재: 플레이 모드 (PLAY MODE)",
                12, FontStyle.Bold, TextAnchor.MiddleLeft, isDev ? COL_CYAN : COL_AMBER);

            float modeBtnW = (modeCard.width - 52f) / 2f;
            Rect devBtnRect = new Rect(modeCard.x + 20, modeCard.y + 36, modeBtnW, 38);
            Rect playBtnRect = new Rect(modeCard.x + 32 + modeBtnW, modeCard.y + 36, modeBtnW, 38);

            string devBtnLabel = isDev ? "개발자 모드 (적용 중 · +50,000G)" : "개발자 모드로 전환";
            if (DrawTacticalButton(devBtnRect, devBtnLabel, "opt_mode_dev", COL_CYAN, fontSize: 12, isPrimary: isDev))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.GoldPickup);
                _gameManager.SetDeveloperMode(true);
            }

            if (!isDev)
            {
                DrawGlassPanel(playBtnRect, new Color(0.24f, 0.16f, 0.05f, 0.94f), COL_AMBER, false);
                DrawShadowLabel(playBtnRect, "플레이 모드 (적용 중)", 13, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);
            }
            else if (DrawTacticalButton(playBtnRect, "플레이 모드로 전환", "opt_mode_play", COL_AMBER, fontSize: 13, isPrimary: false))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIUpgradeSuccess);
                _gameManager.SetDeveloperMode(false);
            }

            string modeDesc = isDev
                ? "• 전 스테이지·기체 즉시 해금  |  [Space / 1] 보스전 즉시 스킵 활성화"
                : "• 스테이지·기체 순차 클리어 해금  |  [Space / 1] 보스 스킵 비활성화";
            DrawShadowLabel(new Rect(modeCard.x + 20, modeCard.y + 82, modeCard.width - 40, 22), modeDesc, 11, FontStyle.Normal, TextAnchor.MiddleLeft, COL_TEXT_SECONDARY);

            curY += 124;

            // 3) 화면 및 조작 안내 카드
            Rect infoCard = new Rect(padX, curY, contentW, 82);
            DrawGlassPanel(infoCard, COL_PANEL_CARD, COL_BORDER_SUBTLE, false);
            DrawShadowLabel(new Rect(infoCard.x + 20, infoCard.y + 8, infoCard.width - 40, 20), "DISPLAY & CONTROLS", 12, FontStyle.Bold, TextAnchor.MiddleLeft, COL_CYAN);
            DrawShadowLabel(new Rect(infoCard.x + 20, infoCard.y + 30, infoCard.width - 40, 46),
                "• 해상도: 1280 × 720 (16:9 가상 매트릭스 비율 고정)\n• 이동: A / D 또는 ← / → 방향키  |  일시정지 / 뒤로가기: ESC",
                11, FontStyle.Normal, TextAnchor.UpperLeft, COL_TEXT_SECONDARY, wordWrap: true);

            curY += 92;

            // 4) 저작권 및 크레딧 카드 (CC-BY 4.0 & CC0 준수)
            Rect creditCard = new Rect(padX, curY, contentW, 92);
            DrawGlassPanel(creditCard, new Color(0.06f, 0.09f, 0.16f, 0.92f), new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.35f), false);
            DrawShadowLabel(new Rect(creditCard.x + 20, creditCard.y + 8, creditCard.width - 40, 20), "CREDITS & LICENSES", 12, FontStyle.Bold, TextAnchor.MiddleLeft, COL_AMBER);
            DrawShadowLabel(new Rect(creditCard.x + 20, creditCard.y + 28, creditCard.width - 40, 58),
                "• BGM: \"Mesmerizing Galaxy Loop\" Kevin MacLeod (incompetech.com)\n  Licensed under Creative Commons: By Attribution 4.0 License\n• SFX & Sprites: Kenney (kenney.nl) — CC0 1.0 Universal",
                11, FontStyle.Normal, TextAnchor.UpperLeft, COL_TEXT_SECONDARY, wordWrap: true);

            curY += 104;

            // 하단 액션 버튼 (데이터 초기화 / 뒤로가기)
            float halfW = (contentW - 16f) / 2f;
            if (DrawTacticalButton(new Rect(padX, curY, halfW, 46), "저장 데이터 초기화", "opt_reset", COL_CRIMSON, fontSize: 14))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                _gameManager.ResetAllGameData();
            }

            if (DrawTacticalButton(new Rect(padX + halfW + 16f, curY, halfW, 46), "BACK TO TITLE", "opt_back", COL_SLATE, fontSize: 15))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }
        #endregion
    }
}
