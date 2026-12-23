// 화면 위젯: 그리면서 바로 누름을 판정 (그리는 순서 = 누르는 순서)
package com.namulabs.stacknow

import kotlin.math.*

class Ui(val g: Gfx) {
    var k = Skin.Dark; var mx = 0f; var my = 0f; var down = false; private var pressed = false; private var released = false; private var active: String? = null; private var dragging = false; private var y0 = 0f; private var x0 = 0f; var dt = 0f; var onClick: () -> Unit = {}
    private val scroll = HashMap<String, Float>(); private var vel = 0f; private var clipY = -1f; private var clipB = 0f; private var lastY = 0f; private var region: FloatArray? = null; private var regionId = ""; var moving = false
    fun touchDown(x: Float, y: Float) { mx = x; my = y; x0 = x; y0 = y; lastY = y; down = true; pressed = true; dragging = false; vel = 0f }
    fun touchMove(x: Float, y: Float) { mx = x; my = y; val r = region; if (!dragging && r != null && abs(y - y0) > 9 && abs(y - y0) > abs(x - x0) && x0 >= r[0] && x0 < r[0] + r[2] && y0 >= r[1] && y0 < r[1] + r[3]) { dragging = true; active = null }; if (dragging) { val d = y - lastY; scroll[regionId] = (scroll[regionId] ?: 0f) - d; vel = vel * 0.5f - d * 60 * 0.5f }; lastY = y }
    fun touchUp(x: Float, y: Float) { mx = x; my = y; down = false; released = true }
    fun cancel() { down = false; active = null; dragging = false; vel = 0f }
    fun begin() { moving = false }
    fun end() { if (released) { active = null; dragging = false }; pressed = false; released = false }

    /** 방금 그린 누를 곳의 가운데 (시험) */
    val seen = HashMap<String, Pair<Float, Float>>()
    private fun hit(id: String, x: Float, y: Float, w: Float, h: Float): Boolean {
        if (BuildConfig.DEBUG) seen[id] = x + w / 2 to y + h / 2
        val vis = clipY < 0 || (my >= clipY && my < clipB); val over = vis && mx >= x && mx < x + w && my >= y && my < y + h; if (over && pressed) active = id
        val c = released && active == id && over && !dragging; if (c) onClick(); return c
    }
    private fun held(id: String) = down && active == id && !dragging

