// JustStack 전용 규격 (src/Core/Spec.cs 와 같은 규칙). 화면과 관계없는 정수 계산만 쓴다 — 같은 씨앗 → PC 와 같은 결과
package com.namulabs.stacknow.core

import kotlin.math.max
import kotlin.math.min

/** 결: 0 빈칸 1 물결 2 나뭇결 3 돌결 4 온결 5 자갈 */
object Grain { const val NONE = 0; const val WATER = 1; const val WOOD = 2; const val STONE = 3; const val WILD = 4; const val RUBBLE = 5 }

object Spec {
    const val TPS = 240; const val VISIBLE = 22; const val ROWS = 32
    const val BOND = 12; const val COST = 18; const val CAP = 36; const val RIPE = 8; const val EXTRA = 24
    const val RIFT_EVERY = 36; const val RIFT_WARN = 6; const val RIFT_LEN = 12
    const val TILT_ROWS = 6; const val ROOT = 4; const val CRUSH = 2; const val MIRROR = 8
    const val PIP_EVERY = 60; const val PIP_MAX = 3; const val RUB_CELLS = 5; const val RUB_HOLD = 480; const val HAND_RIFT = 8
    const val UP_KICKS = 4; const val LOCK_DELAY = 120; const val LOCK_RESETS = 15

    private val art = arrayOf(
        "##/..", ".../###/...", "#./##", "..../####/..../....", "##/##", ".#./###/...",
        ".##/##./...", "##./.##/...", "##./###/...", ".##/###/...", "#../#../###", "#.#/###/...",
        "..#/###/...", "#../###/...", "...../...../#####/...../.....", "...#/####/..../....", "#.../####/..../....", "##../.###/..../....", "..##/###./..../....",
        ".##/##./.#.", "##./.##/.#.", "###/.#./.#.", "#../##./.##", ".#./###/.#.", "..#./####/..../....", ".#../####/..../....", "##./.#./.##", ".##/.#./##.",
        // <six>
        "....../....../######/....../....../......", "###/###/...", "..../####/##../....", "..../##../####/....",
        "..../####/#.#./....", "..../###./#.##/....", "..../####/#..#/....", "...../#####/#..../...../.....",
        "..../#.##/###./....", "..../#.#./####/....", "...../#..../#####/...../.....", "..../####/.##./....",
        "..../###./.###/....", "...../#####/.#.../...../.....", "...../##.../.####/...../.....", "...../#####/..#../...../.....",
        "...../###../..###/...../.....", "...../#####/...#./...../.....", "..../.###/###./....", "...../.####/##.../...../.....",
        "...../..###/###../...../.....", "###/##./#..", "##./###/#..", "###/#../##.",
        "##./#../###", "####/#.../#.../....", "#../###/##.", "#.#/###/#..",
        "#../###/#.#", "#.../####/#.../....", "#.../#.../####/....", "##./###/.#.",
        "##./##./.##", "##./###/..#", "#.#/###/.#.", "#.../####/.#../....",
        "#.../##../.###/....", "#.../####/..#./....", "#.../###./..##/....", "#.../####/...#/....",
        "####/.#../.#../....", "##../.###/.#../....", "##../.#../.###/....", "##../.###/..#./....",
        "##../.##./..##/....", "####/..#./..#./....", "###./..##/..#./....", ".###/##../#.../....",
        ".#../####/#.../....", "..##/###./#.../....", "..#./####/#.../....", "...#/####/#.../....",
        ".###/##../.#../....", ".#../####/.#../....", ".#../####/..#./....", "..##/###./.#../....",
        "..#./####/.#../....", "..##/###./..#./....", ".###/.#../##../....", "..##/.##./##../....",
        // </six>
    )
    val COUNT = art.size; const val BASE = 12; const val SIX0 = 28; const val SIX_PER = 8
    val box = IntArray(COUNT) { art[it].split('/').size }

    /** 조각 · 회전 → 칸마다 x + y * 8 (y 는 위로) */
    val cells: Array<Array<IntArray>> = Array(COUNT) { s ->
        val rows = art[s].split('/'); val n = rows.size; val first = ArrayList<Int>()
        for (r in 0 until n) for (c in 0 until n) if (rows[r][c] == '#') first.add(c + (n - 1 - r) * 8)
        val a = arrayOfNulls<IntArray>(4); a[0] = first.toIntArray()
        for (q in 1 until 4) a[q] = IntArray(first.size) { val p = a[q - 1]!![it]; (p shr 3) + (n - 1 - (p and 7)) * 8 }
        Array(4) { a[it]!! }
    }
    val wide = IntArray(COUNT) { s -> cells[s][0].let { c -> c.maxOf { it and 7 } + 1 - c.minOf { it and 7 } } }

