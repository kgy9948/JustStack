// 플레이 화면: 배치 · 터치 조작(밀기 / 단추 / 짚어 놓기) · 폰 기믹(문지르기 · 털기 · 가르기 · 휙 기울이기)
package com.namulabs.stacknow

import android.view.KeyEvent
import android.view.MotionEvent
import com.namulabs.stacknow.core.*
import kotlin.math.*

class Btn(val id: String, val x: Float, val y: Float, val w: Float, val h: Float, val act: Act? = null, val on: () -> Unit = {}) { fun hit(a: Float, b: Float) = a >= x - 3 && a < x + w + 3 && b >= y - 3 && b < y + h + 3 }

class PlayScreen private constructor(a: App, private val cfg: Config, private val from: () -> Screen, private val player: Player?, val net: NetMatch? = null) : Screen(a) {
    constructor(a: App, m: NetMatch, from: () -> Screen) : this(a, m.s!!.cfg, from, null, m)
    private var menu = false; private var again = false; private fun mySpeed() = Opt.speeds(Config(previews = Opt.previews))
    /** 상대와 주고받기. 상대가 연 새 판으로 바뀌었으면 true */
    private fun pump(n: NetMatch): Boolean { var b = n.pump(mySpeed()); if (!b && again && n.foeReady && n.link.host && !n.lost) { n.open(s.start.copy(seed = System.nanoTime() xor (System.currentTimeMillis() shl 20)), mySpeed()); b = true }; if (b) new(); n.link.flush(); return b }
    constructor(a: App, c: Config, from: () -> Screen) : this(a, c, from, null)
    constructor(a: App, r: Replay, from: () -> Screen) : this(a, r.cfg, from, Player(r))
    enum class St { Count, Run, Pause, End }
    lateinit var s: Session; private lateinit var v: BoardView; private var v2: BoardView? = null; var st = St.Count; private var count = 0f; private var acc = 0.0; private var endT = 0f; private var saved = false; private var rank = 0; private var file: String? = null; private var settings = false; private var best: Rec? = null
    private val undo = ArrayList<Game>(); private var undoAt = -1; private var solved = false; private var failed = false; private var hint = false; private var speed = 1; private var rpPause = false; private var btns = ArrayList<Btn>(); private var pal = 1; private var palOpen = false
    private val puzzle get() = if (cfg.mode == Mode.Puzzle) Data.puzzles[cfg.index] else null; private val lesson get() = if (cfg.mode == Mode.Lesson) Lessons.all[cfg.index] else null; private val canUndo get() = player == null && (cfg.mode == Mode.Practice || puzzle != null || lesson != null)
    /** 시험용: 스스로 둠 */
    var auto: Bot? = null

    private fun new() {
        if (player != null) s = player.s else if (net != null) { s = net.s!!; menu = false; again = false } else {
            s = Session(if (puzzle != null || lesson != null) Opt.speeds(cfg.copy()) else Opt.ready(cfg)); puzzle?.apply(s.me); lesson?.let { it.apply(s.me); s.me.pips = Spec.PIP_MAX }; if (cfg.mode == Mode.Practice) { s.me.freeHold = true; s.me.pips = 3 }; if (canUndo) s.recording = false
        }
        s.me.events.clear(); v = BoardView(s.me, a); v2 = s.foe?.let { BoardView(it, a, true, true) }; undo.clear(); undoAt = -1; acc = 0.0; endT = 0f; saved = false; rank = 0; file = null; solved = false; failed = false; hint = false; best = null; st = if (canUndo || player != null) St.Run else St.Count; count = if (net != null) 3f else 1.5f; snap(); a.sfx.tension = 0f; a.sfx.musicOn = true; layW = 0f; ptrs.clear()
    }
    override val animating get() = net != null || st == St.Run || st == St.Count || endT < 1.5f || a.ui.moving
    override fun leave() { a.sfx.musicOn = false; net?.let { if (!s.ended) { s.giveUp(); it.pump(mySpeed()) }; it.link.close() } }
    private fun snap() { if (!canUndo || s.me.pieces == undoAt || s.me.phase != Phase.Play || !s.me.hasPiece) return; undoAt = s.me.pieces; undo.add(s.me.copy()); if (undo.size > 200) undo.removeAt(0) }
    private fun undo() {
        if (!canUndo || undo.isEmpty()) return; val moved = s.me.pieces > undo.last().pieces || s.me.phase != Phase.Play || !s.me.hasPiece; if (!moved && undo.size > 1) undo.removeAt(undo.size - 1); val g = undo.last(); s.me = g.copy(); undoAt = g.pieces; v.set(s.me); solved = false; failed = false; endT = 0f; st = St.Run; a.sfx.play(Snd.SlotClose)
    }
    private fun judge() {
        val g = s.me; if (g.phase == Phase.Clearing || g.pieces == 0) return; val ok = if (puzzle != null) Puzzle.solved(g) else lesson?.goal?.invoke(g) ?: false
        if (ok && !solved) { solved = true; Store.markDone(if (puzzle != null) "puzzle" else "lesson", cfg.index); a.sfx.play(Snd.Win) } else if ((puzzle != null || lesson != null) && g.phase >= Phase.Over && !failed) { failed = true; a.sfx.play(Snd.Deny) }
    }
    private val live get() = st == St.Run && player == null && !solved && !failed && !s.ended

    private fun update(dt: Float) {
        if (net != null && pump(net)) return
        if (st == St.Count) { val o = ceil(count * 2); count -= dt; if (count <= 0) { st = St.Run; a.sfx.play(Snd.Go) } else if (ceil(count * 2) != o) a.sfx.play(Snd.Count); return }
        if (st != St.Run) return; gestures()
        if (player != null) { if (rpPause) return; acc += dt * Spec.TPS * SPEEDS[speed]; while (acc >= 1) { acc--; if (!player.ended) player.step() }; return }
        if (solved || failed) return; acc += (if (net != null) dt else min(dt, 0.25f)) * Spec.TPS; while (acc >= 1) { acc--; if (s.ended) continue; auto?.step(s.me); s.step(); if (canUndo) { snap(); judge(); if (solved || failed) break } }
    }
    fun pause() { if (net != null) { if (!s.ended) { menu = !menu; s.me.releaseAll(); dropAll() }; return }; if (st == St.Pause || st == St.End || player != null) { if (player != null) rpPause = true; return }; s.me.releaseAll(); dropAll(); st = St.Pause; a.sfx.musicOn = false; a.ui.cancel() }
    private fun resume() { settings = false; st = if (canUndo) St.Run else St.Count; count = 1f; Opt.speeds(Config()).let { s.tune(it.das100, it.move100, it.soft100) }; a.sfx.musicOn = true; layW = 0f; a.ui.cancel() }
    override fun blur() { if (net != null) { s.me.releaseAll(); dropAll(); return }; if (st == St.Run || st == St.Count) if (!s.ended || player != null) pause() }
    override fun back(): Boolean { if (settings) { settings = false; return true }; if (palOpen) { palOpen = false; return true }; if (net != null) { if (s.ended) a.go(from()) else pause(); return true }; if (player != null || st == St.End || solved || failed) a.go(from()) else if (st == St.Pause) resume() else pause(); return true }

