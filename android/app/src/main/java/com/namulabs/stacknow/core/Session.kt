// 한 판 + 입력 기록 + 다시 보기 파일. PC 의 .snr 과 같은 형식이라 서로 열 수 있다 (src/Core/Session.cs)
package com.namulabs.stacknow.core

import java.io.*
import java.util.zip.GZIPInputStream
import java.util.zip.GZIPOutputStream

/** 입력 하나: code = Act | (누름 0x80) · 문지르기 0x20 시작 / 0x21 끌기 / 0x22 떼기 + 칸 · 0x23 기울이는 쪽 (0 왼쪽 1 오른쪽) · 0x24 사람 상대가 보낸 줄 · 0x25~27 속도 바꿈 · 0x28 스스로 끝냄 */
class Key(@JvmField val tick: Int, @JvmField val code: Int, @JvmField val arg: Int = 0)

class Session(@JvmField val cfg: Config) {
    val start = cfg.copy(); var remote = false; var onInput: ((Key) -> Unit)? = null
    private fun rec(code: Int, arg: Int = 0) { val k = Key(me.tick, code, arg and 0xffff); if (recording) log.add(k); onInput?.invoke(k) }
    fun garbage(n: Int) { if (ended || n <= 0) return; val k = minOf(n, 40); rec(0x24, k); me.incoming.add(k) }
    fun extra(code: Int, arg: Int) { if (code == 0x24) { garbage(arg); return }; if (ended) return; rec(code, arg); when (code) { 0x25 -> cfg.das100 = arg; 0x26 -> cfg.move100 = arg; 0x27 -> cfg.soft100 = arg; else -> me.giveUp() } }
    fun giveUp() = extra(0x28, 0)
    fun tune(das: Int, move: Int, soft: Int) { if (cfg.das100 != das) extra(0x25, das); if (cfg.move100 != move) extra(0x26, move); if (cfg.soft100 != soft) extra(0x27, soft) }
    @JvmField var me = Game(cfg); @JvmField var foe: Game? = null; private var bot: Bot? = null; val log = ArrayList<Key>(4096); var recording = true
    /** 0 아직 · 1 나 · 2 상대 */
    @JvmField var winner = 0
    init { if (cfg.mode == Mode.Versus && cfg.foe > 0) { foe = Game(cfg.copy(seed = cfg.seed xor 0x77L, fade = false)); bot = Bot(cfg.foe, cfg.seed); foe!!.begin() }; me.begin() }
    val ended get() = me.phase >= Phase.Over || winner != 0
    fun press(a: Act) { if (ended) return; rec(a.ordinal or 0x80); me.press(a) }
    fun release(a: Act) { if (ended) return; rec(a.ordinal); me.release(a) }
    fun tap(a: Act) { press(a); release(a) }
    fun rub(kind: Int, cell: Int): Boolean { if (ended) return false; rec(0x20 or kind, cell); return when (kind) { 0 -> me.rubStart(cell); 1 -> me.rubTo(cell); 3 -> { me.facing = if (cell == 0) -1 else 1; true }; else -> { me.rubEnd(); true } } }
    fun step() {
        if (ended) return; me.step(); val f = foe ?: return; if (remote) return; f.step(); bot?.step(f)
        if (me.outAttack > 0) { f.incoming.add(me.outAttack); me.outAttack = 0 }; if (f.outAttack > 0) { me.incoming.add(f.outAttack); f.outAttack = 0 }
        if (me.phase == Phase.Over) winner = 2 else if (f.phase == Phase.Over) winner = 1
    }
}

