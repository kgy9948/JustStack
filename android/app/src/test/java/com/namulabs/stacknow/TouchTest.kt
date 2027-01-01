package com.namulabs.stacknow

import android.graphics.Bitmap
import android.graphics.Canvas
import android.os.SystemClock
import android.view.MotionEvent
import com.namulabs.stacknow.core.*
import org.junit.Assert.*
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.Robolectric
import org.robolectric.RobolectricTestRunner
import org.robolectric.annotation.Config as Cfg
import org.robolectric.annotation.GraphicsMode
import java.io.File
import java.time.Duration
import kotlin.math.min

/** 실제 액티비티에 실제 터치 이벤트를 넣어 조작을 확인하고, SN_SHOTS 폴더를 주면 화면 그림도 남김 */
@RunWith(RobolectricTestRunner::class)
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@Cfg(sdk = [35], qualifiers = "w400dp-h870dp-440dpi")
class TouchTest {
    private lateinit var act: MainActivity; private lateinit var v: GameView; private lateinit var app: App; private var W = 1080; private var H = 2340; private lateinit var bmp: Bitmap; private lateinit var cv: Canvas
    private fun open(w: Int = 1080, h: Int = 2340, lang: String = "ko", theme: String = "dark", f: () -> Unit = {}) {
        W = w; H = h; act = Robolectric.buildActivity(MainActivity::class.java).create().start().resume().get(); v = (act.findViewById<android.view.ViewGroup>(android.R.id.content)).getChildAt(0) as GameView; app = v.app; Update.site = "http://127.0.0.1:9"; Update.api = Update.site; Opt.lang = lang; Opt.theme = theme; Opt.ready = true; f(); app.applyOptions(); app.g.size(w, h, 2.75f); app.g.top = if (h > w) 34f else 0f; app.g.bottom = if (h > w) 16f else 0f; app.g.left = if (w > h) 34f else 0f; bmp = Bitmap.createBitmap(w, h, Bitmap.Config.ARGB_8888); cv = Canvas(bmp)
    }
    private fun run(ms: Int) { repeat(maxOf(1, ms / 16)) { SystemClock.sleep(16); app.paint(cv, .016f) } }
    private fun shot(n: String) { val d = System.getProperty("sn.shots") ?: ""; if (d.isNotEmpty()) { File(d).mkdirs(); app.paint(cv, .016f); val b = Bitmap.createScaledBitmap(bmp, W * 2 / 5, H * 2 / 5, true); File(d, "$n.png").outputStream().use { b.compress(Bitmap.CompressFormat.PNG, 100, it) } } }
    private var t0 = 0L
    private fun ev(a: Int, vararg p: Float) {
        val n = p.size / 2; val pr = Array(n) { MotionEvent.PointerProperties().apply { id = it; toolType = MotionEvent.TOOL_TYPE_FINGER } }; val c = Array(n) { i -> MotionEvent.PointerCoords().apply { x = p[i * 2] * app.g.s; y = p[i * 2 + 1] * app.g.s; pressure = 1f; size = 1f } }; if (a == MotionEvent.ACTION_DOWN) t0 = SystemClock.uptimeMillis()
        val e = MotionEvent.obtain(t0, SystemClock.uptimeMillis(), a, n, pr, c, 0, 0, 1f, 1f, 0, 0, 0x1002, 0); v.onTouchEvent(e); e.recycle()
    }
    private fun drag(x0: Float, y0: Float, x1: Float, y1: Float, ms: Int, hold: Boolean = false) { ev(0, x0, y0); val n = maxOf(2, ms / 8); for (i in 1..n) { SystemClock.sleep(8); if (i % 2 == 0) app.paint(cv, .016f); ev(2, x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n) }; if (!hold) ev(1, x1, y1); app.paint(cv, .001f) }
    private fun tap(x: Float, y: Float) { ev(0, x, y); SystemClock.sleep(50); ev(1, x, y); app.paint(cv, .001f) }
    private fun play(m: Mode = Mode.Endless, c: (Config) -> Unit = {}): PlayScreen { val p = PlayScreen(app, Opt.mode(m).apply(c)) { HomeScreen(app) }; app.go(p); app.paint(cv, .016f); run(1700); assertEquals(PlayScreen.St.Run, p.st); return p }

