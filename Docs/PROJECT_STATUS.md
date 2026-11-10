# 프로젝트 진행 현황 및 인수인계 문서 (PROJECT_STATUS.md)

> **안내**: 이 문서는 대화 세션이 종료되거나 새로 시작될 때 AI 어시스턴트가 프로젝트의 목표와 현재까지의 진행 상황, 다음 할 일을 즉시 파악할 수 있도록 항시 최신 상태로 유지하는 진행 기록 문서입니다.

---

## 1. 프로젝트 기본 정보
- **공식 타이틀 네임**: **ASTRO SURVIVOR: EVOLUTION** (부제: Incremental Space Survival)
- **개발 환경**: Unity 2022/6 (2D URP), C#
- **해상도 기준**: **1280 × 720 (16:9 가로 화면 강제 고정)**
- **핵심 루프**:
  $$\text{장애물 회피 생존} \longrightarrow \text{골드/별점 획득} \longrightarrow \text{인크레멘탈 상점에서 스탯 영구 강화} \longrightarrow \text{상위 스테이지(1~4단계) 도전}$$

---

## 2. 전체 완성도 및 11월~12월 5주 완성 로드맵

### [x] 1~2주차: 기본 플레이 및 스탯 시스템 (완료)
- [x] 플레이어 이동 및 충돌 판정 (`PlayerController.cs`)
- [x] 스탯 뼈대 (체력, 실드, 이동속도, 무적시간, 골드 배율) (`PlayerStats.cs`)
- [x] 기본 장애물 풀링 및 낙하 로직 (`FallingObstacle.cs`, `ObstacleBase.cs`)
- [x] 인게임 상단 3단 반응형 HUD (`InGameHUD.cs`)

### [x] 3주차: 4단계 스테이지 패턴 진화 (완료)
- [x] 1단계: 기본 수직 낙하
- [x] 2단계: 사선 낙하 및 교차 탄막 + 점진적 크기 팽창
- [x] 3단계: 화면 바닥 3초 전 붉은색 경고 깜빡임 + 하단 역류 탄막
- [x] 4단계: 상하 반전 / 카오스 난사 탄막 (`StagePatternSpawner.cs`)
- [x] 1~4단계 고유 우주 배경 교체 완료 (`StageBackgroundManager.cs`)

### [x] 4주차: 인크레멘탈 상점 & 데이터 영구 저장 & 타이틀 화면 개편 (완료)
- [x] **1280 × 720 고정 해상도 및 가상 해상도 GUI.matrix 스케일링**
- [x] **타이틀 화면 프리뷰 레이아웃 100% 반영 (`InGameHUD.cs`)**
  - 좌상단: 파일럿 상태창, 중앙상단: 타이틀 로고, 중앙하단: 4단 버튼(START, SHOP/HANGAR, OPTIONS, QUIT)
- [x] **인크레멘탈 상점 시스템 (`UpgradeManager.cs`, `InGameHUD.cs`)**
  - 6대 스탯(HP, SPD, INV, SHD, DDG, GLD) 강화 및 PlayerPrefs 저장/로드
- [x] **비행기 외형(스프라이트/색상) 선택 격납고 (`PlayerController.cs`)**
- [x] **피격 화면 진동 연출 (`CameraShake.cs`) 및 데이터 초기화 기능 연동 완료**

---

### [ ] 향후 5주 집중 개발 로드맵 (11월 ~ 12월 완결)

#### [x] 1단계: 시나리오 브리핑 & 씬 트랜지션 및 게임 내 연동 (완료)
- [x] 시나리오 및 레벨 기믹/보스 설정집 최신화 (`Docs/시나리오_대본.txt`)
- [x] 스테이지 진입 전 '미션 작전 브리핑' 모달 팝업 연동 (`InGameHUD.cs`, `GameManager.cs`)
  - 각 단계별 작전명, 전술 브리핑, 레벨 기믹 위험 요소, 조우 보스 정보 안내 후 [출격(SORTIE)]
- [x] 탄막 회피 시야를 가리지 않는 최하단(Y:668) 1줄 오퍼레이터 라디오 무전 시스템 구현:
  - 0초: 출격 확인 무전
  - 15초: 레벨 기믹 위험 경고 무전
  - 25초: 보스 접근 및 시야 확장 경보 무전
- [x] 게임오버(MISSION FAILED) 및 클리어(STAGE CLEARED) 상황별 오퍼레이터 무전 연동

