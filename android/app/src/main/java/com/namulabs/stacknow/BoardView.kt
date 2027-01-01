// 판 그리기 · 연출 · 소리 · 진동 (PC 판 src/BoardView.cs 와 같은 모습)
package com.namulabs.stacknow

import android.graphics.Color
import com.namulabs.stacknow.core.*
import kotlin.math.*
import kotlin.random.Random

/** 어시스트가 보여 줄 자리: 추천 여럿 · 고른 하나 */
class Marks(val some: List<Place>, val one: Place?)

class BoardView(var g: Game, private val a: App, private val small: Boolean = false, private val mute: Boolean = false) {
    private class Bit(var x: Float, var y: Float, var vx: Float, var vy: Float, var t: Float, val life: Float, val s: Float, val gr: Int, val melt: Boolean); private class Fall(val cols: IntArray, val from: IntArray, val to: IntArray, val gr: Int) { var t = 0f }; private val falls = ArrayList<Fall>(); private class Pop(val s: String, val x: Float, val y: Float, val size: Float, val c: Int, val slot: Int) { var t = 0f }
    private val bits = ArrayList<Bit>(); private val pops = ArrayList<Pop>(); var x = 0f; var y = 0f; var cell = 10f; var bw = 0f; var bh = 0f; private var gap = 0f; private var shake = 0f; private var tilt = 0f; private var fallT = 9f; private var flash = 0f; private var warn = 0f; private var mirror = 0f; private var goneAt = g.gone.size; private var off = FloatArray(0); var marks: Marks? = null; private var time = 0f; private var danger = 0f; private var wob = 0f
    fun set(n: Game) { g = n; goneAt = n.gone.size; fallT = 9f; falls.clear() }
    fun place(cx: Float, bottom: Float, c: Float) { val s = a.g.s; cell = max(3f, floor(c * s)) / s; bw = cell * g.w; bh = cell * Spec.VISIBLE; x = round((cx - bw / 2) * s) / s; y = round(bottom * s) / s }
    private fun px(i: Int) = x + i * cell + (if (gap == 0f) 0f else if (i < g.w / 2) -gap else gap); private fun py(v: Float) = y - (v + 1) * cell
    /** 화면 자리 → 칸 (판 밖이면 -1) */
    fun cellAt(mx: Float, my: Float): Int { val cx = floor((mx - x) / cell).toInt(); val cy = floor((y - my) / cell).toInt(); return if (cx in 0 until g.w && cy in 0 until Game.H) cy * g.w + cx else -1 }
    private fun say(s: String, c: Int, size: Float) { if (small) return; if (pops.size > 5) pops.removeAt(0); var slot = 0; while (pops.any { it.slot == slot }) slot++; pops.add(Pop(s, x + bw / 2, y - bh * 0.70f + slot * 40, size, c, slot)) }

