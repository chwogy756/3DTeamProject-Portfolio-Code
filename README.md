# TeamProject · 담당 코드

3D 쿼터뷰 액션 로그라이트 팀 프로젝트에서 **제가 작성한 코드**와, 그 코드가 호출하는 팀 API 파일 일부를 모은 열람용 저장소입니다.
프로젝트 전체 설명과 플레이 화면은 포트폴리오 문서에 있습니다.

- 포트폴리오: (노션 공개 링크 추가 예정)
- 플레이 영상: (추가 예정)

| 항목 | 내용 |
| --- | --- |
| 개발 환경 | Unity 6000.0.68f1 · C# · URP · Input System · Cinemachine |
| 대상 플랫폼 | Windows 데스크톱 |
| 작업 기간 | 2026.10.12 – 2026.11.24 |
| 담당 | 몬스터 AI·소환, 전투 맵·월드 진행, 상점·결산, UI·HUD, 연출·사운드, 데이터·설정 저장 |

## 이 저장소에 대해

- 팀 저장소(비공개)의 `main` 브랜치 `13b98bc` 기준으로, Git 기록상 제가 70% 이상 작성한 파일만 원래 경로 그대로 옮겼습니다.
- 유료·외부 에셋, `.meta` 파일, Firebase 설정 파일은 포함하지 않았습니다. 팀원 코드는 아래 "연동 참조용 팀 파일" 8개만 포함했습니다.
- 그래서 이 저장소만으로는 Unity에서 실행되지 않습니다. 코드를 읽는 용도로 봐 주세요.
- 어떤 팀 API를 어떻게 썼는지는 포트폴리오의 "팀 기능 연동"에 정리했습니다.

## 폴더 안내

경로는 모두 `Assets/_Project/` 아래입니다.

| 폴더 | 내용 |
| --- | --- |
| `02.Scripts/Enemy` | 몬스터 상태(FSM), 이동·공격, 연속 공격 시퀀스, 소환과 오브젝트 풀 |
| `02.Scripts/World` | 월드 노드 그래프 생성, 맵 배정, 전투 구역·웨이브 진행, 포탈 |
| `02.Scripts/Economy` | 런 중 골드, 상점 재고·거래·실패 복구, 런 결산 |
| `02.Scripts/Progression` | 런 통계, 결산 결과, 스토리 해금 조건 |
| `02.Scripts/UI` | 전투 HUD, 피해 숫자, 월드맵, 상점, 메뉴·설정, 로비 스토리 화면 |
| `02.Scripts/Presentation` | 사운드 큐·재생, 카메라 흔들림, 사망 디졸브 Renderer Feature, 화면 효과 |
| `02.Scripts/Settings`, `Persistence` | 설정 서비스, `settings.json`·`story-unlocks.json` 로컬 저장 |
| `02.Scripts/GameFlow` | 일시정지, 난이도 초기화, 점수 세션 |
| `02.Scripts/_Data` | 난이도·스토리 JSON 로더와 정의 |
| `04.Art` | 전투 링, 월드맵 연결선, 사망 디졸브, 워프 화면 효과 셰이더 |

## 연동 참조용 팀 파일

제 코드가 호출하거나 구독하는 팀 API의 정의 파일입니다. 호출 관계를 확인할 수 있도록 함께 올린 파일이며, **제 작업이 아닙니다.** 괄호 안은 Git 기록상 제 작성 비율입니다.

| 파일 (`02.Scripts/`) | 작성 | 관련 API |
| --- | --- | --- |
| `Combat/CombatController.cs` | 팀원 (3%) | `TryStartSkill`. 몬스터용 진입점 `TryEnemyAttack`(681~707행)은 제가 추가 |
| `Skills/SkillLoadout.cs` | 팀원 (0%) | `TryGetAcquisitionSlot`, `TryAcquireSkill` |
| `Combat/CharacterStatus.cs` | 팀원 (10%) | `OnHealthChanged` |
| `Combat/CombatTarget.cs` | 팀원 (6%) | 피해 이벤트 |
| `Skills/SkillExecutionContext.cs` | 팀원 (0%) | `OnExecuted`, `OnImpact` |
| `Player/PlayerActor.cs` | 팀원 (10%) | `TryPlace` |
| `Persistence/LocalMetaProfileStoreProvider.cs` | 팀원 (22%) | `GetProfileDirectory` 분리는 제가 작업 |
| `Enemy/EnemyDefinition.cs` | 공동 작성 (63%) | 몬스터 정의 ScriptableObject |

## 외부 에셋 (저장소에 포함하지 않음)

Lil Pupinduy(몬스터 모델), VIVID_Arts(식생·배치물), GanzSe FREE Camping(상점 소품), Fantasy Spells Effects Pack(전투 효과), Medieval Fantasy SFX Bundle(사운드), Universal FX(포털 모델·효과)
