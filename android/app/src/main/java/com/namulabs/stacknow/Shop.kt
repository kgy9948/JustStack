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

    /** 앱을 켠 뒤 지난 초 (움직이는 배경) */
    var clock = 0f
    /** 테마 바탕 무늬: 0 나이테 1 잔물결 2 꽃잎 3 격자 */
    fun back(g: Gfx, k: Skin, x: Float, y: Float, w: Float, h: Float, t: Float = clock) {
        val c = alpha(k.edge, if (k.dark) .30f else .45f)
        when (k.back) {
            1 -> { var n = 0; var yy = y + h * .62f; while (yy < y + h) { var px = x; var py = yy + sin(n * 1.3f) * 5; var xx = x + 20; while (xx < x + w + 20) { val ny = yy + sin((xx - x) * .025f + n * 1.3f) * 5; g.line(px, py, xx, ny, c, if (n % 3 == 0) 2f else 1f); px = xx; py = ny; xx += 20 }; yy += 24; n++ } }
            2 -> for (i in 0 until 24) { val fx = x + (i * 137 % 100) / 100f * w; val fy = y + (i * 61 % 100) / 100f * h; val r = 3f + i % 4; g.dot(fx, fy, r, c); g.dot(fx + r * .8f, fy + r * .5f, r * .75f, c) }
            3 -> { val f = alpha(k.edge, if (k.dark) .17f else .25f); var q = 20f; while (q < w) { g.line(x + q, y, x + q, y + h, f); q += 40 }; q = 20f; while (q < h) { g.line(x, y + q, x + w, y + q, f); q += 40 } }
            in 10..99 -> Deco.back(g, k, k.back, if (Opt.calm) 2.5f else t, x, y, w, h)
            else -> for (i in 1 until 16) g.ring(x + w * .95f, y + h * 1.02f, i * 40f, c, if (i % 4 == 0) 2f else 1f)
        }
    }
    fun coin(g: Gfx, k: Skin, x: Float, y: Float, r: Float) { g.dot(x, y, r, (if (k.dark) 0xE8BF55 else 0xB07C12) or (0xFF shl 24)); g.ring(x, y, r * .62f, alpha(k.bg, .55f), max(1f, r * .14f)); g.ring(x, y, r * .28f, alpha(k.bg, .55f), max(1f, r * .14f)) }
    fun purse(s: Screen) { val g = s.g; val t = Store.num(Store.coins.toLong()); val w = g.measure(t, 16f, 800) + 44; val x = g.w - g.right - 16 - w; g.round(x, g.top + 18, w, 34f, 17f, s.k.panel); g.frame(x, g.top + 18, w, 34f, 17f, s.k.edge); coin(g, s.k, x + 18, g.top + 35, 9f); g.text(t, x + 33, g.top + 35, 16f, s.k.text, Al.L, 800) }
}

