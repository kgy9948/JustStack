# Changelog

## 1.6.0 (2027-01-02) — 복기 · 주문 모드 · 오늘의 판과 도전장 · Review, Orders mode, daily game and challenges
Windows 와 Android 에 함께 들어갑니다. 코인 · 산 물건 · 기록 · 다시 보기 · 설정은 그대로 이어집니다.
- **복기**: 다시 보기에서 '복기'를 누르면 조각마다 놓을 수 있던 자리를 실제 규칙으로 모두 놓아 보고, 훨씬 많이 지울 수 있었던 순간을 다섯 곳까지 짚어 줍니다. 어디에 놓으면 됐는지 보고, 그 자리에 놓아 보고, **그 순간부터 연습장에서 이어 둘** 수 있습니다
- **주문 모드**: 결 모아 지우기 · 한 수에 여러 칸 녹이기 · 울림 · 여러 줄 · 이어 지우기 가운데 두 장이 늘 놓여 있습니다. 정해진 조각 안에 해내면 점수와 기운을 받고, 놓치면 두 줄이 올라옵니다
- **오늘의 판**: 날짜마다 하나, PC 와 폰 어디서나 같은 규칙 · 같은 조각 차례입니다. 지난 두 주의 판도 언제든 할 수 있습니다
- **도전장**: 방금 한 판을 짧은 글(JS1-…)로 복사해 보내면 받은 사람이 똑같은 판에 도전합니다. 서버를 쓰지 않습니다
- **내 최고 기록과 나란히**: 가장 잘한 판을 옆에서 함께 돌리고 얼마나 앞섰는지 보여 줍니다 (모드 화면에서 켬)
- **잘못 내리기 막기 (Windows)**: 조각이 저절로 굳은 바로 뒤에 누른 '바로 내리기'가 다음 조각을 떨어뜨리지 않습니다. 설정에서 끌 수 있습니다
- **다시 보기에서 판 아래쪽이 막대에 가려지던 것을 고쳤습니다 (Windows)**
- **안전**: 망가지거나 손댄 다시 보기 파일은 열지 않고 거절합니다. Android 의 앱 안 업데이트는 릴리스에 적힌 확인 값(SHA-256)이 맞을 때만 설치합니다
- **Android 에서 키보드나 게임패드를 쓰면 화면 전체가 뿌옇게 밝아지던 것을 고쳤습니다**
- 새 도전과제 4개

---
On Windows and Android alike. Coins, items, records, replays and settings carry over.
- **Review**: press "Review" in a replay and the game tries every spot each piece could have reached, using the real rules, and picks up to five moments where you could have cleared far more. See where the piece belonged, try the drop, or **play on from that moment** in Practice
- **Orders mode**: two orders are always open, such as clearing cells of one grain, melting many cells in one move, causing an echo, clearing several lines at once or several times in a row. Finish one within its number of pieces for points and charge; miss one and two rows rise
- **Daily game**: one per date, with the same rules and piece order on PC and phone. The last two weeks stay playable
- **Challenges**: copy the game you just played as a short text (JS1-…), send it, and the other person plays the very same game. No server involved
- **Race my best game**: your best game runs beside you and shows how far ahead you are (turn it on in the mode screen)
- **Block accidental drops (Windows)**: a hard drop pressed right after a piece locked by itself no longer drops the next one. You can turn it off in Settings
- **Replays no longer hide the bottom rows behind the playback bar (Windows)**
- **Safety**: damaged or altered replay files are refused. On Android, in-app updates install only when the SHA-256 stated in the release matches
- **On Android the whole screen no longer turns pale when you use a keyboard or gamepad**
- Four new achievements

## 1.5.1 (2026-12-25) — 업데이트 고침 · Update fix
- 앱 안에서 업데이트하면 지금 쓰는 JustStack 이 그 자리에서 바뀝니다. 모든 사용자용으로 폴더를 직접 골라 설치했을 때 사용자 폴더에 하나 더 깔리고 쓰던 것은 옛 버전으로 남던 문제를 고쳤습니다 (PC)
- **Android 1.5.1**: 앱을 켜면 Google 의 'Android 개발자 확인' 제도를 알려 주는 안내가 나옵니다. 이번만 닫기 · 다음 업데이트까지 닫기 · 평생 보지 않기 중에서 고르고, 설정에서 다시 볼 수 있습니다

