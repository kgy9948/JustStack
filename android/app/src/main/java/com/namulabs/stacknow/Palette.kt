// 나만의 색: 색 하나로 팔레트를 만들거나 NOWP1 코드로 나눔 (다른 Now 앱의 팔레트 코드와 같은 형식)
package com.namulabs.stacknow

import android.graphics.Color
import org.json.JSONArray
import org.json.JSONObject
import java.util.Base64
import kotlin.math.*

object Palette {
    const val ID = "theme.mine"; private const val HEAD = "NOWP1."
    /** 색 열둘: window surface surface2 line text sub accent onAccent accent2 good warn danger */
    class P(val name: String, val dark: Boolean, val c: IntArray)
    private val cur = arrayOfNulls<P>(2); private var hue = floatArrayOf(190f, .5f)
    val hueNow get() = hue[0]; val satNow get() = hue[1]
    /** 지금 고른 색을 구별하는 글 (Skin 을 다시 만들지) */
    val code get() = (0..1).joinToString("") { p(it == 0).c.joinToString("") }
    private fun p(dark: Boolean): P = cur[if (dark) 0 else 1] ?: run { val sp = Opt.sp; hue = floatArrayOf(sp.getFloat("pal.hue", 190f), sp.getFloat("pal.sat", .5f)); for (d in 0..1) cur[d] = parse(sp.getString("pal.$d", "")!!) ?: make(hue[0], hue[1], d == 0); cur[if (dark) 0 else 1]!! }
    fun reset() { cur.fill(null) }
    /** 색 이름 하나로 어두운 것 · 밝은 것을 함께 만듦 */
    fun tune(h: Float, s: Float) { hue = floatArrayOf(h, s); for (d in 0..1) cur[d] = make(h, s, d == 0); keep() }
    private fun keep() { val e = Opt.sp.edit().putFloat("pal.hue", hue[0]).putFloat("pal.sat", hue[1]); for (d in 0..1) cur[d]?.let { e.putString("pal.$d", write(it)) }; e.apply() }
    /** 붙여 넣은 코드를 받음. 어두운 팔레트면 어두운 쪽만, 밝은 것이면 밝은 쪽만 바뀜. 읽지 못하면 null */
    fun paste(t: String): P? { val q = parse(t) ?: return null; p(true); cur[if (q.dark) 0 else 1] = q; keep(); return q }

    /** 게임 화면 색 열 가지로: 바탕 · 판 · 판2 · 선 · 글 · 작은 글 · 강조 · 강조 위 글 · 그릇 · 줄무늬 */
    fun of(dark: Boolean): IntArray { val c = safe(p(dark).c, dark); val tray = if (dark) mix(c[0], Color.BLACK, .32f) else mix(c[2], c[3], .30f); return intArrayOf(c[0], c[1], c[2], c[3], c[4], c[5], c[6], c[7], tray, if (dark) mix(tray, c[2], .45f) else mix(tray, c[3], .40f)) }
    fun roles(k: Skin): IntArray = intArrayOf(k.bg, k.panel, k.panel2, k.edge, k.text, k.sub, k.accent, k.onAccent, k.grain[1], k.good, k.grain[2], k.bad)
    fun share(k: Skin, name: String) = write(P(name, k.dark, roles(k)))

    fun write(p: P): String { val o = JSONObject().put("v", 1).put("n", p.name).put("d", p.dark).put("c", JSONArray(p.c.map { String.format("#%06X", it and 0xFFFFFF) })); return HEAD + Base64.getUrlEncoder().withoutPadding().encodeToString(o.toString().toByteArray()) }
    fun parse(t0: String): P? = runCatching {
        val t = t0.trim(); if (!t.startsWith(HEAD) || t.length > 4000) return null; val o = JSONObject(String(Base64.getUrlDecoder().decode(t.substring(HEAD.length).trimEnd('='))))
        if (o.getInt("v") != 1) return null; val a = o.getJSONArray("c"); if (a.length() != 12) return null; val c = IntArray(12) { val s = a.getString(it); if (!Regex("#[0-9A-Fa-f]{6}").matches(s)) return null; s.substring(1).toInt(16) or (0xFF shl 24) }
        P(o.optString("n", "").filter { !it.isISOControl() }.take(40), o.getBoolean("d"), c)
    }.getOrNull()

