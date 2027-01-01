// 메뉴 화면들: 홈 · 모드 · 퍼즐 · 배우기 · 기록 · 도움말 · 설정 · 처음 설정
package com.namulabs.stacknow

import android.view.KeyEvent
import android.view.MotionEvent
import com.namulabs.stacknow.core.*
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale
import kotlin.math.*

abstract class Screen(val a: App) {
    val g get() = a.g; val k get() = a.skin; val u get() = a.ui
    abstract fun draw(dt: Float); open fun back(): Boolean = false; open fun touch(e: MotionEvent) = false; open fun key(k: Int, down: Boolean) = false; open fun blur() {}; open fun leave() {}; open fun shaken() {}; open fun flicked(dir: Int) {}; open fun resized() {}
    /** 저절로 움직이는 화면인가 (아니면 만질 때만 다시 그림) */
    open val animating get() = a.ui.moving
    /** 화면 방향을 고정하는가 (게임 중) */
    open val fixed get() = false
    protected val full get() = g.w - g.left - g.right - 36; protected val cw get() = min(full, 640f)
    /** 넓은 화면에서는 한 줄짜리 내용을 가운데로 */
    protected open val x0 get() = g.left + 18 + (full - cw) / 2; protected val top get() = g.top + 72
    protected fun title(s: String, sub: String? = null) { val l = min(x0, g.left + 18); if (u.button("back", l - 6, g.top + 12, 46f, 46f, "‹", 0, 24f)) back(); g.fit(T(s), l + 50, g.top + (if (sub == null) 36 else 27), 22f, g.w - l - 68, k.text, Al.L, 800); if (sub != null) g.fit(T(sub), l + 50, g.top + 50, 12.5f, g.w - l - 68, k.sub) }
}

/** 배우기: PC 와 같은 10개 + 폰에서만 되는 손끝 3개 */
object Lessons {
    val phone = listOf(
        Lesson(title = "손끝: 문지르기", text = "손끝은 폰에서만 쓰는 힘입니다. 쌓인 칸을 꾹 누르고 있다가 진동이 오면 옆 칸으로 끄세요. 지나간 칸이 처음 칸의 결로 물듭니다(다섯 칸까지). 그동안 조각은 멈춥니다.", goalText = "문질러서 덩이 만들기", board = "wwwwtttsss../wwwwttts....", pieces = "2w 2w Ow Tt", answer = "", goal = { g -> g.bondCount >= 1 && g.skills > 0 }),
        Lesson(title = "손끝: 흔들어 털기", text = "폰을 짧게 흔들면(또는 '털기') 위쪽 여섯 줄의 칸이 빈칸으로 내려앉습니다. 찬 줄은 다음 조각을 놓을 때 지워집니다.", goalText = "털어서 줄 지우기", board = "...s....t.../wts.wtsw.sts", pieces = "2w 2t Ow Os", answer = "", goal = { g -> g.lines >= 1 && g.skills > 0 }),
        Lesson(title = "손끝: 두 손가락으로 가르기", text = "두 손가락을 판에 대고 벌리면(또는 '가르기') 판이 바로 갈라져 여덟 조각 동안 반 줄씩 지워집니다. 손끝은 칸을 60개 지울 때마다 하나 찹니다.", goalText = "갈라서 반 줄 지우기", board = "wwttss....../wtstws......", pieces = "2w 2t Ow Os", answer = "", goal = { g -> g.halfLines >= 2 && g.skills > 0 }),
    )
    val all = Data.lessons.toList() + phone
}
fun Lesson.phoneConfig(i: Int) = config(i).apply { touch = i >= Data.lessons.size }

object Menu {
    val modes = listOf(Mode.Endless, Mode.Sprint, Mode.Timed, Mode.Four, Mode.Survive, Mode.Orders, Mode.Versus, Mode.Puzzle, Mode.Practice)
    /** 고정 모드: 조각 묶음 넷. 여덟 모드와 기록이 묶음마다 따로 */
    val fams = listOf(SetKind.Full, SetKind.Four, SetKind.Five, SetKind.Six); val famSub = listOf("2 ~ 5칸 조각", "4칸 조각만", "5칸 조각만 (펜토미노)", "2 ~ 6칸 조각"); val famIcon = intArrayOf(8, 12, 22, 66)
    fun famOf(s: SetKind) = when (s) { SetKind.Zig -> SetKind.Four; SetKind.Small, SetKind.Big -> SetKind.Full; else -> s }
    fun famName(s: SetKind) = when (famOf(s)) { SetKind.Four -> "Ttacks"; SetKind.Five -> "Ptacks"; SetKind.Six -> "Htacks"; else -> "Stacks" }
    fun title(c: Config) = if (c.mode == Mode.Lesson || c.mode == Mode.Quad || c.mode == Mode.Penta) T(PlayScreen.modeName(c)) else famName(c.set) + " · " + T(PlayScreen.modeName(c))
    fun name(m: Mode) = if (m == Mode.Four) "4와이드" else PlayScreen.modeName(Config(mode = m))
    fun desc(m: Mode) = when (m) { Mode.Endless -> "점점 빨라지는 판에서 막힐 때까지"; Mode.Sprint -> "정한 줄 수를 가장 빨리"; Mode.Timed -> "정한 시간 안에 가장 높은 점수"; Mode.Four -> "네 칸 너비에서 끊지 않고 이어 지우기"; Mode.Survive -> "아래에서 줄이 올라오는 판에서 오래"; Mode.Versus -> "사람 또는 컴퓨터와 줄을 주고받기"; Mode.Orders -> "결로 하는 부탁을 정한 조각 안에"; Mode.Quad -> "네 칸짜리 일곱 가지, 또는 S · L 모양만"; Mode.Penta -> "펜토미노 열여덟 가지로 두는 어려운 판"; Mode.Puzzle -> "정해진 조각으로 판 비우기"; else -> "되돌리기 · 조각 고르기 · 시간 없음" }
    val icon = intArrayOf(5, 3, 8, 4, 11, 9, 6, 10, 2)
    fun variant(c: Config): String {
        val l = ArrayList<String>(); if (c.mode != Mode.Four && c.width != 12 && c.mode != Mode.Puzzle) l.add(I18n.f("너비 {0}칸", c.width)); when (c.gravity) { Gravity.Slow -> l.add(T("느린 낙하")); Gravity.Fast -> l.add(T("빠른 낙하")); Gravity.Instant -> l.add(T("바로 바닥")); else -> {} }
        if (c.mirror) l.add(T("거울")); if (c.fade) l.add(T("안 보이는 판")); if (c.flow) l.add(T("흘러내림")); if (c.noHold) l.add(T("홀드 없음")); if (c.assist) l.add(T("어시스트")); when (c.set) { SetKind.Small -> l.add(T("작은 조각")); SetKind.Big -> l.add(T("큰 조각")); SetKind.Zig -> l.add(T("S · L 모양만")); else -> {} }
        if (c.mode != Mode.Four) { if (!c.grain) l.add(T("결 규칙 없음")) else { if (!c.rift) l.add(T("갈라짐 없음")); if (!c.touch && c.foe > 0) l.add(T("손끝 없음")) } }; return l.joinToString(" · ")
    }
}

