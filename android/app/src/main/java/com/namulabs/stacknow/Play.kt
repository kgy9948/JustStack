// 플레이 화면: 배치 · 터치 조작(밀기 / 단추 / 짚어 놓기) · 폰 기믹(문지르기 · 털기 · 가르기 · 휙 기울이기)
package com.namulabs.stacknow

import android.view.KeyEvent
import android.view.MotionEvent
import com.namulabs.stacknow.core.*
import kotlin.math.*

class PlayScreen private constructor(a: App, private val cfg: Config, private val from: () -> Screen, private val player: Player?, val net: NetMatch? = null, private val day: Int = 0, private val ticket: Ticket? = null, private val begin: Game? = null) : Screen(a) {
    constructor(a: App, m: NetMatch, from: () -> Screen) : this(a, m.s!!.cfg, from, null, m)
    private var menu = false; private var again = false; private fun mySpeed() = Opt.speeds(Config(previews = Opt.previews))
    /** 상대와 주고받기. 상대가 연 새 판으로 바뀌었으면 true */
    private fun pump(n: NetMatch): Boolean { var b = n.pump(mySpeed()); if (!b && again && n.foeReady && n.link.host && !n.lost) { n.open(s.start.copy(seed = System.nanoTime() xor (System.currentTimeMillis() shl 20)), mySpeed()); b = true }; if (b) new(); n.link.flush(); return b }
    constructor(a: App, c: Config, from: () -> Screen) : this(a, c, from, null)
    constructor(a: App, r: Replay, from: () -> Screen) : this(a, r.cfg, from, Player(r))
    // ═══════════ 1.6: 내 최고 기록과 나란히 · 오늘의 판 · 도전장 · 복기 ═══════════
    var rival: Player? = null; private set; val review = player?.let { ReviewBox(a, it.r) }; private var copied = 0f
    /** 상대 판이든 최고 기록이든 작은 판이 하나 더 있는가 */
    private val second get() = s.foe != null || rival != null
    fun openReview() { review?.start(); relayout() }
    private fun findRival() {
        rival = null; if (!Opt.rival || player != null || net != null || canUndo || auto != null || ticket != null || cfg.mode == Mode.Versus || edit != null) return
        val f = (if (day > 0) Store.dayBest(day, ctl == 3) else Store.top(s.cfg.copy(assist = ctl == 3).key()).firstOrNull())?.replay ?: return; rival = runCatching { Player(Store.open(f)) }.getOrNull()
    }
    private fun stepRival() { val r = rival ?: return; while (r.s.me.tick < s.me.tick && !r.ended) r.step() }
    /** 같은 시각의 최고 기록과의 차이 (1 앞섬 · -1 뒤짐) */
    private fun lead(r: Player): Pair<Int, String> {
        val m = s.me; val b = r.s.me; val d: Double; val t: String; when (cfg.mode) { Mode.Sprint -> { d = (m.halfLines - b.halfLines) / 2.0; t = I18n.f("{0}줄", half(abs(m.halfLines - b.halfLines))) }; Mode.Four -> { d = (m.bestStreak - b.bestStreak).toDouble(); t = I18n.f("{0}번", abs(d).toInt()) }; else -> { d = (m.score - b.score).toDouble(); t = Store.num(abs(m.score - b.score)) } }
        return sign(d).toInt() to if (d == 0.0) T("나란히") else I18n.f(if (d > 0) "{0} 앞섬" else "{0} 뒤짐", t)
    }
    private fun clip(t: String) = runCatching { (a.act.getSystemService(android.content.Context.CLIPBOARD_SERVICE) as android.content.ClipboardManager).setPrimaryClip(android.content.ClipData.newPlainText("JustStack", t)) }.isSuccess
    private val canDare get() = player == null && net == null && Ticket.can(s.cfg) && Store.counts(s)
    private fun copyDare() { val c = s.cfg; val v = Store.value(s); if (clip("JustStack " + T("도전장") + " · " + Menu.title(c) + " · " + Store.show(c.mode, v) + "\n" + Ticket.make(s.cfg.copy(seed = s.start.seed), v.toLong()))) copied = 2.5f else a.sfx.play(Snd.Deny) }
    /** 도전장의 값과 견줌: 1 이김 · 0 같음 · -1 못 미침 */
    private fun dareResult(t: Ticket): Int { if (!Store.counts(s)) return -1; val q = sign(Store.value(s) - t.value).toInt(); return if (cfg.mode == Mode.Sprint) -q else q }
    private fun orders(b: OrderBook, x: Float, y: Float, w: Float, tall: Boolean) {
        for (i in 0..1) {
            val o = b.now[i]; val cw = if (tall) w else (w - 8) / 2; val cx = if (tall) x else x + i * (cw + 8); val cy = if (tall) y + i * 50 else y; val late = o.left <= 5; val q = min(1f, o.got / o.need.toFloat()); val c = if (o.t == Ask.Grain) k.grain[o.grain] else k.accent
            g.round(cx, cy, cw, 45f, 10f, alpha(k.panel, .95f)); g.frame(cx + .5f, cy + .5f, cw - 1, 44f, 10f, if (late) k.bad else k.edge, if (late) 2f else 1f); g.fit(o.text(), cx + 9, cy + 12, 12.5f, cw - 18, k.text, Al.L, 700); g.round(cx + 9, cy + 21.5f, cw - 18, 5f, 2.5f, k.edge); if (q > 0) g.round(cx + 9, cy + 21.5f, max(5f, (cw - 18) * q), 5f, 2.5f, c)
            g.text("${o.got}/${o.need}", cx + 9, cy + 35.5f, 11f, k.sub, Al.L, 600); g.fit(I18n.f("{0}조각 남음", o.left), cx + cw - 9, cy + 35.5f, 11f, cw - 62, if (late) k.bad else k.sub, Al.R, 600)
        }
    }
    private fun reviewAt(i: Int) { val p = player ?: return; val m = review!!.moments?.getOrNull(i) ?: return; if (m.tick != s.me.tick) { p.seek(m.tick); if (p.s !== s) { s = p.s; v2 = s.foe?.let { BoardView(it, a, true, true) } } }; acc = 0.0; rpPause = true; review.show(i); v.set(review.view!!) }
    private fun reviewOff() { val r = review ?: return; if (r.view == null) return; r.off(); v.set(s.me) }
    private fun playOn() { val r = review!!; val m = r.now?.at ?: s.me; if (m.phase >= Phase.Over) { a.sfx.play(Snd.Deny); return }; rpPause = true; val me = this; a.go(goOn(a, m) { me.also { q -> q.relayout() } }) }

    enum class St { Count, Run, Pause, End }
    lateinit var s: Session; private lateinit var v: BoardView; private var v2: BoardView? = null; var st = St.Count; private var count = 0f; private var acc = 0.0; private var endT = 0f; private var saved = false; private var rank = 0; private var file: String? = null; private var settings = false; private var best: Rec? = null
    private val undo = ArrayList<Game>(); private var undoAt = -1; private var solved = false; private var failed = false; private var hint = false; private var speed = 1; private var rpPause = false; private var btns = ArrayList<Btn>(); private var pal = 1; private var palOpen = false
    private val puzzle get() = if (cfg.mode == Mode.Puzzle) Data.puzzles[cfg.index] else null; private val lesson get() = if (cfg.mode == Mode.Lesson) Lessons.all[cfg.index] else null; private val canUndo get() = player == null && (cfg.mode == Mode.Practice || puzzle != null || lesson != null)
    /** 시험용: 스스로 둠 */
    var auto: Bot? = null

    private fun new() {
        if (player != null) s = player.s else if (net != null) { s = net.s!!; menu = false; again = false } else {
            s = Session(if (puzzle != null || lesson != null) Opt.speeds(cfg.copy()) else if (day > 0 || ticket != null || begin != null) Opt.speeds(cfg.copy()) else Opt.ready(cfg)); begin?.let { s.me = it.copy(s.cfg) }; puzzle?.apply(s.me); lesson?.let { it.apply(s.me); s.me.pips = Spec.PIP_MAX }; if (cfg.mode == Mode.Practice) { s.me.freeHold = true; s.me.pips = 3 }; if (canUndo) s.recording = false
        }
        s.me.events.clear(); v = BoardView(s.me, a); findRival(); copied = 0f; v2 = (s.foe ?: rival?.s?.me)?.let { BoardView(it, a, true, true) }; undo.clear(); undoAt = -1; acc = 0.0; endT = 0f; saved = false; rank = 0; file = null; solved = false; failed = false; hint = false; best = null; st = if (canUndo || player != null) St.Run else St.Count; count = if (net != null) 3f else 1.5f; snap(); a.sfx.tension = 0f; a.sfx.musicOn = true; relayout(); keys.clear(); ptrs.clear(); run = AssistRun(s); later = null; aKey = 0; aPiece = -1; clearSel(); born = -1; hardAt = -1; if (edit == null && ctl == 3 && player == null && !Opt.asSeen) intro = true
    }
    override val animating get() = net != null || edit != null || intro || st == St.Run || st == St.Count || endT < 1.5f || a.ui.moving
    override val fixed get() = edit == null; val playing get() = edit == null && player == null && !intro && (st == St.Run || st == St.Count) && !solved && !failed && endT == 0f
    override fun leave() { a.sfx.musicOn = false; review?.close(); net?.let { if (!s.ended) { s.giveUp(); it.pump(mySpeed()) }; it.link.close() } }
    private fun snap() { if (!canUndo || s.me.pieces == undoAt || s.me.phase != Phase.Play || !s.me.hasPiece) return; undoAt = s.me.pieces; undo.add(s.me.copy()); if (undo.size > 200) undo.removeAt(0) }
    private fun undo() {
        if (!canUndo || undo.isEmpty()) return; val moved = s.me.pieces > undo.last().pieces || s.me.phase != Phase.Play || !s.me.hasPiece; if (!moved && undo.size > 1) undo.removeAt(undo.size - 1); val g = undo.last(); s.me = g.copy(); undoAt = g.pieces; v.set(s.me); solved = false; failed = false; endT = 0f; st = St.Run; run.stop(); aKey = 0; aPiece = -1; clearSel(); a.sfx.play(Snd.SlotClose)
    }
    private fun judge() {
        val g = s.me; if (g.phase == Phase.Clearing || g.pieces == 0) return; val ok = if (puzzle != null) Puzzle.solved(g) else lesson?.goal?.invoke(g) ?: false
        if (ok && !solved) { solved = true; Store.markDone(if (puzzle != null) "puzzle" else "lesson", cfg.index); a.sfx.play(Snd.Win) } else if ((puzzle != null || lesson != null) && g.phase >= Phase.Over && !failed) { failed = true; a.sfx.play(Snd.Deny) }
    }
    private val live get() = st == St.Run && player == null && !solved && !failed && !s.ended

