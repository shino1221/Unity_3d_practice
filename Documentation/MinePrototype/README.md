# 플레이어·스태미나 통합 안내

2026-11-15에 팀 저장소의 main 커밋 a0002133f5f97e307e841181ae344c1dc52eefbd와 로컬 MineSurvivalPrototype 코드를 통합했습니다. 팀의 광산 맵·아이템·배낭·UI를 유지하고, 이동·시점·공통 스태미나는 로컬 코드를 사용합니다.

## 실행

- Unity **6000.3.24f1**로 이 프로젝트를 엽니다. 팀이 합의한 엔진 버전에 맞춘 통합본입니다.
- 메인 씬: `Assets/Scenes/MinePrototype.unity`
- 이동·손전등 단독 검사 씬: `Assets/MineSurvival/Scenes/MovementTest.unity`
- Play 후 Game 화면을 클릭합니다. Esc는 일시정지/복귀, 왼쪽 Alt는 커서 전환입니다.
- Active Input Handling은 **Both**입니다. 키보드·마우스 버튼은 `Input.GetKey/GetKeyDown/GetKeyUp`, 마우스 이동량·휠·기존 UI 이벤트는 Input System을 사용합니다. GetAxis는 사용하지 않습니다.

## 조작

| 입력 | 동작 |
| --- | --- |
| WASD | 이동 |
| 마우스 이동 | 시점 회전 |
| 왼쪽 Shift | 달리기 |
| Space | 지면에서 점프 |
| 왼쪽 Ctrl 누르기 | 앉기. 낮은 천장에서는 놓아도 일어나지 않습니다. |
| F | 바라보는 아이템 획득. 거리 2.5m 이내, 벽 너머 획득 차단 |
| 마우스 휠 | 기본 소지품 3칸 선택 |
| 우클릭 | 선택한 손전등 켜기·끄기 |
| 왼쪽 Alt | 커서를 풀거나 탐사로 복귀. 배낭 UI가 열렸으면 닫기 |
| I / 가방 아이콘 클릭 | 배낭 열기·닫기 |
| 좌클릭 / 유지 | 장착한 곡괭이 휘두르기 / 반복 타격 |
| 아이템 드래그 | 슬롯 간 이동·교환, UI 밖에 놓으면 버리기 |
| X 2초 유지 | 선택 아이템 한 번 버리기. 놓으면 진행 취소 |
| Q 2초 유지 후 놓기 | 배낭을 앞으로 든 뒤 버리기 |
| 배낭을 든 상태에서 우클릭 | 배낭 버리기 취소. 같은 클릭으로 손전등이 바뀌지 않음 |
| Esc | PAUSE 메뉴 열기·닫기. 게임 창의 포커스를 잃으면 메뉴 열기 |

배낭을 열면 이동·시점·도구 입력을 막지만 시간과 스태미나 회복은 계속됩니다. PAUSE의 두 버튼은 게임 복귀와 종료를 처리합니다. 메뉴를 닫아도 배낭이 열려 있으면 이동 잠금은 유지됩니다. 던질 공간이 막혔으면 아이템을 버리지 않습니다. 버린 배낭은 내용물을 보존합니다.

## 코드 읽는 순서

1. `MineSurvival/Runtime/CapsulePlayerInput.cs`: 키 입력과 배낭·메뉴·행동 잠금의 입구입니다.
2. `MineSurvival/Runtime/CapsuleMovement.cs`: CharacterController를 이용해 이동·앉기·점프를 처리합니다. 스태미나 회복 시간도 여기서 한 번만 진행합니다.
3. `MineSurvival/Runtime/PlayerStamina.cs`: 모든 행동이 공유하는 잔량과 최대치를 관리합니다.
4. `MinePrototype/Runtime/Player.cs`: 팀 코드의 Player.Instance를 위 세 컴포넌트와 연결합니다. 자체 이동 계산은 하지 않습니다.
5. `MinePrototype/Runtime/Inventory.cs`, `Backpack.cs`, `Flashlight.cs`, `InventoryUI.cs`: 팀의 아이템 보관·버리기·손전등·UI를 처리합니다.

메인 씬에는 기존 Rigidbody 이동과 PlayerInput 이벤트를 제거했습니다. **이동 담당을 하나만 사용해야** 이중 이동이나 스태미나 중복 차감이 발생하지 않습니다. MovementTest의 FlashlightInteraction은 단독 시연용입니다. 인벤토리로 손전등을 관리하는 메인 Player에는 추가하지 않습니다.