    /** 가방에 들어가는 조각 (SetKind 순서) */
    val bags = arrayOf(
        IntArray(12) { it }, IntArray(8) { it }, intArrayOf(3, 5, 6, 7, 8, 9, 10, 11), intArrayOf(3, 4, 5, 6, 7, 12, 13), intArrayOf(6, 7, 12, 13, 6, 7, 12, 13),
        intArrayOf(8, 9, 10, 11, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27), IntArray(12) { it },
    )
    val kicks = arrayOf(
        intArrayOf(0, 0), intArrayOf(1, 0), intArrayOf(-1, 0), intArrayOf(0, -1), intArrayOf(1, -1), intArrayOf(-1, -1), intArrayOf(0, 1), intArrayOf(1, 1), intArrayOf(-1, 1),
        intArrayOf(2, 0), intArrayOf(-2, 0), intArrayOf(0, -2), intArrayOf(1, -2), intArrayOf(-1, -2), intArrayOf(0, 2),
    )
    private val fall = intArrayOf(216, 176, 143, 116, 93, 74, 58, 45, 34, 26, 19, 14, 10, 7, 5, 3, 2, 1)
    fun fallTicks(level: Int) = if (level < 1) fall[0] else if (level > fall.size) 0 else fall[level - 1]
    fun lockTicks(level: Int) = if (level <= 20) LOCK_DELAY else max(60, LOCK_DELAY - (level - 20) * 6)
}

/** 씨앗 무작위 (xorshift64*) */
class Rng(seed: Long, raw: Boolean = false) {
    var s: Long = seed
    init { if (!raw) { s = seed * -0x61c8864680b583ebL xor -0x2e4ab5cd2e6d12fdL; if (s == 0L) s = 1; next(100); next(100) } }
    fun next(n: Int): Int { s = s xor (s ushr 12); s = s xor (s shl 25); s = s xor (s ushr 27); return (((s * 0x2545F4914F6CDD1DL) ushr 33) % n).toInt() }
    fun copy() = Rng(s, true)
}

enum class Mode { Endless, Sprint, Timed, Four, Survive, Puzzle, Versus, Practice, Lesson, Quad, Penta, Orders }
enum class Act { Left, Right, Soft, Hard, Cw, Ccw, Flip, Hold, Slot, Water, Wood, Stone, Shake, Split }
enum class Gravity { Normal, Slow, Fast, Instant, None }
enum class SetKind { Full, Small, Big, Four, Zig, Five, Six }

/** 한 판의 모든 규칙. 다시 보기에 그대로 저장 */
data class Config(
    var mode: Mode = Mode.Endless, var seed: Long = 1, var width: Int = 12, var grain: Boolean = true, var rift: Boolean = true, var mirror: Boolean = false, var fade: Boolean = false, var flow: Boolean = false,
    var noHold: Boolean = false, var touch: Boolean = false, var gravity: Gravity = Gravity.Normal, var set: SetKind = SetKind.Full, var previews: Int = 5, var goal: Int = 30, var seconds: Int = 120, var foe: Int = 2, var index: Int = 0,
    var challenge: Boolean = true, var das: Int = 36, var arr: Int = 6, var softArr: Int = 6,
    // 규칙 2: 0.01 ms · 1초에 몇 칸 × 100 (0 = 즉시)
    var rule: Int = 2, var das100: Int = 15000, var move100: Int = 4000, var soft100: Int = 4000,
    // 어시스트로 둔 판인가 (규칙은 같고 기록만 따로)
    var assist: Boolean = false,
) {
    fun key(): String = mode.name + when (mode) { Mode.Sprint -> "$goal"; Mode.Timed -> "$seconds"; Mode.Versus -> "$foe"; Mode.Puzzle -> "$index"; else -> "" } + "|" + variant()
    fun variant(): String {
        val s = StringBuilder("w$width"); if (!grain) s.append("-plain"); if (!rift || !grain) s.append("-norift"); if (mirror) s.append("-mirror"); if (fade) s.append("-fade"); if (flow) s.append("-flow")
        if (noHold) s.append("-nohold"); if (gravity != Gravity.Normal) s.append("-$gravity"); if (set != SetKind.Full) s.append("-$set"); if (previews == 0) s.append("-blind"); if (touch) s.append("-touch"); if (assist) s.append("-assist"); return s.toString()
    }
    val endless get() = mode == Mode.Endless || mode == Mode.Quad || mode == Mode.Penta
    companion object {
        fun setOk(m: Mode, s: SetKind) = when (m) { Mode.Quad -> s == SetKind.Four || s == SetKind.Zig; Mode.Penta -> s == SetKind.Five; else -> true }
        fun of(m: Mode) = Config(mode = m).apply {
            if (m == Mode.Four) { width = 4; grain = false; rift = false }
            if (m == Mode.Quad) set = SetKind.Four; if (m == Mode.Penta) set = SetKind.Five
            if (m == Mode.Practice) { gravity = Gravity.None; rift = false }
        }
    }
}
