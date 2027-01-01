// 판 하나의 규칙 (src/Core/Game.cs 를 그대로 옮김 — 한쪽을 고치면 다른 쪽도. 맞는지는 ParityTest 가 PC 의 다시 보기로 확인)
package com.namulabs.stacknow.core

import kotlin.math.abs
import kotlin.math.max
import kotlin.math.min

enum class Ev { Move, Rotate, Land, Lock, Hard, Hold, Slot, Wave, Collapse, Tuck, Tilt, Root, Crush, Arm, Deny, RiftWarn, RiftOpen, RiftClose, SlotOpen, SlotClose, Ripe, Rise, LevelUp, Clean, Mirror, Over, Done, Attack, StreakEnd, BondMade, Rest, Shake, Rub, Pip, OrderDone, OrderMiss }
class Event(@JvmField val t: Ev, @JvmField val a: Int, @JvmField val b: Int, @JvmField val c: Int)
enum class Phase { Play, Clearing, Over, Done }
/** 조각 = 모양 + 결 */
data class Piece(@JvmField val shape: Int, @JvmField val grain: Int)
class Slot(@JvmField var p: Piece? = null, @JvmField var age: Int = 0) { val full get() = p != null; fun copy() = Slot(p, age) }

class Game private constructor(@JvmField val cfg: Config, @Suppress("UNUSED_PARAMETER") bare: Unit) {
    companion object { const val H = Spec.ROWS; const val NEVER = Int.MAX_VALUE }
    @JvmField val w = cfg.width; private val n = w * H
    @JvmField val g = IntArray(n); @JvmField val id = IntArray(n); @JvmField val born = IntArray(n); @JvmField val bond = BooleanArray(n); @JvmField val mask = BooleanArray(n)
    @JvmField var cur = Piece(0, 1); @JvmField var x = 0; @JvmField var y = 0; @JvmField var r = 0; @JvmField var hasPiece = false; @JvmField var grounded = false
    private var fall = 0; private var lock = 0; private var resets = 0; private var lowest = 0; private var up = 0; private var lastRot = false; val lockLeft get() = lock
    /** 이 조각이 위로 밀린 횟수 · 저절로 바닥까지 떨어지는 빠르기인가 (자리 찾기) */
    val upKicks get() = up; val instant get() = fallNow() == 0
    @JvmField val queue = ArrayList<Piece>(40); @JvmField var slots = Array(3) { Slot() }; @JvmField var slotsOpen = 1; @JvmField var sel = 0; @JvmField var extraLeft = 0; @JvmField var holdUsed = false
    @JvmField val charge = IntArray(4); @JvmField var rootArmed = false; @JvmField var crushArmed = false; @JvmField var facing = 1
    @JvmField var riftOn = false; @JvmField var riftCount = Spec.RIFT_EVERY; private var hand = false
    // 손끝 (폰 전용 기믹)
    @JvmField var pips = 1; @JvmField var pipGain = 0; @JvmField var rubLeft = 0; @JvmField var rubAt = -1; private var rubGrain = 0; private var rubHold = 0; val rubbing get() = rubAt >= 0
    @JvmField var phase = Phase.Play; @JvmField var tick = 0; @JvmField var wait = 0; @JvmField var waitTotal = 0; @JvmField var wave = 0
    @JvmField var level = 1; @JvmField var halfLines = 0; @JvmField var pieces = 0; @JvmField var streak = 0; @JvmField var bestStreak = 0; @JvmField var rests = 0; @JvmField var removed = 0; @JvmField var lastGain = 0
    @JvmField var score = 0L; @JvmField var tucks = 0; @JvmField var cleans = 0; @JvmField var dissolved = 0; @JvmField var skills = 0; @JvmField var echoes = 0; @JvmField var bestEcho = 0; @JvmField var sentTotal = 0; @JvmField var inputs = 0; @JvmField var maxLines = 0
    val lines get() = halfLines / 2
    private var turnHalf = 0; private var turnCells = 0; private var turnMelt = 0; private var turnTuck = false; @JvmField var mirrorLeft = Spec.MIRROR
    @JvmField var riseLeft = 0; @JvmField var riseTotal = 0; @JvmField val incoming = ArrayList<Int>(); private var hole = -1; @JvmField var outAttack = 0
    var rng = Rng(cfg.seed); var riseRng = Rng(cfg.seed xor 0x5bd1e995L); private var nextId = 1
    @JvmField var fixedQueue = false; @JvmField var freeHold = false; @JvmField val events = ArrayList<Event>(64)
    private val down = BooleanArray(14); private var dir = 0; private var das = 0; private var arr = 0; private var preRot = 0; private var preHold = false; private var soft = 0; private var preX = 0; private val six = ArrayList<Int>()
    private val src = IntArray(n); private var settled = false; private val segRow = BooleanArray(H * 2); @JvmField val gone = ArrayList<Int>()
    private var stack = IntArray(n); private val mark = IntArray(n); private var stamp = 0; @JvmField var bondCount = 0
    @JvmField var orders: OrderBook? = null; private var ordered = -1; private val turnGrain = IntArray(6)   // 주문 모드
    fun srcRow(i: Int) = src[i]