## 수치와 수정 위치

| 수정할 내용 | 위치 / 현재 값 |
| --- | --- |
| 걷기·달리기·점프·앉기 | Player의 CapsuleMovement Inspector |
| 시점 감도 | 플레이어 자식 카메라의 FirstPersonLook |
| 충돌 크기 | Player의 CharacterController |
| 획득·던지기 거리 | Player의 Inventory |
| 손·착용 배낭·던질 배낭 위치 | Inventory에 연결된 Transform |
| 스태미나 | Player의 PlayerStamina |
| 최대 스태미나 | 100 |
| 달리기 / 점프 | 초당 8 / 실제 점프 1회당 10 |
| 회복 | 마지막 소모 뒤 3초 대기, 초당 10 |
| 곡괭이 / 삽 비용 | PlayerStamina.PickaxeCost 12 / ShovelCost 6 |
| 곡괭이 반복 간격 | Pickaxe 프리팹 → Swing Interval |
| 낙석 / 거점 | 최대치 20 감소 / 거점에서 최대치 초당 1 복구 |

잔량 부족으로 달리기가 중단되면 Shift를 놓았다가 다시 눌러야 합니다. 잔량 0은 사망이 아니며, **최대치 0**일 때 사망합니다. 최대치 감소 시 현재 잔량은 새 최대치를 넘는 부분만 줄이고, 최대치 복구는 초기 최대치까지만 허용합니다.

## 다른 담당자가 연결할 부분

| 담당 기능 | 연결 방법 |
| --- | --- |
| 곡괭이·삽 | 곡괭이는 타격마다 공용 스태미나를 사용합니다. 삽 사용 시에도 Controls.CanUseTools와 Stamina.TryConsume(비용)을 확인합니다. |
| 낙석 | 실제 피격 한 번당 Stamina.ReduceMaximum(PlayerStamina.RockfallDamage) |
| 거점 회복 | 복구된 거점 안이면 Stamina.SetInBase(true), 모든 거점에서 벗어나면 false |
| 구조·치료 | 시작 시 Controls.SetActionInProgress(true), 완료·취소 시 false. 이동·시점·장비 변경은 차단하고 앉기는 허용 |
| 메뉴 | CapsulePlayerInput이 일시정지 상태를 관리하고 PauseMenu가 화면을 갱신합니다. |
| 스태미나 HUD | Stamina.Current, Maximum, Normalized 읽기 |
| 사망·게임 종료 | Stamina.Died 이벤트에 종료 처리 연결 |

Recover()를 장비나 UI에서 또 호출하지 않습니다. 구조·치료의 진행 시간, 행동 취소와 초기화, 도구 타격, 낙석 충돌, 거점 범위와 복구 여부, 사망 화면 자체는 각 기능 담당 구현이 필요합니다.

## 통합 범위와 남은 차이

- 인벤토리는 **기본 3칸 + 배낭 3칸**입니다. 배낭 슬롯의 UI와 실제 저장 공간이 같은 수로 동작합니다.
- 선로의 바위는 체력 15입니다. 곡괭이 일반 타격은 피해 1, X 타격은 피해 2이며 X를 맞히면 위치가 바뀝니다.
- 메인 씬의 손전등은 기존처럼 아이템을 주워 선택 슬롯에 들어야 사용합니다. 시작 시 기본 지급, 배터리, 왼손 손전등과 오른손 도구 동시 사용은 이번 통합에 포함되지 않았습니다.
- 깊이 시스템과 PDA는 추가하지 않았습니다.
- 원본 로컬 프로젝트는 별도 폴더에 보존했습니다. 이후 공동 개발은 이 통합 프로젝트를 기준으로 진행하면 됩니다.

## 검증

2026-11-15, Unity 6000.3.24f1에서 **EditMode 21/21, PlayMode 21/21** 통과했습니다. Windows 64비트 빌드도 성공했습니다. 실행 파일 시작 검사와 파일 보존 검사 결과는 `Verification.txt`에 기록합니다.

