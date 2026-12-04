using System;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Core;
using FallingDodger.Player;

namespace FallingDodger.UI
{
    public partial class InGameHUD : MonoBehaviour
    {
        #region 5. 스테이지 선택 창 (Stage Select Window — Rich Sector Cards + 모드별 해금 잠금)
        private void RenderStageSelectWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(310, 68, 660, 584), "SELECT SECTOR", "CHOOSE DEPLOYMENT ZONE", COL_CYAN);

            bool isDev = _gameManager != null && _gameManager.IsDeveloperMode;
            string subHeader = isDev
                ? "[DEV MODE] 전체 스테이지 개방 — 별점 최고 기록 갱신 시 보너스 골드 지급"
                : "[PLAY MODE] 이전 스테이지 클리어 시 다음 단계 및 신규 기체 해금";
            DrawShadowLabel(new Rect(rect.x + 32, rect.y + 64, rect.width - 64, 24), subHeader, 12, FontStyle.Normal, TextAnchor.MiddleCenter, isDev ? COL_CYAN : COL_AMBER);

            string[] stageTitles = {
                "STAGE 1  —  소행성 외곽 지대",
                "STAGE 2  —  전함 잔해 묘지",
                "STAGE 3  —  심홍 역류 성운",
                "STAGE 4  —  카오스 차원 핵"
            };
            string[] stageSubs = {
                "수직 낙하 & 선봉 정찰 드론 편대",
                "사선 팽창탄 & 순항형 거대 전함 잔해",
                "바닥 역류 경고 & 소형 중력 블랙홀",
                "전자기 레이저 격벽 & 전방위 카오스 폭격"
            };
            string[] diffBadges = { "초급", "중급", "상급", "극악" };
            Color[] stageColors = { COL_CYAN, COL_AMBER, COL_CRIMSON, COL_PURPLE };

            float cardX = rect.x + 32;
            float cardW = rect.width - 64;
            float startY = rect.y + 100;
            float cardH = 92;
            float gapY = 12;

            for (int s = 1; s <= 4; s++)
            {
                Rect cRect = new Rect(cardX, startY + (s - 1) * (cardH + gapY), cardW, cardH);
                int stars = _gameManager.GetBestStars(s);
                bool isUnlocked = _gameManager.IsStageUnlocked(s);
                bool isCurrent = (s == _gameManager.CurrentStage);
                Color accent = isUnlocked ? stageColors[s - 1] : COL_SLATE;

                bool clicked = false;
                if (isUnlocked)
                {
                    clicked = DrawTacticalButton(cRect, "", $"stage_btn_{s}", accent, isPrimary: false);
                }
                else
                {
                    DrawGlassPanel(cRect, new Color(0.05f, 0.06f, 0.10f, 0.90f), new Color(0.28f, 0.32f, 0.40f, 0.55f), false);
                }

                // 카드 내부 전술 정보 오버레이
                Rect badgeRect = new Rect(cRect.x + 18, cRect.y + 20, 58, 24);
                DrawGlassPanel(badgeRect, new Color(accent.r * 0.25f, accent.g * 0.25f, accent.b * 0.25f, 0.95f), accent, false);
                DrawShadowLabel(badgeRect, isUnlocked ? diffBadges[s - 1] : "LOCK", 11, FontStyle.Bold, TextAnchor.MiddleCenter, isUnlocked ? accent : COL_CRIMSON);

                DrawShadowLabel(new Rect(cRect.x + 88, cRect.y + 14, 340, 28), stageTitles[s - 1], 15, FontStyle.Bold, TextAnchor.MiddleLeft, isUnlocked ? (isCurrent ? accent : COL_TEXT_PRIMARY) : COL_TEXT_MUTED);
                string subText = isUnlocked ? stageSubs[s - 1] : $"STAGE {s - 1} 클리어 시 해금됩니다";
                DrawShadowLabel(new Rect(cRect.x + 88, cRect.y + 44, 340, 24), subText, 12, FontStyle.Normal, TextAnchor.MiddleLeft, isUnlocked ? COL_TEXT_SECONDARY : COL_CRIMSON);

                // 우측 별점 3개 아이콘 (잠김 시 LOCKED 배지)
                if (!isUnlocked)
                {
                    Rect lockPill = new Rect(cRect.x + cRect.width - 134, cRect.y + 28, 114, 34);
                    DrawGlassPanel(lockPill, new Color(0.14f, 0.05f, 0.08f, 0.92f), COL_CRIMSON, false);
                    DrawShadowLabel(lockPill, "LOCKED", 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_CRIMSON);
                }
                else
                {
                    float starStartX = cRect.x + cRect.width - 132;
                    for (int st = 1; st <= 3; st++)
                    {
                        Rect stRect = new Rect(starStartX + (st - 1) * 36, cRect.y + 28, 30, 30);
                        Texture2D stTex = st <= stars ? _starFilledTex : _starEmptyTex;
                        if (stTex != null)
                        {
                            GUI.color = st <= stars ? COL_AMBER : new Color(0.35f, 0.42f, 0.52f, 0.7f);
                            GUI.DrawTexture(stRect, stTex, ScaleMode.ScaleToFit);
                            GUI.color = Color.white;
                        }
                        else
                        {
                            DrawShadowLabel(stRect, st <= stars ? "★" : "☆", 18, FontStyle.Bold, TextAnchor.MiddleCenter, st <= stars ? COL_AMBER : COL_TEXT_MUTED);
                        }
                    }
                }

                if (clicked && isUnlocked)
                {
                    PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                    _gameManager.OpenBriefing(s);
                }
            }