    // ═══════════ 배치 ═══════════
    private var layW = 0f; private var layKey = 0; private var holdX = 0f; private var holdY = 0f; private var holdW = 64f; private var holdH = 56f; private var nextX = 0f; private var nextY = 0f; private var nextW = 0f; private var nextH = 0f; private var statX = 0f; private var statY = 0f; private var statW = 0f; private var slotX = 0f; private var slotY = 0f; private var skX = 0f; private var skY = 0f; private var skW = 0f; private var skV = false
    private fun layout() {
        val key = s.me.slotsOpen * 31 + Opt.control * 7 + (if (Opt.lefty) 1 else 0) + (if (s.cfg.touch) 100 else 0) + (if (palOpen) 1000 else 0); if (layW == g.w + g.h * 3 && layKey == key) return; layW = g.w + g.h * 3; layKey = key; btns = ArrayList(); val w = g.w; val h = g.h; val b = h - g.bottom - 8; val t = g.top + 8; val gr = s.cfg.grain; val touch = s.cfg.touch && gr; val rp = player != null
        btns.add(Btn("pause", g.left + 8, t, 42f, 42f) { if (player != null) back() else pause() }); val play = !rp
        if (!g.wideScreen) {
            holdX = g.left + 58; holdY = t; nextX = holdX + holdW + 8; nextY = t; nextW = w - g.right - 8 - nextX; nextH = holdH; slotX = g.left + 8; slotY = t + 62; statX = slotX + (if (s.me.slotsOpen > 1 || gr) 104 else 0); statY = t + 64; statW = w - 10 - statX
            val pad = if (!play) 58f else if (canUndo) (if (Opt.control == 1) 176f else if (Opt.control == 2) 110f else 48f) else when (Opt.control) { 1 -> 128f; 2 -> 62f; else -> 0f }; val sk = if (gr && play) 58f else 0f; val low = b - pad - (if (sk > 0) sk + 8 else 0f) - 6; val head = statY + 34; val foe = if (s.foe != null) 68f else 0f
            val wall = 14f; val cell = min((w - g.left - g.right - wall * 2 - foe) / s.me.w, (low - head) / (Spec.VISIBLE + 1.6f)); v.place(g.left + wall + (w - g.left - g.right - wall * 2 - foe) / 2, low, cell); v2?.place(w - g.right - 8 - 30, low, 60f / s.me.w)
            skV = false; skX = g.left + 10; skY = b - pad - sk; skW = (w - g.left - g.right - 20 - (if (touch) 108 else 0) - 16) / 3; if (sk > 0) skills(touch, w - g.right - 10 - 100, skY); if (play) pads(g.left + 10, b - (if (Opt.control == 1) 124f else if (Opt.control == 2) 58f else 0f), w - g.left - g.right - 20, b); if (canUndo) tools(g.left + 10, b - pad + (if (Opt.control == 0) 6 else 0), w - g.left - g.right - 20)
        } else {
            val cell = min((h - g.top - g.bottom - 16) / (Spec.VISIBLE + 1.7f), (w - g.left - g.right - 424 - (if (s.foe != null) 80 else 0)) / s.me.w); val cx = (g.left + w - g.right) / 2 - (if (s.foe != null) 40 else 0); v.place(cx, b, cell); val bl = cx - cell * s.me.w / 2 - 18; val br = cx + cell * s.me.w / 2 + 18; v2?.place(br + 36, b, 60f / s.me.w); val rx = br + (if (s.foe != null) 80 else 0)
            holdX = bl - holdW; holdY = t; slotX = bl - 92; slotY = t + 62; nextX = rx; nextY = t; nextW = 64f; nextH = min(5, max(1, s.cfg.previews)) * 40f + 8; statX = rx + 74; statY = t; statW = min(130f, w - g.right - 8 - statX)
            skV = true; skW = 104f; skX = bl - skW; skY = slotY + 42; if (gr && play) skills(touch, statX, statY + 92); if (play) pads(g.left + 10, b - 106, w - g.left - g.right - 20, b); if (canUndo) tools(statX, h - g.bottom - 50 - (if (Opt.control > 0) 112 else 0), statW)
        }
        if (play) { btns.add(Btn("hold", holdX, holdY, holdW, holdH) { slot(0) }); if (s.me.slotsOpen > 1) for (i in 1 until s.me.slotsOpen) btns.add(Btn("slot$i", slotX + (i - 1) * 50, slotY, 46f, 34f) { slot(i) }) }
    }
    private fun skills(touch: Boolean, px: Float, py: Float) {
        for (i in 0 until 3) btns.add(if (skV) Btn("sk$i", skX, skY + i * 41, skW, 37f, SK[i]) else Btn("sk$i", skX + i * (skW + 8), skY, skW, 54f, SK[i])); if (touch) { btns.add(Btn("shake", px, py + 22, 48f, 32f, Act.Shake)); btns.add(Btn("split", px + 52, py + 22, 48f, 32f, Act.Split)) }
    }
    private fun pads(x: Float, y: Float, w: Float, b: Float) {
        val c = Opt.control; if (c == 0) return; val f = Opt.lefty; fun add(id: String, bx: Float, by: Float, bw: Float, bh: Float, act: Act) { btns.add(Btn(id, if (f) x + w - (bx - x) - bw else bx, by, bw, bh, act)) }
        if (c == 1) {
            val u = min(if (g.wideScreen) 52f else 62f, (w - 24) / 6.1f); val r = b - y; val u2 = (r - 6) / 2
            add("left", x, y, u * 1.1f, r, Act.Left); add("right", x + u * 1.1f + 6 + u + 6, y, u * 1.1f, r, Act.Right); add("soft", x + u * 1.1f + 6, y + u2 + 6, u, u2, Act.Soft); add("flip", x + u * 1.1f + 6, y, u, u2, Act.Flip)
            val q = x + w - u * 2.6f - 6; add("ccw", q, y, u * 1.3f, u2, Act.Ccw); add("cw", q + u * 1.3f + 6, y, u * 1.3f, u2, Act.Cw); add("hard", q, y + u2 + 6, u * 2.6f + 6, u2, Act.Hard)
        } else { val hh = min(58f, b - y); val yy = b - hh; val u = min(110f, (if (g.wideScreen) 200f else w) / 3 - 6); add("ccw", x, yy, u, hh, Act.Ccw); if (g.wideScreen) add("cw", x + w - u, yy, u, hh, Act.Cw) else { add("flip", x + w / 2 - u / 2, yy, u, hh, Act.Flip); add("cw", x + w - u, yy, u, hh, Act.Cw) } }
    }
    private fun tools(x: Float, y: Float, w: Float) {
        val n = if (puzzle != null) 3 else if (cfg.mode == Mode.Practice) 3 else 2; val bw = (w - (n - 1) * 8) / n; btns.add(Btn("undo", x, y, bw, 40f) { undo() }); btns.add(Btn("re", x + bw + 8, y, bw, 40f) { new() }); if (puzzle != null) btns.add(Btn("hint", x + 2 * (bw + 8), y, bw, 40f) { hint = !hint }); if (cfg.mode == Mode.Practice) btns.add(Btn("pal", x + 2 * (bw + 8), y, bw, 40f) { palOpen = !palOpen })
    }
    private fun slot(i: Int) { if (!live) return; var k = 0; while (s.me.sel != i && k++ < 3) s.tap(Act.Slot); s.tap(Act.Hold) }