class HomeScreen(a: App) : Screen(a) {
    override val x0 get() = g.left + 18
    private var demo = Session(Config()); private var bot = Bot(4, 1); private var v: BoardView? = null; private var acc = 0f; private var over = 0f
    init { reset() }
    private fun reset() { val c = Config(seed = System.nanoTime(), set = Menu.fams[Opt.family]); demo = Session(c).apply { recording = false }; for (i in 0 until 4) demo.me.rise((i / 2 * 5 + 2) % 12); bot = Bot(4, c.seed).apply { pace = 230 }; v = BoardView(demo.me, a, true, true); over = 0f; if (Opt.calm) { var k = 0; while (demo.me.pieces < 14 && !demo.ended && k++ < 9000) { bot.step(demo.me); demo.step() }; demo.me.events.clear() } }
    override val animating get() = !Opt.calm || a.ui.moving
    override fun draw(dt: Float) {
        val wide = g.wideScreen; val w = if (wide) g.w * .6f - g.left - 18 else cw; if (!Opt.calm) { acc += dt * 240; while (acc >= 1) { acc--; bot.step(demo.me); demo.step() } }; if (demo.ended && !Opt.calm) { over += dt; if (over > 2) reset() }
        val b = v!!; if (wide) b.place(g.w * .6f + g.w * .2f, g.h - g.bottom - 14, min((g.h - g.top - g.bottom - 30) / 23.6f, g.w * .34f / 12)) else b.place(g.w - g.right - 18 - 42, g.top + 176, 7f); a.tiles.prepare(g, k, b.cell, Opt.patterns); b.events(); b.draw(dt)
        logo(x0, g.top + 48, if (wide) .9f else 1f); val ti = Shop.use("title"); Deco.badge(g, k, ti.num("icon", 0.0).toInt(), ti.num("gr", 1.0).toInt(), x0 + 9, g.top + 88, 9f); g.fit(T(ti.name) + "  ·  " + I18n.f("레벨 {0}", Store.paidLevel), x0 + 24, g.top + 88, 13.5f, (if (wide) w else g.w - 140) - 24, k.sub, Al.L, 600)
        val up = Update.latest; val hh = 44f; if (up != null) { if (u.button("up", if (wide) x0 + w - 200 else x0, if (wide) g.top + 26 else g.top + 108, if (wide) 200f else min(220f, g.w - 130), 42f, I18n.f("새 버전 {0} 받기", up), 1, 13f)) a.go(UpdateScreen(a) { HomeScreen(a) }) } else if (!wide && Store.doneCount("lesson") == 0) { if (u.button("first", x0, g.top + 114, min(200f, g.w - 130), 42f, T("배우기부터"), 1)) a.go(LessonScreen(a)) }
        val y0 = if (wide) g.top + 104 else g.top + 188; val fw = (w - 18) / 4; val fh = if (wide) 62f else 78f
        Menu.fams.forEachIndexed { i, f -> val fx = x0 + i * (fw + 6); val on = i == Opt.family; if (u.card("f$i", fx, y0, fw, fh, on) && !on) { Opt.family = i; Opt.save(); reset() }; if (on) g.round(fx + 1, y0 + 1, fw - 2, fh - 2, 13f, alpha(k.accent, .14f)); a.tiles.prepare(g, k, 7f, Opt.patterns); if (!wide) a.tiles.piece(g, Piece(Menu.famIcon[i], if (i == 3) 4 else i + 1), fx + fw / 2, y0 + 20, 7f); g.fit(Menu.famName(f), fx + fw / 2, y0 + (if (wide) 22 else 45), 16f, fw - 8, if (on) k.accent else k.text, Al.C, 800); g.fit(T(Menu.famSub[i]).substringBefore(" ("), fx + fw / 2, y0 + (if (wide) 43 else 64), 10.5f, fw - 8, k.sub, Al.C) }
        val y1 = y0 + fh + 10; val line = if (wide) 6 else 3; val by = g.h - g.bottom - 14 - hh - (if (wide) 0f else hh + 8); val rows = (Menu.modes.size + 1) / 2; val ch = ((by - 10 - y1) / rows - 8).coerceIn(66f, 92f); val y = u.scrollBegin("home", x0, y1, w, by - 8 - y1, rows * (ch + 8)); val c2 = (w - 8) / 2; a.tiles.prepare(g, k, 9f, Opt.patterns)
        Menu.modes.forEachIndexed { i, m -> val x = x0 + i % 2 * (c2 + 8); val cy = y + i / 2 * (ch + 8); val hit = u.card("m$i", x, cy, c2, ch); a.tiles.piece(g, Piece(Menu.icon[i], 1 + i % 3), x + 27, cy + ch / 2, 9f); val d = T(Menu.desc(m)); val dh = g.paraH(d, c2 - 60, 11.5f); val ty = cy + (ch - 20 - dh) / 2; g.fit(T(Menu.name(m)), x + 54, ty + 8, 15f, c2 - 62, k.text, Al.L, 700); g.para(d, x + 54, ty + 20, c2 - 60, 11.5f, k.sub); if (hit) a.go(if (m == Mode.Puzzle) PuzzleScreen(a) else ModeScreen(a, m)) }
        run {
            val x = x0 + c2 + 8; val cy = y + 4 * (ch + 8); val day = Daily.day(); val hit = u.card("daily", x, cy, c2, ch); val ix = x + 14; val iy = cy + ch / 2 - 14; g.round(ix, iy, 26f, 28f, 6f, alpha(k.accent, .18f)); g.frame(ix, iy, 26f, 28f, 6f, k.accent, 1.5f); g.rect(ix, iy + 7, 26f, 1.5f, k.accent); g.text("${day % 100}", ix + 13, iy + 18, 12.5f, k.accent, Al.C, 800)
            val d = T("모두에게 같은 하루 한 판 · 도전장"); val dh = g.paraH(d, c2 - 60, 11.5f); val ty = cy + (ch - 20 - dh) / 2; val ok = Store.dayBest(day, false) != null || Store.dayBest(day, true) != null; g.fit(T("오늘의 판"), x + 54, ty + 8, 15f, c2 - (if (ok) 80 else 62), k.text, Al.L, 700); if (ok) g.text("✓", x + c2 - 14, ty + 8, 15f, k.good, Al.C, 800); g.para(d, x + 54, ty + 20, c2 - 60, 11.5f, k.sub); if (hit) a.go(DailyScreen(a))
        }
        u.scrollEnd(); val names = listOf("배우기", "상점", "도전과제", "기록", "도움말", "설정").map { T(it) }; val even = (w - 8 * (line - 1)) / line
        // 한 줄에 여섯이면 글 길이에 맞춰 너비를 나눔 (영어의 긴 이름이 작아지지 않게)
        val need = names.map { g.measure(it, 14f, 700) + 17 }; val rest = if (wide) (w - 8 * (line - 1) - need.sum()) / line else 0f; var bx = x0
        names.forEachIndexed { i, s -> if (i % line == 0) bx = x0; val bw = if (wide && rest > 0) need[i] + rest else even; val hit = u.button("b$i", bx, by + i / line * (hh + 8), bw, hh, s, 0, 14f); bx += bw + 8; if (hit) a.go(when (i) { 0 -> LessonScreen(a); 1 -> ShopScreen(a); 2 -> AchScreen(a); 3 -> RecordScreen(a); 4 -> HelpScreen(a); else -> SettingsScreen(a) }) }
    }
    private fun logo(x: Float, y: Float, s: Float) { val c = 11.5f * s; a.tiles.prepare(g, k, c, false); for (q in arrayOf(intArrayOf(0, 0, 1, 2), intArrayOf(1, 0, 1, 1), intArrayOf(2, 0, 3, 0), intArrayOf(0, 1, 2, 2), intArrayOf(1, 1, 2, 1), intArrayOf(0, 2, 3, 0))) a.tiles.draw(g, x + q[0] * c, y + 17 * s - (q[1] + 1) * c, c, q[2], q[3], false); g.text("JustStack", x + 44 * s, y, 30 * s, k.text, Al.L, 800) }
}

