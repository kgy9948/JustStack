// 상점에서 고르는 꾸밈: 움직이는 배경 · 판 테두리 · 내려놓기 자취 · 숫자 모양 · 화면 단추 · 칭호 배지 (PC 판 src/Style.cs 와 같은 그림)
package com.namulabs.stacknow

import com.namulabs.stacknow.core.Act
import kotlin.math.*

object Deco {
    private fun rnd(i: Int, n: Int): Float { var v = i * 374761393 + n * 668265263; v = (v xor (v ushr 13)) * 1274126177; return ((v xor (v ushr 16)) and 0xFFFF) / 65536f }
    fun gold(k: Skin) = (if (k.dark) 0xF0C95C else 0x96690C) or (0xFF shl 24)
    fun mod(a: Float, b: Float): Float { val r = a % b; return if (r < 0) r + b else r }

    // ═══════════ 움직이는 배경 (t = 초. 흔들림 줄이기를 켜면 멈춘 그림) ═══════════
    fun back(g: Gfx, k: Skin, st: Int, t: Float, x: Float, y: Float, w: Float, h: Float) {
        val e = k.edge; val a = if (k.dark) .55f else .75f; val z = min(1f, w / 360f + .25f)
        when (st) {
            10 -> for (i in 0 until 46) { val tw = .35f + .65f * abs(sin(t * (.35f + rnd(i, 3) * .5f) + i)); val r = (if (i % 9 == 0) 1.9f else 1.1f) * z; val sx = x + rnd(i, 1) * w; val sy = y + rnd(i, 2) * h; g.dot(sx, sy, r, alpha(k.sub, .55f * tw)); if (i % 9 == 0) { g.line(sx - r * 3, sy, sx + r * 3, sy, alpha(k.sub, .30f * tw), .8f); g.line(sx, sy - r * 3, sx, sy + r * 3, alpha(k.sub, .30f * tw), .8f) } }
            11 -> for (i in 0 until 34) { val sp = 12 + rnd(i, 4) * 16; val sy = y + mod(rnd(i, 2) * h + t * sp, h); val sx = x + rnd(i, 1) * w + sin(t * .6f + i) * 9; g.dot(sx, sy, (1.6f + rnd(i, 5) * 2.6f) * z, alpha(if (k.dark) k.text else e, if (k.dark) .22f else .85f)) }
            12 -> for (i in 0 until 16) { val sp = 14 + rnd(i, 4) * 12; val q = t * (.7f + rnd(i, 5) * .5f) + i * 2; val sx = x + rnd(i, 1) * w + sin(q) * 22; val sy = y + mod(rnd(i, 2) * h + t * sp, h); leaf(g, sx, sy, 7f * z + 2, sin(q * 1.3f) * 1.1f + i, alpha(if (i % 3 == 0) k.grain[2] else e, if (i % 3 == 0) .30f else a)) }
            13 -> for (i in 0 until 14) { val sx = x + rnd(i, 1) * w + sin(t * .31f + i * 1.7f) * 26; val sy = y + (.25f + rnd(i, 2) * .72f) * h + cos(t * .27f + i * 2.1f) * 20; val on = max(0f, sin(t * .9f + i * 2.4f)); val c = if (k.dark) 0xFFE9E27A.toInt() else k.accent; g.dot(sx, sy, 7f * z, alpha(c, .10f * on)); g.dot(sx, sy, 2.1f * z, alpha(c, .15f + .55f * on)) }
            14 -> for (i in 0 until 20) { val sp = 10 + rnd(i, 4) * 18; val r = (3 + rnd(i, 5) * 10) * z; val sy = y + h + r - mod(rnd(i, 2) * h + t * sp, h + r * 2); val sx = x + rnd(i, 1) * w + sin(t * .8f + i) * 6; g.ring(sx, sy, r, alpha(e, a), 1.2f); g.dot(sx - r * .35f, sy - r * .35f, max(.8f, r * .16f), alpha(e, a)) }
            15 -> for (i in 0 until 9) { var px = 0f; var py = 0f; val n = 14; for (j in 0..n) { val u = j / n.toFloat(); val sx = x + u * w; val sy = y + h * (.16f + i * .105f) + sin(u * 5.2f + i * .55f + t * .10f) * h * .045f + sin(u * 11f - i * .8f) * h * .014f; if (j > 0) g.line(px, py, sx, sy, alpha(e, if (i % 3 == 0) a else a * .55f), if (i % 3 == 0) 1.5f else 1f); px = sx; py = sy } }
            16 -> { val r = 24f * z + 4; val dx = r * 1.732f; val dy = r * 1.5f; val on = (t * .8f).toInt(); val cols = (w / dx).toInt() + 1; val rows = (h / dy).toInt() + 1; for (j in 0..rows) for (i in 0..cols) { val cx = x + i * dx + (if (j % 2 == 1) dx / 2 else 0f); val cy = y + j * dy; g.line(cx, cy - r, cx + dx / 2, cy - r / 2, alpha(e, a * .5f), 1f); g.line(cx + dx / 2, cy - r / 2, cx + dx / 2, cy + r / 2, alpha(e, a * .5f), 1f); g.line(cx, cy - r, cx - dx / 2, cy - r / 2, alpha(e, a * .5f), 1f); if ((i * 7 + j * 13 + on) % 23 == 0) g.dot(cx, cy, r * .5f, alpha(e, a * .30f * abs(sin(t * .8f * 3.1416f)))) } }
            17 -> { for (i in 0 until 20) g.dot(x + rnd(i, 1) * w, y + rnd(i, 2) * h * .8f, 1.1f, alpha(k.sub, .35f)); for (i in 0 until 3) { val q = mod(t * .16f + i * .37f, 1f); if (q > .28f) continue; val u = q / .28f; val sx = x + w * (.25f + rnd(i + (t * .16f + i * .37f).toInt() * 5, 7) * .75f) - u * w * .5f; val sy = y + h * .45f * rnd(i + (t * .16f + i * .37f).toInt() * 5, 8) + u * h * .22f; val f = (1 - u) * min(1f, u * 6); for (j in 0 until 4) g.line(sx + j * 16f * z, sy - j * 7f * z, sx + (j + 1) * 16f * z, sy - (j + 1) * 7f * z, alpha(k.accent, f * (.6f - j * .14f)), 2.2f - j * .4f) } }
            18 -> { val s = 46f * z + 6; val cols = (w / s).toInt() + 1; val rows = (h / s).toInt() + 1; for (j in 0..rows) for (i in 0..cols) { val n = ((i * 31 + j * 17) and 0xFFFF) % 7; val sx = x + i * s; val sy = y + j * s; if (n < 3) g.rect(sx, sy, s, s, alpha(e, (if (k.dark) .13f else .22f) + .04f * sin(t * .5f + i + j * 2))); if (n == 3) g.line(sx, sy, sx + s, sy + s, alpha(e, a * .4f), 1f); if (n == 4) g.line(sx + s, sy, sx, sy + s, alpha(e, a * .4f), 1f) } }
            19 -> for (i in 0 until 5) { val c = k.grain[1 + i % 3]; var px = 0f; var p0 = 0f; val n = 16; for (j in 0..n) { val u = j / n.toFloat(); val sx = x + u * w; val sy = y + h * (.10f + i * .055f) + sin(u * 4.4f + t * .22f + i * .8f) * h * .05f + sin(u * 9f - t * .13f) * h * .015f; if (j > 0) { val q = .5f + .5f * sin(u * 7 + t * .35f + i); g.line(px, p0, sx, sy, alpha(c, (if (k.dark) .10f else .13f) + .07f * q), 13f * z); g.line(px, p0, sx, sy, alpha(c, .16f + .10f * q), 2f) }; px = sx; p0 = sy } }
            20 -> for (i in 0 until 9) { val sp = 7 + rnd(i, 4) * 9; val s = (9 + rnd(i, 5) * 9) * z; val sy = y + h + s * 2 - mod(rnd(i, 2) * h + t * sp, h + s * 4); val sx = x + rnd(i, 1) * w + sin(t * .35f + i * 2) * 14; val f = .75f + .25f * sin(t * 2.2f + i * 3); g.dot(sx, sy, s * 1.7f, alpha(k.grain[2], .05f * f)); g.round(sx - s / 2, sy - s * .7f, s, s * 1.25f, s * .3f, alpha(k.grain[2], .24f * f)); g.rect(sx - s * .28f, sy + s * .5f, s * .56f, 1.6f, alpha(k.grain[2], .5f)) }
        }
    }
    private fun leaf(g: Gfx, x: Float, y: Float, s: Float, r: Float, c: Int) { val dx = cos(r) * s; val dy = sin(r) * s; g.line(x - dx, y - dy, x + dx, y + dy, c, s * .55f); g.line(x + dx, y + dy, x + dx * 1.7f, y + dy * 1.7f, c, 1.2f) }

