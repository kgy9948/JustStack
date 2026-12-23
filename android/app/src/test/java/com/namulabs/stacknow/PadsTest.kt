package com.namulabs.stacknow

import com.namulabs.stacknow.core.Act
import org.junit.Assert.*
import org.junit.Test
import java.util.Random

/** 단추 상태: 두 엄지 · 미끄러뜨리기 · 아주 빠른 번갈아 누르기에도 눌린 채 남거나 두 번 눌리지 않음 */
class PadsTest {
    private val area = Box(8f, 40f, 395f, 800f); private val pads = Pads.base(1, area, 0f, 1f, false, false, false, false); private fun b(id: String) = pads.first { it.id == id }
    @Test fun neverSticks() {
        val r = Random(4); val down = HashSet<Act>(); val k = PadKeys({ assertTrue("$it 두 번 누름", down.add(it)) }, { assertTrue("$it 안 눌린 것을 뗌", down.remove(it)) }); val on = HashSet<Int>()
        repeat(20000) { val id = r.nextInt(4); when (r.nextInt(4)) { 0 -> { k.down(id, pads[r.nextInt(pads.size)]); on.add(id) }; 1 -> { k.up(id); on.remove(id) }; else -> k.move(id, r.nextFloat() * 400, 640 + r.nextFloat() * 220, pads) }; if (on.isEmpty()) assertTrue("모두 뗐는데 남음 $down", down.isEmpty()) }; k.clear(); assertTrue(down.isEmpty())
    }
    @Test fun slidesOnlyBetweenMoves() {
        val log = ArrayList<String>(); val k = PadKeys({ log.add("+$it") }, { log.add("-$it") }); val l = b("left"); val r = b("right"); val c = b("cw"); k.down(0, l); k.move(0, r.cx, r.cy, pads); assertEquals(listOf("+Left", "-Left", "+Right"), log); k.move(0, c.cx, c.cy, pads); assertEquals("회전 단추로는 옮겨 타지 않음", "-Right", log.last()); k.move(0, l.cx, l.cy, pads); assertEquals("+Left", log.last()); k.up(0); log.clear()
        k.down(1, c); k.move(1, b("hard").cx, b("hard").cy, pads); k.up(1); assertEquals("바로 내리기는 미끄러져서 눌리지 않음", listOf("+Cw", "-Cw"), log)
    }
    @Test fun layoutRoundTrip() { val m = mapOf("left" to Pads.Spot(.2f, .3f, 1.25f)); assertEquals(Pads.write(m), Pads.write(Pads.read(Pads.write(m)))); assertTrue(Pads.read("left=a,b;x;=1,2,3,4;cw=NaN,1,1").isEmpty()) }
}