class ModeScreen(a: App, m: Mode, private val fam: SetKind = Menu.fams[Opt.family]) : Screen(a) {
    private val c = Opt.mode(m, fam)
    override fun back(): Boolean { a.go(HomeScreen(a)); return true }
    override fun draw(dt: Float) {
        val m = c.mode; val user = m == Mode.Versus && c.foe == 0; title(Menu.famName(fam) + " · " + T(Menu.name(m)), Menu.desc(m)); val two = g.wideScreen; val x = if (two) g.left + 18 else x0; val w = if (two) full * .58f else cw; val rx = x + w + 24; val rw = full - w - 24; val four = m == Mode.Four; val by = if (two) g.h - g.bottom - 14 else g.h - g.bottom - 72; val before = c.copy(); if (u.button("start", if (two) rx else x, if (two) top else by, if (two) rw else w, 58f, T(if (user) "상대 찾기" else "시작"), 1, 19f)) { a.go(if (user) LobbyScreen(a, c.copy(touch = false)) { ModeScreen(a, m, fam) } else PlayScreen(a, c.copy()) { ModeScreen(a, m, fam) }); return }
        recs.clear(); val top5 = if (m == Mode.Practice || (four && !c.challenge)) emptyList() else Store.top(c.copy(previews = Opt.previews).key()); var y = u.scrollBegin("mode$m", x, top, w, by - 10 - top, content); val y1 = y; fun ch(id: String, n: String, o: List<String>, v: Int): Int { val r = u.choice(id, x, y, w, T(n), o.map { T(it) }, v); y += 78; return r }; fun tg(id: String, n: String, s: String?, v: Boolean): Boolean { val r = u.toggle(id, x, y, w, T(n), s?.let { T(it) }, v); y += if (s == null) 48f else 62f; return r }
        if (m == Mode.Sprint) c.goal = GOAL[ch("goal", "목표", listOf("10줄", "30줄", "60줄"), GOAL.indexOf(c.goal))]; if (m == Mode.Timed) c.seconds = SEC[ch("sec", "시간", listOf("1분", "2분", "5분"), SEC.indexOf(c.seconds))]; if (m == Mode.Versus) { val z = ch("who", "상대", listOf("유저", "봇"), if (c.foe == 0) 0 else 1); if (z == 0) c.foe = 0 else if (c.foe == 0) c.foe = 2; if (c.foe == 0) { y += g.para(T("같은 네트워크에 있는 사람, 또는 주소를 아는 사람과 겨룹니다. PC 와 폰끼리도 됩니다. 규칙은 방을 만든 사람의 것을 따르고, 손끝은 쓰지 않습니다."), x, y - 2, w, 13f, k.sub) + 10; g.text(I18n.f("{0}승 {1}패", Store.total("uwins").toInt(), Store.total("uloss").toInt()), x, y + 8, 18f, k.text, Al.L, 800); y += 34 } }
        if (m == Mode.Versus && c.foe > 0) c.foe = ch("foe", "상대 실력", listOf("1", "2", "3", "4", "5"), c.foe - 1) + 1
        if (four) { c.challenge = ch("ch", "방식", listOf("도전", "연습"), if (c.challenge) 0 else 1) == 0; y += g.para(T(if (c.challenge) "지우지 못한 조각이 나오면 '쉼'을 하나 쓰고, 쉼이 없으면 끝납니다. 여덟 번 이어 지울 때마다 쉼이 하나 늘어납니다(최대 셋)." else "못 지워도 끝나지 않고 0부터 다시 셉니다. 막힐 때까지 마음껏 연습하세요."), x, y - 2, w, 13f, k.sub) + 12 }
        if (fam == SetKind.Four) c.set = if (ch("set", "조각", listOf("일곱 가지 모두", "S · L 모양만"), if (c.set == SetKind.Zig) 1 else 0) == 1) SetKind.Zig else SetKind.Four
        if (Opt.control == 3 && m != Mode.Practice) y += g.para(T(if (user) "사람과의 대전에서는 어시스트 대신 '짚어 놓기'로 둡니다." else "어시스트로 둔 판의 기록은 따로 남습니다."), x, y, w, 12.5f, k.accent, 600) + 12
        if (two) recs.addAll(top5) else if (top5.isNotEmpty()) { g.text(T("이 규칙의 기록"), x, y + 10, 14f, k.text, Al.L, 700); y += 26; top5.take(3).forEachIndexed { i, r -> val hit = u.card("r$i", x, y, w, 40f); g.text("${i + 1}", x + 20, y + 20, 14f, if (i == 0) k.accent else k.sub, Al.C, 800); g.text(Store.show(m, r.value), x + 40, y + 20, 15.5f, k.text, Al.L, 700); g.text(DAY.format(Date(r.whenMs)) + (if (r.replay != null) "  ▶" else ""), x + w - 12, y + 20, 12f, k.sub, Al.R); if (hit && r.replay != null) a.watch(r.replay) { ModeScreen(a, m, fam) }; y += 46 }; y += 6 }
        if (!user && m != Mode.Practice && m != Mode.Versus) { val rv = tg("rival", "내 최고 기록과 나란히", "가장 잘한 판을 옆에서 함께 돌리고 얼마나 앞섰는지 보여 줌", Opt.rival); if (rv != Opt.rival) { Opt.rival = rv; Opt.save() } }
        if (m == Mode.Orders) y += g.para(T("주문 두 장이 늘 놓여 있습니다. 적힌 일을 정해진 조각 안에 해내면 점수와 기운을 받고 새 주문이 옵니다. 놓치면 아래에서 두 줄이 올라옵니다."), x, y, w, 13f, k.sub) + 12
        g.text(T("규칙 섞기"), x, y + 12, 16f, k.text, Al.L, 800); g.fit(T("기록은 규칙마다 따로 남습니다"), x + w, y + 12, 11.5f, w * .6f, k.sub, Al.R); y += 32
        if (!four) { if (m != Mode.Orders) c.grain = tg("grain", "결 규칙", "덩이 · 울림 · 기운 능력 · 묵힌 조각", c.grain); if (c.grain && !user) c.touch = tg("touch", "손끝 규칙 (폰 전용)", "문지르기 · 흔들어 털기 · 두 손가락 가르기", c.touch); if (c.grain && m != Mode.Practice) c.rift = tg("rift", "갈라짐", "서른여섯 조각마다 판이 둘로 갈라짐", c.rift); c.width = WID[ch("wid", "판 너비", listOf("좁게 8", "보통 12", "넓게 16"), WID.indexOf(c.width))] }
        if (m != Mode.Practice) c.gravity = Gravity.entries[ch("grav", "낙하", listOf("보통", "느리게", "빠르게", "바로 바닥"), min(3, c.gravity.ordinal))]
        c.mirror = tg("mir", "거울", "여덟 조각마다 판의 왼쪽과 오른쪽이 바뀜", c.mirror); c.fade = tg("fade", "안 보이는 판", "놓은 조각이 잠시 뒤 보이지 않음", c.fade); c.flow = tg("flow", "흘러내림", "줄이 지워질 때마다 칸이 빈칸을 메우며 끝까지 내려앉음", c.flow); c.noHold = tg("nh", "홀드 없음", null, c.noHold)
        if (u.button("reset", x, y + 6, w, 42f, T("규칙을 기본으로"), 0, 14f)) { val d = Config.of(m); c.width = d.width; c.grain = d.grain; c.rift = d.rift; c.gravity = d.gravity; c.set = fam; c.mirror = false; c.fade = false; c.flow = false; c.noHold = false; c.touch = m != Mode.Four && m != Mode.Practice }; y += 60; content = y - y1; u.scrollEnd(); if (before != c) Opt.saveMode(c)
        if (two && recs.isNotEmpty()) { var q = top + 80; g.text(T("이 규칙의 기록"), rx, q, 14f, k.text, Al.L, 700); q += 16; recs.take(((g.h - g.bottom - 10 - q) / 46).toInt()).forEachIndexed { i, r -> val hit = u.card("r$i", rx, q, rw, 40f); g.text("${i + 1}", rx + 20, q + 20, 14f, if (i == 0) k.accent else k.sub, Al.C, 800); g.fit(Store.show(m, r.value), rx + 40, q + 20, 15.5f, rw * .4f, k.text, Al.L, 700); g.fit(DAY.format(Date(r.whenMs)) + (if (r.replay != null) "  ▶" else ""), rx + rw - 12, q + 20, 12f, rw * .4f, k.sub, Al.R); if (hit && r.replay != null) a.watch(r.replay) { ModeScreen(a, m, fam) }; q += 46 } }
    }
    private val recs = ArrayList<Rec>(); private var content = 900f
    companion object { private val GOAL = listOf(10, 30, 60); private val SEC = listOf(60, 120, 300); private val WID = listOf(8, 12, 16); val DAY = SimpleDateFormat("yyyy-MM-dd", Locale.US) }
}

