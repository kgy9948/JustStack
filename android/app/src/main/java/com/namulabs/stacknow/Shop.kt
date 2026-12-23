// 상점 · 도전과제: 고른 것 적용 · 두 화면 · 달성 알림 (PC 판 src/Shop.cs). 코인은 게임에서만 벌고 돈으로 살 수 없음
package com.namulabs.stacknow

import com.namulabs.stacknow.core.*
import kotlin.math.*

object Shop {
    private val songs = HashMap<String, Bgm>(); private val packs = HashMap<String, SfxPack>()
    fun init(c: android.content.Context) { if (Catalog.items.isEmpty()) Catalog.load(c.assets.open("shop.tsv").bufferedReader().use { it.readText() }) }
    /** 지금 쓰는 것. 가지지 않은 것이 적혀 있으면 처음 것 */
    fun use(kind: String): Item = Catalog.get(Opt.sp.getString("use.$kind", ""))?.takeIf { it.kind == kind && Store.owned(it) } ?: Catalog.of(kind)[0]
    fun equip(a: App, i: Item) { if (!Store.owned(i)) return; Opt.sp.edit().putString("use." + i.kind, i.id).apply(); a.applyOptions() }
    fun song(i: Item) = songs.getOrPut(i.id) { Bgm(i) }; fun pack(i: Item) = packs.getOrPut(i.id) { SfxPack(i) }
    fun sound(a: App) { a.sfx.song = song(use("bgm")); a.sfx.pack = pack(use("sfx")) }

    /** 테마 바탕 무늬: 0 나이테 1 잔물결 2 꽃잎 3 격자 */
    fun back(g: Gfx, k: Skin, x: Float, y: Float, w: Float, h: Float) {
        val c = alpha(k.edge, if (k.dark) .30f else .45f)
        when (k.back) {
            1 -> { var n = 0; var yy = y + h * .62f; while (yy < y + h) { var px = x; var py = yy + sin(n * 1.3f) * 5; var xx = x + 20; while (xx < x + w + 20) { val ny = yy + sin((xx - x) * .025f + n * 1.3f) * 5; g.line(px, py, xx, ny, c, if (n % 3 == 0) 2f else 1f); px = xx; py = ny; xx += 20 }; yy += 24; n++ } }
            2 -> for (i in 0 until 24) { val fx = x + (i * 137 % 100) / 100f * w; val fy = y + (i * 61 % 100) / 100f * h; val r = 3f + i % 4; g.dot(fx, fy, r, c); g.dot(fx + r * .8f, fy + r * .5f, r * .75f, c) }
            3 -> { val f = alpha(k.edge, if (k.dark) .17f else .25f); var q = 20f; while (q < w) { g.line(x + q, y, x + q, y + h, f); q += 40 }; q = 20f; while (q < h) { g.line(x, y + q, x + w, y + q, f); q += 40 } }
            else -> for (i in 1 until 16) g.ring(x + w * .95f, y + h * 1.02f, i * 40f, c, if (i % 4 == 0) 2f else 1f)
        }
    }
    fun coin(g: Gfx, k: Skin, x: Float, y: Float, r: Float) { g.dot(x, y, r, (if (k.dark) 0xE8BF55 else 0xB07C12) or (0xFF shl 24)); g.ring(x, y, r * .62f, alpha(k.bg, .55f), max(1f, r * .14f)); g.ring(x, y, r * .28f, alpha(k.bg, .55f), max(1f, r * .14f)) }
    fun purse(s: Screen) { val g = s.g; val t = Store.num(Store.coins.toLong()); val w = g.measure(t, 16f, 800) + 44; val x = g.w - g.right - 16 - w; g.round(x, g.top + 18, w, 34f, 17f, s.k.panel); g.frame(x, g.top + 18, w, 34f, 17f, s.k.edge); coin(g, s.k, x + 18, g.top + 35, 9f); g.text(t, x + 33, g.top + 35, 16f, s.k.text, Al.L, 800) }
}

