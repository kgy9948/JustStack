package com.namulabs.stacknow

import com.namulabs.stacknow.core.*
import org.junit.Assert.*
import org.junit.Test
import java.io.ByteArrayInputStream
import java.io.ByteArrayOutputStream
import java.util.Random

/** 자리 찾기: 엔진을 직접 돌려 얻은 자리와 똑같은지, 고른 자리까지 정말 가는지, 다시 보기가 맞는지 */
class AssistTest {
    private val fams = listOf(SetKind.Full, SetKind.Four, SetKind.Five, SetKind.Six)
    private fun board(g: Game, r: Random, high: Int) { g.g.fill(0); for (x in 0 until g.w) { val h = r.nextInt(high + 1); for (y in 0 until h) if (r.nextInt(100) < 82) g.put(x, y, 1 + r.nextInt(3), 0) }; for (y in 0 until high) if ((0 until g.w).all { g.g[g.at(it, y)] != 0 }) g.g[g.at(r.nextInt(g.w), y)] = 0; g.findBonds() }
    private fun cells(g: Game, y: Int): List<Int> = Spec.cells[g.cur.shape][g.r].map { g.at(g.x + (it and 7), y + (it shr 3)) }.sorted()

    /** 엔진 자체를 눌러 가며 갈 수 있는 곳을 모두 (느리지만 틀릴 수 없는 답) */
    private fun brute(g0: Game): Set<List<Int>> {
        val out = HashSet<List<Int>>(); val seen = HashSet<Long>(); val q = ArrayDeque<Game>(); g0.cfg.soft100 = 24000; q.add(g0.copy())
        while (q.isNotEmpty()) {
            val g = q.removeFirst(); val k = ((((g.x + 9L) * 64 + g.y + 9) * 4 + g.r) * 8 + g.upKicks) * 2 + (if (g.facing > 0) 1 else 0); if (!seen.add(k)) continue; out.add(cells(g, g.ghostY()))
            for (a in arrayOf(Act.Left, Act.Right, Act.Cw, Act.Ccw, Act.Flip)) { val n = g.copy(); val x = n.x; n.press(a); n.release(a); if ((a == Act.Left || a == Act.Right) && n.x == x) continue; q.add(n) }
            if (g.ghostY() < g.y) { val n = g.copy(); n.press(Act.Soft); n.step(); n.release(Act.Soft); q.add(n) }
        }
        return out
    }
    @Test fun sameAsEngine() {
        val r = Random(11); val a = Assist(); var total = 0; var tucks = 0
        for (t in 0 until 44) {
            val c = Config(mode = Mode.Practice, gravity = Gravity.None, seed = t + 1L, set = fams[t % 4], width = listOf(12, 8, 16, 12, 4)[t % 5].let { if (it == 4 && t % 4 > 1) 8 else it }, rift = false); val s = Session(c); val g = s.me; board(g, r, 3 + r.nextInt(7)); g.setPiece(Piece(Spec.bags[c.set.ordinal].let { it[r.nextInt(it.size)] }.let { if (c.set == SetKind.Six && t % 2 == 0) Spec.SIX0 + r.nextInt(60) else it }, 1)); if (g.phase != Phase.Play) continue
            repeat(r.nextInt(5)) { g.press(Act.Left); g.release(Act.Left) }; val want = brute(g); val l = a.find(g); val got = l.map { it.cells.toList() }.toSet(); assertEquals("겹치는 자리 없음", l.size, got.size); assertEquals("판 $t ${c.set} 너비 ${c.width}", want, got); total += l.size; tucks += l.count { it.tuck }
        }
        assertTrue("자리 $total 끼우기 $tucks", total > 800 && tucks > 40)
    }
    /** 모든 자리로 실제로 보내 봄: 낙하 빠르기마다 */
    @Test fun goesThere() {
        val r = Random(5); var n = 0
        for (t in 0 until 36) {
            val grav = Gravity.entries[t % 5]; val c = Config(mode = Mode.Endless, gravity = grav, seed = t + 7L, set = fams[t / 5 % 4], width = if (t % 3 == 0) 8 else 12, das100 = 13000, move100 = 4000, soft100 = if (t % 2 == 0) 0 else 4000); val s0 = Session(c); board(s0.me, r, 3 + r.nextInt(6)); s0.me.level = if (t % 4 == 3) 17 else 3; repeat(r.nextInt(30)) { s0.me.step() }; if (s0.me.phase != Phase.Play || !s0.me.hasPiece) continue
            for (p in Assist().find(s0.me)) {
                val s = Session(c); s.me = s0.me.copy(); val run = AssistRun(s); var hit: List<Int>? = null; s.onInput = { if (it.code == Act.Hard.ordinal or 0x80) hit = cells(s.me, s.me.ghostY()) }; val sf = c.soft100; run.go(p); var k = 0; while (run.busy && k++ < 400) { s.step(); run.pump() }
                assertEquals("판 $t $grav 끼우기 ${p.tuck}", p.cells.toList(), hit); assertEquals("속도 되돌림", sf, c.soft100); assertFalse(s.me.held(Act.Soft)); c.assist = false; n++
            }
        }
        assertTrue("$n", n > 500)
    }
    /** 처음부터 끝까지 어시스트로만 둔 판: 다시 보기 파일로 저장했다 열어도 같은 결과 · 기록 이름은 따로 */
    @Test fun wholeGamesReplay() {
        for ((i, m) in listOf(Mode.Endless, Mode.Sprint, Mode.Timed, Mode.Four, Mode.Survive, Mode.Versus, Mode.Endless, Mode.Endless).withIndex()) {
            val c = Config.of(m); c.set = fams[i % 4]; c.seed = 100L + i; c.touch = i % 2 == 0; c.seconds = 40; c.goal = 10; if (i == 6) c.gravity = Gravity.Instant; if (i == 7) { c.width = 16; c.mirror = true; c.flow = true }
            val s = Session(c); val run = AssistRun(s); val a = Assist(); val r = Random(i.toLong()); var wait = 0
            while (!s.ended && s.me.tick < 240 * 60) { if (!run.busy && s.me.phase == Phase.Play && s.me.hasPiece && --wait < 0) { val l = a.find(s.me); if (l.isNotEmpty()) run.go(if (r.nextInt(4) == 0) l[r.nextInt(l.size)] else a.suggest(s.me, l, 1)[0]); wait = 10 + r.nextInt(40) }; run.pump(); s.step(); s.me.events.clear() }
            if (!s.ended) s.giveUp(); assertTrue("$m 조각 ${s.me.pieces}", s.me.pieces > 3); assertTrue(s.cfg.key().endsWith("-assist")); val b = ByteArrayOutputStream(); Replay.from(s).save(b); val q = Replay.load(ByteArrayInputStream(b.toByteArray())); assertTrue(q.cfg.assist); assertTrue("$m 다시 보기", Player(q).matches())
        }
        val s = Session(Config(seed = 3)); s.tap(Act.Hard); val b = ByteArrayOutputStream(); Replay.from(s).save(b); val raw = java.util.zip.GZIPInputStream(ByteArrayInputStream(b.toByteArray())).readBytes(); assertEquals("손으로 둔 판은 1.3.0 도 여는 형식 그대로", 2, raw[5].toInt()); assertFalse(s.cfg.key().contains("assist"))
    }
    /** 짚은 곳에 사람이 바라는 자리가 나오는지 */
    @Test fun picksWhatYouMean() {
        val a = Assist(); fun game(art: String, p: Piece): Game { val g = Session(Config(mode = Mode.Practice, gravity = Gravity.None, rift = false, seed = 1)).me; g.load(art); g.setPiece(p); return g }
        // 오른쪽 끝 세로 구멍: 그 열을 어디서 짚든 막대가 세로로
        var g = game("wwwttsswwtt./wwwttsswwtt./wwwttsswwtt./wwwttsswwtt.", Piece(3, 1)); var l = a.find(g); for (y in listOf(.5, 2.5, 8.5, 18.0)) { val p = a.pick(g, l, 11.4, y)[0]; assertEquals("높이 $y", listOf(11, 23, 35, 47), p.cells.toList()); assertEquals(8, p.half) }
        // 지붕 밑 빈칸을 짚으면 끼워 넣음
        g = game("wwww......../wwww......../........tttt/ttttttt.tttt".replace("........tttt", "...wwwwwtttt"), Piece(2, 1)); l = a.find(g); val t = a.pick(g, l, 1.5, 1.5)[0]; assertTrue(t.cells.toList().toString(), t.has(g.at(1, 1)) || t.cells.any { it % 12 <= 2 })
        // 빈 판 가운데를 짚으면 조각 가운데가 손가락 근처로
        g = game("............", Piece(5, 1)); l = a.find(g); for (x in 1..10) { val p = a.pick(g, l, x + .5, 10.0)[0]; assertTrue("열 $x ${p.cells.toList()}", kotlin.math.abs(p.cells.map { it % 12 + .5 }.average() - x - .5) <= 1.3); assertTrue(p.cells.any { it % 12 == x }) }
        // 다시 누르면 다른 자리 · 방향을 정하면 그 방향만
        val alt = a.pick(g, l, 5.5, 0.5); assertTrue(alt.size >= 3); assertEquals(alt.size, alt.map { it.cells.toList() }.toSet().size); for (r in 0..3) for (p in a.pick(g, l, 5.5, .5, Assist.form(5, r))) assertEquals(Assist.form(5, r), Assist.form(5, p.r))
        // 미리 보여 주는 자리는 서로 겹치지 않음
        for (n in 1..5) { val q = a.suggest(g, l, n); assertEquals(n, q.size); assertEquals(q.sumOf { it.cells.size }, q.flatMap { it.cells.toList() }.toSet().size) }
        val t0 = System.nanoTime(); repeat(200) { a.find(g) }; println("find " + (System.nanoTime() - t0) / 200 / 1000 + " us")
    }
}
