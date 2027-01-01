// 창 · 화면 갱신 · 센서(흔들기, 휙 기울이기) · 진동
package com.namulabs.stacknow

import android.app.Activity
import android.content.Context
import android.content.Intent
import android.content.res.Configuration
import android.graphics.Canvas
import android.hardware.Sensor
import android.hardware.SensorEvent
import android.hardware.SensorEventListener
import android.hardware.SensorManager
import android.net.Uri
import android.os.*
import android.view.*
import com.namulabs.stacknow.core.*
import kotlin.math.*

enum class Hap { Tick, Click, Thud, Heavy, Deny, Wave, Wood, Stone }

/** 결마다 다른 진동: 물결은 부풀었다 꺼지고, 나뭇결은 톡톡톡, 돌결은 한 번 묵직하게 */
class Haptic(c: Context) {
    private val v: Vibrator? = if (Build.VERSION.SDK_INT >= 31) (c.getSystemService(Context.VIBRATOR_MANAGER_SERVICE) as VibratorManager).defaultVibrator else @Suppress("DEPRECATION") c.getSystemService(Context.VIBRATOR_SERVICE) as? Vibrator
    private val has = v?.hasVibrator() == true; private val amp = has && v!!.hasAmplitudeControl()
    private fun one(ms: Long, a: Int) = VibrationEffect.createOneShot(ms, if (amp) a else VibrationEffect.DEFAULT_AMPLITUDE); private fun wave(t: LongArray, a: IntArray) = if (amp) VibrationEffect.createWaveform(t, a, -1) else VibrationEffect.createWaveform(t, -1)
    private val fx by lazy {
        val pre = Build.VERSION.SDK_INT >= 29; mapOf(Hap.Tick to if (pre) VibrationEffect.createPredefined(VibrationEffect.EFFECT_TICK) else one(8, 50), Hap.Click to if (pre) VibrationEffect.createPredefined(VibrationEffect.EFFECT_CLICK) else one(14, 100), Hap.Thud to one(18, 130), Hap.Heavy to if (pre) VibrationEffect.createPredefined(VibrationEffect.EFFECT_HEAVY_CLICK) else one(30, 220), Hap.Deny to wave(longArrayOf(0, 18, 40, 18), intArrayOf(0, 90, 0, 90)),
            Hap.Wave to wave(longArrayOf(0, 25, 25, 30, 25, 25), intArrayOf(0, 40, 90, 140, 80, 30)), Hap.Wood to wave(longArrayOf(0, 10, 30, 10, 30, 12), intArrayOf(0, 130, 0, 110, 0, 150)), Hap.Stone to one(48, 230))
    }
    // 시스템 응답을 기다리느라 화면이 밀리지 않게 따로. 앞의 것이 밀려 있으면 버림
    private val th by lazy { Handler(HandlerThread("haptic").apply { start() }.looper) }; @Volatile private var busy = false
    fun play(h: Hap) { if (!has || !Opt.haptic || busy) return; busy = true; th.post { runCatching { v!!.vibrate(fx[h]!!) }; busy = false } }
}

