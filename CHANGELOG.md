# Changelog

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