    constructor(c: Config) : this(c, Unit) {
        if (c.mode == Mode.Four) { startFour(); rests = if (c.challenge) 2 else 0 }
        if (c.mode == Mode.Survive) { riseLeft = riseInterval(); riseTotal = riseLeft }
        if (c.mode == Mode.Timed) level = 3; if (c.mode == Mode.Survive || c.mode == Mode.Versus) level = 2
        if (c.mode == Mode.Orders) orders = OrderBook(c.seed, w)
    }

    /** 지금 판을 통째로 복제. to 를 주면 그 규칙으로 이어 둠 (복기에서 이어 두기) */
    fun copy(to: Config = cfg): Game {
        val o = Game(to, Unit); o.orders = if (to.mode == Mode.Orders) orders?.copy() else null; o.ordered = ordered; turnGrain.copyInto(o.turnGrain); o.settled = settled; g.copyInto(o.g); id.copyInto(o.id); born.copyInto(o.born); bond.copyInto(o.bond); mask.copyInto(o.mask); segRow.copyInto(o.segRow); src.copyInto(o.src)
        o.cur = cur; o.x = x; o.y = y; o.r = r; o.hasPiece = hasPiece; o.fall = fall; o.lock = lock; o.resets = resets; o.lowest = lowest; o.up = up; o.grounded = grounded; o.lastRot = lastRot
        o.slots = Array(3) { slots[it].copy() }; o.slotsOpen = slotsOpen; o.sel = sel; o.extraLeft = extraLeft; o.holdUsed = holdUsed; charge.copyInto(o.charge); o.rootArmed = rootArmed; o.crushArmed = crushArmed; o.facing = facing
        o.riftOn = riftOn; o.riftCount = riftCount; o.hand = hand; o.pips = pips; o.pipGain = pipGain; o.rubLeft = rubLeft; o.rubAt = rubAt; o.rubGrain = rubGrain; o.rubHold = rubHold
        o.phase = phase; o.tick = tick; o.wait = wait; o.waitTotal = waitTotal; o.wave = wave; o.level = level; o.halfLines = halfLines; o.pieces = pieces; o.streak = streak; o.bestStreak = bestStreak; o.rests = rests
        o.removed = removed; o.lastGain = lastGain; o.score = score; o.tucks = tucks; o.cleans = cleans; o.dissolved = dissolved; o.skills = skills; o.echoes = echoes; o.bestEcho = bestEcho; o.sentTotal = sentTotal; o.inputs = inputs; o.maxLines = maxLines
        o.turnHalf = turnHalf; o.turnCells = turnCells; o.turnMelt = turnMelt; o.turnTuck = turnTuck; o.mirrorLeft = mirrorLeft; o.riseLeft = riseLeft; o.riseTotal = riseTotal; o.hole = hole; o.outAttack = outAttack
        o.rng = rng.copy(); o.riseRng = riseRng.copy(); o.nextId = nextId; o.six.addAll(six); o.fixedQueue = fixedQueue; o.freeHold = freeHold; o.queue.addAll(queue); o.incoming.addAll(incoming); o.bondCount = bondCount; return o
    }

    private fun emit(t: Ev, a: Int = 0, b: Int = 0, c: Int = 0) { if (events.size < 512) events.add(Event(t, a, b, c)) }
    fun at(x: Int, y: Int) = y * w + x
    fun filled(x: Int, y: Int) = x < 0 || x >= w || y < 0 || (y < H && g[y * w + x] != 0)

    // ═══════════ 가방 ═══════════
    fun fillQueue(want: Int) {
        if (fixedQueue) return
        while (queue.size < want) {
            val bag = Spec.bags[cfg.set.ordinal].let { if (cfg.set == SetKind.Six) withSix(it) else it }; val n = bag.size; val s = bag.copyOf(); val off = if (n % 3 == 0) 0 else rng.next(3); val gr = IntArray(n) { 1 + (it + off) % 3 }
            for (i in n - 1 downTo 1) { var j = rng.next(i + 1); var t = s[i]; s[i] = s[j]; s[j] = t; j = rng.next(i + 1); t = gr[i]; gr[i] = gr[j]; gr[j] = t }
            for (i in 0 until n) queue.add(Piece(s[i], if (cfg.grain) gr[i] else 1 + s[i] % 3))
        }
    }
    private fun withSix(b: IntArray): IntArray {
        val r = b.copyOf(b.size + Spec.SIX_PER)
        for (i in 0 until Spec.SIX_PER) {
            if (six.isEmpty()) { for (k in Spec.SIX0 until Spec.COUNT) six.add(k); for (k in six.size - 1 downTo 1) { val j = rng.next(k + 1); val t = six[k]; six[k] = six[j]; six[j] = t } }
            r[b.size + i] = six.removeAt(six.size - 1)
        }
        return r
    }
    private fun startFour() {
        val a = arrayOf("###.|##..", "###.|#..#", "##.#|##..", ".###|..##", "#.##|..##", "###.|.##."); val p = a[rng.next(a.size)].split('|')
        for (y in 0 until 2) for (x in 0 until 4) if (p[y][x] == '#') put(x, y, Grain.RUBBLE, 0)
    }
    fun put(x: Int, y: Int, gr: Int, d: Int) { val i = at(x, y); g[i] = gr; id[i] = d; born[i] = tick }