/** 상점. 묶음 이름 줄 → 거르기 · 차례 → 목록, 고른 것은 크게 미리 봄 (사지 않아도 보고 들을 수 있음) */
class ShopScreen(a: App, start: Int = 0) : Screen(a) {
    private var tab = start; private val sets get() = tab == Catalog.kinds.size; private val tiles = HashMap<String, Tiles>(); private val big = Tiles(); private var sel = Shop.use(Catalog.kinds[min(tab, Catalog.kinds.size - 1)]); private var pack = Catalog.sets[0]; private var t = 0f; private var step = 99; private var clock = 0f; private var ask = -1f   // 사기 전 확인을 띄운 때 (-1 = 안 띄움)
    private val at = floatArrayOf(.05f, .2f, .35f, .6f, .95f, 1.6f, 2.3f); private val what = arrayOf(Snd.Move, Snd.Move, Snd.Rotate, Snd.Drop, Snd.Clear, Snd.Hold, Snd.Echo); private var note = ""; private var noteT = 9f
    private val moves get() = !Opt.calm && (sets || sel.kind == "fx" || sel.kind == "drop" || sel.kind == "back" || sel.kind == "frame" && sel.id == "frame.neon" || sel.kind == "theme")
    override val animating get() = a.ui.moving || a.sfx.musicOn || step < at.size || ask >= 0 && clock - ask < .5f || moves || noteT < 3f
    override fun back(): Boolean { a.go(HomeScreen(a)); return true }
    private fun quiet() { a.sfx.musicOn = false; a.sfx.tension = 0f; step = 99; Shop.sound(a) }
    override fun leave() = quiet(); override fun blur() = quiet()
    /** 고르면 바로 미리 보기 · 미리 듣기 (사지 않아도) */
    fun pick(i: Item, hear: Boolean) { sel = i; ask = -1f; quiet(); if (!hear) return; if (i.kind == "bgm") { a.sfx.song = Shop.song(i); a.sfx.tension = .25f; a.sfx.musicOn = true }; if (i.kind == "sfx") { a.sfx.pack = Shop.pack(i); step = 0; t = 0f } }
    fun open(k: Int) { tab = k; ask = -1f; if (!sets) pick(Shop.use(Catalog.kinds[k]), false) else quiet() }
    fun pickSet(b: ItemSet) { pack = b; ask = -1f; quiet() }
    private fun list(): List<Item> { val l = Catalog.of(Catalog.kinds[tab]); val use = Shop.use(Catalog.kinds[tab]); val f = when (only) { 1 -> l.filter { Store.owned(it) }; 2 -> l.filter { !Store.owned(it) && it.price > 0 && it.price <= Store.coins }; 3 -> l.filter { it.price < 0 }; else -> l }; return when (order) { 1 -> f.sortedWith(compareBy({ if (Store.owned(it)) 2 else if (it.price < 0) 1 else 0 }, { it.price })); 2 -> f.sortedWith(compareBy({ if (it === use) 0 else if (Store.owned(it)) 1 else 2 })); else -> f } }
    override fun draw(dt: Float) {
        title("상점"); Shop.purse(this); t += dt; clock += dt; noteT += dt; while (step < at.size && t >= at[step]) { a.sfx.play(what[step], 2); step++ }
        val wide = g.wideScreen; val full = g.w - g.left - g.right - 36; val x0 = g.left + 18; val w = if (wide) full * .56f else full; val was = tab; val n = u.row("kind", x0, top - 6, full, TABS.map { T(it) }, tab); if (n != was) open(n); val bot = g.h - g.bottom - 12; val y0 = top + 42
        // 세로: 위에 미리 보기, 아래에 목록 · 가로: 왼쪽 목록, 오른쪽 미리 보기
        val ph = if (wide) bot - y0 else min(300f, (bot - y0) * .44f); val sx = if (wide) x0 + w + 16 else x0; val sw = if (wide) full - w - 16 else w; if (sets) setSide(sx, y0, sw, ph) else side(sx, y0, sw, ph); var ly = if (wide) y0 else y0 + ph + 10
        if (sets) { val h = 74f; val y = u.scrollBegin("shopsets", x0, ly, w, bot - ly, Catalog.sets.size * (h + 8)); Catalog.sets.forEachIndexed { i, b -> val cy = y + i * (h + 8); if (cy > g.h || cy + h < ly) return@forEachIndexed; val hit = u.card("s$i", x0, cy, w, h, b === pack); b.items.filter { it.kind != "bgm" && it.kind != "sfx" }.take(3).forEachIndexed { j, q -> icon(q, x0 + 9 + j * 38f, cy + 20, 34f) }; val tx = x0 + 128; g.fit(T(b.name), tx, cy + 24, 15.5f, w - 140, k.text, Al.L, 700); val left = b.items.count { !Store.owned(it) }; if (left == 0) g.fit(T("모두 가지고 있음"), tx, cy + 49, 12.5f, w - 140, k.sub) else { val p = b.price { Store.owned(it) }; Shop.coin(g, k, tx + 7, cy + 49, 6.5f); val pt = Store.num(p.toLong()); g.text(pt, tx + 18, cy + 49, 13.5f, if (Store.coins >= p) k.text else k.sub, Al.L, 700); g.fit(I18n.f("{0}개", left) + " · " + T("25% 싸게"), tx + 28 + g.measure(pt, 13.5f, 700), cy + 49, 12f, w - 180 - g.measure(pt, 13.5f, 700), k.accent, Al.L, 600) }; if (hit) pickSet(b) }; u.scrollEnd(); return }
        val hw = (w - 8) / 2; if (u.button("only", x0, ly, hw, 36f, T(ONLY[only]) + "  ▾", 0, 13f)) only = (only + 1) % ONLY.size; if (u.button("order", x0 + hw + 8, ly, hw, 36f, T(ORDER[order]) + "  ▾", 0, 13f)) order = (order + 1) % ORDER.size; ly += 44
        val l = list(); val use = Shop.use(Catalog.kinds[tab]); val cols = max(2, (w / 230).toInt()); val c = (w - (cols - 1) * 8) / cols; val h = 72f; val y = u.scrollBegin("shop$tab", x0, ly, w, bot - ly, (l.size + cols - 1) / cols * (h + 8)); if (l.isEmpty()) g.para(T("여기에 맞는 물건이 없습니다. 거르기를 눌러 바꿔 보세요."), x0, ly + 16, w, 13.5f, k.sub)
        l.forEachIndexed { i, it ->
            val x = x0 + i % cols * (c + 8); val cy = y + i / cols * (h + 8); if (cy > g.h || cy + h < ly) return@forEachIndexed; val hit = u.card("i$i", x, cy, c, h, it === sel); icon(it, x + 9, cy + 9, 54f); val tx = x + 72; val tw = c - 80; g.fit(T(it.name), tx, cy + 25, 15f, tw, k.text, Al.L, 700)
            val own = Store.owned(it); if (it === use) { g.dot(tx + 7, cy + 48, 7f, k.accent); g.text("✓", tx + 7, cy + 48, 9f, k.onAccent, Al.C, 800); g.fit(T("사용 중"), tx + 19, cy + 48, 12f, tw - 19, k.accent, Al.L, 700) } else if (own) g.fit(T("가지고 있음"), tx, cy + 48, 12f, tw, k.sub) else if (it.price < 0) { lock(tx + 5, cy + 48); g.fit(if (it.need != null) T("도전과제 보상") else I18n.f("레벨 {0} 보상", it.level), tx + 16, cy + 48, 12f, tw - 16, k.sub) } else { Shop.coin(g, k, tx + 7, cy + 48, 6.5f); g.text(Store.num(it.price.toLong()), tx + 18, cy + 48, 13f, if (Store.coins >= it.price) k.text else k.sub, Al.L, 700) }
            if (hit) pick(it, true)
        }
        u.scrollEnd()
    }
    private fun lock(x: Float, y: Float) { g.round(x - 5, y - 1, 10f, 7f, 2f, k.sub); g.arc(x, y - 1.5f, 3f, 180f, 180f, k.sub, 1.5f) }
    /** 묶음 하나: 들어 있는 것 · 한꺼번에 사서 쓰기 */
    private fun setSide(x: Float, y: Float, w: Float, h: Float) {
        val b = pack; g.round(x, y, w, h, 16f, k.panel); g.frame(x + .5f, y + .5f, w - 1, h - 1, 16f, k.edge); val m = Catalog.look.associateWith { q -> b.items.firstOrNull { it.kind == q } ?: Shop.use(q) }; val vh = h - 54 - 66; g.c.save(); g.c.clipRect(x + 10, y + 10, x + w - 10, y + vh); scene(Skin.make(k.dark, m), x + 10, y + 10, w - 20, vh - 10, "set"); g.c.restore()
        g.fit(T(b.name), x + 16, y + vh + 16, 18f, w - 32, k.text, Al.L, 800); g.para(b.items.joinToString(" · ") { T(it.name) }, x + 16, y + vh + 31, w - 32, 11f, k.sub); val left = b.items.filter { !Store.owned(it) }; val by = y + h - 54; val bx = x + 10; val bw = w - 20; val p = b.price { Store.owned(it) }
        if (left.isEmpty()) { val on = b.items.all { Shop.use(it.kind) === it }; if (on) u.button("act", bx, by, bw, 44f, T("사용 중"), 2) else if (u.button("act", bx, by, bw, 44f, T("한꺼번에 사용하기"), 1)) b.items.forEach { Shop.equip(a, it) } }
        else if (ask >= 0) confirm(p, x, y + vh, w, bx, by, bw) { if (Store.buy(b)) { b.items.forEach { Shop.equip(a, it) }; true } else false }
        else { val lack = p - Store.coins; if (u.button("act", bx, by, bw, 44f, if (lack > 0) I18n.f("{0} 코인이 모자랍니다", Store.num(lack.toLong())) else I18n.f("{0} 코인으로 사기", Store.num(p.toLong())), if (lack > 0) 0 else 1)) { if (lack > 0) a.sfx.play(Snd.Deny) else ask = clock } }
    }
    /** 사기 전 확인. 두 번 누르기로 잘못 사지 않게 잠깐 뒤부터 받음 */
    private fun confirm(p: Int, x: Float, y: Float, w: Float, bx: Float, by: Float, bw: Float, buy: () -> Boolean) { g.round(x + 10, y + 4, w - 20, 50f, 8f, k.panel); g.fit(I18n.f("{0} 코인을 쓸까요?", Store.num(p.toLong())), x + w / 2, y + 30, 16f, w - 32, k.text, Al.C, 700); val q = (bw - 8) / 2; if (u.button("no", bx, by, q, 44f, T("취소"))) ask = -1f else if (u.button("yes", bx + q + 8, by, q, 44f, T("사기"), 1) && clock - ask > .3f) { ask = -1f; a.sfx.play(if (buy()) Snd.Win else Snd.Deny) } }
    private fun side(x: Float, y: Float, w: Float, h: Float) {
        val i = sel; g.round(x, y, w, h, 16f, k.panel); g.frame(x + .5f, y + .5f, w - 1, h - 1, 16f, k.edge); val own = Store.owned(i); val snd = i.kind == "bgm" || i.kind == "sfx"; val mine = i.id == Palette.ID && own; val by = y + h - 54; val vh = h - 54 - 66; g.c.save(); g.c.clipRect(x + 10, y + 10, x + w - 10, y + vh); preview(i, x + 10, y + 10, w - 20, vh - 10); g.c.restore()
        if (mine) { mine(x, y + vh, w); if (i === Shop.use("theme")) { val q = (w - 28) / 2; if (u.button("ppaste", x + 10, by, q, 44f, T("코드 붙여넣기"), 0, 13.5f)) paste(); if (u.button("pcopy", x + 18 + q, by, q, 44f, T("코드 복사"), 0, 13.5f)) copy() } else if (u.button("act", x + 10, by, w - 20, 44f, T("사용하기"), 1)) Shop.equip(a, i); return }
        g.fit(T(i.name), x + 16, y + vh + 18, 18f, w - 32, k.text, Al.L, 800); val mute = i.kind == "bgm" && Opt.music == 0 || i.kind == "sfx" && Opt.sfx == 0; g.fit(T(if (mute) "설정에서 소리 크기가 0%라 들리지 않습니다" else i.desc), x + 16, y + vh + 42, 12.5f, w - 32, if (mute) k.bad else k.sub)
        var bx = x + 10; var bw = w - 20; if (snd) { val q = (w - 28) * .36f; val on = i.kind == "bgm" && a.sfx.musicOn; if (u.button("hear", bx, by, q, 44f, T(if (on) "그만 듣기" else "들어 보기"), 0, 14f)) pick(i, !on); bx += q + 8; bw -= q + 8 }
        if (i === Shop.use(i.kind)) u.button("act", bx, by, bw, 44f, T("사용 중"), 2) else if (own) { if (u.button("act", bx, by, bw, 44f, T("사용하기"), 1)) Shop.equip(a, i) }
        else if (i.price < 0 && i.need == null) { g.fit(I18n.f("레벨 {0}이 되면 열립니다", i.level), bx + 6, by + 12, 13f, bw - 12, k.text, Al.L, 600); g.fit(AchScreen.levelText(), bx + 6, by + 32, 12f, bw - 12, k.sub) }
        else if (i.price < 0) { val q = Catalog.ach(i.need)!!; g.fit(I18n.f("도전과제 '{0}'을 달성하면 열립니다", T(q.name)), bx + 6, by + 12, 13f, bw - 12, k.text, Al.L, 600); g.fit(T(q.desc) + "  " + AchScreen.prog(q), bx + 6, by + 32, 12f, bw - 12, k.sub) }
        else if (ask >= 0) confirm(i.price, x, y + vh, w, bx, by, bw) { if (Store.buy(i)) { Shop.equip(a, i); true } else false }
        else { val lack = i.price - Store.coins; if (u.button("act", bx, by, bw, 44f, if (lack > 0) I18n.f("{0} 코인이 모자랍니다", Store.num(lack.toLong())) else I18n.f("{0} 코인으로 사기", Store.num(i.price.toLong())), if (lack > 0) 0 else 1)) { if (lack > 0) a.sfx.play(Snd.Deny) else ask = clock } }
    }
    /** 나만의 색: 색조 · 진하기 두 막대 */
    private fun mine(x: Float, y: Float, w: Float) {
        if (noteT < 3f) { g.fit(note, x + w / 2, y + 30, 14f, w - 32, k.accent, Al.C, 700); return }; val h0 = Palette.hueNow; val s0 = Palette.satNow; val q = (w - 44) / 2; for (i in 0 until 24) g.rect(x + 20 + i * (q - 8) / 24, y + 23, (q - 8) / 24 + .5f, 5f, Palette.make(i * 15f, 1f, k.dark).c[6]); val h1 = u.slider("phue", x + 16, y + 0, q, T("색"), "", h0, 0f, 355f, 5f); val s1 = u.slider("psat", x + 28 + q, y + 0, q, T("진하기"), "${(s0 * 100).roundToInt()}%", s0, 0f, 1f, .05f); if (h1 != h0 || s1 != s0) { Palette.tune(h1, s1); a.applyOptions() }
    }
    private fun clip() = a.act.getSystemService(android.content.Context.CLIPBOARD_SERVICE) as android.content.ClipboardManager
    private fun say(s: String) { note = s; noteT = 0f }
    private fun paste() { val s = runCatching { clip().primaryClip?.getItemAt(0)?.coerceToText(a.act)?.toString() }.getOrNull() ?: ""; val p = Palette.paste(s); if (p == null) { a.sfx.play(Snd.Deny); say(T("복사해 둔 글이 NOWP1 팔레트 코드가 아닙니다")) } else { a.applyOptions(); say(T(if (p.dark) "어두운 화면의 색을 바꿨습니다" else "밝은 화면의 색을 바꿨습니다")) } }
    private fun copy() { runCatching { clip().setPrimaryClip(android.content.ClipData.newPlainText("NOWP1", Palette.share(k, "JustStack"))); say(T("팔레트 코드를 복사했습니다")) } }