    private fun update(dt: Float) {
        if (net != null && pump(net)) return; if (intro || edit != null) return
        if (st == St.Count) { val o = ceil(count * 2); count -= dt; if (count <= 0) { st = St.Run; a.sfx.play(Snd.Go); keys.again(); for (p in ptrs.values) if (p.kind == 6) point(p, true) } else if (ceil(count * 2) != o) a.sfx.play(Snd.Count); return }
        if (st != St.Run) return; gestures(); if (ctl == 3) { assistTick(); seek() }
        if (player != null) { if (review?.view != null) { review.step(dt); return }; if (rpPause) return; acc += dt * Spec.TPS * SPEEDS[speed]; while (acc >= 1) { acc--; if (!player.ended) player.step() }; return }
        if (solved || failed) return; acc += (if (net != null) dt else min(dt, 0.25f)) * Spec.TPS; while (acc >= 1) { acc--; if (s.ended) continue; auto?.step(s.me); if (run.busy) run.pump(); s.step(); watch(); stepRival(); if (canUndo) { snap(); judge(); if (solved || failed) break } }
    }
    fun pause() { if (net != null) { if (!s.ended) { menu = !menu; s.me.releaseAll(); dropAll() }; return }; if (st == St.Pause || st == St.End || player != null) { if (player != null) rpPause = true; return }; s.me.releaseAll(); run.stop(); clearSel(); dropAll(); st = St.Pause; a.sfx.musicOn = false; a.ui.cancel() }
    private fun resume() { settings = false; st = if (canUndo) St.Run else St.Count; count = 1f; Opt.speeds(Config()).let { s.tune(it.das100, it.move100, it.soft100) }; a.sfx.musicOn = true; relayout(); a.ui.cancel(); if (ctl == 3 && !Opt.asSeen) intro = true }
    override fun blur() { if (net != null) { s.me.releaseAll(); dropAll(); return }; if (st == St.Run || st == St.Count) if (!s.ended || player != null) pause() }
    override fun back(): Boolean { edit?.let { it.done(); return true }; if (intro) { a.go(from()); return true }; if (settings) { settings = false; return true }; if (palOpen) { palOpen = false; return true }; if (net != null) { if (s.ended) a.go(from()) else pause(); return true }; if (player != null || st == St.End || solved || failed) a.go(from()) else if (st == St.Pause) resume() else pause(); return true }

    // ═══════════ 배치 ═══════════
    private var layKey = 0; private var holdX = 0f; private var holdY = 0f; private var holdW = 64f; private var holdH = 56f; private var nextX = 0f; private var nextY = 0f; private var nextW = 0f; private var nextH = 0f; private var statX = 0f; private var statY = 0f; private var statW = 0f; private var slotX = 0f; private var slotY = 0f; private var skX = 0f; private var skY = 0f; private var skW = 0f; private var skV = false; private var ordX = 0f; private var ordY = 0f; private var ordW = 0f
    /** 사람과의 대전에서는 어시스트 대신 짚어 놓기 */
    val ctl get() = if (Opt.control == 3 && net != null) 2 else Opt.control
    private var area = Box(0f, 0f, 1f, 1f); private var block = ArrayList<Box>(); private var raw = HashMap<String, Btn>(); private var zoom = 1f
    private fun relayout() { layKey = 0 }
    override fun resized() { relayout(); dropAll(); edit?.drag = null }
    private fun layout() {
        val key = java.util.Objects.hash(g.w, g.h, g.left, g.top, g.right, g.bottom, s.me.slotsOpen, Opt.control, Opt.lefty, Opt.pad, Opt.padOld, Opt.asAsk, palOpen, edit?.n ?: -1, s.me.w, second, review?.open, s.me.orders != null) or 1; if (key == layKey) return; layKey = key
        btns = ArrayList(); block = ArrayList(); raw = HashMap(); zoom = 1f; val w = g.w; val h = g.h; val b = h - g.bottom - 8 - (if (player != null) 56 + (if (g.wideScreen) 0f else review!!.height(false) + 6) else 0f); val t = g.top + 8; val gr = s.cfg.grain; val touch = s.cfg.touch && gr; val play = player == null; val x0 = g.left + 8; val uw = w - g.left - g.right - 16; area = Box(x0, t, uw, b - t)
        btns.add(Btn("pause", g.left + 8, t, 42f, 42f) { if (player != null) back() else pause() }); val pads = play && ctl > 0; val spots = if (pads) edit?.spots ?: Opt.spots(Pads.key(ctl, g)) else emptyMap(); val short = min(w, h)
        fun base(z: Float, side: Float) = Pads.base(ctl, area, side, z, Opt.lefty, Opt.padOld, Opt.asAsk, s.cfg.noHold)
        fun spot(q: Btn, z: Float = 1f): Btn { raw[q.id] = q; val p = spots[q.id] ?: return q; return q.move(x0 + p.x * uw, b - p.y * short * z, p.k) }
        if (!g.wideScreen) {
            holdX = g.left + 58; holdY = t; nextX = holdX + holdW + 8; nextY = t; nextW = w - g.right - 8 - nextX; nextH = holdH; slotX = g.left + 8; slotY = t + 62; statX = slotX + (if (s.me.slotsOpen > 1 || gr) 104 else 0); statY = t + 64; statW = w - 10 - statX
            val sk = if (gr && play) 66f else 0f; val tl = if (canUndo) 48f else 0f; val ord = s.me.orders != null; val head = statY + 34 + (if (ord) 50 else 0); ordX = g.left + 10; ordY = statY + 34; ordW = w - g.left - g.right - 20; val foe = if (second) 68f else 0f; val wall = 14f
            // 단추가 아무리 커도 판의 한 칸은 이만큼 남김
            val most = b - 6 - sk - tl - head - (if (h > 800) 14.5f else 12f) * (Spec.VISIBLE + 1.6f); var pad = 0f; var ps = emptyList<Btn>()
            if (pads) {
                // 옮긴 단추가 판을 밀어 올려도 처음 배치 높이의 1.3배(또는 두 줄)까지만: 판이 작아져 버리지 않게
                val need = b - base(Opt.pad, 0f).minOf { it.y } + 4; zoom = min(1f, most / need); val z = Opt.pad * zoom; ps = base(z, 0f).map { spot(it, zoom) }; val tall = min(max(60f, most), max(need * zoom * 1.3f, 150f * z)); val box = Box(x0, b - tall, uw, tall); ps = ps.map { Pads.fit(it, emptyList(), box) }; pad = b - ps.minOf { it.y } + 4 }
            val low = b - pad - sk - tl - 6; val cell = min((w - g.left - g.right - wall * 2 - foe) / s.me.w, (low - head) / (Spec.VISIBLE + 1.6f)); v.place(g.left + wall + (w - g.left - g.right - wall * 2 - foe) / 2, low, cell); v2?.place(w - g.right - 8 - 30, low, 60f / s.me.w)
            skV = false; skX = g.left + 10; skY = b - pad - tl - 58; skW = (w - g.left - g.right - 20 - (if (touch) 108 else 0) - 16) / 3; if (sk > 0) skills(touch, w - g.right - 10 - 100, skY); ps.forEach { btns.add(bind(it)) }; if (canUndo) tools(g.left + 10, b - pad - 42, w - g.left - g.right - 20, false)
        } else {
            val cell = min((b - g.top - 8) / (Spec.VISIBLE + 1.7f), (w - g.left - g.right - 424 - (if (second) 80 else 0)) / s.me.w); val cx = (g.left + w - g.right) / 2 - (if (second) 40 else 0); v.place(cx, b, cell); val bl = cx - cell * s.me.w / 2 - 18; val br = cx + cell * s.me.w / 2 + 18; v2?.place(br + 36, b, 60f / s.me.w); val rx = br + (if (second) 80 else 0)
            holdX = bl - holdW; holdY = t; slotX = bl - 92; slotY = t + 62; nextX = rx; nextY = t; nextW = 64f; nextH = min(5, max(1, s.cfg.previews)) * 40f + 8; statX = rx + 74; statY = t; statW = min(130f, w - g.right - 8 - statX)
            ordX = statX; ordY = statY + 92 + (if (touch && play) 64 else 0); ordW = statW; skV = true; skW = 104f; skX = bl - skW; skY = slotY + 42; if (gr && play) skills(touch, statX, statY + 92); val left = if (gr && play) skX else holdX; if (canUndo) tools(x0, t + 50, min(130f, left - 10 - x0), true)
            if (pads) {
                for (q in btns) block.add(Box(q.x - 4, q.y - 4, q.w + 8, q.h + 8)); block.add(Box(v.x - 10, v.y - v.bh - 12, v.bw + 20, v.bh + 24)); block.add(Box(holdX - 4, holdY, holdW + 8, holdH + 4)); if (gr && !s.cfg.noHold) block.add(Box(slotX - 4, slotY - 4, 104f, 42f)); block.add(Box(nextX - 4, nextY, nextW + 8, nextH + 4)); block.add(Box(statX - 2, statY, statW + 4, 86f)); v2?.let { block.add(Box(it.x - 6, it.y - it.bh - 20, it.bw + 14, it.bh + 26)) }; if (s.me.orders != null) block.add(Box(ordX - 2, ordY, ordW + 4, 98f))
                val side = min(bl - 8 - x0, x0 + uw - rx - 8); var z = Opt.pad; var ps = base(z, side); if (spots.isEmpty()) { var i = 0; while (i++ < 24 && ps.any { q -> block.any { it.cuts(q) } }) { z *= .96f; ps = base(z, side) } }; ps.forEach { btns.add(bind(Pads.fit(spot(it), block, area))) }
            }
        }
        if (play) { btns.add(Btn("hold", holdX, holdY, holdW, holdH) { slot(0) }); if (s.me.slotsOpen > 1) for (i in 1 until s.me.slotsOpen) btns.add(Btn("slot$i", slotX + (i - 1) * 50, slotY, 46f, 34f) { slot(i) }) }
    }
    private fun bind(b: Btn) = when (b.id) { "rot" -> Btn(b.id, b.x, b.y, b.w, b.h, null, true) { turn() }; "alt" -> Btn(b.id, b.x, b.y, b.w, b.h, null, true) { other() }; "ok" -> Btn(b.id, b.x, b.y, b.w, b.h, null, true) { sel?.let { put(it) } ?: a.sfx.play(Snd.Deny) }; else -> b }
    private fun skills(touch: Boolean, px: Float, py: Float) {
        for (i in 0 until 3) btns.add(if (skV) Btn("sk$i", skX, skY + i * 41, skW, 37f, SK[i]) else Btn("sk$i", skX + i * (skW + 8), skY, skW, 54f, SK[i])); if (touch) { btns.add(Btn("shake", px, py + 22, 48f, 32f, Act.Shake)); btns.add(Btn("split", px + 52, py + 22, 48f, 32f, Act.Split)) }
    }
    private fun tools(x: Float, y: Float, w: Float, down: Boolean) {
        val l = arrayListOf<Pair<String, () -> Unit>>("undo" to { undo() }, "re" to { new() }); if (puzzle != null) l.add("hint" to { hint = !hint }); if (cfg.mode == Mode.Practice) l.add("pal" to { palOpen = !palOpen }); val bw = if (down) w else (w - (l.size - 1) * 8) / l.size; l.forEachIndexed { i, (id, f) -> btns.add(Btn(id, if (down) x else x + i * (bw + 8), if (down) y + i * 46 else y, bw, 40f, null, false, f)) }
    }
    private fun slot(i: Int) { if (!live) return; run.stop(); var k = 0; while (s.me.sel != i && k++ < 3) s.tap(Act.Slot); s.tap(Act.Hold) }

