# SpireDuel AI 통합 모드

이 모듈은 이 포크의 `SpireAdvisor`와 Workshop의 `SpireDuel` 1.2.3을 연결해 같은 PC의 `-fastmp` 두 번째 클라이언트를 AI 상대로 만듭니다.

## 동작

- 호스트 창은 사람이 플레이합니다.
- AI 창에서는 캐릭터 선택을 수동으로 합니다.
- AI는 이후 자신의 맵, 보상, 상점, 휴식, 일반 이벤트와 전투를 자동 진행합니다.
- SpireDuel 팀 선택, 결투장 입장, 재대결 팀 선택은 의도적으로 수동입니다.
- 팀 선택과 `첨탑의 왕` 이벤트는 한국어로 표시됩니다.

## 빌드 및 실행

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build_duel_bridge.ps1
```

생성된 `dist\SpireAdvisor`와 `dist\SpireDuelAIBridge`를 게임의 `mods\` 아래에 각각 설치한 뒤 `dist\SpireDuelAIBridge\Run-SpireDuel-AI.cmd`를 실행합니다. SpireDuel은 Steam Workshop에서 구독·활성화해야 합니다.

게임 버전은 STS2 `0.115.0`, SpireDuel `1.2.5` 이상을 대상으로 합니다. 이 배포본은 SpireAdvisor `1.9.0`을 포함합니다.