    // ═══════════ 판 테두리: 왼 · 오른 · 바닥 세 토막. w = 처음 두께, u = 한 칸 ═══════════
    fun frame(g: Gfx, k: Skin, st: Int, l: Float, r: Float, top: Float, b: Float, w: Float, u: Float, rim: Int, hot: Float, t: Float) {
        val h = b - top; val c = if (hot > 0) mix(rim, k.bad, .3f) else rim
        fun box(q: Int, z: Float, in0: Float) { val i = in0; g.round(l - i - z, top - 5, z, h + 5 + i + z, z / 2, q); g.round(r + i, top - 5, z, h + 5 + i + z, z / 2, q); g.rect(l - i - z / 2, b + i, r - l + i * 2 + z, z, q) }
        when (st) {
            1 -> { box(c, w * .45f, 0f); box(c, w * .45f, w * .85f) }
            2 -> { box(alpha(c, .55f), w * .4f, 0f); val n = u * 1.5f; val z = w * 1.05f; for (s in 0..1) { val x = if (s == 0) l - z else r; g.rect(x, b - n, z, n + z, c); g.rect(if (s == 0) l - z else r - n, b, n + z, z, c); g.rect(x, top - 5, z, n, c); g.rect(if (s == 0) l - z - n * .35f else r, top - 5, n * .35f + z, z, c) } }
            3 -> { val z = w * 1.7f; val q = if (k.dark) 0xFF6E4A2C.toInt() else 0xFFB98A56.toInt(); val d = if (k.dark) 0xFF4C311B.toInt() else 0xFF8C6236.toInt(); box(q, z, 0f); for (s in 0..1) { val x = if (s == 0) l - z else r; g.line(x + z * .34f, top + 4, x + z * .34f, b, alpha(d, .7f), 1f); g.line(x + z * .70f, top + u, x + z * .70f, b - u, alpha(d, .5f), 1f); var y = top + u * 2; while (y < b) { g.dot(x + z / 2, y, z * .16f, d); y += u * 6 } }; g.line(l, b + z * .5f, r, b + z * .5f, alpha(d, .6f), 1f); if (hot > 0) box(alpha(k.bad, .5f * hot), 1.5f, 0f) }
            4 -> { val q = if (hot > 0) k.bad else k.accent; val f = .82f + .18f * sin(t * 2.4f); box(alpha(q, .16f * f), w * 2.2f, 0f); box(alpha(q, .34f * f), w * 1.2f, w * .3f); box(mix(q, k.text, .35f), w * .45f, w * .65f) }
            5 -> { val z = w * 1.8f; val q = if (k.dark) 0xFF7C4433.toInt() else 0xFFC27A62.toInt(); val m = mix(q, k.bg, .72f); box(m, z, 0f); val bh = u * .62f; for (s in 0..1) { val x = if (s == 0) l - z else r; var y = b; var i = 0; while (y - bh > top - 5) { y -= bh; if (i % 2 == 0) g.round(x + .5f, y + .8f, z - 1, bh - 1.6f, 1f, q) else { g.round(x + .5f, y + .8f, z * .45f - 1, bh - 1.6f, 1f, q); g.round(x + z * .45f + .6f, y + .8f, z * .55f - 1.2f, bh - 1.6f, 1f, q) }; i++ } }; var x = l - z; val bw = u * 1.2f; while (x < r + z - 1) { g.round(x + .6f, b + .8f, min(bw, r + z - x) - 1.2f, z - 1.6f, 1f, q); x += bw }; if (hot > 0) box(alpha(k.bad, .5f * hot), 1.5f, 0f) }
            6 -> { val z = w * 1.3f; val q = if (k.dark) 0xFFB99B6B.toInt() else 0xFFA9824A.toInt(); val d = mix(q, k.bg, .5f); box(d, z, 0f); val n = z * 1.15f; for (s in 0..1) { val x = if (s == 0) l - z else r; var y = top - 4; while (y < b) { g.line(x, y + n, x + z, y, q, z * .5f); y += n } }; var x = l - z; while (x < r + z) { g.line(x, b + z, x + n, b, q, z * .5f); x += n }; if (hot > 0) box(alpha(k.bad, .5f * hot), 1.5f, 0f) }
            7 -> { val z = w * 1.9f; box(mix(c, k.bg, .35f), z, 0f); val n = u * .5f; for (s in 0..1) { val x = if (s == 0) l - z else r; var y = top; while (y < b - n / 2) { g.round(x + z * .28f, y, z * .44f, n * .55f, 1.2f, k.bg); y += n } }; g.rect(l, b + z * .72f, r - l, 1.2f, alpha(k.bg, .6f)) }
            8 -> { val z = w * 1.5f; val q = if (k.dark) 0xFF5E8F4E.toInt() else 0xFF6FA052.toInt(); val d = mix(q, 0xFF000000.toInt(), .32f); box(q, z, 0f); for (s in 0..1) { val x = if (s == 0) l - z else r; g.rect(x + z * .22f, top, z * .16f, h, white(.22f)); var y = b - u * 1.5f; while (y > top) { g.rect(x - 1, y, z + 2, 2.2f, d); y -= u * 3 } }; var x = l + u; while (x < r) { g.rect(x, b - 1, 2.2f, z + 2, d); x += u * 3 }; if (hot > 0) box(alpha(k.bad, .5f * hot), 1.5f, 0f) }
            9 -> { val q = if (hot > 0) mix(gold(k), k.bad, .5f * hot) else gold(k); box(q, w * .5f, 0f); box(alpha(q, .55f), w * .3f, w * .85f); val z = w * 1.1f; for (s in 0..1) { val x = if (s == 0) l - z * .6f else r + z * .6f; g.dot(x, b + z * .6f, z, q); g.dot(x, b + z * .6f, z * .45f, k.bg); g.dot(x, top - 5, z * .8f, q) } }
            else -> box(c, w, 0f)
        }
    }