    // ═══════════ 터치 ═══════════
    private class Ptr(val x0: Float, val y0: Float, val t0: Long) { var x = x0; var y = y0; var ax = x0; var ay = y0; var kind = 0; var moved = false; var soft = 0L; var spread = 0f; var was: Place? = null
        // 손을 떼기 직전 70 ms 의 빠르기 (단위/초)
        private val ts = LongArray(32); private val xs = FloatArray(32); private val ys = FloatArray(32); private var n = 0
        fun add(t: Long) { ts[n and 31] = t; xs[n and 31] = x; ys[n and 31] = y; n++ }
        fun speed(t: Long): Pair<Float, Float> { var i = n - 1; val lo = max(0, n - 32); while (i > lo && t - ts[i and 31] < 70) i--; val d = (t - ts[i and 31]).coerceAtLeast(8) / 1000f; return if (n == 0) 0f to 0f else (x - xs[i and 31]) / d to (y - ys[i and 31]) / d }
        init { add(t0) } }   // kind 0 몸짓 · 1 단추 · 2 문지르기 · 3 짚어 놓기 · 4 끝난 것 · 5 두 손가락 · 6 어시스트
    private val ptrs = LinkedHashMap<Int, Ptr>(); private val keys = PadKeys({ if (live) { if (it != Act.Hard || !guarded()) { if (it != Act.Left && it != Act.Right && it != Act.Soft) run.stop(); if (it == Act.Hard) hardAt = s.me.pieces; s.press(it) } } }, { s.release(it) }, { a.haptic.play(Hap.Tick) })
    // 저절로 굳은 바로 뒤의 '바로 내리기'는 앞 조각에 쓰려던 것일 때가 많아 잠깐 받지 않음
    private var hardAt = -1; private var bornAt = 0L; private var born = -1; private fun guarded() = Opt.guard && s.cfg.gravity != Gravity.None && android.os.SystemClock.uptimeMillis() - bornAt < 130 && hardAt != s.me.pieces - 1 && s.me.pieces > 0
    private fun hard() { if (guarded()) return; hardAt = s.me.pieces; s.tap(Act.Hard) }
    private fun watch() { if (s.me.pieces != born) { born = s.me.pieces; bornAt = android.os.SystemClock.uptimeMillis() } }
    private fun dropAll() { keys.clear(); for (p in ptrs.values) { if (p.soft > 0) s.release(Act.Soft); if (p.kind == 2) s.rub(2, 0) }; ptrs.clear() }
    override fun touch(e: MotionEvent): Boolean {
        edit?.let { return it.touch(e) }; if (intro) return false
        if (!(st == St.Run || st == St.Count) || solved || failed || endT > 0f || palOpen || menu || player != null) { if (ptrs.isNotEmpty()) dropAll(); if (player != null && e.actionMasked == MotionEvent.ACTION_DOWN) btns.firstOrNull { it.act == null && it.hit(e.x / g.s, e.y / g.s) }?.let { it.on(); return true }; return false }
        val i = e.actionIndex; val id = e.getPointerId(i)
        when (e.actionMasked) {
            MotionEvent.ACTION_DOWN, MotionEvent.ACTION_POINTER_DOWN -> { if (e.actionMasked == MotionEvent.ACTION_DOWN) dropAll(); down(id, e.getX(i) / g.s, e.getY(i) / g.s, e.eventTime) }
            MotionEvent.ACTION_MOVE -> for (k in 0 until e.pointerCount) { val pid = e.getPointerId(k); ptrs[pid]?.let { p -> for (q in 0 until e.historySize) { p.x = e.getHistoricalX(k, q) / g.s; p.y = e.getHistoricalY(k, q) / g.s; p.add(e.getHistoricalEventTime(q)) }; p.x = e.getX(k) / g.s; p.y = e.getY(k) / g.s; p.add(e.eventTime); if (p.kind == 1) keys.move(pid, p.x, p.y, btns) else move(p, e.eventTime) } }
            MotionEvent.ACTION_UP, MotionEvent.ACTION_POINTER_UP -> { keys.up(id); ptrs.remove(id)?.let { p -> p.x = e.getX(i) / g.s; p.y = e.getY(i) / g.s; up(p, e.eventTime) } }
            MotionEvent.ACTION_CANCEL -> dropAll()
        }
        return true
    }
    private fun down(id: Int, x: Float, y: Float, t: Long) {
        val p = Ptr(x, y, t); ptrs[id] = p; val b = btns.lastOrNull { it.hit(x, y) }
        if (b != null) { p.kind = 1; keys.down(id, b); if (b.act == null) b.on(); return }
        val o = ptrs.values.firstOrNull { it !== p && (it.kind == 0 || it.kind == 3 || it.kind == 6) }
        if (o != null) { if (o.kind == 3) { if (live) s.tap(Act.Cw); p.kind = 4; aim(o); return }; if (o.soft > 0) { s.release(Act.Soft); o.soft = 0 }; if (o.kind == 6) clearSel(); if (!o.moved || t - o.t0 < 350) { o.kind = 5; p.kind = 5; p.spread = hypot(x - o.x, y - o.y); o.spread = p.spread; o.moved = false } else p.kind = 4; return }
        if (ctl >= 2 && x > v.x - 24 && x < v.x + v.bw + 24 && y < v.y + 12 && y > v.y - v.bh - 30) {
            if (ctl == 2 && live) { p.kind = 3; if (!rubSpot(p)) aim(p) } else if (ctl == 3) { p.kind = 6; p.was = sel; if (live) point(p, false) }
        }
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
                if (ctl != 0) { if (hypot(p.x - p.x0, p.y - p.y0) > 12) p.moved = true; return }
                // 충분히 빠르게 튕기면 손을 뗄 때까지 기다리지 않음 (천천히 내리던 중이면 더 세게 튕겨야 함)
                val (fx, fy) = p.speed(now); val my = p.y - p.y0; val need = 1500 / Opt.flick * (if (p.soft > 0 && now - p.soft > 120) 1.5f else 1f); if (abs(fy) > need && abs(my) > 34 && abs(fy) > abs(fx) * 1.8f && abs(my) > abs(p.x - p.x0) * 1.3f) { if (p.soft > 0) { p.soft = 0; s.release(Act.Soft) }; if (fy > 0) hard() else s.tap(Act.Hold); p.kind = 4; return }
                val step = max(13f, v.cell) / Opt.sens; val dx = p.x - p.ax; val dy = p.y - p.ay; val first = max(SLOP, step * .5f)
                if (abs(dx) >= (if (p.moved) step else first) && abs(dx) > abs(p.y - p.y0) * (if (p.soft > 0) 0.9f else 0.6f)) { val n = if (p.moved) max(1, (abs(dx) / step).toInt()) else max(1, ((abs(dx) - max(0f, first - step)) / step).toInt()); repeat(n) { s.tap(if (dx > 0) Act.Right else Act.Left) }; p.ax = if (!p.moved || abs(dx) < step) p.x else p.ax + sign(dx) * n * step; p.moved = true; p.ay = p.y }
                else if (p.soft == 0L && dy > max(26f, v.cell * 1.4f)) { p.soft = now; p.moved = true; s.press(Act.Soft); p.ay = p.y } else if (p.soft > 0) { if (p.y > p.ay) p.ay = p.y else if (p.ay - p.y > 14) { p.soft = 0; s.release(Act.Soft); p.ay = p.y } } else if (abs(dy) > 14) p.moved = true
            }
            2 -> { val t = v.cellAt(p.x, p.y); var k = 0; while (t >= 0 && s.me.rubbing && k++ < 12) { val at = s.me.rubAt; if (at == t) break; val w = s.me.w; val ddx = t % w - at % w; val ddy = t / w - at / w; val a1 = if (abs(ddx) >= abs(ddy)) at + sign(ddx.toFloat()).toInt() else at + sign(ddy.toFloat()).toInt() * w; val a2 = if (abs(ddx) >= abs(ddy)) (if (ddy == 0) -1 else at + sign(ddy.toFloat()).toInt() * w) else (if (ddx == 0) -1 else at + sign(ddx.toFloat()).toInt()); if (!s.rub(1, a1) && (a2 < 0 || !s.rub(1, a2))) break } }
            3 -> { if (hypot(p.x - p.x0, p.y - p.y0) > 9) p.moved = true; aim(p) }
            5 -> { val q = ptrs.values.filter { it.kind == 5 }; if (q.size == 2) { val d = hypot(q[0].x - q[1].x, q[0].y - q[1].y); if (hypot(p.x - p.x0, p.y - p.y0) > 16) p.moved = true; if (d > p.spread * 1.35f && d - p.spread > 60) { q.forEach { it.kind = 4 }; s.tap(Act.Split) } } }
            6 -> { if (hypot(p.x - p.x0, p.y - p.y0) > 12) p.moved = true; if (p.moved) point(p, true) }
        }
    }
    private fun inBoard(p: Ptr) = p.y < v.y + 30 && p.y > v.y - v.bh - 60 && p.x > v.x - 40 && p.x < v.x + v.bw + 40
    private fun up(p: Ptr, t: Long) {
        when (p.kind) {
            1, 4 -> return; 2 -> { s.rub(2, 0); return }; 3 -> { if (live && p.y < v.y + 30 && p.x > v.x - 40 && p.x < v.x + v.bw + 40) hard(); return }
            5 -> { val o = ptrs.values.firstOrNull { it.kind == 5 }; if (o != null) { o.kind = 4; if (live && !p.moved && !o.moved && t - p.t0 < 350 && ctl != 3) s.tap(Act.Flip) }; return }
            6 -> { if (st != St.Run) return; if (!inBoard(p)) { clearSel(); return }; if (!live || s.me.phase != Phase.Play || !s.me.hasPiece || run.busy) { later = p; laterAt = t; return }; release(p); return }
        }
        if (p.soft > 0) s.release(Act.Soft); if (!live || ctl != 0) return; val (vx, vy) = p.speed(t); val dy = p.y - p.y0; val need = 700 / Opt.flick * (if (p.soft > 0 && t - p.soft > 120) 2f else 1f)
        if (vy > need && dy > 24 && vy > abs(vx) * 1.2f) hard() else if (vy < -need && dy < -24 && -vy > abs(vx) * 1.2f) s.tap(Act.Hold) else if (!p.moved && t - p.t0 < 420 && hypot(p.x - p.x0, dy) < 14) s.tap(if (p.x < g.w / 2) Act.Ccw else Act.Cw)
    }
    /** 쌓인 칸을 꾹 누르면 문지르기 */
    private fun gestures() {
        if (!live) return; for (p in ptrs.values) if ((p.kind == 0 || p.kind == 3 || p.kind == 6) && !p.moved && p.soft == 0L && android.os.SystemClock.uptimeMillis() - p.t0 > (if (p.kind == 6) 330 else 240) && hypot(p.x - p.x0, p.y - p.y0) < 12 && rubSpot(p)) { if (s.rub(0, v.cellAt(p.x, p.y))) { p.kind = 2; clearSel(); a.haptic.play(Hap.Heavy); a.sfx.play(Snd.Arm, 2) } else p.kind = 4 }
    }
    override fun shaken() { if (live && s.cfg.touch) s.tap(Act.Shake) }
    override fun flicked(dir: Int) { if (live && s.cfg.grain && s.me.charge[1] >= Spec.COST) { s.rub(3, if (dir < 0) 0 else 1); s.tap(Act.Water) } }

    // ═══════════ 터치 어시스트 ═══════════
    private val finder = Assist(); private lateinit var run: AssistRun; private var all: List<Place> = emptyList(); private var sug: List<Place> = emptyList(); private var alts: List<Place> = emptyList(); private var ai = 0; var sel: Place? = null; private set; private var want = -1; private var page = 0; private var aKey = 0; private var aPiece = -1; private var tapX = 0.0; private var tapY = 0.0; private var later: Ptr? = null; private var laterAt = 0L; private var intro = false
    private fun clearSel() { sel = null; alts = emptyList(); ai = 0 }
    /** 조각 · 판이 바뀔 때마다 놓을 수 있는 자리를 다시 찾음 */
    private fun seek() {
        val m = s.me; if (ctl != 3 || !live || m.phase != Phase.Play || !m.hasPiece || run.busy) { if (ctl != 3 || !m.hasPiece) { all = emptyList(); sug = emptyList() }; return }
        val piece = (m.pieces * 31 + m.cur.shape) * 31 + m.cur.grain + (if (m.holdUsed) 7919 else 0); if (piece != aPiece) { aPiece = piece; want = -1; page = 0; clearSel(); aKey = 0 }
        var k = piece * 31 + m.y; k = k * 31 + m.x; k = k * 31 + m.r; k = k * 31 + want; k = k * 31 + page * 8 + Opt.asCount; k = k * 31 + (if (m.riftOn) 1 else 0) + (if (m.instant) 2 else 0); for (c in m.g) k = k * 31 + c; if (k == aKey) return
        val same = aKey != 0 && sug.isNotEmpty(); aKey = k; val old = sug; val oldAll = all; all = finder.find(m); if (same && page == lastPage && want == lastWant) { val keep = old.mapNotNull { o -> all.firstOrNull { it.same(o) } }; if (keep.size == old.size) { sug = keep; relink(); return } }
        lastPage = page; lastWant = want; val n = Opt.asCount; val l = finder.suggest(m, all, n * (page + 1), want); sug = if (l.size > n * page) l.drop(n * page) else { page = 0; lastPage = 0; l.take(n) }; if (oldAll.isNotEmpty()) relink()
    }
    private var lastPage = 0; private var lastWant = -1
    private fun relink() { alts = alts.mapNotNull { o -> all.firstOrNull { it.same(o) } }; sel = sel?.let { o -> all.firstOrNull { it.same(o) } }; if (sel == null) clearSel() else ai = max(0, alts.indexOfFirst { it.same(sel) }) }
    /** 손가락이 가리키는 곳에 맞는 자리를 고름 */
    private fun point(p: Ptr, slide: Boolean) {
        seek(); if (all.isEmpty()) { clearSel(); return }; if (!inBoard(p)) { clearSel(); return }; val x = ((p.x - v.x) / v.cell).toDouble(); val y = ((v.y - p.y) / v.cell).toDouble(); val c = v.cellAt(p.x, p.y); val o = p.was
        if (!slide && o != null && Opt.asAsk) { if (o.has(c)) return; if (alts.size > 1 && abs(x - tapX) < 1.3 && abs(y - tapY) < 1.6) { next(); return } }
        tapX = x; tapY = y; val l = sug.filter { it.has(c) } + finder.pick(s.me, all, x, y, want); alts = l.distinctBy { it.cells.toList() }; ai = 0; val n = alts.firstOrNull(); if (n != null && !n.same(sel)) a.haptic.play(Hap.Tick); sel = n
    }
    private fun next() { if (alts.isEmpty()) return; ai = (ai + 1) % alts.size; sel = alts[ai]; a.sfx.play(Snd.Focus); a.haptic.play(Hap.Tick) }
    private fun release(p: Ptr) { val t = sel ?: return; if (!Opt.asAsk) { put(t); return }; val c = v.cellAt(p.x, p.y); if (!p.moved && p.was?.same(t) == true && t.has(c)) put(t) }
    private fun put(t: Place) { if (!live || run.busy) return; clearSel(); sug = emptyList(); hardAt = s.me.pieces; run.go(t) }
    /** 돌리기: 조각을 돌리고, 그 방향으로 놓는 자리만 보여 줌 */
    private fun turn() { if (!live || run.busy || !s.me.hasPiece) return; seek(); val r0 = s.me.r; s.tap(Act.Cw); if (s.me.r == r0) { a.sfx.play(Snd.Deny); return }; want = Assist.form(s.me.cur.shape, s.me.r); page = 0; val had = sel != null; seek(); if (had && all.isNotEmpty()) { alts = finder.pick(s.me, all, tapX, tapY, want); ai = 0; sel = alts.firstOrNull() } }
    /** 다른 자리: 고른 것이 있으면 그 근처의 다음 자리, 없으면 보여 주는 자리를 다음 묶음으로 */
    private fun other() { if (!live || run.busy) return; seek(); if (sel != null && alts.size > 1) next() else { page++; aKey = 0; sug = emptyList(); seek(); a.sfx.play(Snd.Focus) } }
    private fun assistTick() { val p = later ?: return; val t = android.os.SystemClock.uptimeMillis(); if (t - laterAt > 500) { later = null; return }; if (s.me.phase != Phase.Play || !s.me.hasPiece || run.busy) return; later = null; point(p, true); release(p) }

    override fun key(k: Int, down: Boolean): Boolean {
        if (k == KeyEvent.KEYCODE_ESCAPE || k == KeyEvent.KEYCODE_P || k == KeyEvent.KEYCODE_BUTTON_START) { if (down) back(); return true }
        if (canUndo && down && (k == KeyEvent.KEYCODE_DEL || k == KeyEvent.KEYCODE_BUTTON_SELECT)) { undo(); return true }
        val act = when (k) {
            KeyEvent.KEYCODE_DPAD_LEFT -> Act.Left; KeyEvent.KEYCODE_DPAD_RIGHT -> Act.Right; KeyEvent.KEYCODE_DPAD_DOWN -> Act.Soft; KeyEvent.KEYCODE_SPACE, KeyEvent.KEYCODE_BUTTON_X -> Act.Hard; KeyEvent.KEYCODE_DPAD_UP -> if (a.pad) Act.Hard else Act.Cw; KeyEvent.KEYCODE_X, KeyEvent.KEYCODE_BUTTON_B -> Act.Cw; KeyEvent.KEYCODE_Z, KeyEvent.KEYCODE_BUTTON_A -> Act.Ccw; KeyEvent.KEYCODE_A, KeyEvent.KEYCODE_BUTTON_R1 -> Act.Flip
            KeyEvent.KEYCODE_C, KeyEvent.KEYCODE_BUTTON_L1 -> Act.Hold; KeyEvent.KEYCODE_V, KeyEvent.KEYCODE_BUTTON_Y -> Act.Slot; KeyEvent.KEYCODE_Q, KeyEvent.KEYCODE_BUTTON_L2 -> Act.Water; KeyEvent.KEYCODE_W, KeyEvent.KEYCODE_BUTTON_R2 -> Act.Wood; KeyEvent.KEYCODE_E, KeyEvent.KEYCODE_BUTTON_THUMBR -> Act.Stone; KeyEvent.KEYCODE_S -> Act.Shake; KeyEvent.KEYCODE_D, KeyEvent.KEYCODE_BUTTON_THUMBL -> Act.Split; else -> return false
        }
        if (!live) return st == St.Count || st == St.Run && player == null; if (down && act != Act.Left && act != Act.Right && act != Act.Soft) run.stop(); if (down && act == Act.Hard) hardAt = s.me.pieces; if (down) s.press(act) else s.release(act); return true
    }

    // ═══════════ 그리기 ═══════════
    override fun draw(dt: Float) {
        update(dt); layout(); val m = review?.view ?: s.me; if (v.g !== m) v.set(m); val sizes = Opt.patterns; if (player != null && s !== player.s) { s = player.s; v = BoardView(s.me, a); v2 = s.foe?.let { BoardView(it, a, true, true) }; relayout(); layout() }
        a.tiles.prepare(g, k, v.cell, sizes); v.events(); v.marks = if (ctl == 3 && player == null && !run.busy && (live || edit != null)) Marks(sug, sel) else if (review?.view != null && !review.placed && m.phase == Phase.Play && review.now?.to != null) Marks(emptyList(), review.now!!.to) else null; v.draw(dt); v2?.let { a.tiles.prepare(g, k, it.cell, sizes); it.events(); it.draw(dt); val r = rival; if (r != null) { val (l, t) = lead(r); g.fit(T("내 최고"), it.x + it.bw / 2, it.y - it.bh - 26, 11f, 70f, k.sub, Al.C); g.fit(t, it.x + it.bw / 2, it.y - it.bh - 12, 12f, 72f, if (l > 0) k.good else if (l < 0) k.bad else k.sub, Al.C, 700) } else g.fit(if (net != null) net.link.peer + (if (net.pingMs >= 0) " ${net.pingMs}ms" else "") else T("봇") + " " + s.cfg.foe, it.x + it.bw / 2, it.y - it.bh - 12, 11f, 66f, k.sub, Al.C) }
        a.tiles.prepare(g, k, 16f, sizes); hud(m); val tr = m.topRow(); a.sfx.tension = (tr / 18f).coerceIn(0f, 1f)
        if (st == St.Count) { val n = ceil(count * 2).toInt(); g.text(if (n > 2) "3" else "$n", v.x + v.bw / 2, v.y - v.bh * .55f, 64f, alpha(k.text, .8f), Al.C, 800) }
        if (player != null) { replayBar(); reviewBar(); if (a.cur !== this) return }; if (lesson != null) lessonBox(); if (palOpen) palette()
        if (solved || failed) { if (endT <= .5f && endT + dt > .5f) a.ui.guard(.3f); endT += dt; if (endT > .5f) doneBox() } else if (s.ended && player == null && !canUndo) { endT += dt; if (!saved) { saved = true; if (auto == null) { val r = Store.finish(s, day, ticket == null); rank = r.first; file = r.second }; if (s.winner == 1 || m.phase == Phase.Done) a.sfx.play(Snd.Win); a.sfx.musicOn = false }; if (endT > .8f) { if (st != St.End) { st = St.End; a.ui.guard(.35f) }; resultBox() } } else if (cfg.mode == Mode.Practice && m.phase >= Phase.Over) { endT = 0f; g.text(T("막혔습니다"), v.x + v.bw / 2, v.y - v.bh / 2, 24f, k.bad, Al.C, 800) }
        if (st == St.Pause && edit == null) pauseBox(); if (menu && !s.ended) netMenu(); if (intro) introBox(); edit?.draw()
    }
    private fun netMenu() { shade(); val u = a.ui; val (x, y) = panel(218f); val w = min(330f, g.w - 32) - 40; g.fit(T("게임은 계속되고 있습니다"), g.w / 2, y + 30, 18f, w, k.text, Al.C, 800); if (u.button("nr", x + 20, y + 56, w, 46f, T("계속하기"), 1)) menu = false; if (u.button("ng", x + 20, y + 110, w, 42f, T("항복하기"))) { menu = false; s.giveUp() }; if (u.button("nq", x + 20, y + 160, w, 40f, T("나가기"))) a.go(from()) }
    private fun box(b: Btn, on: Boolean = false, col: Int = k.panel) { val p = keys.on(b); g.round(b.x, b.y, b.w, b.h, 12f, if (p) mix(col, k.text, .16f) else col); g.frame(b.x + .5f, b.y + .5f, b.w - 1, b.h - 1, 12f, if (on) k.accent else k.edge, if (on) 2f else 1f) }
    private fun hud(m: Game) {
        val gr = s.cfg.grain; val next = min(s.cfg.previews, m.queue.size)
        // 홀드 · 다음
        g.round(holdX, holdY, holdW, holdH, 12f, alpha(k.panel, .95f)); g.frame(holdX + .5f, holdY + .5f, holdW - 1, holdH - 1, 12f, if (m.slotsOpen > 1 && m.sel == 0) k.accent else k.edge); if (!s.cfg.noHold) slotDraw(m, 0, holdX, holdY, holdW, holdH, 11f) else g.fit(T("홀드 없음"), holdX + holdW / 2, holdY + holdH / 2, 11f, holdW - 8, k.sub, Al.C); if (m.slots[0].p == null && !s.cfg.noHold) g.text(T("홀드"), holdX + holdW / 2, holdY + holdH / 2, 12f, k.sub, Al.C)
        g.round(nextX, nextY, nextW, nextH, 12f, alpha(k.panel, .95f)); g.frame(nextX + .5f, nextY + .5f, nextW - 1, nextH - 1, 12f, k.edge)
        if (next == 0) g.text(if (s.cfg.previews == 0) "?" else "–", nextX + nextW / 2, nextY + nextH / 2, 16f, k.sub, Al.C) else for (i in 0 until next) { val p = m.queue[i]; val al = if (i == 0) 1f else max(.45f, .92f - i * .1f); if (!g.wideScreen) { val sw = (nextW - 8) / max(4, next); a.tiles.piece(g, p, nextX + 4 + (i + .5f) * sw, nextY + nextH / 2, min(if (i == 0) 12.5f else 10.5f, (sw - 4) / Spec.wide[p.shape]), al) } else if (i < 5) a.tiles.piece(g, p, nextX + nextW / 2, nextY + 24 + i * 40, min(11f, 54f / Spec.wide[p.shape]), al) }
        if (gr && !s.cfg.noHold) for (i in 1..2) { val x = slotX + (i - 1) * 50; val open = i < m.slotsOpen; g.round(x, slotY, 46f, 34f, 9f, alpha(k.panel, if (open) .95f else .4f)); g.frame(x + .5f, slotY + .5f, 45f, 33f, 9f, if (open && m.sel == i) k.accent else alpha(k.edge, if (open) 1f else .5f)); if (open) slotDraw(m, i, x, slotY, 46f, 34f, 8f) else g.text("+", x + 23, slotY + 17, 15f, alpha(k.sub, .5f), Al.C) }
        stats(m); m.orders?.let { orders(it, ordX, ordY, ordW, g.wideScreen) }
        // 기운 · 손끝
        for (b in btns) when {
            b.id.startsWith("sk") -> { val i = b.id[2] - '0'; val c = m.charge[i + 1]; val col = k.grain[i + 1]; val armed = (i == 1 && m.rootArmed) || (i == 2 && m.crushArmed); val rdy = c >= Spec.COST || armed; box(b, armed, mix(k.panel, col, if (rdy) .28f else .06f)); val thin = b.w < 98; val q = if (thin) 14f else min(18f, b.h / 2 - 6); val cx = if (thin) b.x + b.w / 2 else b.x + q + 7; val cy = if (thin) b.y + 20 else b.y + b.h / 2; g.ring(cx, cy, q, alpha(col, .25f), 4f); if (armed) g.arc(cx, cy, q, -90f, 359.9f, k.accent, 4f) else { g.arc(cx, cy, q, -90f, min(1f, c / 18f) * 359.9f, col, 4f); if (c > 18) g.arc(cx, cy, q - 5, -90f, (c - 18) / 18f * 359.9f, col, 2.5f) }; g.text(if (armed) "✓" else "$c", cx, cy, 13f, if (rdy) k.text else k.sub, Al.C, 700); if (thin) { g.fit(T(SKN[i]) + (if (i == 0 && rdy) (if (m.facing < 0) " ←" else " →") else ""), b.x + b.w / 2, b.y + 45, 12f, b.w - 8, if (rdy) k.text else k.sub, Al.C, 700); continue }; val tx = cx + q + 6; val tw = b.x + b.w - tx - 5; g.fit(T(SKN[i]), tx, cy - (if (rdy) 7 else 0), 13f, tw, if (rdy) k.text else k.sub, Al.L, 700); if (rdy) g.fit(if (armed) T("취소") else if (i == 0) (if (m.facing < 0) "←" else "→") else T("준비됨"), tx, cy + 9, 11f, tw, k.sub) }
            b.id == "shake" -> { val y = b.y - 13; g.text(T("손끝"), b.x, y, 11.5f, k.sub, Al.L, 600); for (i in 0 until Spec.PIP_MAX) { val px = b.x + 62 + i * 15; g.dot(px, y, 5f, if (i < m.pips) k.accent else k.edge); if (i == m.pips) g.arc(px, y, 5f, -90f, m.pipGain / 60f * 359f, k.accent, 2f) }; box(b); g.fit(T("털기"), b.x + 24, b.y + 16, 13f, 42f, if (m.pips > 0) k.text else k.sub, Al.C, 700) }
            b.id == "split" -> { box(b); g.fit(T("가르기"), b.x + 24, b.y + 16, 13f, 42f, if (m.pips > 0 && !m.riftOn) k.text else k.sub, Al.C, 700) }
            b.id == "pause" -> { box(b); if (player != null) g.text("‹", b.x + 21, b.y + 19, 26f, k.text, Al.C) else { g.round(b.x + 15, b.y + 13, 4f, 16f, 1.5f, k.text); g.round(b.x + 23, b.y + 13, 4f, 16f, 1.5f, k.text) } }
            b.id == "undo" || b.id == "re" || b.id == "hint" || b.id == "pal" -> { box(b, b.id == "hint" && hint); g.fit(T(when (b.id) { "undo" -> "되돌리기"; "re" -> "처음부터"; "hint" -> if (hint) "답 숨기기" else "답 한 수 보기"; else -> "조각 고르기" }), b.x + b.w / 2, b.y + 20, 14f, b.w - 10, k.text, Al.C, 600) }
            b.pad -> { PadSkin.draw(g, k, b, keys.on(b), if (b.id == "ok") sel != null else b.id == "rot" && want >= 0, Opt.padAlpha); icon(b, alpha(PadSkin.ink(k, b, keys.on(b), b.id == "ok" && sel != null), if (b.id == "hold2" && m.holdUsed && !m.freeHold || b.id == "ok" && sel == null) .45f else 1f)) }
        }
        if (hint && puzzle != null) hintMove(m)
    }
    private fun icon(b: Btn, c: Int) {
        val x = b.x + b.w / 2; val y = b.y + b.h / 2; val q = min(20f, min(b.w, b.h) * .23f); NAMES[b.id]?.let { g.fit(T(it), x, y, min(17f, b.h * .27f), b.w - 10, c, Al.C, 700); return }; val p = android.graphics.Path(); fun ln(vararg f: Float) { p.moveTo(x + f[0] * q, y + f[1] * q); for (i in 2 until f.size step 2) p.lineTo(x + f[i] * q, y + f[i + 1] * q) }
        when (b.act) { Act.Left -> ln(.5f, -1f, -.6f, 0f, .5f, 1f); Act.Right -> ln(-.5f, -1f, .6f, 0f, -.5f, 1f); Act.Soft -> ln(-1f, -.5f, 0f, .6f, 1f, -.5f); Act.Hard -> { ln(0f, -1.1f, 0f, .5f); ln(-.7f, -.2f, 0f, .6f, .7f, -.2f); ln(-.9f, 1.1f, .9f, 1.1f) }; Act.Flip -> { g.fit("180°", x, y, min(19f, b.h * .28f), b.w - 10, c, Al.C, 700); return }
            Act.Cw -> { p.addArc(x - q, y - q, x + q, y + q, -200f, 250f); ln(1.25f, .1f, .72f, .72f, .1f, .25f) }; Act.Ccw -> { p.addArc(x - q, y - q, x + q, y + q, 130f, 250f); ln(-1.25f, .1f, -.72f, .72f, -.1f, .25f) }; else -> return }
        g.strokePath(p, c, max(2.6f, q * .21f))
    }
    private fun slotDraw(m: Game, i: Int, x: Float, y: Float, w: Float, h: Float, c: Float) { val q = m.slots[i]; val p = q.p ?: return; a.tiles.piece(g, p, x + w / 2, y + h / 2 - (if (s.cfg.grain) 3 else 0), min(c, (w - 8) / Spec.wide[p.shape]), if (m.holdUsed && !m.freeHold) .45f else 1f); if (s.cfg.grain && p.grain != Grain.WILD) { val u = (w - 12) / 8; for (z in 0 until 8) g.round(x + 6 + z * u, y + h - 6, u - 1.5f, 2.5f, 1f, if (z < q.age) k.text else k.edge) } }
    private fun stats(m: Game) {
        val c = s.cfg; val big: String; val name: String; val t = Store.time(m.tick)
        when (c.mode) {
            Mode.Sprint -> { name = I18n.f("{0}줄 남음", half(max(0, c.goal * 2 - m.halfLines))); big = t }; Mode.Timed -> { name = Store.time(max(0, c.seconds * 240 - m.tick)); big = Store.num(m.score) }; Mode.Four -> { name = T("이어 지우기") + if (c.challenge) "  " + "●".repeat(m.rests) + "○".repeat(3 - m.rests) else "  ${T("최고")} ${m.bestStreak}"; big = "${m.streak}" }
            Mode.Survive -> { name = T("버틴 시간"); big = t }; Mode.Versus -> { name = I18n.f("보냄 {0} · 받을 줄 {1}", m.sentTotal, m.incoming.sum()); big = t }; Mode.Puzzle -> { name = I18n.f("{0}조각", m.queue.size + (if (m.hasPiece) 1 else 0) + m.slots.count { it.full }); big = "${T("퍼즐")} ${Data.puzzles.indices.count { it <= c.index && Data.puzzles[it].set == c.set }}" }; Mode.Orders -> { name = ticket?.let { I18n.f("도전장 목표 {0}", Store.show(c.mode, it.value.toDouble())) } ?: "${I18n.f("{0}개 마침", m.orders?.done ?: 0)} · ${I18n.f("{0}단계", m.level)}"; big = Store.num(m.score) }; Mode.Lesson -> { name = T(lesson!!.goalText); big = T(lesson!!.title) }; Mode.Practice -> { name = "${T("줄")} ${half(m.halfLines)} · ${T("녹인 칸")} ${m.dissolved}"; big = T("연습장") }
            else -> { name = "${I18n.f("{0}단계", m.level)} · ${I18n.f("{0}줄", half(m.halfLines))} · ${t.substringBefore('.')}"; big = Store.num(m.score) }
        }
        val top = if (ticket != null) I18n.f("도전장 목표 {0}", Store.show(c.mode, ticket.value.toDouble())) else if (day > 0) I18n.f("{0} 오늘의 판", DailyScreen.nice(Daily.date(day), false)) else Menu.title(c)
        if (g.wideScreen) { g.fit(top, statX, statY + 10, 13f, statW, k.sub, Al.L, 600); Deco.num(g, k, big, statX, statY + 34, 26f, statW, k.text, Al.L); g.fit(name, statX, statY + 58, 12.5f, statW, k.sub, Al.L, 600); rift(m, statX, statY + 78, statW) }
        else { Deco.num(g, k, big, statX + statW, statY + 9, 22f, statW * .52f, k.text, Al.R); g.fit(name, statX, statY + 9, 12.5f, statW * .46f, k.sub, Al.L, 600); rift(m, statX, statY + 26, statW) }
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
        val give = s.cfg.endless || cfg.mode == Mode.Survive || cfg.mode == Mode.Four; val n = if (give) 5 else 4; val bh = if (g.wideScreen) 40f else 46f; val (x, y) = panel(78 + n * (bh + 8) + 8); val w = min(330f, g.w - 32) - 40; g.text(T("일시정지"), g.w / 2, y + 28, 21f, k.text, Al.C, 800); g.fit(if (day > 0) T("오늘의 판") + " · " + Menu.title(cfg) else if (ticket != null) T("도전장") + " · " + Menu.title(cfg) else Menu.title(cfg), g.w / 2, y + 52, 13f, w, k.sub, Al.C); var by = y + 70
        if (u.button("resume", x + 20, by, w, bh, T("계속하기"), 1)) resume(); by += bh + 8; if (u.button("again", x + 20, by, w, bh, T("다시 시작"))) new(); by += bh + 8; if (u.button("set", x + 20, by, w, bh, T("설정"))) settings = true; by += bh + 8
        if (give) { if (u.button("give", x + 20, by, w, bh, T("여기서 끝내고 기록하기"))) { s.giveUp(); st = St.Run }; by += bh + 8 }; if (u.button("quit", x + 20, by, w, bh, T("그만두기"))) a.go(from())
    }
    private fun doneBox() {
        shade(); val u = a.ui; val (x, y) = panel(if (solved) 184f else 184f); val w = min(330f, g.w - 32) - 40; val nx = if (lesson != null) (if (cfg.index + 1 < Lessons.all.size) cfg.index + 1 else -1) else (cfg.index + 1 until Data.puzzles.size).firstOrNull { Data.puzzles[it].set == cfg.set } ?: -1; val last = nx < 0; g.text(T(if (!solved) "조각이 떨어졌습니다" else if (lesson != null) "잘했어요!" else "모두 비웠습니다!"), g.w / 2, y + 38, 22f, if (solved) k.accent else k.text, Al.C, 800)
        if (solved) { if (u.button("next", x + 20, y + 72, w, 48f, T(if (last) "끝! 돌아가기" else "다음"), 1)) { if (last) a.go(from()) else a.go(PlayScreen(a, if (lesson != null) Lessons.all[nx].phoneConfig(nx) else Data.puzzles[nx].config(nx), from)) } } else if (u.button("undo2", x + 20, y + 72, w, 48f, T("되돌리기"), 1)) undo()
        if (u.button("re2", x + 20, y + 128, w / 2 - 4, 42f, T(if (solved) "다시 하기" else "처음부터"))) new(); if (u.button("list", x + 24 + w / 2, y + 128, w / 2 - 4, 42f, T("목록"))) a.go(from())
    }
    private fun resultBox() {
        shade(); val u = a.ui; val m = s.me; val c = s.cfg; val pw = min(if (g.wideScreen) 460f else 330f, g.w - 32); val (x, y) = panel(if (g.wideScreen) 348f else if (net != null) 372f else 422f, pw); val w = pw; val d = if (g.wideScreen) 8f else 0f; val cx = g.w / 2
        g.text(T(when { c.mode == Mode.Versus -> if (s.winner == 1) "이겼습니다!" else if (s.winner == 3) "비겼습니다" else "졌습니다"; c.mode == Mode.Sprint && m.phase == Phase.Done -> "다 지웠습니다!"; c.mode == Mode.Timed && m.phase == Phase.Done -> "시간 끝!"; c.mode == Mode.Four -> "이어 지우기 끝"; else -> "막혔습니다" }), cx, y + 34 - d, 20f, k.text, Al.C, 800)
        val cnt = Store.counts(s); Deco.num(g, k, if (cnt || c.mode == Mode.Four) Store.show(c.mode, Store.value(s)) else if (c.mode == Mode.Sprint) I18n.f("{0}줄 남음", max(0, c.goal - m.lines)) else Store.time(m.tick), cx, y + 76 - d * 2, 38f, w - 40, if (rank == 1) k.accent else k.text, Al.C); if (ticket != null) { val q = dareResult(ticket); g.fit(I18n.f(if (q > 0) "도전장을 이겼습니다! (목표 {0})" else if (q == 0) "도전장과 똑같습니다! (목표 {0})" else "도전장 목표 {0} 에는 못 미쳤습니다", Store.show(c.mode, ticket.value.toDouble())) + tag(), cx, y + 108 - d * 2, 14f, w - 30, if (q >= 0) k.good else k.sub, Al.C, 700) } else if (rank == 1) g.text(T(if (day > 0) "이 날의 새 기록!" else "새 기록!") + tag(), cx, y + 108 - d * 2, 14f, k.accent, Al.C, 700) else if (rank > 0) g.text(I18n.f("내 기록 {0}위", rank) + tag(), cx, y + 108 - d * 2, 13f, k.sub, Al.C, 600) else if (c.assist) g.text(T("어시스트로 둔 판"), cx, y + 108 - d * 2, 13f, k.sub, Al.C, 600)
        val rows = listOf("점수" to Store.num(m.score), "줄" to half(m.halfLines), "조각" to "${m.pieces}", "1초에 놓은 조각" to String.format(java.util.Locale.US, "%.2f", m.pieces * 240.0 / max(1, m.tick)), "가장 길게 이어 지우기" to "${m.bestStreak}", "녹인 칸" to "${m.dissolved}", "울림 · 최고" to "${m.echoes} · ${m.bestEcho}", "능력 · 끼움" to "${m.skills} · ${m.tucks}"); val cw = (w - 52) / 2; val r0 = y + 136 - d * 3
        rows.forEachIndexed { i, r -> val rx = x + 18 + (i / 4) * (cw + 16); val ry = r0 + i % 4 * 25; g.fit(T(r.first), rx, ry, 12f, cw - g.measure(r.second, 13.5f, 700) - 6, k.sub); g.text(r.second, rx + cw, ry, 13.5f, k.text, Al.R, 700) }
        if (saved && auto == null) g.fit(I18n.f("+{0} 코인 · 모두 {1}", Store.lastCoins, Store.num(Store.coins.toLong())), cx, r0 + 98 + (if (g.wideScreen || net != null) 116 else 166), 13f, w - 40, k.accent, Al.C, 700)
        val by = r0 + 98; if (net != null) { if (net.lost) g.fit(T(net.why), cx, by + 24, 15f, w - 40, k.sub, Al.C, 600) else if (u.button("again", x + 18, by, w - 36, 48f, T(if (again) "상대를 기다리는 중…" else if (net.foeReady) "상대가 다시 하자고 합니다 — 받기" else "다시 하기"), if (again) 2 else 1, 16f)) { again = true; net.ready() } } else if (u.button("again", x + 18, by, w - 36, 48f, T("다시 하기"), 1, 16f)) { new(); return }; val cols = if (g.wideScreen && net == null) 4 else 2; val bw = (w - 36 - 8 * (cols - 1)) / cols
        fun bx(i: Int) = x + 18 + i % cols * (bw + 8)
        fun yy(i: Int) = by + 56 + i / cols * 50
        if (copied > 0) { copied -= u.dt; a.redraw() }; if (u.button("watch", bx(0), yy(0), bw, 42f, T("다시 보기"), if (file == null) 2 else 0, 14f)) file?.let { a.watch(it, false, from); return }; if (net == null) { if (u.button("review", bx(1), yy(1), bw, 42f, T("복기"), if (file == null) 2 else 0, 14f)) file?.let { a.watch(it, true, from); return }; if (u.button("dare", bx(2), yy(2), bw, 42f, T(if (copied > 0) "복사함 ✓" else "도전장"), if (canDare) 0 else 2, 14f)) copyDare() }; if (u.button("quit", bx(if (net == null) 3 else 1), yy(if (net == null) 3 else 1), bw, 42f, T("나가기"), 0, 14f)) a.go(from())
    }
    private fun tag() = if (s.cfg.assist) " · " + T("어시스트") else ""
    private fun replayBar() {
        val u = a.ui; val p = player!!; val w = min(380f, g.w - 24); val x = (g.w - w) / 2; val y = g.h - g.bottom - 58; g.round(x, y, w, 50f, 14f, alpha(k.panel, .96f)); g.frame(x, y, w, 50f, 14f, k.edge)
        if (u.button("rp", x + 6, y + 6, 64f, 38f, T(if (review?.view != null) "계속" else if (p.ended) "처음부터" else if (rpPause) "계속" else "멈춤"), 1, 13f)) { if (review?.view != null) { reviewOff(); rpPause = false } else if (p.ended) { p.seek(0); s = p.s; v.set(s.me); relayout(); acc = 0.0 } else rpPause = !rpPause }
        val n = u.slider("seek", x + 86, y - 13, w - 176, "", "", s.me.tick.toFloat(), 0f, max(1f, p.r.ticks.toFloat()), 1f).toInt(); if (abs(n - s.me.tick) > 60 && u.down) { reviewOff(); p.seek(n); if (p.s !== s) { s = p.s; v2 = s.foe?.let { BoardView(it, a, true, true) } }; v.set(s.me); acc = 0.0 }
        if (u.button("sp", x + w - 74, y + 6, 68f, 38f, "×" + listOf("½", "1", "2", "4", "8")[speed], 0, 14f)) speed = (speed + 1) % 5
    }
    private fun reviewBar() {
        val r = review ?: return; val was = r.open; val go: (Int) -> Unit = { reviewAt(it) }; val play = { reviewOff(); rpPause = false }; val on = { playOn() }
        if (g.wideScreen) { val x = g.left + 8; r.draw(x, g.top + 104, max(150f, min(280f, slotX - x - 12)), true, go, play, on) } else { val w = min(380f, g.w - 24); r.draw((g.w - w) / 2, g.h - g.bottom - 64 - r.height(false), w, false, go, play, on) }
        val ms = r.moments; if (ms != null && r.open) { val w = min(380f, g.w - 24); val x = (g.w - w) / 2 + 86; val y = g.h - g.bottom - 58 + 8; for (m in ms) g.dot(x + (w - 176) * m.tick / max(1, player!!.r.ticks), y, 2.6f, if (m.good) k.good else k.accent) }; if (was != r.open) relayout()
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
    // ═══════════ 어시스트 설명 (처음 한 번) ═══════════
    private var introT = 0f
    private fun introBox() {
        shade(); val u = a.ui; val w = min(360f, g.w - g.left - g.right - 24); val rows = listOf("판의 아무 곳이나 톡 치면, 지금 조각이 그곳에 가장 잘 맞는 모양으로 들어갑니다." to 0, "옅게 보이는 자리는 추천입니다. 그대로 짚어도 되고 다른 곳을 짚어도 됩니다." to 1, (if (Opt.asAsk) "한 번 짚으면 미리 보이고, 그 자리를 다시 짚으면 놓습니다. 옆을 또 짚으면 다른 자리로 바뀝니다." else "누르고 있는 동안 놓일 자리가 보이고, 손을 떼면 놓습니다. 판 밖에서 떼면 취소입니다.") to 2, "실제로 움직여 갈 수 있는 자리만 나옵니다. 기록은 손으로 둔 판과 따로 남습니다." to 3)
        val wide = g.wideScreen; val hs = rows.map { max(34f, g.paraH(T(it.first), w - 74, 13.5f)) + 10 }; val pic = if (wide) 0f else 104f; val h = 62 + pic + hs.sum() + 62; val x = (g.w - w) / 2; val y = max(g.top + 4, (g.h - h) / 2); g.round(x, y, w, h, 20f, k.panel); g.frame(x, y, w, h, 20f, k.accent, 1.5f); g.text(T("터치 어시스트"), g.w / 2, y + 32, 20f, k.text, Al.C, 800); introT += a.ui.dt
        if (pic > 0) introArt(x + 20, y + 54, w - 40, pic - 10); var q = y + 58 + pic; rows.forEachIndexed { i, r -> g.dot(x + 32, q + 13, 11f, k.accent); g.text("${i + 1}", x + 32, q + 13, 12f, k.onAccent, Al.C, 800); g.para(T(r.first), x + 54, q + 2, w - 74, 13.5f, k.text); q += hs[i] }
        if (u.button("asok", x + 18, y + h - 58, w - 36, 46f, T("시작하기"), 1, 16f)) { Opt.asSeen = true; Opt.save(); intro = false; count = 1f }
    }
    private fun introArt(x: Float, y: Float, w: Float, h: Float) {
        val c = 13f; val n = floor(w / c).toInt().coerceAtMost(20); val bx = x + (w - n * c) / 2; val by = y + h; a.tiles.prepare(g, k, c, false); g.round(bx - 3, y, n * c + 6, h + 3, 6f, k.tray); val hole = n / 2; val t = introT % 2.6f; for (i in 0 until n) for (r in 0 until 2) if (i !in hole..hole + 1) a.tiles.draw(g, bx + i * c, by - (r + 1) * c, c, 1 + i / 4 % 3, (if (i % 4 > 0 && i - 1 !in hole..hole + 1) 1 else 0) or (if (i % 4 < 3 && i < n - 1 && i + 1 !in hole..hole + 1) 2 else 0) or (if (r == 0) 4 else 8), false)
        val on = t > 1.3f; for (i in 0..1) for (r in 0..1) { val m = (if (i > 0) 1 else 2) or (if (r == 0) 4 else 8); if (on) a.tiles.draw(g, bx + (hole + i) * c, by - (r + 1) * c, c, 2, m, false) else a.tiles.ghost(g, k, bx + (hole + i) * c, by - (r + 1) * c, c, 2, m, if (t > .8f) .4f else .16f) }; if (!on) a.tiles.piece(g, Piece(4, 2), bx + 4 * c, y + 16, c); if (t in .7f..1.35f) { val z = 1 - abs(t - 1f) / .35f; g.dot(bx + (hole + 1) * c, by - c, 15f, alpha(k.accent, .35f * z)); g.dot(bx + (hole + 1) * c, by - c, 7f, alpha(k.accent, z)) }
    }

    // ═══════════ 단추 배치 바꾸기 ═══════════
    var edit: Edit? = null
    /** 끌어 옮기기 · 두 손가락이나 막대로 크기 바꾸기. 세로 · 가로 · 태블릿마다 따로 저장 */
    inner class Edit(private val leave: () -> Unit) {
        var spots = HashMap(Opt.spots(Pads.key(ctl, g))); var drag: String? = null; private var pick: String? = null; var n = 0; private var dx = 0f; private var dy = 0f; private var pinch = 0f; private var k0 = 1f; private var shape = Pads.shape(g); private var px = -1f; private var py = -1f; private var pw = 0f; private var ph = 0f; private var hold = false; private var mine = false; private var key = Pads.key(ctl, g)
        private fun now(id: String) = btns.firstOrNull { it.id == id }
        private fun set(id: String, cx: Float, cy: Float, k: Float) { spots[id] = Pads.Spot(((cx - area.x) / area.w).coerceIn(0f, 1f), ((area.y + area.h - cy) / min(g.w, g.h) / zoom).coerceIn(0f, 2f), k.coerceIn(Pads.MIN, Pads.MAX)); n++ }
        /** 하나를 옮기면 나머지도 지금 자리에 못 박음 (밀려나지 않게) */
        private fun pin() { for (b in btns) if (b.pad && b.id !in spots) spots[b.id] = Pads.Spot((b.cx - area.x) / area.w, (area.y + area.h - b.cy) / min(g.w, g.h) / zoom, (b.w / (raw[b.id]?.w ?: b.w)).coerceIn(Pads.MIN, Pads.MAX)) }
        fun touch(e: MotionEvent): Boolean {
            val x = e.x / g.s; val y = e.y / g.s
            when (e.actionMasked) {
                MotionEvent.ACTION_DOWN -> { mine = false; hold = false; drag = null; if (x >= px && x < px + pw && y >= py && y < py + ph) { if (y < py + 44) { hold = true; dx = x - px; dy = y - py; mine = true; return true }; return false }; mine = true; val b = btns.lastOrNull { it.pad && it.hit(x, y, 6f) }; if (b == null) { pick = null; return true }; pin(); pick = b.id; drag = b.id; dx = x - b.cx; dy = y - b.cy; a.haptic.play(Hap.Tick) }
                MotionEvent.ACTION_POINTER_DOWN -> if (mine && pick != null && e.pointerCount == 2) { pinch = hypot(e.getX(0) - e.getX(1), e.getY(0) - e.getY(1)); k0 = spots[pick!!]?.k ?: 1f; drag = null }
                MotionEvent.ACTION_MOVE -> { if (!mine) return false; if (hold) { px = (x - dx).coerceIn(4f, max(4f, g.w - pw - 4)); py = (y - dy).coerceIn(g.top, max(g.top, g.h - ph - 4)) } else if (pinch > 0 && e.pointerCount >= 2) { val b = now(pick!!) ?: return true; set(pick!!, b.cx, b.cy, k0 * hypot(e.getX(0) - e.getX(1), e.getY(0) - e.getY(1)) / pinch) } else drag?.let { id -> set(id, round((x - dx) / 4) * 4, round((y - dy) / 4) * 4, spots[id]?.k ?: 1f) } }
                MotionEvent.ACTION_POINTER_UP -> { pinch = 0f; settle() }
                MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL -> { val m = mine; if (m) settle(); drag = null; hold = false; pinch = 0f; mine = false; return m }
            }
            return mine
        }
        /** 손을 떼면: 다른 단추 · 판과 겹치지 않는 가장 가까운 자리로 */
        private fun settle() { val id = pick ?: return; layout(); val b = now(id) ?: return; val o = btns.filter { it.pad && it.id != id }.map { Box(it.x - 2, it.y - 2, it.w + 4, it.h + 4) }; val lim = if (g.wideScreen) area else Box(area.x, v.y + 12 + (if (s.cfg.grain) 66 else 0), area.w, area.y + area.h - v.y - 12 - (if (s.cfg.grain) 66 else 0)); val q = Pads.fit(b, o + block, lim); val r = raw[id]; if (r != null) set(id, q.cx, q.cy, q.w / r.w); save() }
        private fun save() = Opt.saveSpots(key, spots)
        fun done() { save(); leave() }
        fun draw() {
            val c = shape + Opt.control; if (Pads.shape(g) + Opt.control != c || Pads.key(ctl, g) != key) { shape = Pads.shape(g); key = Pads.key(ctl, g); spots = HashMap(Opt.spots(key)); pick = null; px = -1f; n++ }
            val u = a.ui; now(pick ?: "")?.let { g.frame(it.x - 4, it.y - 4, it.w + 8, it.h + 8, 15f, k.accent, 2.5f) }; val one = ctl == 1; pw = min(326f, g.w - 16); ph = 44f + 60 + (if (pick != null) 60 else 34) + (if (one) 48 else 0) + 100; if (px < 0) { px = (g.w - pw) / 2; py = max(g.top + 4, if (g.wideScreen) (g.h - ph) / 2 else g.top + 70) }; py = min(py, max(g.top, g.h - ph - 4)); val x = px + 14; val w = pw - 28; var y = py
            g.round(px, py, pw, ph, 18f, alpha(k.panel, .97f)); g.frame(px, py, pw, ph, 18f, k.edge); g.round(g.w * 0 + px + pw / 2 - 16, py + 7, 32f, 4f, 2f, k.edge); g.fit(T("단추 배치"), px + pw / 2, py + 27, 17f, w, k.text, Al.C, 800); y += 46
            val z = u.slider("pall", x + 4, y, w - 8, T("모든 단추 크기"), "${(Opt.pad * 100).roundToInt()}%", Opt.pad, .8f, 1.6f, .05f); if (z != Opt.pad) { Opt.pad = z; Opt.save(); n++ }; y += 60
            val id = pick; if (id != null && now(id) != null) { val k1 = spots[id]?.k ?: 1f; val v1 = u.slider("pone", x + 4, y, w - 8, T("고른 단추 크기"), "${(k1 * 100).roundToInt()}%", k1, Pads.MIN, Pads.MAX, .05f); if (abs(v1 - k1) > .02f) { pin(); val b = now(id)!!; set(id, b.cx, b.cy, v1) } else if (!u.down && u.changed) settle(); y += 60 } else { g.fit(T("단추를 끌어 옮기고, 톡 쳐서 크기를 바꾸세요"), px + pw / 2, y + 12, 12.5f, w, k.sub, Al.C); y += 34 }
            if (one) { val o = u.choice("pold", x, y, w, null, listOf(T("새 배치"), T("1.3 배치")), if (Opt.padOld) 1 else 0) == 1; if (o != Opt.padOld) { Opt.padOld = o; Opt.save(); spots.clear(); pick = null; save(); n++ }; y += 48 }
            val h2 = (w - 8) / 2; if (u.button("pflip", x, y, h2, 42f, T("좌우 바꾸기"), 0, 13.5f)) { Opt.lefty = !Opt.lefty; Opt.save(); for ((q, p) in spots.entries.toList()) spots[q] = Pads.Spot(1 - p.x, p.y, p.k); save(); n++ }; if (u.button("preset", x + h2 + 8, y, h2, 42f, T("처음 배치로"), 0, 13.5f)) { spots.clear(); Opt.pad = 1f; Opt.save(); pick = null; save(); n++ }; y += 50; if (u.button("pdone", x, y, w, 42f, T("다 됐어요"), 1, 15f)) done()
        }
    }
    init { new() }
    companion object {
        /** 톡 치기와 밀기를 가르는 거리: 감도를 높여도 톡 친 것이 옆으로 움직이지 않게 */
        private const val SLOP = 9f
        private val NAMES = mapOf("hold2" to "홀드", "rot" to "돌리기", "alt" to "다른 자리", "ok" to "놓기")
        /** 단추 배치 바꾸기 화면: 멈춰 있는 판 위에서 */
        fun editor(a: App, from: () -> Screen) = PlayScreen(a, Config(mode = Mode.Endless, touch = true), from).apply { intro = false; st = St.Pause; s.me.load("ww........ss/wwtt.....sss/wttts.wwttss/wwtsssswwtts"); s.me.pips = 2; s.me.charge[1] = 18; s.me.charge[2] = 9; edit = Edit { a.go(from()) }; relayout() }
        private val SPEEDS = doubleArrayOf(.5, 1.0, 2.0, 4.0, 8.0); private val SK = arrayOf(Act.Water, Act.Wood, Act.Stone); private val SKN = arrayOf("기울이기", "뿌리내리기", "짓누르기")
        /** 오늘(또는 지난 날)의 판 */
        fun day(a: App, day: Int, from: () -> Screen) = PlayScreen(a, Daily.of(day), from, null, day = day)
        /** 받은 도전장: 같은 규칙 · 같은 조각 차례 */
        fun dare(a: App, t: Ticket, from: () -> Screen) = PlayScreen(a, t.cfg.copy(assist = false), from, null, ticket = t)
        /** 다시 보던 판의 지금 모습에서 연습장으로 이어 둠 */
        fun goOn(a: App, at: Game, from: () -> Screen) = PlayScreen(a, at.cfg.copy(mode = Mode.Practice, gravity = Gravity.None, touch = false, assist = false, previews = max(1, Opt.previews)), from, null, begin = at)
        fun modeName(c: Config) = when (c.mode) { Mode.Orders -> "주문"; Mode.Endless -> "끝없이"; Mode.Sprint -> "줄 빨리 지우기"; Mode.Timed -> "제한 시간"; Mode.Four -> if (c.challenge) "4와이드 도전" else "4와이드 연습"; Mode.Survive -> "버티기"; Mode.Puzzle -> "퍼즐"; Mode.Versus -> "대전"; Mode.Practice -> "연습장"; Mode.Quad -> "4칸 조각만"; Mode.Penta -> "5칸 조각만"; else -> "배우기" }
    }
}