/** 창이 다시 만들어져도(글꼴 · 색 테마가 바뀔 때 등) 하던 판을 잃지 않게 액티비티와 따로 둠 */
class App(var act: MainActivity) {
    var redraw: () -> Unit = {}
    val g = Gfx(); val ui = Ui(g); val tiles = Tiles(); val sfx = Sfx(); val haptic = Haptic(act.applicationContext); var skin = Opt.skin(act); lateinit var cur: Screen; val ready get() = this::cur.isInitialized; private var fade = 1f; private var busy = false; var pad = false
    val times = FloatArray(4096); val work = FloatArray(4096); val cpu = FloatArray(4096); var frames = 0
    init { ui.k = skin; ui.onClick = { sfx.play(Snd.Click); haptic.play(Hap.Click) } }
    fun go(s: Screen) { if (this::cur.isInitialized) cur.leave(); cur = s; fade = if (Opt.calm) 0f else .5f; ui.leave(); act.lock(s.fixed); redraw() }
    fun watch(file: String, review: Boolean = false, from: () -> Screen) { runCatching { go(PlayScreen(this, Store.open(file), from).also { if (review) it.openReview() }) }.onFailure { sfx.play(Snd.Deny) } }
    fun applyOptions() { Opt.save(); I18n.init(act, Opt.lang); skin = Opt.skin(act); ui.k = skin; sfx.sfx = Opt.sfx / 100f; sfx.music = Opt.music / 100f; Shop.sound(this); act.bars(); act.sensors(); redraw() }
    /** 한 줄 입력 창 (주소 · 이름) */
    fun ask(title: String, value: String, max: Int, done: (String) -> Unit) { val e = android.widget.EditText(act).apply { setText(value); setSelection(text.length); isSingleLine = true; filters = arrayOf(android.text.InputFilter.LengthFilter(max)) }; android.app.AlertDialog.Builder(act).setTitle(title).setView(e).setPositiveButton(android.R.string.ok) { _, _ -> done(e.text.toString().trim()); redraw() }.setNegativeButton(android.R.string.cancel, null).show() }
    fun open(url: String) { runCatching { act.startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(url))) } }
    /** 메일 앱에 앱 버전 · 기기 이름만 채워 열어 줌. 보내는 것은 사용자가 */
    fun bug() { runCatching { act.startActivity(Intent(Intent.ACTION_SENDTO, Uri.parse("mailto:kgy9948@naver.com?subject=" + Uri.encode("[JustStack ${BuildConfig.VERSION_NAME} Android]") + "&body=" + Uri.encode("\n\n---\n${Build.MANUFACTURER} ${Build.MODEL} · Android ${Build.VERSION.RELEASE}")))) }.onFailure { open("https://kgy9948.github.io/StackNow/") } }
    fun paint(c: Canvas, dt: Float): Boolean {
        val pre = cur.animating || fade > .01f || Toast.on; g.c = c; c.drawColor(skin.bg); c.save(); c.scale(g.s, g.s); Shop.back(g, skin, 0f, 0f, g.w, g.h)
        ui.dt = dt; if (!Opt.calm) Shop.clock += dt; ui.begin(); cur.draw(dt); ui.end(); Toast.draw(this, dt); if (fade > .01f) { g.rect(0f, 0f, g.w, g.h, alpha(skin.bg, fade)); fade -= dt * 6 }
        if (Opt.fps && frames > 60) { val n = min(frames, 240); var s = 0f; var m = 0f; var w = 0f; for (i in 1..n) { val t = times[(frames - i) and 4095]; s += t; m = max(m, t); w += work[(frames - i) and 4095] }; g.text(String.format(java.util.Locale.US, "%.0f fps · max %.1f · cpu %.2f ms", 1000 * n / s, m, w / n), g.left + 60, g.h - g.bottom - 4, 10f, skin.sub) }
        c.restore()
        // 움직임이 끝나는 그림은 끝나기 '바로 앞' 모습으로 그려져 있음(먼저 그리고 나중에 시간을 더하므로). 한 장 더 그려 끝 모습을 남김:
        // 이것이 없으면 새 화면이 흐린 채, 움직임이 덜 끝난 채 멈춰 있다가 다음에 만질 때에야 바뀜
        val more = pre || cur.animating || fade > .01f || Toast.on || ui.changed; val go = more || busy; busy = more; return go
    }
}

