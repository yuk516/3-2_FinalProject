using System;
using System.Collections.Generic;
using UnityEngine;
using FallingDodger.Core;
using FallingDodger.Player;

namespace FallingDodger.UI
{
    public partial class InGameHUD : MonoBehaviour
    {
        #region 6. 인게임 상단 3단 반응형 HUD & 피격 비네트 (Zero Clutter Tactical HUD)
        private void RenderInGameHUD()
        {
            // 피격 시 부드러운 붉은 화면 가장자리 비네트 플래시
            if (_damageFlashAlpha > 0.01f && _vignetteTex != null)
            {
                GUI.color = new Color(1f, 0.12f, 0.18f, _damageFlashAlpha * 0.75f);
                GUI.DrawTexture(new Rect(0, 0, DESIGN_WIDTH, DESIGN_HEIGHT), _vignetteTex);
                GUI.color = Color.white;
            }

            float topY = 16f;
            float barH = 52f;

            // [좌측]: 골드 바 (x:32, w:224) + 획득 시 미세 펄스
            float goldPulse = _goldPulseTimer > 0f ? Mathf.Sin((_goldPulseTimer / 0.35f) * Mathf.PI) * 3f : 0f;
            Rect goldRect = new Rect(32 - goldPulse * 0.5f, topY - goldPulse * 0.25f, 224 + goldPulse, barH + goldPulse * 0.5f);
            DrawGlassPanel(goldRect, new Color(0.055f, 0.085f, 0.145f, 0.86f), new Color(COL_AMBER.r, COL_AMBER.g, COL_AMBER.b, _goldPulseTimer > 0f ? 0.95f : 0.55f), false);
            int gold = _gameManager != null ? _gameManager.CurrentGold : 0;
            DrawShadowLabel(goldRect, $"★  {gold:N0} G", 16, FontStyle.Bold, TextAnchor.MiddleCenter, COL_AMBER);

            // [중앙]: 진행도 바 또는 보스 과열 게이지 (x:280, w:720)
            Rect progressRect = new Rect(280, topY, 720, barH);
            if (_gameManager != null && _gameManager.IsBossPhase && _gameManager.CurrentBoss != null)
            {
                var boss = _gameManager.CurrentBoss;
                float overheatRatio = boss.OverheatRatio;
                float borderAlpha = 0.65f + Mathf.PingPong(Time.time * 4f, 0.35f);

                DrawGlassPanel(progressRect, new Color(0.12f, 0.04f, 0.06f, 0.9f), new Color(COL_CRIMSON.r, COL_CRIMSON.g, COL_CRIMSON.b, borderAlpha), true);

                Rect trackRect = new Rect(progressRect.x + 12, progressRect.y + 10, progressRect.width - 24, progressRect.height - 20);
                GUI.color = new Color(0.08f, 0.03f, 0.04f, 0.95f);
                GUI.DrawTexture(trackRect, Texture2D.whiteTexture);

                Color overheatCol = Color.Lerp(COL_ORANGE, COL_CRIMSON, overheatRatio);
                GUI.color = overheatCol;
                GUI.DrawTexture(new Rect(trackRect.x, trackRect.y, trackRect.width * overheatRatio, trackRect.height), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, 0.28f);
                GUI.DrawTexture(new Rect(trackRect.x, trackRect.y, trackRect.width * overheatRatio, 4f), Texture2D.whiteTexture);
                GUI.color = Color.white;

                float remainSec = Mathf.Max(0f, boss.BattleDuration - boss.Timer);
                string bossStatusStr = overheatRatio >= 1.0f
                    ? $"[BOSS] {boss.BossName}   //   CRITICAL OVERHEAT — 자멸 임박!"
                    : $"[BOSS] {boss.BossName}   //   코어 과열 {Mathf.RoundToInt(overheatRatio * 100)}% ({remainSec:F1}s)";
                DrawShadowLabel(progressRect, bossStatusStr, 13, FontStyle.Bold, TextAnchor.MiddleCenter, COL_TEXT_PRIMARY);
            }
            else
            {
                float survTime = _gameManager != null ? _gameManager.SurvivalTime : 0f;
                float clearTime = _gameManager != null ? _gameManager.StageClearTime : 30f;
                float ratio = Mathf.Clamp01(survTime / clearTime);
                int curStage = _gameManager != null ? _gameManager.CurrentStage : 1;

                DrawGlassPanel(progressRect, new Color(0.055f, 0.085f, 0.145f, 0.86f), new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.55f), false);

                Rect trackRect = new Rect(progressRect.x + 12, progressRect.y + 10, progressRect.width - 24, progressRect.height - 20);
                GUI.color = new Color(0.04f, 0.07f, 0.12f, 0.92f);
                GUI.DrawTexture(trackRect, Texture2D.whiteTexture);

                GUI.color = new Color(0.14f, 0.68f, 0.96f, 0.92f);
                GUI.DrawTexture(new Rect(trackRect.x, trackRect.y, trackRect.width * ratio, trackRect.height), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, 0.25f);
                GUI.DrawTexture(new Rect(trackRect.x, trackRect.y, trackRect.width * ratio, 4f), Texture2D.whiteTexture);
                GUI.color = Color.white;

                DrawShadowLabel(progressRect, $"SECTOR {curStage}   |   생존 {survTime:F1}s / {clearTime:F0}s  ({Mathf.RoundToInt(ratio * 100)}%)", 13, FontStyle.Bold, TextAnchor.MiddleCenter, COL_TEXT_PRIMARY);
            }

