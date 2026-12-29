# DEV_CONTEXT — Aftertone 개발 기준서

본 문서는 **《세화관 : 잔향 (Aftertone)》**의 기술 환경, 폴더 구조, 협업 및 역할 분리 원칙, 품질 가드레일, 그리고 트러블슈팅 기록을 관리한다.

---

## 1. 고정 개발 환경

* **Unity Version:** `6000.0.85f1` (Unity 6)
* **Render Pipeline / Graphics API:** URP / DirectX 11
* **필수 패키지:** New Input System, Shader Graph, ProBuilder, Cinemachine, Timeline, TextMeshPro
* **UI 표준 폰트:** `Pretendard` SDF *(기본 `LiberationSans SDF` 사용 금지)*

---

## 2. 폴더 구조 원칙 (`Assets/`)

외부 에셋과 직접 제작·관리하는 프로젝트 자산을 물리적으로 분리해 저장소 위생을 유지한다.

```text
Assets/
├── _Project/
│   ├── Art/                 # 커스텀 머티리얼, 텍스처, 셰이더 그래프, 모델
│   ├── Audio/               # BGM, Ambience, SFX, Voice, Mixer
│   ├── Data/                # ScriptableObject (도구, 소모품, 단서, 설정)
│   ├── Fonts/               # Pretendard 원본 및 SDF 에셋
│   ├── Prefabs/             # Player, Tools, Ghosts, Environment, UI
│   ├── Scenes/              # 00_Title, 01_VerticalSlice, 02_MainFacility 등
│   ├── Scripts/
│   │   ├── Core/            # GameManager, Checkpoint, Sanity, AudioManager
│   │   ├── Player/          # 이동, 헤드밥, 상호작용 감지기
│   │   ├── Tools/           # ITool, 개별 도구, 소모품 인벤토리
│   │   ├── Rendering/       # 공유 RenderTexture, CCTV/렌즈 컨트롤러
│   │   ├── AI/              # 귀신 FSM, 시선/청각 감지기
│   │   ├── Environment/     # 문, 발전기, CCTV 콘솔, 공간 왜곡
│   │   ├── UI/              # 타이틀, 2단 일시정지, 다이제틱 스마트폰 UI
│   │   └── Editor/          # 에디터 전용 자동화·검수 도구 (#if UNITY_EDITOR)
│   └── Timelines/           # Timeline 에셋 및 시네마틱 시그널
└── ThirdParty/              # 무료·선별 외부 3D/PBR 에셋 (원본 구조 유지)