class GameView(act: MainActivity, val app: App) : View(act) {
    private var last = 0L; private var playTouch = false; private var finger = -1; private var edgeOn = false
    /** 시험(debug): 손가락 신호가 난 때 → 그 뒤 첫 그림이 화면으로 넘어간 때 */
    private var touchedAt = 0L; private var seenAt = 0L; val lag = ArrayList<Float>(); val drawLag = ArrayList<Float>()
    init { app.redraw = { postInvalidateOnAnimation() }; isFocusable = true; isFocusableInTouchMode = true; defaultFocusHighlightEnabled = false; keepScreenOn = false }
    override fun onSizeChanged(w: Int, h: Int, ow: Int, oh: Int) { app.g.size(w, h, resources.displayMetrics.density); insets(rootWindowInsets); app.ui.cancel(); edgeOn = false; if (app.ready) { app.cur.resized(); edges() } }
    /** 게임 중에는 화면 옆을 쓸어도 뒤로 가지 않게 (판 옆 단추를 누르다 나가는 일이 없도록). 멈추면 원래대로 */
    private fun edges() { if (Build.VERSION.SDK_INT < 29 || width == 0) return; val on = (app.cur as? PlayScreen)?.playing == true; if (on == edgeOn) return; edgeOn = on; val e = (44 * resources.displayMetrics.density).toInt(); systemGestureExclusionRects = if (on) listOf(android.graphics.Rect(0, 0, e, height), android.graphics.Rect(width - e, 0, width, height)) else emptyList() }
    fun insets(i: WindowInsets?) {
        if (i == null || app.g.w == 0f) return; val s = app.g.s; var l = 0; var t = 0; var r = 0; var b = 0
        if (Build.VERSION.SDK_INT >= 30) { val q = i.getInsets(WindowInsets.Type.systemBars() or WindowInsets.Type.displayCutout()); l = q.left; t = q.top; r = q.right; b = q.bottom } else { @Suppress("DEPRECATION") run { l = i.systemWindowInsetLeft; t = i.systemWindowInsetTop; r = i.systemWindowInsetRight; b = i.systemWindowInsetBottom }; if (Build.VERSION.SDK_INT >= 28) i.displayCutout?.let { l = max(l, it.safeInsetLeft); t = max(t, it.safeInsetTop); r = max(r, it.safeInsetRight); b = max(b, it.safeInsetBottom) } }
        app.g.left = l / s; app.g.top = t / s; app.g.right = r / s; app.g.bottom = b / s; invalidate()
    }
    override fun onApplyWindowInsets(i: WindowInsets): WindowInsets { insets(i); return i }
    override fun onDraw(c: Canvas) {
        if (BuildConfig.DEBUG && touchedAt > 0 && Build.VERSION.SDK_INT >= 29 && isHardwareAccelerated) { val q = touchedAt; touchedAt = 0; viewTreeObserver.registerFrameCommitCallback { val v = (System.nanoTime() / 1e6 - q).toFloat(); post { lag.add(v) } } }
        val q0 = if (BuildConfig.DEBUG) seenAt.also { seenAt = 0 } else 0L
        val now = System.nanoTime(); val c0 = Debug.threadCpuTimeNanos(); val dt = if (last == 0L) .016f else (now - last) / 1e9f; last = now; val more = app.paint(c, min(dt, .25f)); keepScreenOn = app.cur is PlayScreen; edges()
        app.times[app.frames and 4095] = dt * 1000; app.work[app.frames and 4095] = (System.nanoTime() - now) / 1e6f; app.cpu[app.frames and 4095] = (Debug.threadCpuTimeNanos() - c0) / 1e6f; app.frames++; if (q0 > 0) drawLag.add((System.nanoTime() / 1e6 - q0).toFloat()); if (more) postInvalidateOnAnimation() else if (app.skin.back >= 10 && !Opt.calm) postInvalidateDelayed(45) else last = 0
    }
    override fun onTouchEvent(e: MotionEvent): Boolean {
        if (BuildConfig.DEBUG && touchedAt == 0L) { touchedAt = e.eventTime; seenAt = touchedAt }; app.pad = false; if (e.actionMasked == MotionEvent.ACTION_DOWN) { requestUnbufferedDispatch(e); playTouch = false; finger = -1 }; if (app.cur.touch(e)) { if (e.actionMasked == MotionEvent.ACTION_DOWN) playTouch = true; postInvalidateOnAnimation(); return true }; if (playTouch) return true
        // 메뉴: 마지막에 짚은 손가락을 따름 (다른 손가락이 화면에 얹혀 있어도 단추가 눌리게)
        val i = e.actionIndex; when (e.actionMasked) {
            MotionEvent.ACTION_DOWN, MotionEvent.ACTION_POINTER_DOWN -> { if (finger >= 0) app.ui.cancel(); finger = e.getPointerId(i); app.ui.touchDown(e.getX(i) / app.g.s, e.getY(i) / app.g.s) }
            MotionEvent.ACTION_MOVE -> { val q = e.findPointerIndex(finger); if (q >= 0) app.ui.touchMove(e.getX(q) / app.g.s, e.getY(q) / app.g.s) }
            MotionEvent.ACTION_UP, MotionEvent.ACTION_POINTER_UP -> if (e.getPointerId(i) == finger) { finger = -1; app.ui.touchUp(e.getX(i) / app.g.s, e.getY(i) / app.g.s) }; MotionEvent.ACTION_CANCEL -> { finger = -1; app.ui.cancel() }
        }; postInvalidateOnAnimation(); return true
    }
    override fun onKeyDown(k: Int, e: KeyEvent): Boolean { app.pad = e.isFromSource(InputDevice.SOURCE_GAMEPAD); if (e.repeatCount == 0 && app.cur.key(k, true)) { postInvalidateOnAnimation(); return true }; return e.repeatCount > 0 && k != KeyEvent.KEYCODE_BACK && k != KeyEvent.KEYCODE_VOLUME_UP && k != KeyEvent.KEYCODE_VOLUME_DOWN || super.onKeyDown(k, e) }
    override fun onKeyUp(k: Int, e: KeyEvent): Boolean = app.cur.key(k, false) || super.onKeyUp(k, e)
    private var hat = 0
    /** 게임패드의 십자키 축 */
    override fun onGenericMotionEvent(e: MotionEvent): Boolean {
        if (!e.isFromSource(InputDevice.SOURCE_JOYSTICK)) return super.onGenericMotionEvent(e); app.pad = true; val hx = e.getAxisValue(MotionEvent.AXIS_HAT_X); val hy = e.getAxisValue(MotionEvent.AXIS_HAT_Y); val sx = e.getAxisValue(MotionEvent.AXIS_X); val n = (if (hx < -.5f || sx < -.6f) 1 else 0) or (if (hx > .5f || sx > .6f) 2 else 0) or (if (hy < -.5f) 4 else 0) or (if (hy > .5f) 8 else 0); val d = n xor hat; hat = n
        for ((bit, k) in arrayOf(1 to KeyEvent.KEYCODE_DPAD_LEFT, 2 to KeyEvent.KEYCODE_DPAD_RIGHT, 4 to KeyEvent.KEYCODE_DPAD_UP, 8 to KeyEvent.KEYCODE_DPAD_DOWN)) if (d and bit != 0) app.cur.key(k, n and bit != 0); postInvalidateOnAnimation(); return true
    }
}