    // ═══════════ 조각 ═══════════
    fun fits(shape: Int, r: Int, x: Int, y: Int): Boolean { for (p in Spec.cells[shape][r and 3]) { val cy = y + (p shr 3); if (cy >= H || filled(x + (p and 7), cy)) return false }; return true }
    fun begin() { fillQueue(8); if (!hasPiece && phase == Phase.Play) spawn() }
    private fun spawn() {
        while (true) {
            fillQueue(8); holdUsed = false
            if (queue.isEmpty() && !preHold) {
                for (i in 0 until slotsOpen) if (slots[i].full) { val p = slots[i].p!!; slots[i] = Slot(); enter(p); return }
                hasPiece = false; phase = Phase.Done; emit(Ev.Done); return
            }
            if (queue.isEmpty()) { preHold = false; continue }
            val q = queue.removeAt(0); fillQueue(8); enter(q); if (preHold && phase == Phase.Play) { preHold = false; doHold() }; return
        }
    }
    private fun enter(p: Piece) {
        cur = p; r = 0; hasPiece = true; fall = 0; lock = 0; resets = 0; up = 0; grounded = false; lastRot = false
        val n = Spec.box[p.shape]; x = (w - n + (w - n) % 2 * (if (facing > 0) 1 else -1)) / 2; if (Spec.wide[p.shape] > w) r = 1; var low = 9; for (c in Spec.cells[p.shape][r]) low = min(low, c shr 3)
        y = Spec.VISIBLE - low; lowest = y
        if (preRot != 0) { val d = (r + preRot) and 3; preRot = 0; if (fits(p.shape, d and 3, x, y)) r = d and 3 }
        if (!fits(p.shape, r, x, y)) { if (fits(p.shape, r, x, y + 1)) y++ else { gameOver(); return } }
        val f = fallNow(); if (f != 0 && f != NEVER && fits(p.shape, r, x, y - 1)) y--
        checkGround(false); if (preX != 0) { var k = preX; preX = 0; while (k != 0 && tryMove(if (k > 0) 1 else -1)) k -= if (k > 0) 1 else -1 }
    }
    fun setPiece(p: Piece) { if (phase == Phase.Play && hasPiece) enter(p) }
    val fallPart: Float get() { var f = fallNow(); if (down[Act.Soft.ordinal]) { if (cfg.rule >= 2) return if (phase != Phase.Play || grounded || cfg.soft100 == 0) 0f else min(1f, soft / 24000f); f = min(f, cfg.softArr) }; return if (f <= 1 || f == NEVER || grounded || phase != Phase.Play) 0f else fall.toFloat() / f }
    fun crushSink(): Int { val y = ghostY(); for (k in 0 until Spec.CRUSH) for (p in Spec.cells[cur.shape][r]) if (y - k + (p shr 3) - 1 < 0) return k; return Spec.CRUSH }
    fun held(a: Act) = down[a.ordinal]
    private fun gameOver() { phase = Phase.Over; hasPiece = hasPiece && fits(cur.shape, r, x, y); emit(Ev.Over) }
    fun giveUp() { if (phase < Phase.Over) gameOver() }
    private fun fallNow(): Int = when (cfg.gravity) {
        Gravity.None -> NEVER; Gravity.Instant -> 0; Gravity.Slow -> Spec.fallTicks(level).let { if (it == 0) 1 else it * 2 }; Gravity.Fast -> Spec.fallTicks(level + 6); else -> Spec.fallTicks(level)
    }
    fun ghostY(): Int { var y = y; while (fits(cur.shape, r, x, y - 1)) y--; return y }
    private fun tryMove(dx: Int): Boolean { if (!hasPiece || !fits(cur.shape, r, x + dx, y)) return false; x += dx; lastRot = false; touched(); return true }
    private fun touched() { if (grounded && resets < Spec.LOCK_RESETS) { resets++; lock = 0 }; checkGround(true) }
    private fun checkGround(sound: Boolean) {
        if (!hasPiece) return; if (y < lowest) { lowest = y; resets = 0; lock = 0 }
        val gr = !fits(cur.shape, r, x, y - 1); if (gr && !grounded && sound) emit(Ev.Land); grounded = gr
    }
    fun rotate(q: Int): Boolean {
        if (!hasPiece) return false; val d = if (q == 1) 1 else if (q == 3) -1 else facing; val nr = (r + q) and 3
        for (i in Spec.kicks.indices) {
            val kx = Spec.kicks[i][0] * d; val ky = Spec.kicks[i][1]; if (ky > 0 && up >= Spec.UP_KICKS) continue; if (!fits(cur.shape, nr, x + kx, y + ky)) continue
            if (ky > 0) up++; x += kx; y += ky; r = nr; lastRot = true; touched(); emit(Ev.Rotate, i); return true
        }
        return false
    }