    fun events() {
        val k = a.skin; fun s(q: Snd, n: Int = 0) { if (!mute) a.sfx.play(q, n) }; fun buzz(q: Hap) { if (!mute) a.haptic.play(q) }
        for (e in g.events) when (e.t) {
            Ev.Move -> { s(Snd.Move); buzz(Hap.Tick) }; Ev.Rotate -> { s(Snd.Rotate); buzz(Hap.Tick) }; Ev.Land -> s(Snd.Land); Ev.Lock -> s(Snd.Lock); Ev.Hold -> { s(Snd.Hold); buzz(Hap.Click) }; Ev.Slot -> s(Snd.Focus); Ev.Deny -> { s(Snd.Deny); buzz(Hap.Deny) }
            Ev.Hard -> { s(Snd.Drop); buzz(Hap.Thud); if (a.skin.drop > 0 && !Opt.calm && !small && e.a > 1) fall(e); shake = min(1f, 0.25f + e.a * 0.03f) }
            Ev.Wave -> {
                if (goneAt > g.gone.size) goneAt = 0; var wood = 0
                while (goneAt < g.gone.size) {
                    val v = g.gone[goneAt++]; val c = v and 4095; val m = v shr 16 != 0; val gr = v shr 12 and 15; if (m) wood = gr; bits.add(Bit(px(c % g.w), py((c / g.w).toFloat()), 0f, 0f, if (m) 0f else -(c % g.w) * 0.006f, if (m) 0.42f else 0.24f, 1f, gr, m))
                    if (!Opt.calm && !small && bits.size < 420) bits.add(Bit(px(c % g.w) + cell * .3f, py((c / g.w).toFloat()) + cell * .3f, (Random.nextFloat() - .5f) * 220, -Random.nextFloat() * 190 - 20, 0f, 0.45f + Random.nextFloat() * .25f, 0.26f, gr, false))
                }
                s(Snd.Clear, e.b / 2); if (e.c > 0) { s(Snd.Melt); buzz(when (wood) { 1 -> Hap.Wave; 2 -> Hap.Wood; 3 -> Hap.Stone; else -> Hap.Wave }) } else buzz(Hap.Heavy); if (e.a > 1) s(Snd.Echo, e.a); flash = if (Opt.calm) 0f else min(0.5f, 0.12f * e.b + (if (e.a > 1) 0.15f else 0f))
                if (e.a > 1) say(I18n.f("울림 {0}", e.a), k.accent, 26f) else if (e.b >= 6) say(I18n.f("{0}줄 한꺼번에", e.b / 2), k.text, 23f); if (e.c > 0) say(I18n.f("덩이 녹음 +{0}칸", e.c), k.grain[2], 18f); if (g.streak >= 2 && e.a == 1) say(I18n.f("이어 지우기 {0}", g.streak + 1), k.sub, 16f)
            }
            Ev.Collapse -> { if (off.size != g.g.size) off = FloatArray(g.g.size); for (c in off.indices) off[c] = if (g.g[c] != 0) (g.srcRow(c) - c / g.w).toFloat() else 0f; fallT = 0f }
            Ev.Tuck -> { s(Snd.Tuck); say(T("끼움 +100"), k.good, 17f) }; Ev.Tilt -> { s(Snd.Water); buzz(Hap.Wave); tilt = e.a.toFloat() }; Ev.Root -> { s(Snd.Wood); buzz(Hap.Wood) }; Ev.Crush -> { s(Snd.Stone); buzz(Hap.Stone); shake = 1.4f }; Ev.Arm -> if (e.b == 1) { s(Snd.Arm, e.a); buzz(Hap.Click) } else s(Snd.SlotClose)
            Ev.RiftWarn -> { s(Snd.RiftWarn); buzz(Hap.Deny); say(T("곧 판이 갈라집니다"), k.bad, 17f) }; Ev.RiftOpen -> { s(Snd.RiftOpen); buzz(Hap.Heavy); shake = 1.2f; say(T(if (e.a == 1) "손으로 갈랐습니다!" else "갈라짐! 반 줄씩"), k.bad, 21f) }; Ev.RiftClose -> s(Snd.RiftClose)
            Ev.SlotOpen -> { s(Snd.SlotOpen); say(T("덤 홀드 칸"), k.good, 17f) }; Ev.SlotClose -> s(Snd.SlotClose); Ev.Ripe -> { s(Snd.Ripe); say(T("온결이 됐습니다"), k.grain[4], 17f) }; Ev.BondMade -> { s(Snd.Bond); buzz(Hap.Click) }; Ev.Rise -> { s(Snd.Rise); shake = max(shake, 0.4f) }; Ev.LevelUp -> { s(Snd.Level); say(I18n.f("{0}단계", e.a), k.accent, 23f) }
            Ev.OrderDone -> { s(Snd.SlotOpen); s(Snd.Level); buzz(Hap.Heavy); say(I18n.f("주문 완료 +{0}", Store.num(e.b.toLong())), k.good, 21f) }; Ev.OrderMiss -> { s(Snd.RiftWarn); buzz(Hap.Deny); say(T("주문을 놓쳐 두 줄이 올라옵니다"), k.bad, 15.5f) }
            Ev.Clean -> { s(Snd.Clean); buzz(Hap.Heavy); say(T("말끔히! +2,000"), k.good, 26f) }; Ev.Mirror -> { s(Snd.Water); mirror = 1f }; Ev.Attack -> say(I18n.f("{0}줄 보냄", e.a), k.bad, 16f); Ev.Rest -> if (e.b == 1) { s(Snd.SlotOpen); say(T("쉼 +1"), k.good, 18f) } else s(Snd.Deny); Ev.Over -> { s(Snd.Over); buzz(Hap.Heavy) }; Ev.Done, Ev.StreakEnd -> {}
            Ev.Shake -> { s(Snd.Shake); buzz(Hap.Wood); wob = 1f; for (i in off.indices) off[i] = 0f; say(T("털기!"), k.accent, 22f) }; Ev.Rub -> { s(Snd.Rub, Spec.RUB_CELLS - e.c); buzz(when (e.b) { 1 -> Hap.Wave; 2 -> Hap.Wood; else -> Hap.Stone }); if (bits.size < 420) bits.add(Bit(px(e.a % g.w), py((e.a / g.w).toFloat()), 0f, 0f, 0f, 0.3f, 1f, e.b, true)) }; Ev.Pip -> { s(Snd.Pip); say(T("손끝 +1"), k.accent, 16f) }
        }
        g.events.clear()
    }

