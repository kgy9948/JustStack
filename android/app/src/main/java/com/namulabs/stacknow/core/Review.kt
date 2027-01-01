// 복기 (src/Core/Review.cs 를 그대로 옮김): 조각마다 놓을 수 있던 모든 자리를 실제 규칙으로 놓아 보고, 살리지 못한 때와 가장 크게 지운 때를 고른다
package com.namulabs.stacknow.core

import kotlin.math.abs

/** 되짚어 볼 순간 하나. good = 잘 둔 수. at = 그때의 판, to = 놓았으면 좋았을 자리, held = 홀드를 먼저 씀 */
class Moment(val good: Boolean, val tick: Int, val piece: Int, val cells: Int, val did: Int, val at: Game, val to: Place?, val held: Boolean)

object Review {
    const val WINDOW = 6; const val GAP = 4; const val MOST = 5; fun least(w: Int) = w * 3 / 2
    private class Seen(val g: Game, val tick: Int, val removed: Int) { var best = 0; var to: Place? = null; var held = false }

    /** 오래 걸릴 수 있으니 화면과 다른 갈래에서 부름 */
    fun run(r: Replay, stop: () -> Boolean = { false }, part: (Float) -> Unit = {}): List<Moment> {
        val p = Player(r); val l = ArrayList<Seen>(); val a = Assist(); var last = -1
        while (!p.ended) {
            val g = p.s.me; if (g.phase == Phase.Play && g.hasPiece && g.pieces != last) { last = g.pieces; l.add(look(g, a)); part(minOf(1f, g.tick / maxOf(1, r.ticks).toFloat())); if (stop()) return emptyList() }
            p.step(); p.s.me.events.clear(); p.s.foe?.events?.clear()
        }
        val end = p.s.me.removed; val n = l.size
        fun did(i: Int, k: Int) = (if (i + k < n) l[i + k].removed else end) - l[i].removed
        val o = ArrayList<Moment>()
        fun lost(i: Int): Int { var m = 0; for (k in i until minOf(n, i + WINDOW)) m = maxOf(m, did(k, 1)); return l[i].best - m }
        for (i in (0 until n).filter { lost(it) >= least(r.cfg.width) }.sortedWith(compareByDescending<Int> { lost(it) }.thenBy { it })) { if (o.size >= MOST) break; if (o.any { abs(it.piece - i) < GAP }) continue; o.add(Moment(false, l[i].tick, i, l[i].best, did(i, 1), l[i].g, l[i].to, l[i].held)) }
        var top = -1; for (i in 0 until n) if (did(i, 1) >= 24 && (top < 0 || did(i, 1) > did(top, 1))) top = i; if (top >= 0 && o.none { it.piece == top }) o.add(Moment(true, l[top].tick, top, did(top, 1), did(top, 1), l[top].g, null, false))
        return o.sortedBy { it.piece }
    }
    private fun look(g: Game, a: Assist): Seen {
        val s = Seen(g.copy(), g.tick, g.removed); tryAll(s, s.g, a, false); if (!g.cfg.noHold) { val h = s.g.copy(); h.release(Act.Hold); h.press(Act.Hold); h.release(Act.Hold); if (h.hasPiece && h.phase == Phase.Play && h.cur != g.cur) tryAll(s, h, a, true) }; return s
    }
    private fun tryAll(s: Seen, g: Game, a: Assist, held: Boolean) { for (t in a.find(g)) { if (t.half == 0) continue; val n = drop(g, t); if (n > s.best) { s.best = n; s.to = t; s.held = held } } }
    /** 그 자리에 놓으면 울림까지 모두 몇 칸이 사라지는가 */
    fun drop(g: Game, t: Place): Int { val c = g.copy(); c.x = t.x; c.y = t.y; c.r = t.r; val was = c.removed; c.hardDrop(); var k = 0; while (k++ < 4000 && c.phase == Phase.Clearing) c.step(); return c.removed - was }
}
