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

## 2. 전체 마일스톤 및 기능 체크리스트

### [x] 1~2주차: 기본 플레이 및 스탯 시스템 (완료)
- [x] 플레이어 이동 및 충돌 판정 (`PlayerController.cs`)
- [x] 스탯 뼈대 (체력, 실드, 이동속도, 무적시간, 골드 배율) (`PlayerStats.cs`)
- [x] 기본 장애물 풀링 및 낙하 로직 (`FallingObstacle.cs`, `ObstacleBase.cs`)
- [x] 인게임 상단 3단 반응형 HUD (`InGameHUD.cs`)

### [x] 3주차: 4단계 스테이지 패턴 진화 (완료)
- [x] 1단계: 기본 수직 낙하
- [x] 2단계: 사선 낙하 및 교차 탄막
- [x] 3단계: 화면 하단 역류 탄막 + 3연속 조준 낙하
- [x] 4단계: 상하 반전 / 카오스 난사 탄막 (`StagePatternSpawner.cs`)
- [x] 스테이지별 배경 색상 전환 연출 (`StageBackgroundManager.cs`)

### [x] 4주차: 인크레멘탈 상점 & 데이터 영구 저장 & 타이틀 화면 개편 (완료)
- [x] **1280 × 720 고정 해상도 및 가상 해상도 GUI.matrix 스케일링**
  - 어떤 해상도/화면비에서도 1280x720 16:9 비율이 100% 동일하게 유지되도록 리팩토링
  - `Screen.SetResolution(1280, 720, FullScreenMode.Windowed)` 스탠드얼론 실행 강제
- [x] **타이틀 화면 프리뷰 레이아웃 100% 반영 (`InGameHUD.cs`)**
  - **좌측 상단 파란색 영역 (하늘색 테두리)**: 현재 파일럿 비행기 스프라이트 렌더링, 보유 골드, 세부 6개 스탯(HP, SPD, INV, SHD, DDG, GLD) 실시간 수치창
  - **중앙 상단 빨간색 영역 (빨간 테두리)**: 센스 있는 게임 타이틀 (**ASTRO SURVIVOR: EVOLUTION**) 및 슬로건
  - **중앙 하단 4단 버튼 구성**:
    - 1행: 주황색 배경, 빨간 테두리 [GAME START] ➔ 스테이지 선택
    - 2행: 노란색 배경, 빨간 테두리 2분할 [SHOP (상점)] / [HANGAR (비행기 선택)]
    - 3행: 초록색 배경, 빨간 테두리 [OPTIONS (옵션)]
    - 4행: 하늘색 배경, 노란 테두리 [QUIT GAME (종료)]
- [x] **인크레멘탈 상점 시스템 (`UpgradeManager.cs`, `InGameHUD.cs`)**
  - PlayerPrefs 기반 영구 저장/불러오기
  - 6개 스탯(체력, 속도, 무적, 실드, 회피율, 골드 배율) 단계별 강화 및 비용 체감 공식 적용
- [x] **비행기 외형(스프라이트/색상) 선택 격납고 (`UpgradeManager.cs`, `PlayerController.cs`)**
  - 파랑(Blue), 초록(Green), 주황(Orange), 빨강(Red) 4종 비행기 선택 및 인게임 실시간 교체
- [x] **옵션(Options) 화면 연동**
  - 해상도 안내, BGM/SFX 볼륨 조절 슬라이더, 조작키 가이드

### [ ] 5주차: DOTween 연출 및 탄막 디테일 강화 (다음 진행 단계)
- [x] 피격 시 화면 진동(Camera Shake) 연출 구현 (CameraShake.cs 연동 완료)
- [x] 2단계 탄막 점진적 거대화(Scale 확대) 및 사선 회피 로직 (ObstacleBase.cs 완료)
- [x] 3단계 하단 역류 탄막 출현 전 깜빡임 경고 인디케이터 연출 (StagePatternSpawner.cs 완료)

### [ ] 6주차: 최종 밸런스 튜닝 및 빌드 (예정)
- [ ] 단계별 난이도 밸런싱, 예외 처리 디버깅, 최종 Standalone 빌드 생성

