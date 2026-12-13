# 닦고 올라갑니다 · Wipe Up
## AI 사용 고지

개발 과정에서 OpenAI Codex를 사용해 Unity C# 코드와 셰이더 작성, 절차적 재질·효과음 구현, 오류 수정, README 작성에 도움을 받았습니다. 게임 플레이 중에는 생성형 AI를 호출하지 않습니다.

### AI Use Disclosure

OpenAI Codex assisted with writing Unity C# code and shaders, implementing procedural materials and sound effects, fixing bugs, and writing this README. The game does not call generative AI during gameplay.

**폐가의 작은 창문에서 고층 빌딩의 통유리까지.**

작업실에서 장비를 챙기고, 휴대전화로 의뢰를 받아 현장에 나가는 1인칭 창문 청소 시뮬레이션입니다.


![고층 발판에서 통유리 벽면에 거품을 뿌리는 모습](WipeUP/docs/screenshots/high-rise-spray.png)

![왼쪽은 오염이 남고 오른쪽은 집 안이 보이는 창문](WipeUP/docs/screenshots/window-before-after.png)
![작업실 컴퓨터의 장비 교체 화면](WipeUP/docs/screenshots/workshop-store.png)
![휴대전화의 작업 보수 영수증](WipeUP/docs/screenshots/phone-receipt.png)

## 플레이하기

Windows 빌드가 게시되면 [GitHub Releases](https://github.com/Bluedips/WipeUp/releases)의 **Assets**에서 게임 ZIP을 내려받을 수 있습니다.

1. ZIP 전체를 한 폴더에 압축 해제합니다.
2. 압축을 푼 폴더에서 `WipeUP.exe`를 실행합니다. 실행 파일과 `WipeUP_Data` 등 빌드에 포함된 파일은 같은 폴더에 둡니다.

## 게임 진행

- **작업실**에서 컴퓨터를 열어 장비를 교체하세요. 분사 폭이 더 넓은 작업용 분무기와 더 긴 스퀴지 날을 갖출 수 있습니다.
- **휴대전화**로 의뢰를 수락하세요. 명성이 오르면 폐가에서 주택, 중형 사무실, 통유리 고층 빌딩으로 작업 범위가 넓어집니다.
- 창문에 **거품을 뿌리고 스퀴지로 닦으세요**. 광택제를 뿌린 뒤 마른걸레로 마무리하면 닦은 부분으로 실내가 보이고, 광택을 마친 창은 반짝입니다.
- 모든 창문을 **95% 이상 청소**하면 휴대전화로 고객에게 전화해 작업을 마칠 수 있습니다. 기본금에 광택을 완료한 창문별 보너스가 더해집니다. 잔액, 명성, 장비는 기기에 저장됩니다.

## 조작법

| 조작 | 동작 |
| --- | --- |
| `WASD` / 마우스 | 이동 / 시점 |
| 왼쪽 버튼을 누른 채 움직이기 | 분사 또는 닦기 |
| `1`~`4` / 마우스 휠 | 거품분무기, 스퀴지, 광택 분무기, 마른걸레 선택 |
| 오른쪽 버튼 | 장비와 작업 방향을 시계 방향으로 45° 회전 |
| `E` | 작업실 컴퓨터 사용, 고층 빌딩 옥상에서 발판 승하차 |
| `Tab` | 휴대전화 열기 / 닫기 |
| `Esc` | 메뉴 닫기 또는 마우스 잠금 해제 |

빌딩 발판에서는 `W/S`로 승강하고 `A/D`로 좌우 이동합니다. 통유리 고층 빌딩에서 작업 면을 바꾸려면 옥상 높이까지 올라가 `E`로 내린 뒤, 원하는 면의 노란 탑승 지점까지 걸어가 `E`를 누릅니다.

## 소스에서 실행하기

- Unity **6000.6.12f1**에서 저장소 안의 `WipeUP` 폴더를 프로젝트로 엽니다.
- `Assets/Scenes/WindowPrototype.unity` 씬을 열고 **Play**를 누릅니다.