    // ═══════════ 내려놓기 자취. x = 왼쪽, y0 → y1 떨어진 길 (한 열), q = 지난 만큼 0~1 ═══════════
    const val DROP = .34f
    fun drop(g: Gfx, k: Skin, st: Int, x: Float, y0: Float, y1: Float, c: Float, gr: Int, q: Float, i: Int) {
        val f = 1 - q; val col = k.grain[gr]; val h = y1 - y0; if (h < 1) return
        when (st) {
            1 -> for (j in 0 until 3) { val sx = x + c * (.2f + j * .3f); val a = y0 + h * min(1f, q * 1.2f + rnd(i, j) * .3f); if (a < y1) g.line(sx, a, sx, y1, alpha(col, .55f * f), if (j == 1) 2f else 1.2f) }
            2 -> for (j in 0 until 4) { val y = y1 - h * (j + 1) / 5f * (1 - q * .5f); g.rect(x, y - c, c, c, alpha(col, .26f * f * (1 - j * .2f))) }
            3 -> for (j in 0 until 5) { val u = rnd(i, j + 4); val y = y0 + h * u + q * 14; val r = c * .13f * f; g.line(x + c * rnd(i, j) - r * 2, y, x + c * rnd(i, j) + r * 2, y, alpha(col, f), 1.4f); g.line(x + c * rnd(i, j), y - r * 2, x + c * rnd(i, j), y + r * 2, alpha(col, f), 1.4f) }
            4 -> { for (j in 0 until 2) { val r = c * (.5f + q * 1.7f + j * .5f); g.line(x + c / 2 - r, y1 + c - j * 3, x + c / 2 + r, y1 + c - j * 3, alpha(col, .6f * f), 1.8f - j * .6f) }; g.rect(x + c * .35f, y1 - h * f, c * .3f, h * f, alpha(col, .18f * f)) }
            5 -> for (j in 0 until 4) { val s = if (j % 2 == 0) -1 else 1; val px = x + c / 2 + s * (c * (.3f + rnd(i, j)) + q * c * (1 + rnd(i, j + 9))); g.dot(px, y1 + c - q * c * (.3f + rnd(i, j + 5)) - 1, c * (.10f + .12f * rnd(i, j + 2)) * (1 + q), alpha(k.sub, .42f * f)) }
            6 -> { val z = c * (.75f + .25f * f); g.round(x + (c - z) / 2, y0, z, h + c, z / 2, alpha(if (k.dark) k.text else k.sub, .20f * f)); g.round(x + c * .34f, y0 + h * q, c * .32f, h * f + c * .5f, c * .16f, alpha(if (k.dark) k.text else k.sub, .24f * f)) }
            7 -> for (j in 0 until 3) { val y = y1 - h * mod(rnd(i, j) + q * .5f, 1f); val a = q * 6 + i + j * 2; g.dot(x + c / 2 + sin(a) * c * .5f, y, c * .15f, alpha(col, .8f * f)); g.dot(x + c / 2 + sin(a) * c * .5f + cos(a) * c * .14f, y + sin(a) * c * .14f, c * .11f, alpha(col, .8f * f)) }
            8 -> { val y = y0 + h * min(1f, q * 2.2f); g.rect(x + c * .38f, y0, c * .24f, max(0f, y - y0), alpha(gold(k), .30f * f)); for (j in 0 until 3) g.dot(x + c * rnd(i, j), y0 + h * rnd(i, j + 3), c * .09f * (1 + sin(q * 12 + j)), alpha(gold(k), f)) }
        }
    }

