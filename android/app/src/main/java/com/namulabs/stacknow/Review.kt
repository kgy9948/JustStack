// 다시 보기 화면의 복기 칸: 놓친 자리로 가서 보여 주고, 놓아 보고, 그 순간부터 이어 둠 (PC 판 src/PlayMore.cs 와 같은 내용)
package com.namulabs.stacknow

import com.namulabs.stacknow.core.*
import kotlin.concurrent.thread
import kotlin.math.max
import kotlin.math.min

class ReviewBox(private val a: App, private val replay: Replay) {
    @Volatile private var found: List<Moment>? = null; @Volatile private var part = 0f; @Volatile private var stop = false; private var th: Thread? = null
    var open = false; private set; var at = -1; private set; var view: Game? = null; private set; private var acc = 0f; val moments get() = found
    val now get() = found?.getOrNull(at)
    fun start() { open = true; stop = false; if (found == null && th?.isAlive != true) th = thread(isDaemon = true, name = "review", priority = Thread.NORM_PRIORITY - 1) { val l = runCatching { Review.run(replay, { stop }, { part = it }) }.onFailure { android.util.Log.w("JustStack", "review: $it") }.getOrDefault(emptyList()); if (!stop) found = l } }
    fun close() { stop = true }
    fun hide() { open = false; off() }
    /** 보여 주던 순간을 접고 원래 다시 보기로 */
    fun off() { view = null; at = -1 }
    fun show(i: Int): Moment? { val m = found?.getOrNull(i) ?: return null; at = i; val c = m.at.copy(); if (m.held) { c.press(Act.Hold); c.release(Act.Hold) }; c.events.clear(); view = c; acc = 0f; return m }
    val placed get() = view.let { it != null && it.pieces != now?.at?.pieces }
    fun drop() { var c = view ?: return; val m = now ?: return; val t = m.to ?: return; if (placed) { show(at); c = view!! }; c.x = t.x; c.y = t.y; c.r = t.r; c.hardDrop(); acc = 0f }
    fun step(dt: Float) { val c = view ?: return; if (c.phase != Phase.Clearing) { acc = 0f; return }; acc += dt * Spec.TPS; while (acc >= 1 && c.phase == Phase.Clearing) { acc--; c.step() } }

    fun height(wide: Boolean) = if (!open) 42f else if (wide) 240f else 112f
    /** go = 그 순간으로 · play = 이어서 재생 · on = 이어 두기 */
    fun draw(x: Float, y: Float, w: Float, wide: Boolean, go: (Int) -> Unit, play: () -> Unit, on: () -> Unit) {
        val g = a.g; val k = a.skin; val u = a.ui; if (!open) { if (u.button("rev", x, y, w, 42f, T("복기"), 0, 14.5f)) start(); return }
        val h = height(wide); g.round(x, y, w, h, 14f, alpha(k.panel, .97f)); g.frame(x + .5f, y + .5f, w - 1, h - 1, 14f, k.edge); val l = found
        if (l == null) { g.fit(T("한 수씩 되짚어 보는 중…"), x + w / 2, y + 30, 14f, w - 24, k.text, Al.C, 700); g.round(x + 16, y + 50, w - 32, 7f, 3.5f, k.edge); g.round(x + 16, y + 50, max(7f, (w - 32) * part), 7f, 3.5f, k.accent); g.para(T("조각마다 놓을 수 있던 자리를 모두 놓아 봅니다. 그동안 다시 보기는 그대로 볼 수 있습니다."), x + 16, y + 66, w - 32, 11.5f, k.sub); return }
        if (l.isEmpty()) { g.para(T("훨씬 많이 지울 수 있던 때가 없었습니다."), x + 16, y + 16, w - 32, 13.5f, k.text); if (u.button("cont", x + 10, y + h - 50, w - 20, 42f, T("지금 모습에서 이어 두기"), 0, 13.5f)) on(); return }
        val m = now; if (u.button("rprev", x + 8, y + 9, 42f, 44f, "‹", 0, 20f)) go(if (at <= 0) l.size - 1 else at - 1); if (u.button("rnext", x + w - 50, y + 9, 42f, 44f, "›", 0, 20f)) go(if (at < 0) 0 else (at + 1) % l.size); val cx = x + w / 2; val tw = w - 112
        val head: String; val sub: String
        if (m == null) { val n = l.count { !it.good }; head = if (n == 0) T("훨씬 많이 지울 수 있던 때가 없었습니다.") else I18n.f("훨씬 많이 지울 수 있던 때 {0}곳", n); sub = T("‹ › 로 그 순간을 봅니다") }
        else { head = Store.time(m.tick).substringBefore('.') + "  " + (if (m.good) I18n.f("잘 둔 수: {0}칸을 한 번에", m.cells) else I18n.f("{0}칸을 지울 수 있었습니다", m.cells)); sub = "${at + 1} / ${l.size}  ·  " + (if (m.good) T("이 판에서 가장 크게 지운 수") else I18n.f(if (m.held) "홀드를 써서 · 실제로는 {0}칸" else "실제로는 {0}칸", m.did)) }
        if (wide) { val q = g.para(head, x + 14, y + 62, w - 28, 14f, k.text, 700); g.para(sub, x + 14, y + 66 + q, w - 28, 12f, k.sub) } else { g.fit(head, cx, y + 22, 14f, tw, if (m?.good == true) k.good else k.text, Al.C, 700); g.fit(sub, cx, y + 42, 12f, tw, k.sub, Al.C) }
        // 가로 화면은 칸이 좁아 단추를 위아래로
        val bw = if (wide) w - 20 else (w - 28) / 2; val by = y + h - (if (wide) 98 else 50); val cx2 = if (wide) x + 10 else x + 18 + bw; val cy2 = if (wide) by + 48 else by
        if (m == null) { if (u.button("cont", x + 10, y + h - 50, w - 20, 42f, T("지금 모습에서 이어 두기"), 0, 13.5f)) on(); return }
        if (u.button("drop", x + 10, by, bw, 42f, T(if (m.to == null) "이 수 보기" else if (placed) "다시 놓아 보기" else "놓아 보기"), 1, 13.5f)) { if (m.to == null) play() else drop() }; if (u.button("cont", cx2, cy2, bw, 42f, T("여기서 이어 두기"), 0, 13.5f)) on()
    }
}