class ShopScreen(a: App, private var tab: Int = 0) : Screen(a) {
    private val tiles = HashMap<String, Tiles>(); private val big = Tiles(); private var sel = Shop.use(Catalog.kinds[tab]); private var t = 0f; private var step = 99; private var clock = 0f; private var ask = -1f   // 사기 전 확인을 띄운 때 (-1 = 안 띄움)
    private val at = floatArrayOf(.05f, .2f, .35f, .6f, .95f, 1.6f, 2.3f); private val what = arrayOf(Snd.Move, Snd.Move, Snd.Rotate, Snd.Drop, Snd.Clear, Snd.Hold, Snd.Echo)
    override val animating get() = a.ui.moving || a.sfx.musicOn || step < at.size || ask >= 0 && clock - ask < .5f || sel.kind == "fx" && !Opt.calm
    override fun back(): Boolean { a.go(HomeScreen(a)); return true }
    private fun quiet() { a.sfx.musicOn = false; a.sfx.tension = 0f; step = 99; Shop.sound(a) }
    override fun leave() = quiet(); override fun blur() = quiet()
    /** 고르면 바로 미리 보기 · 미리 듣기 (사지 않아도) */
    fun pick(i: Item, hear: Boolean) { sel = i; ask = -1f; quiet(); if (!hear) return; if (i.kind == "bgm") { a.sfx.song = Shop.song(i); a.sfx.tension = .25f; a.sfx.musicOn = true }; if (i.kind == "sfx") { a.sfx.pack = Shop.pack(i); step = 0; t = 0f } }
    override fun draw(dt: Float) {
        title("상점"); Shop.purse(this); t += dt; clock += dt; while (step < at.size && t >= at[step]) { a.sfx.play(what[step], 2); step++ }
        val wide = g.wideScreen; val full = g.w - g.left - g.right - 36; val w = if (wide) full * .56f else cw; val was = tab; tab = u.tabs(x0, top - 6, w, listOf("블록", "테마", "음악", "효과음", "고스트", "효과").map { T(it) }, tab); if (tab != was) pick(Shop.use(Catalog.kinds[tab]), false)
        val l = Catalog.of(Catalog.kinds[tab]); val use = Shop.use(Catalog.kinds[tab]); val bot = g.h - g.bottom - 12; val y0 = top + 46
        // 세로: 위에 미리 보기, 아래에 목록 · 가로: 왼쪽 목록, 오른쪽 미리 보기
        val ph = if (wide) bot - g.top - 68 else min(300f, (bot - y0) * .46f); val ly = if (wide) y0 else y0 + ph + 10; side(if (wide) x0 + w + 16 else x0, if (wide) g.top + 68 else y0, if (wide) full - w - 16 else w, ph)
        val c = (w - 8) / 2; val h = 72f; val y = u.scrollBegin("shop$tab", x0, ly, w, bot - ly, (l.size + 1) / 2 * (h + 8))
        l.forEachIndexed { i, it ->
            val x = x0 + i % 2 * (c + 8); val cy = y + i / 2 * (h + 8); val hit = u.card("i$i", x, cy, c, h, it === sel); icon(it, x + 9, cy + 9, 54f); val tx = x + 72; val tw = c - 80; g.fit(T(it.name), tx, cy + 25, 15f, tw, k.text, Al.L, 700)
            val own = Store.owned(it); if (it === use) g.fit(T("사용 중"), tx, cy + 48, 12f, tw, k.accent, Al.L, 700) else if (own) g.fit(T("가지고 있음"), tx, cy + 48, 12f, tw, k.sub) else if (it.price < 0) g.fit(if (it.need != null) T("도전과제 보상") else I18n.f("레벨 {0} 보상", it.level), tx, cy + 48, 12f, tw, k.sub) else { Shop.coin(g, k, tx + 7, cy + 48, 6.5f); g.text(Store.num(it.price.toLong()), tx + 18, cy + 48, 13f, if (Store.coins >= it.price) k.text else k.sub, Al.L, 700) }
            if (hit) pick(it, true)
        }
        u.scrollEnd()
    }
    private fun side(x: Float, y: Float, w: Float, h: Float) {
        val i = sel; g.round(x, y, w, h, 16f, k.panel); g.frame(x + .5f, y + .5f, w - 1, h - 1, 16f, k.edge); val own = Store.owned(i); val snd = i.kind == "bgm" || i.kind == "sfx"; val by = y + h - 54; val vh = h - 54 - 66; g.c.save(); g.c.clipRect(x + 10, y + 10, x + w - 10, y + vh); preview(i, x + 10, y + 10, w - 20, vh - 10); g.c.restore()
        g.fit(T(i.name), x + 16, y + vh + 18, 18f, w - 32, k.text, Al.L, 800); val mute = i.kind == "bgm" && Opt.music == 0 || i.kind == "sfx" && Opt.sfx == 0; g.fit(T(if (mute) "설정에서 소리 크기가 0%라 들리지 않습니다" else i.desc), x + 16, y + vh + 42, 12.5f, w - 32, if (mute) k.bad else k.sub)
        var bx = x + 10; var bw = w - 20; if (snd) { val q = (w - 28) * .36f; val on = i.kind == "bgm" && a.sfx.musicOn; if (u.button("hear", bx, by, q, 44f, T(if (on) "그만 듣기" else "들어 보기"), 0, 14f)) pick(i, !on); bx += q + 8; bw -= q + 8 }
        if (i === Shop.use(i.kind)) u.button("act", bx, by, bw, 44f, T("사용 중"), 2) else if (own) { if (u.button("act", bx, by, bw, 44f, T("사용하기"), 1)) Shop.equip(a, i) }
        else if (i.price < 0 && i.need == null) { g.fit(I18n.f("레벨 {0}이 되면 열립니다", i.level), bx + 6, by + 12, 13f, bw - 12, k.text, Al.L, 600); g.fit(AchScreen.levelText(), bx + 6, by + 32, 12f, bw - 12, k.sub) }
        else if (i.price < 0) { val q = Catalog.ach(i.need)!!; g.fit(I18n.f("도전과제 '{0}'을 달성하면 열립니다", T(q.name)), bx + 6, by + 12, 13f, bw - 12, k.text, Al.L, 600); g.fit(T(q.desc) + "  " + AchScreen.prog(q), bx + 6, by + 32, 12f, bw - 12, k.sub) }
        else if (ask >= 0) {
            // 사기 전 확인. 두 번 누르기로 잘못 사지 않게 잠깐 뒤부터 받음
            g.round(x + 10, y + vh + 4, w - 20, 50f, 8f, k.panel); g.fit(I18n.f("{0} 코인을 쓸까요?", Store.num(i.price.toLong())), x + w / 2, y + vh + 30, 16f, w - 32, k.text, Al.C, 700); val q = (bw - 8) / 2
            if (u.button("no", bx, by, q, 44f, T("취소"))) ask = -1f else if (u.button("yes", bx + q + 8, by, q, 44f, T("사기"), 1) && clock - ask > .3f) { ask = -1f; if (Store.buy(i)) { Shop.equip(a, i); a.sfx.play(Snd.Win) } else a.sfx.play(Snd.Deny) }
        }
        else { val lack = i.price - Store.coins; if (u.button("act", bx, by, bw, 44f, if (lack > 0) I18n.f("{0} 코인이 모자랍니다", Store.num(lack.toLong())) else I18n.f("{0} 코인으로 사기", Store.num(i.price.toLong())), if (lack > 0) 0 else 1)) { if (lack > 0) a.sfx.play(Snd.Deny) else ask = clock } }
    }
    private fun with(i: Item) = Skin.make(k.dark, if (i.kind == "theme") i else Shop.use("theme"), if (i.kind == "block") i else Shop.use("block"), if (i.kind == "ghost") i else Shop.use("ghost"), if (i.kind == "fx") i else Shop.use("fx"))
    private fun icon(i: Item, x: Float, y: Float, s: Float) {
        val q = with(i); g.round(x, y, s, s, 11f, if (i.kind == "theme") q.bg else q.tray)
        when (i.kind) {
            "block" -> { val t = tiles.getOrPut(i.id) { Tiles() }; val c = 14f; t.prepare(g, q, c, Opt.patterns); val o = (s - c * 3) / 2; for (v in CELLS) t.draw(g, x + o + v[0] * c, y + o + v[1] * c, c, v[2], v[3], false) }
            "theme" -> { g.frame(x + .5f, y + .5f, s - 1, s - 1, 11f, q.edge); g.round(x + 8, y + 8, s - 16, 14f, 4f, q.panel); g.round(x + 12, y + 13.5f, 17f, 3.5f, 1.7f, q.text); g.round(x + 8, y + 27, s - 16, 8f, 4f, q.accent); for (z in 0..2) g.round(x + 8 + z * 13.5f, y + 39, 10.5f, 7f, 2.5f, q.grain[z + 1]) }
            "ghost" -> { val t = tiles.getOrPut("g") { Tiles() }; val c = 14f; t.prepare(g, q, c, Opt.patterns); val ox = x + (s - c * 3) / 2; val oy = y + (s - c * 2) / 2; t.ghost(g, q, ox + c * 2, oy, c, 1, 8, .18f); t.ghost(g, q, ox, oy + c, c, 1, 2, .18f); t.ghost(g, q, ox + c, oy + c, c, 1, 3, .18f); t.ghost(g, q, ox + c * 2, oy + c, c, 1, 5, .18f) }
            "fx" -> for (z in 0 until 7) Tiles.spark(g, q, x + 6 + z * 29 % 36, y + 5 + z * 17 % 35, 9f, 1 + z % 3, z % 4 * .15f, z * 5)
            else -> glyph(i, x, y, s, q)
        }
    }
    private fun glyph(i: Item, x: Float, y: Float, s: Float, q: Skin) {
        var seed = 17; for (c in i.id) seed = seed * 31 + c.code; val live = i === sel && (a.sfx.musicOn || step < at.size); val bw = s * .09f; val gp = (s * .7f - bw * 5) / 4
        for (n in 0 until 5) { var v = .25f + (seed ushr n * 4 and 15) / 15f * .6f; if (live) v *= .7f + .3f * sin(t * (7 + n) + n * 2); val bh = s * .66f * v; g.round(x + s * .15f + n * (bw + gp), y + s / 2 - bh / 2, bw, bh, bw / 2, if (i.kind == "bgm") q.grain[1 + n % 3] else q.accent) }
    }
    private fun preview(i: Item, x: Float, y: Float, w: Float, h: Float) {
        val q = with(i); if (i.kind == "bgm" || i.kind == "sfx") { g.round(x, y, w, h, 12f, q.tray); val s = min(w, h) * .85f; glyph(i, x + (w - s) / 2, y + (h - s) / 2, s, q); return }
        g.round(x, y, w, h, 12f, q.bg); Shop.back(g, q, x, y, w, h); val c = floor(min((h - 20) / 7.4f, (w - 110) / 8) * g.s) / g.s; val bx = x + max(12f, (w - 8 * c - 104) / 2); val by = y + h - 11; val r = 7.2f; g.rect(bx, by - r * c, 8 * c, r * c, q.tray); for (z in 1 until 8 step 2) g.rect(bx + z * c, by - r * c, c, r * c, q.grid); g.round(bx - 3, by, 8 * c + 6, 3f, 1.5f, q.edge); big.prepare(g, q, c, Opt.patterns)
        for (yy in ROWS.indices) for (z in 0 until 8) { val v = ROWS[yy][z]; if (v == '.') continue; var m = 0; if (z > 0 && ROWS[yy][z - 1] == v) m = 1; if (z < 7 && ROWS[yy][z + 1] == v) m = m or 2; if (yy < ROWS.size - 1 && ROWS[yy + 1][z] == v) m = m or 4; if (yy > 0 && ROWS[yy - 1][z] == v) m = m or 8; big.draw(g, bx + z * c, by - (yy + 1) * c, c, " wtso".indexOf(v), m, v == 'w') }
        if (i.kind != "fx") { big.piece(g, Piece(8, 2), bx + 4.5f * c, by - 5.9f * c, c); if (i.kind == "ghost") for (z in 0..2) big.ghost(g, q, bx + z * c, by - 5 * c, c, 2, if (z == 0) 2 else if (z == 1) 3 else 1, .18f) }
        else for (z in 0 until 26) { val f = (t * .8f + (z % 5) * .04f) % 1.3f; if (f >= 1) continue; val tt = f * .9f; Tiles.spark(g, q, bx + z % 8 * c + (z * 53 % 100 - 50) * 1.3f * tt, by - 5 * c + (-(z * 37 % 100) * 1.2f - 20) * tt + Tiles.fall(q.fx) * tt * tt / 2, c * .34f, 1 + z % 3, f, z * 7) }
        val rx = bx + 8 * c + 14; g.round(rx, y + 12, 86f, 44f, 9f, q.panel); g.frame(rx, y + 12, 86f, 44f, 9f, q.edge); g.fit(T("점수"), rx + 9, y + 24, 10.5f, 68f, q.sub); g.fit("24,860", rx + 9, y + 42, 15f, 68f, q.text, Al.L, 800); g.round(rx, y + 62, 86f, 27f, 8f, q.accent); g.fit(T("시작"), rx + 43, y + 75.5f, 12.5f, 74f, q.onAccent, Al.C, 700)
    }
    companion object {
        private val ROWS = arrayOf("wwwwttso", "wwwtttss", "wwwwwsst", "...w.stt")
        private val CELLS = arrayOf(intArrayOf(0, 0, 1, 2), intArrayOf(1, 0, 1, 9), intArrayOf(2, 0, 3, 8), intArrayOf(0, 1, 2, 8), intArrayOf(1, 1, 1, 4), intArrayOf(2, 1, 3, 4), intArrayOf(0, 2, 2, 6), intArrayOf(1, 2, 2, 1), intArrayOf(2, 2, 4, 0))
    }
}

