// 그리기: 캔버스 + 가상 단위(폰 너비 ≈ 390). 색 · 결 무늬는 PC 판(src/Art.cs)과 같다
package com.namulabs.stacknow

import android.graphics.*
import android.os.Build
import android.text.Layout
import android.text.StaticLayout
import android.text.TextPaint
import com.namulabs.stacknow.core.Catalog
import com.namulabs.stacknow.core.Item
import com.namulabs.stacknow.core.Piece
import com.namulabs.stacknow.core.Spec
import kotlin.math.*

class Skin(val dark: Boolean, val bg: Int, val panel: Int, val panel2: Int, val edge: Int, val text: Int, val sub: Int, val accent: Int, val onAccent: Int, val tray: Int, val grid: Int, val bad: Int, val good: Int, val grain: IntArray, val style: Int = 0, val back: Int = 0, val ghost: Int = 0, val fx: Int = 0, val frame: Int = 0, val drop: Int = 0, val num: Int = 0, val pad: Int = 0) {
    companion object {
        private val made = HashMap<String, Skin>()
        /** 밝기 + 고른 물건들을 합친 것 (같은 조합이면 같은 것을 돌려줌). m = 종류 → 물건 */
        fun make(dark: Boolean, m: Map<String, Item>): Skin {
            val theme = m.getValue("theme"); val d = if (dark) "dark" else "light"; val t = if (theme.id == Palette.ID) Palette.of(dark) else theme.hex(d)
            return made.getOrPut("$dark" + Catalog.look.joinToString("") { m.getValue(it).id } + (if (theme.id == Palette.ID) Palette.code else "")) {
                if (made.size > 60) made.clear(); val b = if (dark) Dark else Light; val c = t ?: intArrayOf(b.bg, b.panel, b.panel2, b.edge, b.text, b.sub, b.accent, b.onAccent, b.tray, b.grid); val gr = b.grain.copyOf(); m.getValue("block").hex(d)?.forEachIndexed { i, q -> gr[i + 1] = q }; fun n(k: String) = m.getValue(k).num("style", 0.0).toInt()
                Skin(dark, c[0], c[1], c[2], c[3], c[4], c[5], c[6], c[7], c[8], c[9], b.bad, b.good, gr, n("block"), if (n("back") > 0) n("back") else theme.num("back", 0.0).toInt(), n("ghost"), n("fx"), n("frame"), n("drop"), n("num"), n("pad"))
            }
        }
        private fun h(v: Int) = v or (0xFF shl 24)
        val Dark = Skin(true, h(0x14171B), h(0x1D2126), h(0x282D34), h(0x363C45), h(0xEFEDE6), h(0x9AA1AB), h(0xEA6F2E), h(0x101114), h(0x0F1215), h(0x1B1F24), h(0xEE5478), h(0x7FCB6B), intArrayOf(0, h(0x3BA7D9), h(0xE79A3C), h(0xA98BE0), h(0xF3EAD3), h(0x6F7780)))
        val Light = Skin(false, h(0xF3F0E9), h(0xFFFDF8), h(0xE9E4D9), h(0xD3CCBD), h(0x23272B), h(0x6B6F73), h(0xC74B0A), h(0xFFFFFF), h(0xE4DFD3), h(0xDAD4C6), h(0xBE2350), h(0x3F8F36), intArrayOf(0, h(0x2487BD), h(0xD07F1C), h(0x8464C8), h(0x3D444C), h(0x9A968C)))
    }
}
enum class Al { L, C, R }

fun alpha(c: Int, a: Float) = (c and 0xFFFFFF) or ((Color.alpha(c) * a.coerceIn(0f, 1f)).toInt() shl 24)
private fun lerp(x: Int, y: Int, t: Float) = (x + (y - x) * t).toInt()
fun mix(a: Int, b: Int, t: Float): Int { return Color.argb(lerp(Color.alpha(a), Color.alpha(b), t), lerp(Color.red(a), Color.red(b), t), lerp(Color.green(a), Color.green(b), t), lerp(Color.blue(a), Color.blue(b), t)) }
fun white(a: Float) = alpha(Color.WHITE, a)