            if (DrawTacticalButton(new Rect(rect.x + (rect.width - 240) / 2, rect.y + 520, 240, 44), "TITLE MENU", "stage_back", COL_SLATE, fontSize: 15))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }
        #endregion

        #region 7. 일시정지, 게임오버, 스테이지 클리어 팝업
        private void RenderPauseWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(420, 196, 440, 328), "MISSION PAUSED", "SYSTEM STANDBY", COL_EMERALD);

            float bx = rect.x + 40;
            float bw = rect.width - 80;

            if (DrawTacticalButton(new Rect(bx, rect.y + 80, bw, 56), "RESUME (계속하기)", "pause_resume", COL_EMERALD, fontSize: 18, isPrimary: true))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                _gameManager.ResumeGame();
            }

            if (DrawTacticalButton(new Rect(bx, rect.y + 152, bw, 52), "OPTIONS (환경 설정)", "pause_options", COL_CYAN, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenOptions();
            }

            if (DrawTacticalButton(new Rect(bx, rect.y + 220, bw, 52), "TITLE (타이틀로)", "pause_title", COL_SLATE, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }

        private void RenderGameOverWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(380, 148, 520, 424), "MISSION FAILED", "SIGNAL LOST", COL_CRIMSON);

            float padX = rect.x + 36;
            float cw = rect.width - 72;

            // 오퍼레이터 긴급 무전 카드
            Rect quoteCard = new Rect(padX, rect.y + 76, cw, 108);
            DrawGlassPanel(quoteCard, new Color(0.14f, 0.05f, 0.07f, 0.92f), new Color(COL_CRIMSON.r, COL_CRIMSON.g, COL_CRIMSON.b, 0.6f), false);
            DrawShadowLabel(new Rect(quoteCard.x + 16, quoteCard.y + 10, quoteCard.width - 32, 22), "[HQ 통신 // 엘레나]", 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_CRIMSON);
            DrawShadowLabel(new Rect(quoteCard.x + 16, quoteCard.y + 34, quoteCard.width - 32, 38), "\"신호 두절... 탈출 포드 사출! 아스트로-1, 대답하세요...!\"", 12, FontStyle.Normal, TextAnchor.MiddleCenter, COL_TEXT_PRIMARY, wordWrap: true);
            DrawShadowLabel(new Rect(quoteCard.x + 16, quoteCard.y + 74, quoteCard.width - 32, 24), $"생존 시간: {_gameManager.SurvivalTime:F1}초   |   상점에서 스탯을 강화해 재도전하세요!", 11, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);

            // 액션 버튼 3종
            if (DrawTacticalButton(new Rect(padX, rect.y + 204, cw, 56), "RETRY (즉시 재시도)", "go_retry", COL_CRIMSON, fontSize: 18, isPrimary: true))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                _gameManager.RestartCurrentStage();
            }

            if (DrawTacticalButton(new Rect(padX, rect.y + 276, cw, 50), "SHOP (상점 강화)", "go_shop", COL_AMBER, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenShop();
            }

            if (DrawTacticalButton(new Rect(padX, rect.y + 340, cw, 48), "TITLE (타이틀로)", "go_title", COL_SLATE, fontSize: 15))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.GoToTitle();
            }
        }

        private void RenderStageClearWindow()
        {
            Rect rect = DrawTacticalModal(new Rect(360, 108, 560, 504), $"SECTOR {_gameManager.CurrentStage} CLEARED!", "MISSION ACCOMPLISHED", COL_CYAN);

            float padX = rect.x + 40;
            float cw = rect.width - 80;

            // 대형 별점 3개 쇼케이스
            int stars = _gameManager.LastEarnedStars;
            float starSize = 54f;
            float starGap = 20f;
            float totalStarW = starSize * 3f + starGap * 2f;
            float starX = rect.x + (rect.width - totalStarW) * 0.5f;
            float starY = rect.y + 72f;

            for (int i = 1; i <= 3; i++)
            {
                bool earned = i <= stars;
                float pop = earned ? (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f + i)) : 1f;
                float s = starSize * pop;
                Rect sr = new Rect(starX + (i - 1) * (starSize + starGap) - (s - starSize) * 0.5f, starY - (s - starSize) * 0.5f, s, s);
                Texture2D tex = earned ? _starFilledTex : _starEmptyTex;
                if (tex != null)
                {
                    GUI.color = earned ? COL_AMBER : new Color(0.32f, 0.40f, 0.50f, 0.65f);
                    GUI.DrawTexture(sr, tex, ScaleMode.ScaleToFit);
                    GUI.color = Color.white;
                }
                else
                {
                    DrawShadowLabel(sr, earned ? "★" : "☆", 36, FontStyle.Bold, TextAnchor.MiddleCenter, earned ? COL_AMBER : COL_TEXT_MUTED);
                }
            }

            // 승리 무전 & 보상 골드 카드
            Rect rewardCard = new Rect(padX, rect.y + 144, cw, 112);
            DrawGlassPanel(rewardCard, COL_PANEL_CARD, new Color(COL_EMERALD.r, COL_EMERALD.g, COL_EMERALD.b, 0.55f), false);
            DrawShadowLabel(new Rect(rewardCard.x + 16, rewardCard.y + 12, rewardCard.width - 32, 24), "[HQ 통신 // 엘레나]", 12, FontStyle.Bold, TextAnchor.MiddleCenter, COL_EMERALD);
            DrawShadowLabel(new Rect(rewardCard.x + 16, rewardCard.y + 38, rewardCard.width - 32, 28), "\"보스 격침 확인! 대단한 비행이었습니다, 아스트로-1!\"", 13, FontStyle.Normal, TextAnchor.MiddleCenter, COL_TEXT_PRIMARY);

            string rewardText = _gameManager.IsNewStarRecord
                ? $"★  신규 별점 달성 보너스: +{_gameManager.LastAwardedGold:N0} G!"
                : "이미 최고 별점을 달성한 구역입니다.";
            DrawShadowLabel(new Rect(rewardCard.x + 16, rewardCard.y + 72, rewardCard.width - 32, 28), rewardText, 14, FontStyle.Bold, TextAnchor.MiddleCenter, _gameManager.IsNewStarRecord ? COL_AMBER : COL_TEXT_SECONDARY);

            // 하단 액션 버튼
            float btnY = rect.y + 276;
            if (_gameManager.CurrentStage < 4)
            {
                if (DrawTacticalButton(new Rect(padX, btnY, cw, 58), "NEXT SECTOR (다음 단계)", "clr_next", COL_CYAN, fontSize: 18, isPrimary: true))
                {
                    PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                    _gameManager.NextStage();
                }
                btnY += 72;
            }

            if (DrawTacticalButton(new Rect(padX, btnY, cw, 52), "SHOP (상점 강화)", "clr_shop", COL_AMBER, fontSize: 16))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalOpen);
                _gameManager.OpenShop();
            }
            btnY += 64;

            if (DrawTacticalButton(new Rect(padX, btnY, cw, 48), "SECTOR SELECT (목록)", "clr_select", COL_SLATE, fontSize: 15))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.OpenStageSelect();
            }
        }
        #endregion

        #region 8. 작전 브리핑 모달 (Mission Briefing Window — Tactical War Room)
        private void RenderBriefingWindow()
        {
            int stage = _gameManager != null ? _gameManager.CurrentStage : 1;
            Rect rect = DrawTacticalModal(new Rect(120, 48, 1040, 624), $"MISSION BRIEFING — STAGE {stage}", GetOperationName(stage), COL_ORANGE);

            // 상단 작전명 + 구역 배너 바
            Rect opBar = new Rect(rect.x + 32, rect.y + 68, rect.width - 64, 42);
            DrawGlassPanel(opBar, new Color(0.11f, 0.08f, 0.05f, 0.92f), new Color(COL_ORANGE.r, COL_ORANGE.g, COL_ORANGE.b, 0.65f), false);
            DrawShadowLabel(new Rect(opBar.x + 20, opBar.y, opBar.width - 40, opBar.height), $"{GetOperationName(stage)}   |   {GetOperationSector(stage)}", 16, FontStyle.Bold, TextAnchor.MiddleLeft, COL_AMBER);

            // 좌측 카드: 전술 오퍼레이터 브리핑
            Rect leftCard = new Rect(rect.x + 32, rect.y + 126, 540, 384);
            DrawGlassPanel(leftCard, COL_PANEL_CARD, new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.45f), false);
            DrawShadowLabel(new Rect(leftCard.x + 24, leftCard.y + 18, leftCard.width - 48, 28), "■  전술 오퍼레이터 브리핑 (HQ 통신 // 엘레나)", 15, FontStyle.Bold, TextAnchor.MiddleLeft, COL_CYAN);
            GUI.color = new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.35f);
            GUI.DrawTexture(new Rect(leftCard.x + 24, leftCard.y + 52, leftCard.width - 48, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;
            DrawShadowLabel(new Rect(leftCard.x + 24, leftCard.y + 68, leftCard.width - 48, leftCard.height - 84), GetOperationBriefingText(stage), 16, FontStyle.Normal, TextAnchor.UpperLeft, COL_TEXT_PRIMARY, wordWrap: true);

            // 우측 카드: 구역 위험 기믹 & 조우 보스 정보
            Rect rightCard = new Rect(rect.x + 592, rect.y + 126, 416, 384);
            DrawGlassPanel(rightCard, COL_PANEL_CARD, new Color(COL_CRIMSON.r, COL_CRIMSON.g, COL_CRIMSON.b, 0.5f), false);
            DrawShadowLabel(new Rect(rightCard.x + 24, rightCard.y + 18, rightCard.width - 48, 28), "■  구역 전술 정보 (TACTICAL INTEL)", 15, FontStyle.Bold, TextAnchor.MiddleLeft, COL_AMBER);
            GUI.color = new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, 0.35f);
            GUI.DrawTexture(new Rect(rightCard.x + 24, rightCard.y + 52, rightCard.width - 48, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 기믹 정보 서브박스
            Rect hazardBox = new Rect(rightCard.x + 20, rightCard.y + 68, rightCard.width - 40, 136);
            DrawGlassPanel(hazardBox, new Color(0.06f, 0.09f, 0.16f, 0.92f), new Color(COL_ORANGE.r, COL_ORANGE.g, COL_ORANGE.b, 0.45f), false);
            DrawShadowLabel(new Rect(hazardBox.x + 16, hazardBox.y + 12, hazardBox.width - 32, 24), $"[레벨 기믹] {GetHazardName(stage)}", 13, FontStyle.Bold, TextAnchor.MiddleLeft, COL_ORANGE);
            DrawShadowLabel(new Rect(hazardBox.x + 16, hazardBox.y + 42, hazardBox.width - 32, 84), GetHazardDesc(stage), 13, FontStyle.Normal, TextAnchor.UpperLeft, COL_TEXT_SECONDARY, wordWrap: true);

            // 보스 정보 서브박스
            Rect bossBox = new Rect(rightCard.x + 20, rightCard.y + 220, rightCard.width - 40, 144);
            DrawGlassPanel(bossBox, new Color(0.11f, 0.05f, 0.08f, 0.92f), new Color(COL_CRIMSON.r, COL_CRIMSON.g, COL_CRIMSON.b, 0.55f), false);
            DrawShadowLabel(new Rect(bossBox.x + 16, bossBox.y + 12, bossBox.width - 32, 24), $"[조우 보스] {GetBossName(stage)}", 13, FontStyle.Bold, TextAnchor.MiddleLeft, COL_CRIMSON);
            DrawShadowLabel(new Rect(bossBox.x + 16, bossBox.y + 42, bossBox.width - 32, 92), GetBossDesc(stage), 13, FontStyle.Normal, TextAnchor.UpperLeft, COL_TEXT_SECONDARY, wordWrap: true);

            // 하단 출격 / 취소 버튼
            if (DrawTacticalButton(new Rect(rect.x + 32, rect.y + 532, 704, 64), "작전 개시 — 출격 (SORTIE)", "brief_sortie", COL_EMERALD, fontSize: 22, isPrimary: true))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIClick);
                _gameManager.StartStage(stage);
            }

            if (DrawTacticalButton(new Rect(rect.x + 756, rect.y + 532, 252, 64), "작전 취소 (BACK)", "brief_back", COL_SLATE, fontSize: 17))
            {
                PlayUISFX(FallingDodger.Audio.SFXType.UIModalClose);
                _gameManager.OpenStageSelect();
            }
        }

        private string GetOperationName(int stage)
        {
            switch (stage)
            {
                case 1: return "OPERATION: STONEBREAK";
                case 2: return "OPERATION: IRON GRAVE";
                case 3: return "OPERATION: CRIMSON SURGE";
                case 4: return "OPERATION: OMEGA END";
                default: return "OPERATION: UNKNOWN";
            }
        }

        private string GetOperationSector(int stage)
        {
            switch (stage)
            {
                case 1: return "SECTOR 1: DEEP ASTEROID BELT";
                case 2: return "SECTOR 2: STARSHIP GRAVEYARD";
                case 3: return "SECTOR 3: CRIMSON INVERSION NEBULA";
                case 4: return "SECTOR 4: THE CHAOS CORE";
                default: return "UNKNOWN SECTOR";
            }
        }

        private string GetOperationBriefingText(int stage)
        {
            switch (stage)
            {
                case 1:
                    return "아스트로-1, 첫 번째 탈출 구역은 암석형 소행성대입니다.\n\n" +
                           "적의 선봉 정찰 드론 편대가 15초 시점에 V자 편대로 진입해 일제 레이저 사격을 가해옵니다.\n\n" +
                           "25초 후 소행성 파쇄 모함 '에이펙스 스카우트'가 진입하니, 정면 드릴 빔포 사선을 피하며 30초 생존을 달성하세요!";
                case 2:
                    return "침몰한 거대 전함 잔해들의 묘지에 진입했습니다.\n\n" +
                           "거대 전함 잔해(Space Debris)가 좌우로 순항하며 고속 파편을 난사하고, 적들이 사선 팽창탄을 발사합니다.\n\n" +
                           "잔해의 좌우 기동과 파편을 피해 기동하며, 후반부 성단 순양함 '노바 디스트로이어'의 레이저 폭풍에 대비하십시오!";
                case 3:
                    return "심홍 성운의 고밀도 에너지 지대입니다. 바닥 지뢰와 중력 이상을 조심하십시오!\n\n" +
                           "바닥이 붉게 점멸하면 3초 뒤 플라즈마가 치솟으며, 소형 블랙홀이 발생해 기체를 중심으로 끌어당깁니다.\n\n" +
                           "25초 후 심홍의 요새 '크림슨 리바이어던'이 바닥 전체에 역류 파동을 일으키니 부스터를 유지하며 생존하십시오!";
                case 4:
                    return "최종 결전 구역 진입. 시공간 계측기가 한계치를 초과했습니다!\n\n" +
                           "전장을 가로지르는 전자기 레이저 격벽(Laser Grid)이 붉은 경고 후 고압 방출되며, 상하 양방향에서 카오스 탄막이 쏟아집니다.\n\n" +
                           "25초 후 차원의 군주 '카오스 엠페러'가 360도 나선 탄막을 전개합니다. 안전 구역을 신속히 선점하세요!";
                default:
                    return "작전 지침을 확인하고 탄막을 회피하여 생존하십시오.";
            }
        }

        private string GetHazardName(int stage)
        {
            switch (stage)
            {
                case 1: return "선봉 정찰 드론 편대 (3기 V자 편대)";
                case 2: return "순항형 거대 전함 잔해 & 파편 폭발";
                case 3: return "소형 중력 블랙홀 & 바닥 역류 지뢰";
                case 4: return "전자기 레이저 격벽 & 카오스 탄막";
                default: return "미확인 장애물";
            }
        }

        private string GetHazardDesc(int stage)
        {
            switch (stage)
            {
                case 1: return "• 15초에 정찰 드론 3기가 V자 편대로 진입해 좌우 순항\n• 기수 점멸 예고 후 일제 하향 레이저 사격 — 틈새로 회피";
                case 2: return "• 거대 잔해가 좌우로 순항하며 3방향 고속 파편 방출\n• 사선 탄막이 점진적으로 거대 팽창";
                case 3: return "• 소형 블랙홀의 인력에 맞서 부스터 지속 조작\n• 바닥 경고선 후 고열 플라즈마 역류";
                case 4: return "• 경고선 후 고압 전자기 격벽 활성화\n• 레이저가 꺼진 안전 통로를 신속히 선점";
                default: return "• 적의 공격 패턴에 맞춰 침착하게 회피하십시오.";
            }
        }

        private string GetBossName(int stage)
        {
            switch (stage)
            {
                case 1: return "소행성 파쇄 모함 [에이펙스 스카우트]";
                case 2: return "성단 순양함 [노바 디스트로이어]";
                case 3: return "심홍의 요새 [크림슨 리바이어던]";
                case 4: return "차원의 군주 [카오스 엠페러]";
                default: return "미확인 주력함";
            }
        }

        private string GetBossDesc(int stage)
        {
            switch (stage)
            {
                case 1: return "• 주 패턴: 전방 굴착 드릴 빔포 & 운석 산탄 & 유도 별탄\n• 공략 팁: 정면 사선 이탈 후 양 날개 바깥 회피";
                case 2: return "• 주 패턴: 양현 사선 레이저 & 거대 반월 플라즈마구\n• 공략 팁: 사선 교차점을 피해 중앙 안전선 확보";
                case 3: return "• 주 패턴: 사전 경고 바닥 역류 파동 & 3단 조준 저격\n• 공략 팁: 중앙 안전 통로 확보 및 지그재그 기동";
                case 4: return "• 주 패턴: 4중 360도 나선 탄막 & 역류 정지-추격 탄막\n• 공략 팁: 역류 정지 1초 록온 순간 빠르게 궤도 이탈";
                default: return "• 적의 핵심 공격 패턴을 분석하여 생존하십시오.";
            }
        }
        #endregion
    }
}