    // ═══════════ 터치 ═══════════
    private class Ptr(val x0: Float, val y0: Float, val t0: Long) { var x = x0; var y = y0; var ax = x0; var ay = y0; var btn: Btn? = null; var kind = 0; var moved = false; var soft = false; var spread = 0f
        // 손을 떼기 직전 70 ms 의 빠르기 (단위/초)
        private val ts = LongArray(32); private val xs = FloatArray(32); private val ys = FloatArray(32); private var n = 0
        fun add(t: Long) { ts[n and 31] = t; xs[n and 31] = x; ys[n and 31] = y; n++ }
        fun speed(t: Long): Pair<Float, Float> { var i = n - 1; val lo = max(0, n - 32); while (i > lo && t - ts[i and 31] < 70) i--; val d = (t - ts[i and 31]).coerceAtLeast(8) / 1000f; return if (n == 0) 0f to 0f else (x - xs[i and 31]) / d to (y - ys[i and 31]) / d }
        init { add(t0) } }   // kind 0 몸짓 · 1 단추 · 2 문지르기 · 3 짚기 · 4 끝난 것 · 5 두 손가락
    private val ptrs = LinkedHashMap<Int, Ptr>()
    private fun dropAll() { for (p in ptrs.values) { p.btn?.act?.let { s.release(it) }; if (p.soft) s.release(Act.Soft); if (p.kind == 2) s.rub(2, 0) }; ptrs.clear() }
    override fun touch(e: MotionEvent): Boolean {
        if (!(st == St.Run || st == St.Count) || solved || failed || endT > 0f || palOpen || menu || player != null) { if (ptrs.isNotEmpty()) dropAll(); if (player != null && e.actionMasked == MotionEvent.ACTION_DOWN) btns.firstOrNull { it.act == null && it.hit(e.x / g.s, e.y / g.s) }?.let { it.on(); return true }; return false }
        val i = e.actionIndex; val id = e.getPointerId(i)
        when (e.actionMasked) {
            MotionEvent.ACTION_DOWN, MotionEvent.ACTION_POINTER_DOWN -> { if (e.actionMasked == MotionEvent.ACTION_DOWN) dropAll(); down(id, e.getX(i) / g.s, e.getY(i) / g.s, e.eventTime) }
            MotionEvent.ACTION_MOVE -> for (k in 0 until e.pointerCount) ptrs[e.getPointerId(k)]?.let { p -> for (q in 0 until e.historySize) { p.x = e.getHistoricalX(k, q) / g.s; p.y = e.getHistoricalY(k, q) / g.s; p.add(e.getHistoricalEventTime(q)) }; p.x = e.getX(k) / g.s; p.y = e.getY(k) / g.s; p.add(e.eventTime); move(p, e.eventTime) }
            MotionEvent.ACTION_UP, MotionEvent.ACTION_POINTER_UP -> ptrs.remove(id)?.let { p -> p.x = e.getX(i) / g.s; p.y = e.getY(i) / g.s; up(p, e.eventTime) }
            MotionEvent.ACTION_CANCEL -> dropAll()
        }
        return true
    }
    private fun down(id: Int, x: Float, y: Float, t: Long) {
        val p = Ptr(x, y, t); ptrs[id] = p; val b = btns.lastOrNull { it.hit(x, y) }
        if (b != null) { p.kind = 1; p.btn = b; if (b.act != null) { if (live) s.press(b.act) } else { p.kind = 4; b.on() }; return }
        val o = ptrs.values.firstOrNull { it !== p && (it.kind == 0 || it.kind == 3) }
        if (o != null) { if (o.kind == 3) { if (live) s.tap(Act.Cw); p.kind = 4; aim(o); return }; if (o.soft) { s.release(Act.Soft); o.soft = false }; if (!o.moved || t - o.t0 < 350) { o.kind = 5; p.kind = 5; p.spread = hypot(x - o.x, y - o.y); o.spread = p.spread; o.moved = false } else p.kind = 4; return }
        if (Opt.control == 2 && live && x > v.x - 24 && x < v.x + v.bw + 24 && y < v.y + 12 && y > v.y - v.bh - 30) { p.kind = 3; if (!rubSpot(p)) aim(p) }
    }
    private fun rubSpot(p: Ptr): Boolean { if (!s.cfg.touch || s.me.pips <= 0 || !live) return false; val c = v.cellAt(p.x, p.y); return c >= 0 && s.me.g[c] in 1..3 }
    /** 짚어 놓기: 조각 가운데가 손가락 아래 열로 */
    private fun aim(p: Ptr) {
        if (!live || !s.me.hasPiece) return; val g = s.me; val cs = Spec.cells[g.cur.shape][g.r]; val lo = cs.minOf { it and 7 }; val wd = cs.maxOf { it and 7 } + 1 - lo; val want = (((p.x - v.x) / v.cell) - (wd - 1) / 2f).let { floor(it).toInt() }.coerceIn(0, g.w - wd); var k = 0
        while (g.hasPiece && g.x + lo != want && k++ < 20) { val x = g.x; s.tap(if (g.x + lo < want) Act.Right else Act.Left); if (g.x == x) break }
    }
    private fun move(p: Ptr, now: Long) {
        if (!live) return
        when (p.kind) {
            0 -> {
                if (Opt.control == 0) {
                    // 충분히 빠르게 튕기면 손을 뗄 때까지 기다리지 않음
                    val (fx, fy) = p.speed(now); val my = p.y - p.y0; if (abs(fy) > 1500 && abs(my) > 34 && abs(fy) > abs(fx) * 1.8f && abs(my) > abs(p.x - p.x0) * 1.3f) { if (p.soft) { p.soft = false; s.release(Act.Soft) }; s.tap(if (fy > 0) Act.Hard else Act.Hold); p.kind = 4; return }
                }
                if (Opt.control != 0) { if (hypot(p.x - p.x0, p.y - p.y0) > 12) p.moved = true; return }
                val step = max(13f, v.cell) / Opt.sens; val dx = p.x - p.ax; val dy = p.y - p.ay
                if (abs(dx) >= step * (if (p.moved) 1f else 0.5f) && abs(dx) > abs(p.y - p.y0) * (if (p.soft) 0.9f else 0.6f)) { val n = max(1, (abs(dx) / step).toInt()); repeat(n) { s.tap(if (dx > 0) Act.Right else Act.Left) }; p.ax = if (abs(dx) < step) p.x else p.ax + sign(dx) * n * step; p.moved = true; p.ay = p.y }
                else if (!p.soft && dy > max(26f, v.cell * 1.4f)) { p.soft = true; p.moved = true; s.press(Act.Soft); p.ay = p.y } else if (p.soft) { if (p.y > p.ay) p.ay = p.y else if (p.ay - p.y > 14) { p.soft = false; s.release(Act.Soft); p.ay = p.y } } else if (abs(dy) > 14) p.moved = true
            }
            2 -> { val t = v.cellAt(p.x, p.y); var k = 0; while (t >= 0 && s.me.rubbing && k++ < 12) { val at = s.me.rubAt; if (at == t) break; val w = s.me.w; val ddx = t % w - at % w; val ddy = t / w - at / w; val a1 = if (abs(ddx) >= abs(ddy)) at + sign(ddx.toFloat()).toInt() else at + sign(ddy.toFloat()).toInt() * w; val a2 = if (abs(ddx) >= abs(ddy)) (if (ddy == 0) -1 else at + sign(ddy.toFloat()).toInt() * w) else (if (ddx == 0) -1 else at + sign(ddx.toFloat()).toInt()); if (!s.rub(1, a1) && (a2 < 0 || !s.rub(1, a2))) break } }
            3 -> { if (hypot(p.x - p.x0, p.y - p.y0) > 9) p.moved = true; aim(p) }
            5 -> { val q = ptrs.values.filter { it.kind == 5 }; if (q.size == 2) { val d = hypot(q[0].x - q[1].x, q[0].y - q[1].y); if (hypot(p.x - p.x0, p.y - p.y0) > 16) p.moved = true; if (d > p.spread * 1.35f && d - p.spread > 60) { q.forEach { it.kind = 4 }; s.tap(Act.Split) } } }
        }
    }
    private fun up(p: Ptr, t: Long) {
        when (p.kind) {
            1 -> { p.btn!!.act?.let { s.release(it) }; return }; 2 -> { s.rub(2, 0); return }
            3 -> { if (live && p.y < v.y + 30 && p.x > v.x - 40 && p.x < v.x + v.bw + 40) s.tap(Act.Hard); return }
            5 -> { val o = ptrs.values.firstOrNull { it.kind == 5 }; if (o != null) { o.kind = 4; if (live && !p.moved && !o.moved && t - p.t0 < 350) s.tap(Act.Flip) }; return }; 4 -> return
        }
        if (p.soft) s.release(Act.Soft); if (!live || Opt.control != 0) return; val (vx, vy) = p.speed(t); val dy = p.y - p.y0
        if (vy > 750 && dy > 24 && vy > abs(vx) * 1.2f) s.tap(Act.Hard) else if (vy < -650 && dy < -24 && -vy > abs(vx) * 1.2f) s.tap(Act.Hold) else if (!p.moved && t - p.t0 < 280 && hypot(p.x - p.x0, dy) < 14) s.tap(if (p.x < g.w / 2) Act.Ccw else Act.Cw)
    }
    /** 쌓인 칸을 꾹 누르면 문지르기 */
    private fun gestures() {
        if (!live) return; for (p in ptrs.values) if ((p.kind == 0 || p.kind == 3) && !p.moved && !p.soft && android.os.SystemClock.uptimeMillis() - p.t0 > 240 && hypot(p.x - p.x0, p.y - p.y0) < 12 && rubSpot(p)) { if (s.rub(0, v.cellAt(p.x, p.y))) { p.kind = 2; a.haptic.play(Hap.Heavy); a.sfx.play(Snd.Arm, 2) } else p.kind = 4 }
    }
    override fun shaken() { if (live && s.cfg.touch) s.tap(Act.Shake) }
    override fun flicked(dir: Int) { if (live && s.cfg.grain && s.me.charge[1] >= Spec.COST) { s.rub(3, if (dir < 0) 0 else 1); s.tap(Act.Water) } }