    // ═══════════ 숫자 모양 (점수 · 시간). y = 가운데 ═══════════
    private val SEG = intArrayOf(0x77, 0x24, 0x5D, 0x6D, 0x2E, 0x6B, 0x7B, 0x25, 0x7F, 0x6F)
    /** 3 × 5 점 글자: 줄마다 세 비트 */
    private fun bits(d: Int): IntArray = when (d) { 0 -> intArrayOf(7, 5, 5, 5, 7); 1 -> intArrayOf(2, 6, 2, 2, 7); 2 -> intArrayOf(7, 1, 7, 4, 7); 3 -> intArrayOf(7, 1, 7, 1, 7); 4 -> intArrayOf(5, 5, 7, 1, 1); 5 -> intArrayOf(7, 4, 7, 1, 7); 6 -> intArrayOf(7, 4, 7, 5, 7); 7 -> intArrayOf(7, 1, 1, 2, 2); 8 -> intArrayOf(7, 5, 7, 5, 7); else -> intArrayOf(7, 5, 7, 1, 7) }
    private fun own(st: Int, s: String) = (st == 1 || st == 2 || st == 5) && s.all { it.isDigit() || it == ',' || it == '.' || it == ':' || it == '-' }
    private fun wide(ch: Char, s: Float) = if (ch.isDigit() || ch == '-') s * .62f else s * .26f
    fun numW(g: Gfx, st: Int, s: String, size: Float) = if (own(st, s)) s.fold(0f) { a, c -> a + wide(c, size) } else g.measure(s, size, 800)
    fun num(g: Gfx, k: Skin, s: String, x: Float, y: Float, size0: Float, max: Float, col: Int, al: Al) {
        val st = k.num; var size = size0; val m = numW(g, st, s, size); if (m > max) size *= max / m; val w = min(m, max)
        if (!own(st, s)) {
            when (st) {
                3 -> { val o = max(1f, size * .055f); for (i in 0 until 8) g.text(s, x + cos(i * .7854f) * o, y + sin(i * .7854f) * o, size, col, al, 800); g.text(s, x, y, size, k.bg, al, 800) }
                4 -> { g.text(s, x + size * .07f, y + size * .07f, size, alpha(k.accent, .55f), al, 800); g.text(s, x, y, size, col, al, 800) }
                6 -> { g.text(s, x, y + size * .055f, size, alpha(if (k.dark) 0xFF6B4A0E.toInt() else 0xFFE3C77A.toInt(), .9f), al, 800); g.text(s, x, y, size, gold(k), al, 800) }
                else -> g.text(s, x, y, size, col, al, 800)
            }; return
        }
        var q = if (al == Al.L) x else if (al == Al.C) x - w / 2 else x - w; val h = size * .74f; val top = y - h / 2
        for (ch in s) {
            val cw = wide(ch, size); val dw = size * .46f; val l = q + (cw - dw) / 2
            if (ch.isDigit()) { val d = ch - '0'; if (st == 1) seg(g, l, top, dw, h, SEG[d], size * .10f, col, k) else if (st == 2) { val b = bits(d); val u = h / 5; for (r in 0 until 5) for (c in 0 until 3) if (b[r] and (4 shr c) != 0) g.rect(q + (cw - u * 3) / 2 + c * u, top + r * u, u * .92f, u * .92f, col) } else thread(g, d, l, top, dw, h, size * .085f, col) }
            else if (ch == '-') g.rect(l + dw * .15f, y - size * .04f, dw * .7f, size * .08f, col)
            else { val r = size * .055f; if (st == 2) { val u = h / 5; if (ch == ':') { g.rect(q + cw / 2 - u / 2, top + u, u * .92f, u * .92f, col); g.rect(q + cw / 2 - u / 2, top + u * 3, u * .92f, u * .92f, col) } else { g.rect(q + cw / 2 - u / 2, top + u * 4, u * .92f, u * .92f, col); if (ch == ',') g.rect(q + cw / 2 - u / 2, top + u * 5, u * .92f, u * .5f, col) } } else if (ch == ':') { g.dot(q + cw / 2, y - h * .2f, r, col); g.dot(q + cw / 2, y + h * .2f, r, col) } else { g.dot(q + cw / 2, top + h - r, r, col); if (ch == ',') g.line(q + cw / 2 + r * .4f, top + h - r, q + cw / 2 - r * .8f, top + h + r * 1.8f, col, r * 1.1f) } }
            q += cw
        }
    }
    /** 일곱 토막: 1 위 · 2 왼위 · 4 오위 · 8 가운데 · 16 왼아래 · 32 오아래 · 64 아래 */
    private fun seg(g: Gfx, x: Float, y: Float, w: Float, h: Float, m: Int, t: Float, c: Int, k: Skin) {
        val off = alpha(c, .10f); val e = t * .55f; val v = h / 2; fun p(b: Int) = if (m and b != 0) c else off
        g.round(x + e, y, w - e * 2, t, t / 2, p(1)); g.round(x + e, y + v - t / 2, w - e * 2, t, t / 2, p(8)); g.round(x + e, y + h - t, w - e * 2, t, t / 2, p(64)); g.round(x, y + e, t, v - e * 1.4f, t / 2, p(2)); g.round(x + w - t, y + e, t, v - e * 1.4f, t / 2, p(4)); g.round(x, y + v + e * .4f, t, v - e * 1.4f, t / 2, p(16)); g.round(x + w - t, y + v + e * .4f, t, v - e * 1.4f, t / 2, p(32))
    }
    /** 실로 이은 듯한 숫자: 지나가는 점 (x * 10 + y, 0~4 칸) */
    private val PATHS = arrayOf(intArrayOf(10, 30, 41, 43, 34, 14, 3, 1, 10), intArrayOf(11, 20, 24, 14, 34), intArrayOf(1, 10, 30, 41, 4, 44), intArrayOf(0, 40, 22, 32, 43, 34, 14, 3), intArrayOf(34, 30, 3, 43), intArrayOf(40, 10, 1, 2, 32, 43, 34, 4), intArrayOf(30, 10, 1, 3, 14, 34, 43, 32, 2), intArrayOf(0, 40, 14), intArrayOf(12, 1, 10, 30, 41, 32, 12, 3, 14, 34, 43, 32), intArrayOf(42, 12, 1, 10, 30, 41, 43, 34, 14))
    private fun thread(g: Gfx, d: Int, x: Float, y: Float, w: Float, h: Float, t: Float, c: Int) { val p = PATHS[d]; for (i in 0 until p.size - 1) { val ax = x + p[i] / 10 * w / 4; val ay = y + t / 2 + p[i] % 10 * (h - t) / 4; val bx = x + p[i + 1] / 10 * w / 4; val by = y + t / 2 + p[i + 1] % 10 * (h - t) / 4; g.line(ax, ay, bx, by, c, t); g.dot(ax, ay, t / 2, c); if (i == p.size - 2) g.dot(bx, by, t / 2, c) } }