class Replay(val cfg: Config, val log: List<Key>, val whenMs: Long, val score: Long, val lines: Int, val ticks: Int, val hash: Long, val winner: Int) {
    companion object {
        private const val EPOCH = 621355968000000000L
        private const val MAX = 240 * 3600 * 24
        /** 있을 수 있는 규칙인가. 망가졌거나 남이 손댄 파일이 게임을 멈추게 하지 못하게 */
        private fun sane(c: Config) = c.mode != Mode.Puzzle && c.mode != Mode.Lesson && (c.width == 4 || c.width == 8 || c.width == 12 || c.width == 16) && c.previews in 0..20 && c.goal in 1..10000 && c.seconds in 1..36000 && c.foe in 0..5 &&
            c.das in 0..100000 && c.arr in 0..100000 && c.softArr in 0..100000 && c.rule in 1..2 && c.das100 in 0..0xffff && c.move100 in 0..0xffff && c.soft100 in 0..0xffff
        fun from(s: Session) = Replay(s.start.copy(), ArrayList(s.log), System.currentTimeMillis(), s.me.score, s.me.lines, s.me.tick, s.me.hash(), s.winner)
        fun load(input: InputStream): Replay = DataInputStream(BufferedInputStream(GZIPInputStream(input))).use { r ->
            fun i() = Integer.reverseBytes(r.readInt())
            fun l() = java.lang.Long.reverseBytes(r.readLong())
            fun b() = r.readByte().toInt() != 0
            val name = ByteArray(r.readUnsignedByte()); r.readFully(name); val ver = i(); if (String(name) != "SNRP" || ver !in 1..4) throw IOException("JustStack replay")
            fun <T> pick(a: List<T>, k: Int): T = a.getOrNull(k) ?: throw IOException("JustStack replay")
            val c = Config(); c.mode = pick(Mode.entries, i()); c.seed = l(); c.width = i(); c.grain = b(); c.rift = b(); c.mirror = b(); c.fade = b(); c.flow = b(); c.noHold = b(); c.touch = b()
            c.gravity = pick(Gravity.entries, i()); c.set = pick(SetKind.entries, i()); c.previews = i(); c.goal = i(); c.seconds = i(); c.foe = i(); c.index = i(); c.challenge = b(); c.das = i(); c.arr = i(); c.softArr = i(); c.rule = 1; if (ver >= 2) { c.rule = i(); c.das100 = i(); c.move100 = i(); c.soft100 = i() }; if (ver >= 3) c.assist = i() and 1 != 0
            if (!sane(c)) throw IOException("JustStack replay")
            val w = l(); val score = l(); val lines = i(); val ticks = i(); val hash = l(); val win = i(); val n = i(); if (n !in 0..(1 shl 22) || ticks !in 0..MAX) throw IOException("JustStack replay"); val log = ArrayList<Key>(minOf(n, 1 shl 16)); var t = 0
            repeat(n) { var d = 0; var s = 0; while (true) { val v = r.readUnsignedByte(); d = d or ((v and 0x7f) shl s); s += 7; if (v < 0x80 || s >= 28) break }; t += d; if (t > MAX) throw IOException("JustStack replay"); val code = r.readUnsignedByte(); val rub = code and 0xE0 == 0x20
                if (if (rub) code > 0x28 else (code and 0x7f) > 13) throw IOException("JustStack replay"); log.add(Key(t, code, if (rub) r.readUnsignedByte() or (r.readUnsignedByte() shl 8) else 0)) }
            Replay(c, log, ((w and 0x3FFFFFFFFFFFFFFFL) - EPOCH) / 10000, score, lines, ticks, hash, win)
        }
    }
    fun save(out: OutputStream) = DataOutputStream(BufferedOutputStream(GZIPOutputStream(out))).use { w ->
        fun i(v: Int) = w.writeInt(Integer.reverseBytes(v))
        fun l(v: Long) = w.writeLong(java.lang.Long.reverseBytes(v))
        fun b(v: Boolean) = w.writeByte(if (v) 1 else 0)
        val c = cfg; val ver = if (c.mode == Mode.Orders) 4 else if (c.assist) 3 else 2
        w.writeByte(4); w.write("SNRP".toByteArray()); i(ver); i(c.mode.ordinal); l(c.seed); i(c.width); b(c.grain); b(c.rift); b(c.mirror); b(c.fade); b(c.flow); b(c.noHold); b(c.touch)
        i(c.gravity.ordinal); i(c.set.ordinal); i(c.previews); i(c.goal); i(c.seconds); i(c.foe); i(c.index); b(c.challenge); i(c.das); i(c.arr); i(c.softArr); i(c.rule); i(c.das100); i(c.move100); i(c.soft100); if (ver >= 3) i(if (c.assist) 1 else 0)
        l((whenMs * 10000 + EPOCH) or 0x4000000000000000L); l(score); i(lines); i(ticks); l(hash); i(winner); i(log.size); var t = 0
        for (k in log) { var d = k.tick - t; t = k.tick; while (d >= 0x80) { w.writeByte(d and 0x7f or 0x80); d = d shr 7 }; w.writeByte(d); w.writeByte(k.code); if (k.code and 0xE0 == 0x20) { w.writeByte(k.arg); w.writeByte(k.arg shr 8) } }
    }
}

class Player(val r: Replay) {
    var s = Session(r.cfg.copy()).apply { recording = false }; private var i = 0
    val ended get() = s.ended || (s.me.tick >= r.ticks && i >= r.log.size)
    fun step() {
        while (i < r.log.size && r.log[i].tick <= s.me.tick) { val k = r.log[i++]; if (k.code in 0x24..0x28) s.extra(k.code, k.arg) else if (k.code and 0xE0 == 0x20) s.rub(k.code and 3, k.arg) else if (k.code and 0x80 != 0) s.press(Act.entries[k.code and 0x7f]) else s.release(Act.entries[k.code]) }
        if (s.me.tick < r.ticks) s.step()
    }
    fun seek(tick: Int) { if (tick < s.me.tick) { s = Session(r.cfg.copy()).apply { recording = false }; i = 0 }; while (!ended && s.me.tick < tick) { step(); s.me.events.clear(); s.foe?.events?.clear() } }
    fun matches(): Boolean { while (!ended) { step(); s.me.events.clear(); s.foe?.events?.clear() }; return s.me.score == r.score && s.me.hash() == r.hash }
}
