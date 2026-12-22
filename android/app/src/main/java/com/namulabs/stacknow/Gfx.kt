// 그리기: 캔버스 + 가상 단위(폰 너비 ≈ 390). 색 · 결 무늬는 PC 판(src/Art.cs)과 같다
package com.namulabs.stacknow

import android.graphics.*
import android.os.Build
import android.text.Layout
import android.text.StaticLayout
import android.text.TextPaint
import com.namulabs.stacknow.core.Piece
import com.namulabs.stacknow.core.Spec
import kotlin.math.*

class Skin(val dark: Boolean, val bg: Int, val panel: Int, val panel2: Int, val edge: Int, val text: Int, val sub: Int, val accent: Int, val onAccent: Int, val tray: Int, val grid: Int, val bad: Int, val good: Int, val grain: IntArray) {
    companion object {
        private fun h(v: Int) = v or (0xFF shl 24)
        val Dark = Skin(true, h(0x14171B), h(0x1D2126), h(0x282D34), h(0x363C45), h(0xEFEDE6), h(0x9AA1AB), h(0x4FBF9F), h(0x0E1513), h(0x0F1215), h(0x1B1F24), h(0xEE6C5D), h(0x7FCB6B), intArrayOf(0, h(0x3BA7D9), h(0xE79A3C), h(0xA98BE0), h(0xF3EAD3), h(0x6F7780)))
        val Light = Skin(false, h(0xF3F0E9), h(0xFFFDF8), h(0xE9E4D9), h(0xD3CCBD), h(0x23272B), h(0x6B6F73), h(0x1F8A6D), h(0xFFFFFF), h(0xE4DFD3), h(0xDAD4C6), h(0xC9402F), h(0x3F8F36), intArrayOf(0, h(0x2487BD), h(0xD07F1C), h(0x8464C8), h(0x3D444C), h(0x9A968C)))
    }
}
enum class Al { L, C, R }

fun alpha(c: Int, a: Float) = (c and 0xFFFFFF) or ((Color.alpha(c) * a.coerceIn(0f, 1f)).toInt() shl 24)
private fun lerp(x: Int, y: Int, t: Float) = (x + (y - x) * t).toInt()
fun mix(a: Int, b: Int, t: Float): Int { return Color.argb(lerp(Color.alpha(a), Color.alpha(b), t), lerp(Color.red(a), Color.red(b), t), lerp(Color.green(a), Color.green(b), t), lerp(Color.blue(a), Color.blue(b), t)) }
fun white(a: Float) = alpha(Color.WHITE, a)

class Gfx {
    lateinit var c: Canvas; var s = 1f; var w = 0f; var h = 0f; var top = 0f; var bottom = 0f; var left = 0f; var right = 0f; val wideScreen get() = w > h
    private val p = Paint(Paint.ANTI_ALIAS_FLAG); private val r = RectF(); private val tp = HashMap<Int, TextPaint>(); private val lay = HashMap<String, StaticLayout>(); private val ms = HashMap<String, Float>()
    fun size(pw: Int, ph: Int, density: Float) { val short = min(pw, ph); val u = (short / density).coerceIn(340f, if (max(pw, ph) < short * 1.4f) 640f else 520f); s = short / u; w = pw / s; h = ph / s; lay.clear(); ms.clear() }