---
- Updating from inside the app now replaces the JustStack you use. If it was installed for all users in a folder of your choice, a second copy went into your user folder and the one in use stayed old (PC)
- **Android 1.5.1**: A notice about Google's Android developer verification appears when the app opens. Close it once, until the next update or for good; Settings can bring it back

## 1.5.0 (2026-12-25) — 새 이름 JustStack · New name: JustStack
- **StackNow 의 이름이 JustStack 으로 바뀌었습니다.** 설정과 기록은 그대로 이어집니다. 옛 명령 `stacknow` 도 계속 쓸 수 있습니다
- 아이콘 · 시작 애니메이션 · 강조 색을 새로 만들었습니다
- **업데이트한 뒤 다시 켜기** (설정): 업데이트가 끝나면 쓰던 상태로 다시 켤지 고릅니다 (Windows · Android)
- 코인 · 산 물건 · 기록 · 다시 보기는 그대로 이어집니다. 옛 이름의 판과도 규칙이 같으면 함께 둘 수 있습니다
- 기본 테마의 강조 색이 주황으로 바뀌어, 경고 색은 헷갈리지 않게 조금 더 붉은 분홍으로 바꿨습니다

---
- **StackNow is now JustStack.** Your settings and history carry over, and the old `stacknow` command keeps working
- New icon, start animation and accent colour
- **Reopen after an update** (Settings): choose whether the game comes back the way it was (Windows and Android)
- Coins, items, records and replays carry over, and you can still play with someone on the old name if the rules match
- The default themes now use an orange accent, so the warning colour moved to a pinker red to stay distinct

## 1.4.1 (2026-12-24) — Windows 도 함께: 어시스트 · 넓어진 상점 · 잡음 없는 음악 · Now on Windows too: assist, the bigger shop, clean music
1.4.0 베타(Android)에서 먼저 보인 것을 Windows 에도 넣고, 두 판을 같은 번호로 맞췄습니다.
- **어시스트 (Windows)**: 마우스나 터치 화면으로 판을 가리키면 지금 조각이 그곳에 가장 잘 맞는 자리가 보이고, 클릭하면 들어갑니다. 휠은 다른 자리, 가운데 단추는 돌리기, 오른쪽 단추는 홀드입니다. 처음에는 꺼져 있고 모드 화면에서 켭니다. 기록은 손으로 둔 판과 따로 남습니다
- **음악에서 들리던 긴 잡음을 없앴습니다 (Windows)**: '비 오는 창가'의 지지직거리는 소리를 물방울 소리로 바꾸고, 곡을 바꾸거나 끌 때 앞 곡이 남지 않게 했습니다. 소리 장치에 따라 음악이 조금 빠르게 나오던 것도 고치고, 곡마다 크기를 맞췄습니다
- **상점이 두 배 넘게 넓어졌습니다 (Windows)**: 배경 · 판 테두리 · 내려놓기 자취 · 숫자 · 칭호가 새로 생기고 블록 · 테마 · 음악 14곡 · 효과음 · 고스트 · 지우기 효과가 늘었습니다. 25% 싼 묶음 10개, 거르기와 차례 바꾸기, 색을 직접 고르는 '나만의 색'(NOWP1 코드로 나누기)도 있습니다. 새 도전과제 3개
- **코인 · 산 물건 · 기록 · 다시 보기 · 설정은 그대로 이어집니다**
- **빠르게 두 번 누른 클릭도 하나씩 다 받습니다 (Windows)**: 화면을 그리는 사이에 몰려 온 클릭 · 방향키가 하나로 합쳐지지 않습니다
- **Android**: 1.4.0 베타의 정식판입니다