class AchScreen(a: App) : Screen(a) {
    private var grp = 0
    override fun back(): Boolean { a.go(HomeScreen(a)); return true }
    override fun draw(dt: Float) {
        title("도전과제", I18n.f("{0}개 가운데 {1}개 달성", Catalog.achs.size, Store.achCount)); Shop.purse(this); val full = g.w - g.left - g.right - 36; g.fit(levelText(), x0, top + 6, 13.5f, full, k.text, Al.L, 700); g.round(x0, top + 20, full, 6f, 3f, k.edge); g.round(x0, top + 20, max(6f, full * levelPart()), 6f, 3f, k.accent)
        grp = u.tabs(x0, top + 32, full, GROUPS.map { q -> T(q) + " ${Catalog.achs.count { it.group == q && Store.achDone(it.id) }}/${Catalog.achs.count { it.group == q }}" }, grp); val l = Catalog.achs.filter { it.group == GROUPS[grp] }.sortedBy { if (Store.achDone(it.id)) 1 else 0 }; val top = top + 84; val cols = if (full > 560) 2 else 1; val c = (full - (cols - 1) * 8) / cols; val h = 76f; val y = u.scrollBegin("ach$grp", x0, top, full, g.h - top - g.bottom - 8, (l.size + cols - 1) / cols * (h + 8))
        l.forEachIndexed { i, q ->
            val x = x0 + i % cols * (c + 8); val cy = y + i / cols * (h + 8); if (cy > g.h || cy + h < top) return@forEachIndexed; val d = Store.achDone(q.id); val part = if (d) 1f else min(1.0, Store.stat(q.stat) / q.goal).toFloat(); g.round(x, cy, c, h, 14f, k.panel); g.frame(x + .5f, cy + .5f, c - 1, h - 1, 14f, if (d) k.accent else k.edge, if (d) 2f else 1f)
            if (d) { g.dot(x + 34, cy + h / 2, 20f, k.accent); g.text("✓", x + 34, cy + h / 2, 21f, k.onAccent, Al.C, 800) } else { g.ring(x + 34, cy + h / 2, 18f, k.edge, 4.5f); if (part > 0) g.arc(x + 34, cy + h / 2, 18f, -90f, 360 * part, k.accent, 4.5f); g.text("${(part * 100).toInt()}%", x + 34, cy + h / 2, 9.5f, k.sub, Al.C, 700) }
            g.fit(T(q.name), x + 66, cy + 20, 15.5f, c - 140, k.text, Al.L, 700); g.fit(T(q.desc), x + 66, cy + 40, 12f, c - 78, k.sub); val rw = "+${q.reward}"; g.text(rw, x + c - 13, cy + 20, 13.5f, if (d) k.sub else k.text, Al.R, 700); Shop.coin(g, k, x + c - 23 - g.measure(rw, 13.5f, 700), cy + 20, 6.5f)
            if (!d) { g.round(x + c - 103, cy + 57, 90f, 5f, 2.5f, k.edge); g.round(x + c - 103, cy + 57, max(5f, 90 * part), 5f, 2.5f, k.accent) }
            val gift = Catalog.gift(q); g.fit((if (d) T("달성") else prog(q)) + (if (gift != null) "  ·  " + I18n.f("보상: {0}", T(gift.name)) else ""), x + 66, cy + 59, 12f, c - (if (d) 78 else 176), if (d || gift != null) k.accent else k.text, Al.L, 600)
        }
        u.scrollEnd()
    }
    companion object {
        private val GROUPS = listOf("플레이", "실력", "모드", "수집")
        fun levelText() = I18n.f("레벨 {0}", Store.paidLevel) + "  ·  " + I18n.f("다음 레벨까지 {0}", Store.num(max(0.0, ceil(Catalog.xpAt(Store.paidLevel + 1) - Store.xp)).toLong())); fun levelPart(): Float { val b = Catalog.xpAt(Store.paidLevel); return ((Store.xp - b) / (Catalog.xpAt(Store.paidLevel + 1) - b)).toFloat().coerceIn(0f, 1f) }
        fun prog(q: Ach) = Store.num(min(q.goal, floor(Store.stat(q.stat))).toLong()) + " / " + Store.num(q.goal.toLong())
    }
}