class PuzzleScreen(a: App, private val fam: SetKind = Menu.fams[Opt.family]) : Screen(a) {
    override val x0 get() = g.left + 18
    private val ix = Data.puzzles.indices.filter { Data.puzzles[it].set == fam }
    override fun back(): Boolean { a.go(HomeScreen(a)); return true }
    override fun draw(dt: Float) {
        val ps = Data.puzzles; title(Menu.famName(fam) + " · " + T("퍼즐"), null); g.text(I18n.f("{0}개 가운데 {1}개 풀었습니다", ix.size, Store.puzzlesDone(fam)), g.w - g.right - 18, g.top + 36, 12.5f, k.sub, Al.R); val w = g.w - g.left - g.right - 36; val cols = max(3, (w / 118).toInt()); val c = (w - (cols - 1) * 8) / cols; val h = 96f; val rows = (ix.size + cols - 1) / cols; val y0 = u.scrollBegin("pz", x0, top, w, g.h - top - g.bottom - 8, rows * (h + 8)); a.tiles.prepare(g, k, 8f, Opt.patterns)
        for (i in ix.indices) { val at = ix[i]; val p = ps[at]; val x = x0 + i % cols * (c + 8); val y = y0 + i / cols * (h + 8); if (y > g.h || y + h < top) continue; val hit = u.card("z$i", x, y, c, h, Store.done("puzzle", at)); g.text("${i + 1}", x + 12, y + 17, 14f, k.text, Al.L, 800); if (Store.done("puzzle", at)) g.text("✓", x + c - 14, y + 17, 15f, k.accent, Al.C, 800)
            val r = p.board.split('/'); val bx = x + (c - p.w * 8) / 2; val by = y + h - 30; for (q in r.indices) for (z in r[q].indices) { val v = ".wts*o".indexOf(r[q][z]); if (v > 0) a.tiles.draw(g, bx + z * 8, by - (r.size - q) * 8, 8f, v, 0, false) }; g.line(bx, by + 1, bx + p.w * 8, by + 1, k.edge, 2f); g.text(I18n.f("{0}조각", p.pieces.split(' ').size), x + c / 2, y + h - 14, 11.5f, k.sub, Al.C); if (hit) a.go(PlayScreen(a, p.config(at)) { PuzzleScreen(a, fam) }) }
        u.scrollEnd()
    }
}

class LessonScreen(a: App) : Screen(a) {
    override fun back(): Boolean { a.go(HomeScreen(a)); return true }
    override fun draw(dt: Float) {
        title("배우기", "규칙마다 작은 판 하나씩. 처음이라면 차례대로 해 보세요."); val l = Lessons.all; val cols = if (full > 700) 2 else 1; val x1 = if (cols == 2) g.left + 18 else this.x0; val cw = if (cols == 2) (full - 10) / 2 else this.cw; val n1 = (10 + cols - 1) / cols; val y0 = u.scrollBegin("ls", x1, top, if (cols == 2) full else cw, g.h - top - g.bottom - 8, (n1 + (l.size - 10 + cols - 1) / cols) * 66f + 30)
        for (i in l.indices) { val q = if (i < 10) i else i - 10; val x0 = x1 + q % cols * (cw + 10); val y = y0 + (q / cols + (if (i < 10) 0 else n1)) * 66 + (if (i >= 10) 28 else 0); if (i == 10) g.text(T("폰에서만"), x0, y - 13, 13f, k.accent, Al.L, 700); val d = Store.done("lesson", i); val hit = u.card("l$i", x0, y, cw, 58f, d); g.dot(x0 + 28, y + 29, 15f, if (d) k.accent else k.panel2); g.text(if (d) "✓" else "${i + 1}", x0 + 28, y + 29, 14f, if (d) k.onAccent else k.text, Al.C, 800); g.fit(T(l[i].title), x0 + 54, y + 20, 15.5f, cw - 66, k.text, Al.L, 700); g.fit(T(l[i].goalText), x0 + 54, y + 41, 12.5f, cw - 66, k.sub); if (hit) a.go(PlayScreen(a, l[i].phoneConfig(i)) { LessonScreen(a) }) }
        u.scrollEnd()
    }
}

class RecordScreen(a: App) : Screen(a) {
    private var tab = 0; private var sure = false; private var sureT = 0f; override val animating get() = a.ui.moving || sure; private val list by lazy { Store.recent() }
    override fun back(): Boolean { a.go(HomeScreen(a)); return true }
    override fun draw(dt: Float) {
        title("기록"); if (sure) { sureT += dt; if (sureT > 6) sure = false }; tab = u.tabs(x0, top - 6, cw, listOf("기록", "다시 보기", "통계").map { T(it) }, tab); val t = top + 48; val h = g.h - t - g.bottom - 8; val keys = Store.keys
        when (tab) {
            0 -> { val y0 = u.scrollBegin("rc", x0, t, cw, h, keys.size * 62f + 10); if (keys.isEmpty()) g.para(T("아직 기록이 없습니다. 한 판 해 보세요!"), x0, t + 20, cw, 14f, k.sub); keys.sorted().forEachIndexed { i, q -> val y = y0 + i * 62; val r = Store.top(q).firstOrNull() ?: return@forEachIndexed; val (m, c) = parse(q); val hit = u.card("k$i", x0, y, cw, 54f); g.fit(label(q, m, c), x0 + 14, y + 18, 15f, cw * .55f, k.text, Al.L, 700); g.fit(Menu.variant(c).ifEmpty { T("기본 규칙") }, x0 + 14, y + 38, 11.5f, cw * .6f, k.sub); g.fit(Store.show(m, r.value) + (if (r.replay != null) "  ▶" else ""), x0 + cw - 14, y + 27, 17f, cw * .36f, k.accent, Al.R, 800); if (hit && r.replay != null) a.watch(r.replay) { RecordScreen(a) } }; u.scrollEnd() }
            1 -> { val y0 = u.scrollBegin("rp", x0, t, cw, h, list.size * 58f + 10); if (list.isEmpty()) g.para(T("아직 다시 볼 판이 없습니다"), x0, t + 20, cw, 14f, k.sub); list.forEachIndexed { i, (f, r) -> val y = y0 + i * 58; if (y > g.h || y < t - 60) return@forEachIndexed; val hit = u.card("v$i", x0, y, cw, 50f); g.text("▶", x0 + 20, y + 25, 13f, k.accent, Al.C); g.fit(Menu.title(r.cfg), x0 + 40, y + 16, 14.5f, cw * .5f, k.text, Al.L, 700); g.fit(I18n.f("{0}점 · {1}줄 · {2}", Store.num(r.score), r.lines, Store.time(r.ticks)), x0 + 40, y + 35, 12f, cw - 54, k.sub); g.text(SimpleDateFormat("MM-dd HH:mm", Locale.US).format(Date(r.whenMs)), x0 + cw - 12, y + 16, 12f, k.sub, Al.R); if (hit) a.watch(f) { RecordScreen(a) } }; u.scrollEnd() }
            else -> {
                fun n(q: String) = Store.num(Store.total(q).toLong())
                val s = (Store.total("ticks") / 240).toLong(); val rows = listOf("플레이한 판" to n("plays"), "플레이 시간" to I18n.f("{0}시간 {1}분", s / 3600, s / 60 % 60), "놓은 조각" to n("pieces"), "지운 줄" to n("lines"), "녹인 칸" to n("melted"), "울림" to n("echoes"), "쓴 능력" to n("skills"), "끼움" to n("tucks"), "말끔히 비움" to n("cleans"), "가장 길게 이어 지우기" to n("streak"), "가장 긴 울림" to n("echo"), "컴퓨터에게 이김" to n("wins"), "사람과 승 · 패" to "${n("uwins")} · ${n("uloss")}", "푼 퍼즐" to "${Store.doneCount("puzzle")} / ${Data.puzzles.size}", "마친 배우기" to "${Store.doneCount("lesson")} / ${Lessons.all.size}")
                val y0 = u.scrollBegin("st", x0, t, cw, h, (rows.size + 1) / 2 * 72f + 70); val c = (cw - 8) / 2; rows.forEachIndexed { i, r -> val x = x0 + i % 2 * (c + 8); val y = y0 + i / 2 * 72; g.round(x, y, c, 64f, 12f, k.panel); g.fit(T(r.first), x + 12, y + 18, 12f, c - 24, k.sub, Al.L, 600); g.fit(r.second, x + 12, y + 43, 21f, c - 24, k.text, Al.L, 800) }
                if (u.button("wipe", x0, y0 + (rows.size + 1) / 2 * 72 + 8, cw, 44f, T(if (sure) "정말 지웁니다 (되돌릴 수 없음)" else "기록 · 다시 보기 모두 지우기"), if (sure) 1 else 0, 13.5f)) { if (sure && sureT > .6f) { Store.wipe(); a.go(RecordScreen(a)) } else if (!sure) { sure = true; sureT = 0f } }; u.scrollEnd()
            }
        }
    }
    private fun label(q: String, m: Mode, c: Config): String { val n = q.substringBefore('|').filter { it.isDigit() }; val s = if (m == Mode.Quad || m == Mode.Penta) T(PlayScreen.modeName(c)) else Menu.famName(c.set) + " · " + T(if (m == Mode.Four) "4와이드 도전" else Menu.name(m)); return when (m) { Mode.Sprint -> s + " · " + I18n.f("{0}줄", n); Mode.Timed -> s + " · " + I18n.f("{0}초", n); Mode.Versus -> s + " · " + I18n.f("컴퓨터 {0}단계", n); else -> s } }
    private fun parse(q: String): Pair<Mode, Config> { val m = Mode.valueOf(q.takeWhile { it.isLetter() }); val c = Config(mode = m); for (p in q.substringAfter('|').split('-')) when (p) { "plain" -> c.grain = false; "norift" -> c.rift = false; "mirror" -> c.mirror = true; "fade" -> c.fade = true; "flow" -> c.flow = true; "nohold" -> c.noHold = true; "touch" -> c.touch = true; "assist" -> c.assist = true; "blind" -> {}; else -> if (p[0] == 'w' && p.drop(1).toIntOrNull() != null) c.width = p.drop(1).toInt() else { Gravity.entries.firstOrNull { it.name == p }?.let { c.gravity = it }; SetKind.entries.firstOrNull { it.name == p }?.let { c.set = it } } }; return m to c }
}

