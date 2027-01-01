// 오늘의 판 · 도전장 (src/Core/Daily.cs 를 그대로 옮김). 날짜나 짧은 글만으로 어느 기기에서나 같은 규칙 · 같은 조각 차례가 나온다
package com.namulabs.stacknow.core

import java.time.LocalDate
import java.time.temporal.ChronoUnit

object Daily {
    private val week = listOf(Mode.Timed, Mode.Orders, Mode.Sprint, Mode.Survive, Mode.Four, Mode.Timed, Mode.Orders)
    fun day(d: LocalDate = LocalDate.now()) = d.year * 10000 + d.monthValue * 100 + d.dayOfMonth
    fun date(day: Int): LocalDate = LocalDate.of(day / 10000, day / 100 % 100, day % 100)
    fun of(day: Int): Config {
        val n = ChronoUnit.DAYS.between(LocalDate.of(2024, 1, 1), date(day)).toInt(); val at = Math.floorMod(n, 7); val w = week.toMutableList(); var r = Rng((n - at + 100000) * 31L); for (i in 6 downTo 1) { val j = r.next(i + 1); val t = w[i]; w[i] = w[j]; w[j] = t }
        r = Rng(day * 7919L); val c = Config.of(w[at]); c.seconds = 120; c.goal = 30; c.previews = 5
        val s = r.next(8); c.set = if (s < 4) SetKind.Full else if (s < 6) SetKind.Four else if (s == 6) SetKind.Five else SetKind.Six; val x = r.next(8)
        if (c.mode != Mode.Four) when (x) { 1 -> c.width = 8; 2 -> c.width = 16; 3 -> c.flow = true; 4 -> c.rift = false }; if (x == 5) c.mirror = true; if (x == 6) c.noHold = true
        c.seed = r.s; return c
    }
}

/** 도전장: 규칙 · 조각 차례 · 이길 값을 담은 짧은 글 (JS1-…) */
class Ticket(val cfg: Config, val value: Long) {
    companion object {
        private const val ABC = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"; private val modes = listOf(Mode.Endless, Mode.Sprint, Mode.Timed, Mode.Four, Mode.Survive, Mode.Orders); private val FIND = Regex("JS1((?:[- ]?[0-9A-Z]){36})(?![0-9A-Z])")
        fun can(c: Config) = c.mode in modes && (c.mode != Mode.Four || c.challenge) && c.rule >= 2
        private fun sum(b: IntArray, n: Int): Int { var a = 1; var s = 0; for (i in 0 until n) { a = (a + b[i]) % 251; s = (s + a) % 251 }; return (s shl 8) or a }
        fun make(c: Config, value: Long): String {
            fun f(v: Boolean, k: Int) = if (v) k else 0
            val b = IntArray(22); b[0] = modes.indexOf(c.mode); b[1] = c.set.ordinal; b[2] = c.width; b[3] = f(c.grain, 1) or f(c.rift, 2) or f(c.mirror, 4) or f(c.fade, 8) or f(c.flow, 16) or f(c.noHold, 32) or f(c.assist, 64) or f(c.touch, 128)
            b[4] = c.gravity.ordinal or (c.previews shl 4); b[5] = c.goal and 255; b[6] = c.seconds and 255; b[7] = c.seconds shr 8 and 255; for (i in 0 until 8) b[8 + i] = (c.seed ushr i * 8).toInt() and 255; val v = value.coerceIn(0, 0xffffffffL); for (i in 0 until 4) b[16 + i] = (v shr i * 8).toInt() and 255
            val s = sum(b, 20); b[20] = s and 255; b[21] = s shr 8; val t = StringBuilder("JS1"); var bits = 0; var n = 0; var k = 0; for (q in b) { bits = (bits shl 8) or q; n += 8; while (n >= 5) { n -= 5; if (k++ % 6 == 0) t.append('-'); t.append(ABC[bits shr n and 31]); bits = bits and (1 shl n) - 1 } }; if (n > 0) t.append(ABC[bits shl (5 - n) and 31]); return t.toString()
        }
        /** 글 속에서 도전장을 찾아 읽음. 없거나 잘못 옮겨 적었거나 있을 수 없는 규칙이면 null */
        fun read(text: String?): Ticket? {
            if (text == null || text.length > 20000) return null; val m = FIND.find(text.uppercase(java.util.Locale.ROOT)) ?: return null; val b = IntArray(22); var bits = 0; var n = 0; var k = 0
            for (ch in m.groupValues[1]) { if (ch == '-' || ch == ' ') continue; val q = ABC.indexOf(if (ch == 'O') '0' else if (ch == 'I' || ch == 'L') '1' else ch); if (q < 0) return null; bits = (bits shl 5) or q; n += 5; if (n >= 8) { n -= 8; if (k < 22) b[k++] = bits shr n and 255; bits = bits and (1 shl n) - 1 } }
            if (k != 22 || (b[20] or (b[21] shl 8)) != sum(b, 20) || b[0] >= modes.size || b[1] > SetKind.Six.ordinal || b[4] and 15 > 3 || b[4] shr 4 > 6) return null; val mode = modes[b[0]]; val f = b[3]; fun h(x: Int) = f and x != 0
            var seed = 0L; for (i in 0 until 8) seed = seed or (b[8 + i].toLong() shl i * 8)
            val c = Config.of(mode); c.set = SetKind.entries[b[1]]; c.width = b[2]; c.grain = h(1); c.rift = h(2); c.mirror = h(4); c.fade = h(8); c.flow = h(16); c.noHold = h(32); c.assist = h(64); c.touch = h(128); c.gravity = Gravity.entries[b[4] and 15]; c.previews = b[4] shr 4; c.goal = b[5]; c.seconds = b[6] or (b[7] shl 8); c.seed = seed
            if (if (mode == Mode.Four) c.width != 4 || c.grain else c.width != 8 && c.width != 12 && c.width != 16) return null; if (c.goal !in 1..200 || c.seconds !in 10..3600 || mode == Mode.Orders && !c.grain) return null
            var v = 0L; for (i in 0 until 4) v = v or (b[16 + i].toLong() shl i * 8); return Ticket(c, v)
        }
    }
}
