// 터치 어시스트: 지금 조각이 실제 움직임(옆으로 · 회전과 밀어내기 · 한 줄 내리기)으로 갈 수 있는 모든 자리를 찾고, 짚은 곳에 맞는 자리를 고른다.
// 고른 자리까지는 같은 입력을 차례로 눌러 가므로 규칙 · 점수 · 다시 보기는 손으로 둔 것과 같다 (PC 판 src/Core/Assist.cs 와 같음)
package com.namulabs.stacknow.core

import kotlin.math.abs
import kotlin.math.floor
import kotlin.math.max
import kotlin.math.min

/** 놓을 수 있는 자리 하나. moves 뒤에 '바로 내리기'를 누르면 cells 에 놓임 */
class Place(@JvmField val x: Int, @JvmField val y: Int, @JvmField val r: Int, @JvmField val cells: IntArray, @JvmField val moves: ByteArray, @JvmField val at: IntArray) {
    /** 얼마나 잘 맞는 자리인가 (클수록 좋음) · 밑으로 끼워 넣거나 돌려 넣는 자리인가 · 이 자리에서 바로 지워지는 반 줄 */
    @JvmField var fit = 0.0; @JvmField var tuck = false; @JvmField var half = 0; @JvmField var holes = 0
    fun has(c: Int): Boolean { for (v in cells) if (v == c) return true; return false }
    fun same(o: Place?) = o != null && cells.contentEquals(o.cells)
}

class Assist {
    companion object {
        const val LEFT: Byte = 0; const val RIGHT: Byte = 1; const val CW: Byte = 2; const val CCW: Byte = 3; const val FLIP: Byte = 4; const val DOWN: Byte = 5
        private const val OX = 6; private const val OY = 6
        /** 모양 · 회전 → 자리를 뺀 생김새 번호 (돌려도 같은 모양이면 같은 번호) */
        private val sig: Array<IntArray> = Array(Spec.COUNT) { s -> val keys = Array(4) { r -> norm(Spec.cells[s][r]) }; IntArray(4) { r -> (0..r).first { keys[it] == keys[r] } } }
        private fun norm(c: IntArray): String { val x0 = c.minOf { it and 7 }; val y0 = c.minOf { it shr 3 }; return c.map { (it and 7) - x0 + ((it shr 3) - y0) * 8 }.sorted().joinToString(",") }
        fun form(shape: Int, r: Int) = sig[shape][r and 3]
    }
    private var w = 0; private var bx = 0; private var by = 0; private var fit = ByteArray(0); private var seen = IntArray(0); private var stamp = 0
    private var q = IntArray(0); private var from = IntArray(0); private var by2 = ByteArray(0)

    private fun ok(g: Game, x: Int, y: Int, r: Int): Boolean {
        if (x < -OX || x >= w || y < -OY || y >= Game.H) return false
        val i = ((y + OY) * bx + x + OX) * 4 + r; val v = fit[i]; if (v != 0.toByte()) return v == 1.toByte(); val k = g.fits(g.cur.shape, r, x, y); fit[i] = if (k) 1 else 2; return k
    }