---
- **Assist (Windows)**: point at the board with a mouse or a touch screen, see where the piece fits best at that spot, and click to put it there. The wheel shows other spots, the middle button rotates, the right button holds. It is off at first; turn it on in the mode screen. Assisted games keep their own records
- **The long noise in the music is gone (Windows)**: the hiss in "Rainy window" is now made of water drops, and the previous song no longer rings on when you switch or stop. Music no longer runs slightly fast on some sound devices, and all songs play at a similar volume
- **A much bigger shop (Windows)**: new backgrounds, board frames, drop trails, number styles and titles, plus more blocks, themes, sounds, ghosts, clear effects and 14 new songs. Ten sets are 25% off, you can filter and sort, and "My colors" lets you pick colors or share them with a NOWP1 code. Three new achievements
- **Your coins, items, records, replays and settings carry over**
- **Two quick clicks both count (Windows)**: clicks and arrow presses that arrive between two frames are no longer merged into one
- **Android**: the final version of the 1.4.0 beta

## 1.4.0 베타 (Android 먼저) — 터치 어시스트 · 새 단추 · 넓어진 상점 · Touch assist, new buttons, a bigger shop
- **터치 어시스트**: 밀지 않고 판을 톡 치면, 지금 조각이 그곳에 가장 잘 맞는 자리로 들어갑니다. 실제로 움직여 갈 수 있는 자리만 나오고(끼워 넣기 포함), 손을 떼면 바로 놓기와 한 번 더 짚어 놓기 가운데 고릅니다. 기록은 손으로 둔 판과 따로 남습니다
- **단추를 더 크게, 마음대로**: 기본 크기를 키우고 80 ~ 160% 로 조절합니다. 단추를 하나씩 끌어 옮기고 크기를 바꾸는 배치 화면이 생겼고, 세로 · 가로 · 태블릿마다 따로 저장됩니다. 진하기 · 왼손잡이 · 1.3 배치도 고를 수 있습니다
- **두 번 눌러야 바뀌던 문제를 고쳤습니다**: 모드 · 상대 · 탭을 바꾸면 한 번에 바뀌고, 빠르게 두 번 눌러도 둘 다 받습니다. '기록 지우기'의 확인 글이 안 보이던 것도 같은 문제였습니다. 새 화면이 흐린 채 멈춰 있다가 한 번 더 만져야 또렷해지던 것도 고쳤습니다
- **조작**: 손가락을 떼지 않고 옆 이동 단추로 미끄러뜨릴 수 있고, 시작을 세는 동안 누르고 있던 단추도 이어집니다. 조각이 저절로 굳은 바로 뒤의 '바로 내리기'가 다음 조각을 떨어뜨리지 않습니다. 화면 옆 단추를 눌러도 뒤로 가지 않습니다. 튕기기 감도가 생겼습니다
- **음악에서 들리던 긴 잡음을 없앴습니다**: '비 오는 창가'의 빗소리가 지지직거리는 소리로 이어졌습니다. 물방울 소리로 새로 만들고, 곡을 바꿀 때 앞 곡이 남지 않게 했습니다. 곡마다 다르던 크기도 맞췄습니다
- **상점 물건 44 → 164개**: 배경 · 판 테두리 · 내려놓기 자취 · 숫자 · 단추 모양 · 칭호가 새로 생기고, 테마 · 블록 · 음악 14곡 · 효과음이 늘었습니다. 어울리는 물건 묶음 10개는 25% 싸고, 거르기와 차례 바꾸기가 있습니다. '나만의 색' 테마는 색을 직접 고르거나 NOWP1 코드로 나눕니다. 코인과 산 물건은 그대로입니다
- **앱 안에서 업데이트**: 새 버전을 받아 확인하고 설치 창까지 바로 엽니다

---
- **Touch assist**: tap the board instead of swiping, and the piece goes into the best fit at that spot. Only spots the piece can really reach are offered, tucks included. Drop on release or on a second tap. Assisted games keep their own records
- **Bigger buttons, your way**: larger by default and adjustable from 80 to 160%. A new layout screen lets you drag and resize each button, saved separately for portrait, landscape and tablets. Opacity, left-handed and the 1.3 layout are options too
- **No more double taps**: modes, opponents and tabs change on the first tap, and two quick taps both count. The hidden confirmation on "Clear records" was the same bug. Screens no longer stay dimmed until you touch them again
- **Controls**: slide from one move button to the other without lifting; a button held during the countdown now counts. A hard drop right after a piece locks by itself no longer drops the next piece. Buttons at the screen edge no longer trigger Back. Flick sensitivity is adjustable
- **The long noise in the music is gone**: the rain in "Rainy window" turned into constant hiss. It now uses water drops, the previous song no longer rings on after a switch, and all songs play at a similar volume
- **Shop grows from 44 to 164 items**: new backgrounds, board frames, drop trails, number styles, button styles and titles, plus more themes, blocks, sounds and 14 new songs. Ten matching sets are 25% off, and you can filter and sort. "My colors" lets you pick colors or share them with a NOWP1 code. Your coins and items stay
- **Updates inside the app**: it downloads and checks the new version, then opens the installer