    @Test fun gestures() {
        open { Opt.control = 0 }; val p = play(); var g = p.s.me; val mid = app.g.w / 2; val y = app.g.h * .5f; val x0 = g.x
        drag(mid, y, mid + 80, y, 160); assertTrue("오른쪽으로 끌기 ${g.x - x0}", g.x - x0 in 3..5); val x1 = g.x; drag(mid, y, mid - 60, y, 160); assertTrue("왼쪽으로 끌기", g.x < x1)
        val r0 = g.r; tap(mid + 90, y); assertEquals("오른쪽 톡 = 오른쪽 회전", (r0 + 1) and 3, g.r); tap(mid - 90, y); assertEquals("왼쪽 톡 = 왼쪽 회전", r0, g.r)
        ev(0, mid - 40, y); SystemClock.sleep(20); ev(5 or (1 shl 8), mid - 40, y, mid + 40, y); SystemClock.sleep(40); ev(6 or (1 shl 8), mid - 40, y, mid + 40, y); ev(1, mid - 40, y); assertEquals("두 손가락 톡 = 180도", (r0 + 2) and 3, g.r)
        val cur = g.cur; drag(mid, y, mid + 6, y - 130, 90); assertEquals("위로 튕기기 = 홀드", cur, g.slots[0].p); val y2 = g.y; drag(mid, y, mid, y + 120, 600, hold = true); assertTrue("아래로 끌기 = 천천히 내리기", g.held(Act.Soft) && g.y < y2 - 3); ev(1, mid, y + 120); assertFalse(g.held(Act.Soft)); assertEquals("끌기는 놓지 않음", 0, g.pieces)
        drag(mid, y, mid, y + 150, 80); assertEquals("아래로 튕기기 = 바로 내리기 st ${p.st} ph ${g.phase} soft ${g.held(Act.Soft)} hard ${g.held(Act.Hard)} y ${g.y} log ${p.s.log.takeLast(6).map { it.code }}", 1, g.pieces); shot("play-gesture")
    }
    @Test fun phoneGimmicks() {
        open { Opt.control = 0 }; val p = play(); val g = p.s.me; g.load("wwwwwttttsss/wwwwwwtt..ss"); g.pips = 3; app.paint(cv, .016f); val f = PlayScreen::class.java.getDeclaredField("v").apply { isAccessible = true }.get(p) as BoardView
        fun cx(i: Int) = f.x + (i + .5f) * f.cell
        fun cy(i: Int) = f.y - (i + .5f) * f.cell
        ev(0, cx(4), cy(1)); run(320); assertTrue("꾹 누르면 문지르기", g.rubbing); val y = g.y; for (i in 1..12) { SystemClock.sleep(16); ev(2, cx(4) + (cx(7) - cx(4)) * i / 12, cy(1)); app.paint(cv, .016f) }; shot("rub"); assertEquals("세 칸 물듦", 2, g.rubLeft); assertEquals("그동안 멈춤", y, g.y); ev(1, cx(7), cy(1)); assertFalse(g.rubbing); assertEquals(1, g.g[g.w + 7]); assertEquals(2, g.pips); assertTrue("덩이", g.bondCount >= 1)
        val m = app.g.w / 2; val h = app.g.h * .4f; ev(0, m - 25, h); SystemClock.sleep(16); ev(5 or (1 shl 8), m - 25, h, m + 25, h); for (i in 1..10) { SystemClock.sleep(12); ev(2, m - 25 - i * 9, h, m + 25 + i * 9, h) }; assertTrue("두 손가락 벌리기 = 가르기", g.riftOn); ev(6 or (1 shl 8), m - 115, h, m + 115, h); ev(1, m - 115, h); run(300); shot("split"); assertEquals(1, g.pips)
        g.load("...s......../wts.ttsswwtt"); p.shaken(); assertEquals("흔들기 = 털기", 3, g.g[3]); assertEquals(0, g.pips); g.charge[1] = 18; g.load("w..w........"); g.riftOn = false; p.flicked(1); assertEquals("휙 기울이기 = 오른쪽으로 몰기", 1, g.g[11]); assertTrue(Player(Replay.from(p.s)).ended || p.s.log.isNotEmpty())
        val d = ShakeDetector(); var hit = 0; for (i in 0 until 60) if (d.add(if (i / 4 % 2 == 0) 22f else -22f, 0f, 9.8f, 1000L + i * 16)) hit++; assertTrue("흔들기 알아챔", hit >= 1); val q = ShakeDetector(); for (i in 0 until 200) assertFalse("걷는 흔들림은 무시", q.add(3 * kotlin.math.sin(i * .3f), 2f, 9.8f + 3 * kotlin.math.cos(i * .3f), 1000L + i * 16))
    }
    @Test fun aimAndButtons() {
        open { Opt.control = 2 }; val p = play(); val g = p.s.me; val f = PlayScreen::class.java.getDeclaredField("v").apply { isAccessible = true }.get(p) as BoardView; val yy = f.y - f.bh * .5f; fun left() = g.x + Spec.cells[g.cur.shape][g.r].minOf { it and 7 }
        ev(0, f.x + f.cell * .5f, yy); assertEquals("짚은 열로", 0, left()); SystemClock.sleep(60); val r = g.r; ev(5 or (1 shl 8), f.x + 5, yy, f.x + 100, yy); ev(6 or (1 shl 8), f.x + 5, yy, f.x + 100, yy); assertEquals("다른 손가락 톡 = 회전", (r + 1) and 3, g.r); ev(2, f.x + f.bw - 4, yy); val wide = Spec.cells[g.cur.shape][g.r].let { c -> c.maxOf { it and 7 } + 1 - c.minOf { it and 7 } }; assertEquals("끝 열로", g.w - wide, left()); app.paint(cv, .016f); shot("play-aim"); ev(1, f.x + f.bw - 4, yy); assertEquals("떼면 내려놓기", 1, g.pieces)
        ev(0, f.x + 50, yy); SystemClock.sleep(80); ev(2, f.x + 50, app.g.h - 4); ev(1, f.x + 50, app.g.h - 4); assertEquals("판 밖에서 떼면 취소", 1, g.pieces)
        Opt.control = 1; app.applyOptions(); val b = play(); val m = b.s.me; run(50); shot("play-buttons"); @Suppress("UNCHECKED_CAST") val bs = PlayScreen::class.java.getDeclaredField("btns").apply { isAccessible = true }.get(b) as List<Btn>; fun at(id: String) = bs.first { it.id == id }.let { it.x + it.w / 2 to it.y + it.h / 2 }
        val x = m.x; val (rx, ry) = at("right"); ev(0, rx, ry); run(400); ev(1, rx, ry); assertTrue("누르고 있으면 이어 움직임 ${m.x - x}", m.x - x >= 4); val (cx, cy) = at("cw"); tap(cx, cy); assertEquals(1, m.r); val (hx, hy) = at("hard"); tap(hx, hy); assertEquals(1, m.pieces)
    }
    @Test fun recreateKeepsGame() {
        val c = Robolectric.buildActivity(MainActivity::class.java).create().start().resume(); val a = ((c.get().findViewById<android.view.ViewGroup>(android.R.id.content)).getChildAt(0) as GameView).app; a.g.size(1080, 2340, 2.75f); val p = PlayScreen(a, Opt.mode(Mode.Endless)) { HomeScreen(a) }; a.go(p); assertEquals(android.content.pm.ActivityInfo.SCREEN_ORIENTATION_LOCKED, c.get().requestedOrientation)
        c.recreate(); val b = ((c.get().findViewById<android.view.ViewGroup>(android.R.id.content)).getChildAt(0) as GameView).app; assertSame(a, b); assertSame(p, b.cur); assertSame(c.get(), b.act); assertEquals("다시 만들어지면 일시정지", PlayScreen.St.Pause, p.st); b.go(HomeScreen(b)); assertEquals(android.content.pm.ActivityInfo.SCREEN_ORIENTATION_UNSPECIFIED, c.get().requestedOrientation)
    }
    /** 속도 단추: 누를 때마다 0.1, 끝까지 끌면 즉시 */
    @Test fun speedSlider() {
        open { Opt.control = 1; Opt.mv = 40f }; val g = app.g; val u = app.ui; var v = 40f; fun frame() { app.g.c = cv; cv.save(); cv.scale(g.s, g.s); u.dt = .016f; u.begin(); v = u.speed("t", 20f, 100f, 340f, "이동", "설명", "칸/초", v, 5f, 150f, true); u.end(); cv.restore() }
        frame(); u.touchDown(342f, 162f); frame(); u.touchUp(342f, 162f); frame(); assertEquals(40.1f, v, .001f); u.touchDown(38f, 162f); frame(); u.touchUp(38f, 162f); frame(); u.touchDown(38f, 162f); frame(); u.touchUp(38f, 162f); frame(); assertEquals(39.9f, v, .001f)
        u.touchDown(200f, 162f); frame(); u.touchMove(313f, 162f); frame(); u.touchUp(313f, 162f); frame(); assertEquals("끝까지 = 즉시", 0f, v, 0f); u.touchDown(38f, 162f); frame(); u.touchUp(38f, 162f); frame(); assertEquals(150f, v, 0f); val c = Opt.apply { mv = 33.3f; das = 120.5f }.ready(Config()); assertEquals(3330, c.move100); assertEquals(12050, c.das100)
    }
    /** '두 번 눌러야 바뀜' 버그: 저절로 움직이지 않는 화면에서 누름을 처리했으면 반드시 한 번 더 그림을 요청 · 빠른 두 번 누르기도 둘 다 처리 */
    @Test fun oneTapIsEnough() {
        open { Opt.control = 0; Opt.calm = true }; app.go(ModeScreen(app, Mode.Versus)); run(400); val (x, y) = btn("who0"); run(100); assertFalse("가만히 있을 때는 그리지 않음", app.paint(cv, .016f)); ev(0, x, y); ev(1, x, y); assertTrue("바뀐 뒤 다시 그림", app.paint(cv, .016f)); assertEquals(0, Opt.mode(Mode.Versus).foe)
        val (x1, y1) = btn("who1"); app.paint(cv, .016f); ev(0, x1, y1); ev(1, x1, y1); app.paint(cv, .016f); app.paint(cv, .016f); val (fx, fy) = btn("foe3"); val (wx, wy) = btn("wid2"); ev(0, fx, fy); ev(1, fx, fy); ev(0, wx, wy); ev(1, wx, wy); var n = 0; while (app.paint(cv, .016f) && n++ < 9) {}; val c = Opt.mode(Mode.Versus); assertEquals("먼저 누른 것", 4, c.foe); assertEquals("바로 이어 누른 것", 16, c.width)
    }
    /** 폰 화면에서 네트워크 대전: 들어온 사람 쪽 끝을 엔진으로 흉내 */
    @Test fun netScreen() {
        open { Opt.control = 0 }; val h = NetHost("방", SetKind.Four, 0, true); var other: NetLink? = null; val th = kotlin.concurrent.thread { other = NetLink.join(java.net.InetSocketAddress("127.0.0.1", h.port), "나무") }; var i = 0; while (i++ < 500 && (h.link == null || other == null)) Thread.sleep(10); th.join()
        val m = NetMatch(h.link!!); m.open(Config(mode = Mode.Versus, foe = 0, seed = 5, set = SetKind.Four), Opt.speeds(Config())); val o = NetMatch(other!!); val my = Config(); i = 0; while (i++ < 300 && !o.pump(my)) Thread.sleep(5); val p = PlayScreen(app, m) { HomeScreen(app) }; app.go(p); app.paint(cv, .016f); val bot = Bot(3, 1).apply { pace = 60; press = { a, d -> if (d) o.s!!.press(a) else o.s!!.release(a) } }
        fun both(ms: Int) { repeat(ms / 16) { SystemClock.sleep(16); for (q in 0 until 4) if (!o.s!!.ended) { bot.step(o.s!!.me); o.s!!.step(); o.s!!.me.events.clear() }; o.pump(my); o.s!!.foe!!.events.clear(); other!!.flush(); app.paint(cv, .016f); Thread.sleep(1) } }
        both(3300); assertEquals(PlayScreen.St.Run, p.st); both(4000); shot("net"); assertTrue("상대 판이 보임", p.s.foe!!.pieces > 3); p.back(); both(100); shot("net-menu"); assertEquals("멈추지 않음", PlayScreen.St.Run, p.st); p.back(); val y = app.g.h * .5f; val mid = app.g.w / 2; i = 0; while (i++ < 60 && !p.s.ended) { drag(mid, y, mid, y + 150, 60); both(48) }; assertEquals("졌음", 2, p.s.winner); assertEquals(1, o.s!!.winner); both(1500); shot("net-end"); o.link.close(); i = 0; while (i++ < 100 && !m.lost) { Thread.sleep(10); app.paint(cv, .016f) }; assertTrue(m.lost); h.close()
    }
    /** 화면 크기 · 방향 · 조작 방식 · 모드마다 단추가 화면 안에 있고 서로 겹치지 않는지 */
    @Test fun layoutsDoNotOverlap() {
        val bad = LinkedHashSet<String>()
        for ((w, h) in listOf(1080 to 1920, 1080 to 2340, 1440 to 3200, 1080 to 2640, 1600 to 2560, 2340 to 1080, 1920 to 1080, 2560 to 1600, 2208 to 1840)) { open(w, h); for (c in 0..2) for (left in listOf(false, true)) for (m in listOf(Mode.Endless, Mode.Versus, Mode.Practice, Mode.Puzzle, Mode.Four, Mode.Orders)) {
            Opt.control = c; Opt.lefty = left; val p = PlayScreen(app, if (m == Mode.Puzzle) Data.puzzles[9].config(9) else Opt.mode(m)) { HomeScreen(app) }; app.go(p); p.s.me.slotsOpen = 3; app.paint(cv, .016f); val f = PlayScreen::class.java.getDeclaredField("v").apply { isAccessible = true }.get(p) as BoardView
            @Suppress("UNCHECKED_CAST") val bs = PlayScreen::class.java.getDeclaredField("btns").apply { isAccessible = true }.get(p) as List<Btn>; val at = "${w}x$h 조작$c $left $m"; if ((if (h > w) 11.5f else 10.5f) > f.cell) bad.add("$at 칸이 작음 ${f.cell}")
            for (q in bs) { if (q.x < app.g.left - 1 || q.x + q.w > app.g.w - app.g.right + 1 || q.y < app.g.top - 1 || q.y + q.h > app.g.h - app.g.bottom + 1) bad.add("$at 화면 밖 ${q.id}"); if (q.x < f.x + f.bw - 1 && f.x < q.x + q.w - 1 && q.y < f.y - 1 && f.y - f.bh < q.y + q.h - 1) bad.add("$at 판과 겹침 ${q.id}"); for (o in bs) if (o !== q && q.x < o.x + o.w - 1 && o.x < q.x + q.w - 1 && q.y < o.y + o.h - 1 && o.y < q.y + q.h - 1) bad.add("$at 겹침 ${q.id} ${o.id}") }
        } }
        assertEquals("", bad.joinToString("\n"))
    }
    /** 모든 모드를 스스로 두게 해서 끝 · 결과 · 기록 · 다시 보기까지 */
    @Test fun modesToTheEnd1() = toTheEnd(Menu.modes, 0)
    @Test fun modesToTheEnd2() { toTheEnd(listOf(Mode.Endless, Mode.Four), 1); toTheEnd(listOf(Mode.Versus, Mode.Four), 2); toTheEnd(listOf(Mode.Endless, Mode.Four, Mode.Survive), 3) }
    private fun toTheEnd(ms: List<Mode>, fam: Int) {
        open { Opt.control = 0; Opt.family = fam }
        for (m in ms) {
            if (m == Mode.Puzzle || m == Mode.Practice) continue; val n0 = Store.recent().size; val p = play(m); val y = app.g.h * .5f; val mid = app.g.w / 2; var k = 0; val rnd = java.util.Random(3)
            while (!p.s.ended && k++ < 400) { if (k < 14) { val d = rnd.nextInt(180) - 90f; drag(mid, y, mid + d, y, 60) }; drag(mid, y, mid, y + 150, 60); run(40); if (k == 12) shot("mid-$fam$m") }
            assertTrue("$m 끝남", p.s.ended); run(1200); assertEquals(PlayScreen.St.End, p.st); if (m == Mode.Four || m == Mode.Survive) shot("end-$fam$m"); val l = Store.recent(); assertEquals(Menu.fams[fam], l0(p)); assertEquals("$m 다시 보기 저장", minOf(40, n0 + 1), l.size); assertTrue("$m 다시 보기 일치", Player(l[0].second).matches())
        }
        app.watch(Store.recent()[0].first) { HomeScreen(app) }; run(600); shot("replay")
    }
    /** 1.6: 주문 · 나란히 · 오늘의 판 · 도전장 · 복기 · 이어 두기를 실제 터치로 */
    @Test fun newThings() {
        open { Opt.control = 0; Opt.rival = false }; val clip = act.getSystemService(android.content.Context.CLIPBOARD_SERVICE) as android.content.ClipboardManager; val mid = app.g.w / 2; val y = app.g.h * .5f
        fun finish(p: PlayScreen, smart: Int = 40) { val b = Bot(3, 1).apply { pace = 24; fourWide = p.s.cfg.mode == Mode.Four; press = { q, d -> if (d) p.s.press(q) else p.s.release(q) } }; var i = 0; while (i++ < 60000 && p.s.me.pieces < smart && !p.s.ended) { b.step(p.s.me); p.s.step(); if (i % 40 == 0) app.paint(cv, .001f) }; i = 0; while (i++ < 400 && !p.s.ended) { drag(mid, y, mid, y + 150, 60); run(40) }; run(1200); assertEquals(PlayScreen.St.End, p.st) }
        app.go(HomeScreen(app)); run(200); shot("home"); press("m5"); assertTrue(app.cur is ModeScreen); shot("mode-orders"); press("start"); var p = app.cur as PlayScreen; assertEquals(Mode.Orders, p.s.cfg.mode); assertNull(p.rival); run(1700); val bot = Bot(4, 1).apply { pace = 24; press = { q, d -> if (d) p.s.press(q) else p.s.release(q) } }; while (p.s.me.pieces < 30) { bot.step(p.s.me); p.s.step() }; run(300); shot("orders"); finish(p); shot("orders-end")
        val key = p.s.cfg.key(); assertEquals(1, Store.top(key).size); press("dare"); val t = Ticket.read(clip.primaryClip!!.getItemAt(0).text.toString())!!; assertEquals(p.s.me.score, t.value); assertEquals(p.s.start.seed, t.cfg.seed); val seed = t.cfg.seed
        Opt.rival = true; press("again"); assertNotNull("최고 기록과 나란히", p.rival); assertNotEquals(seed, p.s.start.seed); run(2600); drag(mid, y, mid, y + 150, 60); run(1500); assertEquals(p.s.me.tick, p.rival!!.s.me.tick); shot("rival"); finish(p, 0); press("quit"); app.go(HomeScreen(app)); run(100)
        press("daily"); assertTrue(app.cur is DailyScreen); shot("daily"); val day = Daily.day(); val want = Daily.of(day); press("start"); p = app.cur as PlayScreen; assertEquals(want.seed, p.s.start.seed); assertEquals(want.key(), p.s.cfg.key()); run(1700); finish(p); shot("daily-end"); assertEquals(1, Store.day(day, false)!!.tries); assertTrue(Store.top(want.key()).isEmpty()); press("again"); assertEquals(want.seed, p.s.start.seed); run(1700); finish(p, 0); assertEquals(2, Store.day(day, false)!!.tries); press("quit"); assertTrue(app.cur is DailyScreen)
        clip.setPrimaryClip(android.content.ClipData.newPlainText("", "이것 좀 이겨 봐 " + Ticket.make(t.cfg, t.value))); press("paste"); run(100); shot("dare"); press("dare"); p = app.cur as PlayScreen; assertEquals(seed, p.s.start.seed); val n = Store.top(key).size; run(1700); finish(p); assertEquals("도전장은 기록에 넣지 않음", n, Store.top(key).size); shot("dare-end"); app.go(DailyScreen(app)); clip.setPrimaryClip(android.content.ClipData.newPlainText("", "안녕")); press("paste"); shot("dare-bad")
        // 복기
        var file: String? = null; var sd = 3L; while (file == null && sd < 60) { val s = Session(Opt.ready(Config()).copy(seed = sd++)); val b = Bot(1, sd - 1).apply { pace = 170; press = { q, d -> if (d) s.press(q) else s.release(q) } }; while (!s.ended && s.me.tick < 240 * 220) { b.step(s.me); s.step(); s.me.events.clear() }; s.giveUp(); if (Review.run(Replay.from(s)).count { !it.good } >= 2) file = Store.finish(s).second }
        app.watch(file!!) { HomeScreen(app) }; run(300); p = app.cur as PlayScreen; shot("replay2"); press("rev"); var i = 0; while (i++ < 9000 && p.review!!.moments == null) { Thread.sleep(10); app.paint(cv, .016f) }; val r = p.review!!; assertTrue(r.moments!!.size >= 2); shot("review"); press("rnext"); while (r.now!!.good) press("rnext"); assertNotNull(r.view); shot("review-spot"); val rem = r.view!!.removed; press("drop"); run(900); assertEquals("놓아 보기", r.now!!.cells, r.view!!.removed - rem); shot("review-drop")
        val plays = Store.total("plays"); press("cont"); val on = app.cur as PlayScreen; assertEquals(Mode.Practice, on.s.cfg.mode); val n0 = on.s.me.pieces; assertTrue(n0 > 0); drag(mid, y, mid, y + 150, 60); run(300); assertEquals(n0 + 1, on.s.me.pieces); shot("continued"); on.back(); run(100); press("quit"); assertSame("다시 보기로 돌아옴", p, app.cur); assertEquals(plays, Store.total("plays"), 0.0); val k0 = p.s.me.tick; press("rp"); run(600); assertNull(r.view); assertTrue(p.s.me.tick > k0)
        // 업데이트: 이 게임의 릴리스 주소 · SHA-256
        assertTrue(Update.ours("https://github.com/kgy9948/JustStack/releases/download/v1.6.0/JustStack-1.6.0.apk")); for (u in listOf("https://github.com/kgy9948/Other/releases/download/v1/JustStack-1.6.0.apk", "https://github.com/kgy9948/JustStack/raw/main/a.apk", "https://github.com.evil.net/kgy9948/JustStack/releases/download/v1/a.apk", "http://github.com/kgy9948/JustStack/releases/download/v1/a.apk")) assertFalse(u, Update.ours(u))
        val js = { d: String -> org.json.JSONArray("[{\"tag_name\":\"v9.9.9\",\"assets\":[{\"name\":\"JustStack-9.9.9.apk\",\"browser_download_url\":\"x\",\"size\":5,\"digest\":\"$d\"}]}]") }; assertEquals("ab".repeat(32), Update.pick(js("sha256:" + "AB".repeat(32)))!!.sha); assertEquals("", Update.pick(js("md5:12"))!!.sha); val f = File.createTempFile("stack", ".bin"); f.writeText("abc"); assertEquals("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", Update.sha256(f)); f.delete()
    }
    /** 새 화면들을 가로 · 태블릿 · 영어 · 밝은 테마로 (그림만) */
    @Test fun newLooks() {
        val file = run { open(); var out: Session? = null; var sd = 3L; while (out == null && sd < 60) { val s = Session(Opt.ready(Config()).copy(seed = sd)); val b = Bot(1, sd++).apply { pace = 170; press = { q, d -> if (d) s.press(q) else s.release(q) } }; while (!s.ended && s.me.tick < 240 * 220) { b.step(s.me); s.step(); s.me.events.clear() }; s.giveUp(); if (Review.run(Replay.from(s)).firstOrNull()?.good == false) out = s }; out!! }
        for ((w, h, n) in listOf(Triple(1080, 2340, "phone"), Triple(2340, 1080, "wide"), Triple(1600, 2560, "tablet"), Triple(2560, 1600, "tabletw"), Triple(1080, 1920, "short"))) {
            open(w, h, "en", "light") { Opt.control = 1; Opt.rival = true }; app.go(HomeScreen(app)); run(200); shot("$n-home"); app.go(DailyScreen(app).also { it.paste("JS1-080101-TG3SW0-041JAH-V9HEPW-ZRE620-00SVNG") }); run(200); shot("$n-daily"); app.go(ModeScreen(app, Mode.Orders)); run(200); shot("$n-mode")
            val c = Opt.ready(Opt.mode(Mode.Orders)); val o = Session(c); val b0 = Bot(3, 1).apply { pace = 30; press = { q, d -> if (d) o.press(q) else o.release(q) } }; while (!o.ended && o.me.tick < 240 * 40) { b0.step(o.me); o.step() }; o.giveUp(); Store.finish(o); val p = play(Mode.Orders); val b = Bot(4, 1).apply { pace = 24; press = { q, d -> if (d) p.s.press(q) else p.s.release(q) } }; while (p.s.me.pieces < 40) { b.step(p.s.me); p.s.step() }; run(200); assertNotNull(p.rival); shot("$n-orders"); p.s.giveUp(); run(1400); shot("$n-end")
            val f = Store.finish(file).second!!; app.watch(f, true) { HomeScreen(app) }; val q = app.cur as PlayScreen; var i = 0; while (i++ < 9000 && q.review!!.moments == null) { Thread.sleep(10); app.paint(cv, .016f) }; press("rnext"); run(100); shot("$n-review")
        }
    }
    @Test fun lessonsAndPuzzlesOpen() {
        open { Opt.control = 0 }; for (i in Lessons.all.indices) { app.go(PlayScreen(app, Lessons.all[i].phoneConfig(i)) { LessonScreen(app) }); run(60); if (i == 4 || i == 10) shot("lesson-$i") }
        // 폰 배우기 셋은 풀 수 있어야 함
        fun lesson(k: Int): Game { val c = Lessons.all[k].phoneConfig(k); val g = Game(c); Lessons.all[k].apply(g); g.pips = 3; assertFalse(Lessons.all[k].goal(g)); return g }; fun drop(g: Game) { g.press(Act.Hard); g.release(Act.Hard); while (g.phase == Phase.Clearing) g.step() }
        var g = lesson(10); assertTrue(g.rubStart(3 + g.w)); for (x in 4..7) g.rubTo(x + g.w); g.rubEnd(); assertTrue(Lessons.all[10].goal(g)); g = lesson(11); g.press(Act.Shake); drop(g); assertTrue(Lessons.all[11].goal(g)); g = lesson(12); g.press(Act.Split); drop(g); assertTrue(Lessons.all[12].goal(g))
        app.go(PlayScreen(app, Data.puzzles[20].config(20)) { PuzzleScreen(app) }); run(100); shot("puzzle"); Opt.family = 3; app.go(PlayScreen(app, Opt.mode(Mode.Practice)) { HomeScreen(app) }); run(100); shot("practice"); PlayScreen::class.java.getDeclaredField("palOpen").apply { isAccessible = true }.set(app.cur, true); PlayScreen::class.java.getDeclaredField("sixTab").apply { isAccessible = true }.set(app.cur, 1); run(60); shot("palette")
    }
    private fun btn(id: String): Pair<Float, Float> { app.paint(cv, .016f); return app.ui.seen[id]!! }
    private fun press(id: String) { val (x, y) = btn(id); tap(x, y); run(60) }
    /** 상점: 실제 터치로 사고 · 쓰고 · 저장 · 기록을 지워도 남는지. 화면 그림도 */
    @Test fun shopAndAchievements() {
        open { Opt.control = 0 }; assertEquals(300, Store.coins); app.go(HomeScreen(app)); run(200); press("b1"); assertTrue(app.cur is ShopScreen); shot("shop-block"); press("i5"); press("act"); assertFalse("모자라면 안 사짐", Store.owned(Catalog.get("block.neon")!!)); assertEquals(300, Store.coins)
        press("i1"); press("act"); assertEquals("사기 전에 물어봄", 300, Store.coins); shot("shop-ask"); press("no"); assertEquals(300, Store.coins); press("act"); run(400); press("yes"); assertTrue(Store.owned(Catalog.get("block.jelly")!!)); assertEquals("300 - 300 + 첫 쇼핑 30", 30, Store.coins); assertEquals("산 블록이 바로 쓰임", 1, app.skin.style); shot("shop-toast"); assertFalse("도전과제 물건은 못 삼", Store.buy(Catalog.get("block.gold")!!))
        for (i in 0 until 20) Store.markDone("puzzle", i); assertEquals(Catalog.levelOf(800.0), Store.paidLevel); val c0 = 630 + (2..Store.paidLevel).sumOf { Catalog.levelCoins(it) }; assertEquals(c0, Store.coins); Store.markDone("puzzle", 0); assertEquals("같은 퍼즐은 한 번만", c0, Store.coins); run(200)
        press("kind4"); press("i3"); assertTrue("사기 전 미리 듣기", app.sfx.musicOn); assertSame(Shop.song(Catalog.get("bgm.lofi")!!), app.sfx.song); shot("shop-bgm"); press("act"); run(400); press("yes"); assertEquals("bgm.lofi", Shop.use("bgm").id); press("kind5"); press("i1"); press("act"); run(400); press("yes"); assertEquals("sfx.soft", Shop.use("sfx").id); press("i3"); app.ui.cancel(); app.cur.back(); run(60); assertFalse(app.sfx.musicOn); assertSame("나가면 고른 소리로", Shop.pack(Catalog.get("sfx.soft")!!), app.sfx.pack)
        val c = Store.coins; Store.wipe(); assertEquals(c, Store.coins); assertTrue(Store.owned(Catalog.get("block.jelly")!!)); assertEquals(0.0, Store.stat("puzzle"), 0.0); Store.load(act); assertEquals("파일에서 다시 읽어도 같음", c, Store.coins); assertTrue(Store.achDone("puz2")); Store.checkNow(); assertEquals("다시 켜도 또 주지 않음", c, Store.coins); Store.markDone("puzzle", 3); assertEquals("지운 뒤 같은 퍼즐로 또 받지 않음", c, Store.coins); assertEquals("block.jelly", Shop.use("block").id); Toast.clear()
        app.go(ShopScreen(app, 6).apply { pick(Catalog.get("ghost.corner")!!, false) }); run(200); shot("shop-ghost"); app.go(ShopScreen(app, 7).apply { pick(Catalog.get("fx.star")!!, false) }); run(400); shot("shop-fx")
        app.go(ShopScreen(app, 1).apply { pick(Catalog.get("theme.sakura")!!, false) }); run(200); shot("shop-theme"); app.go(AchScreen(app)); run(200); shot("ach"); app.go(SettingsScreen(app)); run(200); shot("shop-settings")
        val t = Catalog.of("theme"); Catalog.of("block").forEachIndexed { i, b -> for (d in listOf(true, false)) { val p = play(); app.skin = Skin.make(d, Catalog.look.associateWith { q -> if (q == "block") b else Catalog.of(q).let { l -> l[i % l.size] } }); app.ui.k = app.skin; p.s.me.load("ww........../www.....ss../wwwwtt.sssst/wwwwttt.ssst/wwtttsswsttt/.tttssswwwtt/tttsswwww.tt"); run(100); shot("skin-${b.id}-${if (d) "dark" else "light"}") } }
        open(2340, 1080, "en", "light"); Toast.clear(); app.go(ShopScreen(app, 0)); run(200); shot("shop-wide"); app.go(AchScreen(app)); run(200); shot("ach-wide"); app.go(HomeScreen(app)); run(200); shot("home-wide")
    }
    /** 깨졌거나 모르는 값 → 처음 값 · 예전 사용자의 기록 인정 */
    @Test fun brokenAndOldSaves() {
        open(); val f = File(act.filesDir, "records.json"); fun load(t: String) { f.writeText(t); Store.load(act); Store.checkNow() }
        for (t in listOf("", "{ 깨짐", "[]", "null", """{"shop":5,"owned":[1],"ach":"x","total":null,"best":{"Endless|w12":3}}""", """{"shop":{"coins":"abc","level":"z","xp":-5}}""")) { load(t); assertEquals(t, 300, Store.coins); assertEquals(t, 1, Store.paidLevel); app.applyOptions(); app.go(AchScreen(app)); run(50); app.go(ShopScreen(app)); run(50) }
        load("""{"shop":{"coins":-50},"owned":{"block.nope":true}}"""); assertEquals(0, Store.coins); assertEquals(0.0, Store.stat("owned"), 0.0); Opt.sp.edit().putString("use.block", "block.nope").commit(); app.applyOptions(); assertEquals("block.grain", Shop.use("block").id)
        load("""{"total":{"plays":60,"lines":1200,"melted":300,"ticks":2000000,"pieces":4000}}"""); assertTrue(Store.achDone("line2") && Store.achDone("play2") && !Store.achDone("play3")); assertEquals("PC 판과 같은 레벨", 14, Store.paidLevel); assertEquals("PC 판과 같은 코인", 1830, Store.coins); assertEquals(60.0, Store.total("plays"), 0.0); Toast.clear()
    }
    private fun <T> get(p: PlayScreen, n: String): T { @Suppress("UNCHECKED_CAST") return PlayScreen::class.java.getDeclaredField(n).apply { isAccessible = true }.get(p) as T }
    private fun pad(p: PlayScreen, id: String) = get<List<Btn>>(p, "btns").first { it.id == id }
    /** 터치 어시스트를 손가락으로: 처음 설명 → 톡 치면 그 자리에 → 판 밖에서 떼면 취소 → 한 번 더 짚어 놓기 → 돌리기 · 다른 자리 · 놓기 · 홀드 단추 */
    @Test fun assistByTouch() {
        open { Opt.control = 3; Opt.asSeen = false; Opt.asAsk = false }; val p = PlayScreen(app, Opt.mode(Mode.Endless)) { HomeScreen(app) }; app.go(p); run(900); shot("assist-intro"); assertEquals("설명을 보는 동안 시작하지 않음", PlayScreen.St.Count, p.st); assertEquals(0, p.s.me.tick); press("asok"); assertTrue(Opt.asSeen); run(1700); assertEquals(PlayScreen.St.Run, p.st)
        val v = get<BoardView>(p, "v"); val g = p.s.me
        fun cx(i: Int) = v.x + (i + .5f) * v.cell
        fun cy(i: Int) = v.y - (i + .5f) * v.cell
        fun place(n: Int) { var k = 0; while (g.pieces < n && k++ < 90) run(16); assertEquals(n, g.pieces); run(250) }; shot("assist-play")
        for ((n, c) in listOf(0, 11, 6, 3, 9).withIndex()) { tap(cx(c), cy(1)); place(n + 1); assertTrue("$c 열에 놓임", (0 until 4).any { g.g[g.w * it + c] != 0 }) }
        assertTrue(p.s.cfg.assist); ev(0, cx(4), cy(2)); run(60); assertNotNull(p.sel); shot("assist-hold"); ev(2, 4f, app.g.h - 6); run(40); assertNull("판 밖", p.sel); ev(1, 4f, app.g.h - 6); run(700); assertEquals("취소", 5, g.pieces)
        // 아주 빠르게 이어 두 번: 앞 조각이 굳은 뒤 둘째도 놓임
        tap(cx(2), cy(3)); tap(cx(8), cy(3)); place(7)
        Opt.asAsk = true; app.applyOptions(); run(50); tap(cx(5), cy(3)); run(300); assertEquals("한 번 짚으면 미리 보기만", 7, g.pieces); val s1 = p.sel!!; shot("assist-ask"); val (ax, ay) = pad(p, "alt").let { it.cx to it.cy }; tap(ax, ay); run(60); assertNotNull(p.sel); assertFalse("다른 자리", s1.same(p.sel)); val r = pad(p, "rot"); tap(r.cx, r.cy); run(60); assertNotNull(p.sel); val ok = pad(p, "ok"); tap(ok.cx, ok.cy); place(8)
        tap(cx(1), cy(2)); run(60); val q = p.sel!!.cells[0]; tap(cx(q % g.w), cy(q / g.w)); place(9); val cur = g.cur; val h = pad(p, "hold2"); tap(h.cx, h.cy); run(60); assertEquals("홀드", cur, g.slots[0].p); run(200)
        p.s.giveUp(); run(1500); assertTrue(p.s.cfg.key().endsWith("-assist")); shot("assist-end"); val f = Store.recent()[0]; assertTrue(Player(f.second).matches())
        Opt.asAsk = false; app.applyOptions(); val z = play(Mode.Survive); val zv = get<BoardView>(z, "v"); tap(zv.x + zv.cell * 2.5f, zv.y - zv.cell); run(500); assertEquals(1, z.s.me.pieces); z.s.giveUp(); run(1300); assertTrue("기록 따로 ${Store.keys}", Store.keys.single().endsWith("-assist"))
        // 사람 손으로만 둔 판은 어시스트 기록이 아님
        Opt.control = 1; app.applyOptions(); val m = play(); val b = pad(m, "hard"); tap(b.cx, b.cy); run(100); assertFalse(m.s.cfg.assist)
    }
    /** 배치 바꾸기를 손가락으로: 끌기 · 판 위에 놓으면 밀려남 · 크기 · 저장 · 게임에 그대로 · 처음 배치로 */
    @Test fun editorByTouch() {
        for ((w, h) in listOf(1080 to 2340, 2340 to 1080, 1600 to 2560, 2208 to 1840)) for (c in 1..3) {
            open(w, h) { Opt.control = c; Opt.sp.edit().remove(Pads.key(c, app.g)).commit(); Opt.pad = 1f; Opt.lefty = false }; val at = "${w}x$h 조작$c"; app.go(SettingsScreen(app)); run(60); app.go(PlayScreen.editor(app) { SettingsScreen(app) }); run(120); val p = app.cur as PlayScreen; shot("edit-$w-$c"); val id = if (c == 1) "hard" else "hold2"; val v = get<BoardView>(p, "v")
            fun free() { val bs = get<List<Btn>>(p, "btns").filter { it.pad }; for (q in bs) { assertFalse("$at 판을 가림 ${q.id}", q.x < v.x + v.bw - 1 && v.x < q.x + q.w - 1 && q.y < v.y - 1 && v.y - v.bh < q.y + q.h - 1); assertTrue("$at 화면 안 ${q.id}", q.x >= app.g.left && q.x + q.w <= app.g.w - app.g.right + 1 && q.y >= app.g.top && q.y + q.h <= app.g.h - app.g.bottom + 1) } }
            val b0 = pad(p, id); drag(b0.cx, b0.cy, v.x + v.bw / 2, v.y - v.bh / 2, 200); run(60); free(); val b1 = pad(p, id); drag(b1.cx, b1.cy, b1.cx + (if (b1.cx > app.g.w / 2) -14 else 14), b1.cy + 6, 120); run(60); free()
            val k0 = Pads.read(Opt.sp.getString(Pads.key(c, app.g), "")!!); assertTrue("$at 저장됨 ${k0.keys}", id in k0); val (sx, sy) = btn("pone"); val b2 = pad(p, id); drag(sx - 60, sy, sx - 90, sy, 160); run(60); assertTrue("$at 작아짐", pad(p, id).w < b2.w - 1); free(); shot("edited-$w-$c"); val want = pad(p, id); press("pdone"); assertTrue(app.cur is SettingsScreen)
            Opt.asSeen = true; val q = play(); val got = pad(q, id); assertEquals("$at 게임에 그대로 x", want.cx, got.cx, 6f); assertEquals("$at 게임에 그대로 너비", want.w, got.w, 3f)
            app.go(PlayScreen.editor(app) { SettingsScreen(app) }); run(100); press("preset"); run(60); assertEquals("", Opt.sp.getString(Pads.key(c, app.g), "")); press("pflip"); assertTrue(Opt.lefty); app.cur.back(); run(50); assertTrue(app.cur is SettingsScreen)
        }
    }
    /** 단추 크기 0.8 ~ 1.6 · 예전 배치 · 어시스트까지 모든 화면 모양에서 겹치지 않음 */
    @Test fun bigButtonsFit() {
        val bad = LinkedHashSet<String>()
        for ((w, h) in listOf(1080 to 1920, 1080 to 2340, 1440 to 3200, 1080 to 2640, 1600 to 2560, 2340 to 1080, 1920 to 1080, 2560 to 1600, 2208 to 1840, 1840 to 2208)) { open(w, h); Opt.asSeen = true; for (z in listOf(.8f, 1.25f, 1.6f)) for (c in 1..3) for (old in listOf(false, true)) for (m in listOf(Mode.Endless, Mode.Versus, Mode.Practice, Mode.Four)) {
            if (old && c != 1) continue; Opt.pad = z; Opt.control = c; Opt.padOld = old; Opt.asAsk = m == Mode.Versus; Opt.lefty = m == Mode.Four; val p = PlayScreen(app, Opt.mode(m)) { HomeScreen(app) }; app.go(p); p.s.me.slotsOpen = 3; app.paint(cv, .016f); val f = get<BoardView>(p, "v"); val bs = get<List<Btn>>(p, "btns"); val at = "${w}x$h 조작$c 크기$z 예전$old $m"; if ((if (h > w) 11.5f else 10f) > f.cell) bad.add("$at 칸이 작음 ${f.cell}")
            for (q in bs) { if (q.pad && min(q.w, q.h) < 34f) bad.add("$at 단추가 작음 ${q.id} ${q.w}x${q.h}"); if (q.x < app.g.left - 1 || q.x + q.w > app.g.w - app.g.right + 1 || q.y < app.g.top - 1 || q.y + q.h > app.g.h - app.g.bottom + 1) bad.add("$at 화면 밖 ${q.id}"); if (q.x < f.x + f.bw - 1 && f.x < q.x + q.w - 1 && q.y < f.y - 1 && f.y - f.bh < q.y + q.h - 1) bad.add("$at 판과 겹침 ${q.id}"); for (o in bs) if (o !== q && q.x < o.x + o.w - 1 && o.x < q.x + q.w - 1 && q.y < o.y + o.h - 1 && o.y < q.y + q.h - 1) bad.add("$at 겹침 ${q.id} ${o.id}") }
        } }
        assertEquals("", bad.joinToString("\n"))
    }
    /** 나만의 색: 코드 복사 · 붙여넣기 · 엉뚱한 글 */
    @Test fun paletteCode() {
        open(); val i = Catalog.get("theme.mine")!!; Store::class.java.getDeclaredMethod("setCoins", Int::class.javaPrimitiveType).apply { isAccessible = true }.invoke(Store, 99999); assertTrue(Store.buy(i)); Shop.equip(app, i); app.go(ShopScreen(app, 1)); run(200); shot("shop-mine"); val cb = act.getSystemService(android.content.Context.CLIPBOARD_SERVICE) as android.content.ClipboardManager
        press("pcopy"); val code = cb.primaryClip!!.getItemAt(0).text.toString(); assertTrue(code, code.startsWith("NOWP1.")); val was = app.skin.bg; val q = Palette.make(20f, 1f, true); cb.setPrimaryClip(android.content.ClipData.newPlainText("t", Palette.write(q))); run(3200); press("ppaste"); assertNotEquals(was, app.skin.bg); shot("shop-mine2"); val now = app.skin.bg
        cb.setPrimaryClip(android.content.ClipData.newPlainText("t", "안녕")); run(3200); press("ppaste"); assertEquals(now, app.skin.bg); cb.setPrimaryClip(android.content.ClipData.newPlainText("t", code)); run(3200); press("ppaste"); assertEquals("되돌아옴", was, app.skin.bg)
    }
    /** '한 번 더 눌러야 반영되는' 버그: 모든 화면의 모든 누를 곳을 한 번씩 눌러, 누른 뒤 둘째 그림이 가만히 둔 끝 모습과 똑같고 그 뒤로는 더 그리지 않는지 */
    @Test fun everyTapSettles() {
        val bad = ArrayList<String>(); var n = 0; var live = 0; val skip = setOf("web", "bug", "wipe", "chk")
        open(540, 5200, "ko", "dark") { Opt.asSeen = true; Opt.sfx = 0 }; app.g.size(540, 5200, 1.3f); Store::class.java.getDeclaredMethod("setCoins", Int::class.javaPrimitiveType).apply { isAccessible = true }.invoke(Store, 999999)
        val a = Bitmap.createBitmap(W, H, Bitmap.Config.ARGB_8888); val z = Bitmap.createBitmap(W, H, Bitmap.Config.ARGB_8888); fun draw(b: Bitmap): Boolean { SystemClock.sleep(16); return app.paint(Canvas(b), .016f) }
        val l = ArrayList<Pair<String, () -> Screen>>(); l.add("home" to { HomeScreen(app) }); for (m in Menu.modes) if (m != Mode.Puzzle) l.add("mode$m" to { ModeScreen(app, m, SetKind.Four) }); l.add("settings" to { SettingsScreen(app) }); l.add("records" to { RecordScreen(app) }); l.add("help" to { HelpScreen(app) }); l.add("ach" to { AchScreen(app) }); l.add("puzzles" to { PuzzleScreen(app) }); l.add("lessons" to { LessonScreen(app) }); l.add("lobby" to { LobbyScreen(app, Config(mode = Mode.Versus, foe = 0)) { HomeScreen(app) } }); for (t in 0..12) l.add("shop$t" to { ShopScreen(app, t) }); l.add("editor" to { PlayScreen.editor(app) { SettingsScreen(app) } })
        for (c in 0..3) for ((name, make) in l) {
            if (c > 0 && name != "settings" && name != "editor") continue; fun fresh() { Opt.calm = true; Opt.control = c; Opt.music = 0; Opt.theme = "dark"; Opt.lang = "ko"; app.applyOptions(); Toast.clear(); app.go(make()); var k = 0; while (draw(a) && k++ < 40) {} }
            app.ui.seen.clear(); fresh(); val ids = app.ui.seen.filter { (_, p) -> p.first in 0f..app.g.w && p.second in 0f..app.g.h }.keys.toList()
            for (id in ids) {
                if (id in skip) continue; fresh(); val (x, y) = app.ui.seen[id] ?: continue; ev(0, x, y); draw(a); ev(1, x, y); draw(a); draw(a); Store.news.clear(); var k = 0; while (draw(z) && k++ < 60) {}; n++
                if (k >= 60) { live++; continue }; if (!a.sameAs(z) && !Toast.on) { if (bad.size < 3) { val d = System.getProperty("sn.shots") ?: ""; if (d.isNotEmpty()) for ((q, b) in listOf("a" to a, "z" to z)) File(d, "tap${bad.size}$q.png").outputStream().use { b.compress(Bitmap.CompressFormat.PNG, 100, it) } }; bad.add("$name 조작$c $id") }; if (draw(a)) bad.add("$name 조작$c $id 가만히 있는데 계속 그림")
            }
        }
        println("누른 곳 $n · 저절로 움직이는 화면으로 넘어간 것 $live"); assertTrue(n > 350); assertEquals("", bad.joinToString("\n"))
    }
    /** 느린 기기: 첫 장을 그리는 데 오래 걸려도(시간이 한꺼번에 흘러도) 멈춘 그림은 끝 모습이어야 함. 1.3 에서는 새 화면이 흐린 채 멈췄음 */
    @Test fun slowFramesStillFinish() {
        open(); val z = Bitmap.createBitmap(W, H, Bitmap.Config.ARGB_8888); for (dt in listOf(.016f, .05f, .12f, .25f)) for (s in listOf<() -> Screen>({ SettingsScreen(app) }, { ShopScreen(app) }, { RecordScreen(app) }, { ModeScreen(app, Mode.Versus) }, { HelpScreen(app) })) { app.go(s()); var k = 0; while (app.paint(cv, dt) && k++ < 200) {}; assertTrue(k < 200); app.paint(Canvas(z), dt); assertTrue("${app.cur.javaClass.simpleName} $dt", bmp.sameAs(z)) }
    }
    /** 게임 단추는 손가락이 닿는 순간 들음 (뗄 때까지 기다리지 않음) */
    @Test fun buttonsOnTouchDown() {
        open { Opt.control = 1 }; val p = play(); val g = p.s.me; fun down(id: String, f: () -> Unit) { val b = pad(p, id); ev(0, b.cx, b.cy); f(); SystemClock.sleep(30); ev(1, b.cx, b.cy); app.paint(cv, .016f) }
        val x = g.x; down("left") { assertEquals(x - 1, g.x) }; down("right") { assertEquals(x, g.x) }; val r = g.r; down("cw") { assertEquals((r + 1) and 3, g.r) }; down("ccw") { assertEquals(r, g.r) }; down("flip") { assertEquals((r + 2) and 3, g.r) }; down("soft") { assertTrue(g.held(Act.Soft)) }; val c = g.cur; down("hold2") { assertEquals(c, g.slots[0].p) }; down("hard") { assertEquals(1, g.pieces) }; run(300); down("pause") { assertEquals(PlayScreen.St.Pause, p.st) }
    }
    /** 모든 화면을 두 언어 · 두 테마 · 세 모양으로 그려 보고, 자리가 좁아 너무 작아진 글을 찾음 */
    @Test fun everyScreen() {
        val bad = java.util.TreeMap<String, Float>()
        for ((nm, w, h) in listOf(Triple("phone", 1080, 2340), Triple("wide", 2340, 1080), Triple("tab", 1600, 2560))) for ((lang, th) in listOf("ko" to "light", "en" to "dark")) {
            open(w, h, lang, th) { Opt.asSeen = true; Opt.sfx = 0 }; val n = "$nm-$lang-$th"; Toast.clear(); app.g.tiny = HashMap(); fun at(id: String, s: Screen, ms: Int = 250) { app.go(s); run(ms); shot("$n-$id"); for ((t, z) in app.g.tiny!!) if (z < 9f) bad.merge("$nm-$lang $id | $t", z) { a, b -> min(a, b) }; app.g.tiny!!.clear() }
            at("home", HomeScreen(app)); at("mode", ModeScreen(app, Mode.Versus)); at("four", ModeScreen(app, Mode.Four)); at("puzzles", PuzzleScreen(app)); at("lessons", LessonScreen(app)); at("ach", AchScreen(app)); at("update", UpdateScreen(app) { HomeScreen(app) })
            for (t in 0..2) { at("help$t", HelpScreen(app).also { HelpScreen::class.java.getDeclaredField("tab").apply { isAccessible = true }.set(it, t) }); at("rec$t", RecordScreen(app).also { RecordScreen::class.java.getDeclaredField("tab").apply { isAccessible = true }.set(it, t) }); at("first$t", FirstRun(app).also { FirstRun::class.java.getDeclaredField("step").apply { isAccessible = true }.set(it, t) }) }
            for (c in 0..3) { Opt.control = c; at("set$c", SettingsScreen(app)); if ("part1" in app.ui.seen) for (q in 1..3) { if (c == 0) { press("part$q"); shot("$n-part$q") } } else for (q in 1..3) { drag(200f, app.g.h * .8f, 200f, app.g.h * .2f, 500); run(500); if (c == 0) shot("$n-part$q") }; val p = PlayScreen(app, Opt.mode(if (c == 2) Mode.Versus else Mode.Endless)) { HomeScreen(app) }; p.auto = Bot(4, 1).apply { pace = 60 }; at("play$c", p, 6000); p.pause(); run(200); shot("$n-pause$c") }
            if ("part0" in app.ui.seen) { app.go(SettingsScreen(app)); run(50); press("part0") }
            for (t in 0..12) at("shop$t", ShopScreen(app, t), 300)
        }
        assertEquals("", bad.entries.joinToString("\n") { "${it.key} ${it.value}" })
    }
    private fun l0(p: PlayScreen) = p.s.cfg.set
    /** 영어로 바꿨을 때 번역이 빠진 문구가 없어야 함 · 메뉴 화면 그림 */
    @Test fun menusAndEnglish() {
        for ((lang, th) in listOf("ko" to "dark", "en" to "light")) { open(lang = lang, theme = th); val l = listOf<Pair<String, () -> Screen>>("home" to { HomeScreen(app) }, "mode" to { ModeScreen(app, Mode.Endless) }, "quad" to { ModeScreen(app, Mode.Versus, SetKind.Six) }, "lobby" to { LobbyScreen(app, Config(mode = Mode.Versus, foe = 0, set = SetKind.Five)) { HomeScreen(app) } }, "puzzles" to { PuzzleScreen(app) }, "lessons" to { LessonScreen(app) }, "records" to { RecordScreen(app) }, "help" to { HelpScreen(app) }, "settings" to { SettingsScreen(app) }, "first" to { FirstRun(app) }); for ((n, s) in l) { app.go(s()); run(250); shot("$lang-$n") } 
            val f = app.cur; FirstRun::class.java.getDeclaredField("step").apply { isAccessible = true }.set(f, 1); run(200); shot("$lang-first1"); val p = play(Mode.Versus); p.auto = Bot(4, 1).apply { pace = 60 }; run(6000); shot("$lang-versus"); p.pause(); run(200); shot("$lang-pause") }
        open(2340, 1080, "ko", "dark") { Opt.control = 1 }; val p = play(); p.auto = Bot(4, 1).apply { pace = 60 }; run(5000); shot("wide-play"); app.go(HomeScreen(app)); run(200); shot("wide-home"); open(1600, 2560) { Opt.control = 1 }; app.g.size(1600, 2560, 2f); play().auto = Bot(4, 1); run(3000); shot("tablet-play")
        val src = listOf("Shop.kt", "Update.kt", "Style.kt", "Palette.kt", "Screens.kt", "Play.kt", "BoardView.kt", "Store.kt", "Lobby.kt", "Daily.kt", "Review.kt").joinToString("\n") { File("src/main/java/com/namulabs/stacknow/$it").readText().lines().filter { l -> !l.contains("FreeDroidWarn.t(") && !l.contains("DateTimeFormatter") && !l.trim().startsWith("//") && !l.trim().startsWith("/**") }.joinToString("\n") }; I18n.init(act, "en")
        val miss = Regex("\"([^\"\n]*[가-힣][^\"\n]*)\"").findAll(src).map { it.groupValues[1] }.filter { '$' !in it && it !in setOf("한국어") && !I18n.has(it) }.toSet(); assertEquals("", miss.joinToString("\n")); for (i in Catalog.items) for (s in listOf(i.name, i.desc)) assertTrue(s, I18n.has(s)); for (i in Catalog.achs) for (s in listOf(i.name, i.desc)) assertTrue(s, I18n.has(s)); for (s in Catalog.achs.map { it.group }) assertTrue(s, I18n.has(s)); for (l in Lessons.all) for (s in listOf(l.title, l.text, l.goalText)) assertTrue(s, I18n.has(s))
    }
}