class Gfx {
    lateinit var c: Canvas; var s = 1f; var w = 0f; var h = 0f; var top = 0f; var bottom = 0f; var left = 0f; var right = 0f; var dp = 400f; val wideScreen get() = w > h
    private val p = Paint(Paint.ANTI_ALIAS_FLAG); private val r = RectF(); private val tp = HashMap<Int, TextPaint>(); private val lay = HashMap<String, StaticLayout>(); private val ms = HashMap<String, Float>()
    fun size(pw: Int, ph: Int, density: Float) { val short = min(pw, ph); dp = short / density; val u = (short / density).coerceIn(340f, if (max(pw, ph) < short * 1.4f) 640f else 520f); s = short / u; w = pw / s; h = ph / s; lay.clear(); ms.clear() }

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
    /** 시험: 자리가 좁아 줄인 글과 그 크기 */
    var tiny: HashMap<String, Float>? = null
    fun fit(t: String, x: Float, y: Float, size: Float, max: Float, col: Int, al: Al = Al.L, weight: Int = 400) { val m = measure(t, size, weight); if (m > max) tiny?.let { it[t] = kotlin.math.min(it[t] ?: 99f, size * max / m) }; text(t, x, y, if (m > max) size * max / m else size, col, al, weight) }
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
    private class Atlas(val bmp: Bitmap, val px: Int); private val all = HashMap<Int, Atlas>(); private var a: Atlas? = null; private var skin: Skin? = null; private val src = Rect(); private val dst = RectF(); private val p = Paint(Paint.FILTER_BITMAP_FLAG)
    fun prepare(g: Gfx, k: Skin, cell: Float, strong: Boolean) {
        val px = max(4, (cell * g.s).roundToInt()); if (skin !== k || all.size > 10) { all.clear(); skin = k }
        a = all.getOrPut(px * 2 + (if (strong) 1 else 0)) {
            val t = px + 2; val b = Bitmap.createBitmap(t * 16, t * 10, Bitmap.Config.ARGB_8888); val c = Canvas(b)
            for (gr in 1..5) for (bond in 0..1) for (m in 0 until 16) tile(c, k, (m * t + 1).toFloat(), (((gr - 1) * 2 + bond) * t + 1).toFloat(), px.toFloat(), gr, m, bond == 1, strong)
            Atlas(b, px)
        }
    }
    // 이웃: 1 왼 · 2 오른 · 4 위 · 8 아래
    private fun tile(c: Canvas, k: Skin, x: Float, y: Float, s: Float, gr: Int, m: Int, bond: Boolean, strong: Boolean) {
        val L = m and 1 != 0; val R = m and 2 != 0; val U = m and 4 != 0; val D = m and 8 != 0; val gap = max(0.5f, s * 0.03f)
        val l = x + (if (L) 0f else gap); val r = x + s - (if (R) 0f else gap); val t = y + (if (U) 0f else gap); val d = y + s - (if (D) 0f else gap); val q = s * CORNER[k.style]
        val b = Paint(Paint.ANTI_ALIAS_FLAG); val col = k.grain[gr]; b.color = if (bond) mix(col, Color.WHITE, if (k.dark) 0.10f else 0.04f) else col; if (k.style == 4) b.color = alpha(b.color, .66f); if (k.style == 5) b.color = mix(0xFF0A0C12.toInt(), col, if (bond) .34f else .18f); if (k.style == 13) b.color = mix(0xFF10142A.toInt(), col, if (bond) .52f else .36f)
        val path = Path(); val a0 = if (!L && !U) q else 0f; val a1 = if (!R && !U) q else 0f; val a2 = if (!R && !D) q else 0f; val a3 = if (!L && !D) q else 0f
        path.addRoundRect(RectF(l, t, r, d), floatArrayOf(a0, a0, a1, a1, a2, a2, a3, a3), Path.Direction.CW); c.drawPath(path, b)
        c.save(); c.clipRect(l, t, r, d); c.clipPath(path); if (k.style == 6) facets(c, x, y, s); if (k.style >= 8) under(c, k, x, y, s, m); if (k.style == 3) dots(c, k, x, y, s, gr, strong) else pattern(c, k, x, y, s, gr, strong || k.style == 16)
        if (k.style == 4) { b.color = white(.20f); c.drawPath(Path().apply { moveTo(x + s * .12f, y + s); lineTo(x + s * .62f, y); lineTo(x + s * .86f, y); lineTo(x + s * .36f, y + s); close() }, b) }; c.restore()
        b.style = Paint.Style.STROKE; val e = q * 0.75f
        // 바깥 테두리만 (이웃과 이어진 쪽은 비움). which: 1 왼 · 2 오른 · 4 위 · 8 아래
        fun side(cl: Int, w: Float, which: Int, inset: Float = 0f) { b.color = cl; b.strokeWidth = w; val o = w / 2 + inset; if (!U && which and 4 != 0) c.drawLine(if (L) x else l + e, t + o, if (R) x + s else r - e, t + o, b); if (!D && which and 8 != 0) c.drawLine(if (L) x else l + e, d - o, if (R) x + s else r - e, d - o, b); if (!L && which and 1 != 0) c.drawLine(l + o, if (U) y else t + e, l + o, if (D) y + s else d - e, b); if (!R && which and 2 != 0) c.drawLine(r - o, if (U) y else t + e, r - o, if (D) y + s else d - e, b) }
        val hi = white(if (k.dark) .34f else .55f); val lo = alpha(Color.BLACK, if (k.dark) .30f else .20f); val one = max(1f, s * .055f)
        when (k.style) {
            1 -> { side(white(.55f), max(1f, s * .12f), 4, s * .09f); side(alpha(Color.BLACK, .16f), max(1f, s * .14f), 8) }; 2 -> side(alpha(Color.BLACK, .22f), max(1f, s * .035f), 15); 3 -> { side(hi, max(1f, s * .11f), 5); side(lo, max(1f, s * .11f), 10) }; 4 -> side(mix(col, Color.WHITE, if (k.dark) .55f else .25f), one, 15)
            5 -> { side(alpha(col, .28f), max(2f, s * .22f), 15); side(col, max(1f, s * .09f), 15) }; 7 -> { side(if (k.dark) 0xFFE8BF55.toInt() else 0xFFB8871B.toInt(), max(1f, s * .09f), 15); side(white(.45f), max(1f, s * .03f), 4) }
            10 -> { side(lo, one, 15); stitch(c, b, x, y, s, l, r, t, d, L, R, U, D) }; 12 -> side(alpha(Color.BLACK, .18f), max(1f, s * .03f), 15); 13 -> { side(alpha(col, .30f), max(2f, s * .16f), 15); side(mix(col, Color.WHITE, .25f), max(1f, s * .07f), 15) }; 14 -> { side(alpha(Color.BLACK, if (k.dark) .42f else .30f), max(1f, s * .07f), 15); side(white(if (k.dark) .55f else .8f), max(1f, s * .05f), 15, s * .13f) }
            15 -> { side(if (k.dark) 0xFFD5DCE6.toInt() else 0xFF7C8796.toInt(), max(1f, s * .10f), 15); side(white(.6f), max(1f, s * .03f), 4) }; 16 -> side(if (k.dark) 0xFF000000.toInt() else 0xFF1A1A1A.toInt(), max(1f, s * .06f), 15); else -> { side(hi, one, 4); side(lo, one, 8) }
        }
        if (bond) {
            b.color = if (k.dark) white(0.9f) else Color.argb(190, 26, 26, 26); val v = max(1.2f, s * 0.075f); b.strokeWidth = v
            if (!U) c.drawLine(if (L) x else l + e, t + v / 2, if (R) x + s else r - e, t + v / 2, b); if (!D) c.drawLine(if (L) x else l + e, d - v / 2, if (R) x + s else r - e, d - v / 2, b)
            if (!L) c.drawLine(l + v / 2, if (U) y else t + e, l + v / 2, if (D) y + s else d - e, b); if (!R) c.drawLine(r - v / 2, if (U) y else t + e, r - v / 2, if (D) y + s else d - e, b)
        }
    }
    /** 새 블록들의 바탕: 이웃 칸과 이어져도 끊기지 않게 한 칸 주기로 */
    private fun under(c: Canvas, k: Skin, x: Float, y: Float, s: Float, m: Int) {
        val b = Paint(Paint.ANTI_ALIAS_FLAG); fun f(col: Int, vararg p: Float) { b.color = col; c.drawPath(Path().apply { moveTo(x + s * p[0], y + s * p[1]); for (i in 2 until p.size step 2) lineTo(x + s * p[i], y + s * p[i + 1]); close() }, b) }
        when (k.style) {
            8 -> { val w = white(if (k.dark) .20f else .30f); f(w, 0f, .5f, .5f, 0f, .78f, 0f, 0f, .78f); f(w, .5f, 1f, 1f, .5f, 1f, .78f, .78f, 1f) }
            9 -> { f(white(if (k.dark) .30f else .42f), 0f, 0f, 1f, 0f, 1f, .20f, 0f, .42f); b.style = Paint.Style.STROKE; b.strokeWidth = max(1f, s * .035f); b.color = white(.5f); c.drawLine(x + s * .62f, y + s * .98f, x + s * .74f, y + s * .66f, b); c.drawLine(x + s * .74f, y + s * .66f, x + s * .98f, y + s * .54f, b); c.drawLine(x + s * .74f, y + s * .66f, x + s * .60f, y + s * .52f, b) }
            11 -> for (i in 0 until 4) { b.color = white((if (k.dark) .10f else .13f)); c.drawCircle(x + s * .5f, y + s * .5f, s * (.46f - i * .10f), b) }
            12 -> { f(alpha(Color.BLACK, .16f), 1f, 0f, 1f, 1f, 0f, 1f); f(white(.13f), 0f, 0f, 1f, 0f, 0f, 1f) }
            13 -> for (v in arrayOf(floatArrayOf(.22f, .24f, .035f), floatArrayOf(.76f, .16f, .025f), floatArrayOf(.84f, .62f, .035f), floatArrayOf(.14f, .80f, .025f))) { b.color = white(.75f); c.drawCircle(x + s * v[0], y + s * v[1], max(.5f, s * v[2]), b) }
        }
    }
    private fun stitch(c: Canvas, b: Paint, x: Float, y: Float, s: Float, l: Float, r: Float, t: Float, d: Float, L: Boolean, R: Boolean, U: Boolean, D: Boolean) {
        b.color = white(.72f); b.strokeWidth = max(1f, s * .05f); val o = s * .13f; for (i in 0 until 3) { val p = s * (.10f + i * .30f); val q = p + s * .20f; if (!U) c.drawLine(x + p, t + o, x + q, t + o, b); if (!D) c.drawLine(x + p, d - o, x + q, d - o, b); if (!L) c.drawLine(l + o, y + p, l + o, y + q, b); if (!R) c.drawLine(r - o, y + p, r - o, y + q, b) }
    }
    private fun facets(c: Canvas, x: Float, y: Float, s: Float) {
        val m = s * .30f; val b = Paint(Paint.ANTI_ALIAS_FLAG); fun f(col: Int, vararg p: Float) { b.color = col; c.drawPath(Path().apply { moveTo(x + p[0], y + p[1]); for (i in 2 until p.size step 2) lineTo(x + p[i], y + p[i + 1]); close() }, b) }
        f(white(.34f), 0f, 0f, s, 0f, s - m, m, m, m); f(white(.14f), 0f, 0f, m, m, m, s - m, 0f, s); f(alpha(Color.BLACK, .14f), s, 0f, s, s, s - m, s - m, s - m, m); f(alpha(Color.BLACK, .30f), 0f, s, m, s - m, s - m, s - m, s, s)
    }
    /** 픽셀 무늬: 6 × 6 도트 */
    private fun dots(c: Canvas, k: Skin, x: Float, y: Float, s: Float, gr: Int, strong: Boolean) {
        val b = Paint(); if (gr == 4) { for (i in 0..2) { b.color = k.grain[1 + i]; val q = x + s * (.17f + i * .21f); c.drawRect(q, y + s * .38f, q + s / 4, y + s * .63f, b) }; return }
        val a = if (strong) .7f else .24f; b.color = if (gr == 1) white(a) else alpha(Color.BLACK, a); val q = s / 6; BITS[gr].forEachIndexed { i, v -> if (v == '#') c.drawRect(x + i % 6 * q, y + i / 6 * q, x + (i % 6 + 1) * q, y + (i / 6 + 1) * q, b) }
    }
    private fun pattern(c: Canvas, k: Skin, x: Float, y: Float, s: Float, gr: Int, strong: Boolean) {
        val a = if (strong) 0.75f else 0.28f; val b = Paint(Paint.ANTI_ALIAS_FLAG); b.strokeWidth = max(1f, s * (if (strong) 0.10f else 0.065f)); val ne = k.style == 5 && gr != 4; val own = alpha(k.grain[gr], if (strong) .95f else .55f); val dark = if (ne) own else alpha(Color.BLACK, if (strong) a else a * 0.8f)
        fun tri(vararg v: Float) = Path().apply { moveTo(x + s * v[0], y + s * v[1]); lineTo(x + s * v[2], y + s * v[3]); lineTo(x + s * v[4], y + s * v[5]); close() }
        when (gr) {
            1 -> { b.color = if (ne) own else white(a); b.style = Paint.Style.STROKE; for (h in floatArrayOf(0.36f, 0.72f)) c.drawPath(Path().apply { moveTo(x, y + s * h); quadTo(x + s * 0.25f, y + s * (h - 0.2f), x + s * 0.5f, y + s * h); quadTo(x + s * 0.75f, y + s * (h + 0.2f), x + s, y + s * h) }, b) }
            2 -> { b.color = dark; b.style = Paint.Style.STROKE; for (r in floatArrayOf(0.16f, 0.36f, 0.56f)) c.drawOval(x + s * (0.5f - r * 0.8f), y + s * (0.5f - r), x + s * (0.5f + r * 0.8f), y + s * (0.5f + r), b) }
            3 -> { b.color = if (ne) alpha(own, .6f) else white(a * 0.7f); c.drawPath(tri(0.14f, 0.62f, 0.44f, 0.14f, 0.60f, 0.58f), b); b.color = dark; c.drawPath(tri(0.60f, 0.58f, 0.88f, 0.34f, 0.74f, 0.86f), b) }
            4 -> for (i in 0 until 3) { val t = -PI / 2 + i * PI * 2 / 3; b.color = k.grain[1 + i]; c.drawCircle(x + s * 0.5f + cos(t).toFloat() * s * 0.2f, y + s * 0.53f + sin(t).toFloat() * s * 0.2f, s * 0.13f, b) }
            5 -> { b.color = dark; for (v in arrayOf(0.3f to 0.3f, 0.7f to 0.45f, 0.4f to 0.72f)) c.drawCircle(x + s * v.first, y + s * v.second, s * 0.06f, b) }
        }
    }
    fun draw(g: Gfx, x: Float, y: Float, size: Float, gr: Int, m: Int, bond: Boolean, al: Float = 1f) {
        val q = a ?: return; if (gr == 0) return; val t = q.px + 2; val sx = m * t + 1; val sy = ((gr - 1) * 2 + (if (bond) 1 else 0)) * t + 1; src.set(sx, sy, sx + q.px, sy + q.px); dst.set(x, y, x + size, y + size); p.alpha = (al * 255).toInt().coerceIn(0, 255); g.c.drawBitmap(q.bmp, src, dst, p)
    }
    /** 떨어질 자리 한 칸 (모양은 상점에서 고름). fill = 칠하는 진하기 */
    fun ghost(g: Gfx, k: Skin, x: Float, y: Float, c: Float, gr: Int, m: Int, fill0: Float, al: Float = 1f) {
        val col = if (k.ghost == 5) GOLD(k) else k.grain[gr]; val w = if (k.ghost == 1 || k.ghost == 5) 2.4f else 1.5f; val heavy = fill0 > .3f; val fill = fill0 * al; val ec = alpha(col, .9f * al)
        if (k.ghost == 2) draw(g, x, y, c, gr, m, false, (if (heavy) .6f else .36f) * al) else if ((k.ghost != 1 && k.ghost != 10) || heavy) g.rect(x, y, c, c, alpha(col, if (k.ghost in 3..6 && !heavy || (k.ghost == 9 || k.ghost == 11) && !heavy) .09f * al else fill))
        if (k.ghost == 3) { val n = c * .28f; val q = c * .08f; val r = x + c - q; val d = y + c - q; val a = x + q; val b = y + q; val z = 1.7f; g.rect(a, b, n, z, ec); g.rect(a, b, z, n, ec); g.rect(r - n, b, n, z, ec); g.rect(r - z, b, z, n, ec); g.rect(a, d - z, n, z, ec); g.rect(a, d - n, z, n, ec); g.rect(r - n, d - z, n, z, ec); g.rect(r - z, d - n, z, n, ec); return }
        if (k.ghost == 4) { g.dot(x + c / 2, y + c / 2, c * .17f, ec); return }
        when (k.ghost) {
            6 -> { for (i in 0 until 2) { val p = c * (.10f + i * .5f); val n = c * .30f; if (m and 1 == 0) g.rect(x, y + p, 1.8f, n, ec); if (m and 2 == 0) g.rect(x + c - 1.8f, y + p, 1.8f, n, ec); if (m and 4 == 0) g.rect(x + p, y, n, 1.8f, ec); if (m and 8 == 0) g.rect(x + p, y + c - 1.8f, n, 1.8f, ec) }; return }
            7 -> { g.line(x, y + c * .5f, x + c * .5f, y, alpha(ec, .55f * al), 1.4f); g.line(x + c * .5f, y + c, x + c, y + c * .5f, alpha(ec, .55f * al), 1.4f) }
            8 -> { for (i in 1..3) { val z = c * .10f * i; val q = alpha(col, (.34f - i * .08f) * al); if (m and 1 == 0) g.rect(x, y, z, c, q); if (m and 2 == 0) g.rect(x + c - z, y, z, c, q); if (m and 4 == 0) g.rect(x, y, c, z, q); if (m and 8 == 0) g.rect(x, y + c - z, c, z, q) } }
            9 -> { g.ring(x + c / 2, y + c / 2, c * .30f, ec, max(1.4f, c * .10f)); return }
            10 -> { g.rect(x, y, c, c, alpha(col, (if (heavy) .30f else .32f) * al)); return }
            11 -> { val q = c * .09f; g.rect(x + c / 2 - q, y + c * .24f, q * 2, c * .52f, ec); g.rect(x + c * .24f, y + c / 2 - q, c * .52f, q * 2, ec); return }
            12 -> { val z = 2.4f; if (m and 1 == 0) g.rect(x, y, z, c, alpha(k.grain[1], .95f * al)); if (m and 2 == 0) g.rect(x + c - z, y, z, c, alpha(k.grain[2], .95f * al)); if (m and 4 == 0) g.rect(x, y, c, z, alpha(k.grain[3], .95f * al)); if (m and 8 == 0) g.rect(x, y + c - z, c, z, alpha(k.accent, .95f * al)); return }
        }
        if (m and 1 == 0) g.rect(x, y, w, c, ec); if (m and 2 == 0) g.rect(x + c - w, y, w, c, ec); if (m and 4 == 0) g.rect(x, y, c, w, ec); if (m and 8 == 0) g.rect(x, y + c - w, c, w, ec)
    }
    /** 조각 하나를 (cx, cy) 가운데에 */
    fun piece(g: Gfx, p: Piece, cx: Float, cy: Float, cell: Float, al: Float = 1f, r: Int = 0) {
        val cs = Spec.cells[p.shape][r]; val x0 = cs.minOf { it and 7 }; val x1 = cs.maxOf { it and 7 } + 1; val y0 = cs.minOf { it shr 3 }; val y1 = cs.maxOf { it shr 3 } + 1; val ox = cx - (x0 + x1) / 2f * cell; val oy = cy + (y0 + y1) / 2f * cell
        for (v in cs) draw(g, ox + (v and 7) * cell, oy - ((v shr 3) + 1) * cell, cell, p.grain, near(cs, v), false, al)
    }
    companion object {
        private fun GOLD(k: Skin) = (if (k.dark) 0xF0C95C else 0x96690C) or (0xFF shl 24)
        /** 지울 때 튀는 가루 하나. q = 지나온 만큼(0~1), n = 가루마다 다른 수 */
        fun spark(g: Gfx, k: Skin, x: Float, y: Float, s: Float, gr: Int, q: Float, n: Int) {
            val c = alpha(k.grain[gr], 1 - q); val cx = x + s / 2; val cy = y + s / 2
            when (k.fx) {
                1 -> { g.ring(cx, cy, s * (.45f + q * .35f), c, 1.6f); g.dot(x + s * .35f, y + s * .35f, s * .1f, alpha(k.text, (1 - q) * .6f)) }; 2 -> { val a = q * 5 + n; g.dot(cx, cy, s * .42f, c); g.dot(cx + cos(a) * s * .4f, cy + sin(a) * s * .4f, s * .3f, c) }
                3 -> { val r = s * (.5f + .5f * abs(sin(q * 9 + n))); g.line(cx - r, cy, cx + r, cy, c, 1.8f); g.line(cx, cy - r, cx, cy + r, c, 1.8f); g.dot(cx, cy, s * .2f, alpha(k.text, 1 - q)) }; 4 -> { val w = s * (.25f + .75f * abs(cos(q * 10 + n))); g.rect(x + (s - w) / 2, y, w, s * .6f, alpha(k.grain[1 + (n and 0xFFFF) % 3], 1 - q)) }
                5 -> g.dot(cx, cy, s * (.18f + (n and 3) * .06f), alpha(GOLD(k), 1 - q))
                6 -> g.ring(cx, cy, s * (.3f + q * 1.9f), c, 2.2f * (1 - q) + .4f); 7 -> { val z = s * .9f; g.line(cx + z * .3f, cy - z, cx - z * .35f, cy, c, 2.2f); g.line(cx - z * .35f, cy, cx + z * .35f, cy - z * .1f, c, 2.2f); g.line(cx + z * .35f, cy - z * .1f, cx - z * .3f, cy + z, c, 2.2f) }
                8 -> { val a = n + sin(q * 7 + n) * 1.2f; val dx = cos(a) * s * .8f; val dy = sin(a) * s * .8f; g.line(cx - dx, cy - dy, cx + dx, cy + dy, c, s * .6f); g.line(cx + dx, cy + dy, cx + dx * 1.7f, cy + dy * 1.7f, c, 1.3f) }
                9 -> for (i in 0 until 3) { val a = q * 2.4f + n + i * 1.0472f; g.line(cx - cos(a) * s * .75f, cy - sin(a) * s * .75f, cx + cos(a) * s * .75f, cy + sin(a) * s * .75f, c, 1.5f) }
                10 -> { g.dot(cx - s * .15f, cy + s * .4f, s * .34f, c); g.line(cx + s * .14f, cy + s * .4f, cx + s * .14f, cy - s * .8f, c, 1.8f); g.line(cx + s * .14f, cy - s * .8f, cx + s * .62f, cy - s * .42f, c, 2f) }
                11 -> { val u = max(2f, s * .5f); g.rect(round(x / u) * u, round(y / u) * u, u * 1.7f, u * 1.7f, c) }; 12 -> { g.dot(cx, cy, s * (.4f + q * 1.1f), alpha(k.grain[gr], (1 - q) * .28f)); g.dot(cx + s * .3f, cy - s * .2f, s * (.25f + q * .8f), alpha(k.sub, (1 - q) * .22f)) }
                13 -> { val v = if (k.dark) 0xFFDDE5F0.toInt() else 0xFF6B7688.toInt(); val r = s * (.4f + .5f * abs(cos(q * 8 + n))); g.line(cx - r, cy, cx + r, cy, alpha(v, 1 - q), 1.6f); g.line(cx, cy - r, cx, cy + r, alpha(v, 1 - q), 1.6f); g.dot(cx, cy, s * .16f, alpha(v, 1 - q)) }
                else -> g.round(x, y, s, s, s * .3f, c)
            }
        }
        /** 가루가 떨어지는 세기 (물거품은 떠오름) */
        fun fall(fx: Int) = when (fx) { 1 -> -260f; 2 -> 160f; 3 -> 60f; 4 -> 420f; 6 -> 0f; 7 -> 500f; 8 -> 150f; 9 -> 110f; 10 -> -190f; 11 -> 760f; 12 -> -150f; 13 -> 260f; else -> 900f }
        // 칸 모양: 0 기본 1 젤리 2 색종이 3 픽셀 4 유리 5 네온 6 보석 7 금테 8 사탕 9 얼음 10 바느질 11 등불 12 종이접기 13 밤하늘 14 겹테 15 은테 16 또렷한 세 색
        private val CORNER = floatArrayOf(.26f, .42f, .05f, 0f, .18f, .22f, .10f, .26f, .30f, .12f, .20f, .34f, .04f, .20f, .16f, .26f, .12f); private val BITS = arrayOf("", "......" + ".##..#" + "#..##." + "......" + ".##..#" + "#..##.", ".####." + "#....#" + "#.##.#" + "#.##.#" + "#....#" + ".####.", "##...." + "###..." + ".....#" + "...###" + ".#..##" + "......", "", "#....." + "....#." + "......" + ".#...." + "......" + "....#.")
        fun near(cs: IntArray, v: Int): Int { var m = 0; for (o in cs) { if (o == v - 1 && v and 7 > 0) m = m or 1; if (o == v + 1) m = m or 2; if (o == v + 8) m = m or 4; if (o == v - 8) m = m or 8 }; return m } }
}