    fun button(id: String, x: Float, y: Float, w: Float, h: Float, t: String, kind: Int = 0, size: Float = 15f): Boolean {
        val c = if (kind == 2) false else hit(id, x, y, w, h); val p = held(id); val bg = if (kind == 1) k.accent else k.panel
        g.round(x, y, w, h, 13f, if (p) mix(bg, k.text, 0.14f) else bg); if (kind != 1) g.frame(x + .5f, y + .5f, w - 1, h - 1, 13f, k.edge); g.fit(t, x + w / 2, y + h / 2, size, w - 16, if (kind == 1) k.onAccent else if (kind == 2) alpha(k.sub, 0.5f) else k.text, Al.C, 700); return c
    }
    fun card(id: String, x: Float, y: Float, w: Float, h: Float, on: Boolean = false): Boolean { val c = hit(id, x, y, w, h); g.round(x, y, w, h, 14f, if (held(id)) k.panel2 else k.panel); g.frame(x + .5f, y + .5f, w - 1, h - 1, 14f, if (on) k.accent else k.edge, if (on) 2f else 1f); return c }
    fun toggle(id: String, x: Float, y: Float, w: Float, name: String, sub: String?, v: Boolean): Boolean {
        val h = if (sub == null) 46f else 58f; val c = hit(id, x, y, w, h); val on = if (c) !v else v; g.fit(name, x, y + (if (sub == null) 23f else 18f), 15.5f, w - 62, k.text, Al.L, 600); if (sub != null) g.fit(sub, x, y + 40, 12.5f, w - 62, k.sub)
        g.round(x + w - 48, y + h / 2 - 14, 48f, 28f, 14f, if (on) k.accent else k.edge); g.dot(x + w - (if (on) 14 else 34), y + h / 2, 11f, if (k.dark) k.text else k.panel); return on
    }
    /** 고르기: 이름 줄 + 단추 줄. 높이 72 (이름이 없으면 44) */
    fun choice(id: String, x: Float, y: Float, w: Float, name: String?, opts: List<String>, v: Int): Int {
        var o = v; val by = if (name != null) { g.text(name, x, y + 10, 14f, k.text, Al.L, 600); y + 24 } else y; g.round(x, by, w, 40f, 12f, k.panel2); val cw = w / opts.size
        for (i in opts.indices) { if (hit("$id$i", x + i * cw, by, cw, 40f)) o = i; if (o == i) g.round(x + i * cw + 3, by + 3, cw - 6, 34f, 10f, k.accent); g.fit(opts[i], x + (i + .5f) * cw, by + 20, 13.5f, cw - 12, if (o == i) k.onAccent else k.text, Al.C, if (o == i) 700 else 500) }; return o
    }
    /** ‹ 값 › 로 하나씩 넘기기. 높이 46. 돌려주는 값 = 넘긴 쪽 (-1 · 0 · 1) */
    fun stepper(id: String, x: Float, y: Float, w: Float, name: String, value: String): Int {
        val vw = min(230f, w * .6f); val vx = x + w - vw; g.fit(name, x, y + 22, 15f, w - vw - 10, k.text, Al.L, 600); g.round(vx, y + 3, vw, 38f, 11f, k.panel2); var d = 0
        for (i in 0..1) { val bx = if (i == 0) vx else vx + vw - 44; if (hit("$id$i", bx, y, 44f, 44f)) d = i * 2 - 1; if (held("$id$i")) g.round(bx + 2, y + 5, 40f, 34f, 9f, mix(k.panel2, k.accent, .35f)); g.text(if (i == 0) "‹" else "›", bx + 22, y + 21, 20f, k.text, Al.C, 700) }
        g.fit(value, vx + vw / 2, y + 22, 13.5f, vw - 92, k.text, Al.C, 700); return d
    }
    fun slider(id: String, x: Float, y: Float, w: Float, name: String, value: String, v: Float, lo: Float, hi: Float, step: Float): Float {
        g.fit(name, x, y + 12, 15f, w - 90, k.text, Al.L, 600); g.text(value, x + w, y + 12, 14f, k.sub, Al.R, 600); val ty = y + 38; hit(id, x - 6, ty - 18, w + 12, 36f); var o = v
        if (down && active == id && !dragging && abs(mx - x0) >= abs(my - y0)) o = (((mx - x) / w).coerceIn(0f, 1f) * (hi - lo) / step).roundToInt() * step + lo; val f = (o - lo) / (hi - lo); g.round(x, ty - 3, w, 6f, 3f, k.panel2); g.round(x, ty - 3, w * f, 6f, 3f, k.accent); g.dot(x + w * f, ty, 11f, k.accent); g.dot(x + w * f, ty, 5f, k.onAccent); return o
    }
    /** 속도: 끌어서 크게, − + 로 0.1 씩 (누르고 있으면 이어서). 끝까지 올리면 0 = 즉시. 높이 88 */
    fun speed(id: String, x: Float, y: Float, w: Float, name: String, sub: String, unit: String, v: Float, lo: Float, hi: Float, instant: Boolean): Float {
        val top = if (instant) hi + (hi - lo) * .05f else hi; var cur = if (v <= 0f && instant) top else v; g.fit(name, x, y + 12, 15f, w - 110, k.text, Al.L, 600); g.fit(sub, x, y + 32, 11.5f, w, k.sub); val cy = y + 62; val sx = x + 46; val sw = w - 92; var d = 0
        for (i in 0..1) { val bx = if (i == 0) x else x + w - 36; val bid = "$id$i"; hit(bid, bx, cy - 18, 36f, 36f); val on = held(bid); g.round(bx, cy - 17, 36f, 34f, 10f, if (on) mix(k.panel2, k.accent, .35f) else k.panel2); g.text(if (i == 0) "−" else "+", bx + 18, cy - 1, 19f, k.text, Al.C, 700); if (on) { if (pressed) { d = i * 2 - 1; rep = .38f } else { rep -= dt; moving = true; if (rep <= 0) { d = i * 2 - 1; rep = .04f } } } }
        hit(id, sx - 4, cy - 18, sw + 8, 36f); if (down && active == id && !dragging && abs(mx - x0) >= abs(my - y0)) cur = lo + (top - lo) * ((mx - sx) / sw).coerceIn(0f, 1f)
        if (d != 0) cur = if (cur > hi) (if (d < 0) hi else top) else cur + d * .1f; val o = if (cur > hi) (if (instant && cur > hi + (top - hi) * .3f) 0f else hi) else ((cur * 10).roundToInt() / 10f).coerceIn(lo, hi)
        val f = ((if (o <= 0f && instant) top else o) - lo) / (top - lo); g.round(sx, cy - 3, sw, 6f, 3f, k.panel2); g.round(sx, cy - 3, sw * f, 6f, 3f, k.accent); g.dot(sx + sw * f, cy, 11f, k.accent); g.dot(sx + sw * f, cy, 5f, k.onAccent)
        g.text(if (o <= 0f && instant) I18n.t("즉시") else String.format(java.util.Locale.US, "%.1f ", o) + unit, x + w, y + 12, 14.5f, k.text, Al.R, 700); return o
    }
    private var rep = 0f
    fun tabs(x: Float, y: Float, w: Float, names: List<String>, v: Int): Int { var o = v; val cw = w / names.size; g.rect(x, y + 41, w, 1f, k.edge); for (i in names.indices) { if (hit("tab$i", x + i * cw, y, cw, 42f)) { o = i }; g.fit(names[i], x + (i + .5f) * cw, y + 20, 14.5f, cw - 8, if (o == i) k.text else k.sub, Al.C, if (o == i) 700 else 500); if (o == i) g.round(x + i * cw + 6, y + 39, cw - 12, 3f, 1.5f, k.accent) }; return o }