            // [우측]: 비주얼 세그먼트 체력 & 실드 HUD (x:1024, w:224)
            float hpShake = _damageFlashAlpha > 0.2f ? Mathf.Sin(Time.unscaledTime * 60f) * 3f : 0f;
            Rect lifeRect = new Rect(1024 + hpShake, topY, 224, barH);
            int hp = _playerStats != null ? _playerStats.CurrentHealth : 3;
            int maxHp = _playerStats != null ? _playerStats.MaxHealth : 3;
            int shield = _playerStats != null ? _playerStats.CurrentShield : 0;
            int maxShield = _playerStats != null ? _playerStats.MaxShield : 0;

            Color hpBorder = hp <= 1 ? COL_CRIMSON : new Color(COL_CYAN.r, COL_CYAN.g, COL_CYAN.b, 0.55f);
            DrawGlassPanel(lifeRect, new Color(0.055f, 0.085f, 0.145f, 0.86f), hpBorder, false);

            string hpLabel = shield > 0 ? $"HP {hp}/{maxHp}   SHD +{shield}" : $"HP {hp}/{maxHp}";
            DrawShadowLabel(new Rect(lifeRect.x + 12, lifeRect.y + 6, lifeRect.width - 24, 18), hpLabel, 11, FontStyle.Bold, TextAnchor.MiddleCenter, hp <= 1 ? COL_CRIMSON : COL_TEXT_PRIMARY);

            // 체력 세그먼트 바 (실드가 있으면 상/하 2줄로 깔끔하게 분리)
            if (maxShield > 0 && shield > 0)
            {
                DrawSegmentedBar(new Rect(lifeRect.x + 14, lifeRect.y + 27, lifeRect.width - 28, 8), hp, maxHp, COL_CRIMSON, new Color(0.24f, 0.10f, 0.14f, 0.85f), gap: 3f);
                DrawSegmentedBar(new Rect(lifeRect.x + 14, lifeRect.y + 38, lifeRect.width - 28, 6), shield, Mathf.Max(maxShield, shield), COL_CYAN, new Color(0.10f, 0.20f, 0.28f, 0.85f), gap: 3f);
            }
            else
            {
                DrawSegmentedBar(new Rect(lifeRect.x + 14, lifeRect.y + 29, lifeRect.width - 28, 12), hp, maxHp, COL_CRIMSON, new Color(0.24f, 0.10f, 0.14f, 0.85f), gap: 4f);
            }

            // [월드 좌표 연동 부유 팝업: 빨간색 DODGE! 및 골드 +G]
            DrawFloatingWorldTexts();

            // [하단 라디오 무전 바]
            if (_radioTimer > 0f && !string.IsNullOrEmpty(_radioMessage))
            {
                float alpha = Mathf.Clamp01(_radioTimer / 0.45f);
                DrawBottomRadioBar(alpha);
            }
        }
        #endregion


        #region 월드 좌표 연동 부유 텍스트 (DODGE! / 보너스 골드 +G)
        private void DrawFloatingWorldTexts()
        {
            if (_floatingTexts.Count == 0) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            for (int i = 0; i < _floatingTexts.Count; i++)
            {
                FloatingWorldText ft = _floatingTexts[i];
                float t = Mathf.Clamp01(ft.Elapsed / ft.Duration);

                // 처음 45%는 또렷하게 유지, 이후 부드럽게 페이드아웃
                float fade = t < 0.45f ? 1f : Mathf.Clamp01(1f - (t - 0.45f) / 0.55f);
                float alpha = ft.BaseAlpha * fade;
                if (alpha <= 0.01f) continue;

                Vector3 screenPos = cam.WorldToScreenPoint(ft.WorldPos);
                if (screenPos.z < 0f) continue;

                float guiX = (screenPos.x / Mathf.Max(1f, Screen.width)) * DESIGN_WIDTH + ft.JitterX;
                float guiY = ((Screen.height - screenPos.y) / Mathf.Max(1f, Screen.height)) * DESIGN_HEIGHT - (t * ft.RisePixels);

                float boxW = 160f;
                float boxH = 38f;
                Rect r = new Rect(guiX - boxW * 0.5f, guiY - boxH * 0.5f, boxW, boxH);

                Color drawCol = new Color(ft.Color.r, ft.Color.g, ft.Color.b, alpha);
                DrawShadowLabel(r, ft.Text, ft.FontSize, FontStyle.Bold, TextAnchor.MiddleCenter, drawCol);
            }
        }
        #endregion