## 1.3.0 (2026-12-23) — 상점 · 도전과제 · 레벨 · Shop, achievements and levels
- **상점**: 게임을 하면 모이는 코인으로 블록 모양 · 색 테마 · 배경 음악 · 효과음(여덟 가지씩)과 고스트 · 줄 지우기 효과(여섯 가지씩)를 바꿉니다. 사기 전에 보고 들을 수 있습니다. 코인은 게임에서만 벌고 돈으로 살 수 없으며, 점수와 속도에는 영향이 없습니다
- **도전과제** 61개와 **레벨**: 코인을 받고, 코인으로 살 수 없는 물건 여섯 가지가 열립니다. 예전 기록도 그대로 쳐 줍니다
- 가진 것은 설정에서도 바로 바꿉니다. 색 테마는 모두 라이트 · 다크를 갖췄습니다
- 기록을 모두 지워도 코인 · 산 물건 · 달성한 도전과제는 남습니다

- **Shop**: spend coins you earn by playing on block styles, color themes, music and sound sets (eight of each), plus ghosts and clear effects (six of each). Preview or listen before you buy. Coins can't be bought with money, and nothing changes your score or speed
- **61 achievements** and **levels** pay out coins and unlock six items that coins can't buy. Your earlier records count
- Switch between the items you own in Settings too. Every color theme has a light and a dark version
- Clearing your records keeps your coins, items and completed achievements

## 1.2.0 (2026-12-22) — 조각 묶음 넷 · 사람과 대전 · 입력 지연 줄임 · Four piece sets, versus people, lower input lag
- **입력 지연을 크게 줄였습니다 (Windows)**: 다 그린 화면이 모니터에 나오기까지 3~4장씩 줄을 서던 것을 없애고, 키를 누르면 다음 주사를 기다리지 않고 바로 다시 그립니다. 키를 누른 뒤 모니터에 나오기까지 31 ms → 18 ms (중앙값, 144 Hz 에서 잰 값)
- **줄을 지울 때 멈추지 않습니다**: 다음 조각이 바로 나오고, 덩이가 녹는 동안 누른 이동도 사라지지 않습니다
- 한글 입력 상태에서 글자 키가 입력기로 가던 문제를 고쳤습니다
- **이동 · 소프트 드롭 속도를 소수점까지**: 설정에서 좌우 이동 속도(칸/초), 이동 반복 시작(ms), 소프트 드롭 속도(줄/초)를 슬라이더와 − + 로 0.1 씩. 끝까지 올리면 즉시
- **고정 모드 넷**: Stacks(2 · 3 · 4 · 5칸) · Ttacks(4칸만) · Ptacks(5칸만) · Htacks(2 · 3 · 4 · 5 · 6칸, 여섯 칸 60가지). 묶음마다 끝없이 · 줄 빨리 지우기 · 제한 시간 · 4와이드 · 버티기 · 대전 · 퍼즐 · 연습장이 따로 있고 기록도 따로 남습니다
- **사람과 대전**: 같은 네트워크의 방을 찾거나 주소로 들어갑니다. PC 와 폰끼리도 되고, PC 에서는 한 대로 둘이서도 할 수 있습니다. 봇 대전은 그대로 5단계
- Ttacks · Ptacks · Htacks 용 퍼즐 43개 추가 (모두 78개)
- **Android**: 튕기기를 손을 떼기 전에 알아채 더 빨리 반응합니다. 예전 다시 보기 파일도 그대로 열립니다

