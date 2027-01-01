// 오늘의 판 · 도전장 화면 (PC 판 src/DailyScreen.cs 와 같은 내용). 아무것도 서버에 보내지 않음
package com.namulabs.stacknow

import com.namulabs.stacknow.core.*
import java.time.LocalDate
import java.time.format.DateTimeFormatter
import java.util.Locale
import kotlin.math.max

/** 주문 한 장을 글로 */
fun Order.text(): String = when (t) {
    Ask.Grain -> I18n.f(when (grain) { 1 -> "물결 {0}칸 지우기"; 2 -> "나뭇결 {0}칸 지우기"; else -> "돌결 {0}칸 지우기" }, need); Ask.Melt -> I18n.f("한 수에 {0}칸 녹이기", need); Ask.Echo -> T("울림 일으키기"); Ask.Lines -> I18n.f("한 번에 {0}줄 지우기", need); Ask.Streak -> I18n.f("{0}번 이어 지우기", need)
}

class DailyScreen(a: App) : Screen(a) {
    private val today: Int = Daily.day(); private var day: Int = today; private var t: Ticket? = null; private var msg: String? = null; private var len = 1200f
    override fun back(): Boolean { a.go(HomeScreen(a)); return true }
    private fun clip() = a.act.getSystemService(android.content.Context.CLIPBOARD_SERVICE) as android.content.ClipboardManager
    fun paste(s: String?) { t = Ticket.read(s); msg = if (t == null) "복사해 둔 글에서 도전장(JS1-…)을 찾지 못했습니다" else null; if (t == null) a.sfx.play(Snd.Deny) }
    override fun draw(dt: Float) {
        title("오늘의 판", "날짜마다 하나. 어느 기기에서나 같은 규칙, 같은 조각 차례입니다"); val two = g.wideScreen; val x = if (two) g.left + 18 else x0; val w = if (two) full * .56f else cw; val rx = x + w + 24; val rw = full - w - 24; val c = Daily.of(day)
        var y = u.scrollBegin("day", x, top, w, g.h - top - g.bottom - 8, len); val y1 = y
        g.round(x, y, w, 212f, 16f, k.panel); g.frame(x + .5f, y + .5f, w - 1, 211f, 16f, if (day == today) k.accent else k.edge, if (day == today) 2f else 1f); g.fit((if (day == today) T("오늘") + " · " else "") + nice(Daily.date(day), true), x + 18, y + 24, 13.5f, w - 36, k.accent, Al.L, 700); g.fit(Menu.title(c), x + 18, y + 52, 21f, w - 36, k.text, Al.L, 800); g.fit(detail(c).ifEmpty { T("기본 규칙") }, x + 18, y + 77, 13f, w - 36, k.sub)
        if (u.button("start", x + 18, y + 94, w - 36, 52f, T(if (day == today) "시작" else "이 날의 판 시작"), 1, 17f)) { u.scrollEnd(); a.go(PlayScreen.day(a, day) { DailyScreen(a) }); return }
        val r = Store.day(day, false); val q = Store.day(day, true); g.fit(if (r == null && q == null) T("아직 하지 않았습니다") else listOfNotNull(r?.let { line(c, it) }, q?.let { T("어시스트") + "  " + line(c, it) }).joinToString("   |   "), x + 18, y + 168, 13f, w - 36, if (r == null && q == null) k.sub else k.text, Al.L, 600); g.fit(T("지난 날의 판도 언제든 할 수 있습니다"), x + 18, y + 192, 11.5f, w - 36, k.sub); y += 224
        val rv = u.toggle("rival", x, y, w, T("내 최고 기록과 나란히"), T("가장 잘한 판을 옆에서 함께 돌리고 얼마나 앞섰는지 보여 줌"), Opt.rival); if (rv != Opt.rival) { Opt.rival = rv; Opt.save() }; y += 68
        if (!two) y += dare(x, y, w) + 14
        g.text(T("지난 날"), x, y + 10, 15.5f, k.text, Al.L, 800); y += 30; val t0 = Daily.date(today)
        for (i in 0 until 14) { val d = Daily.day(t0.minusDays(i.toLong())); val e = Daily.of(d); val b = Store.dayBest(d, false) ?: Store.dayBest(d, true); if (u.card("d$i", x, y, w, 50f, d == day)) { day = d; u.scrollTop("day") }; g.fit(nice(Daily.date(d), false), x + 14, y + 25, 14f, 60f, k.text, Al.L, 700); g.fit(Menu.title(e), x + 78, y + 16, 13.5f, w - 196, k.text, Al.L, 600); g.fit(detail(e).ifEmpty { T("기본 규칙") }, x + 78, y + 35, 11.5f, w - 196, k.sub); if (b != null) { g.fit(Store.show(e.mode, b.value), x + w - 36, y + 25, 14.5f, 76f, k.accent, Al.R, 700); g.text("✓", x + w - 18, y + 25, 15f, k.good, Al.C, 800) } else g.text("–", x + w - 18, y + 25, 14f, k.sub, Al.C); y += 56 }
        len = y - y1 + 10; u.scrollEnd(); if (two) dare(rx, top, rw)
    }
    /** 도전장 칸. 돌려주는 값 = 높이 */
    private fun dare(x: Float, y0: Float, w: Float): Float {
        var y = y0; g.text(T("도전장"), x, y + 12, 17f, k.text, Al.L, 800); y += 30; y += g.para(T("한 판을 마치고 결과 화면에서 '도전장'을 누르면 그 판의 규칙 · 조각 차례 · 내 기록이 짧은 글로 복사됩니다. 친구에게 보내면 똑같은 판으로 겨룹니다."), x, y, w, 13f, k.sub) + 12
        if (u.button("paste", x, y, w, 46f, T("복사해 둔 도전장 열기"), 0, 14.5f)) paste(runCatching { clip().primaryClip?.getItemAt(0)?.coerceToText(a.act)?.toString() }.getOrNull()); y += 54; msg?.let { y += g.para(T(it), x, y, w, 13f, k.bad, 600) + 8 }
        t?.let { q -> val c = q.cfg; g.round(x, y, w, 156f, 16f, k.panel); g.frame(x + .5f, y + .5f, w - 1, 155f, 16f, k.accent, 2f); g.fit(Menu.title(c), x + 16, y + 24, 16.5f, w - 32, k.text, Al.L, 800); g.fit(detail(c).ifEmpty { T("기본 규칙") }, x + 16, y + 46, 12f, w - 32, k.sub); g.fit(I18n.f("이길 기록 {0}", Store.show(c.mode, q.value.toDouble())), x + 16, y + 73, 16f, w - 32, k.accent, Al.L, 800); if (u.button("dare", x + 16, y + 92, w - 32, 50f, T("도전 시작"), 1, 16f)) a.go(PlayScreen.dare(a, q) { DailyScreen(a) }); y += 166 }
        return y - y0
    }
    companion object {
        fun nice(d: LocalDate, year: Boolean): String = d.format(if (I18n.english) DateTimeFormatter.ofPattern(if (year) "MMM d, yyyy" else "MMM d", Locale.US) else DateTimeFormatter.ofPattern(if (year) "yyyy년 M월 d일" else "M월 d일", Locale.US))
        fun detail(c: Config): String = listOf(when (c.mode) { Mode.Sprint -> I18n.f("{0}줄", c.goal); Mode.Timed -> I18n.f("{0}초", c.seconds); else -> "" }, Menu.variant(c)).filter { it.isNotEmpty() }.joinToString(" · ")
        private fun line(c: Config, r: DayRec) = (r.best?.let { T("최고") + " " + Store.show(c.mode, it.value) + "  ·  " } ?: "") + (if (r.first >= 0) T("첫 판") + " " + Store.show(c.mode, r.first) + "  ·  " else "") + I18n.f("{0}번 했음", r.tries)
    }
}