    override fun key(k: Int, down: Boolean): Boolean {
        if (k == KeyEvent.KEYCODE_ESCAPE || k == KeyEvent.KEYCODE_P || k == KeyEvent.KEYCODE_BUTTON_START) { if (down) back(); return true }
        if (canUndo && down && (k == KeyEvent.KEYCODE_DEL || k == KeyEvent.KEYCODE_BUTTON_SELECT)) { undo(); return true }
        val act = when (k) {
            KeyEvent.KEYCODE_DPAD_LEFT -> Act.Left; KeyEvent.KEYCODE_DPAD_RIGHT -> Act.Right; KeyEvent.KEYCODE_DPAD_DOWN -> Act.Soft; KeyEvent.KEYCODE_SPACE, KeyEvent.KEYCODE_BUTTON_X -> Act.Hard; KeyEvent.KEYCODE_DPAD_UP -> if (a.pad) Act.Hard else Act.Cw; KeyEvent.KEYCODE_X, KeyEvent.KEYCODE_BUTTON_B -> Act.Cw; KeyEvent.KEYCODE_Z, KeyEvent.KEYCODE_BUTTON_A -> Act.Ccw; KeyEvent.KEYCODE_A, KeyEvent.KEYCODE_BUTTON_R1 -> Act.Flip
            KeyEvent.KEYCODE_C, KeyEvent.KEYCODE_BUTTON_L1 -> Act.Hold; KeyEvent.KEYCODE_V, KeyEvent.KEYCODE_BUTTON_Y -> Act.Slot; KeyEvent.KEYCODE_Q, KeyEvent.KEYCODE_BUTTON_L2 -> Act.Water; KeyEvent.KEYCODE_W, KeyEvent.KEYCODE_BUTTON_R2 -> Act.Wood; KeyEvent.KEYCODE_E, KeyEvent.KEYCODE_BUTTON_THUMBR -> Act.Stone; KeyEvent.KEYCODE_S -> Act.Shake; KeyEvent.KEYCODE_D, KeyEvent.KEYCODE_BUTTON_THUMBL -> Act.Split; else -> return false
        }
        if (!live) return st == St.Count || st == St.Run && player == null; if (down) s.press(act) else s.release(act); return true
    }

