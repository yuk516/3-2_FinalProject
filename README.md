# ASTRO SURVIVOR: EVOLUTION

> **4단계 패턴 진화형 우주 탄막 회피 & 인크레멘탈 성장 아케이드**  
> 강남대학교 게임프로그래밍 기말 프로젝트 (Unity 2D URP / C#)

---

## 1. 게임 소개

**ASTRO SURVIVOR: EVOLUTION**은 30초간의 단계별 탄막·기믹 생존과 보스전(20~25초 생존 → 보스 코어 과열 100% 자멸)을 결합한 2D 우주 회피 아케이드 게임입니다.  
생존·필드 골드 코인 획득·보스 격침·신규 별점(1~3성) 기록으로 얻은 골드를 **상점(6대 스탯)**과 **격납고(4종 기체 및 전용 패시브 3단계 강화)**에 영구 투자하며 상위 스테이지에 도전합니다.

---

## 2. 실행 방법

별도로 추가 설치하거나 수동으로 다운로드해야 할 외부 에셋은 없습니다. 실사용 에셋(스프라이트·BGM·SFX·폰트)이 `FinalProject/Assets/Resources/`에 모두 포함되어 있습니다.

### ① 독립 실행 파일(Standalone Build)로 실행
1. 제출된 빌드 폴더의 `FinalProject.exe`를 실행합니다. (`FinalProject_Data`, `UnityPlayer.dll` 등 동봉 폴더/파일 유지 필수)
2. Unity 에디터 없이 **1280 × 720 창 모드**로 바로 실행됩니다.

### ② Unity 에디터에서 실행
1. Unity Hub에서 `FinalProject/` 폴더를 엽니다.
2. `FinalProject/Assets/Scenes/MainScene.unity` 씬을 열고 **Play** 버튼을 누릅니다.

---

## 3. 조작 방법

| 입력 | 기능 |
| :--- | :--- |
| **`A / D`** 또는 **`← / →`** | 기체 좌우 이동 (New Input System & Legacy 동시 지원) |
| **`ESC`** | 인게임 일시정지 / 메뉴 화면에서 타이틀로 뒤로가기 |
| **마우스 클릭** | 타이틀, 스테이지 선택, 브리핑, 상점, 격납고, 옵션 조작 |
| **`Space` / `1` / `NumPad 1`** | *(개발자 모드 전용)* 30초 대기 없이 현재 스테이지 보스전 즉시 진입 |

---

## 4. 플레이 모드 vs 개발자 모드 (채점·테스트 안내)

게임 최초 실행 시 **정식 `플레이 모드(PLAY MODE)`**로 시작됩니다.  
메인 화면 **`[OPTIONS] → [GAME MODE]`**에서 언제든 모드를 전환할 수 있습니다.

- **플레이 모드 (`PLAY MODE`, 기본값)**
  - 정식 진행 규칙이 적용됩니다.
  - **1단계**부터 시작하며, 이전 스테이지를 클리어할 때마다 다음 스테이지(2~4단계)와 신규 전투기(초록·주황·빨강)가 순차 해금됩니다.
  - 보스전 즉시 스킵 단축키(`Space` / `1`)는 비활성화됩니다.
- **개발자 모드 (`DEV MODE`, 채점·시연 편의용)**
  - **빠른 테스트·채점을 원하실 경우 `[OPTIONS] → [개발자 모드로 전환]`을 눌러주세요.**
  - **1~4단계 스테이지 및 4종 기체가 즉시 전체 해금**됩니다.
  - 인게임에서 **`[Space]` 또는 `[1]` 키**를 눌러 30초 대기 없이 각 단계의 보스전을 바로 확인할 수 있습니다.
  - 개발자 모드 버튼을 누르면 **테스트용 골드(`+50,000 G`)**가 지급되어 상점 6대 스탯 및 기체 전용 패시브 풀강 상태를 한 번에 체험할 수 있습니다.

---

## 5. 핵심 콘텐츠 구성

### 4단계 누적 진화 스테이지 & 보스
| 단계 | 구역명 | 고유 레벨 기믹 | 보스 & 시그니처 패턴 |
| :---: | :--- | :--- | :--- |
| **1단계** | 소행성 외곽 지대 | 15초 V자 정찰 드론 3기 편대 | **에이펙스 스카우트** — 유도 별 탄막, 상단 집속 드릴 빔 |
| **2단계** | 전함 잔해 묘지 | 플레이어 수직선 추적형 외계 전함 잔해 | **노바 디스트로이어** — 4중 교차 레이저, 트윈 팽창 노바구 |
| **3단계** | 심홍 역류 성운 | 중력 왜곡 블랙홀 & 바닥 역류 경고 | **크림슨 리바이어던** — 바닥 역류 서지, 3연속 고속 저격 |
| **4단계** | 카오스 차원 핵 | 전자기 풀스크린 레이저 격벽 4사이클 | **카오스 엠페러** — 144발 나선 소용돌이, 역류·1초 정지·추격탄 |

### 인크레멘탈 성장 시스템
- **상점 (`SHOP`)**: 최대 체력(HP), 이동 속도(SPD), 무적 시간(INV), 임시 보호막(SHD, 반투명 원형 쉴드 연출), 회피 확률(DDG, `DODGE!` 피드백), 골드 배율(GLD) 6종 영구 강화
- **격납고 (`HANGAR`)**: 4종 기체 해금 및 기체별 전용 패시브 3단계 강화
  - **Astro Blue** (`골드 서지`: 골드 배율 증가)
  - **Emerald Star** (`나노 아머`: 최대 체력·무적 시간 증가, 1단계 클리어 해금)
  - **Solar Flame** (`오버드라이브`: 이동 속도 증가, 2단계 클리어 해금)
  - **Crimson Comet** (`위상 왜곡 코어`: 회피율 증가, 3단계 클리어 해금)
- **필드 골드 코인**: 웨이브 중 낙하하는 골드 코인을 능동적으로 획득해 초반 성장 템포 보강

---

## 6. 프로젝트 구조 및 주요 설계

```text
FinalProject/Assets/
├── Scenes/MainScene.unity                 # 단일 통합 게임 씬
├── Resources/                             # 독립 빌드(.exe) 100% 호환 에셋 (64개 실사용 에셋)
└── Scripts/
    ├── Core/
    │   ├── GameManager.cs                 # 상태 머신, 보스 페이즈, 모드·해금 제어
    │   ├── SaveDataDto.cs                 # DTO 기반 JSON 저장·로드(Application.persistentDataPath)
    │   ├── UpgradeManager.cs              # 6대 스탯 & 4종 기체 전용 패시브 계산/강화
    │   └── StageBackgroundManager.cs      # 카메라 화각(Orthographic Size) 실시간 맞춤 동적 배경
    ├── Player/
    │   ├── PlayerController.cs            # 다중 입력 통합, 콕핏 중심 히트박스, 기준 바닥선 보정
    │   └── PlayerStats.cs                 # HP/실드/회피 판정, 프로시저럴 실드 막 & 사망 폭발 연출
    ├── Obstacles/
    │   ├── ObstacleBase.cs                # 공통 탄막 기반(Is Trigger, 오브젝트 풀 반환 지원)
    │   ├── FallingObstacle.cs             # 풀 재사용 낙하 운석
    │   └── GoldCoinPickup.cs              # 필드 골드 코인 픽업
    ├── Patterns/StagePatternSpawner.cs    # 4단계 탄막 스포너 & 40개 운석 오브젝트 풀
    ├── Hazards/                           # 1~4단계 고유 기믹 4종
    ├── Boss/                              # BossBase + 1~4단계 보스 4종
    ├── Audio/AudioManager.cs              # BGM + 16종 SFX + 10채널 AudioSource 풀링
    ├── Utils/                             # ResourceAssetLoader, CameraShake, ScreenBounds
    └── UI/
        ├── InGameHUD.cs                   # HUD 코어·생명주기·이벤트 구독
        ├── InGameHUD.StylePrimitives.cs   # 글래스모피즘/버튼/슬라이더/캐싱 스타일
        ├── InGameHUD.Menus.cs             # 타이틀·상점·격납고·옵션 화면
        ├── InGameHUD.StageAndModals.cs    # 스테이지 선택·브리핑·일시정지·결과 모달
        └── InGameHUD.GameplayOverlay.cs   # 인게임 상단 HUD·보스 바·무전 바·부유 텍스트(DODGE!)
```

---

## 7. 외부 자료 출처 및 라이선스

상세 라이선스 표기는 [CREDITS.md](CREDITS.md) 및 인게임 `[OPTIONS]` 화면에서도 확인할 수 있습니다.

- **BGM**: `"Mesmerizing Galaxy Loop"` — Kevin MacLeod ([incompetech.com](https://incompetech.com)), ISRC: `USUAN2300011`, **CC-BY 4.0**
- **Sprites / UI / SFX / Font**: Kenney Game Assets ([kenney.nl](https://kenney.nl) — Space Shooter Redux, UI Pack, Sci-Fi Sounds, Digital Audio, Impact Sounds), **CC0 1.0 Universal (Public Domain)**
- 본 저장소에는 개인정보, 비밀번호, API 키 및 재배포 불가 유료 에셋이 포함되어 있지 않습니다.