/** 도전과제 달성 알림: 화면 위에 3초씩. 한꺼번에 많으면 하나로 묶음 */
object Toast {
    private var t1 = ""; private var t2 = ""; private var t = 9f; val on get() = t < 3.2f || Store.news.isNotEmpty(); fun clear() { Store.news.clear(); t = 9f }
    fun draw(a: App, dt: Float) {
        if (t >= 3.2f) {
            if (Store.news.isEmpty()) return
            if (Store.news.size > 3) { t1 = I18n.f("보상 {0}개를 받았습니다", Store.news.size); t2 = I18n.f("+{0} 코인", Store.news.sumOf { it.reward }); Store.news.clear() } else { val q = Store.news.removeAt(0); val gift = Catalog.gift(q); t1 = if (q.id.isEmpty()) q.name else I18n.f("도전과제 달성: {0}", T(q.name)); t2 = I18n.f("+{0} 코인", q.reward) + (if (gift != null) " · " + I18n.f("보상: {0}", T(gift.name)) else "") }
            t = 0f; a.sfx.play(Snd.Ripe)
        }
        t += dt; val al = min(1f, t * 6) * min(1f, max(0f, 3.2f - t) * 4); if (al <= 0) return; val g = a.g; val k = a.skin; val w = min(g.w - 24, max(g.measure(t1, 14.5f, 700), g.measure(t2, 12f, 600)) + 74); val x = g.w / 2 - w / 2; val y = g.top + 8 - (if (Opt.calm) 0f else (1 - min(1f, t * 6)) * 18)
        g.round(x, y, w, 54f, 16f, alpha(k.panel2, al)); g.frame(x, y, w, 54f, 16f, alpha(k.accent, al), 1.5f); g.dot(x + 29, y + 27, 15f, alpha(k.accent, al)); g.text("✓", x + 29, y + 27, 16f, alpha(k.onAccent, al), Al.C, 800); g.fit(t1, x + 54, y + 18, 14.5f, w - 66, alpha(k.text, al), Al.L, 700); g.fit(t2, x + 54, y + 38, 12f, w - 66, alpha(k.accent, al), Al.L, 600)
    }
}
