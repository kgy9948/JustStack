// tools/port_data.py 가 src/Core 에서 만듦 — 직접 고치지 말 것
package com.namulabs.stacknow.core

class Puzzle(val kind: String, val w: Int, val board: String, val pieces: String, val answer: String, val c1: Int = 0, val c2: Int = 0, val c3: Int = 0, val rift: Boolean = false, val set: SetKind = SetKind.Full) {
    fun config(i: Int) = Config(set = set, mode = Mode.Puzzle, index = i, width = w, gravity = Gravity.None, rift = false, grain = kind != "plain", previews = 6)
    fun apply(g: Game) { Setup.apply(g, board, pieces, c1, c2, c3, rift); g.begin() }
    companion object { fun solved(g: Game) = g.phase != Phase.Clearing && g.topRow() < 0 }
}
class Lesson(val title: String, val text: String, val pieces: String, val answer: String, val goalText: String, val goal: (Game) -> Boolean, val board: String = "", val c1: Int = 0, val c2: Int = 0, val c3: Int = 0, val age: Int = 0, val rift: Boolean = false, val grain: Boolean = true) {
    fun config(i: Int) = Config(mode = Mode.Lesson, index = i, gravity = Gravity.None, rift = false, grain = grain, previews = 5)
    fun apply(g: Game) { Setup.apply(g, board, pieces, c1, c2, c3, rift); if (age > 0) g.slots[0] = Slot(Setup.parse("Os"), age); g.begin() }
}
object Setup {
    fun parse(t: String) = Piece(if (t[0] == '#') t.substring(1, t.length - 1).toInt() else "23vIOTSZPQVU".indexOf(t[0]), " wts*o".indexOf(t.last()))
    fun apply(g: Game, board: String, pieces: String, c1: Int, c2: Int, c3: Int, rift: Boolean) { g.fixedQueue = true; g.hasPiece = false; g.queue.clear(); pieces.split(' ').forEach { g.queue.add(parse(it)) }; g.load(board); g.charge[1] = c1; g.charge[2] = c2; g.charge[3] = c3; g.riftOn = rift; g.riftCount = 99 }
}
object Data {
    val puzzles = arrayOf(
        Puzzle(kind = "plain", w = 6, board = "....../t....t", pieces = "Pt Qs", answer = "2.0 2.3"),
        Puzzle(kind = "plain", w = 6, board = "..t.ss/..s.ws", pieces = "2t Os", answer = "1.3 0.0"),
        Puzzle(kind = "bond", w = 8, board = "...s.sss/.s.s.sss", pieces = "Ts vs", answer = "0.0 1.4"),
        Puzzle(kind = "bond", w = 8, board = "s..sssss/....ssss", pieces = "Vs Os", answer = "0.3 0.1"),
        Puzzle(kind = "tilt", w = 6, board = "ss..../sww.w.", pieces = "Qs Os", answer = "1.2 <0.4", c1 = 18),
        Puzzle(kind = "tilt", w = 6, board = "..w.../.wwsw.", pieces = "2w Pw", answer = "0.0 <2.3", c1 = 18),
        Puzzle(kind = "root", w = 6, board = "..t.ss/.ttttt/.twwss", pieces = "St Iw", answer = "W0.0 0.0", c2 = 18),
        Puzzle(kind = "root", w = 8, board = "t.s.st../t.ssssss", pieces = "2s Vs", answer = "0.6 W0.1", c2 = 18),
        Puzzle(kind = "crush", w = 8, board = "..swtttt/.tssssss", pieces = "Sw 3t", answer = "0.0 C0.0", c3 = 18),
        Puzzle(kind = "crush", w = 6, board = "s.ww.w/ssws.w", pieces = "Us Ss", answer = "H1.0 C2.2", c3 = 18),
        Puzzle(kind = "plain", w = 6, board = "....../s...tw", pieces = "2w 3w Tt", answer = "0.2 0.3 2.0"),
        Puzzle(kind = "plain", w = 6, board = "ss.t.s/ww.ttt", pieces = "2t vw Is", answer = "1.2 1.4 0.0"),
        Puzzle(kind = "plain", w = 8, board = "....w..s/..wss..s", pieces = "Ow 2t It", answer = "0.5 0.0 0.0"),
        Puzzle(kind = "bond", w = 8, board = ".tt.t.tt/ttttt.t.", pieces = "2t Tt 3s", answer = "0.3 0.5 0.0"),
        Puzzle(kind = "bond", w = 8, board = "w..s..../s.s...ss", pieces = "Ps 2s Is", answer = "1.1 0.0 0.4"),
        Puzzle(kind = "bond", w = 8, board = "ttt..ww./ttt.wwts/.twwwwww", pieces = "Zt vt 3w", answer = "0.0 0.0 1.3"),
        Puzzle(kind = "rift", w = 12, board = "wswst.....ss/wwwwww.w..tt", pieces = "Us St Qs", answer = "1.10 0.5 1.8", rift = true),
        Puzzle(kind = "tilt", w = 8, board = ".ww...s./s.s...s./sts.t...", pieces = "Os 2s Ss", answer = "H1.3 >0.1 0.0", c1 = 18),
        Puzzle(kind = "tilt", w = 8, board = "..tt.s../t..t.ww.", pieces = "Qs Zs 3s", answer = "<0.4 0.2 1.7", c1 = 18),
        Puzzle(kind = "tilt", w = 8, board = "tww..t../ttwt.t..", pieces = "Vt Tt Is", answer = "<0.1 H0.4 0.5", c1 = 18),
        Puzzle(kind = "root", w = 6, board = "w.s.w./tws.s.", pieces = "Tw 2t 3s", answer = "2.0 1.3 W0.3", c2 = 18),
        Puzzle(kind = "root", w = 8, board = ".w.ts.tt/ww.wwttt", pieces = "Qw Sw Pw", answer = "W0.0 1.3 1.5", c2 = 18),
        Puzzle(kind = "crush", w = 6, board = ".wswst/wwwwwt/ww.wwt", pieces = "Vt Qw Pt", answer = "1.0 H2.3 C2.1", c3 = 18),
        Puzzle(kind = "crush", w = 6, board = "....tt/.t.sst/.t.sss", pieces = "Pt 2w Tt", answer = "1.3 1.0 C3.1", c3 = 18),
        Puzzle(kind = "plain", w = 6, board = "....../....../s..w../ss.wws", pieces = "Ts 3t Vt Pt", answer = "2.0 0.3 2.0 2.3"),
        Puzzle(kind = "plain", w = 6, board = "w.s.../ssst.w", pieces = "vw Zt Vs Pt", answer = "H1.1 0.3 1.4 1.0"),
        Puzzle(kind = "plain", w = 6, board = "w...../s..w.s/swww.s", pieces = "vw Iw 3s Qw", answer = "2.4 0.0 1.4 2.1"),
        Puzzle(kind = "bond", w = 8, board = "sssss..s/ss.ss..s", pieces = "Ow Pw Uw vs", answer = "0.0 0.2 0.0 1.5"),
        Puzzle(kind = "root", w = 6, board = ".tt.../ssss.w", pieces = "2t Ts Ot Is", answer = "0.0 1.0 0.4 W0.1", c2 = 18),
        Puzzle(kind = "root", w = 6, board = ".ssss./ttttt./ss.stt/sw.sss", pieces = "Tw Zt 2w Us", answer = "0.1 0.3 1.5 W2.0", c2 = 18),
        Puzzle(kind = "root", w = 6, board = "wss.w./www.ws", pieces = "Ow Vs vs 2s", answer = "0.0 1.3 1.2 W0.4", c2 = 18),
        Puzzle(kind = "crush", w = 6, board = "wtw.../wss.ws", pieces = "Ow vw St It", answer = "0.4 0.0 1.2 C0.0", c3 = 18),
        Puzzle(kind = "crush", w = 6, board = ".swwww/.wwsss/wwwt.t", pieces = "Qt 3w Tt vs", answer = "0.1 1.0 C2.3 1.0", c3 = 18),
        Puzzle(kind = "crush", w = 8, board = "ww..s.ww/.w..w.ww/....w.w./t.wws.ww", pieces = "Pw 3s Ow It", answer = "1.2 0.2 C0.4 <0.4", c3 = 18),
        Puzzle(kind = "plain", w = 6, board = "....../....../w..t../s..t..", pieces = "2t Os Pw Iw Qs", answer = "0.1 0.4 2.0 H0.3 0.0"),
        Puzzle(kind = "plain", w = 6, board = "....../s...../s.s..w", pieces = "St #12w", answer = "0.3 2.1", set = SetKind.Four),
        Puzzle(kind = "plain", w = 6, board = ".....t/.s..tt", pieces = "St #12t", answer = "0.2 2.0", set = SetKind.Four),
        Puzzle(kind = "tilt", w = 6, board = "...s../wwww../wwww.t", pieces = "#12w Iw", answer = "1.4 <0.2", c1 = 18, set = SetKind.Four),
        Puzzle(kind = "tilt", w = 6, board = "..w.../..tw.w", pieces = "Os #12s", answer = "0.0 >2.0", c1 = 18, set = SetKind.Four),
        Puzzle(kind = "crush", w = 8, board = "s.ttt.tt/t.tttttt", pieces = "Ow #13t", answer = "H1.5 C0.0", c3 = 18, set = SetKind.Four),
        Puzzle(kind = "crush", w = 8, board = "wwww.t.s/wwww.t.t", pieces = "Ts #12w", answer = "C2.5 3.3", c3 = 18, set = SetKind.Four),
        Puzzle(kind = "root", w = 6, board = "ww.t../ww.ttt", pieces = "#12w Tw", answer = "1.4 W0.1", c2 = 18, set = SetKind.Four),
        Puzzle(kind = "root", w = 8, board = "sst...ts/swws..tt/ttwwt.tt", pieces = "St #12t", answer = "1.1 W0.3", c2 = 18, set = SetKind.Four),
        Puzzle(kind = "bond", w = 8, board = "w.ww...t/wwwwww..", pieces = "Tw Iw", answer = "0.4 1.1", set = SetKind.Four),
        Puzzle(kind = "bond", w = 8, board = "sss.ssss/.sss.sss", pieces = "Ts #13s", answer = "0.0 1.3", set = SetKind.Four),
        Puzzle(kind = "plain", w = 6, board = "t...../ttwwt.", pieces = "Ts Iw #13t", answer = "H0.2 H2.0 2.3", set = SetKind.Four),
        Puzzle(kind = "plain", w = 6, board = "tt..../tsw.t.", pieces = "Iw #12s Tw", answer = "0.0 3.4 2.2", set = SetKind.Four),
        Puzzle(kind = "plain", w = 6, board = "...w../...t../.w.ttt", pieces = "#12t Ot #13t", answer = "2.0 0.4 2.0", set = SetKind.Four),
        Puzzle(kind = "plain", w = 6, board = "....ww/s...ws/s...ww", pieces = "Pw #24t", answer = "2.1 2.0", set = SetKind.Five),
        Puzzle(kind = "plain", w = 8, board = "st....../ss....ww", pieces = "Ps #24w", answer = "0.2 2.4", set = SetKind.Five),
        Puzzle(kind = "tilt", w = 6, board = "s..tt./s..sss", pieces = "#22s Us", answer = "0.1 <0.3", c1 = 18, set = SetKind.Five),
        Puzzle(kind = "tilt", w = 6, board = "t..tt./ttw.t.", pieces = "Vt #22t", answer = "0.0 <0.3", c1 = 18, set = SetKind.Five),
        Puzzle(kind = "crush", w = 6, board = "w...wt/ww.www/w..wws", pieces = "#15s Qw", answer = "C0.1 2.1", c3 = 18, set = SetKind.Five),
        Puzzle(kind = "crush", w = 6, board = "..sstt/..tsst", pieces = "#22s #14w", answer = "1.0 C0.0", c3 = 18, set = SetKind.Five),
        Puzzle(kind = "root", w = 8, board = "..t.t.ts/s.sswwtt/s.ssssst", pieces = "#22t Qs", answer = "2.3 W0.1", c2 = 18, set = SetKind.Five),
        Puzzle(kind = "root", w = 6, board = "tt.tt./ttttt.", pieces = "#16t #15w", answer = "3.0 W2.2", c2 = 18, set = SetKind.Five),
        Puzzle(kind = "bond", w = 8, board = "tt..t.ss/.t..t.tt", pieces = "#22t #24t", answer = "0.1 3.4", set = SetKind.Five),
        Puzzle(kind = "bond", w = 8, board = ".t...t.t/ttt..t.t", pieces = "Ut #16t", answer = "1.3 1.6", set = SetKind.Five),
        Puzzle(kind = "plain", w = 6, board = "..ttt./..tww./..tww.", pieces = "#15s #24t Ut", answer = "3.4 H1.0 2.0", set = SetKind.Five),
        Puzzle(kind = "plain", w = 6, board = "s.s.../sss.../sst.t.", pieces = "#24t Vw Qs", answer = "H1.3 H2.0 3.4", set = SetKind.Five),
        Puzzle(kind = "plain", w = 6, board = "t...../t.s...", pieces = "Ps #17w #21t", answer = "H0.2 0.0 2.3", set = SetKind.Five),
        Puzzle(kind = "rift", w = 12, board = ".....s.s...w/...sss.ss..s", pieces = "Ps Qs #18s", answer = "2.8 0.0 2.3", rift = true, set = SetKind.Five),
        Puzzle(kind = "rift", w = 12, board = "......ts...w/......tttttw", pieces = "#20w #21w #23w", answer = "2.7 0.5 0.9", rift = true, set = SetKind.Five),
        Puzzle(kind = "plain", w = 6, board = ".....s/s....s", pieces = "#29s vs", answer = "0.2 2.0", set = SetKind.Six),
        Puzzle(kind = "plain", w = 6, board = "tt...s/ws..ws", pieces = "#28t Qs", answer = "0.0 2.2", set = SetKind.Six),
        Puzzle(kind = "tilt", w = 6, board = "....wt/tw..t.", pieces = "Zt #83t", answer = "<0.2 1.3", c1 = 18, set = SetKind.Six),
        Puzzle(kind = "tilt", w = 6, board = "t.w.../t.ttw./t.ttt.", pieces = "Ps #51t", answer = "H1.1 <2.3", c1 = 18, set = SetKind.Six),
        Puzzle(kind = "crush", w = 8, board = "sst..www/swwwww.s", pieces = "3s #47s", answer = "HC2.3 0.3", c3 = 18, set = SetKind.Six),
        Puzzle(kind = "crush", w = 8, board = "st..tw.s/sss.ttss", pieces = "Pt #54t", answer = "C1.5 1.2", c3 = 18, set = SetKind.Six),
        Puzzle(kind = "root", w = 8, board = "tstt.wss/tt.wwwss", pieces = "#71t Zt", answer = "1.3 W0.0", c2 = 18, set = SetKind.Six),
        Puzzle(kind = "root", w = 6, board = "ttttss/ssss.w", pieces = "Zt #38t", answer = "0.0 W0.0", c2 = 18, set = SetKind.Six),
        Puzzle(kind = "bond", w = 8, board = "....tttt/ttt..tt.", pieces = "#78t It", answer = "0.0 0.4", set = SetKind.Six),
        Puzzle(kind = "bond", w = 8, board = "....s.../s...ssss", pieces = "2s #62s", answer = "0.2 0.0", set = SetKind.Six),
        Puzzle(kind = "plain", w = 6, board = "ssss../twwt.t", pieces = "#31w 3w #40w", answer = "0.0 H1.4 0.2", set = SetKind.Six),
        Puzzle(kind = "plain", w = 6, board = ".t..../.ttw../tttt..", pieces = "#49w Ts #52t", answer = "1.3 H1.0 2.3", set = SetKind.Six),
        Puzzle(kind = "plain", w = 6, board = "tt...w/ttt..t", pieces = "#31s #66s Qt", answer = "H3.3 H0.0 2.2", set = SetKind.Six),
        Puzzle(kind = "rift", w = 12, board = "tss.twwwt.s./ttw.wwwwt.ww", pieces = "Ut #74w #52w", answer = "H2.5 1.9 2.3", rift = true, set = SetKind.Six),
        Puzzle(kind = "rift", w = 12, board = "t.........../s..s.s......", pieces = "#64s 2w #33s", answer = "H0.1 H0.0 0.4", rift = true, set = SetKind.Six),
    )
    val lessons = arrayOf(
        Lesson(title = "옮기고 내리기", grain = false, text = "조각을 옮겨 빈자리에 놓고, 바로 내리기로 떨어뜨리세요. 흐린 그림자가 떨어질 자리입니다. 가로 열두 칸이 차면 줄이 지워집니다.", goalText = "줄 하나 지우기", board = "wtswts..wtsw", pieces = "2t Ow Tt", goal = { g -> g.lines >= 1 }, answer = "0.6"),
        Lesson(title = "돌려 넣기", grain = false, text = "양쪽 회전과 180도 회전이 있습니다. 벽이나 다른 조각에 걸리면 도는 쪽 옆 → 아래 → 위 순서로 살짝 밀려 들어갑니다.", goalText = "네 줄 한꺼번에 지우기", board = "wtswtswtsws./tswtswtswtw./swtswtswtst./wtswtswtsws.", pieces = "It It Ow", goal = { g -> g.maxLines >= 4 }, answer = "1.11"),
        Lesson(title = "결 잇기", text = "조각에는 물결 · 나뭇결 · 돌결이 있습니다. 같은 결이 맞닿아 열두 칸 이상 이어지면 '덩이'가 되고 둘레가 밝아집니다.", goalText = "덩이 만들기", board = "wwww......../wwwwt.......", pieces = "Ow Os Ow", goal = { g -> g.bondCount >= 1 }, answer = "0.4"),
        Lesson(title = "덩이 녹이기", text = "지워지는 줄이 덩이를 지나면 덩이가 통째로 녹아 사라집니다. 줄 하나로 훨씬 많이 지우고, 녹은 칸만큼 기운도 모입니다.", goalText = "덩이 녹이기", board = "wwwww......./wwwww......./wwwwwtstsst.", pieces = "2t 3s Ow", goal = { g -> g.dissolved >= 8 }, answer = "1.11"),
        Lesson(title = "울림", text = "덩이가 녹은 세로줄은 헐거워져 빈칸까지 메우며 내려앉습니다. 이때 새로 맞춰진 반 줄(여섯 칸)도 저절로 지워지는데, 이것이 울림입니다. 울리거나 한 번에 열두 칸 넘게 녹이면 덤 홀드 칸이 스물네 조각 동안 열립니다.", goalText = "울림 일으키기", board = "tsts......../wwww......../wwwwwwtstst./wwwwtt......", pieces = "2s 3t Os", goal = { g -> g.echoes >= 1 }, answer = "1.11"),
        Lesson(title = "물결 기운: 기울이기", text = "지워진 칸은 그 결의 기운이 됩니다. 열여덟이 모이면 능력을 씁니다. 물결은 위쪽 여섯 줄을 마지막으로 움직인 쪽으로 기울여 빈칸을 반대쪽에 모읍니다.", goalText = "기울인 뒤 세 줄 한꺼번에 지우기", c1 = 18, board = "wts.wtstwtst/stwtswt.stws/wtwt.stwtsts", pieces = "3t 3s Ow", goal = { g -> g.maxLines >= 3 }, answer = "<1.11"),
        Lesson(title = "나뭇결 기운: 뿌리내리기", text = "나뭇결은 채웁니다. 지금 조각이 놓일 때 바로 아래 빈칸으로 뿌리가 자라, 칸마다 네 칸까지 메웁니다. 다시 누르면 취소됩니다.", goalText = "뿌리로 메워 두 줄 지우기", c2 = 18, board = "wtst...swtst/tswtt.tstwts/wtsws.wtswtw", pieces = "3w Os Os", goal = { g -> g.lines >= 2 && g.skills > 0 }, answer = "W0.4"),
        Lesson(title = "돌결 기운: 짓누르기", text = "돌결은 부숩니다. 지금 조각이 놓일 때 두 줄 더 파고들며 걸리는 칸을 부수고 그 자리를 차지합니다. 덮인 빈칸을 다시 채울 때 쓰세요.", goalText = "짓눌러서 두 줄 지우기", c3 = 18, board = "wtstwt....../stwtstwts.wt/wtswtswtw.ts", pieces = "2w 2s Os", goal = { g -> g.lines >= 2 && g.skills > 0 }, answer = "C1.9"),
        Lesson(title = "묵힌 조각", text = "홀드에 넣어 둔 조각은 조각을 놓을 때마다 묵습니다. 여덟 번 묵으면 어떤 결과도 이어지는 '온결'이 됩니다. 오래 아낄수록 좋지만 그동안 칸을 못 씁니다. 지금 홀드의 네모는 한 번만 더 묵으면 됩니다.", goalText = "온결로 두 결을 이어 덩이 만들기", age = 7, board = "wwwww..tttt./wwwww..tttt.", pieces = "2s Tw Ts", goal = { g -> g.bondCount >= 1 || g.dissolved > 0 }, answer = "0.0 H0.5"),
        Lesson(title = "갈라짐", text = "판은 서른여섯 조각마다 가운데가 갈라집니다(여섯 조각 앞서 알림). 열두 조각 동안은 왼쪽 여섯 칸, 오른쪽 여섯 칸이 따로 지워지고 따로 내려앉습니다. 반 줄 둘이 한 줄입니다.", goalText = "양쪽 반 줄 모두 지우기", rift = true, board = "wtsw........", pieces = "2t Is 2w Tw", goal = { g -> g.halfLines >= 2 }, answer = "0.4 0.6 0.10"),
    )
}