    fun lum(c: Int): Double { fun l(v: Int): Double { val x = v / 255.0; return if (x <= .04045) x / 12.92 else ((x + .055) / 1.055).pow(2.4) }; return .2126 * l(Color.red(c)) + .7152 * l(Color.green(c)) + .0722 * l(Color.blue(c)) }
    fun contrast(a: Int, b: Int): Double { val x = lum(a); val y = lum(b); return (max(x, y) + .05) / (min(x, y) + .05) }
    private fun push(c: Int, on: IntArray, need: Double, dark: Boolean): Int { var q = c; var i = 0; while (i++ < 40 && on.any { contrast(q, it) < need }) q = mix(q, if (dark) Color.WHITE else Color.BLACK, .08f); return q }
    /** 남이 준 코드라도 글자가 안 읽히는 화면이 되지 않게 모자란 대비를 채움 */
    fun safe(c: IntArray, dark: Boolean): IntArray { val o = c.copyOf(); for (i in 0..3) if (dark && lum(o[i]) > .16) o[i] = mix(o[i], Color.BLACK, .6f) else if (!dark && lum(o[i]) < .40) o[i] = mix(o[i], Color.WHITE, .65f); val b = intArrayOf(o[0], o[1], o[2]); o[4] = push(o[4], b, 7.0, dark); o[5] = push(o[5], b, 4.5, dark); o[6] = push(o[6], b, 3.0, dark); if (contrast(o[7], o[6]) < 4.5) o[7] = if (contrast(Color.WHITE, o[6]) >= contrast(Color.BLACK, o[6])) Color.WHITE else 0xFF101010.toInt(); return o }

    fun make(h: Float, s: Float, dark: Boolean): P {
        val c = .008 + s * .030; val ac = .06 + s * .12; fun q(l: Double, k: Double, a: Double = h.toDouble()) = oklch(l, k, a)
        val r = if (dark) intArrayOf(q(.215, c), q(.265, c * 1.1), q(.325, c * 1.2), q(.405, c * 1.4), q(.955, c * .35), q(.74, c * .9), q(.77, ac), q(.20, ac * .25), q(.74, ac, h + 150.0), q(.76, .13, 145.0), q(.80, .13, 80.0), q(.70, .16, 25.0))
        else intArrayOf(q(.957, c * .55), q(.992, c * .25), q(.918, c * .8), q(.848, c * 1.2), q(.27, c * 1.2), q(.49, c * 1.4), q(.50, ac), Color.WHITE, q(.52, ac, h + 150.0), q(.50, .12, 145.0), q(.55, .12, 75.0), q(.52, .18, 27.0)); return P("", dark, safe(r, dark))
    }
    private fun oklch(l: Double, c0: Double, h: Double): Int {
        var c = c0; while (true) {
            val a = c * cos(Math.toRadians(h)); val b = c * sin(Math.toRadians(h)); val x = (l + .3963377774 * a + .2158037573 * b).pow(3); val y = (l - .1055613458 * a - .0638541728 * b).pow(3); val z = (l - .0894841775 * a - 1.2914855480 * b).pow(3)
            val v = doubleArrayOf(4.0767416621 * x - 3.3077115913 * y + .2309699292 * z, -1.2684380046 * x + 2.6097574011 * y - .3413193965 * z, -.0041960863 * x - .7034186147 * y + 1.7076147010 * z); if (c <= 0 || v.all { it > -.0005 && it < 1.0005 }) { fun e(q: Double): Int { val w = q.coerceIn(0.0, 1.0); return ((if (w <= .0031308) 12.92 * w else 1.055 * w.pow(1 / 2.4) - .055) * 255).roundToInt() }; return Color.rgb(e(v[0]), e(v[1]), e(v[2])) }; c = max(0.0, c - .004)
        }
    }
}