/** 켤 때 나오는 'Android 개발자 확인' 안내의 색 (설정의 단추도 같이 씀) */
internal fun warnLook(c: Context) = Opt.skin(c).let { FreeDroidWarn.Look(it.panel, it.text, it.sub, it.edge, if (Palette.contrast(it.accent, it.panel) >= 4.5) it.accent else it.text, 18f) }

class MainActivity : Activity(), SensorEventListener {
    private lateinit var view: GameView; private var sm: SensorManager? = null; private var on = false; private var resumed = false
    override fun onCreate(b: Bundle?) {
        super.onCreate(b); Opt.load(this); I18n.init(this, Opt.lang); AfterUpdate.korean = { !I18n.english }; AfterUpdate.seen(this); Store.load(this); Shop.init(this); Store.checkNow(); sm = getSystemService(Context.SENSOR_SERVICE) as? SensorManager; @Suppress("DEPRECATION") val old = lastNonConfigurationInstance as? App; val a = old?.also { it.act = this; it.skin = Opt.skin(this); it.ui.k = it.skin } ?: App(this); view = GameView(this, a); setContentView(view); NowBoot.play(this, b, a.skin.dark); a.sfx.sfx = Opt.sfx / 100f; a.sfx.music = Opt.music / 100f; Shop.sound(a)
        if (Build.VERSION.SDK_INT >= 28) window.attributes = window.attributes.apply { layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES }; if (Build.VERSION.SDK_INT >= 30) window.setDecorFitsSystemWindows(false)
        // 화면이 낼 수 있는 가장 높은 주사율로
        @Suppress("DEPRECATION") val d = windowManager.defaultDisplay; val cm = d.mode; d.supportedModes.filter { it.physicalWidth == cm.physicalWidth && it.physicalHeight == cm.physicalHeight }.maxByOrNull { it.refreshRate }?.let { m -> window.attributes = window.attributes.apply { preferredDisplayModeId = m.modeId } }
        if (old == null) a.go(start(a)) else lock(a.cur.fixed); bars()
        // 첫 화면에 있을 때만: 처음 설정 · 판을 하는 중에는 기다림
        FreeDroidWarn.korean = { !I18n.english }; FreeDroidWarn.attach(this, b, { warnLook(this) }, ready = { Opt.ready && a.cur is HomeScreen && !NowBoot.showing })
        Update.start(this); Update.check(false) { view.postInvalidate() }; if (Build.VERSION.SDK_INT >= 33) onBackInvokedDispatcher.registerOnBackInvokedCallback(0) { back() }
    }
    private fun start(a: App): Screen { if (BuildConfig.DEBUG) Dev.start(this, a)?.let { return it }; return if (Opt.ready) HomeScreen(a) else FirstRun(a) }
    @Deprecated("") override fun onRetainNonConfigurationInstance(): Any = view.app
    /** 플레이 중에는 방향을 고정 (흔들거나 기울일 때 화면이 돌지 않게) */
    override fun onNewIntent(i: Intent) { super.onNewIntent(i); FreeDroidWarn.newIntent(this, i) }
    fun lock(on: Boolean) { requestedOrientation = if (on) android.content.pm.ActivityInfo.SCREEN_ORIENTATION_LOCKED else android.content.pm.ActivityInfo.SCREEN_ORIENTATION_UNSPECIFIED }
    private fun back() { if (!view.app.cur.back()) finish() else view.invalidate() }
    @Deprecated("") override fun onBackPressed() = back()
    fun bars() {
        val dark = view.app.skin.dark
        if (Build.VERSION.SDK_INT >= 30) view.post { window.insetsController?.let { c -> c.hide(WindowInsets.Type.statusBars() or WindowInsets.Type.navigationBars()); c.systemBarsBehavior = WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE; val f = WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS or WindowInsetsController.APPEARANCE_LIGHT_NAVIGATION_BARS; c.setSystemBarsAppearance(if (dark) 0 else f, f) } }
        else @Suppress("DEPRECATION") run { window.decorView.systemUiVisibility = View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY or View.SYSTEM_UI_FLAG_FULLSCREEN or View.SYSTEM_UI_FLAG_HIDE_NAVIGATION or View.SYSTEM_UI_FLAG_LAYOUT_STABLE or View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN or View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION }
    }
    override fun onWindowFocusChanged(f: Boolean) { super.onWindowFocusChanged(f); if (f) bars() }
    override fun onConfigurationChanged(n: Configuration) { super.onConfigurationChanged(n); val a = view.app; I18n.init(this, Opt.lang); a.skin = Opt.skin(this); a.ui.k = a.skin; view.setBackgroundColor(0); bars(); a.ui.cancel(); view.invalidate() }
    override fun onResume() { super.onResume(); resumed = true; Update.resumed(this); view.app.sfx.resume(); sensors(); view.invalidate() }
    override fun onPause() { super.onPause(); resumed = false; view.app.cur.blur(); view.app.sfx.pause(); sensors() }

