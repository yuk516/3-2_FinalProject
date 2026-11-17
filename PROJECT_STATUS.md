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

### [ ] 향후 집중 개발 로드맵

#### [x] 1단계 (완료): 시나리오 브리핑, 무전 연출 & 캐릭터 패시브 연동
- [x] 시나리오 대본집 및 작전 브리핑 모달창 연동 (`InGameHUD.cs`)
- [x] 시야 방해 없는 화면 최하단(Y:668) 1줄 오퍼레이터 라디오 무전 시스템
- [x] 4종 캐릭터별 고유 패시브 시스템 및 상점 밸런스 개선 연동

#### [x] 2단계 (완료): 전 스테이지(1~4단계) 보스 완성 & 2배 밀도 탄막 & 시네마틱 카메라 인트로 및 우주선 위치 보정
- [x] **공통 시네마틱 카메라 인트로 & 플레이어 위치 보정 (`CameraShake.cs`, `BossBase.cs`, `PlayerController.cs`)**:
  - **카메라 연출 흐름**: 보스 등장 시 카메라가 상단(Y=4.2)으로 팬업하여 보스를 화면 중앙에 클로즈업(크기 4.6f, 1.1초) -> 외형 쇼케이스(0.8초) -> 전장 중앙(Y=0)으로 팬다운하며 줌아웃(크기 7.5f, 1.3초) -> 전투 개시
  - **우주선 상단 끌림 현상 원천 해결**: 보스 클로즈업 카메라 이동 시 화면 경계 클램핑 로직이 플레이어 기체를 위로 밀어 올리던 버그를 해결. `_baselineY`(-3.5f) 고정 유지 및 인트로 중 조작 잠금(`IsInputLocked`) 적용으로 연출 종료 후 완벽한 원래 바닥 자리에서 전투를 시작하도록 최적화.
- [x] **노트북 기능키 충돌 해결 및 즉시 테스트 키 확장 (`GameManager.cs`)**:
  - 노트북 볼륨/음소거 F1 충돌 해결을 위해 **스페이스바(Spacebar), 넘버패드 1(Keypad1), 숫자 1(Alpha1), 엔터(Return)**로 즉시 보스전 진입 키 확장
- [x] **1단계 보스 [에이펙스 스카우트] (소행성 파쇄 모함) - 2배 밀도 (`Stage1BossApexScout.cs`)**:
  - 패턴 1: 5발 부채꼴 + 0.22초 엇갈린 5발 부채꼴 2단 연속 방사 x 2세트 (총 20발)
  - 패턴 2: 화면 상단(Y=6.5) 플라즈마 코어 집속(1.3초) + 견제탄 발사 -> 폭 2.8 거대 하향 드릴 빔포(1.8초)
  - 패턴 3: 양현 동시 사선 교차 사격 + 중앙 3방향 별 방사 + 2차 광각 교차 + 중앙 5방향 마무리 (총 20발)
  - 20초 생존 시 자멸 대폭발 + 전리품 골드(+350G)
- [x] **2단계 보스 [노바 디스트로이어] (성단 순양함) - 2배 밀도 (`Stage2BossNovaDestroyer.cs`)**:
  - 패턴 1: 4중 사선 교차 레이저 폭풍 (총 40발)
  - 패턴 2: 트윈 거대 팽창 노바 플라즈마구(1.4배 -> 3.6배 팽창) & 4중 포탑 견제탄 (총 18투사체)
  - 패턴 3: 4중 포탑 3점사 연쇄 개틀링 3사이클(36발) + 중앙 2중 성단 방사포(11발) (총 47발)
  - 22초 생존 시 자멸 대폭발 + 전리품 골드(+450G)
- [x] **3단계 보스 [크림슨 리바이어던] (생체기계 요새) - 2배 밀도 (`Stage3BossCrimsonLeviathan.cs`)**:
  - 패턴 1: 바닥 역류 서지 파동 8발 + 하향 2단 28발 부채꼴 + 중앙 6발 집중 연사 (총 42발)
  - 패턴 2: 플레이어 위치 3연속 고속 조준 저격 + 순간 8방향 십자 확산탄 + 양현 견제 (총 36발)
  - 패턴 3: 3중 거대 팽창 혈염구(1.3배 -> 3.5배) & 8방향 혈염 폭풍 + 외곽 견제 (총 47발)
  - 24초 생존 시 자멸 대폭발 + 전리품 골드(+550G)