    // ═══════════ 칭호 배지: 그림 0~7 ═══════════
    fun badge(g: Gfx, k: Skin, icon: Int, gr: Int, x: Float, y: Float, r: Float) {
        val c = if (gr == 5) gold(k) else if (gr == 4) k.accent else k.grain[max(1, gr)]; val o = if (k.dark) 0xFF14171B.toInt() else 0xFFFFFFFF.toInt(); g.dot(x, y, r, c); g.ring(x, y, r * .84f, alpha(o, .45f), max(1f, r * .07f)); val u = r * .42f; val t = max(1.4f, r * .17f)
        when (icon) {
            0 -> { g.line(x, y + u, x, y - u * .1f, o, t); g.line(x, y, x - u * .9f, y - u * .7f, o, t * 1.3f); g.line(x, y - u * .1f, x + u * .9f, y - u * .9f, o, t * 1.3f) }
            1 -> for (i in 0 until 3) g.rect(x - u + i * u * .7f, y + u * .9f - (i + 1) * u * .6f, u * .62f, (i + 1) * u * .6f, o)
            2 -> { g.ring(x, y, u * .95f, o, t * .8f); g.ring(x, y, u * .45f, o, t * .8f) }
            3 -> { g.line(x + u * .3f, y - u, x - u * .4f, y + u * .15f, o, t); g.line(x - u * .4f, y + u * .15f, x + u * .4f, y - u * .05f, o, t); g.line(x + u * .4f, y - u * .05f, x - u * .3f, y + u, o, t) }
            4 -> { for (i in 0 until 5) { val a = -1.5708f + i * 2.5133f; val b = a + 2.5133f; g.line(x + cos(a) * u * 1.15f, y + sin(a) * u * 1.15f, x + cos(b) * u * 1.15f, y + sin(b) * u * 1.15f, o, t * .8f) } }
            5 -> { g.line(x - u, y - u * .5f, x - u * .6f, y + u * .7f, o, t); g.line(x - u * .6f, y + u * .7f, x + u * .6f, y + u * .7f, o, t); g.line(x + u * .6f, y + u * .7f, x + u, y - u * .5f, o, t); g.line(x - u, y - u * .5f, x - u * .3f, y + u * .1f, o, t); g.line(x + u, y - u * .5f, x + u * .3f, y + u * .1f, o, t); g.line(x - u * .3f, y + u * .1f, x, y - u * .8f, o, t); g.line(x + u * .3f, y + u * .1f, x, y - u * .8f, o, t) }
            6 -> { g.ring(x, y, u, o, t * .8f); g.line(x, y, x, y - u * .6f, o, t * .8f); g.line(x, y, x + u * .45f, y + u * .2f, o, t * .8f) }
            else -> { g.rect(x - u, y, u * 2, u * .62f, o); g.rect(x - u * .33f, y - u * .72f, u * .66f, u * .66f, o) }
        }
    }
}

