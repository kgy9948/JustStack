// 새 버전: 확인 → 달라진 점 → 받기 → 파일 확인(크기 · 앱 · 서명) → 시스템 설치 창. 앱 안에서 끝남.
// 확인할 때는 사이트의 releases.json 을 먼저 읽고, 없으면 GitHub API. 사용자 · 기기 정보는 보내지 않음
package com.namulabs.stacknow

import android.app.PendingIntent
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import android.content.pm.PackageInstaller
import android.content.pm.PackageManager
import android.net.Uri
import android.os.Build
import android.provider.Settings
import org.json.JSONArray
import org.json.JSONObject
import java.io.File
import java.io.IOException
import java.net.HttpURLConnection
import java.net.URL
import kotlin.concurrent.thread
import kotlin.math.min

/** sha = 릴리스에 적힌 파일의 SHA-256 (소문자 64자, 없으면 빈 글) */
class Release(val ver: String, val notes: String, val url: String, val size: Long, val sha: String = "")

object Update {
    /** 저장소 이름. 1.4.0 부터 JustStack — 이름을 바꾸기 전에 낸 목록에는 옛 이름으로 들어 있음 */
    private val NAMES = arrayOf("JustStack", "StackNow"); private val ASSET = Regex("(JustStack|StackNow)-[\\d.]+\\.apk")
    /** 시험(debug 빌드)에서만 바꿈 */
    var site = "https://kgy9948.github.io"; var api = "https://api.github.com"
    enum class St { Idle, Checking, Latest, Found, Loading, Allow, Installing, Failed }
    @Volatile var st = St.Idle; private set; @Volatile var why = ""; private set; @Volatile var found: Release? = null; private set; @Volatile var part = 0f; private set; val latest get() = found?.ver
    private lateinit var app: Context; private var redraw: () -> Unit = {}; private var file: File? = null
    /** 사용자가 직접 확인하는 중인가: 켤 때의 조용한 확인이 끝나기 전에 화면을 열어도 결과를 알려 줌 */
    @Volatile private var loud = false

    fun start(c: Context) {
        app = c.applicationContext; File(app.cacheDir, "update").listFiles()?.forEach { if (st != St.Loading && st != St.Installing) it.delete() }
    }
    /** 앱을 켤 때(force 아님)는 여섯 시간에 한 번만, 조용히 */
    fun check(force: Boolean, done: () -> Unit) {
        redraw = done; if (force) loud = true; val sp = Opt.sp; if (!force && (!Opt.update || System.currentTimeMillis() - sp.getLong("upd.time", 0) < 6 * 3600_000L && found == null && sp.getString("upd.tag", "")!!.let { it.isEmpty() || !newer(it, BuildConfig.VERSION_NAME) })) return
        if (st == St.Checking || st == St.Loading || st == St.Installing) return; st = St.Checking
        thread(isDaemon = true, name = "update-check") {
            val r = runCatching { newest() }; val v = r.getOrNull(); sp.edit().putLong("upd.time", System.currentTimeMillis()).putString("upd.tag", v?.ver ?: "").apply()
            if (r.isFailure) { st = if (loud) St.Failed else St.Idle; why = "새 버전을 확인하지 못했습니다. 인터넷 연결을 확인해 주세요." } else if (v != null && newer(v.ver, BuildConfig.VERSION_NAME)) { found = v; st = St.Found } else { found = null; st = St.Latest }; loud = false; redraw()
        }
    }
    private fun newest(): Release? {
        runCatching { val j = JSONObject(text("$site/releases.json")); if (System.currentTimeMillis() / 1000 - j.optLong("generated") < 3 * 3600) { val repos = j.getJSONObject("repos"); for (n in NAMES) repos.optJSONArray(n)?.let { return pick(it) } } }
        var e: Throwable? = null; for (n in NAMES) try { return pick(JSONArray(text("$api/repos/kgy9948/$n/releases?per_page=6"))) } catch (x: Throwable) { e = x }; throw e!!
    }
    /** APK 가 붙은 가장 새 정식 릴리스 (PC 만 새로 낸 릴리스는 건너뜀) */
    fun pick(a: JSONArray): Release? {
        for (i in 0 until a.length()) { val r = a.getJSONObject(i); if (r.optBoolean("prerelease") || r.optBoolean("draft")) continue; val fs = r.optJSONArray("assets") ?: continue; for (k in 0 until fs.length()) { val f = fs.getJSONObject(k); if (ASSET.matches(f.optString("name"))) return Release(r.optString("tag_name").removePrefix("v"), r.optString("body"), f.getString("browser_download_url"), f.optLong("size"), sha(f.optString("digest"))) } }; return null
    }
    private val HEX = Regex("sha256:[0-9a-fA-F]{64}"); private val FROM = Regex("https://github\\.com/kgy9948/(JustStack|StackNow)/releases/download/[^/?#]+/[^/?#]+\\.apk")
    private fun sha(d: String) = if (HEX.matches(d)) d.substring(7).lowercase(java.util.Locale.ROOT) else ""
    /** 이 게임의 릴리스에서만 받음 */
    fun ours(u: String) = FROM.matches(u)
    /** 목록에 SHA-256 이 빠져 있으면 GitHub 에, 그다음 사이트 목록에 물어봄 */
    private fun digest(r: Release): String {
        if (r.sha.isNotEmpty()) return r.sha; for (n in NAMES) runCatching { pick(JSONArray(text("$api/repos/kgy9948/$n/releases?per_page=6")))?.let { if (it.ver == r.ver && it.url == r.url && it.sha.isNotEmpty()) return it.sha } }
        runCatching { val p = JSONObject(text("$site/releases.json")).getJSONObject("repos"); for (n in NAMES) p.optJSONArray(n)?.let { a -> pick(a)?.let { if (it.ver == r.ver && it.url == r.url && it.sha.isNotEmpty()) return it.sha } } }; return ""
    }
    fun sha256(f: File): String { val m = java.security.MessageDigest.getInstance("SHA-256"); f.inputStream().use { i -> val b = ByteArray(1 shl 16); while (true) { val k = i.read(b); if (k < 0) break; m.update(b, 0, k) } }; return m.digest().joinToString("") { "%02x".format(it) } }
    private fun open(u: String) = (URL(u).openConnection() as HttpURLConnection).apply { connectTimeout = 8000; readTimeout = 15000; setRequestProperty("User-Agent", "JustStack/${BuildConfig.VERSION_NAME}") }
    private fun text(u: String): String { val c = open(u); try { if (c.responseCode != 200) throw IOException("HTTP ${c.responseCode}"); return c.inputStream.bufferedReader().use { it.readText() } } finally { c.disconnect() } }