    // ═══════════ 입력 ═══════════
    fun press(a: Act) {
        if (down[a.ordinal] || phase >= Phase.Over) return; down[a.ordinal] = true; inputs++
        if (a == Act.Left || a == Act.Right) { dir = if (a == Act.Left) -1 else 1; facing = dir; das = 0; arr = 0; if (phase == Phase.Play) { if (tryMove(dir)) emit(Ev.Move) } else if (cfg.rule >= 2 && phase == Phase.Clearing && abs(preX + dir) < w) preX += dir; return }
        if (phase == Phase.Clearing) {
            when (a) { Act.Cw -> preRot = (preRot + 1) and 3; Act.Ccw -> preRot = (preRot + 3) and 3; Act.Flip -> preRot = (preRot + 2) and 3; Act.Hold -> preHold = true; Act.Slot -> cycleSlot(); Act.Wood, Act.Stone -> skill(a); else -> {} }; return
        }
        when (a) {
            Act.Cw -> rotate(1); Act.Ccw -> rotate(3); Act.Flip -> rotate(2); Act.Hard -> hardDrop(); Act.Hold -> doHold(); Act.Slot -> cycleSlot()
            Act.Water, Act.Wood, Act.Stone -> skill(a); Act.Shake -> shake(); Act.Split -> split(); else -> {}
        }
    }
    fun release(a: Act) {
        down[a.ordinal] = false
        if (a == Act.Left && dir < 0) { dir = if (down[Act.Right.ordinal]) 1 else 0; das = 0; arr = 0; if (dir != 0) facing = dir }
        if (a == Act.Right && dir > 0) { dir = if (down[Act.Left.ordinal]) -1 else 0; das = 0; arr = 0; if (dir != 0) facing = dir }
    }
    fun releaseAll() { for (a in Act.entries) if (down[a.ordinal]) release(a) }
    fun hardDrop() { if (!hasPiece) return; val gy = ghostY(); val d = y - gy; if (d > 0) lastRot = false; y = gy; emit(Ev.Hard, d, cur.shape * 4 + r, (x + 16) * 64 + gy + 16); lockPiece() }   // b · c 는 자취 그리기용
    private fun cycleSlot() { if (slotsOpen < 2) { emit(Ev.Deny); return }; sel = (sel + 1) % slotsOpen; emit(Ev.Slot, sel) }
    private fun doHold() {
        if (!hasPiece || cfg.noHold || (holdUsed && !freeHold)) { emit(Ev.Deny); return }
        val old = slots[sel]; val mine = cur; if (!old.full && fixedQueue && queue.isEmpty()) { emit(Ev.Deny); return }
        slots[sel] = Slot(mine, if (mine.grain == Grain.WILD) Spec.RIPE else 0); emit(Ev.Hold, sel)
        if (old.full) enter(old.p!!) else { val q = queue.removeAt(0); fillQueue(8); enter(q) }; holdUsed = true
    }

    // ═══════════ 기운 능력 ═══════════
    private fun skill(a: Act) {
        val k = if (a == Act.Water) 1 else if (a == Act.Wood) 2 else 3; if (!cfg.grain) { emit(Ev.Deny); return }
        if (k == 2 && rootArmed) { rootArmed = false; charge[2] = min(Spec.CAP, charge[2] + Spec.COST); emit(Ev.Arm, 2, 0); return }
        if (k == 3 && crushArmed) { crushArmed = false; charge[3] = min(Spec.CAP, charge[3] + Spec.COST); emit(Ev.Arm, 3, 0); return }
        if (charge[k] < Spec.COST || (k == 1 && !tilt(if (dir != 0) dir else facing))) { emit(Ev.Deny, k); return }
        charge[k] -= Spec.COST; if (k == 1) skills++; if (k == 2) { rootArmed = true; emit(Ev.Arm, 2, 1) }; if (k == 3) { crushArmed = true; emit(Ev.Arm, 3, 1) }
    }