    // ═══════════ 그리기 ═══════════
    override fun draw(dt: Float) {
        update(dt); layout(); val m = s.me; if (v.g !== m) v.set(m); val sizes = Opt.patterns; if (player != null && s !== player.s) { s = player.s; v = BoardView(s.me, a); v2 = s.foe?.let { BoardView(it, a, true, true) }; layW = 0f; layout() }
        a.tiles.prepare(g, k, v.cell, sizes); v.events(); v.draw(dt); v2?.let { a.tiles.prepare(g, k, it.cell, sizes); it.events(); it.draw(dt); g.fit(if (net != null) net.link.peer + (if (net.pingMs >= 0) " ${net.pingMs}ms" else "") else I18n.f("컴퓨터 {0}단계", s.cfg.foe), it.x + it.bw / 2, it.y - it.bh - 12, 11f, 66f, k.sub, Al.C) }
        a.tiles.prepare(g, k, 16f, sizes); hud(m); val tr = m.topRow(); a.sfx.tension = (tr / 18f).coerceIn(0f, 1f)
        if (st == St.Count) { val n = ceil(count * 2).toInt(); g.text(if (n > 2) "3" else "$n", v.x + v.bw / 2, v.y - v.bh * .55f, 64f, alpha(k.text, .8f), Al.C, 800) }
        if (player != null) replayBar(); if (lesson != null) lessonBox(); if (palOpen) palette()
        if (solved || failed) { endT += dt; if (endT > .5f) doneBox() } else if (s.ended && player == null && !canUndo) { endT += dt; if (!saved) { saved = true; if (auto == null) { val r = Store.finish(s); rank = r.first; file = r.second }; if (s.winner == 1 || m.phase == Phase.Done) a.sfx.play(Snd.Win); a.sfx.musicOn = false }; if (endT > .8f) { st = St.End; resultBox() } } else if (cfg.mode == Mode.Practice && m.phase >= Phase.Over) { endT = 0f; g.text(T("막혔습니다"), v.x + v.bw / 2, v.y - v.bh / 2, 24f, k.bad, Al.C, 800) }
        if (st == St.Pause) pauseBox(); if (menu && !s.ended) netMenu()
    }
    private fun netMenu() { shade(); val u = a.ui; val (x, y) = panel(218f); val w = min(330f, g.w - 32) - 40; g.fit(T("게임은 계속되고 있습니다"), g.w / 2, y + 30, 18f, w, k.text, Al.C, 800); if (u.button("nr", x + 20, y + 56, w, 46f, T("계속하기"), 1)) menu = false; if (u.button("ng", x + 20, y + 110, w, 42f, T("항복하기"))) { menu = false; s.giveUp() }; if (u.button("nq", x + 20, y + 160, w, 40f, T("나가기"))) a.go(from()) }
    private fun box(b: Btn, on: Boolean = false, col: Int = k.panel) { val p = ptrs.values.any { it.btn === b }; g.round(b.x, b.y, b.w, b.h, 12f, if (p) mix(col, k.text, .16f) else col); g.frame(b.x + .5f, b.y + .5f, b.w - 1, b.h - 1, 12f, if (on) k.accent else k.edge, if (on) 2f else 1f) }
    private fun hud(m: Game) {
        val gr = s.cfg.grain; val next = min(s.cfg.previews, m.queue.size)
        // 홀드 · 다음
        g.round(holdX, holdY, holdW, holdH, 12f, alpha(k.panel, .95f)); g.frame(holdX + .5f, holdY + .5f, holdW - 1, holdH - 1, 12f, if (m.slotsOpen > 1 && m.sel == 0) k.accent else k.edge); if (!s.cfg.noHold) slotDraw(m, 0, holdX, holdY, holdW, holdH, 11f) else g.fit(T("홀드 없음"), holdX + holdW / 2, holdY + holdH / 2, 11f, holdW - 8, k.sub, Al.C); if (m.slots[0].p == null && !s.cfg.noHold) g.text(T("홀드"), holdX + holdW / 2, holdY + holdH / 2, 12f, k.sub, Al.C)
        g.round(nextX, nextY, nextW, nextH, 12f, alpha(k.panel, .95f)); g.frame(nextX + .5f, nextY + .5f, nextW - 1, nextH - 1, 12f, k.edge)
        if (next == 0) g.text(if (s.cfg.previews == 0) "?" else "–", nextX + nextW / 2, nextY + nextH / 2, 16f, k.sub, Al.C) else for (i in 0 until next) { val p = m.queue[i]; val al = if (i == 0) 1f else max(.45f, .92f - i * .1f); if (!g.wideScreen) { val sw = (nextW - 8) / max(4, next); a.tiles.piece(g, p, nextX + 4 + (i + .5f) * sw, nextY + nextH / 2, min(if (i == 0) 12.5f else 10.5f, (sw - 4) / Spec.wide[p.shape]), al) } else if (i < 5) a.tiles.piece(g, p, nextX + nextW / 2, nextY + 24 + i * 40, min(11f, 54f / Spec.wide[p.shape]), al) }
        if (gr && !s.cfg.noHold) for (i in 1..2) { val x = slotX + (i - 1) * 50; val open = i < m.slotsOpen; g.round(x, slotY, 46f, 34f, 9f, alpha(k.panel, if (open) .95f else .4f)); g.frame(x + .5f, slotY + .5f, 45f, 33f, 9f, if (open && m.sel == i) k.accent else alpha(k.edge, if (open) 1f else .5f)); if (open) slotDraw(m, i, x, slotY, 46f, 34f, 8f) else g.text("+", x + 23, slotY + 17, 15f, alpha(k.sub, .5f), Al.C) }
        stats(m)
        // 기운 · 손끝
        for (b in btns) when {
            b.id.startsWith("sk") -> { val i = b.id[2] - '0'; val c = m.charge[i + 1]; val col = k.grain[i + 1]; val armed = (i == 1 && m.rootArmed) || (i == 2 && m.crushArmed); val rdy = c >= Spec.COST || armed; box(b, armed, mix(k.panel, col, if (rdy) .28f else .06f)); val thin = b.w < 98; val q = if (thin) 14f else min(18f, b.h / 2 - 6); val cx = if (thin) b.x + b.w / 2 else b.x + q + 7; val cy = if (thin) b.y + 20 else b.y + b.h / 2; g.ring(cx, cy, q, alpha(col, .25f), 4f); if (armed) g.arc(cx, cy, q, -90f, 359.9f, k.accent, 4f) else { g.arc(cx, cy, q, -90f, min(1f, c / 18f) * 359.9f, col, 4f); if (c > 18) g.arc(cx, cy, q - 5, -90f, (c - 18) / 18f * 359.9f, col, 2.5f) }; g.text(if (armed) "✓" else "$c", cx, cy, 13f, if (rdy) k.text else k.sub, Al.C, 700); if (thin) { g.fit(T(SKN[i]) + (if (i == 0 && rdy) (if (m.facing < 0) " ←" else " →") else ""), b.x + b.w / 2, b.y + 45, 12f, b.w - 8, if (rdy) k.text else k.sub, Al.C, 700); continue }; val tx = cx + q + 6; val tw = b.x + b.w - tx - 5; g.fit(T(SKN[i]), tx, cy - (if (rdy) 7 else 0), 13f, tw, if (rdy) k.text else k.sub, Al.L, 700); if (rdy) g.fit(if (armed) T("취소") else if (i == 0) (if (m.facing < 0) "←" else "→") else T("준비됨"), tx, cy + 9, 11f, tw, k.sub) }
            b.id == "shake" -> { val y = b.y - 13; g.text(T("손끝"), b.x, y, 11.5f, k.sub, Al.L, 600); for (i in 0 until Spec.PIP_MAX) { val px = b.x + 62 + i * 15; g.dot(px, y, 5f, if (i < m.pips) k.accent else k.edge); if (i == m.pips) g.arc(px, y, 5f, -90f, m.pipGain / 60f * 359f, k.accent, 2f) }; box(b); g.fit(T("털기"), b.x + 24, b.y + 16, 13f, 42f, if (m.pips > 0) k.text else k.sub, Al.C, 700) }
            b.id == "split" -> { box(b); g.fit(T("가르기"), b.x + 24, b.y + 16, 13f, 42f, if (m.pips > 0 && !m.riftOn) k.text else k.sub, Al.C, 700) }
            b.id == "pause" -> { box(b); if (player != null) g.text("‹", b.x + 21, b.y + 19, 26f, k.text, Al.C) else { g.round(b.x + 15, b.y + 13, 4f, 16f, 1.5f, k.text); g.round(b.x + 23, b.y + 13, 4f, 16f, 1.5f, k.text) } }
            b.id == "undo" || b.id == "re" || b.id == "hint" || b.id == "pal" -> { box(b, b.id == "hint" && hint); g.fit(T(when (b.id) { "undo" -> "되돌리기"; "re" -> "처음부터"; "hint" -> if (hint) "답 숨기기" else "답 한 수 보기"; else -> "조각 고르기" }), b.x + b.w / 2, b.y + 20, 14f, b.w - 10, k.text, Al.C, 600) }
            b.act != null -> { box(b); icon(b) }
        }
        if (hint && puzzle != null) hintMove(m)
    }
    private fun icon(b: Btn) {
        val x = b.x + b.w / 2; val y = b.y + b.h / 2; val q = min(12f, min(b.w, b.h) * .24f); val c = k.text; val p = android.graphics.Path(); fun ln(vararg f: Float) { p.moveTo(x + f[0] * q, y + f[1] * q); for (i in 2 until f.size step 2) p.lineTo(x + f[i] * q, y + f[i + 1] * q) }
        when (b.act) { Act.Left -> ln(.5f, -1f, -.6f, 0f, .5f, 1f); Act.Right -> ln(-.5f, -1f, .6f, 0f, -.5f, 1f); Act.Soft -> ln(-1f, -.5f, 0f, .6f, 1f, -.5f); Act.Hard -> { ln(0f, -1.1f, 0f, .5f); ln(-.7f, -.2f, 0f, .6f, .7f, -.2f); ln(-.9f, 1.1f, .9f, 1.1f) }; Act.Flip -> { g.text("180°", x, y, 13f, c, Al.C, 700); return }
            Act.Cw -> { p.addArc(x - q, y - q, x + q, y + q, -200f, 250f); ln(1.25f, .1f, .72f, .72f, .1f, .25f) }; Act.Ccw -> { p.addArc(x - q, y - q, x + q, y + q, 130f, 250f); ln(-1.25f, .1f, -.72f, .72f, -.1f, .25f) }; else -> return }
        g.strokePath(p, c, 2.6f)
    }
    private fun slotDraw(m: Game, i: Int, x: Float, y: Float, w: Float, h: Float, c: Float) { val q = m.slots[i]; val p = q.p ?: return; a.tiles.piece(g, p, x + w / 2, y + h / 2 - (if (s.cfg.grain) 3 else 0), min(c, (w - 8) / Spec.wide[p.shape]), if (m.holdUsed && !m.freeHold) .45f else 1f); if (s.cfg.grain && p.grain != Grain.WILD) { val u = (w - 12) / 8; for (z in 0 until 8) g.round(x + 6 + z * u, y + h - 6, u - 1.5f, 2.5f, 1f, if (z < q.age) k.text else k.edge) } }
    private fun stats(m: Game) {
        val c = s.cfg; val big: String; val name: String; val t = Store.time(m.tick)
        when (c.mode) {
            Mode.Sprint -> { name = I18n.f("{0}줄 남음", half(max(0, c.goal * 2 - m.halfLines))); big = t }; Mode.Timed -> { name = Store.time(max(0, c.seconds * 240 - m.tick)); big = Store.num(m.score) }; Mode.Four -> { name = T("이어 지우기") + if (c.challenge) "  " + "●".repeat(m.rests) + "○".repeat(3 - m.rests) else "  ${T("최고")} ${m.bestStreak}"; big = "${m.streak}" }
            Mode.Survive -> { name = T("버틴 시간"); big = t }; Mode.Versus -> { name = "${T("보낸 줄")} ${m.sentTotal} · ${T("받을 줄")} ${m.incoming.sum()}"; big = t }; Mode.Puzzle -> { name = I18n.f("{0}조각", m.queue.size + (if (m.hasPiece) 1 else 0) + m.slots.count { it.full }); big = "${T("퍼즐")} ${Data.puzzles.indices.count { it <= c.index && Data.puzzles[it].set == c.set }}" }; Mode.Lesson -> { name = T(lesson!!.goalText); big = T(lesson!!.title) }; Mode.Practice -> { name = "${T("줄")} ${half(m.halfLines)} · ${T("녹인 칸")} ${m.dissolved}"; big = T("연습장") }
            else -> { name = "${I18n.f("{0}단계", m.level)} · ${I18n.f("{0}줄", half(m.halfLines))} · ${t.substringBefore('.')}"; big = Store.num(m.score) }
        }
        if (g.wideScreen) { g.fit(Menu.title(c), statX, statY + 10, 13f, statW, k.sub, Al.L, 600); g.fit(big, statX, statY + 34, 26f, statW, k.text, Al.L, 800); g.fit(name, statX, statY + 58, 12.5f, statW, k.sub, Al.L, 600); rift(m, statX, statY + 78, statW) }
        else { g.fit(big, statX + statW, statY + 9, 22f, statW * .52f, k.text, Al.R, 800); g.fit(name, statX, statY + 9, 12.5f, statW * .46f, k.sub, Al.L, 600); rift(m, statX, statY + 26, statW) }
        if (c.mode == Mode.Survive) { g.round(v.x, v.y + 7, v.bw, 4f, 2f, k.edge); g.round(v.x, v.y + 7, v.bw * m.riseLeft / max(1, m.riseTotal), 4f, 2f, k.bad) }
    }
    private fun half(h: Int) = if (h % 2 == 0) "${h / 2}" else "${h / 2}.5"
    private fun rift(m: Game, x: Float, y: Float, w: Float) {
        val c = s.cfg; if (!c.grain || (!c.rift && !m.riftOn) || m.w < 8 || lesson != null || puzzle != null) return; val t = if (m.riftOn) I18n.f("갈라짐 — {0}조각 남음", m.riftCount) else I18n.f("갈라짐까지 {0}조각", m.riftCount); val hot = m.riftOn || m.riftCount <= Spec.RIFT_WARN; val tw = g.measure(t, 11f, 600); g.fit(t, x, y, 11f, w * .6f, if (hot) k.bad else k.sub, Al.L, 600); val bx = x + min(tw, w * .6f) + 8; val bw = x + w - bx; if (bw > 16) { g.round(bx, y - 2, bw, 4f, 2f, k.edge); g.round(bx, y - 2, bw * min(1f, m.riftCount / (if (m.riftOn) 12f else 36f)), 4f, 2f, if (hot) k.bad else k.accent) }
    }
    private fun hintMove(m: Game) {
        val mv = puzzle!!.answer.split(' ').getOrNull(m.pieces) ?: return; val sb = StringBuilder(); var q = mv; while (q.isNotEmpty() && !q[0].isDigit()) { sb.append(T(when (q[0]) { 'H' -> "홀드"; 'W' -> "뿌리내리기"; 'C' -> "짓누르기"; '<' -> "왼쪽으로 기울이기"; else -> "오른쪽으로 기울이기" })).append(" → "); q = q.substring(1) }; val (r, x) = q.split('.').map { it.toInt() }; if (r > 0) sb.append(I18n.f("오른쪽으로 {0}번 돌리기", r)).append(" → "); sb.append(I18n.f("왼쪽 끝을 {0}번째 칸에 놓기", x + 1))
        val t = sb.toString(); val h = g.paraH(t, v.bw.coerceAtLeast(220f), 13.5f, 600) + 18; val w = v.bw.coerceAtLeast(220f) + 20; val bx = v.x + v.bw / 2 - w / 2; val by = v.y - v.bh + 40; g.round(bx, by, w, h, 12f, alpha(k.panel, .94f)); g.frame(bx, by, w, h, 12f, k.accent); g.para(t, bx + 10, by + 9, w - 20, 13.5f, k.text, 600)
    }
    private fun lessonBox() {
        val l = lesson!!; if (st == St.Pause) return; val w = if (g.wideScreen) min(230f, statW + 70) else min(g.w - 40, 340f); val x = if (g.wideScreen) statX else (g.w - w) / 2; val y = if (g.wideScreen) statY + 70 else v.y - v.bh + 20; val t = T(l.text); val h = g.paraH(t, w - 28, 13.5f) + g.paraH("◎ " + T(l.goalText), w - 28, 14f, 700) + 34
        g.round(x, y, w, h, 14f, alpha(k.panel, .93f)); g.frame(x, y, w, h, 14f, k.edge); val q = g.para(t, x + 14, y + 12, w - 28, 13.5f, k.text); g.para("◎ " + T(l.goalText), x + 14, y + 20 + q, w - 28, 14f, k.accent, 700)
    }
    private fun shade() = g.rect(0f, 0f, g.w, g.h, alpha(k.bg, .78f))
    private fun panel(h: Float, w: Float = min(330f, g.w - 32)): Pair<Float, Float> { val x = (g.w - w) / 2; val y = max(g.top + 6, (g.h - h) / 2); g.round(x, y, w, h, 20f, k.panel); g.frame(x, y, w, h, 20f, k.edge); return x to y }
    private fun pauseBox() {
        shade(); val u = a.ui; if (settings) { SettingsScreen.panel(a, g.left + 18, g.top + 14, g.w - g.left - g.right - 36, g.h - g.top - g.bottom - 82); if (u.button("sclose", g.w / 2 - 80, g.h - g.bottom - 58, 160f, 46f, T("닫기"), 1)) settings = false; return }
        val give = s.cfg.endless || cfg.mode == Mode.Survive || cfg.mode == Mode.Four; val n = if (give) 5 else 4; val bh = if (g.wideScreen) 40f else 46f; val (x, y) = panel(78 + n * (bh + 8) + 8); val w = min(330f, g.w - 32) - 40; g.text(T("일시정지"), g.w / 2, y + 28, 21f, k.text, Al.C, 800); g.text(Menu.title(cfg), g.w / 2, y + 52, 13f, k.sub, Al.C); var by = y + 70
        if (u.button("resume", x + 20, by, w, bh, T("계속하기"), 1)) resume(); by += bh + 8; if (u.button("again", x + 20, by, w, bh, T("다시 시작"))) new(); by += bh + 8; if (u.button("set", x + 20, by, w, bh, T("설정"))) settings = true; by += bh + 8
        if (give) { if (u.button("give", x + 20, by, w, bh, T("여기서 끝내고 기록하기"))) { s.giveUp(); st = St.Run }; by += bh + 8 }; if (u.button("quit", x + 20, by, w, bh, T("그만두기"))) a.go(from())
    }
    private fun doneBox() {
        shade(); val u = a.ui; val (x, y) = panel(if (solved) 184f else 184f); val w = min(330f, g.w - 32) - 40; val nx = if (lesson != null) (if (cfg.index + 1 < Lessons.all.size) cfg.index + 1 else -1) else (cfg.index + 1 until Data.puzzles.size).firstOrNull { Data.puzzles[it].set == cfg.set } ?: -1; val last = nx < 0; g.text(T(if (!solved) "조각이 떨어졌습니다" else if (lesson != null) "잘했어요!" else "모두 비웠습니다!"), g.w / 2, y + 38, 22f, if (solved) k.accent else k.text, Al.C, 800)
        if (solved) { if (u.button("next", x + 20, y + 72, w, 48f, T(if (last) "끝! 돌아가기" else "다음"), 1)) { if (last) a.go(from()) else a.go(PlayScreen(a, if (lesson != null) Lessons.all[nx].phoneConfig(nx) else Data.puzzles[nx].config(nx), from)) } } else if (u.button("undo2", x + 20, y + 72, w, 48f, T("되돌리기"), 1)) undo()
        if (u.button("re2", x + 20, y + 128, w / 2 - 4, 42f, T(if (solved) "다시 하기" else "처음부터"))) new(); if (u.button("list", x + 24 + w / 2, y + 128, w / 2 - 4, 42f, T("목록"))) a.go(from())
    }
    private fun resultBox() {
        shade(); val u = a.ui; val m = s.me; val c = s.cfg; val (x, y) = panel(if (g.wideScreen) 332f else 372f); val w = min(330f, g.w - 32); val d = if (g.wideScreen) 8f else 0f; val cx = g.w / 2
        g.text(T(when { c.mode == Mode.Versus -> if (s.winner == 1) "이겼습니다!" else if (s.winner == 3) "비겼습니다" else "졌습니다"; c.mode == Mode.Sprint && m.phase == Phase.Done -> "다 지웠습니다!"; c.mode == Mode.Timed && m.phase == Phase.Done -> "시간 끝!"; c.mode == Mode.Four -> "이어 지우기 끝"; else -> "막혔습니다" }), cx, y + 34 - d, 20f, k.text, Al.C, 800)
        val cnt = Store.counts(s); g.fit(if (cnt || c.mode == Mode.Four) Store.show(c.mode, Store.value(s)) else if (c.mode == Mode.Sprint) I18n.f("{0}줄 남음", max(0, c.goal - m.lines)) else Store.time(m.tick), cx, y + 76 - d * 2, 38f, w - 40, if (rank == 1) k.accent else k.text, Al.C, 800); if (rank == 1) g.text(T("새 기록!"), cx, y + 108 - d * 2, 14f, k.accent, Al.C, 700) else if (rank > 0) g.text(I18n.f("내 기록 {0}위", rank), cx, y + 108 - d * 2, 13f, k.sub, Al.C, 600)
        val rows = listOf("점수" to Store.num(m.score), "줄" to half(m.halfLines), "조각" to "${m.pieces}", "1초에 놓은 조각" to String.format(java.util.Locale.US, "%.2f", m.pieces * 240.0 / max(1, m.tick)), "가장 길게 이어 지우기" to "${m.bestStreak}", "녹인 칸" to "${m.dissolved}", "울림 · 최고" to "${m.echoes} · ${m.bestEcho}", "능력 · 끼움" to "${m.skills} · ${m.tucks}"); val cw = (w - 52) / 2; val r0 = y + 136 - d * 3
        rows.forEachIndexed { i, r -> val rx = x + 18 + (i / 4) * (cw + 16); val ry = r0 + i % 4 * 25; g.fit(T(r.first), rx, ry, 12f, cw - g.measure(r.second, 13.5f, 700) - 6, k.sub); g.text(r.second, rx + cw, ry, 13.5f, k.text, Al.R, 700) }
        if (saved && auto == null) g.fit(I18n.f("+{0} 코인 · 모두 {1}", Store.lastCoins, Store.num(Store.coins.toLong())), cx, r0 + 98 + 116, 13f, w - 40, k.accent, Al.C, 700)
        val by = r0 + 98; if (net != null) { if (net.lost) g.fit(T(net.why), cx, by + 24, 15f, w - 40, k.sub, Al.C, 600) else if (u.button("again", x + 18, by, w - 36, 48f, T(if (again) "상대를 기다리는 중…" else if (net.foeReady) "상대가 다시 하자고 합니다 — 받기" else "다시 하기"), if (again) 2 else 1, 16f)) { again = true; net.ready() } } else if (u.button("again", x + 18, by, w - 36, 48f, T("다시 하기"), 1, 16f)) { new(); return }; if (u.button("watch", x + 18, by + 56, (w - 44) / 2, 42f, T("다시 보기"), if (file == null) 2 else 0)) file?.let { a.watch(it, from) }; if (u.button("quit", x + 26 + (w - 44) / 2, by + 56, (w - 44) / 2, 42f, T("나가기"))) a.go(from())
    }
    private fun replayBar() {
        val u = a.ui; val p = player!!; val w = min(380f, g.w - 24); val x = (g.w - w) / 2; val y = g.h - g.bottom - 58; g.round(x, y, w, 50f, 14f, alpha(k.panel, .96f)); g.frame(x, y, w, 50f, 14f, k.edge)
        if (u.button("rp", x + 6, y + 6, 64f, 38f, T(if (p.ended) "처음부터" else if (rpPause) "계속" else "멈춤"), 1, 13f)) { if (p.ended) { p.seek(0); s = p.s; v.set(s.me); layW = 0f; acc = 0.0 } else rpPause = !rpPause }
        val n = u.slider("seek", x + 86, y - 13, w - 176, "", "", s.me.tick.toFloat(), 0f, max(1f, p.r.ticks.toFloat()), 1f).toInt(); if (abs(n - s.me.tick) > 60 && u.down) { p.seek(n); if (p.s !== s) { s = p.s; v2 = s.foe?.let { BoardView(it, a, true, true) } }; v.set(s.me); acc = 0.0 }
        if (u.button("sp", x + w - 74, y + 6, 68f, 38f, "×" + listOf("½", "1", "2", "4", "8")[speed], 0, 14f)) speed = (speed + 1) % 5
    }
    private var sixTab = 0
    private fun palette() {
        val u = a.ui; val m = s.me; val w = min(360f, g.w - 24); val x = (g.w - w) / 2; val y = if (g.wideScreen) g.top + 10 else v.y - v.bh + 20; val cw = (w - 20 - 6 * 5) / 7; g.round(x, y, w, 348f, 16f, k.panel); g.frame(x, y, w, 348f, 16f, k.edge)
        val six = s.cfg.set == SetKind.Six; val ps = if (six && sixTab == 1) IntArray(60) { Spec.SIX0 + it } else if (six) Spec.bags[0] else Spec.bags[s.cfg.set.ordinal].distinct().toIntArray(); val per = if (ps.size > 40) 10 else 7; val gp = if (per == 10) 3f else 5f; val pw = (w - 20 - gp * (per - 1)) / per; val rh = if (per == 10) 26f else 40f; var py0 = y + 10
        if (six) { sixTab = u.choice("six", x + 10, py0, w - 20, null, listOf(T("2 ~ 5칸"), T("6칸")), sixTab); py0 += 48 }
        for (i in ps.indices) { val sh = ps[i]; val px = x + 10 + i % per * (pw + gp); val py = py0 + i / per * (rh + gp); val hit = u.card("p$sh", px, py, pw, rh, m.hasPiece && m.cur.shape == sh); a.tiles.piece(g, Piece(sh, pal), px + pw / 2, py + rh / 2, if (per == 10) 4f else 6.6f); if (hit) { m.setPiece(Piece(sh, pal)); palOpen = false } }
        val n = u.choice("pg", x + 10, y + 240, w - 20, null, listOf("물결", "나뭇결", "돌결", "온결").map { T(it) }, pal - 1) + 1; if (n != pal) { pal = n; m.setPiece(Piece(m.cur.shape, pal)) }
        val bw = (w - 36) / 3; if (u.button("fill", x + 10, y + 292, bw, 44f, T("기운 채우기"), 0, 13f)) { for (i in 1..3) m.charge[i] = Spec.CAP; m.pips = Spec.PIP_MAX }; if (u.button("wipe", x + 18 + bw, y + 292, bw, 44f, T("판 비우기"), 0, 13f)) { m.g.fill(0); m.id.fill(0); m.findBonds() }; if (u.button("pc", x + 26 + bw * 2, y + 292, bw, 44f, T("닫기"), 1, 13f)) palOpen = false
    }
    init { new() }
    companion object {
        private val SPEEDS = doubleArrayOf(.5, 1.0, 2.0, 4.0, 8.0); private val SK = arrayOf(Act.Water, Act.Wood, Act.Stone); private val SKN = arrayOf("기울이기", "뿌리내리기", "짓누르기")
        fun modeName(c: Config) = when (c.mode) { Mode.Endless -> "끝없이"; Mode.Sprint -> "줄 빨리 지우기"; Mode.Timed -> "제한 시간"; Mode.Four -> if (c.challenge) "4와이드 도전" else "4와이드 연습"; Mode.Survive -> "버티기"; Mode.Puzzle -> "퍼즐"; Mode.Versus -> "대전"; Mode.Practice -> "연습장"; Mode.Quad -> "4칸 조각만"; Mode.Penta -> "5칸 조각만"; else -> "배우기" }
    }
}