    /** 떨어진 길: 열마다 조각의 맨 위에서 맨 아래까지 */
    private var last = 1; private fun fall(e: Event) {
        val cs = Spec.cells[e.b shr 2][e.b and 3]; val x0 = (e.c shr 6) - 16; val gy = (e.c and 63) - 16; val xs = cs.map { it and 7 }.distinct(); if (falls.size > 3) falls.removeAt(0); val gr = if (gy >= 0) cs.toList().firstNotNullOfOrNull { p -> val i = (gy + (p shr 3)) * g.w + x0 + (p and 7); if (i in g.g.indices && g.g[i] in 1..4) g.g[i] else null } ?: last else last; falls.add(Fall(IntArray(xs.size) { x0 + xs[it] }, IntArray(xs.size) { i -> min(Spec.VISIBLE - 1, gy + e.a + cs.filter { it and 7 == xs[i] }.maxOf { it shr 3 }) }, IntArray(xs.size) { i -> gy + cs.filter { it and 7 == xs[i] }.minOf { it shr 3 } }, gr))
    }
    fun draw(dt: Float) {
        val q = a.g; val k = a.skin; val t = a.tiles; time += dt; fallT += dt; shake *= exp(-dt * 16); tilt *= exp(-dt * 9); flash *= exp(-dt * 10); mirror *= exp(-dt * 6); wob *= exp(-dt * 7); val W = g.w; val c = cell
        val want = if (g.riftOn) c * 0.28f else 0f; gap += (want - gap) * min(1f, dt * 12); if (abs(gap - want) < 0.05f) gap = want; val sh = if (Opt.calm) 0f else 0.7f
        q.c.save(); q.c.translate(tilt * 5 * sh + (if (wob > 0.02f) sin(time * 70) * wob * 5 * sh else 0f), shake * 7 * sh); val top = y - bh; val wall = if (small) 2f else 4f
        for (p in 0..1) q.rect(px(p * W / 2), top, c * (if (p == 0) W / 2 else W - W / 2), bh, k.tray); for (i in 1 until W step 2) q.rect(px(i), top, c, bh, k.grid)
        val rim = mix(k.edge, k.bad, if (g.riftOn) 0.7f else 0f); val lx = px(0) - wall; val rx = px(W - 1) + c; if (small || k.frame == 0 || gap > 0) { q.round(lx, top - 5, wall, bh + 5 + wall, wall / 2, rim); q.round(rx, top - 5, wall, bh + 5 + wall, wall / 2, rim); q.round(lx, y, px(W / 2 - 1) + c - lx + 1, wall, wall / 2, rim); q.round(px(W / 2), y, rx + wall - px(W / 2), wall, wall / 2, rim) } else Deco.frame(q, k, k.frame, px(0), rx, top, y, wall, c, rim, warn, if (Opt.calm) 0f else time)
        val wn = !g.riftOn && g.cfg.rift && g.cfg.grain && g.riftCount <= Spec.RIFT_WARN && g.phase != Phase.Over && W >= 8; warn += ((if (wn) 1 - (g.riftCount - 1f) / Spec.RIFT_WARN else 0f) - warn) * min(1f, dt * 8)
        if (warn > 0.02f || gap > 0) { val mx = x + bw / 2; val n = (Spec.VISIBLE * (if (gap > 0) 1f else warn)).toInt(); var ax = mx; var ay = y; for (i in 1..n) { val bx = mx + ((i * 7919 % 5) - 2) * (if (gap > 0) gap * .22f else c * .09f); val by = y - i * c; q.line(ax, ay, bx, by, alpha(k.bad, if (gap > 0) .55f else .9f), 2f); ax = bx; ay = by } }
        // 놓인 칸
        val hTop = min(Game.H, Spec.VISIBLE + 2); val over = g.phase == Phase.Over; var drop = if (fallT < 0.11f) 1 - fallT / 0.11f else 0f; drop *= drop; val beat = if (Opt.calm) 0f else 0.5f + 0.5f * sin(time * 4)
        for (cy in 0 until hTop) for (cx in 0 until W) {
            val i = cy * W + cx; val v = g.g[i]; if (v == 0 || g.mask[i]) continue; var al = if (cy >= Spec.VISIBLE) .55f else 1f; if (g.cfg.fade && !over) { val age = (g.tick - g.born[i]) / 240f; if (age >= .8f) al *= max(0f, 1 - (age - .8f) * 2.5f); if (al <= 0) continue }; if (mirror > .02f) al *= 1 - mirror * .7f
            var m = 0; if (cx > 0 && join(i, i - 1) && (cx != W / 2 || gap == 0f)) m = 1; if (cx < W - 1 && join(i, i + 1) && (cx != W / 2 - 1 || gap == 0f)) m = m or 2; if (cy < Game.H - 1 && join(i, i + W)) m = m or 4; if (cy > 0 && join(i, i - W)) m = m or 8
            val o = if (drop > 0 && i < off.size) off[i] * drop else 0f; val sx = px(cx); val sy = py(cy + o); t.draw(q, sx, sy, c, v, m, g.bond[i], al); if (g.bond[i] && beat > 0 && !small) q.rect(sx, sy, c, c, white(.10f * beat * al)); if (over) q.rect(sx, sy, c, c, alpha(k.tray, .45f))
        }
        // 떨어지는 조각
        if (g.hasPiece && g.phase == Phase.Play) {
            val cs = Spec.cells[g.cur.shape][g.r]; val gy = g.ghostY(); val sink = if (g.crushArmed) g.crushSink() else 0
            val mk = marks; if (mk != null) { mk.some.forEachIndexed { i, p -> if (!p.same(mk.one)) place(q, p, if (i == 0) .20f else .12f, if (mk.one != null) .4f else if (i == 0) 1f else .75f, hTop) }; mk.one?.let { place(q, it, .42f, 1f, hTop) } }
            else if (Opt.ghost || sink > 0 || g.rootArmed) for (p in cs) {
                val m = Tiles.near(cs, p); val cy = gy + (p shr 3) - sink; if (cy >= hTop) continue; val sx = px(g.x + (p and 7)); val sy = py(cy.toFloat()); t.ghost(q, k, sx, sy, c, g.cur.grain, m, if (sink > 0) .36f else .18f)
                if (g.rootArmed) for (z in 1..Spec.ROOT) { val ry = cy - z; if (ry < 0 || g.filled(g.x + (p and 7), ry) || (p - z * 8 >= 0 && cs.contains(p - z * 8))) break; q.rect(px(g.x + (p and 7)) + c * .2f, py(ry.toFloat()), c * .6f, c, alpha(k.grain[2], .45f)) }
            }
            val part = g.fallPart; val lk = if (g.grounded && g.cfg.gravity != Gravity.None) min(1f, g.lockLeft / Spec.lockTicks(g.level).toFloat()) else 0f
            for (p in cs) { val sx = px(g.x + (p and 7)); val sy = py(g.y + (p shr 3) - part); t.draw(q, sx, sy, c, g.cur.grain, Tiles.near(cs, p), false); if (lk > 0) q.rect(sx, sy, c, c, white(lk * .32f)) }
            if (g.rootArmed || g.crushArmed) { val ac = k.grain[if (g.crushArmed) 3 else 2]; for (p in cs) { val sx = px(g.x + (p and 7)) + c / 2; val sy = py(g.y + (p shr 3) - part) + c / 2; q.dot(sx, sy, c * .22f, white(.9f)); q.dot(sx, sy, c * .15f, ac) } }
        }
        if (g.hasPiece) last = g.cur.grain; var fi = falls.size - 1
        while (fi >= 0) { val f = falls[fi]; f.t += dt / Deco.DROP; if (f.t >= 1) falls.removeAt(fi) else for (i in f.cols.indices) if (f.from[i] > f.to[i]) Deco.drop(q, k, k.drop, px(f.cols[i].coerceIn(0, W - 1)), py(f.from[i].toFloat()), py(f.to[i].toFloat()), c, f.gr, f.t, f.cols[i] * 7 + i); fi-- }
        // 문지르는 손끝
        if (g.rubbing) { val i = g.rubAt; val sx = px(i % W) + c / 2; val sy = py((i / W).toFloat()) + c / 2; q.ring(sx, sy, c * (.9f + .12f * sin(time * 12)), k.accent, 3f); for (z in 0 until Spec.RUB_CELLS) q.dot(sx + (z - 2) * c * .45f, sy - c * 1.9f, c * .16f, if (z < g.rubLeft) k.accent else k.edge) }
        var i = bits.size - 1
        while (i >= 0) {
            val b = bits[i]; b.t += dt; if (b.t >= b.life) { bits.removeAt(i); i--; continue }; b.x += b.vx * dt; b.y += b.vy * dt; if (b.s < 1) b.vy += Tiles.fall(k.fx) * dt; val u = max(0f, b.t / b.life); val s = c * b.s
            if (b.s < 1) Tiles.spark(q, k, b.x, b.y, s, b.gr, u, (b.life * 9973).toInt()) else if (b.melt) { val h = c * (1 - u * .55f); q.round(b.x + c * u * .12f, b.y + (c - h) + c * u * .8f, c * (1 - u * .24f), h, c * .3f, alpha(k.grain[b.gr], (1 - u) * .95f)) } else { val z = 1 - u; q.rect(b.x, b.y + c * (1 - z) / 2, c, c * z, mix(k.grain[b.gr], Color.WHITE, if (Opt.calm) .1f else .55f * (1 - u))) }; i--
        }
        if (flash > .01f) q.rect(x - gap, top, bw + gap * 2, bh, white(flash * .35f)); val tr = g.topRow(); val dg = if (tr >= 16 && !over) (tr - 15) / 7f else 0f; danger += (min(1f, dg) - danger) * min(1f, dt * 4); if (danger > .01f) for (z in 0 until 6) q.rect(x - gap, top + z * 9, bw + gap * 2, 9f, alpha(k.bad, danger * .32f * (1 - z / 6f)))
        val inc = g.incoming.sum(); if (inc > 0) { val h = min(inc, Spec.VISIBLE) * c; q.round(rx + wall + 2, y - h, if (small) 3f else 5f, h, 2f, k.bad) }
        i = pops.size - 1
        while (i >= 0) { val p = pops[i]; p.t += dt; if (p.t > 1.15f) { pops.removeAt(i); i--; continue }; val al = min(1f, p.t * 12) * min(1f, (1.15f - p.t) * 4); val yy = p.y - p.t * 20; val mw = q.measure(p.s, p.size, 800) + 20; q.round(p.x - mw / 2, yy - p.size * .78f, mw, p.size * 1.56f, p.size * .5f, alpha(k.bg, al * .82f)); q.text(p.s, p.x, yy, p.size, alpha(p.c, al), Al.C, 800); i-- }
        q.c.restore()
    }
    /** 어시스트가 고른 자리 하나. 파고들기를 준비했으면 실제로 멈출 깊이로 */
    private fun place(q: Gfx, p: Place, fill: Float, al: Float, top: Int) {
        val w = g.w; val low = p.cells[0] / w; val sink = if (g.crushArmed) min(Spec.CRUSH, low) else 0
        for (c in p.cells) { val x = c % w; val y = c / w - sink; if (y >= top) continue; var m = 0; if (x > 0 && p.has(c - 1)) m = 1; if (x < w - 1 && p.has(c + 1)) m = m or 2; if (p.has(c + w)) m = m or 4; if (p.has(c - w)) m = m or 8; a.tiles.ghost(q, a.skin, px(x), py(y.toFloat()), cell, g.cur.grain, m, fill, al) }
    }
    private fun join(i: Int, j: Int): Boolean { val gi = g.g[i]; val gj = g.g[j]; if (gj == 0 || g.mask[j]) return false; if (g.id[i] != 0 && g.id[i] == g.id[j] && gi == gj) return true; return g.bond[i] && g.bond[j] && (gi == gj || gi == 4 || gj == 4) }
}