class HelpScreen(a: App) : Screen(a) {
    private var tab = 0; override fun back(): Boolean { a.go(HomeScreen(a)); return true }
    override fun draw(dt: Float) {
        title("도움말"); tab = u.tabs(x0, top - 6, cw, listOf("조작", "손끝", "규칙").map { T(it) }, tab); val t = top + 50; val l = when (tab) { 0 -> CONTROL; 1 -> TOUCH; else -> RULES }; var y = u.scrollBegin("h$tab", x0, t, cw, g.h - t - g.bottom - 8, len); val y1 = y
        for (q in l) { g.text(T(q.first), x0, y + 12, 16f, k.accent, Al.L, 800); y += 28; y += g.para(T(q.second), x0, y, cw, 14f, k.text) + 18 }; len = y - y1; u.scrollEnd()
    }
    private var len = 800f
    companion object {
        val CONTROL = listOf(
            "밀기 (처음 값)" to "옆으로 밀면 손가락을 따라 한 칸씩 움직입니다. 톡 치면 회전 — 화면 오른쪽은 오른쪽, 왼쪽은 왼쪽으로. 아래로 끌면 천천히, 아래로 휙 튕기면 바로 내리기, 위로 튕기면 홀드. 두 손가락으로 톡 치면 180도입니다.",
            "단추" to "왼쪽에 이동 · 천천히 내리기, 오른쪽에 회전 · 홀드 · 바로 내리기 단추가 나옵니다. 누르고 있으면 저절로 이어서 움직이고, 손가락을 떼지 않고 옆 이동 단추로 미끄러뜨려도 됩니다. 크기와 자리는 설정의 '단추 배치 바꾸기'에서 고칩니다.",
            "짚어 놓기" to "판을 짚으면 조각이 그 열로 바로 오고, 짚은 채 옮기다가 손을 떼면 떨어집니다. 판 밖에서 떼면 취소. 짚은 채 다른 손가락으로 톡 치거나 아래 단추로 돌립니다.",
            "터치 어시스트" to "판의 아무 곳이나 톡 치면 지금 조각이 그곳에 가장 잘 맞는 모양으로 들어갑니다. 옅게 보이는 추천 자리를 그대로 짚어도 됩니다. 돌리기는 그 방향으로만, 다른 자리는 다음 후보를 보여 줍니다. 실제로 움직여 갈 수 있는 자리만 나오고, 기록은 손으로 둔 판과 따로 남습니다.",
            "능력과 홀드" to "홀드 칸 · 기운 단추는 바로 누르면 됩니다. 폰을 왼쪽이나 오른쪽으로 휙 기울이면 물결 기운(기울이기)을 그쪽으로 씁니다. 설정에서 끌 수 있습니다.",
            "키보드 · 게임패드" to "블루투스 키보드와 게임패드도 됩니다. 십자키 이동, A · B 회전, X 바로 내리기, LB 홀드, Y 홀드 칸, LT · RT 물결 · 나뭇결, 시작 단추 일시정지.")
        val TOUCH = listOf(
            "손끝이란" to "폰에서만 쓰는 힘입니다. 칸을 60개 지울 때마다 하나 차고 셋까지 모입니다. 아래 셋 가운데 무엇이든 한 번에 하나를 씁니다. 기록은 손끝이 없는 판과 따로 남습니다.",
            "문지르기" to "쌓인 칸을 꾹 누르고 있다가 진동이 오면 옆 칸으로 끄세요. 지나간 칸이 처음 칸의 결로 물듭니다. 한 번에 다섯 칸까지, 그동안 조각은 최대 2초 멈춥니다. 끊어진 결을 이어 덩이를 만들 때 쓰세요. 아무 칸도 물들이지 않으면 손끝을 쓰지 않습니다.",
            "흔들어 털기" to "폰을 짧게 흔들거나 '털기'를 누르면 위쪽 여섯 줄의 칸이 빈칸으로 내려앉습니다. 찬 줄은 다음 조각을 놓을 때 지워집니다.",
            "두 손가락으로 가르기" to "두 손가락을 벌리거나 '가르기'를 누르면 판이 바로 둘로 갈라져 여덟 조각 동안 반 줄씩 지워집니다. 반 줄이 많이 차 있을 때 쓰세요.")
        val RULES = listOf(
            "판과 조각" to "판은 가로 열두 칸, 세로 스물두 칸입니다. 조각은 두 칸짜리부터 다섯 칸짜리까지 열두 가지이고, 한 가방에 하나씩 섞여 나옵니다. 한 가방은 모두 마흔여덟 칸 — 정확히 네 줄입니다. 여기까지가 Stacks 이고, Ttacks 는 네 칸짜리 일곱 가지, Ptacks 는 다섯 칸짜리 열여덟 가지, Htacks 는 기본 열두 가지에 여섯 칸짜리 예순 가지를 여덟 개씩 섞어 씁니다.",
            "밀어내기" to "돌릴 자리가 막혀 있으면 도는 쪽 옆 → 반대쪽 옆 → 아래 → 위 → 두 칸 옆 순서로 자리를 찾습니다. 위로 밀리는 것은 조각마다 네 번까지입니다. 사방이 막힌 자리에 넣으면 '끼움'으로 100점을 더 받습니다.",
            "결과 덩이" to "조각은 물결 · 나뭇결 · 돌결 가운데 하나입니다. 한 가방에 결마다 네 조각씩 들어 있습니다. 같은 결이 변으로 맞닿아 열두 칸 이상 이어지면 덩이가 됩니다. 지워지는 줄이 덩이를 지나면 덩이가 통째로 녹습니다.",
            "울림" to "덩이가 녹은 세로줄은 헐거워져, 빈칸까지 메우며 끝까지 내려앉습니다. 이때 다 찬 줄, 그리고 서로 다른 줄의 칸으로 새로 맞춰진 반 줄(여섯 칸)이 저절로 지워집니다. 울림이 거듭될수록 점수가 커집니다.",
            "기운과 능력" to "지워지거나 녹은 칸은 그 결의 기운이 됩니다. 열여덟이면 능력을 한 번 쓰고, 서른여섯까지 모입니다. 물결은 위쪽 여섯 줄을 한쪽으로 기울이고(옮기기), 나뭇결은 조각 아래 빈칸을 네 칸까지 메우고(채우기), 돌결은 두 줄을 파고들며 부숩니다(부수기).",
            "묵힌 조각과 덤 칸" to "홀드에 넣은 조각은 여덟 조각이 지나면 온결이 되어 모든 결과 이어집니다. 울림을 일으키거나 한 번에 열두 칸 넘게 녹이면 덤 홀드 칸이 스물네 조각 동안 열립니다. 닫힐 때 들어 있던 조각은 바로 다음 차례로 나옵니다.",
            "갈라짐" to "서른여섯 조각마다 판 가운데가 갈라져 열두 조각 동안 이어집니다. 왼쪽 여섯 칸과 오른쪽 여섯 칸이 따로 지워지고 따로 내려앉습니다. 갈라지는 순간 이미 차 있던 반 줄도 지워집니다. 여섯 조각 앞서 금이 자라며 알려 줍니다.",
            "점수" to "사라진 칸 × 10 × 지운 줄 수. 울림은 두 번째부터 칸마다 10점씩 더 붙고, 이어 지우기는 한 번에 10%씩 최대 두 배까지 올립니다. 판을 말끔히 비우면 2,000점입니다.",
            "주문" to "주문 두 장이 늘 놓여 있습니다. 한 가지 결을 모아 지우기, 한 수에 여러 칸 녹이기, 울림 일으키기, 한 번에 여러 줄, 이어 지우기 다섯 가지이고, 적힌 조각 수 안에 해내야 합니다. 마치면 점수와 함께 세 결의 기운을 여섯씩 받고, 일찍 마칠수록 · 많이 마칠수록 점수가 커집니다. 놓치면 두 줄이 올라옵니다. 세 장을 마칠 때마다 한 단계 빨라집니다.",
            "복기" to "다시 보기에서 '복기'를 누르면 조각마다 놓을 수 있던 모든 자리를 실제 규칙으로 놓아 봅니다. 한 수에 한 줄 반 넘게 더 지울 수 있었고 그 뒤 여섯 조각 안에도 살리지 못한 때를 다섯 곳까지 골라, 어디에 놓으면 됐는지 보여 줍니다. 그 자리에 놓아 보거나, 그 순간부터 연습장에서 이어 둘 수 있습니다.",
            "오늘의 판과 도전장" to "오늘의 판은 날짜로 정해집니다. 같은 날이면 PC 와 폰 어디서나 규칙과 조각 차례가 같습니다. 도전장은 방금 한 판의 규칙 · 조각 차례 · 내 기록을 담은 짧은 글입니다. 결과 화면에서 복사해 보내면 받은 사람이 똑같은 판에 도전합니다. 서버에 아무것도 올리지 않습니다.",
            "대전" to "사라진 칸 열두 칸마다 한 줄을 보냅니다(한 줄 몫만 지우면 0, 네 줄 몫부터 하나 더). 울림마다 두 줄, 이어 지우기 세 번마다 한 줄, 끼움은 한 줄을 더하고, 40초마다 한 줄씩 세집니다. 내가 받을 줄부터 깎입니다.")
    }
}