    private fun with(i: Item) = if (i.kind in Catalog.look) Skin.make(k.dark, Catalog.look.associateWith { if (it == i.kind) i else Shop.use(it) }) else k
    private fun icon(i: Item, x: Float, y: Float, s: Float) {
        val q = with(i); val z = s / 54f; g.round(x, y, s, s, 11f * z, if (i.kind == "theme" || i.kind == "back" || i.kind == "num" || i.kind == "title") q.bg else q.tray); if (i.kind == "theme" || i.kind == "back" || i.kind == "num" || i.kind == "title") g.frame(x + .5f, y + .5f, s - 1, s - 1, 11f * z, q.edge)
        g.c.save(); g.c.clipRect(x, y, x + s, y + s); when (i.kind) {
            "block" -> { val t = tiles.getOrPut(i.id) { Tiles() }; val c = 14f * z; t.prepare(g, q, c, Opt.patterns); val o = (s - c * 3) / 2; for (v in CELLS) t.draw(g, x + o + v[0] * c, y + o + v[1] * c, c, v[2], v[3], false) }
            "theme" -> { g.round(x + 8 * z, y + 8 * z, s - 16 * z, 14f * z, 4f * z, q.panel); g.round(x + 12 * z, y + 13.5f * z, 17f * z, 3.5f * z, 1.7f * z, q.text); g.round(x + 8 * z, y + 27 * z, s - 16 * z, 8f * z, 4f * z, q.accent); for (v in 0..2) g.round(x + (8 + v * 13.5f) * z, y + 39 * z, 10.5f * z, 7f * z, 2.5f * z, q.grain[v + 1]) }
            "ghost" -> { val t = tiles.getOrPut("g") { Tiles() }; val c = 14f * z; if (q.ghost == 2) t.prepare(g, q, c, Opt.patterns); val ox = x + (s - c * 3) / 2; val oy = y + (s - c * 2) / 2; t.ghost(g, q, ox + c * 2, oy, c, 1, 8, .18f); t.ghost(g, q, ox, oy + c, c, 1, 2, .18f); t.ghost(g, q, ox + c, oy + c, c, 1, 3, .18f); t.ghost(g, q, ox + c * 2, oy + c, c, 1, 5, .18f) }
            "fx" -> for (v in 0 until 7) Tiles.spark(g, q, x + (6 + v * 29 % 36) * z, y + (5 + v * 17 % 35) * z, 9f * z, 1 + v % 3, v % 4 * .15f, v * 5)
            "back" -> if (q.back == 0 || i.num("style", 0.0) == 0.0) Shop.back(g, q, x, y, s, s, 2.5f) else Deco.back(g, q, q.back, 2.5f, x, y, s, s)
            "frame" -> Deco.frame(g, q, q.frame, x + 13 * z, x + s - 13 * z, y + 12 * z, y + s - 13 * z, 5f * z, 9f * z, q.edge, 0f, 0f)
            "drop" -> { for (v in 0..2) Deco.drop(g, q, q.drop, x + (9 + v * 12) * z, y + 4 * z, y + 34 * z, 12f * z, 1, .28f, v + 3); g.round(x + 9 * z, y + 40 * z, 36f * z, 8f * z, 2f * z, q.grain[1]) }
            "num" -> Deco.num(g, q, "27", x + s / 2, y + s / 2, 27f * z, s - 8 * z, q.text, Al.C)
            "pad" -> { val b = Btn("left", x + 8 * z, y + 13 * z, s - 16 * z, s - 26 * z, Act.Left, true); PadSkin.draw(g, q, b, false, false, 1f); g.text("‹", b.cx, b.cy - 2 * z, 22f * z, PadSkin.ink(q, b, false, false), Al.C, 800) }
            "title" -> Deco.badge(g, q, i.num("icon", 0.0).toInt(), i.num("gr", 1.0).toInt(), x + s / 2, y + s / 2, s * .33f)
            else -> glyph(i, x, y, s, q)
        }; g.c.restore()
    }
    private fun glyph(i: Item, x: Float, y: Float, s: Float, q: Skin) {
        var seed = 17; for (c in i.id) seed = seed * 31 + c.code; val live = i === sel && (a.sfx.musicOn || step < at.size); val bw = s * .09f; val gp = (s * .7f - bw * 5) / 4
        for (n in 0 until 5) { var v = .25f + (seed ushr n * 4 and 15) / 15f * .6f; if (live) v *= .7f + .3f * sin(t * (7 + n) + n * 2); val bh = s * .66f * v; g.round(x + s * .15f + n * (bw + gp), y + s / 2 - bh / 2, bw, bh, bw / 2, if (i.kind == "bgm") q.grain[1 + n % 3] else q.accent) }
    }
    private fun preview(i: Item, x: Float, y: Float, w: Float, h: Float) {
        val q = with(i); when (i.kind) {
            "bgm", "sfx" -> { g.round(x, y, w, h, 12f, q.tray); val s = min(w, h) * .85f; glyph(i, x + (w - s) / 2, y + (h - s) / 2, s, q) }
            "title" -> { g.round(x, y, w, h, 12f, q.bg); Shop.back(g, q, x, y, w, h); val r = min(h * .30f, 34f); val n = T(i.name); val m = g.measure(n, 20f, 800); val z = x + (w - r * 2 - 14 - min(m, w * .6f)) / 2; Deco.badge(g, q, i.num("icon", 0.0).toInt(), i.num("gr", 1.0).toInt(), z + r, y + h / 2, r); g.fit(n, z + r * 2 + 14, y + h / 2, 20f, w * .6f, q.text, Al.L, 800) }
            "pad" -> { g.round(x, y, w, h, 12f, q.bg); val c = min(64f, (w - 60) / 4); val z = min(56f, h * .62f); arrayOf(Act.Left to "‹", Act.Right to "›", Act.Cw to "↻", Act.Hard to "⤓").forEachIndexed { n, (act, s) -> val b = Btn("p$n", x + (w - c * 4 - 30) / 2 + n * (c + 10), y + (h - z) / 2, c, z, act, true); val on = !Opt.calm && (t * 1.4f).toInt() % 4 == n && t * 1.4f % 1 < .5f; PadSkin.draw(g, q, b, on, false, Opt.padAlpha); g.text(s, b.cx, b.cy - (if (n < 2) 3 else 0), 24f, PadSkin.ink(q, b, on, false), Al.C, 800) } }
            else -> scene(q, x, y, w, h, i.kind)
        }
    }
    /** 작은 판 하나로 모습 전체를 보여 줌: 결 셋 · 덩이 · 온결 · 내려오는 조각 · 점수 */
    private fun scene(q: Skin, x: Float, y: Float, w: Float, h: Float, kind: String) {
        g.round(x, y, w, h, 12f, q.bg); Shop.back(g, q, x, y, w, h); val c = floor(min((h - 24) / 7.4f, (w - 122) / 8) * g.s) / g.s; val bx = x + max(16f, (w - 8 * c - 112) / 2); val by = y + h - 14; val r = 7.2f; g.rect(bx, by - r * c, 8 * c, r * c, q.tray); for (z in 1 until 8 step 2) g.rect(bx + z * c, by - r * c, c, r * c, q.grid); Deco.frame(g, q, q.frame, bx, bx + 8 * c, by - r * c, by, 4f, c, q.edge, 0f, if (Opt.calm) 0f else t); big.prepare(g, q, c, Opt.patterns)
        for (yy in ROWS.indices) for (z in 0 until 8) { val v = ROWS[yy][z]; if (v == '.') continue; var m = 0; if (z > 0 && ROWS[yy][z - 1] == v) m = 1; if (z < 7 && ROWS[yy][z + 1] == v) m = m or 2; if (yy < ROWS.size - 1 && ROWS[yy + 1][z] == v) m = m or 4; if (yy > 0 && ROWS[yy - 1][z] == v) m = m or 8; big.draw(g, bx + z * c, by - (yy + 1) * c, c, " wtso".indexOf(v), m, v == 'w') }
        val cyc = t % 1.6f; if (kind == "drop" && !Opt.calm) { val on = cyc > .5f; val yy = if (on) by - 4.5f * c else by - 6.6f * c; big.piece(g, Piece(1, 1), bx + 1.5f * c, yy, c); if (on && cyc < .5f + Deco.DROP) for (z in 0..2) Deco.drop(g, q, q.drop, bx + z * c, by - 7f * c, by - 5f * c, c, 1, (cyc - .5f) / Deco.DROP, z + 2) } else if (kind != "fx") { big.piece(g, Piece(8, 2), bx + 4.5f * c, by - 5.9f * c, c); if (kind == "ghost" || kind == "set") for (z in 0..2) big.ghost(g, q, bx + z * c, by - 5 * c, c, 2, if (z == 0) 2 else if (z == 1) 3 else 1, .18f) }
        else for (z in 0 until 26) { val f = ((if (Opt.calm) .5f else t) * .8f + (z % 5) * .04f) % 1.3f; if (f >= 1) continue; val tt = f * .9f; Tiles.spark(g, q, bx + z % 8 * c + (z * 53 % 100 - 50) * 1.3f * tt, by - 5 * c + (-(z * 37 % 100) * 1.2f - 20) * tt + Tiles.fall(q.fx) * tt * tt / 2, c * .34f, 1 + z % 3, f, z * 7) }
        val rx = bx + 8 * c + 18; g.round(rx, y + 12, 86f, 44f, 9f, q.panel); g.frame(rx, y + 12, 86f, 44f, 9f, q.edge); g.fit(T("점수"), rx + 9, y + 23, 10.5f, 68f, q.sub); Deco.num(g, q, "24,860", rx + 9, y + 41, 16f, 68f, q.text, Al.L); g.round(rx, y + 62, 86f, 27f, 8f, q.accent); g.fit(T("시작"), rx + 43, y + 75.5f, 12.5f, 74f, q.onAccent, Al.C, 700)
    }
    companion object {
        val TABS = listOf("블록", "테마", "배경", "테두리", "음악", "효과음", "고스트", "효과", "자취", "숫자", "단추", "칭호", "묶음"); private val ONLY = listOf("모두 보기", "가진 것만", "지금 살 수 있는 것", "보상으로 받는 것"); private val ORDER = listOf("진열 차례", "싼 것부터", "가진 것부터"); private var only = 0; private var order = 0
        private val ROWS = arrayOf("wwwwttso", "wwwtttss", "wwwwwsst", "...w.stt")
        private val CELLS = arrayOf(intArrayOf(0, 0, 1, 2), intArrayOf(1, 0, 1, 9), intArrayOf(2, 0, 3, 8), intArrayOf(0, 1, 2, 8), intArrayOf(1, 1, 1, 4), intArrayOf(2, 1, 3, 4), intArrayOf(0, 2, 2, 6), intArrayOf(1, 2, 2, 1), intArrayOf(2, 2, 4, 0))
        fun tabOf(kind: String) = Catalog.kinds.indexOf(kind)
    }
}

class AchScreen(a: App) : Screen(a) {
    override val x0 get() = g.left + 18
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
