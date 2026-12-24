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
