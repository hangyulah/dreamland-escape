# Dreamland Escape (드림랜드 소아병동)

두 명이 서로 다른 곳(폐병원 / 폐놀이공원)에서 깨어나, 음성으로 단서를 설명해 주며 함께 탈출하는 2인 협동 공포 퍼즐 게임.

- Unity `6000.4.0f1`, Netcode for GameObjects 2.14, glTFast (VARCO 3D 모델 GLB)
- 장면은 **코드로 생성**한다. 손으로 장면을 고쳐도 다시 생성하면 덮어써진다.

## 프로젝트 열기
1. Unity Hub에서 `6000.4.0f1` 설치
2. 이 폴더를 프로젝트로 추가해서 열기 (처음엔 Library를 만드느라 오래 걸린다)
3. 메뉴 `Dreamland` 에서 장면 생성/빌드 (또는 아래 스크립트)

## 한 번에 돌리기 (에디터는 닫아 둘 것)
```powershell
powershell -File Tools\run-tests.ps1                      # scene, build, bots, shots
powershell -File Tools\run-tests.ps1 -Steps build,bots    # 일부만
powershell -File Tools\run-tests.ps1 -Steps uishots       # 화면이 있는 봇 + HUD 스크린샷
```
- 장면 생성: `DreamlandSetup.BuildAll` → `Assets/Scenes/Prototype.unity`
- 빌드: `DreamlandTools.BuildPlayer` → `Builds/Win/DreamlandEscape.exe`
- 봇 2대(`-bot=hospital`, `-bot=park`)가 전체 퍼즐을 자동으로 풀어 `[BOT] PASS/FAIL` 을 남긴다.

## 같이 플레이
1. 한 명이 `호스트 시작` (병원 쪽). 화면에 표시되는 IP를 상대에게 알려 준다.
2. 상대가 IP/포트(기본 7777)를 입력하고 `참가` (놀이공원 쪽).
3. 같은 네트워크가 아니면 Tailscale/ZeroTier 같은 가상 네트워크를 쓰거나 포트 포워딩이 필요하다.
4. 음성 채팅은 게임에 없다. 디스코드 등을 따로 켠다.

조작: 이동 WASD, 상호작용 `E`, 앉기 `C`, 소리 끄기 `M`.

## 구조
- `Assets/Editor/DreamlandSetup*.cs` — 맵 생성(병원, 2층, 공원, 소품, 아바타, 퍼즐 4·5, 피날레)
- `Assets/Scripts/` — 런타임 (`PuzzleManager`, 퍼즐/소품 컴포넌트, `GameAudio` 합성 사운드, `AutoBot`)
- `Assets/Models/Varco/` — VARCO 3D로 만든 GLB 모델 (텍스처는 용량 때문에 1024~2048px로 축소)

## 퍼즐 설계 원칙
- 단서는 **구역(Zone)과 퍼즐 단계**로 잠긴다. 엉뚱한 곳에서는 안 보이거나 미끼가 나온다.
- 위치 힌트는 좌표가 아니라 수수께끼 형태.
- 한쪽이 상대 쪽 지도/힌트를 들고 있고, 그걸 말로 설명해야 한다.
- 퍼즐마다 난이도가 오른다.