MineSurvival/Tests는 기존 이동·충돌·앉기·입력 잠금·스태미나 회귀 검사입니다. MinePrototype/Tests/PlayMode/PlayerIntegrationTests.cs의 9개 검사는 메인 맵을 직접 열어 단일 이동 담당, 획득 거리·벽 차단, 슬롯 이동, 배낭 내용물 보존, 입력 잠금·취소·창 전환을 확인합니다. 두 씬의 컴포넌트 연결과 에셋 GUID 중복 없음도 확인했습니다.

씬·프리팹의 누락 스크립트, URP 설정의 누락 타입, 머티리얼 셰이더를 검사하고 Direct3D11로 메인 맵을 렌더링해 확인했습니다. 배치 에디터는 실제 커서를 잠글 수 없어 통합 검사에서 OS 커서 상태 읽기만 대체했습니다. 실제 키보드·마우스의 손맛과 UI 클릭은 수동 플레이 검증이 남아 있습니다. 빌드 중 선택 패키지의 라이선스 조회 경고가 기록되었지만 검사 및 빌드는 성공했습니다.

작업 브랜치: compat/unity-6000.3.24f1. 원격 main은 변경하지 않았습니다. 실행 파일은 Builds/Integrated/ABYSS_RESCUE.exe이며, Git에 포함하지 않는 로컬 빌드입니다.

씬의 연결은 이미 저장되어 있습니다. 편집기 메뉴 ABYSS RESCUE/Apply player and stamina integration은 이전 팀 씬에 같은 연결을 다시 적용할 때만 사용합니다.

## 6000.3.24f1로 이전한 내용

기존 6000.6 통합 프로젝트를 복사한 뒤 이 폴더에서만 작업했습니다. 기존 `Unity_3d_practice`와 최초 로컬 `MineSurvivalPrototype`은 보존했습니다. 이후 팀 작업에는 이 폴더의 Assets, Packages, ProjectSettings를 함께 사용합니다. ProjectVersion.txt만 변경하면 패키지와 저장 형식의 차이가 남습니다.

| 패키지 | 이전 버전 | 현재 버전 |
| --- | --- | --- |
| Universal RP | 17.6.0 | 17.3.0 |
| uGUI / TextMeshPro | 2.6.0 | 2.0.0 |
| Timeline | 6.6.0 | 1.8.13 |
| Animation Rigging | 6.6.0 | 1.4.1 |
| Test Framework | 1.8.0 | 1.6.0 |

Input System 1.20.0 등 공통 호환 패키지는 유지했습니다. 6000.6 전용 내장 모듈 참조는 6000.3 구성에 맞췄습니다. 패키지 목록과 잠금 파일을 함께 저장했습니다.

- URP 전역 설정을 6000.3에서 읽을 수 있는 리소스 형식으로 교체했습니다. 기존 에셋 GUID와 리플렉션 프로브 회전 설정은 유지했습니다.
- Physics 레이어 충돌 행렬은 기존 비트 값을 유지하고 저장 형식만 바꿨습니다. 새 버전의 매핑 형식을 그대로 두면 바닥·벽 충돌이 적용되지 않아 달리기·점프도 실패했습니다. 수정 후 전체 PlayMode 검사를 통과했습니다.
- Unity가 씬·렌더 설정을 해당 버전 형식으로 다시 저장했습니다. 동적 한글 폰트는 같은 원본 TTF를 유지하며 필요한 글자를 실행 중 생성합니다.
- 세 씬의 위치·회전·크기와 UI 배치를 비교했고, 실행 스크립트는 통합본과 동일합니다. 엔진 차이에 따른 모든 화면 효과의 픽셀 단위 동일성이나 성능은 비교하지 않았습니다.