    // ═══════════ 손끝: 문지르기 · 털기 · 가르기 ═══════════
    private fun pipReady(): Boolean { if (cfg.touch && cfg.grain && pips > 0 && phase == Phase.Play && hasPiece) return true; emit(Ev.Deny); return false }
    fun rubStart(cell: Int): Boolean {
        if (cell < 0 || cell >= n || rubbing || !pipReady()) return false; val k = g[cell]; if (k < 1 || k > 3) return false
        rubAt = cell; rubGrain = k; rubLeft = Spec.RUB_CELLS; rubHold = Spec.RUB_HOLD; inputs++; return true
    }
    fun rubTo(cell: Int): Boolean {
        if (!rubbing || cell < 0 || cell >= n || g[cell] == 0) return false; if (abs(cell % w - rubAt % w) + abs(cell / w - rubAt / w) != 1) return false
        if (g[cell] != rubGrain && g[cell] != Grain.WILD) {
            if (rubLeft <= 0) return false; if (rubLeft == Spec.RUB_CELLS) { pips--; skills++ }
            rubLeft--; g[cell] = rubGrain; id[cell] = id[rubAt]; findBonds(); emit(Ev.Rub, cell, rubGrain, rubLeft)
        }
        rubAt = cell; return true
    }
    fun rubEnd() { rubAt = -1 }
    private fun shake() {
        if (!pipReady()) return; val top = topRow(); val lo = max(0, top - Spec.TILT_ROWS + 1); var moved = 0
        for (x in 0 until w) { var t = lo; for (y in lo..top) { val i = at(x, y); if (g[i] == 0) continue; if (t != y) { val j = at(x, t); g[j] = g[i]; id[j] = id[i]; born[j] = born[i]; g[i] = 0; id[i] = 0; moved++ }; t++ } }
        if (moved == 0) { emit(Ev.Deny); return }
        pips--; skills++; findBonds(); bumpPiece(); emit(Ev.Shake, moved, top)
    }
    private fun split() {
        if (w < 8 || riftOn) { emit(Ev.Deny); return }; if (!pipReady()) return
        pips--; skills++; hand = true; riftOn = true; riftCount = Spec.HAND_RIFT; emit(Ev.RiftOpen, 1)
    }

    fun topRow(): Int { for (i in n - 1 downTo 0) if (g[i] != 0) return i / w; return -1 }
    fun tilt(d: Int): Boolean {
        val top = topRow(); if (top < 0) return false; var moved = false; val parts = if (riftOn) 2 else 1; val pw = w / parts
        var y = top; while (y > top - Spec.TILT_ROWS && y >= 0) {
            for (p in 0 until parts) {
                val a = p * pw; val b = a + pw - 1; var t = if (d < 0) a else b; var x = t
                while (x in a..b) { val i = at(x, y); if (g[i] != 0) { if (x != t) { val j = at(t, y); g[j] = g[i]; id[j] = id[i]; born[j] = born[i]; g[i] = 0; id[i] = 0; moved = true }; t -= d }; x -= d }
            }
            y--
        }
        if (!moved) return false; findBonds(); bumpPiece(); emit(Ev.Tilt, d, top); return true
    }
    private fun bumpPiece() { if (!hasPiece) return; while (!fits(cur.shape, r, x, y)) { y++; if (y >= H) { gameOver(); return } }; checkGround(false) }

    // ═══════════ 고정 ═══════════
    private fun lockPiece() {
        if (!hasPiece) return; val c = Spec.cells[cur.shape][r]; turnTuck = !fits(cur.shape, r, x - 1, y) && !fits(cur.shape, r, x + 1, y) && !fits(cur.shape, r, x, y + 1)
        if (crushArmed) {
            crushArmed = false; skills++; var broke = 0; var sank = 0
            for (k in 0 until Spec.CRUSH) { if (c.any { y + (it shr 3) - 1 < 0 }) break; y--; sank++; for (p in c) { val i = at(x + (p and 7), y + (p shr 3)); if (g[i] != 0) { g[i] = 0; id[i] = 0; broke++ } } }
            emit(Ev.Crush, broke, sank)
        }
        val d = nextId++; var above = true; for (p in c) { put(x + (p and 7), y + (p shr 3), cur.grain, d); if (y + (p shr 3) < Spec.VISIBLE) above = false }
        if (rootArmed) {
            rootArmed = false; skills++; var grew = 0
            for (p in c) { val px = x + (p and 7); var py = y + (p shr 3) - 1; var k = 0; while (k < Spec.ROOT && py >= 0 && g[at(px, py)] == 0) { put(px, py, Grain.WOOD, d); grew++; k++; py-- } }
            emit(Ev.Root, grew, x)
        }
        rubEnd(); hasPiece = false; pieces++; turnGrain.fill(0); turnHalf = 0; turnCells = 0; turnMelt = 0; wave = 0; lastGain = 0; emit(Ev.Lock, x, y)
        if (turnTuck) { tucks++; score += 100; emit(Ev.Tuck) }
        if (cfg.grain) for (i in 0 until slotsOpen) { val s = slots[i]; if (s.full) { s.age++; if (s.age == Spec.RIPE && s.p!!.grain != Grain.WILD) { s.p = Piece(s.p!!.shape, Grain.WILD); emit(Ev.Ripe, i) } } }
        findBonds()
        if (above) { if (!startWave()) gameOver(); return }
        if (!startWave()) endTurn()
    }

    // ═══════════ 덩이 ═══════════
    fun findBonds() {
        val before = bondCount; bondCount = 0; bond.fill(false); if (!cfg.grain) return
        for (k in 1..3) { stamp++; for (i in 0 until n) { if (g[i] != k || mark[i] == stamp) continue; val size = flood(i, k); if (size >= Spec.BOND) { bondCount++; for (q in 0 until size) bond[stack[q]] = true } } }
        if (bondCount > before) emit(Ev.BondMade)
    }
    private var tail = 0
    private fun flood(start: Int, k: Int): Int {
        var head = 0; tail = 0; stack[tail++] = start; mark[start] = stamp
        while (head < tail) { val i = stack[head++]; val cx = i % w; if (cx > 0) visit(i - 1, k); if (cx < w - 1) visit(i + 1, k); if (i >= w) visit(i - w, k); if (i + w < n) visit(i + w, k) }
        return tail
    }
    private fun visit(j: Int, k: Int) { if (mark[j] != stamp && (g[j] == k || g[j] == Grain.WILD)) { mark[j] = stamp; stack[tail++] = j } }

