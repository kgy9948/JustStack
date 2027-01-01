package com.namulabs.stacknow

import com.namulabs.stacknow.core.*
import org.junit.Assert.*
import org.junit.Test
import java.io.ByteArrayInputStream
import java.io.ByteArrayOutputStream
import java.io.File

/** PC 엔진이 기록한 다시 보기를 폰 엔진이 끝까지 똑같이 재현하는지 + 퍼즐 · 배우기 답 + 손끝 */
class ParityTest {
    private val dir = File("src/test/resources/snr")

    @Test fun pcReplaysMatch() {
        val fs = dir.listFiles()!!.filter { it.name.endsWith(".snr") }.sorted(); assertTrue(fs.size >= 48); val bad = ArrayList<String>()
        for (f in fs) { val r = Replay.load(f.inputStream()); val p = Player(r); if (!p.matches()) bad.add("${f.name} ${r.cfg.key()} tick ${p.s.me.tick}/${r.ticks} score ${p.s.me.score}/${r.score}") }
        assertEquals("", bad.joinToString("\n"))
    }
    /** PC 에서 어시스트로 둔 판도 폰에서 똑같이 다시 봄 */
    @Test fun pcAssistReplaysMatch() { val l = File("src/test/resources/snr3").listFiles()!!.filter { it.name.endsWith(".snr") }.map { Replay.load(it.inputStream()) }; assertEquals(8, l.size); assertTrue(l.all { it.cfg.assist && it.cfg.key().endsWith("-assist") }); assertTrue(l.all { Player(it).matches() }) }
    @Test fun pcReplaysMatch2() { val bad = File("src/test/resources/snr2").listFiles()!!.filter { it.name.endsWith(".snr") }.also { assertTrue(it.size >= 48) }.filter { !Player(Replay.load(it.inputStream())).matches() }.map { it.name }; assertEquals("[]", bad.toString()) }
    /** 1.6: 주문 모드 · 복기 · 오늘의 판 · 도전장이 PC 와 똑같은가 */
    @Test fun pcOrdersMatch() {
        val d = File("src/test/resources/snr4"); val want = File(d, "review.txt").readLines().associate { it.substring(0, 2) to it.substring(3).trim() }; assertEquals(12, want.size)
        for ((n, w) in want) {
            val r = Replay.load(File(d, "$n.snr").inputStream()); assertTrue("$n ${r.cfg.key()}", Player(r).matches()); val t = System.nanoTime(); val l = Review.run(r); println("복기 $n ${r.ticks / 240}초 ${(System.nanoTime() - t) / 1000000} ms")
            assertEquals(n, w, l.joinToString(" ") { m -> "${m.piece}:${m.tick}:${m.cells}:${m.did}:${if (m.good) 1 else 0}${if (m.held) 1 else 0}:${m.to?.cells?.joinToString(".") ?: "-"}" })
            if (r.cfg.mode == Mode.Orders) { val o = ByteArrayOutputStream(); r.save(o); assertTrue(Player(Replay.load(ByteArrayInputStream(o.toByteArray()))).matches()) }
        }
        for (l in File(d, "daily.txt").readLines()) { val (a, k, c) = l.split(' '); val g = Daily.of(a.toInt()); assertEquals(a, k, g.key()); assertEquals(c, Ticket.make(g, a.toLong())); val q = Ticket.read("  도전장 ${c.lowercase()} "); assertEquals(g.seed, q!!.cfg.seed); assertEquals(k, q.cfg.key()); assertEquals(a.toLong(), q.value) }
        val code = Ticket.make(Daily.of(20270102), 5); assertNull(Ticket.read(code.dropLast(1) + "Z")); assertNull(Ticket.read("JS1-")); assertNull(Ticket.read(null))
    }
    /** 망가진 파일은 거절하고, 열린 것은 탈 없이 돌아감 */
    @Test fun brokenReplays() {
        val raw = java.util.zip.GZIPInputStream(File("src/test/resources/snr4/00.snr").inputStream()).readBytes(); var bad = 0; var fine = 0
        for (i in 0 until 1500) {
            val r = java.util.Random(i.toLong()); val b = raw.copyOf(); repeat(1 + r.nextInt(4)) { b[if (i % 2 == 0) r.nextInt(minOf(160, b.size)) else r.nextInt(b.size)] = r.nextInt(256).toByte() }; val o = ByteArrayOutputStream(); java.util.zip.GZIPOutputStream(o).use { it.write(b, 0, if (i % 9 == 0) r.nextInt(b.size) else b.size) }
            try { val p = Player(Replay.load(ByteArrayInputStream(o.toByteArray()))); fine++; var k = 0; while (k++ < 5000 && !p.ended) { p.step(); p.s.me.events.clear(); p.s.foe?.events?.clear() } } catch (e: java.io.IOException) { bad++ }
        }
        assertTrue("$bad $fine", bad > 200 && fine > 50)
    }
    @Test fun saveLoad() {
        for (f in dir.listFiles()!!.take(8)) { val a = Replay.load(f.inputStream()); val o = ByteArrayOutputStream(); a.save(o); val b = Replay.load(ByteArrayInputStream(o.toByteArray())); assertEquals(a.cfg, b.cfg); assertEquals(a.log.size, b.log.size); assertTrue(b.matches2()); assertEquals(a.whenMs, b.whenMs) }
    }
    private fun Replay.matches2() = Player(this).matches()