/** 화면 단추 모양: 0 기본 1 납작 2 선 3 유리 4 네온 5 나무 6 픽셀 7 알약 8 금테 */
object PadSkin {
    private fun fill(k: Skin, on: Boolean, lit: Boolean) = if (lit) k.accent else if (on) mix(k.panel, k.text, .22f) else k.panel
    fun ink(k: Skin, b: Btn, on: Boolean, lit: Boolean) = alpha(if (lit && k.pad != 2 && k.pad != 4) k.onAccent else if (k.pad == 4) mix(if (b.act == Act.Hard) k.bad else k.accent, k.text, if (on) .7f else .25f) else if (k.pad == 5) (if (k.dark) 0xFFF6E7CF.toInt() else 0xFF3B2412.toInt()) else if (k.pad == 8) Deco.gold(k) else k.text, max(.6f, Opt.padAlpha))
    fun draw(g: Gfx, k: Skin, b: Btn, on: Boolean, lit0: Boolean, al: Float) {
        val lit = lit0 && b.id == "ok"; val x = b.x; val y = b.y + (if (on && k.pad != 2 && k.pad != 4) 1.5f else 0f); val w = b.w; val h = b.h; val c = alpha(fill(k, on, lit), al); val e = alpha(if (lit0) k.accent else k.edge, max(.45f, al)); val r = min(16f, h * .28f)
        when (k.pad) {
            1 -> g.round(x, y, w, h, r, alpha(if (lit) k.accent else mix(k.panel2, k.text, if (on) .22f else 0f), al))
            2 -> { if (on) g.round(x, y, w, h, r, alpha(k.accent, .22f)); g.frame(x + 1, y + 1, w - 2, h - 2, r, alpha(if (lit0) k.accent else k.sub, max(.5f, al)), if (lit0) 2.6f else 1.6f) }
            3 -> { g.round(x, y, w, h, r, alpha(if (lit) k.accent else k.text, (if (on) .26f else .10f) * al)); g.round(x + 3, y + 3, w - 6, h * .42f, r * .8f, white((if (k.dark) .07f else .45f) * al)); g.frame(x + .5f, y + .5f, w - 1, h - 1, r, white((if (k.dark) .28f else .8f) * al)); if (!k.dark) g.frame(x + .5f, y + .5f, w - 1, h - 1, r, e) }
            4 -> { val q = if (b.act == Act.Hard) k.bad else k.accent; g.round(x, y, w, h, r, alpha(if (k.dark) 0xFF0A0C12.toInt() else k.panel, al)); if (on || lit0) g.round(x, y, w, h, r, alpha(q, .24f)); g.frame(x + 2, y + 2, w - 4, h - 4, r, alpha(q, .28f), 5f); g.frame(x + 2, y + 2, w - 4, h - 4, r, alpha(q, .95f), 1.6f) }
            5 -> { val q = if (k.dark) 0xFF6E4A2C.toInt() else 0xFFD2A36C.toInt(); val d = if (k.dark) 0xFF472D18.toInt() else 0xFF9A6E3C.toInt(); g.round(x, b.y + 3, w, h, r, alpha(d, al)); g.round(x, y, w, h, r, alpha(if (lit) mix(q, k.accent, .55f) else if (on) mix(q, d, .35f) else q, al)); g.line(x + r, y + h * .28f, x + w - r, y + h * .24f, alpha(d, .45f), 1.2f); g.line(x + r, y + h * .76f, x + w - r * 1.4f, y + h * .80f, alpha(d, .40f), 1.2f); if (lit0 && !lit) g.frame(x + 1, y + 1, w - 2, h - 2, r, k.accent, 2.2f) }
            6 -> { val p = 4f; g.rect(x + p, y, w - p * 2, h, c); g.rect(x, y + p, w, h - p * 2, c); g.rect(x + p, y, w - p * 2, 3f, white(if (on) .06f else if (k.dark) .22f else .7f)); g.rect(x + p, y + h - 3, w - p * 2, 3f, alpha(0xFF000000.toInt(), if (on) .1f else .3f)); g.rect(x, y + p, 3f, h - p * 2, e); g.rect(x + w - 3, y + p, 3f, h - p * 2, e); if (lit0) g.frame(x + 2, y + 2, w - 4, h - 4, 0f, k.accent, 2.4f) }
            7 -> { val z = min(w, h) / 2; g.round(x, y, w, h, z, c); g.frame(x + 1, y + 1, w - 2, h - 2, z, if (lit0) k.accent else alpha(k.accent, .55f * al), if (lit0) 2.6f else 1.6f) }
            8 -> { val q = Deco.gold(k); g.round(x, y, w, h, r, c); g.frame(x + 1, y + 1, w - 2, h - 2, r, alpha(q, max(.6f, al)), 2f); g.frame(x + 4.5f, y + 4.5f, w - 9, h - 9, r * .7f, alpha(q, .4f), 1f); if (lit0) g.frame(x + 1, y + 1, w - 2, h - 2, r, k.accent, 2.6f) }
            else -> { g.round(x, y, w, h, r, c); g.frame(x + .5f, y + .5f, w - 1, h - 1, r, e, if (lit0) 2.4f else 1f) }
        }
    }
}