    /** 세로로 넘기는 영역 시작: 안의 y 를 돌려줌 */
    fun scrollBegin(id: String, x: Float, y: Float, w: Float, h: Float, content: Float): Float {
        region = floatArrayOf(x, y, w, h); regionId = id; val mxs = max(0f, content - h); var s = scroll[id] ?: 0f
        if (!down && abs(vel) > 8) { s += vel * dt; vel *= exp(-dt * 4.5f); moving = true } else if (!down) vel = 0f
        if (s < 0 || s > mxs) { if (down) s = s.coerceIn(-40f, mxs + 40) else { val t = s.coerceIn(0f, mxs); s += (t - s) * min(1f, dt * 16); if (abs(s - t) < 0.5f) s = t else moving = true; vel = 0f } }
        scroll[id] = s; g.c.save(); g.c.clipRect(x - 4, y, x + w + 4, y + h); clipY = y; clipB = y + h; if (mxs > 0) { val bh = h * h / content; bar = floatArrayOf(x + w + 1, y + (h - bh) * (s / mxs).coerceIn(0f, 1f), bh) } else bar = null; return y - s
    }
    private var bar: FloatArray? = null
    fun scrollEnd() { bar?.let { g.round(it[0], it[1], 3f, it[2], 1.5f, k.edge) }; g.c.restore(); clipY = -1f }
    fun leave() { region = null; active = null; vel = 0f; clipY = -1f; pressed = false; released = false }
}