    private fun play(g: Game, move: String): Boolean {
        fun tap(a: Act) { g.press(a); g.release(a) }
        var m = move; while (m.isNotEmpty() && !m[0].isDigit()) { when (m[0]) { 'H' -> tap(Act.Hold); 'W' -> tap(Act.Wood); 'C' -> tap(Act.Stone); '<' -> { g.facing = -1; tap(Act.Water) }; '>' -> { g.facing = 1; tap(Act.Water) } }; m = m.substring(1) }
        val (r, x) = m.split('.').map { it.toInt() }; repeat(r) { tap(Act.Cw) }
        fun left() = g.x + Spec.cells[g.cur.shape][g.r].minOf { it and 7 }
        while (left() > x) { val b = g.x; tap(Act.Left); if (g.x == b) return false }; while (left() < x) { val b = g.x; tap(Act.Right); if (g.x == b) return false }
        tap(Act.Hard); var k = 0; while (g.phase == Phase.Clearing && k++ < 2000) g.step(); return true
    }
    @Test fun answers() {
        Data.lessons.forEachIndexed { i, l -> val g = Game(l.config(i)); l.apply(g); assertFalse(l.goal(g)); l.answer.split(' ').forEach { assertTrue("배우기 ${i + 1} $it", play(g, it)) }; assertTrue("배우기 ${i + 1}", l.goal(g)) }
        Data.puzzles.forEachIndexed { i, p -> val g = Game(p.config(i)); p.apply(g); p.answer.split(' ').forEach { assertTrue("퍼즐 ${i + 1} $it", play(g, it)) }; assertTrue("퍼즐 ${i + 1}", Puzzle.solved(g)) }
    }
    @Test fun touch() {
        val g = Game(Config.of(Mode.Practice).apply { touch = true }); g.begin(); g.load("wwwwwtttttss"); g.pips = 3
        assertTrue(g.rubStart(4)); for (x in 5..11) g.rubTo(x); assertEquals(0, g.rubLeft); assertEquals(2, g.pips); g.rubEnd(); assertEquals(1, g.g[9]); assertEquals(3, g.g[10])
        assertTrue(g.rubStart(9) && g.rubTo(10) && g.rubTo(11)); assertEquals(1, g.bondCount); g.rubEnd()
        g.load("w.t/.../..."); g.press(Act.Shake); assertEquals(1, g.g[0]); assertEquals(2, g.g[2]); assertEquals(0, g.pips); g.pips = 1; g.press(Act.Split); assertTrue(g.riftOn)
    }
}