class SettingsScreen(a: App) : Screen(a) {
    override fun back(): Boolean { a.go(HomeScreen(a)); return true }
    override val x0 get() = if (full > 640) g.left + 18 else g.left + 18 + (full - cw) / 2
    override fun draw(dt: Float) { title("설정"); panel(a, x0, top, if (full > 640) full else cw, g.h - top - g.bottom - 8) }
    companion object {
        private var len = 1300f; private var part = 0; private val PARTS = listOf("조작", "화면", "소리", "앱")
        /** 좁으면 한 줄로 이어서, 넓으면(가로 · 태블릿) 왼쪽에서 고르고 오른쪽에 하나씩 */
        fun panel(a: App, x: Float, t: Float, w: Float, h: Float) {
            val u = a.ui; if (w <= 640) { body(a, x, t, w, h, -1); return }; val n = 150f; for (i in PARTS.indices) { if (u.button("part$i", x, t + i * 54, n, 46f, T(PARTS[i]), if (i == part) 1 else 0, 15f)) part = i }; body(a, x + n + 24, t, min(w - n - 24, 680f), h, part)
        }
        private fun body(a: App, x: Float, t: Float, w: Float, h: Float, only: Int) {
            val g = a.g; val k = a.skin; val u = a.ui; var y = u.scrollBegin("set$only", x, t, w, h, len); val y1 = y; fun head(i: Int): Boolean { if (only >= 0) return i == only; g.text(T(PARTS[i]), x, y + 14, 13f, k.accent, Al.L, 800); y += 30; return true }; fun tg(id: String, n: String, s: String?, v: Boolean): Boolean { val r = u.toggle(id, x, y, w, T(n), s?.let { T(it) }, v); y += if (s == null) 50f else 62f; return r }; fun ch(id: String, n: String, o: List<String>, v: Int): Int { val r = u.choice(id, x, y, w, T(n), o.map { T(it) }, v); y += 78; return r }; fun sl(id: String, n: String, s: String, v: Float, lo: Float, hi: Float, st: Float): Float { val r = u.slider(id, x + 4, y, w - 8, T(n), s, v, lo, hi, st); y += 62; return r }
            // 가진 것 가운데 고르기 (더 많은 것은 상점에서)
            fun own(kind: String, n: String) { val l = Catalog.of(kind).filter { Store.owned(it) }; val at = l.indexOf(Shop.use(kind)); val d = u.stepper("pk$kind", x, y, w, T(n), T(l[at].name) + "  ${at + 1}/${l.size}"); if (d != 0) { Shop.equip(a, l[(at + d + l.size) % l.size]); if (kind == "sfx") a.sfx.play(Snd.Rotate) }; y += 50 }
            fun shop(kind: String, s: String) { if (a.cur is SettingsScreen) { if (u.button("shop$kind", x, y, w, 46f, T(s), 0, 13.5f)) a.go(ShopScreen(a, ShopScreen.tabOf(kind))); y += 56 } }
            val was = listOf(Opt.control, Opt.lefty, Opt.sens, Opt.flick, Opt.das, Opt.mv, Opt.sdf, Opt.ghost, Opt.patterns, Opt.calm, Opt.haptic, Opt.motion, Opt.sfx, Opt.music, Opt.previews, Opt.fps, Opt.update, Opt.theme, Opt.lang, Opt.pad, Opt.padAlpha, Opt.guard, Opt.asCount, Opt.asAsk)
            if (head(0)) {
                Opt.control = ch("ctl", "조작 방식", listOf("밀기", "단추", "짚어 놓기", "어시스트"), Opt.control); val c = Opt.control; y += g.para(T(when (c) { 0 -> "옆으로 밀어 옮기고, 톡 쳐서 돌리고, 아래로 튕겨 내립니다."; 1 -> "화면 아래 단추로 움직입니다."; 2 -> "판을 짚으면 조각이 그 열로 오고, 손을 떼면 떨어집니다."; else -> "판을 톡 치면 그곳에 가장 잘 맞는 자리로 들어갑니다. 기록은 따로 남습니다." }), x, y - 6, w, 12.5f, k.sub) + 10
                if (c == 3) { Opt.asAsk = ch("asask", "놓는 방법", listOf("손을 떼면 바로", "한 번 더 짚으면"), if (Opt.asAsk) 1 else 0) == 1; Opt.asCount = sl("ascount", "먼저 보여 줄 추천 자리", if (Opt.asCount == 0) T("없음") else I18n.f("{0}개", Opt.asCount), Opt.asCount.toFloat(), 0f, 5f, 1f).roundToInt(); if (u.button("asagain", x, y, w, 44f, T("어시스트 설명 다시 보기"), 0, 13.5f)) { Opt.asSeen = false; Opt.save(); if (a.cur is SettingsScreen) a.go(PlayScreen(a, Opt.mode(Mode.Practice)) { SettingsScreen(a) }) }; y += 56 }
                if (c > 0) { Opt.pad = sl("pads", "단추 크기", "${(Opt.pad * 100).roundToInt()}%", Opt.pad, .8f, 1.6f, .05f); Opt.padAlpha = sl("padal", "단추 진하기", "${(Opt.padAlpha * 100).roundToInt()}%", Opt.padAlpha, .3f, 1f, .05f); if (a.cur is SettingsScreen) { if (u.button("padedit", x, y, w, 46f, T("단추 배치 바꾸기"), 0, 14f)) a.go(PlayScreen.editor(a) { SettingsScreen(a) }); y += 56 }; own("pad", "단추 모양"); Opt.lefty = tg("left", "왼손잡이 (단추 좌우 바꾸기)", null, Opt.lefty) }
                if (c == 0) { Opt.sens = u.speed("sens", x + 2, y, w - 4, T("밀기 감도"), T("클수록 손가락을 조금만 밀어도 많이 움직임. 1.0 이면 한 칸 너비에 한 칸"), "×", Opt.sens, .3f, 4f, false); y += 94; Opt.flick = u.speed("flick", x + 2, y, w - 4, T("튕기기 감도"), T("클수록 살짝만 튕겨도 바로 내리기 · 홀드가 됨. 저절로 떨어지면 낮추세요"), "×", Opt.flick, .5f, 2f, false); y += 94 }
                if (c == 1) { Opt.mv = u.speed("mv", x + 2, y, w - 4, T("좌우 이동 속도"), T("단추를 누르고 있을 때 1초에 몇 칸. 끝까지 올리면 벽까지 바로"), T("칸/초"), Opt.mv, 5f, Opt.MAX_SPEED, true); y += 94; Opt.das = u.speed("das", x + 2, y, w - 4, T("이동 반복 시작"), T("누르고 있을 때 저절로 움직이기 시작하기까지의 시간"), "ms", Opt.das, 30f, 350f, false); y += 94 }
                if (c < 2) { Opt.sdf = u.speed("sdf", x + 2, y, w - 4, T("소프트 드롭 속도"), T("천천히 내리기를 누를 때 1초에 몇 줄. 끝까지 올리면 바닥까지 바로"), T("줄/초"), Opt.sdf, 2f, Opt.MAX_SPEED, true); y += 96 }
                Opt.guard = tg("guard", "잘못 내리기 막기", "조각이 저절로 굳은 바로 뒤의 '바로 내리기'는 받지 않음", Opt.guard); Opt.motion = tg("mot", "움직임 조작", "흔들어 털기 · 휙 기울여 기울이기", Opt.motion); Opt.haptic = tg("hap", "진동", "결마다 다른 느낌으로 울림", Opt.haptic)
            }
            if (head(1)) { val th = listOf("auto", "light", "dark"); Opt.theme = th[ch("th", "테마", listOf("자동", "라이트", "다크"), max(0, th.indexOf(Opt.theme)))]; own("theme", "색 테마"); own("back", "배경"); own("block", "블록 모양"); own("frame", "판 테두리"); own("ghost", "고스트"); own("fx", "지우기 효과"); own("drop", "내려놓기 자취"); own("num", "숫자 모양"); own("title", "칭호"); y += 4; shop("block", "상점에서 미리 보고 고르기"); Opt.previews = sl("pv", "다음 조각 미리 보기", "${Opt.previews}", Opt.previews.toFloat(), 0f, 6f, 1f).roundToInt(); Opt.ghost = tg("gh", "떨어질 자리 표시", null, Opt.ghost); Opt.patterns = tg("pat", "무늬 진하게 (색약 보조)", "결을 색이 아니라 무늬로도 뚜렷하게 구별", Opt.patterns); Opt.calm = tg("calm", "번쩍임 · 흔들림 줄이기", "흔들림 · 번쩍임 · 조각 튀기 · 바탕 움직임을 끔", Opt.calm); Opt.fps = tg("fps", "프레임 표시", null, Opt.fps) }
            if (head(2)) { Opt.sfx = sl("sfx", "효과음", "${Opt.sfx}%", Opt.sfx.toFloat(), 0f, 100f, 5f).roundToInt(); Opt.music = sl("mus", "음악", "${Opt.music}%", Opt.music.toFloat(), 0f, 100f, 5f).roundToInt(); own("bgm", "음악 종류"); own("sfx", "효과음 종류"); y += 4; shop("bgm", "상점에서 들어 보고 고르기") }
            if (head(3)) {
                val lg = listOf("auto", "ko", "en"); Opt.lang = lg[ch("lang", "언어", listOf("자동", "한국어", "English"), max(0, lg.indexOf(Opt.lang)))]; Opt.update = tg("upd", "새 버전 자동 확인", null, Opt.update); val re = AfterUpdate.on(a.act); if (tg("again", "업데이트한 뒤 다시 켜기", null, re) != re) AfterUpdate.setOn(a.act, !re); val bo = NowBoot.wanted(a.act); if (tg("boot", "앱을 켤 때 부팅 애니메이션 보기", null, bo) != bo) NowBoot.setWanted(a.act, !bo); val bw = (w - 8) / 2; val here = a.cur is SettingsScreen
                if (here) { if (u.button("chk", x, y, bw, 46f, T(if (Update.latest != null) "새 버전 받기" else "새 버전 확인"), if (Update.latest != null) 1 else 0, 13.5f)) { a.go(UpdateScreen(a) { SettingsScreen(a) }) }; if (u.button("bug", x + bw + 8, y, bw, 46f, T("버그 리포트"), 0, 13.5f)) a.bug(); y += 54; if (u.button("web", x, y, bw, 46f, T("웹사이트"), 0, 13.5f)) a.open("https://kgy9948.github.io/JustStack/"); if (u.button("first", x + bw + 8, y, bw, 46f, T("처음 설정 다시"), 0, 13.5f)) a.go(FirstRun(a)); y += 54
                    if (u.button("warn", x, y, bw * 2 + 8, 46f, FreeDroidWarn.t("개발자 확인 안내 다시 보기", "Show the developer verification notice"), 0, 13.5f)) FreeDroidWarn.again(a.act) { warnLook(a.act) }; y += 60 }
                g.fit("JustStack ${BuildConfig.VERSION_NAME} · NAMU.LABS", x, y + 6, 12f, w, k.sub); y += 24; g.fit("FreeDroidWarn · woheller69 · Apache License 2.0", x, y + 6, 12f, w, k.sub); y += 24
            }
            len = y - y1; u.scrollEnd()
            val now = listOf(Opt.control, Opt.lefty, Opt.sens, Opt.flick, Opt.das, Opt.mv, Opt.sdf, Opt.ghost, Opt.patterns, Opt.calm, Opt.haptic, Opt.motion, Opt.sfx, Opt.music, Opt.previews, Opt.fps, Opt.update, Opt.theme, Opt.lang, Opt.pad, Opt.padAlpha, Opt.guard, Opt.asCount, Opt.asAsk); if (now != was) a.applyOptions()
        }
    }
}

