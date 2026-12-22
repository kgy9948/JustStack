// 컴퓨터 상대 (src/Core/Bot.cs 를 그대로 옮김)
package com.namulabs.stacknow.core

import kotlin.math.abs
import kotlin.math.max
import kotlin.math.min

class Bot(skill: Int, seed: Long) {
    class Plan(@JvmField val hold: Boolean, @JvmField val rot: Int, @JvmField val x: Int, @JvmField val n: Int, @JvmField var score: Double)
    val skill = skill.coerceIn(1, 5); private val rng = Rng(seed xor 0xB07L); private var next = 0; private var planFor = -1; private var plan = Plan(false, 0, 0, 0, 0.0); private var held = false
    var fourWide = false; var pace = intArrayOf(0, 460, 300, 190, 120, 72)[this.skill]
    private val rows = IntArray(Game.H); private val tmp = IntArray(Game.H); private val tmp2 = IntArray(Game.H); private var half = 0; private var dropY = 0
    private val order = Comparator<Plan> { a, b -> val c = b.score.compareTo(a.score); if (c != 0) c else a.n.compareTo(b.n) }

    fun step(g: Game) {
        if (g.phase != Phase.Play || !g.hasPiece) return
        if (planFor != g.pieces) { planFor = g.pieces; plan = think(g); held = false; next = g.tick + pace / 2 }
        if (g.tick < next) return; val step = max(4, pace / 10)
        if (plan.hold && !held) { held = true; tap(g, Act.Hold); next = g.tick + step; return }
        if (g.r != plan.rot) { val d = (plan.rot - g.r) and 3; val r0 = g.r; tap(g, if (d == 1) Act.Cw else if (d == 3) Act.Ccw else Act.Flip); next = g.tick + step; if (g.r != r0) return }
        else if (g.x != plan.x) { val x0 = g.x; tap(g, if (g.x < plan.x) Act.Right else Act.Left); next = g.tick + step; if (g.x != x0) return }
        if (g.cfg.grain && skill >= 2) useSkills(g)
        tap(g, Act.Hard)
    }
    /** 입력을 기록하며 두게 할 때 (시험) */
    @JvmField var press: ((Act, Boolean) -> Unit)? = null
    private fun tap(g: Game, a: Act) { val p = press; if (p != null) { p(a, true); p(a, false) } else { g.press(a); g.release(a) } }

    private fun useSkills(g: Game) {
        if (g.charge[2] >= Spec.COST && !g.rootArmed) {
            val y = g.ghostY(); var under = 0; val c = Spec.cells[g.cur.shape][g.r]
            for (p in c) { val px = p and 7; val py = p shr 3; var k = 1; while (k <= Spec.ROOT && y + py - k >= 0 && !g.filled(g.x + px, y + py - k) && c.none { it == px + (py - k) * 8 && py - k >= 0 }) { under++; k++ } }
            if (under >= 2 || (under >= 1 && g.charge[2] >= Spec.CAP)) tap(g, Act.Wood)
        }
        if (g.charge[1] >= Spec.COST) { read(g, rows); val a = eval(rows, g.w, false); val c = g.copy(); if (c.tilt(g.facing)) { read(c, tmp); if (eval(tmp, g.w, false) > a + 6) tap(g, Act.Water) } }
    }
    private fun read(g: Game, rows: IntArray) { for (y in 0 until Game.H) { var m = 0; val o = y * g.w; for (x in 0 until g.w) if (g.g[o + x] != 0) m = m or (1 shl x); rows[y] = m } }

    fun think(g: Game): Plan {
        read(g, rows); val best = ArrayList<Plan>(); val slot = g.slots[g.sel]
        val hold = if (g.cfg.noHold || g.holdUsed) -1 else if (slot.full) slot.p!!.shape else if (g.queue.size > 0) g.queue[0].shape else -1
        val nx1 = if (g.queue.size > 0) g.queue[0].shape else -1; val nx2 = if (g.queue.size > 1) g.queue[1].shape else -1
        search(g, g.cur.shape, g.cur.grain, false, best); if (hold >= 0) search(g, hold, if (slot.full) slot.p!!.grain else g.queue[0].grain, true, best)
        if (best.isEmpty()) return Plan(false, g.r, g.x, 0, 0.0); best.sortWith(order)
        if (skill >= 3 && nx1 >= 0) {
            val n = min(best.size, if (fourWide) 40 else if (skill == 3) 5 else 10)
            for (i in 0 until n) {
                val p = best[i]; val shape = if (p.hold) hold else g.cur.shape; drop(rows, tmp, g.w, shape, p.rot, p.x, g.riftOn); val l1 = half
                val nx = if (p.hold && !slot.full) nx2 else nx1; var b2 = -1e9; if (nx >= 0) b2 = bestOf(tmp, g.w, nx, g.riftOn)
                val other = if (p.hold) g.cur.shape else if (slot.full) slot.p!!.shape else nx2; if (other >= 0) b2 = max(b2, bestOf(tmp, g.w, other, g.riftOn))
                p.score = (if (fourWide) (if (l1 > 0) 100.0 else 0.0) else lineValue(l1)) + b2 + (p.score * 0.15)
            }
            while (best.size > n) best.removeAt(best.size - 1); best.sortWith(order)
        }
        val slip = when (skill) { 1 -> 30; 2 -> 12; 3 -> 4; else -> 0 }; return if (best.size > 3 && rng.next(100) < slip) best[1 + rng.next(3)] else best[0]
    }
    private fun lineValue(h: Int) = if (h <= 0) 0.0 else if (skill >= 4) (if (h < 4) 0.4 else h * 1.6) else h * 1.2