확인한 공식 문서: [Layer-based collision detection](https://docs.unity3d.com/6000.3/Documentation/Manual/LayerBasedCollision.html), [Physics settings](https://docs.unity3d.com/6000.3/Documentation/Manual/class-PhysicsManager.html). 레이어 충돌 행렬의 의미를 확인했고, 실제 저장 형식과 수정 결과는 두 프로젝트 파일 및 PlayMode 결과로 검증했습니다.


## 생존자 구출

- `map-1` 1명, `map-2` 2명, `map-3` 2명에 `Survivor`를 연결했습니다. 몸 중심 2.5m 이내이며 벽에 가리지 않으면 `E를 2초간 눌러 구출` 안내가 표시됩니다.
- E를 연속 2초 유지하면 기존 암전 패널을 재사용해 잠시 어두워지고 생존자와 소지 도구가 사라집니다. 키 해제·거리 이탈·메뉴/인벤토리 전환 시 유지 시간이 초기화됩니다.
- `RescueController`는 첫 구출부터 상단에 `구출한 생존자 1/5`를 표시합니다. 같은 플레이어와 HUD가 게이트를 이동하므로 인원과 구출된 생존자의 상태가 유지됩니다. 새 게임을 시작하면 초기화됩니다.
- 안내·인원 패널은 `MapGameplay.prefab/HUD`에서 편집합니다. `Player/RescueController`의 유지 시간·암전 시간, 각 생존자의 SphereCollider 반경을 인스펙터에서 변경할 수 있습니다.

## 낙석 브랜치 통합

`codex/rockfall-feature`의 `5f1a72a`에서 낙석 코드·뾰족 메시·배치 도구를 가져왔습니다.

- `RockfallHazard`: 접근 → 노란 바닥 경고 0.8초 → 초기 속도 7m/s로 낙하 → 실제 충돌 시 최대 스태미나 20 감소. 한 낙석이 중복 피해를 주지 않습니다.
- `DamageFeedback`: 피격 시 저장된 0.42초 충격음과 0.9초 붉은 가장자리 효과를 재생합니다. UI·텍스처·음원을 게임 시작 시 생성하지 않습니다.
- `RockfallEncounter.prefab`: 낙석과 바닥 경고의 재사용 프리팹입니다. 각 씬의 `Rockfall Encounters`에서 위치를 바꿀 수 있습니다. 발동 거리·경고 시간·낙하 속도는 낙석 컴포넌트에서 변경합니다. 통합 맵에서는 `Trigger Origin`이 바닥 기준 감지 위치를 유지하고, 낙석 본체는 실제 천장에 맞춥니다. 기준점을 비우면 원본처럼 낙석 본체의 위치를 사용합니다.
- 배치: `MinePrototype` 3개, `map-1` 3개, `map-2` 1개, `map-3` 2개, `gate` 1개. 시작 위치와 떨어뜨려 배치하고, 통로의 서 있을 공간·낙석 전체 부피의 천장 여유·경고 간격을 확인했습니다.
- 피격 UI·음원은 `DamageVignette.prefab`, `UI/DamageVignette.png`, `Audio/RockfallImpact.wav`에 저장합니다. `MapGameplay`의 플레이어와 원래 테스트 씬의 플레이어에 같은 피격 컴포넌트를 연결했습니다.
- 에디터 메뉴 `ABYSS RESCUE/Install Rockfall Encounters`는 원래 `MinePrototype` 씬의 배치를 설치·갱신합니다. 통합 맵은 저장된 낙석 프리팹을 사용합니다.

검증: CharacterController 실제 피격, 회피 시 무피해, 최대치 20 감소와 중복 피해 방지, 경고 중 일시정지, 지형 차폐, 네 통합 맵의 실제 피격 및 피격 UI 연결을 PlayMode 테스트로 검사합니다.

## 게이트 간 이동

`gate ↔ map-1 ↔ map-2 ↔ map-3` 순서입니다. Down Gate에 접촉하면 즉시 다음 맵의 Up Gate 앞으로, Up Gate에서는 이전 맵의 Down Gate 앞으로 이동합니다. 도착 지점은 감지 영역 바깥이며, 겹치더라도 영역을 나가기 전에는 돌아가지 않습니다.

- `SceneGate`: 각 게이트 자식 `Gate Trigger`에 붙습니다. 목적지 씬과 Up/Down 구분을 Inspector에서 확인합니다. 형제 `Arrival`의 위치·Y 회전으로 도착 위치와 방향을 지정합니다.
- `GateTravel`: `MapGameplay` 루트에 붙습니다. 기존 플레이어·소지품·HUD를 그대로 옮기고 새 맵의 기본 플레이어 묶음은 제거합니다. 슬롯·배낭 내용·손전등·스태미나·앉기·열린 가방을 초기화하지 않습니다. 이동 중에는 조작·플레이어 충돌을 잠시 막고, 프리팹에 저장한 `Travel Fade`를 0.3초 동안 어둡게 한 뒤 다시 밝힙니다.
- 방문한 씬은 언로드하지 않고 환경 루트만 끕니다. 재방문 시 획득·버리기·바위 파괴·기지 수리 상태를 유지하며, 비활성 맵의 렌더링·물리·스크립트 실행은 멈춥니다. 대신 방문한 맵의 에셋과 객체가 메모리에 남습니다. 실행을 종료한 뒤까지 유지하는 저장 기능은 아닙니다.
- map-2의 포자 효과는 씬 환경에 두고 이동하는 플레이어 카메라를 참조합니다. 환경음은 씬이 다시 활성화될 때 반복 재생을 재개합니다.

이동 검사: 게이트까지 실제로 걸어 들어갈 때 즉시 전환되는지, 양방향 6개 연결, 도착 후 재이동 방지, 플레이어·아이템 객체 보존, 켜진 손전등·열린 가방·스태미나·앉기 보존, 재방문 시 바위 파괴·기지 수리 보존을 PlayMode에서 확인합니다. 변경 전 씬·프리팹·관련 스크립트는 로컬 `Logs/GateTravel-restore`에 보관합니다.

검증(2026-12-09): EditMode 21개와 PlayMode 30개 통과. 회전한 게이트의 도착 잠금 수정 후에는 게이트 관련 4개를 다시 실행해 모두 통과했으며, 6개 연결·도착 바닥·실제 캡슐 비겹침·암전 참조·빌드 씬 순서도 검사했습니다.

접촉 방식 변경: 1초 대기와 접촉 타이머 코루틴을 제거했습니다. 접촉 즉시 암전을 시작하며, 잠시 메뉴·행동으로 막혔다가 조작이 풀려도 접촉 중이면 이동합니다. gate 원래 시작 위치에서 직접 걸어서 진입하는 검사와 기존 게이트 왕복·상태 보존 검사도 통과했습니다.

## 삽과 흙더미

- `Ground_Mound_A~E` 프리팹은 `BreakableSoil : BreakableDebris`를 사용합니다. 기본 체력 4, 삽 피해 1로 네 번 명중하면 흙더미 전체가 사라집니다. 흙에는 X 약점 표시가 없습니다. 현재 map-1의 10개, map-2의 5개에 적용됩니다.
- `Shovel : MiningTool : Item`은 좌클릭으로 파기 동작을 반복합니다. 간격은 Inspector의 `Swing Interval`에서 바꿉니다. 삽은 흙만, `Pickaxe`는 바위만 타격합니다. 기존 곡괭이의 X 약점 배율·재배치는 유지합니다.
- `MiningTool`은 기존 곡괭이의 입력 구독·반복 간격·애니메이션·거리 레이캐스트·메뉴 중단을 공유합니다. 대상 종류와 장착 자세·스태미나 비용은 도구별 클래스가 정합니다. 삽은 한 번 사용에 스태미나 6, 곡괭이는 기존처럼 12를 소모합니다. 헛스윙이나 맞지 않는 재질을 때려도 사용 비용은 듭니다.
- `Shovel.prefab`은 기존 MiningTools 삽 모델과 저장된 `ShovelDig.anim`, 획득 외곽선, 인벤토리 아이콘을 사용합니다. gate/map-1/map-2/map-3의 시작 위치 근처에 각각 한 개 배치했습니다. 기존 장식용 삽은 그대로입니다.
- 변경 전 도구 코드·씬·흙 프리팹은 로컬 `Logs/Shovel-restore`에 보관합니다.

삽 통합 검증(2026-12-09): PlayMode 34개 모두 통과. 흙 4회 제거, 연속 파기, 잘못된 도구 차단, 기존 바위 X 약점·재배치, 메뉴 중단, 슬롯 교체 시 자세 복원, 스태미나 부족, 벽·거리 차단 및 기존 기능 회귀를 검사했습니다. 흙 프리팹 5종·씬 흙더미 15개·각 맵 삽 1개·기존 곡괭이 설정 연결도 확인했습니다.

삽 표시 개선: 장착 배율을 0.8에서 1.2로 변경했습니다. 인벤토리 아이콘은 손전등과 같은 투명 배경·흰 실루엣의 64×64 PNG이며, 벡터 원본은 ShovelIcon.svg입니다. 미저장 씬을 유지한 채 미리보기에서 화면 내 표시와 Sprite 참조를 확인했습니다.