    fun rect(x: Float, y: Float, w: Float, h: Float, col: Int) { p.style = Paint.Style.FILL; p.color = col; c.drawRect(x, y, x + w, y + h, p) }
    fun round(x: Float, y: Float, w: Float, h: Float, q: Float, col: Int) { p.style = Paint.Style.FILL; p.color = col; r.set(x, y, x + w, y + h); c.drawRoundRect(r, q, q, p) }
    fun frame(x: Float, y: Float, w: Float, h: Float, q: Float, col: Int, t: Float = 1f) { p.style = Paint.Style.STROKE; p.strokeWidth = t; p.color = col; r.set(x, y, x + w, y + h); c.drawRoundRect(r, q, q, p) }
    fun dot(x: Float, y: Float, q: Float, col: Int) { p.style = Paint.Style.FILL; p.color = col; c.drawCircle(x, y, q, p) }
    fun ring(x: Float, y: Float, q: Float, col: Int, t: Float) { p.style = Paint.Style.STROKE; p.strokeWidth = t; p.color = col; c.drawCircle(x, y, q, p) }
    fun arc(x: Float, y: Float, q: Float, from: Float, sweep: Float, col: Int, t: Float) { p.style = Paint.Style.STROKE; p.strokeWidth = t; p.strokeCap = Paint.Cap.ROUND; p.color = col; r.set(x - q, y - q, x + q, y + q); c.drawArc(r, from, sweep, false, p); p.strokeCap = Paint.Cap.BUTT }
    fun line(x0: Float, y0: Float, x1: Float, y1: Float, col: Int, t: Float = 1f) { p.style = Paint.Style.STROKE; p.strokeWidth = t; p.color = col; c.drawLine(x0, y0, x1, y1, p) }
    fun fillPath(q: Path, col: Int) { p.style = Paint.Style.FILL; p.color = col; c.drawPath(q, p) }
    fun strokePath(q: Path, col: Int, t: Float) { p.style = Paint.Style.STROKE; p.strokeWidth = t; p.strokeCap = Paint.Cap.ROUND; p.strokeJoin = Paint.Join.ROUND; p.color = col; c.drawPath(q, p); p.strokeCap = Paint.Cap.BUTT }

    private fun font(weight: Int) = tp.getOrPut(weight) { TextPaint(Paint.ANTI_ALIAS_FLAG or Paint.SUBPIXEL_TEXT_FLAG).apply { typeface = if (Build.VERSION.SDK_INT >= 28) Typeface.create(Typeface.DEFAULT, weight, false) else if (weight >= 600) Typeface.DEFAULT_BOLD else Typeface.DEFAULT } }
    fun measure(t: String, size: Float, weight: Int = 400): Float = ms.getOrPut("$t|$weight") { if (ms.size > 900) ms.clear(); val f = font(weight); f.textSize = 100f; f.measureText(t) } * size / 100
    /** 한 줄 글: y 는 가운데 */
    fun text(t: String, x: Float, y: Float, size: Float, col: Int, al: Al = Al.L, weight: Int = 400) {
        if (t.isEmpty()) return; val f = font(weight); f.textSize = size; f.color = col; f.textAlign = when (al) { Al.L -> Paint.Align.LEFT; Al.C -> Paint.Align.CENTER; Al.R -> Paint.Align.RIGHT }; c.drawText(t, x, y + size * 0.355f, f)
    }
    fun fit(t: String, x: Float, y: Float, size: Float, max: Float, col: Int, al: Al = Al.L, weight: Int = 400) { val m = measure(t, size, weight); text(t, x, y, if (m > max) size * max / m else size, col, al, weight) }
    private fun para0(t: String, w: Float, size: Float, weight: Int, al: Al) = lay.getOrPut("$t|$w|$size|$weight|$al") {
        if (lay.size > 160) lay.clear(); val f = TextPaint(font(weight)); f.textSize = size; f.textAlign = Paint.Align.LEFT
        StaticLayout.Builder.obtain(t, 0, t.length, f, max(1, w.toInt())).setAlignment(if (al == Al.C) Layout.Alignment.ALIGN_CENTER else Layout.Alignment.ALIGN_NORMAL).setLineSpacing(0f, 1.18f).setIncludePad(false).build()
    }
    /** 여러 줄 글: y 는 위. 높이를 돌려줌 */
    fun para(t: String, x: Float, y: Float, w: Float, size: Float, col: Int, weight: Int = 400, al: Al = Al.L): Float { val l = para0(t, w, size, weight, al); l.paint.color = col; c.save(); c.translate(x, y); l.draw(c); c.restore(); return l.height.toFloat() }
    fun paraH(t: String, w: Float, size: Float, weight: Int = 400) = para0(t, w, size, weight, Al.L).height.toFloat()
}