/** 처음 실행: 언어 · 테마 → 조작 방식(직접 해 보기) → 보기 · 준비 끝 */
class FirstRun(a: App) : Screen(a) {
    private var step = 0; private var tm = 0f; override val animating get() = true
    override fun back(): Boolean { if (step > 0) { step--; return true }; if (Opt.ready) { a.go(HomeScreen(a)); return true }; return false }
    private fun done(s: Screen) { Opt.ready = true; Opt.save(); a.go(s) }
    override fun draw(dt: Float) {
        tm += dt; val x = x0; val w = cw; g.text("JustStack", x, g.top + 36, 26f, k.text, Al.L, 800); g.text("${step + 1} / 3", x + w, g.top + 36, 13f, k.sub, Al.R); for (i in 0..2) g.round(x + i * (w + 6) / 3, g.top + 60, (w - 12) / 3, 4f, 2f, if (i <= step) k.accent else k.edge); val before = Opt.control to (Opt.lang to Opt.theme); val by = g.h - g.bottom - 66; var y = u.scrollBegin("fr$step", x, g.top + 78, w, by - g.top - 88, len); val y1 = y; fun head(s: String) { g.fit(T(s), x, y + 14, 20f, w, k.text, Al.L, 800); y += 40 }
        val was = listOf(Opt.lang, Opt.theme, Opt.control, Opt.haptic, Opt.motion, Opt.patterns, Opt.calm)
        when (step) {
            0 -> { head("언어와 모양"); val lg = listOf("auto", "ko", "en"); Opt.lang = lg[u.choice("lang", x, y, w, T("언어"), listOf(T("자동"), "한국어", "English"), max(0, lg.indexOf(Opt.lang)))]; y += 80; val th = listOf("auto", "light", "dark"); Opt.theme = th[u.choice("th", x, y, w, T("테마"), listOf("자동", "라이트", "다크").map { T(it) }, max(0, th.indexOf(Opt.theme)))]; y += 90; a.tiles.prepare(g, k, 24f, Opt.patterns); for (i in 0 until 4) a.tiles.piece(g, Piece(intArrayOf(5, 8, 10, 4)[i], i + 1), x + (i + .5f) * w / 4, y + 40, 20f); y += 96; Opt.patterns = u.toggle("pat", x, y, w, T("무늬 진하게 (색약 보조)"), T("결을 색이 아니라 무늬로도 뚜렷하게 구별"), Opt.patterns); y += 62; Opt.calm = u.toggle("calm", x, y, w, T("번쩍임 · 흔들림 줄이기"), T("흔들림 · 번쩍임 · 조각 튀기 · 바탕 움직임을 끔"), Opt.calm); y += 62 }
            1 -> { head("어떻게 움직일까요?"); for (i in 0..3) { val q = HelpScreen.CONTROL[i]; val t = T(q.second); val h = max(108f, g.paraH(t, w - 122, 12.5f) + 48); if (u.card("c$i", x, y, w, h, Opt.control == i)) Opt.control = i; demo(i, x + 14, y + 14, 80f, h - 28); g.fit(T(q.first), x + 108, y + 22, 16f, w - 120, k.text, Al.L, 700); g.para(t, x + 108, y + 38, w - 122, 12.5f, k.sub); y += h + 10 }; Opt.motion = u.toggle("mot", x, y, w, T("움직임 조작"), T("흔들어 털기 · 휙 기울여 기울이기"), Opt.motion); y += 62; Opt.haptic = u.toggle("hap", x, y, w, T("진동"), T("결마다 다른 느낌으로 울림"), Opt.haptic); y += 62 }
            else -> { head("준비 완료"); y += g.para(T("JustStack 은 결을 잇는 게임입니다. 같은 결을 열두 칸 이어 덩이를 만들고, 줄로 그 덩이를 건드려 녹이세요."), x, y, w, 15f, k.text) + 14; y += g.para(T("폰에서는 손끝 힘으로 칸을 문질러 결을 바꾸고, 흔들어 털고, 두 손가락으로 판을 가를 수 있습니다. 배우기에서 하나씩 해 볼 수 있어요."), x, y, w, 15f, k.text) + 20; if (u.button("les", x, y, w, 52f, T("배우기부터"), 1, 17f)) done(LessonScreen(a)); y += 62; if (u.button("home", x, y, w, 48f, T("첫 화면으로"))) done(HomeScreen(a)); y += 56 }
        }
        len = y - y1; u.scrollEnd(); if (was != listOf(Opt.lang, Opt.theme, Opt.control, Opt.haptic, Opt.motion, Opt.patterns, Opt.calm)) a.applyOptions()
        if (step > 0 && u.button("prev", x, by, w * .32f, 50f, T("이전"))) step--; if (step < 2 && u.button("next", if (step > 0) x + w * .32f + 8 else x, by, if (step > 0) w * .68f - 8 else w, 50f, T("다음"), 1, 17f)) step++
    }
    private var len = 600f
    /** 조작 그림: 손가락이 움직이는 모습 */
    private fun demo(i: Int, x: Float, y: Float, w: Float, h: Float) {
        g.round(x, y, w, h, 10f, k.tray); val c = 9f; a.tiles.prepare(g, k, c, false); val t = tm % 3 / 3; val e = (sin((t * 2 - .5f) * PI.toFloat()) * .5f + .5f); val dx = (e - .5f) * 38; val fx: Float; val fy: Float
        when (i) { 0 -> { a.tiles.piece(g, Piece(5, 1), x + w / 2 + round(dx / c) * c, y + 22, c); fx = x + w / 2 + dx; fy = y + h - 22 }; 1 -> { a.tiles.piece(g, Piece(8, 2), x + w / 2 + (if (t < .5f) -c else c), y + 22, c); for (q in 0..1) { g.round(x + 12 + q * 32, y + h - 34, 26f, 24f, 7f, if ((t < .5f) == (q == 0)) k.accent else k.panel2); g.text(if (q == 0) "‹" else "›", x + 25 + q * 32, y + h - 23, 16f, if ((t < .5f) == (q == 0)) k.onAccent else k.text, Al.C, 700) }; return }
            3 -> { val on = t > .55f; val bx = x + w / 2 - 4.5f * c + 4.5f; val by = y + h - 6; for (q in 0 until 8) if (q !in 3..4) a.tiles.draw(g, bx + q * c, by - c, c, 1 + q % 3, 0, false); for (q in 0..1) for (r in 0..1) { val m = (if (q > 0) 1 else 2) or (if (r == 0) 4 else 8); if (on) a.tiles.draw(g, bx + (3 + q) * c, by - (r + 1) * c, c, 2, m, false) else a.tiles.ghost(g, k, bx + (3 + q) * c, by - (r + 1) * c, c, 2, m, .18f) }; if (!on) a.tiles.piece(g, Piece(4, 2), x + w / 2, y + 20, c); if (t < .36f || t > .56f) return; fx = bx + 4 * c; fy = by - c }
            else -> { val down = t > .72f; a.tiles.piece(g, Piece(3, 3), x + w / 2 + round(dx / c) * c * .8f, if (down) y + h - 14 else y + 20, c); fx = x + w / 2 + dx * .8f; fy = y + h * .55f; if (down) return } }
        g.dot(fx, fy, 11f, alpha(k.accent, .35f)); g.dot(fx, fy, 6f, k.accent)
    }
}