    // ═══════════ 지우기 · 울림 ═══════════
    private fun segFull(y: Int, a: Int, b: Int): Boolean { val o = y * w; for (x in a until b) if (g[o + x] == 0) return false; return true }
    private fun startWave(): Boolean {
        var half = 0; mask.fill(false); segRow.fill(false); val m = w / 2
        for (y in 0 until H) {
            if (riftOn) { for (p in 0 until 2) if (segFull(y, p * w / 2, (p + 1) * w / 2)) { half++; markSeg(y, p * w / 2, (p + 1) * w / 2) } }
            else if (segFull(y, 0, w)) { half += 2; markSeg(y, 0, w) }
            else if (settled && w >= 8) { for (p in 0 until 2) if (segFull(y, p * m, (p + 1) * m) && fresh(y, p * m, (p + 1) * m)) { half++; markSeg(y, p * m, (p + 1) * m) } }
        }
        settled = false; if (half == 0) return false; wave++
        var cells = 0; var extra = 0; for (i in 0 until n) if (mask[i]) cells++
        if (cfg.grain && bondCount > 0) for (k in 1..3) {
            stamp++
            for (i in 0 until n) {
                if (g[i] != k || !bond[i] || mark[i] == stamp) continue; val size = flood(i, k); var hit = false; var q = 0; while (q < size && !hit) { hit = mask[stack[q]] && inSeg(stack[q]); q++ }
                if (hit) for (z in 0 until size) if (!mask[stack[z]]) { mask[stack[z]] = true; extra++ }
            }
        }
        val total = cells + extra; if (gone.size > 2000) gone.clear()
        for (i in 0 until n) if (mask[i]) { gone.add(i or (g[i] shl 12) or (if (inSeg(i)) 0 else 1 shl 16)); gain(g[i]); turnGrain[g[i]]++ }
        halfLines += half; turnHalf += half; turnCells += total; removed += total; dissolved += extra; turnMelt += extra
        if (cfg.touch && cfg.grain) { pipGain += total; while (pipGain >= Spec.PIP_EVERY) { pipGain -= Spec.PIP_EVERY; if (pips < Spec.PIP_MAX) { pips++; emit(Ev.Pip, pips) } } }
        val pts = total * (5 * half + 10 * (wave - 1)) * (10 + min(streak, 10)) / 10; score += pts; lastGain += pts
        if (wave > 1) { echoes++; bestEcho = max(bestEcho, wave) }
        emit(Ev.Wave, wave, half, extra); wait = if (!cfg.grain) 0 else if (cfg.rule >= 2) (if (wave > 1) 24 else if (extra > 0) 12 else 0) else if (wave == 1 && extra == 0) 30 else 66; waitTotal = wait; phase = Phase.Clearing; if (wait == 0) finishWave(); return true
    }
    private fun markSeg(y: Int, a: Int, b: Int) { for (x in a until b) mask[y * w + x] = true; if (a == 0) segRow[y * 2] = true; if (b == w) segRow[y * 2 + 1] = true }
    private fun fresh(y: Int, a: Int, b: Int): Boolean { val o = y * w; val s = src[o + a]; for (x in a + 1 until b) if (src[o + x] != s) return true; return false }
    fun inSeg(i: Int) = segRow[i / w * 2 + (if (i % w < w / 2) 0 else 1)]
    private fun gain(k: Int) { if (!cfg.grain) return; if (k in 1..3) charge[k] = min(Spec.CAP, charge[k] + 1) else if (k == Grain.WILD) for (q in 1..3) charge[q] = min(Spec.CAP, charge[q] + 1) }

    private fun finishWave() {
        for (x in 0 until w) {
            var t = 0; var loose = cfg.flow; var y = 0; while (y < H && !loose) { val i = at(x, y); loose = mask[i] && !inSeg(i); y++ }
            settled = settled or (loose && cfg.grain && !cfg.flow)
            for (q in 0 until H) { val i = at(x, q); if (mask[i] || (loose && g[i] == 0)) continue; val j = at(x, t); src[j] = q; if (t != q) { g[j] = g[i]; id[j] = id[i]; born[j] = born[i] }; t++ }
            while (t < H) { val j = at(x, t); g[j] = 0; id[j] = 0; t++ }
        }
        mask.fill(false); findBonds(); emit(Ev.Collapse); phase = Phase.Play
        if (cfg.mode == Mode.Sprint && lines >= cfg.goal) { phase = Phase.Done; emit(Ev.Done); return }
        if (!startWave()) endTurn()
    }

