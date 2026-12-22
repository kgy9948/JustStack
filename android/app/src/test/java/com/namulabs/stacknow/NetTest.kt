package com.namulabs.stacknow

import com.namulabs.stacknow.core.*
import org.junit.Assert.*
import org.junit.Assume.assumeTrue
import org.junit.Test
import java.net.InetSocketAddress
import kotlin.concurrent.thread

/** 폰 엔진끼리, 그리고 PC 엔진(StackNow.Tests.exe nethost, SN_PCHOST=포트)과 소켓으로 붙어 끝까지 같은 판인지 */
class NetTest {
    private fun play(l: NetLink, skill: Int, games: Int): List<String> {
        val o = ArrayList<String>(); val m = NetMatch(l); var next = false; val my = Config(das100 = 8765, move100 = 4321, soft100 = 5432)
        for (k in 0 until games) {
            if (l.host) m.open(Config(mode = Mode.Versus, foe = 0, seed = k * 91L + 3, set = SetKind.entries[intArrayOf(0, 3, 6)[k % 3]]), my) else { var w = 0; while (!next && !m.pump(my) && w++ < 5000) { l.flush(); Thread.sleep(2) }; next = false }
            val s = m.s!!; val b = Bot(skill, k.toLong()).apply { pace = if (skill > 3) 40 else 90 }; var n = 0
            // 컴퓨터가 두는 입력도 기록 · 전송되게 세션을 거침
            b.press = { a, d -> if (d) s.press(a) else s.release(a) }
            while (s.winner == 0 && n++ < 4000) { for (i in 0 until 160) if (!s.ended) { b.step(s.me); s.step(); s.me.events.clear() }; m.pump(my); s.foe!!.events.clear(); l.flush(); Thread.sleep(1); if (s.me.tick > 240 * 40 && !s.ended && !l.host) s.giveUp() }
            var i = 0; while (i++ < 500 && m.same == null) { if (s.winner != 0 && s.me.phase < Phase.Over) { l.hash(s.me.hash()); break }; m.pump(my); l.flush(); Thread.sleep(2) }
            o.add("승자 ${s.winner} 같음 ${m.same}"); m.ready(); i = 0; while (i++ < 15000 && !m.foeReady && !next && l.alive) { next = m.pump(my); l.flush(); Thread.sleep(2) }
        }
        Thread.sleep(100); return o
    }
    @Test fun phoneToPhone() {
        val h = NetHost("방", SetKind.Six, 0, true); val f = NetFinder(true); var i = 0; while (i++ < 400 && f.rooms.none { it.at.port == h.port }) Thread.sleep(10); assertTrue("방 찾기 ${h.error} ${f.rooms.map { it.name + it.at }}", f.rooms.any { it.at.port == h.port && it.name == "방" && it.set == SetKind.Six }); var b = listOf<String>()
        val t = thread { val l = NetLink.join(InetSocketAddress("127.0.0.1", h.port), "손님"); b = play(l, 2, 2); l.close() }; i = 0; while (i++ < 500 && h.link == null) Thread.sleep(10); val a = play(h.link!!, 4, 2); t.join(20000); println("$a $b"); check(a, b); h.close(); f.close()
    }
    private fun check(a: List<String>, b: List<String>) { assertFalse("$a $b", (a + b).any { "false" in it }); assertTrue((a + b).any { "true" in it }); for (i in a.indices) assertTrue("$a $b", (a[i][3] == '1' && b[i][3] == '2') || (a[i][3] == '2' && b[i][3] == '1') || (a[i][3] == '3' && b[i][3] == '3')) }
    @Test fun phoneToPc() {
        val exe = System.getenv("SN_PCEXE") ?: ""; assumeTrue(exe.isNotEmpty()); val port = 47911; val p = ProcessBuilder(exe, "nethost", "$port").redirectErrorStream(true).start(); val out = p.inputStream.bufferedReader(); assertTrue(out.readLine().startsWith("port $port"))
        val l = NetLink.join(InetSocketAddress("127.0.0.1", port), "폰"); assertEquals("PC", l.peer); val b = play(l, 2, 3); l.close(); val a = out.readLine(); println("PC: $a\n폰: $b"); assertFalse(a.contains("같음 False")); assertTrue(a.contains("같음 True") || b.any { "true" in it }); check(a.split(" / ").map { it.replace("True", "true") }, b)
    }
}
