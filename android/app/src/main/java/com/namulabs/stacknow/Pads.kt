// 화면 단추: 놓는 자리(처음 배치 · 직접 옮긴 배치) 계산과 손가락 → 단추 상태. 화면 · 게임과 떨어져 있어 따로 시험함 (PadsTest)
package com.namulabs.stacknow

import com.namulabs.stacknow.core.Act
import kotlin.math.*

class Btn(val id: String, val x: Float, val y: Float, val w: Float, val h: Float, val act: Act? = null, val pad: Boolean = false, val on: () -> Unit = {}) {
    fun hit(a: Float, b: Float, m: Float = 3f) = a >= x - m && a < x + w + m && b >= y - m && b < y + h + m
    /** 누르고 있는 동안 이어지는 단추인가 (손가락을 미끄러뜨려 옮겨 탈 수 있음) */
    val hold get() = act == Act.Left || act == Act.Right || act == Act.Soft
    fun move(nx: Float, ny: Float, k: Float = 1f): Btn { val nw = w * k; val nh = h * k; return Btn(id, nx - nw / 2, ny - nh / 2, nw, nh, act, pad, on) }
    val cx get() = x + w / 2; val cy get() = y + h / 2
}
class Box(val x: Float, val y: Float, val w: Float, val h: Float) { fun cuts(b: Btn) = b.x < x + w && x < b.x + b.w && b.y < y + h && y < b.y + b.h }

/**
 * 손가락마다 어느 단추를 누르고 있는지. 같은 동작을 두 손가락이 눌러도 마지막 손가락이 떨어질 때 한 번만 뗌.
 * 이동 · 천천히 내리기는 손가락을 떼지 않고 옆 단추로 미끄러져 옮길 수 있고, 단추에서 멀리 벗어나면 뗀 것으로 침 (돌아오면 다시 누름).
 * 회전 · 바로 내리기는 처음 짚은 때만 듣고, 미끄러져 들어온 손가락으로는 절대 눌리지 않음
 */
class PadKeys(private val press: (Act) -> Unit, private val release: (Act) -> Unit, private val feel: () -> Unit = {}) {
    private class F(var btn: Btn?, val slides: Boolean); private val by = LinkedHashMap<Int, F>(); private val n = IntArray(Act.entries.size)
    val any get() = by.isNotEmpty()
    private fun add(b: Btn) { val a = b.act ?: return; if (n[a.ordinal]++ == 0) press(a) }
    private fun drop(b: Btn) { val a = b.act ?: return; if (n[a.ordinal] > 0 && --n[a.ordinal] == 0) release(a) }
    fun down(id: Int, b: Btn) { up(id); by[id] = F(b, b.hold); feel(); add(b) }
    fun move(id: Int, x: Float, y: Float, all: List<Btn>) {
        val f = by[id] ?: return; if (!f.slides) return; val c = f.btn; if (c != null && c.hit(x, y, 3f)) return
        val o = all.lastOrNull { it.pad && it.hold && it.hit(x, y, 3f) }; if (o != null) { if (o.act == c?.act) { f.btn = o; return }; c?.let { drop(it) }; f.btn = o; feel(); add(o); return }
        if (c != null && !c.hit(x, y, LEAVE)) { drop(c); f.btn = null }
    }
    fun up(id: Int): Boolean { val f = by.remove(id) ?: return false; f.btn?.let { drop(it) }; return true }
    fun clear() { for (id in by.keys.toList()) up(id) }
    fun has(id: Int) = id in by; fun on(b: Btn) = by.values.any { it.btn?.id == b.id }
    /** 시작 세기가 끝났거나 다시 이어 할 때: 그동안 누르고 있던 이동 단추를 이제 누름 */
    fun again() { val seen = HashSet<Act>(); for (f in by.values) { val b = f.btn ?: continue; if (b.hold && seen.add(b.act!!)) press(b.act) } }
    companion object { const val LEAVE = 26f }
}

object Pads {
    const val GAP = 7f
    /** 화면 모양마다 배치가 따로: 세로 p · 가로 l, 태블릿이면 뒤에 t */
    fun shape(g: Gfx) = (if (g.wideScreen) "l" else "p") + (if (g.dp >= 600) "t" else "")
    private fun name(c: Int) = when (c) { 1 -> "buttons"; 2 -> "aim"; else -> "assist" }
    fun key(c: Int, g: Gfx) = "pad." + name(c) + "." + shape(g)