    private fun endTurn() {
        phase = Phase.Play
        if (turnHalf > 0) {
            streak++; bestStreak = max(bestStreak, streak); maxLines = max(maxLines, turnHalf / 2)
            if (cfg.mode == Mode.Four && cfg.challenge && streak % 8 == 0) { rests = min(3, rests + 1); emit(Ev.Rest, rests, 1) }
            if (topRow() < 0) { cleans++; score += 2000; emit(Ev.Clean) }
            if ((wave >= 2 || turnMelt >= Spec.BOND) && cfg.grain && !cfg.noHold) { if (slotsOpen < 3) { slotsOpen++; emit(Ev.SlotOpen, slotsOpen) }; extraLeft = Spec.EXTRA + 1 }
            val rows = turnCells / 12; var atk = (if (rows < 2) 0 else if (rows < 4) rows else rows + 1) + (wave - 1) * 2 + (streak - 1) / 3 + (if (turnTuck) 1 else 0); if (atk > 0) atk += tick / (40 * Spec.TPS)
            if (atk > 0 && cfg.mode == Mode.Versus) {
                while (atk > 0 && incoming.isNotEmpty()) { incoming[0]--; if (incoming[0] <= 0) incoming.removeAt(0); atk-- }
                if (atk > 0) { outAttack += atk; sentTotal += atk; emit(Ev.Attack, atk) }
            }
            if (cfg.endless) { val lv = 1 + lines / 10; if (lv > level) { level = lv; emit(Ev.LevelUp, lv) } }
        } else {
            if (streak > 1) emit(Ev.StreakEnd, streak)
            if (cfg.mode == Mode.Four && cfg.challenge) { if (rests > 0) { rests--; emit(Ev.Rest, rests, 0) } else { phase = Phase.Done; emit(Ev.Done); return } } else streak = 0
            var room = 5
            while (incoming.isNotEmpty() && room > 0) { val k = min(room, incoming[0]); val h = riseRng.next(w); for (i in 0 until k) if (!rise(h)) return; room -= k; incoming[0] -= k; if (incoming[0] <= 0) incoming.removeAt(0) }
        }
        orders?.let { if (!turnOrders(it)) return }
        if (extraLeft > 0 && slotsOpen > 1) {
            if (--extraLeft == 0) {
                val s = slotsOpen - 1; slots[s].p?.let { queue.add(0, it) }; slots[s] = Slot(); slotsOpen--; sel = min(sel, slotsOpen - 1); if (slotsOpen > 1) extraLeft = Spec.EXTRA; emit(Ev.SlotClose, slotsOpen)
            }
        }
        if (cfg.grain && (cfg.rift || hand) && w >= 8) {
            riftCount--; if (!riftOn && riftCount == Spec.RIFT_WARN) emit(Ev.RiftWarn)
            if (riftCount <= 0) {
                riftOn = !riftOn; hand = false; riftCount = if (riftOn) Spec.RIFT_LEN else Spec.RIFT_EVERY - Spec.RIFT_LEN; emit(if (riftOn) Ev.RiftOpen else Ev.RiftClose)
                if (riftOn) { turnHalf = 0; turnCells = 0; turnMelt = 0; turnTuck = false; wave = 0; if (startWave()) return }
            }
        }
        if (cfg.mirror && --mirrorLeft <= 0) { mirrorLeft = Spec.MIRROR; flipBoard(); emit(Ev.Mirror) }
        if (phase == Phase.Play) spawn()
    }
    /** 주문 모드: 이번 조각으로 한 일을 주문에 셈. 줄이 올라와 막히면 false */
    private fun turnOrders(b: OrderBook): Boolean {
        val first = ordered != pieces; ordered = pieces; val q = b.turn(turnHalf, turnMelt, wave, turnGrain, first); turnGrain.fill(0)
        for (i in 0..1) {
            if (q shr i and 1 != 0) {
                val pay = b.worth(i); score += pay; lastGain += pay; b.done++; for (k in 1..3) charge[k] = min(Spec.CAP, charge[k] + OrderBook.GIFT)
                b.next(i); emit(Ev.OrderDone, i, pay); val lv = 1 + b.done / 3; if (lv > level) { level = lv; emit(Ev.LevelUp, lv) }
            } else if (q shr i and 4 != 0) { b.missed++; b.next(i); emit(Ev.OrderMiss, i); val h = riseRng.next(w); for (k in 0 until OrderBook.MISS_ROWS) if (!rise(h)) return false }
        }
        return true
    }
    private fun flipBoard() {
        for (y in 0 until H) for (x in 0 until w / 2) { val i = at(x, y); val j = at(w - 1 - x, y); var t = g[i]; g[i] = g[j]; g[j] = t; t = id[i]; id[i] = id[j]; id[j] = t; t = born[i]; born[i] = born[j]; born[j] = t }
        findBonds()
    }