- [x] **4단계 보스 [카오스 엠페러] (차원의 군주) - 2배 밀도 (`Stage4BossChaosEmperor.cs`)**:
  - 패턴 1: 360도 나선 소용돌이 이중 탄막 (총 72발: 시계 36발 + 반시계 36발)
  - 패턴 2: 차원 붕괴 & 상하 중력 협공 탄막 (총 49발: 상하 48발 + 거대 카오스 보이드 싱귤래리티 1기)
  - 패턴 3: 종말의 삼중 동심원 및 십자 광선 폭풍 (총 64발: 16+18+20 동심원 54발 + 외측 날개 10발)
  - 25초 생존 시 자멸 대폭발 + 전리품 골드(+800G)
- [x] **`GameManager.cs`에 1~4단계 보스 스폰 전면 연결 완료**
- [x] **UI 마우스 호버 글자 흰색 반전 버그 전면 해결 & 브리핑 상단 타이틀 100% 영문화 (`InGameHUD.cs`)**:
  - 브리핑 상단 작전명 100% 영문 표기 (`OPERATION: STONEBREAK | SECTOR 1: DEEP ASTEROID BELT`)
  - 모든 버튼 및 라벨의 `SetTextColor`를 통한 호버 텍스트 색상 완벽 유지

#### ■ 3단계: 단계별 특이 구조물 & 레벨 디자인 기믹 (진행 예정)
- [ ] 2단계: 중앙 회전 우주선 잔해 장애물 (Space Debris)
- [ ] 3단계: 플레이어를 천천히 끌어당기는 소형 블랙홀 (Gravity Hazard)
- [ ] 4단계: 주기적으로 켜지고 꺼지는 전자기 레이저 격벽 (Laser Grid)

#### ■ 4단계: 최종 오디오 완성, 밸런스 총괄 튜닝 & 빌드 (마무리)
- [ ] BGM(타이틀/인게임) 및 보스 경보 사이렌/효과음(SFX) 장착
- [ ] 전체 난이도 및 상점/캐릭터 성장 루프 밸런스 최종 검증
- [ ] 최종 Standalone 실행 파일(.exe) 빌드 및 제출 준비

---

## 3. 핵심 파일 맵
- `Docs/기말 프로젝트 설정.txt`: 프로젝트 종합 기획 및 상점 수치/비용/캐릭터 패시브 기준 문서
- `Docs/시나리오_대본.txt`: 1~4단계 시나리오, 브리핑 대본, 라디오 무전, 보스 및 기믹 설정서
- `Assets/Scripts/Core/GameManager.cs`: 게임 상태 머신, 보스전 진입/스폰(1~4단계 분기), Space/NumPad 테스트 키
- `Assets/Scripts/Boss/BossBase.cs`: 보스 기본 수명주기, 시네마틱 카메라 인트로 연동, 플레이어 입력 잠금/해제
- `Assets/Scripts/Boss/Stage1BossApexScout.cs`: 1단계 보스 [에이펙스 스카우트] (2배 탄막, 상단 충전 빔)
- `Assets/Scripts/Boss/Stage2BossNovaDestroyer.cs`: 2단계 보스 [노바 디스트로이어] (2배 탄막, 트윈 노바구)
- `Assets/Scripts/Boss/Stage3BossCrimsonLeviathan.cs`: 3단계 보스 [크림슨 리바이어던] (2배 탄막, 바닥 서지/저격)
- `Assets/Scripts/Boss/Stage4BossChaosEmperor.cs`: 4단계 보스 [카오스 엠페러] (2배 탄막, 360도 나선/차원 붕괴)
- `Assets/Scripts/Core/UpgradeManager.cs`: 6개 스탯 업그레이드 레벨/비용 공식, PlayerPrefs 저장/로드
- `Assets/Scripts/Core/StageBackgroundManager.cs`: 1~4단계 고유 우주 배경 교체
- `Assets/Scripts/Player/PlayerController.cs`: 좌우 이동 조작, 화면 경계 제한, baseline Y 보존, 비행기 외형 스프라이트 교체
- `Assets/Scripts/Player/PlayerStats.cs`: 체력, 실드, 이동속도, 무적 판정 등
- `Assets/Scripts/Patterns/StagePatternSpawner.cs`: 1~4단계 장애물/탄막 스폰 알고리즘
- `Assets/Scripts/Obstacles/FallingObstacle.cs`: 장애물 이동, 충돌, 화면 밖 회수, 실시간 팽창
- `Assets/Scripts/UI/InGameHUD.cs`: 1280x720 가상 행렬 기반 반응형 OnGUI 시스템 (호버 버그 완벽 수정, 브리핑 영문화)
- `Assets/Scripts/Utils/CameraShake.cs`: 화면 진동 연출, 시네마틱 보스 인트로(상단 클로즈업 -> 전장 줌아웃 7.5f)