---
- **Much lower input lag (Windows)**: finished frames no longer wait in a queue of three or four, and a key press redraws at once instead of waiting for the next refresh. Key press to monitor went from 31 ms to 18 ms (median, measured at 144 Hz)
- **Clearing a line no longer pauses the game**: the next piece appears right away, and moves you make while a bond melts are kept
- Fixed letter keys going to the Korean input method instead of the game
- **Move and soft drop speed down to a decimal**: set sideways speed (cells/s), repeat delay (ms) and soft drop speed (rows/s) with sliders and − + buttons in 0.1 steps. All the way up is instant
- **Four piece sets**: Stacks (2 to 5 cells), Ttacks (4 only), Ptacks (5 only) and Htacks (2 to 6, with all sixty six-cell shapes). Each has its own Endless, Line Dash, Time Limit, 4-Wide, Hold Out, Versus, Puzzles and Practice, with separate records
- **Versus people**: find a room on your network or join by address. PC and phone can play each other, and two people can share one PC. Bots still come in five levels
- 43 new puzzles for Ttacks, Ptacks and Htacks (78 in all)
- **Android**: flicks register before you lift your finger. Older replay files still open

## 1.1.0 (2026-12-22) — 부팅 애니메이션 · Startup animation
- **앱을 켤 때 짧은 부팅 애니메이션**: 조각이 떨어져 그릇에 쏙 들어갑니다. 이어서 로고 자리에서 원이 열리며 바로 앱 화면이 나옵니다 (약 1.5초)
- **끄기**: 설정 › 화면 의 부팅 애니메이션 항목. 클릭하거나 키를 누르면 그때만 건너뜁니다. Windows 의 애니메이션 효과를 꺼 두었으면 나오지 않습니다
- **Android 앱**에도 같은 애니메이션과 끄기 스위치 (설정). 화면을 누르면 건너뜁니다

---
- **A short startup animation**: a piece falls and fits into the bowl, then a circle opens from the logo onto the app (about 1.5 s)
- **Turn it off** with the startup animation switch in Settings › Display. Click or press a key to skip it once. It does not play when animation effects are off in Windows
- **The Android app** has the same animation and switch (in Settings). Tap the screen to skip it

## 1.0.0 (2026-12-22) — 첫 판 · First release
- **결을 이어 녹이는 낙하 블록 퍼즐**: 전용 조각 12종과 12×22 판, 덩이 · 울림 · 기운 능력 세 가지 · 묵힌 조각과 덤 홀드 칸 · 갈라짐
- **모드 10가지**: 끝없이 · 줄 빨리 지우기 · 제한 시간 · 네 칸 이어 지우기(도전 · 연습) · 4칸 조각만(일곱 가지 또는 S · L 모양만) · 5칸 조각만(펜토미노 열여덟 가지) · 버티기 · 대전(컴퓨터 5단계) · 퍼즐 35개 · 연습장, 그리고 규칙 섞기
- **Android 판**: 밀기 · 단추 · 짚어 놓기 조작, 폰 전용 '손끝' 기믹(문지르기 · 흔들어 털기 · 두 손가락으로 가르기), 휙 기울이기, 결마다 다른 진동
- 배우기, 기록 · 통계 · 다시 보기(PC 와 폰이 같은 파일), 색약용 무늬, 번쩍임 줄이기, 라이트 / 다크 / 자동, 한국어 / English
- Windows 는 Setup.exe(설치) 또는 Portable.zip, Android 는 .apk 를 받으세요

---
- **A falling-block puzzle about joining and melting grain**: twelve pieces of its own on a 12×22 board, with bonds, echoes, three grain skills, aged pieces, extra hold slots and a rift that splits the board
- **Ten modes**: Endless, Line Dash, Time Limit, Four Wide (challenge and practice), Four-cell pieces (all seven, or just S and L), Five-cell pieces (all eighteen pentominoes), Hold Out, Versus (five computer levels), 35 puzzles and Practice, plus rules you can mix
- **Android version**: swipe, button or touch-and-drop controls, Fingertip moves that only exist on the phone (rub, shake, two-finger split), flick to tilt, and a different vibration for each grain
- Lessons, records, stats and replays (PC and phone share the same files), colour-blind patterns, reduced flashing, light/dark/auto themes, Korean and English
- On Windows, get Setup.exe or Portable.zip. On Android, get the .apk