    /** 지금 자리에서 갈 수 있는 모든 자리 (같은 칸이면 가장 적게 누르는 길 하나만) */
    fun find(g: Game): List<Place> {
        if (g.phase != Phase.Play || !g.hasPiece) return emptyList()
        w = g.w; bx = w + OX; by = Game.H + OY; val size = bx * by * 4; if (fit.size != size) { fit = ByteArray(size); seen = IntArray(size * 10); q = IntArray(size * 10); from = IntArray(size * 10); by2 = ByteArray(size * 10); stamp = 0 } else fit.fill(0)
        stamp++; val sh = g.cur.shape; val up0 = min(4, g.upKicks); var head = 0; var tail = 0; val fall = g.instant
        // 상태 = 자리 · 회전 · 위로 밀린 횟수 · 바라보는 쪽 (180도 돌릴 때 밀리는 쪽이 여기에 달려 있음)
        fun id(x: Int, y: Int, r: Int, up: Int, f: Int) = ((((y + OY) * bx + x + OX) * 4 + r) * 5 + up) * 2 + f
        fun push(x: Int, y: Int, r: Int, up: Int, f: Int, p: Int, m: Byte) { val i = id(x, y, r, up, f); if (seen[i] == stamp) return; seen[i] = stamp; q[tail] = i; from[tail] = p; by2[tail] = m; tail++ }
        push(g.x, g.y, g.r, up0, if (g.facing > 0) 1 else 0, -1, DOWN); val out = LinkedHashMap<Long, Place>()
        while (head < tail) {
            val at = head++; var i = q[at]; val f = i and 1; i = i shr 1; val up = i % 5; i /= 5; val r = i and 3; i = i shr 2; val x = i % bx - OX; val y = i / bx - OY
            var gy = y; while (ok(g, x, gy - 1, r)) gy--
            add(g, sh, x, gy, r, at, out)
            if (ok(g, x - 1, y, r)) push(x - 1, y, r, up, 0, at, LEFT); if (ok(g, x + 1, y, r)) push(x + 1, y, r, up, 1, at, RIGHT)
            for (m in 0 until 3) {
                val t = if (m == 0) 1 else if (m == 1) 3 else 2; val d = if (t == 1) 1 else if (t == 3) -1 else if (f == 1) 1 else -1; val nr = (r + t) and 3
                for (k in Spec.kicks) { val kx = k[0] * d; val ky = k[1]; if (ky > 0 && up >= Spec.UP_KICKS) continue; if (!ok(g, x + kx, y + ky, nr)) continue; push(x + kx, y + ky, nr, if (ky > 0) up + 1 else up, f, at, if (m == 0) CW else if (m == 1) CCW else FLIP); break }
            }
            if (gy < y) push(x, if (fall) gy else y - 1, r, up, f, at, DOWN)
        }
        return out.values.toList()
    }
    private fun add(g: Game, sh: Int, x: Int, y: Int, r: Int, at: Int, out: HashMap<Long, Place>) {
        // 같은 칸을 차지하면 같은 자리: 생김새 번호 + 가장 왼쪽 아래 칸
        val cs = Spec.cells[sh][r]; var x0 = 99; var y0 = 99; for (c in cs) { x0 = min(x0, c and 7); y0 = min(y0, c shr 3) }; val key = ((form(sh, r).toLong() * 64 + y + y0) * 64) + x + x0; if (out.containsKey(key)) return
        val cells = IntArray(cs.size) { (y + (cs[it] shr 3)) * w + x + (cs[it] and 7) }; cells.sort(); var n = 0; var i = at; while (from[i] >= 0) { n++; i = from[i] }; val mv = ByteArray(n); val st = IntArray(n); i = at; while (from[i] >= 0) { n--; mv[n] = by2[i]; st[n] = q[i] shr 1; i = from[i] }
        val p = Place(x, y, r, cells, mv, IntArray(st.size) { val v = st[it] / 5; val xy = v shr 2; ((xy % bx) shl 16) or ((xy / bx) shl 8) or (v and 3) }); p.tuck = DOWN in mv; rate(g, p); out[key] = p
    }
    /** p.at 의 한 값 → 그 걸음 뒤의 x · y · r */
    fun x(v: Int) = (v shr 16) - OX; fun y(v: Int) = (v shr 8 and 255) - OY; fun r(v: Int) = v and 3

    /** 잘 맞는 정도: 맞닿은 변이 많을수록, 구멍을 덜 만들수록, 낮을수록, 줄을 지울수록 좋음 */
    private fun rate(g: Game, p: Place) {
        var touch = 0; var holes = 0; var high = 0; var kin = 0; val n = g.w
        for (c in p.cells) {
            val cx = c % n; val cy = c / n; high += cy
            for (k in 0 until 4) { val ax = cx + (if (k == 0) -1 else if (k == 1) 1 else 0); val ay = cy + (if (k == 2) -1 else if (k == 3) 1 else 0); if (ax in 0 until n && ay in 0 until Game.H && p.has(ay * n + ax)) continue; if (g.filled(ax, ay)) { touch++; if (ax in 0 until n && ay in 0 until Game.H && g.g[ay * n + ax] == g.cur.grain) kin++ } }
            var q = cy - 1; while (q >= 0 && g.g[q * n + cx] == 0 && !p.has(q * n + cx)) { holes++; q-- }
        }
        var half = 0; val parts = if (g.riftOn) 2 else 1; val y0 = p.cells.first() / n; val y1 = p.cells.last() / n
        for (y in y0..y1) for (s in 0 until parts) { var full = true; var x = s * n / parts; val e = (s + 1) * n / parts; while (x < e && full) { val i = y * n + x; full = g.g[i] != 0 || p.has(i); x++ }; if (full) half += 2 / parts }
        p.half = half; p.holes = holes; p.fit = touch * 1.0 - holes * 2.4 - high.toDouble() / p.cells.size * .45 + half * .85 + (if (g.cfg.grain) kin * .15 else 0.0) - (if (y1 >= Spec.VISIBLE) 6 else 0)
    }