/** 칸 그림 모음 (결 5 × 이웃 16 × 보통/덩이). 칸 크기 · 테마마다 하나씩 만들어 다시 씀 */
class Tiles {
    private class Atlas(val bmp: Bitmap, val px: Int); private val all = HashMap<Int, Atlas>(); private var a: Atlas? = null; private var dark = false; private val src = Rect(); private val dst = RectF(); private val p = Paint(Paint.FILTER_BITMAP_FLAG)
    fun prepare(g: Gfx, k: Skin, cell: Float, strong: Boolean) {
        val px = max(4, (cell * g.s).roundToInt()); if (dark != k.dark || all.size > 10) { all.clear(); dark = k.dark }
        a = all.getOrPut(px * 2 + (if (strong) 1 else 0)) {
            val t = px + 2; val b = Bitmap.createBitmap(t * 16, t * 10, Bitmap.Config.ARGB_8888); val c = Canvas(b)
            for (gr in 1..5) for (bond in 0..1) for (m in 0 until 16) tile(c, k, (m * t + 1).toFloat(), (((gr - 1) * 2 + bond) * t + 1).toFloat(), px.toFloat(), gr, m, bond == 1, strong)
            Atlas(b, px)
        }
    }
    // 이웃: 1 왼 · 2 오른 · 4 위 · 8 아래
    private fun tile(c: Canvas, k: Skin, x: Float, y: Float, s: Float, gr: Int, m: Int, bond: Boolean, strong: Boolean) {
        val L = m and 1 != 0; val R = m and 2 != 0; val U = m and 4 != 0; val D = m and 8 != 0; val gap = max(0.5f, s * 0.03f)
        val l = x + (if (L) 0f else gap); val r = x + s - (if (R) 0f else gap); val t = y + (if (U) 0f else gap); val d = y + s - (if (D) 0f else gap); val q = s * 0.26f
        val b = Paint(Paint.ANTI_ALIAS_FLAG); b.color = if (bond) mix(k.grain[gr], Color.WHITE, if (k.dark) 0.10f else 0.04f) else k.grain[gr]
        val path = Path(); val a0 = if (!L && !U) q else 0f; val a1 = if (!R && !U) q else 0f; val a2 = if (!R && !D) q else 0f; val a3 = if (!L && !D) q else 0f
        path.addRoundRect(RectF(l, t, r, d), floatArrayOf(a0, a0, a1, a1, a2, a2, a3, a3), Path.Direction.CW); c.drawPath(path, b)
        c.save(); c.clipRect(l, t, r, d); c.clipPath(path); pattern(c, k, x, y, s, gr, strong); c.restore()
        b.style = Paint.Style.STROKE; val w = max(1f, s * 0.055f); val e = q * 0.75f; b.strokeWidth = w
        b.color = white(if (k.dark) 0.34f else 0.55f); if (!U) c.drawLine(if (L) x else l + e, t + w / 2, if (R) x + s else r - e, t + w / 2, b)
        b.color = alpha(Color.BLACK, if (k.dark) 0.30f else 0.20f); if (!D) c.drawLine(if (L) x else l + e, d - w / 2, if (R) x + s else r - e, d - w / 2, b)
        if (bond) {
            b.color = if (k.dark) white(0.9f) else Color.argb(190, 26, 26, 26); val v = max(1.2f, s * 0.075f); b.strokeWidth = v
            if (!U) c.drawLine(if (L) x else l + e, t + v / 2, if (R) x + s else r - e, t + v / 2, b); if (!D) c.drawLine(if (L) x else l + e, d - v / 2, if (R) x + s else r - e, d - v / 2, b)
            if (!L) c.drawLine(l + v / 2, if (U) y else t + e, l + v / 2, if (D) y + s else d - e, b); if (!R) c.drawLine(r - v / 2, if (U) y else t + e, r - v / 2, if (D) y + s else d - e, b)
        }
    }
    private fun pattern(c: Canvas, k: Skin, x: Float, y: Float, s: Float, gr: Int, strong: Boolean) {
        val a = if (strong) 0.75f else 0.28f; val b = Paint(Paint.ANTI_ALIAS_FLAG); b.strokeWidth = max(1f, s * (if (strong) 0.10f else 0.065f)); val dark = alpha(Color.BLACK, if (strong) a else a * 0.8f)
        fun tri(vararg v: Float) = Path().apply { moveTo(x + s * v[0], y + s * v[1]); lineTo(x + s * v[2], y + s * v[3]); lineTo(x + s * v[4], y + s * v[5]); close() }
        when (gr) {
            1 -> { b.color = white(a); b.style = Paint.Style.STROKE; for (h in floatArrayOf(0.36f, 0.72f)) c.drawPath(Path().apply { moveTo(x, y + s * h); quadTo(x + s * 0.25f, y + s * (h - 0.2f), x + s * 0.5f, y + s * h); quadTo(x + s * 0.75f, y + s * (h + 0.2f), x + s, y + s * h) }, b) }
            2 -> { b.color = dark; b.style = Paint.Style.STROKE; for (r in floatArrayOf(0.16f, 0.36f, 0.56f)) c.drawOval(x + s * (0.5f - r * 0.8f), y + s * (0.5f - r), x + s * (0.5f + r * 0.8f), y + s * (0.5f + r), b) }
            3 -> { b.color = white(a * 0.7f); c.drawPath(tri(0.14f, 0.62f, 0.44f, 0.14f, 0.60f, 0.58f), b); b.color = dark; c.drawPath(tri(0.60f, 0.58f, 0.88f, 0.34f, 0.74f, 0.86f), b) }
            4 -> for (i in 0 until 3) { val t = -PI / 2 + i * PI * 2 / 3; b.color = k.grain[1 + i]; c.drawCircle(x + s * 0.5f + cos(t).toFloat() * s * 0.2f, y + s * 0.53f + sin(t).toFloat() * s * 0.2f, s * 0.13f, b) }
            5 -> { b.color = dark; for (v in arrayOf(0.3f to 0.3f, 0.7f to 0.45f, 0.4f to 0.72f)) c.drawCircle(x + s * v.first, y + s * v.second, s * 0.06f, b) }
        }
    }
    fun draw(g: Gfx, x: Float, y: Float, size: Float, gr: Int, m: Int, bond: Boolean, al: Float = 1f) {
        val q = a ?: return; if (gr == 0) return; val t = q.px + 2; val sx = m * t + 1; val sy = ((gr - 1) * 2 + (if (bond) 1 else 0)) * t + 1; src.set(sx, sy, sx + q.px, sy + q.px); dst.set(x, y, x + size, y + size); p.alpha = (al * 255).toInt().coerceIn(0, 255); g.c.drawBitmap(q.bmp, src, dst, p)
    }
    /** 조각 하나를 (cx, cy) 가운데에 */
    fun piece(g: Gfx, p: Piece, cx: Float, cy: Float, cell: Float, al: Float = 1f, r: Int = 0) {
        val cs = Spec.cells[p.shape][r]; val x0 = cs.minOf { it and 7 }; val x1 = cs.maxOf { it and 7 } + 1; val y0 = cs.minOf { it shr 3 }; val y1 = cs.maxOf { it shr 3 } + 1; val ox = cx - (x0 + x1) / 2f * cell; val oy = cy + (y0 + y1) / 2f * cell
        for (v in cs) draw(g, ox + (v and 7) * cell, oy - ((v shr 3) + 1) * cell, cell, p.grain, near(cs, v), false, al)
    }
    companion object { fun near(cs: IntArray, v: Int): Int { var m = 0; for (o in cs) { if (o == v - 1 && v and 7 > 0) m = m or 1; if (o == v + 1) m = m or 2; if (o == v + 8) m = m or 4; if (o == v - 8) m = m or 8 }; return m } }
}