    // ═══════════ 올라오는 줄 ═══════════
    private fun riseInterval() = max(300, 1560 - tick / 240 * 7)
    fun rise(hole: Int): Boolean {
        for (x in 0 until w) if (g[at(x, H - 1)] != 0) { gameOver(); return false }
        g.copyInto(g, w, 0, n - w); id.copyInto(id, w, 0, n - w); born.copyInto(born, w, 0, n - w); var k = 0; var left = 0; var d = 0
        for (x in 0 until w) { if (left-- <= 0) { k = 1 + riseRng.next(3); left = 2 + riseRng.next(3); d = nextId++ }; if (x == hole) { g[x] = 0; id[x] = 0 } else put(x, 0, if (cfg.grain) k else Grain.RUBBLE, d) }
        findBonds(); bumpPiece(); emit(Ev.Rise); return phase < Phase.Over
    }

    // ═══════════ 한 틱 (1/240초) ═══════════
    fun step() {
        if (phase >= Phase.Over) return; tick++
        if (cfg.mode == Mode.Timed && tick >= cfg.seconds * Spec.TPS) { phase = Phase.Done; emit(Ev.Done); return }
        if (cfg.mode == Mode.Versus && tick % (45 * 240) == 0 && level < 14) level++
        if (dir != 0) das++
        if (phase == Phase.Clearing) { if (--wait <= 0) finishWave(); return }
        if (!hasPiece) return
        if (cfg.mode == Mode.Survive && --riseLeft <= 0) {
            riseLeft = riseInterval(); riseTotal = riseLeft; level = min(12, 2 + tick / (30 * 240))
            if (hole < 0 || riseRng.next(100) < 45) { val h = riseRng.next(w); hole = if (h == hole) (h + 1 + riseRng.next(w - 1)) % w else h }
            if (!rise(hole)) return
        }
        if (rubbing) { if (--rubHold <= 0) rubEnd(); return }
        val sd = down[Act.Soft.ordinal]
        if (cfg.rule >= 2) {
            if (dir != 0 && das * 100000L >= cfg.das100 * 240L) {
                var m = false; if (cfg.move100 == 0) while (tryMove(dir)) m = true
                else { if (arr == 0) arr = 24000 else arr += cfg.move100; while (arr >= 24000) { arr -= 24000; if (tryMove(dir)) m = true else arr %= 24000 }; if (arr == 0) arr = 1 }
                if (m) emit(Ev.Move)
            }
        } else if (dir != 0 && das >= cfg.das) {
            if (cfg.arr == 0) { var m = false; while (tryMove(dir)) m = true; if (m) emit(Ev.Move) } else if (arr-- <= 0) { if (tryMove(dir)) emit(Ev.Move); arr = cfg.arr - 1 }
        }
        var f = fallNow(); if (cfg.rule < 2) { if (sd) f = min(f, cfg.softArr) } else if (sd && cfg.soft100 == 0) f = 0
        else if (sd && (f == NEVER || (f != 0 && 24000L < f.toLong() * cfg.soft100))) {
            if (soft == 0) soft = 24000 else soft += cfg.soft100; var m = false
            while (soft >= 24000) { soft -= 24000; if (fits(cur.shape, r, x, y - 1)) { y--; m = true } }; if (soft == 0) soft = 1; fall = 0; if (m) { lastRot = false; checkGround(true) }; f = -1
        }
        if (!sd) soft = 0
        if (f < 0) {} else if (f == 0) { var m = false; while (fits(cur.shape, r, x, y - 1)) { y--; m = true }; if (m) { lastRot = false; checkGround(true) }; fall = 0 }
        else if (f != NEVER) { if (fits(cur.shape, r, x, y - 1)) { if (++fall >= f) { fall = 0; y--; lastRot = false; checkGround(true) } } else fall = 0 }
        checkGround(false); if (grounded && cfg.gravity != Gravity.None) { if (++lock >= Spec.lockTicks(level)) lockPiece() }
    }

    fun hash(): Long {
        var h = -3750763034362895579L; fun a(v: Long) { h = (h xor v) * 1099511628211L }
        for (b in g) a(b.toLong()); a(score); a(tick.toLong()); a(rng.s); a(riseRng.s); a(pieces.toLong()); a((x + 50).toLong()); a(y.toLong()); a(r.toLong()); a(phase.ordinal.toLong())
        for (i in 1..3) a(charge[i].toLong()); orders?.let { b -> a(b.done.toLong()); a(b.missed.toLong()); a(b.rng.s); for (o in b.now) { a(o.t.ordinal.toLong()); a(o.got.toLong()); a(o.left.toLong()) } }; if (cfg.touch) { a(pips.toLong()); a(pipGain.toLong()) }; return h
    }

    /** 글자 판: . 빈칸 w 물결 t 나뭇결 s 돌결 * 온결 o 자갈 */
    fun load(art: String) {
        g.fill(0); id.fill(0); val rows = art.split('/')
        for (q in rows.indices) for (cx in 0 until min(w, rows[q].length)) { val k = ".wts*o".indexOf(rows[q][cx]); if (k > 0) put(cx, rows.size - 1 - q, k, if (cx > 0 && rows[q][cx - 1] == rows[q][cx]) nextId - 1 else nextId++) }
        bondCount = 0; findBonds(); events.clear()
    }
}
