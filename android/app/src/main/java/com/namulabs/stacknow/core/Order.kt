// 주문 (src/Core/Order.cs 를 그대로 옮김 — 한쪽을 고치면 다른 쪽도)
package com.namulabs.stacknow.core

import kotlin.math.max
import kotlin.math.min

/** 결 모으기 · 한꺼번에 녹이기 · 울림 · 한꺼번에 몇 줄 · 이어 지우기 */
enum class Ask { Grain, Melt, Echo, Lines, Streak }
data class Order(@JvmField var t: Ask, @JvmField var grain: Int = 0, @JvmField var need: Int = 1, @JvmField var got: Int = 0, @JvmField var left: Int = 0, @JvmField var total: Int = 0, @JvmField var pay: Int = 0)

class OrderBook private constructor(private val w: Int, @JvmField var rng: Rng) {
    companion object { const val MISS_ROWS = 2; const val GIFT = 6; private val KINDS = Ask.entries }
    lateinit var now: Array<Order>; @JvmField var done = 0; @JvmField var missed = 0; private var made = 0
    constructor(seed: Long, width: Int) : this(width, Rng(seed xor 0x0DE5L)) { val a = make(-1); now = arrayOf(a, make(a.t.ordinal)) }
    fun copy() = OrderBook(w, rng.copy()).also { it.now = arrayOf(now[0].copy(), now[1].copy()); it.done = done; it.missed = missed; it.made = made }

    private fun make(other: Int): Order {
        val n = made++; val t = min(6, done / 3); var k = if (n == 0) Ask.Grain.ordinal else if (n == 1) Ask.Lines.ordinal else rng.next(5); if (k == other) k = (k + 1 + rng.next(4)) % 5
        val o = Order(KINDS[k]); val left: Int
        when (o.t) {
            Ask.Grain -> { o.grain = 1 + rng.next(3); o.need = 16 + 3 * t; left = 20 + t; o.pay = 600 + 75 * t }
            Ask.Melt -> { o.need = 6 + 2 * t; left = 30 + t; o.pay = 900 + 150 * t }
            Ask.Echo -> { o.need = 1; left = 44 - t; o.pay = 1800 }
            Ask.Lines -> { o.need = if (t < 2) 2 else if (t < 5) 3 else 4; left = 14 + o.need * 7; o.pay = 400 * o.need }
            Ask.Streak -> { o.need = if (t < 4) 2 else 3; left = 14 + o.need * 7; o.pay = 450 * o.need }
        }
        o.total = left * w / 12; o.left = o.total; return o
    }
    /** 조각 하나를 놓고 난 뒤. 돌려주는 값 = 이번에 마친(1 · 2) · 놓친(4 · 8) 자리 */
    fun turn(half: Int, melt: Int, wave: Int, grain: IntArray, count: Boolean): Int {
        var r = 0
        for (i in 0..1) {
            val o = now[i]
            when (o.t) { Ask.Grain -> o.got += grain[o.grain] + grain[4]; Ask.Melt -> o.got = max(o.got, melt); Ask.Echo -> if (wave >= 2) o.got++; Ask.Lines -> o.got = max(o.got, half / 2); Ask.Streak -> if (count) o.got = if (half > 0) o.got + 1 else 0 }
            if (o.got >= o.need) { o.got = o.need; r = r or (1 shl i) } else if (count && --o.left <= 0) r = r or (4 shl i)
        }
        return r
    }
    fun worth(i: Int) = (now[i].pay + now[i].left * 20) * (20 + min(done, 20)) / 20
    fun next(i: Int) { now[i] = make(now[1 - i].t.ordinal) }
}