    fun sensors() {
        val want = resumed && Opt.motion; if (want == on) return; on = want; val s = sm ?: return
        if (want) for (t in intArrayOf(Sensor.TYPE_ACCELEROMETER, Sensor.TYPE_GYROSCOPE)) s.getDefaultSensor(t)?.let { s.registerListener(this, it, SensorManager.SENSOR_DELAY_GAME) } else s.unregisterListener(this)
    }
    private val shake = ShakeDetector(); private var flickAt = 0L
    override fun onSensorChanged(e: SensorEvent) {
        val t = SystemClock.uptimeMillis()
        if (e.sensor.type == Sensor.TYPE_ACCELEROMETER) { if (shake.add(e.values[0], e.values[1], e.values[2], t)) { view.app.cur.shaken(); view.invalidate(); flickAt = t } }
        else {
            // 휙 기울이기: 화면 세로축을 중심으로 빠르게 도는 순간 (흔드는 중에는 무시)
            @Suppress("DEPRECATION") val r = when (windowManager.defaultDisplay.rotation) { Surface.ROTATION_90 -> -e.values[0]; Surface.ROTATION_180 -> -e.values[1]; Surface.ROTATION_270 -> e.values[0]; else -> e.values[1] }
            if (abs(r) > 5.5f && t - flickAt > 900 && !shake.busy(t)) { flickAt = t; view.app.cur.flicked(if (r > 0) 1 else -1); view.invalidate() }
        }
    }
    override fun onAccuracyChanged(s: Sensor?, a: Int) {}
}

/** 짧게 흔들기: 0.6초 안에 방향이 세 번 뒤집히는 큰 움직임 */
class ShakeDetector {
    private val grav = FloatArray(3); private var init = false; private var axis = 0; private var sg = 0f; private var n = 0; private var first = 0L; private var last = 0L; private var fired = -2000L
    fun busy(t: Long) = t - last < 250
    fun add(x: Float, y: Float, z: Float, t: Long): Boolean {
        val v = floatArrayOf(x, y, z); if (!init) { v.copyInto(grav); init = true }; for (i in 0..2) { grav[i] += (v[i] - grav[i]) * .1f; v[i] -= grav[i] }; val m = sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]); if (m < 11f) return false
        val ax = (0..2).maxByOrNull { abs(v[it]) }!!; val s = sign(v[ax]); if (t - first > 600) { n = 0; first = t }; if (n == 0 || (ax == axis && s != sg)) { if (n == 0) first = t; n++; axis = ax; sg = s; last = t }
        if (n >= 3 && t - fired > 900) { fired = t; n = 0; return true }; return false
    }
}