    /**
     * 처음 배치. area = 단추를 놓아도 되는 곳(세로: 화면 폭 전체, 아래에 붙임), side = 가로 화면에서 판 옆 너비 (세로면 0). s = 크기
     * 1 단추: ◀ ▶ / ▼ 180° · ↺ ↻ / 홀드 ⤓ — old 는 1.3 까지의 배치. 2 짚어 놓기 · 3 어시스트: 아래 한 줄
     */
    fun base(c: Int, a: Box, side: Float, s: Float, left: Boolean, old: Boolean, ask: Boolean, noHold: Boolean): List<Btn> {
        val out = ArrayList<Btn>(); val b = a.y + a.h; val wide = side > 0
        fun add(id: String, x: Float, y: Float, w: Float, h: Float, act: Act?) { out.add(Btn(id, if (left) a.x * 2 + a.w - x - w else x, y, w, h, act, true)) }
        if (c == 1 && old) {
            val u = min(62f * s, ((if (wide) side * 2 else a.w) - 24) / 6.1f); val r = 124f * s; val y = b - r; val u2 = (r - 6) / 2; val x = a.x
            add("left", x, y, u * 1.1f, r, Act.Left); add("right", x + u * 2.1f + 12, y, u * 1.1f, r, Act.Right); add("soft", x + u * 1.1f + 6, y + u2 + 6, u, u2, Act.Soft); add("flip", x + u * 1.1f + 6, y, u, u2, Act.Flip)
            val q = a.x + a.w - u * 2.6f - 6; add("ccw", q, y, u * 1.3f, u2, Act.Ccw); add("cw", q + u * 1.3f + 6, y, u * 1.3f, u2, Act.Cw); add("hard", q, y + u2 + 6, u * 2.6f + 6, u2, Act.Hard)
        } else if (c == 1) {
            val half = if (wide) side else (a.w - 16) / 2; val cw = min((half - GAP) / 2, 80f * s); val h1 = 68f * s; val h2 = 60f * s; val y1 = b - h2 - GAP - h1; val y2 = b - h2; val all = cw * 2 + GAP; val x = a.x; val q = a.x + a.w - all
            add("left", x, y1, cw, h1, Act.Left); add("right", x + cw + GAP, y1, cw, h1, Act.Right); val sw = (all - GAP) * .62f; add("soft", x, y2, sw, h2, Act.Soft); add("flip", x + sw + GAP, y2, all - GAP - sw, h2, Act.Flip)
            add("ccw", q, y1, cw, h1, Act.Ccw); add("cw", q + cw + GAP, y1, cw, h1, Act.Cw); if (noHold) add("hard", q, y2, all, h2, Act.Hard) else { val hw = (all - GAP) * .38f; add("hold2", q, y2, hw, h2, Act.Hold); add("hard", q + hw + GAP, y2, all - GAP - hw, h2, Act.Hard) }
        } else if (c == 2 || c == 3) {
            val ids = if (c == 2) arrayListOf("ccw", "flip", "cw", "hold2") else if (ask) arrayListOf("rot", "alt", "ok", "hold2") else arrayListOf("rot", "alt", "hold2"); if (noHold) ids.remove("hold2"); val h = 60f * s; val n = ids.size; val act = mapOf("ccw" to Act.Ccw, "flip" to Act.Flip, "cw" to Act.Cw, "hold2" to Act.Hold)
            if (wide) { val w = min((side - GAP) / 2, 92f * s); for (i in 0 until n) { val l = i < (n + 1) / 2; val k = if (l) i else n - 1 - i; val cw = if (l) k * (w + GAP) else a.w - w - k * (w + GAP); add(ids[i], a.x + cw, b - h, w, h, act[ids[i]]) } }
            else { val w = min((a.w - GAP * (n - 1)) / n, 132f * s); val gp = (a.w - w * n) / max(1, n - 1); for (i in 0 until n) add(ids[i], a.x + i * (w + min(gp, GAP * 6)) + max(0f, (a.w - w * n - min(gp, GAP * 6) * (n - 1)) / 2), b - h, w, h, act[ids[i]]) }
        }
        return out
    }

    /** 옮긴 자리: 이름=가운데 x(너비에 대한 비율),바닥에서 가운데까지(짧은 변에 대한 비율),크기 */
    class Spot(val x: Float, val y: Float, val k: Float)
    fun read(t: String): Map<String, Spot> = t.split(';').mapNotNull { p -> val v = p.substringAfter('=', "").split(',').mapNotNull { it.toFloatOrNull()?.takeIf { f -> f.isFinite() } }; if (v.size != 3) null else p.substringBefore('=') to Spot(v[0].coerceIn(0f, 1f), v[1].coerceIn(0f, 2f), v[2].coerceIn(MIN, MAX)) }.toMap()
    fun write(m: Map<String, Spot>) = m.entries.joinToString(";") { "${it.key}=" + String.format(java.util.Locale.US, "%.4f,%.4f,%.3f", it.value.x, it.value.y, it.value.k) }
    const val MIN = .5f; const val MAX = 2f

    /** 막는 곳(판 · 홀드 · 다음 …)과 겹치면 가장 가까운 빈 곳으로 밀고, 그래도 안 되면 줄임. 화면 밖으로는 나가지 않음 */
    fun fit(b0: Btn, block: List<Box>, a: Box): Btn {
        var far: Btn? = null; var b = b0; if (b.w > a.w || b.h > a.h) b = b.move(b.cx, b.cy, min(a.w / b.w, a.h / b.h)); fun inside(q: Btn) = q.move(q.cx.coerceIn(a.x + q.w / 2, max(a.x + q.w / 2, a.x + a.w - q.w / 2)), q.cy.coerceIn(a.y + q.h / 2, max(a.y + q.h / 2, a.y + a.h - q.h / 2)))
        for (step in 0 until 40) {
            b = inside(b); if (block.none { it.cuts(b) }) return b
            // 막는 상자들의 가장자리에 맞춘 자리 가운데 가장 가까운 빈 곳
            var best: Btn? = null; var bd = 1e9f; val xs = arrayListOf(b.cx); val ys = arrayListOf(b.cy); for (o in block) { xs.add(o.x - b.w / 2 - .5f); xs.add(o.x + o.w + b.w / 2 + .5f); ys.add(o.y - b.h / 2 - .5f); ys.add(o.y + o.h + b.h / 2 + .5f) }
            for (x in xs) for (y in ys) { val q = b.move(x, y); if (q.x < a.x - .01f || q.x + q.w > a.x + a.w + .01f || q.y < a.y - .01f || q.y + q.h > a.y + a.h + .01f || block.any { it.cuts(q) }) continue; val d = hypot(x - b.cx, y - b.cy); if (d < bd) { bd = d; best = q } }
            if (best != null && bd < max(b.w, b.h) * 2.2f) return best; if (far == null) far = best; b = b.move(b.cx, b.cy, .93f)
        }
        return far ?: b   // 가까이에는 없으면 멀더라도 빈 곳으로
    }
}