#### [x] 2단계: 캐릭터 전용 패시브 강화 & UI 색상 분리 연출 (완료)
- [x] 4종 캐릭터별 고유 패시브 시스템 연동:
  - 파랑(Astro Blue): 기본 표준 사양 (기준형 기체)
  - 초록(Emerald Star): 체력 +1칸 (탱커형 기체)
  - 주황(Solar Flame): 이동속도 +1.0m/s (기동형 기체)
  - 빨강(Crimson Comet): 기본 회피율 +15% (위상 변위 기체)
- [x] 메인 화면 좌상단 스탯창 색상 분리 표기 연출:
  - 예: `HP: 5 + 1` (기본 흰색 + 패시브 고유 색상 녹색/하늘색/빨간색 분리)
- [x] 격납고(Hangar) 카드 내 기체별 특성 및 패시브 설명 직관적 안내
- [x] 상점 밸런스 개선안 반영 (비용 일의 자리 0 단위 반올림/절삭, 회피율 최대 8레벨 50% 및 6~8레벨 고위험 할증, 골드 배율 80G 저렴화)

#### ■ 3단계: 단계별 특이 구조물 & 레벨 디자인 기믹 (11월 3주)
- [ ] 2단계: 중앙 회전 우주선 잔해 장애물 (Space Debris)
- [ ] 3단계: 플레이어를 천천히 끌어당기는 소형 블랙홀 (Gravity Hazard)
- [ ] 4단계: 주기적으로 켜지고 꺼지는 전자기 레이저 격벽 (Laser Grid)

#### ■ 4단계: 보스전 시스템 & 동적 카메라 줌아웃(Zoom-Out) 연출 (11월 4주)
- [ ] 웨이브 후반(25초) 직교 카메라 크기 축소 (5.0 -> 7.2 줌아웃)
- [ ] 단계별 테마 보스 출현 및 거대 보스 체력바 HUD 오버레이
  - 1단계: 외계 정찰 모함 (부채꼴 산탄 + 일직선 돌진)
  - 2단계: 성단 순양함 (교차 사선 레이저 + 거대 에너지구)
  - 3단계: 심홍의 역류 요새 (바닥 역류 플레어 + 3단 조준 저격)
  - 4단계: 카오스 종말 모선 (360도 나선 탄막 + 전방위 카오스 폭격)
- [ ] 보스 처치 시 대량 골드 보물상자(+300~800G) 드롭으로 중후반 골드 갈증 해소

#### ■ 5단계: 최종 오디오 완성, 밸런스 총괄 튜닝 & 빌드 (12월 1~2주)
- [ ] BGM(타이틀/인게임) 및 보스 경보 사이렌/효과음(SFX) 장착
- [ ] 전체 난이도 및 상점/캐릭터 성장 루프 밸런스 최종 검증
- [ ] 최종 Standalone 실행 파일(.exe) 빌드 및 제출 준비

---

## 3. 핵심 파일 맵
- `Docs/기말 프로젝트 설정.txt`: 프로젝트 종합 기획 및 상점 수치/비용/캐릭터 패시브 기준 문서
- `Assets/Scripts/Core/GameManager.cs`: 게임 상태 머신, 1280x720 해상도 제어, 골드/별점 정산
- `Assets/Scripts/Core/UpgradeManager.cs`: 6개 스탯 업그레이드 레벨/비용 공식, PlayerPrefs 저장/로드
- `Assets/Scripts/Core/StageBackgroundManager.cs`: 1~4단계 고유 우주 배경 교체
- `Assets/Scripts/Player/PlayerController.cs`: 좌우 이동 조작, 화면 경계 제한, 비행기 외형 스프라이트 교체
- `Assets/Scripts/Player/PlayerStats.cs`: 체력, 실드, 이동속도, 무적 판정 등
- `Assets/Scripts/Patterns/StagePatternSpawner.cs`: 1~4단계 장애물/탄막 스폰 알고리즘
- `Assets/Scripts/Obstacles/FallingObstacle.cs`: 장애물 이동, 충돌, 화면 밖 회수
- `Assets/Scripts/UI/InGameHUD.cs`: 1280x720 가상 행렬 기반 반응형 OnGUI 시스템
- `Assets/Scripts/Utils/CameraShake.cs`: 피격 시 화면 진동 연출 컴포넌트
