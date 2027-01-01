# JustStack

(옛 이름: StackNow · formerly StackNow)

**결을 이어 녹이는 낙하 블록 퍼즐 — Windows · Android. 전용 조각 · 전용 규칙 · 전용 기믹.**
**A falling-block puzzle about joining and melting grain — for Windows and Android, with its own pieces, rules and tricks.**

**[🌐 웹사이트 · Website](https://kgy9948.github.io/JustStack/)** · [다운로드 · Download](../../releases/latest)

줄만 지우는 게임이 아닙니다. 조각마다 **물결 · 나뭇결 · 돌결**이 있고, 같은 결을 열두 칸 넘게 이으면 '덩이'가 됩니다. 줄 하나로 덩이를 건드리면 덩이가 통째로 녹고, 위의 칸이 빈칸까지 메우며 내려앉아 저절로 또 지워집니다.

## 이 게임만의 규칙
| 규칙 | 내용 |
|---|---|
| **판 · 조각** | 가로 12 · 세로 22칸. 두 칸에서 다섯 칸까지 조각 12종이 한 가방에 하나씩 — 모두 48칸, 정확히 네 줄 |
| **결과 덩이** | 같은 결이 변으로 12칸 이상 이어지면 덩이. 지워지는 줄이 덩이를 지나면 덩이가 통째로 녹음 |
| **울림** | 녹은 세로줄은 헐거워져 빈칸까지 내려앉음. 새로 맞춰진 줄과 반 줄(6칸)이 저절로 지워지고 점수가 커짐 |
| **기운** | 지운 칸이 그 결의 기운이 됨. 18이면 한 번: 물결 **기울이기**(위 여섯 줄을 한쪽으로) · 나뭇결 **뿌리내리기**(조각 아래 빈칸 채우기) · 돌결 **짓누르기**(두 줄 파고들기) |
| **묵힌 조각 · 덤 칸** | 홀드에서 여덟 조각을 묵으면 모든 결과 이어지는 '온결'. 울림을 내거나 한 번에 12칸 넘게 녹이면 홀드 칸이 하나 더(최대 셋) |
| **갈라짐** | 36조각마다 판이 둘로 갈라져 12조각 동안 반 줄씩 따로 지워짐 |

다섯 가지가 서로 물려 있습니다. 결을 이으면 녹고, 녹으면 울리고, 울리면 홀드가 늘고, 늘어난 홀드에서 온결을 묵혀 더 큰 덩이를 잇습니다. 게임 안 **배우기**에서 규칙마다 작은 판으로 익힐 수 있습니다.

## 고정 모드와 모드
조각 묶음 넷 가운데 하나를 고르고, 그 안에서 아홉 모드를 합니다. 기록과 규칙은 묶음마다 따로입니다.

| 고정 모드 | 나오는 조각 |
|---|---|
| **Stacks** | 2 · 3 · 4 · 5칸, 고른 열두 가지 |
| **Ttacks** | 4칸 일곱 가지만 (S · L 모양만 고를 수도 있음) |
| **Ptacks** | 5칸 열여덟 가지만 (펜토미노) |
| **Htacks** | 2 · 3 · 4 · 5 · 6칸 — 기본 열두 가지에 여섯 칸 예순 가지를 여덟 개씩 섞음 |

- **끝없이** · **줄 빨리 지우기**(10 · 30 · 60줄) · **제한 시간**(1 · 2 · 5분) · **4와이드**(도전 · 연습) · **버티기**
- **주문** (1.6): 결 모아 지우기 · 한 수에 여러 칸 녹이기 · 울림 · 여러 줄 · 이어 지우기 주문 두 장이 늘 놓여 있습니다. 정해진 조각 안에 해내면 점수와 기운, 놓치면 두 줄이 올라옴
- **대전**: 유저(같은 네트워크의 방 찾기 · 주소로 들어가기 · 한 PC 에서 둘이, PC 와 폰끼리도) 또는 봇 5단계
- **퍼즐** 78개 · **연습장**(되돌리기 · 조각 고르기)
- **규칙 섞기**: 판 너비 8 · 12 · 16, 낙하 속도, 거울, 안 보이는 판, 흘러내림, 홀드 없음, 결 규칙 · 갈라짐 끄기

사람과 대전은 두 기기가 직접 이어집니다(TCP 47824, 방 찾기 UDP 47825). 중계 서버가 없어서 다른 집에 있는 사람과는 Tailscale 같은 VPN 이나 공유기 포트 열기가 필요합니다.

## 복기 · 오늘의 판 · 도전장 (1.6)
![복기](docs/img/review-light.png)
- **복기**: 다시 보기에서 조각마다 놓을 수 있던 모든 자리를 실제 규칙으로 놓아 보고, 한 줄 반 넘게 더 지울 수 있었는데 살리지 못한 때를 다섯 곳까지 짚어 줍니다. 그 자리에 놓아 보거나 그 순간부터 연습장에서 이어 둡니다. 300조각 한 판에 PC 로 1초 안팎이고, 따로 돌아서 화면은 멈추지 않습니다
- **오늘의 판**: 날짜로 규칙과 조각 차례가 정해져 PC 와 폰이 같습니다. 지난 두 주의 판도 할 수 있음
- **도전장**: 규칙 · 조각 차례 · 이길 기록을 담은 짧은 글(JS1-…). 복사해 보내면 받은 사람이 똑같은 판에 도전. 적힌 기록은 보낸 사람을 믿는 것이고, 서버로 확인하지 않습니다
- **내 최고 기록과 나란히**: 가장 잘한 판을 옆에서 함께 돌림

## Android 판에만 있는 것
- **조작 네 가지**: 밀기(끌면 따라오고, 톡 치면 회전, 튕기면 바로 내리기 · 홀드) · 단추 · 짚어 놓기(짚은 열로 바로 오고 떼면 떨어짐) · **터치 어시스트**(1.4 — 판을 톡 치면 그곳에 가장 잘 맞는 자리로. 실제로 갈 수 있는 자리만 나오고 기록은 따로)
- 단추 크기 80 ~ 160%, 단추마다 끌어 옮기고 크기를 바꾸는 배치 화면(세로 · 가로 · 태블릿 따로), 진하기, 왼손잡이
- **손끝** 규칙 — 칸을 60개 지울 때마다 하나씩 차는 폰 전용 힘
  - **문지르기**: 쌓인 칸을 꾹 눌러 끌면 지나간 칸이 그 결로 물듦(다섯 칸까지)
  - **흔들어 털기**: 폰을 흔들면 위 여섯 줄이 빈칸으로 내려앉음
  - **두 손가락으로 가르기**: 벌리면 판이 바로 갈라져 여덟 조각 동안 반 줄씩 지워짐
- 폰을 **휙 기울이면** 물결 기운을 그쪽으로 · 결마다 다른 **진동** · 세로 · 가로 · 태블릿 · 폴더블 화면

## PC 조작 (모두 바꿀 수 있음)
← → 이동 · ↓ 천천히 · Space 바로 내리기 · ↑ X 오른쪽 회전 · Z 왼쪽 회전 · A 180도 · C 홀드 · V 홀드 칸 · Q W E 기운 · Esc 일시정지 · R 길게 다시 시작 · F11 전체 화면 · F3 프레임. 게임패드(XInput)도 됩니다. 좌우 이동 속도 · 이동 반복 시작 · 소프트 드롭 속도는 설정에서 0.1 단위로.

**어시스트**(1.4.1, 처음에는 꺼짐): 모드 화면에서 켜면 마우스나 터치 화면으로만 둘 수 있습니다. 판을 가리키면 그곳에 가장 잘 맞는 자리가 보이고 클릭하면 들어갑니다. 휠 = 다른 자리, 가운데 단추 = 돌리기, 오른쪽 단추 = 홀드. 실제로 움직여 갈 수 있는 자리만 나오고 기록은 따로 남습니다. 사람과의 대전에서는 쓰지 않습니다.

## 상점과 도전과제
- 한 판을 마치거나 퍼즐 · 배우기 · 도전과제를 해내거나 레벨이 오르면 **코인**이 모입니다 (돈으로 살 수 없음)
- **물건 164개**: 블록 17 · 색 테마 20 · 배경 12 · 판 테두리 10 · 음악 22 · 효과음 16 · 고스트 13 · 지우기 효과 14 · 자취 9 · 숫자 7 · 칭호 15 · 화면 단추 9(Android). 사기 전에 미리 보고 들을 수 있고, 처음 것은 무료, 몇 가지는 도전과제나 레벨로만 열립니다. 겉모습과 소리만 바뀌고 점수 · 속도는 그대로입니다
- 어울리는 **묶음 10개**는 25% 싸고, '나만의 색' 테마는 색을 직접 고르거나 NOWP1 코드로 나눕니다
- **도전과제 68개**. 물건과 도전과제는 `src/shop.tsv` 한 파일에 있고 PC 와 Android 가 함께 씁니다

## 그 밖에
- 기록 · 통계 · **다시 보기**(배속 · 건너뛰기) — 폰과 PC 의 다시 보기 파일(.snr)은 같은 형식
- 색약용 진한 무늬 · 번쩍임과 흔들림 줄이기 · 라이트 / 다크 / 자동 · 한국어 / English
- 효과음과 음악은 녹음 파일 없이 그 자리에서 만듦. 음악은 곡마다 정한 음계 위에서 스스로 이어 가는 가락

## 성능 (직접 잰 값)
| Windows (RX 6800 · 144 Hz) | 1.1 까지 | 1.2 |
|---|---|---|
| 키를 누른 뒤 화면을 내보내기까지 (중앙값) | 4.7 ms | 1.0 ms |
| 키를 누른 뒤 모니터에 나오기까지 (중앙값 · 95%) | 31.2 · 34.4 ms | 18.4 · 21.6 ms |

약 115번씩 잰 값입니다. `JustStack.exe --lag 8 결과.txt` 로 다시 잴 수 있습니다(작은 창이 잠깐 뜹니다). 그리기 자체는 한 화면에 0.4 ms 안팎, 메모리는 PC 약 80 MB · Android 약 48 MB(에뮬레이터)입니다.

## 빌드
- Windows: .NET SDK 8 이상 → `dotnet build JustStack.csproj -c Release` (.NET Framework 4.8, Windows 10 · 11 에 기본 포함)
- 규칙 시험: `sh tests/run.sh`
- Android: `cd android && ./gradlew assembleRelease` (JDK 17 이상 · Android SDK 35). 배포 키(`android/signing/`)는 저장소에 없고, 없으면 debug 키로 서명
- 폰 엔진은 `testDebugUnitTest` 가 PC 엔진의 다시 보기 96개를 재생해 끝 상태까지 같은지, 네트워크 대전에서 양쪽 판이 같은지 확인합니다

---

JustStack isn't only about clearing lines. Every piece is **wave, wood or stone** grain, and twelve or more connected cells of one grain form a bond. Clear any line that crosses a bond and the whole bond melts; the cells above settle into the gaps and clear again by themselves.

**Rules of its own**: a 12×22 board; twelve pieces of two to five cells that add up to exactly four rows per bag; bonds and echoes; three grain skills (Tilt, Root, Crush); held pieces that age into omni grain; extra hold slots; and a rift that splits the board every 36 pieces.

**Four piece sets, nine modes each**: Stacks (2 to 5 cells), Ttacks (4 only), Ptacks (5 only, all eighteen pentominoes) and Htacks (2 to 6). Every set has Endless, Line Dash, Time Limit, 4-Wide, Hold Out, Orders (1.6), Versus, Puzzles and Practice, with its own records. Mix in board width, gravity, mirror, invisible board and more.

**Versus**: play a person or a bot (five levels). Devices connect directly over your network, PC and phone can play each other, and two people can share one PC. There is no relay server, so playing across networks needs a VPN such as Tailscale or an open port (TCP 47824).

**Orders** (1.6): two grain tasks are always open, each to be done within a set number of pieces. Finish one for points and charge; miss one and two rows rise.

**Review** (1.6): a replay tries every spot each piece could have reached and points out up to five moments where you could have cleared far more. Try the drop, or play on from that moment in Practice.

**Daily game and challenges** (1.6): the date decides the rules and the piece order, the same on PC and phone. Copy a game you played as a short text and a friend plays the very same one. There is no server, so the stated result rests on trust. You can also race your own best game side by side.

**Only on Android**: swipe, button, touch-and-drop or touch-assist controls (1.4: tap the board and the piece goes into the best fit it can really reach, with separate records), buttons you can resize and move, plus Fingertip power. Rub stacked cells to change their grain, shake the phone to settle the top rows, or spread two fingers to split the board. Flick the phone to tilt, and feel a different vibration for each grain.

**Assist on Windows** (1.4.1, off at first): point at the board with a mouse or a touch screen, see the best fit at that spot, and click to drop it there. The wheel shows other spots, the middle button rotates, the right button holds. Assisted games keep their own records.

**Shop**: 164 looks and sounds bought only with coins earned by playing, ten sets at 25% off, and 68 achievements. Nothing in it changes your score or speed.

**Also**: replays shared between phone and PC, rebindable keys and XInput gamepads, colour-blind patterns, reduced flashing, light/dark/auto themes, Korean and English. All sound is synthesized on the spot.

## 라이선스 · License
MIT ([LICENSE](LICENSE)). Windows 판은 SharpDX 4.2.0 (MIT) 를 씁니다 — [THIRD-PARTY.txt](THIRD-PARTY.txt)

NAMU.LABS · [X @daenamu_Labs](https://x.com/daenamu_Labs) · kgy9948@naver.com