    fun download(act: MainActivity) {
        val r = found ?: return; if (st == St.Loading || st == St.Installing) return; if (!BuildConfig.DEBUG && !ours(r.url)) { fail("받을 주소가 올바르지 않습니다."); return }
        if (!act.packageManager.canRequestPackageInstalls()) { st = St.Allow; redraw(); return }
        AfterUpdate.ask(act); st = St.Loading; part = 0f; thread(isDaemon = true, name = "update-get") {
            try {
                val dir = File(app.cacheDir, "update").apply { mkdirs() }; val f = File(dir, "JustStack.apk"); val c = open(r.url)
                try { if (c.responseCode != 200) throw IOException("HTTP ${c.responseCode}"); val all = if (r.size > 0) r.size else c.contentLengthLong; if (all > 200L shl 20) throw IOException("size"); var n = 0L; c.inputStream.use { i -> f.outputStream().use { o -> val b = ByteArray(1 shl 16); while (true) { val k = i.read(b); if (k < 0) break; o.write(b, 0, k); n += k; if (n > 200L shl 20) throw IOException("size"); if (all > 0) { part = n / all.toFloat(); redraw() } } } }; if (all > 0 && n != all) throw IOException("size $n / $all") } finally { c.disconnect() }
                val want = digest(r); if (want.isEmpty()) { f.delete(); fail("새 버전의 확인 값(SHA-256)을 찾지 못해 설치하지 않았습니다. 잠시 뒤 다시 해 주세요."); return@thread }; if (sha256(f) != want) { f.delete(); fail("받은 파일이 릴리스의 것과 달라 설치하지 않았습니다. 다시 받아 주세요."); return@thread }
                val bad = verify(f, r); if (bad != null) { f.delete(); fail(bad); return@thread }; file = f; install(f)
            } catch (e: Exception) { android.util.Log.w("JustStack", "update: $e"); fail("받는 도중 끊겼습니다. 잠시 뒤 다시 해 주세요.") }
        }
    }
    private fun fail(w: String) { why = w; st = St.Failed; redraw() }
    fun again() { st = if (found != null) St.Found else St.Idle; redraw() }
    /** 받은 파일이 이 앱의, 같은 열쇠로 서명한, 더 새 버전인가 */
    private fun verify(f: File, r: Release): String? {
        val pm = app.packageManager; @Suppress("DEPRECATION") val flag = if (Build.VERSION.SDK_INT >= 28) PackageManager.GET_SIGNING_CERTIFICATES else PackageManager.GET_SIGNATURES
        @Suppress("DEPRECATION") fun signs(i: android.content.pm.PackageInfo) = (if (Build.VERSION.SDK_INT >= 28) i.signingInfo?.apkContentsSigners else i.signatures)?.map { it.toCharsString() }?.toSet().orEmpty()
        val n = pm.getPackageArchiveInfo(f.path, flag) ?: return "받은 파일이 올바른 설치 파일이 아닙니다."; val me = pm.getPackageInfo(app.packageName, flag); if (n.packageName != app.packageName) return "받은 파일이 JustStack 이 아닙니다."
        if (signs(n).isEmpty() || signs(n) != signs(me)) return "받은 파일의 서명이 달라 설치하지 않았습니다."; @Suppress("DEPRECATION") if (n.versionCode <= me.versionCode) return "받은 파일이 지금 버전보다 새것이 아닙니다."; return null
    }
    private fun install(f: File) {
        st = St.Installing; redraw(); val pi = app.packageManager.packageInstaller; val p = PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL).apply { setAppPackageName(app.packageName); setSize(f.length()) }; val id = pi.createSession(p)
        pi.openSession(id).use { s -> s.openWrite("app", 0, f.length()).use { o -> f.inputStream().use { it.copyTo(o) }; s.fsync(o) }; val name = app.packageName + ".INSTALL"; val rc = object : BroadcastReceiver() { override fun onReceive(c: Context, i: Intent) { done(i); if (i.getIntExtra(PackageInstaller.EXTRA_STATUS, 0) != PackageInstaller.STATUS_PENDING_USER_ACTION) runCatching { app.unregisterReceiver(this) } } }
            if (Build.VERSION.SDK_INT >= 33) app.registerReceiver(rc, IntentFilter(name), Context.RECEIVER_NOT_EXPORTED) else @Suppress("UnspecifiedRegisterReceiverFlag") app.registerReceiver(rc, IntentFilter(name))
            AfterUpdate.mark(app); s.commit(PendingIntent.getBroadcast(app, id, Intent(name).setPackage(app.packageName), PendingIntent.FLAG_UPDATE_CURRENT or (if (Build.VERSION.SDK_INT >= 31) PendingIntent.FLAG_MUTABLE else 0)).intentSender) }
    }
    private fun done(i: Intent) {
        when (val s = i.getIntExtra(PackageInstaller.EXTRA_STATUS, PackageInstaller.STATUS_FAILURE)) {
            PackageInstaller.STATUS_PENDING_USER_ACTION -> { @Suppress("DEPRECATION") val q = i.getParcelableExtra<Intent>(Intent.EXTRA_INTENT); if (q == null || runCatching { app.startActivity(q.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)) }.isFailure) fail("설치 창을 열지 못했습니다.") }
            PackageInstaller.STATUS_SUCCESS -> { st = St.Latest; redraw() }; PackageInstaller.STATUS_FAILURE_ABORTED -> again(); PackageInstaller.STATUS_FAILURE_STORAGE -> fail("저장 공간이 모자랍니다. 공간을 비운 뒤 다시 해 주세요.")
            else -> { android.util.Log.w("JustStack", "install $s ${i.getStringExtra(PackageInstaller.EXTRA_STATUS_MESSAGE)}"); fail("설치하지 못했습니다. 잠시 뒤 다시 해 주세요.") }
        }
    }
    fun allow(act: MainActivity) { runCatching { act.startActivity(Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:" + act.packageName))) }.onFailure { fail("설치 허용 화면을 열지 못했습니다.") } }
    /** 허용 화면에서 돌아오면 이어서 */
    fun resumed(act: MainActivity) { if (st == St.Allow && act.packageManager.canRequestPackageInstalls()) { again(); download(act) } }
    fun newer(a: String, b: String): Boolean { val x = a.split('.').map { it.toIntOrNull() ?: 0 }; val y = b.split('.').map { it.toIntOrNull() ?: 0 }; for (i in 0 until maxOf(x.size, y.size)) { val d = x.getOrElse(i) { 0 } - y.getOrElse(i) { 0 }; if (d != 0) return d > 0 }; return false }
    /** 릴리스 글에서 지금 언어 부분만: 한국어가 먼저, 'English' 제목 뒤가 영어 */
    fun notes(t: String, english: Boolean): String { val l = t.replace("\r", "").split('\n'); val i = l.indexOfFirst { Regex("#*\\s*\\**English.*", RegexOption.IGNORE_CASE).matches(it.trim()) }; val p = if (i < 0) l else if (english) l.drop(i + 1) else l.take(i); return p.filter { !Regex("\\s*-{3,}\\s*").matches(it) }.joinToString("\n") { it.replace(Regex("^#+\\s*"), "").replace(Regex("^\\s*[-*]\\s+"), "·  ").replace("**", "").replace("`", "") }.trim().take(2500) }
}

class UpdateScreen(a: App, private val from: () -> Screen) : Screen(a) {
    init { if (Update.st != Update.St.Found && Update.st != Update.St.Loading && Update.st != Update.St.Installing && Update.st != Update.St.Allow) Update.check(true) { a.redraw() } }
    private var len = 300f; override val animating get() = a.ui.moving || Update.st == Update.St.Loading || Update.st == Update.St.Checking || Update.st == Update.St.Installing; private var t = 0f
    override fun back(): Boolean { a.go(from()); return true }
    override fun draw(dt: Float) {
        t += dt; val s = Update.st; val r = Update.found; title("새 버전", I18n.f("지금 쓰는 것은 {0}", BuildConfig.VERSION_NAME)); val x = x0; val w = cw; val by = g.h - g.bottom - 72; val h = by - 12 - top
        when (s) {
            Update.St.Found, Update.St.Loading, Update.St.Allow, Update.St.Installing -> {
                val y0 = u.scrollBegin("upd", x, top, w, h, len); var y = y0; g.fit("JustStack " + r!!.ver, x, y + 16, 24f, w, k.text, Al.L, 800); y += 40; y += g.para(T("블록 · 기록 · 코인 · 다시 보기는 그대로 남습니다. 설치가 끝나면 홈 화면에서 다시 열어 주세요."), x, y, w, 13f, k.sub) + 16; val n = Update.notes(r.notes, I18n.english); if (n.isNotEmpty()) { g.text(T("달라진 점"), x, y + 8, 15f, k.accent, Al.L, 800); y += 24; y += g.para(n, x, y, w, 14f, k.text) + 10 }; len = y - y0; u.scrollEnd()
                if (s == Update.St.Found) { if (u.button("get", x, by, w, 54f, T("받아서 설치하기") + (if (r.size > 0) String.format(java.util.Locale.US, "  %.1f MB", r.size / 1048576f) else ""), 1, 17f)) Update.download(a.act) }
                else if (s == Update.St.Allow) { g.fit(T("이 앱의 설치를 한 번 허용해 주세요. 돌아오면 이어서 받습니다."), x + w / 2, by - 8, 13f, w, k.sub, Al.C); if (u.button("allow", x, by, w, 54f, T("허용 화면 열기"), 1, 17f)) Update.allow(a.act) }
                else { g.round(x, by, w, 54f, 14f, k.panel2); g.round(x, by, w * (if (s == Update.St.Loading) Update.part else 1f), 54f, 14f, alpha(k.accent, .35f)); g.fit(if (s == Update.St.Loading) I18n.f("받는 중 {0}%", (Update.part * 100).toInt()) else T("설치 창을 여는 중"), x + w / 2, by + 27, 16f, w - 20, k.text, Al.C, 700) }
            }
            else -> { val y = top + h * .32f; if (s == Update.St.Checking || s == Update.St.Idle) { for (i in 0..2) g.dot(x + w / 2 + (i - 1) * 22, y, 5f + 3 * maxOf(0f, kotlin.math.sin(t * 5 - i * .8f)), k.accent); g.fit(T("새 버전이 있는지 보고 있습니다"), x + w / 2, y + 40, 15f, w, k.sub, Al.C) } else { g.fit(T(if (s == Update.St.Latest) "이미 가장 새 버전입니다" else "잘 되지 않았습니다"), x + w / 2, y, 20f, w, k.text, Al.C, 800); if (s == Update.St.Failed) g.para(T(Update.why), x + 20, y + 24, w - 40, 14f, k.sub, 400, Al.C) }
                if (s == Update.St.Failed && u.button("retry", x, by, w, 54f, T("다시 해 보기"), 1, 17f)) { if (Update.found != null) Update.again() else Update.check(true) { a.redraw() } } }
        }
    }
}