    private fun search(g: Game, shape: Int, grain: Int, hold: Boolean, into: ArrayList<Plan>) {
        for (r in 0 until 4) {
            if (r > 0 && dup[shape][r]) continue
            for (x in -5 until g.w) {
                if (!drop(rows, tmp, g.w, shape, r, x, g.riftOn)) continue; val y = dropY
                var s = (if (fourWide) (if (half > 0) 100.0 else 0.0) else lineValue(half)) + eval(tmp, g.w, fourWide)
                if (g.cfg.grain && skill >= 3) for (p in Spec.cells[shape][r]) { val px = x + (p and 7); val py = y + (p shr 3); s += 0.12 * (touch(g, px - 1, py, grain) + touch(g, px + 1, py, grain) + touch(g, px, py - 1, grain)) }
                into.add(Plan(hold, r, x, into.size, s))
            }
        }
    }
    private fun touch(g: Game, x: Int, y: Int, a: Int) = if (x < 0 || y < 0 || x >= g.w || y >= Game.H) 0 else if (g.g[g.at(x, y)] == a) 1 else 0
    private fun bestOf(from: IntArray, w: Int, shape: Int, rift: Boolean): Double {
        var b = -1e9; for (r in 0 until 4) { if (r > 0 && dup[shape][r]) continue; for (x in -5 until w) if (drop(from, tmp2, w, shape, r, x, rift)) b = max(b, (if (fourWide) (if (half > 0) 100.0 else 0.0) else lineValue(half)) + eval(tmp2, w, fourWide)) }; return b
    }
    private fun hit(rows: IntArray, b: IntArray, x: Int, y: Int): Boolean {
        for (k in 0 until 6) { if (b[k] == 0) continue; if (y + k < 0) return true; val m = if (x >= 0) b[k] shl x else b[k] ushr -x; if (y + k < rows.size && (rows[y + k] and m) != 0) return true }; return false
    }
    private fun drop(rows: IntArray, to: IntArray, w: Int, shape: Int, r: Int, x: Int, rift: Boolean): Boolean {
        half = 0; dropY = 0; val full = (1 shl w) - 1; val b = bits[shape][r]
        for (k in 0 until 6) { if (b[k] == 0) continue; if (x < 0 && (b[k] and ((1 shl -x) - 1)) != 0) return false; val m = if (x >= 0) b[k] shl x else b[k] ushr -x; if ((m and full.inv()) != 0) return false }
        var y = Spec.VISIBLE; if (hit(rows, b, x, y)) return false; while (!hit(rows, b, x, y - 1)) y--; dropY = y; rows.copyInto(to)
        for (k in 0 until 6) if (b[k] != 0 && y + k < rows.size) to[y + k] = to[y + k] or (if (x >= 0) b[k] shl x else b[k] ushr -x)
        if (!rift) { var d = 0; for (i in to.indices) if (to[i] == full) half += 2 else to[d++] = to[i]; while (d < to.size) to[d++] = 0 }
        else {
            val lo = (1 shl w / 2) - 1; val hi = full and lo.inv(); var d1 = 0; var d2 = 0
            for (i in to.indices) { val v = to[i]; to[i] = 0; if ((v and lo) == lo) half++ else { to[d1] = (to[d1] and lo.inv()) or (v and lo); d1++ }; if ((v and hi) == hi) half++ else { to[d2] = (to[d2] and hi.inv()) or (v and hi); d2++ } }
        }
        return true
    }

    companion object {
        private val bits = Array(Spec.COUNT) { s -> Array(4) { r -> IntArray(6).also { a -> for (p in Spec.cells[s][r]) a[p shr 3] = a[p shr 3] or (1 shl (p and 7)) } } }
        private val dup = Array(Spec.COUNT) { s -> val seen = HashSet<Set<Int>>(); BooleanArray(4) { r -> val c = Spec.cells[s][r]; val mx = c.minOf { it and 7 }; val my = c.minOf { it shr 3 }; !seen.add(c.map { (it and 7) - mx + ((it shr 3) - my) * 8 }.toSet()) } }
        /** 높이 · 덮인 빈칸 · 울퉁불퉁함 */
        fun eval(rows: IntArray, w: Int, four: Boolean): Double {
            val full = (1 shl w) - 1; var seen = 0; var bump = 0; var holes = 0; var agg = 0; var mx = 0; var prev = 0; var lo = 0L; var hi = 0L
            var y = rows.size - 1; while (y >= 0 && rows[y] == 0) y--
            while (y >= 0) { val r = rows[y]; holes += Integer.bitCount(seen and r.inv() and full); var f = r and seen.inv(); while (f != 0) { val x = Integer.numberOfTrailingZeros(f); if (x < 8) lo = lo or ((y + 1).toLong() shl x * 8) else hi = hi or ((y + 1).toLong() shl (x - 8) * 8); f = f and (f - 1) }; seen = seen or r; y-- }
            for (x in 0 until w) { val h = ((if (x < 8) lo ushr x * 8 else hi ushr (x - 8) * 8) and 255).toInt(); agg += h; if (h > mx) mx = h; if (x > 0) bump += abs(h - prev); prev = h }
            return if (four) -agg * 0.6 - holes * 9 - bump * 0.35 - mx * 0.5 else -agg * 0.42 - holes * 3.2 - bump * 0.36 - (if (mx > 14) (mx - 14) * 3 else 0)
        }
    }
}