---

## 3. 핵심 파일 맵
- `Assets/Scripts/Core/GameManager.cs`: 게임 상태 머신(Title, StageSelect, Shop, ShipSelect, Options, Playing 등), 1280x720 해상도 제어, 재화 정산
- `Assets/Scripts/Core/UpgradeManager.cs`: 6개 스탯 업그레이드 레벨/비용 공식, PlayerPrefs 저장/로드, 비행기 색상 관리
- `Assets/Scripts/Core/StageBackgroundManager.cs`: 1~4단계 배경색 전환
- `Assets/Scripts/Player/PlayerController.cs`: 좌우 이동 조작, 화면 경계 제한, 비행기 외형 스프라이트 교체
- `Assets/Scripts/Player/PlayerStats.cs`: 체력, 실드, 이동속도, 무적 판정 등
- `Assets/Scripts/Patterns/StagePatternSpawner.cs`: 1~4단계 장애물/탄막 스폰 알고리즘
- `Assets/Scripts/Obstacles/FallingObstacle.cs`: 장애물 이동, 충돌, 화면 밖 회수
- `Assets/Scripts/UI/InGameHUD.cs`: 1280x720 가상 행렬 기반 반응형 OnGUI 시스템 (프리뷰 기반 타이틀, 상점, 격납고, 옵션, 인게임 3단 HUD)

---

## 4. 대화 세션별 작업 기록 (History)

### [2026-10-28 대화 세션 1: 프로젝트 파악 및 인수인계 체계 구축]
- 기획서 및 중간보고서 문서 분석 완료.
- 인수인계 및 진행 상태 기록용 `PROJECT_STATUS.md` 체계 구축.

### [2026-10-28 대화 세션 2: 바탕화면 설정 및 프리뷰 스케치 기반 타이틀 & UI 전면 개편]
- **작업 내역**:
  1. `기말 프로젝트 설정.txt` 및 프리뷰 이미지 분석 반영 완료.
  2. 게임 공식 타이틀명 확정 및 적용: **ASTRO SURVIVOR: EVOLUTION** (우주 2D 회피 + 인크레멘탈 컨셉).
  3. **1280 × 720 고정 해상도 및 가상 매트릭스(`GUI.matrix`) 스케일링** 도입: 창 크기나 모니터가 달라도 16:9 비율과 UI 배치가 100% 동일하게 유지됨.
  4. **타이틀 화면 프리뷰 스케치 100% 일치 구현**:
     - 좌상단: 파란색 배경+하늘색 테두리의 파일럿 상태창 (선택된 비행기 스프라이트, 골드, 6개 세부 스탯 실시간 연동)
     - 중앙상단: 빨간색 배경+빨간 테두리의 게임 타이틀 및 슬로건
     - 중앙하단: 주황(START), 노랑(SHOP/HANGAR 2분할), 초록(OPTIONS), 하늘(QUIT) 4단 버튼 구성.
  5. **인크레멘탈 상점 시스템 (`UpgradeManager.cs`) 신규 구현**:
     - 체력, 이속, 무적, 실드, 회피율, 골드배율 6종 강화 및 PlayerPrefs 저장/로드.
  6. **비행기 격납고 (Hangar) 색상 변경 시스템 구현**:
     - 4종 비행기(파랑, 초록, 주황, 빨강) 선택 및 인게임 `PlayerController` 스프라이트 즉시 교체.
  7. **옵션 (Options) 화면 구현**:
     - 해상도, BGM/SFX 볼륨, 조작키 가이드.
  8. C# 컴파일 검증 완료 (경고 0개, 오류 0개).
  9. 버튼 내부 텍스트 가독성 개선: 폰트 크기 대폭 확대(14pt -> 21~23pt) 및 볼드(Bold) 적용 완료.
- **다음 작업 (Next Step)**:
  - 5주차 마일스톤: DOTween 피격 시 Camera Shake 연출 및 2단계 거대화/3단계 3초 경고 인디케이터 연출 보강.