    /** 짚은 곳(칸 단위, 왼쪽 아래가 0,0)에 맞는 자리들을 알맞은 차례로. form ≥ 0 이면 그 방향으로 돌린 모양만 */
    fun pick(g: Game, all: List<Place>, tx: Double, ty: Double, form: Int = -1): List<Place> {
        val l = if (form < 0) all else all.filter { form(g.cur.shape, it.r) == form }.ifEmpty { all }; if (l.isEmpty()) return l
        val c = HashMap<Place, Double>(); for (p in l) c[p] = cost(g, p, tx, ty); val s = l.sortedBy { c[it]!! }; val lim = c[s[0]]!! + 5.0; return s.filterIndexed { i, p -> i < 2 || i < 10 && c[p]!! <= lim }
    }
    private fun cost(g: Game, p: Place, tx: Double, ty: Double): Double {
        val n = g.w; val cx = floor(tx).toInt().coerceIn(0, n - 1); val cy = floor(ty).toInt(); var best = 1e9; var mid = 0.0; var hit = false; var midY = 0.0
        for (c in p.cells) {
            val x = c % n; val y = c / n; mid += x + .5; midY += y + .5; if (x == cx && y == cy) hit = true
            // 옆으로 벗어난 만큼은 크게, 짚은 곳 아래로 떨어지는 자리는 거의 치지 않음 (빈 하늘을 짚으면 '이 열' 이라는 뜻)
            val dx = if (tx < x) x - tx else if (tx > x + 1) tx - x - 1 else 0.0; val dy = if (ty > y + 1) (if (open(g, p, x, y, cy)) (ty - y - 1) * .02 else (ty - y - 1) * .5) else if (ty < y) (y - ty) * .8 else 0.0; best = min(best, dx * 2.2 + dy)
        }
        mid /= p.cells.size; midY /= p.cells.size; return best + abs(mid - tx) * .45 + (if (hit) abs(midY - ty) * .15 - 2.6 else 0.0) - p.fit * .24
    }
    /** (x, y) 칸 위에서 짚은 높이까지 막힌 데가 없는가 */
    private fun open(g: Game, p: Place, x: Int, y: Int, to: Int): Boolean { var q = y + 1; while (q <= min(to, Game.H - 1)) { if (g.g[q * g.w + x] != 0) return false; q++ }; return true }

    /** 먼저 보여 줄 자리: 잘 맞는 차례로, 서로 겹치지 않게 n 개 */
    fun suggest(g: Game, all: List<Place>, n: Int, form: Int = -1): List<Place> {
        val out = ArrayList<Place>(); if (n <= 0) return out; val l = (if (form < 0) all else all.filter { form(g.cur.shape, it.r) == form }).sortedByDescending { it.fit }
        for (p in l) { if (out.size >= n) break; if (out.none { o -> o.cells.any { p.has(it) } }) out.add(p) }; return out
    }
}

/** 고른 자리까지 입력을 차례로 누름. 내려가야 하는 걸음은 한 틱에 한 줄씩 (천천히 내리기를 가장 빠르게 해서) */
class AssistRun(private val s: Session) {
    private val a = Assist(); private var p: Place? = null; private var i = 0; private var n0 = 0; private var tries = 0; private var soft = false; private var soft0 = 0; val busy get() = p != null; val target get() = p
    fun go(t: Place) { stop(); for (k in HAND) if (s.me.held(k)) s.release(k); s.cfg.assist = true; s.start.assist = true; p = t; i = 0; n0 = s.me.pieces; tries = 0; pump() }
    fun stop() { p = null; lift() }
    private fun lift() { if (!soft) return; soft = false; s.release(Act.Soft); s.tune(s.cfg.das100, s.cfg.move100, soft0) }
    /** 한 틱을 돌리기 바로 전에 부름 */
    fun pump() {
        while (true) {
            val t = p ?: return; val g = s.me; if (s.ended || g.phase != Phase.Play || !g.hasPiece || g.pieces != n0 || g.rubbing) { stop(); return }
            // 그 사이 판이 올라오거나 조각이 내려가 길이 어긋났으면 같은 칸으로 가는 길을 다시 찾음
            if (i > 0) { val v = t.at[i - 1]; if (a.x(v) != g.x || a.y(v) != g.y || a.r(v) != g.r) { if (!again(t)) stop(); if (p == null) return; continue } }
            if (i == t.moves.size) { lift(); if (g.x != t.x || g.r != t.r || g.ghostY() != t.y) { if (!again(t)) stop(); if (p == null) return; continue }; p = null; s.tap(Act.Hard); return }
            val m = t.moves[i]; if (m == Assist.DOWN) { if (!soft && !g.instant) { soft = true; soft0 = s.cfg.soft100; s.tune(s.cfg.das100, s.cfg.move100, 24000); if (g.held(Act.Soft)) s.release(Act.Soft); s.press(Act.Soft) }; i++; return }
            s.tap(when (m) { Assist.LEFT -> Act.Left; Assist.RIGHT -> Act.Right; Assist.CW -> Act.Cw; Assist.CCW -> Act.Ccw; else -> Act.Flip }); i++
        }
    }
    private companion object { val HAND = arrayOf(Act.Left, Act.Right, Act.Soft, Act.Hard, Act.Cw, Act.Ccw, Act.Flip) }
    private fun again(t: Place): Boolean { if (tries++ > 3) return false; val q = a.find(s.me).firstOrNull { it.same(t) } ?: return false; p = q; i = 0; return true }
}