        #region 9. 인게임 하단 라디오 무전 바 (방해 없는 1줄 다크 글래스 통신 바)
        public void TriggerRadio(string speaker, string message, float duration = 3.8f)
        {
            _radioSpeaker = speaker;
            _radioMessage = message;
            _radioTimer = duration;

            if (FallingDodger.Audio.AudioManager.Instance != null)
            {
                FallingDodger.Audio.AudioManager.Instance.PlaySFXTrimmed(FallingDodger.Audio.SFXType.RadioBeep, 0.5f, 1.0f);
            }
        }

        private void DrawBottomRadioBar(float alpha)
        {
            Rect barRect = new Rect(140, 664, 1000, 40);
            bool isWarning = _radioSpeaker.Contains("경보");
            Color accent = isWarning ? COL_CRIMSON : COL_CYAN;

            DrawGlassPanel(barRect, new Color(0.045f, 0.075f, 0.13f, 0.88f * alpha), new Color(accent.r, accent.g, accent.b, 0.82f * alpha), false);

            // 실시간 송신 점멸 인디케이터 점
            float dotAlpha = (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f))) * alpha;
            GUI.color = new Color(accent.r, accent.g, accent.b, dotAlpha);
            GUI.DrawTexture(new Rect(barRect.x + 14, barRect.y + 15, 10, 10), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // 스피커 라벨
            DrawShadowLabel(new Rect(barRect.x + 32, barRect.y, 176, 40), $"[{_radioSpeaker}]", 12, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(accent.r, accent.g, accent.b, alpha));

            // 메시지 라벨
            DrawShadowLabel(new Rect(barRect.x + 212, barRect.y, barRect.width - 228, 40), _radioMessage, 13, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(COL_TEXT_PRIMARY.r, COL_TEXT_PRIMARY.g, COL_TEXT_PRIMARY.b, alpha));
        }

        private string GetStageRadioStart(int stage)
        {
            switch (stage)
            {
                case 1: return "아스트로-1, 전장 진입 확인. 침착하게 탄막 틈을 파고드세요.";
                case 2: return "잔해 지대 진입. 사선 교차 사격에 주의하여 중앙을 벗어나세요.";
                case 3: return "심홍 성운 돌파 시작. 바닥 경고가 뜨면 즉시 안전 레인으로 이동하세요!";
                case 4: return "최종 구역 돌입. 위아래 양방향 탄막 협공에 주의하세요!";
                default: return "전장 진입 확인. 침착하게 회피하십시오.";
            }
        }

        private string GetStageRadioHazard(int stage)
        {
            switch (stage)
            {
                case 1: return "경고! 적 선봉 정찰 드론 3기 V자 편대 진입! 일제 레이저 사격을 피하세요!";
                case 2: return "경고! 순항형 거대 잔해 진입! 좌우 압박과 하향 파편 폭발에 주의하세요!";
                case 3: return "주의! 중력 왜곡 블랙홀 발생! 바닥 플라즈마를 피해 부스터를 가동하세요!";
                case 4: return "경고! 전자기 레이저 격벽 가동! 경고선을 피해 안전 통로로 이동하세요!";
                default: return "구역 고유 장애물 가동! 궤도를 우회하십시오!";
            }
        }

        private string GetStageRadioBoss(int stage)
        {
            switch (stage)
            {
                case 1: return "WARNING! 파쇄 모함 접근! 카메라 시야 확보, 정면 빔포를 피하세요!";
                case 2: return "WARNING! 성단 순양함 교전 개시! 양현 사선 레이저 틈을 노리세요!";
                case 3: return "WARNING! 심홍의 요새 출현! 바닥 역류 파동과 3단 저격을 피하세요!";
                case 4: return "CRITICAL WARNING! 카오스 엠페러 강림! 360도 나선 탄막을 돌파하세요!";
                default: return "적 주력 기함 접근! 회피 기동에 집중하세요!";
            }
        }
        #endregion
    }
}
