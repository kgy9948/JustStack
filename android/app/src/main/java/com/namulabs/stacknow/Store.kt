// 설정 · 문구 · 기록 · 다시 보기 · 새 버전 확인
package com.namulabs.stacknow

import android.content.Context
import android.content.SharedPreferences
import android.content.res.Configuration
import com.namulabs.stacknow.core.*
import org.json.JSONArray
import org.json.JSONObject
import java.io.File
import java.util.Locale
import kotlin.math.roundToInt

object I18n {
    private val en = HashMap<String, String>(); var english = false; private set
    fun init(c: Context, lang: String) {
        english = when (lang) { "ko" -> false; "en" -> true; else -> android.content.res.Resources.getSystem().configuration.locales[0].language != "ko" }
        if (en.isEmpty()) for (f in arrayOf("i18n_en.tsv", "android_en.tsv")) c.assets.open(f).bufferedReader().forEachLine { l -> val i = l.indexOf('\t'); if (i > 0 && l[0] != '#') en[l.substring(0, i)] = l.substring(i + 1).trimEnd('\r') }
    }
    fun has(s: String) = en.containsKey(s)
    fun t(s: String) = if (english) en[s] ?: s else s
    fun f(s: String, vararg a: Any): String { var r = t(s); a.forEachIndexed { i, v -> r = r.replace("{$i}", v.toString()) }; return r }
}
fun T(s: String) = I18n.t(s)

object Opt {
    lateinit var sp: SharedPreferences
    var theme = "auto"; var lang = "auto"; var control = 0; var lefty = false; var sens = 1f; var das = 130f; var mv = 40f; var sdf = 40f; var family = 0; var nick = ""; var ghost = true; var patterns = false; var calm = false; var haptic = true; var motion = true; var sfx = 80; var music = 40; var previews = 5; var fps = false; var update = true; var ready = false
    // 단추: 크기(0.8~1.6) · 진하기 · 예전 배치 · 튕기기 세기 · 저절로 굳은 직후의 바로 내리기 막기 / 어시스트: 먼저 보여 줄 자리 수 · 한 번 더 눌러 놓기 · 설명을 봤는가
    var pad = 1f; var padAlpha = 1f; var padOld = false; var flick = 1f; var guard = true; var asCount = 3; var asAsk = false; var asSeen = false; var rival = false
    fun spots(k: String) = Pads.read(sp.getString(k, "")!!); fun saveSpots(k: String, m: Map<String, Pads.Spot>) = sp.edit().apply { if (m.isEmpty()) remove(k) else putString(k, Pads.write(m)) }.apply()
    fun load(c: Context) {
        sp = c.getSharedPreferences("stacknow", Context.MODE_PRIVATE); theme = sp.getString("theme", "auto")!!; lang = sp.getString("lang", "auto")!!; control = sp.getInt("control", 0).coerceIn(0, 3); lefty = sp.getBoolean("lefty", false); sens = sp.getFloat("sens", 1f); das = sp.getFloat("das2", 130f); mv = sp.getFloat("mv", 40f); sdf = sp.getFloat("sdf", 40f); family = sp.getInt("family", 0).coerceIn(0, 3); nick = sp.getString("nick", "")!!.ifEmpty { "Stacker ${(100..999).random()}".also { sp.edit().putString("nick", it).apply() } }
        ghost = sp.getBoolean("ghost", true); patterns = sp.getBoolean("patterns", false); calm = sp.getBoolean("calm", false); haptic = sp.getBoolean("haptic", true); motion = sp.getBoolean("motion", true); sfx = sp.getInt("sfx", 80); music = sp.getInt("music", 40); previews = sp.getInt("previews", 5); fps = sp.getBoolean("fps", false); update = sp.getBoolean("update", true); ready = sp.getBoolean("ready", false)
        pad = sp.getFloat("pad", 1f).coerceIn(.8f, 1.6f); padAlpha = sp.getFloat("padAlpha", 1f).coerceIn(.3f, 1f); padOld = sp.getBoolean("padOld", false); flick = sp.getFloat("flick", 1f).coerceIn(.5f, 2f); guard = sp.getBoolean("guard", true); asCount = sp.getInt("asCount", 3).coerceIn(0, 5); asAsk = sp.getBoolean("asAsk", false); asSeen = sp.getBoolean("asSeen", false); rival = sp.getBoolean("rival", false)
    }
    fun save() = sp.edit().putString("theme", theme).putString("lang", lang).putInt("control", control).putBoolean("lefty", lefty).putFloat("sens", sens).putFloat("das2", das).putFloat("mv", mv).putFloat("sdf", sdf).putInt("family", family).putString("nick", nick).putBoolean("ghost", ghost).putBoolean("patterns", patterns).putBoolean("calm", calm).putBoolean("haptic", haptic).putBoolean("motion", motion).putInt("sfx", sfx).putInt("music", music).putInt("previews", previews).putBoolean("fps", fps).putBoolean("update", update).putBoolean("ready", ready).putFloat("pad", pad).putFloat("padAlpha", padAlpha).putBoolean("padOld", padOld).putFloat("flick", flick).putBoolean("guard", guard).putInt("asCount", asCount).putBoolean("asAsk", asAsk).putBoolean("asSeen", asSeen).putBoolean("rival", rival).apply()
    fun skin(c: Context) = if (theme == "dark" || (theme == "auto" && (c.resources.configuration.uiMode and Configuration.UI_MODE_NIGHT_MASK) == Configuration.UI_MODE_NIGHT_YES)) skinOf(true) else skinOf(false)
    private fun skinOf(dark: Boolean) = Skin.make(dark, Catalog.look.associateWith { Shop.use(it) })

    const val MAX_SPEED = 150f
    private fun key(m: Mode, s: SetKind) = "mode.$m" + Menu.famOf(s).let { if (it == SetKind.Full) "" else ".$it" }
    fun mode(m: Mode, fam: SetKind = Menu.fams[family]): Config {
        val c = Config.of(m); c.set = fam; if (m != Mode.Four && m != Mode.Practice) c.touch = true; c.assist = control == 3; val s = sp.getString(key(m, fam), "")!!; if (s.isEmpty()) return c
        for (p in s.split(';')) { val (k, x) = p.split('=').takeIf { it.size == 2 } ?: continue; val v = x.toIntOrNull() ?: continue; val b = v == 1
            when (k) { "w" -> if (m != Mode.Four && (v == 8 || v == 12 || v == 16)) c.width = v; "g" -> c.grain = b; "r" -> c.rift = b; "m" -> c.mirror = b; "f" -> c.fade = b; "o" -> c.flow = b; "h" -> c.noHold = b; "p" -> c.touch = b; "v" -> c.gravity = Gravity.entries.getOrElse(v) { c.gravity }; "s" -> if (fam == SetKind.Four && v == SetKind.Zig.ordinal) c.set = SetKind.Zig; "n" -> c.goal = v.coerceIn(1, 200); "t" -> c.seconds = v.coerceIn(10, 3600); "e" -> c.foe = v.coerceIn(0, 5); "c" -> c.challenge = b } }
        return c
    }
    fun saveMode(c: Config) { fun b(v: Boolean) = if (v) 1 else 0
    sp.edit().putString(key(c.mode, c.set), "w=${c.width};g=${b(c.grain)};r=${b(c.rift)};m=${b(c.mirror)};f=${b(c.fade)};o=${b(c.flow)};h=${b(c.noHold)};p=${b(c.touch)};v=${c.gravity.ordinal};s=${c.set.ordinal};n=${c.goal};t=${c.seconds};e=${c.foe};c=${b(c.challenge)}").apply() }
    /** 조작 느낌 · 미리 보기 · 씨앗을 넣어 시작할 준비 */
    fun ready(c: Config) = c.copy(assist = false, seed = System.nanoTime() xor (System.currentTimeMillis() shl 20), previews = previews).also { speeds(it) }
    fun speeds(c: Config) = c.also { it.das100 = (das * 100).roundToInt(); it.move100 = (mv * 100).roundToInt(); it.soft100 = (sdf * 100).roundToInt() }
}

/** 오늘의 판: 처음 한 값 · 가장 좋은 값 · 몇 번 했는지 */
class DayRec(val first: Double, val best: Rec?, val tries: Int)
class Rec(val value: Double, val score: Long, val lines: Int, val ticks: Int, val whenMs: Long, val replay: String?)

object Store {
    private lateinit var dir: File; private var d = JSONObject(); private val file get() = File(dir, "records.json"); val replays get() = File(dir, "replays").apply { mkdirs() }
    fun load(c: Context) { dir = c.filesDir; d = runCatching { JSONObject(file.readText()) }.getOrElse { if (file.exists()) file.renameTo(File(dir, "records.bad")); JSONObject() } }
    private fun save() { runCatching { val t = File(dir, "records.tmp"); t.writeText(d.toString()); if (!t.renameTo(file)) { file.delete(); t.renameTo(file) } } }
    private fun sub(k: String): JSONObject = d.optJSONObject(k) ?: JSONObject().also { d.put(k, it) }
    private fun low(m: Mode) = m == Mode.Sprint || m == Mode.Versus
    fun value(s: Session): Double = when (s.cfg.mode) { Mode.Sprint, Mode.Survive, Mode.Versus -> s.me.tick.toDouble(); Mode.Four -> s.me.bestStreak.toDouble(); else -> s.me.score.toDouble() }
    fun counts(s: Session): Boolean = when (s.cfg.mode) { Mode.Sprint -> s.me.phase == Phase.Done; Mode.Versus -> s.winner == 1 && s.cfg.foe > 0; Mode.Four -> s.cfg.challenge && s.me.bestStreak > 0; Mode.Survive -> true; Mode.Timed, Mode.Endless, Mode.Quad, Mode.Penta, Mode.Orders -> s.me.score > 0; else -> false }
    fun show(m: Mode, v: Double) = if (low(m) || m == Mode.Survive) time(v.toInt()) else if (m == Mode.Four) I18n.f("{0}번", v.toInt()) else num(v.toLong())
    fun num(v: Long) = String.format(Locale.US, "%,d", v)
    fun time(t: Int): String { val s = t / 240.0; return "${(s / 60).toInt()}:" + String.format(Locale.US, "%05.2f", s % 60) }
    fun top(key: String): List<Rec> { val a = sub("best").optJSONArray(key) ?: return emptyList(); return (0 until a.length()).map { val o = a.getJSONObject(it); Rec(o.getDouble("v"), o.optLong("s"), o.optInt("l"), o.optInt("t"), o.optLong("w"), o.optString("r").ifEmpty { null }) } }
    val keys get() = sub("best").keys().asSequence().toList()
    fun total(k: String) = sub("total").optDouble(k, 0.0)

    /** 판이 끝남: 통계 + 다시 보기 + 다섯 손가락 안이면 기록. (순위, 파일) */
    fun finish(s: Session, day: Int = 0, own: Boolean = true): Pair<Int, String?> {
        val g = s.me; val t = sub("total"); fun add(k: String, v: Double) { t.put(k, t.optDouble(k, 0.0) + v) }; fun mx(k: String, v: Double) { t.put(k, maxOf(t.optDouble(k, 0.0), v)) }
        add("plays", 1.0); add("plays.${s.cfg.mode}", 1.0); add("ticks", g.tick.toDouble()); add("pieces", g.pieces.toDouble()); add("lines", g.halfLines / 2.0); add("melted", g.dissolved.toDouble()); add("echoes", g.echoes.toDouble()); add("skills", g.skills.toDouble()); add("tucks", g.tucks.toDouble()); add("cleans", g.cleans.toDouble()); g.orders?.let { add("orders", it.done.toDouble()) }; mx("streak", g.bestStreak.toDouble()); mx("echo", g.bestEcho.toDouble()); if (s.winner == 1 && s.cfg.foe > 0) mx("foe", s.cfg.foe.toDouble()); if (s.cfg.mode == Mode.Versus) { if (s.cfg.foe == 0) add(if (s.winner == 1) "uwins" else if (s.winner == 2) "uloss" else "udraw", 1.0) else if (s.winner == 1) add("wins", 1.0) }
        var f: String? = "${System.currentTimeMillis()}.snr"; runCatching { File(replays, f!!).outputStream().use { Replay.from(s).save(it) } }.onFailure { f = null }; var rank = 0
        if (day > 0) { rank = finishDay(s, day, f) { add("daily", 1.0) } } else if (own && counts(s)) {
            val key = s.cfg.key(); val l = top(key).toMutableList(); val v = value(s); val lo = low(s.cfg.mode); var at = l.indexOfFirst { if (lo) v < it.value else v > it.value }; if (at < 0) at = l.size
            if (at < 5) { l.add(at, Rec(v, g.score, g.lines, g.tick, System.currentTimeMillis(), f)); rank = at + 1; sub("best").put(key, JSONArray(l.take(5).map { JSONObject().put("v", it.value).put("s", it.score).put("l", it.lines).put("t", it.ticks).put("w", it.whenMs).put("r", it.replay ?: "") })) }
        }
        val keep = (keys.flatMap { top(it) }.mapNotNull { it.replay } + sub("daily").let { o -> o.keys().asSequence().toList().mapNotNull { q -> o.optJSONObject(q)?.optString("r") } }).toSet(); replays.listFiles()?.filter { it.name !in keep }?.sortedByDescending { it.name }?.drop(40)?.forEach { it.delete() }; lastCoins = Catalog.coins(g, s.winner == 1); coins += lastCoins; checkAch(); save(); return rank to f
    }
    // ═══════════ 오늘의 판 ═══════════
    fun day(day: Int, assist: Boolean): DayRec? { val o = sub("daily").optJSONObject("$day" + (if (assist) "a" else "")) ?: return null; val v = o.optDouble("v", -1.0); return DayRec(o.optDouble("f", -1.0), if (v >= 0) Rec(v, 0, 0, 0, 0, o.optString("r").ifEmpty { null }) else null, o.optInt("n", 1).coerceIn(1, 99999)) }
    fun dayBest(day: Int, assist: Boolean) = day(day, assist)?.best
    private fun finishDay(s: Session, day: Int, file: String?, fresh: () -> Unit): Int {
        val was = day(day, s.cfg.assist); val cnt = counts(s); val v = value(s); val b = was?.best; val best = cnt && (b == null || (if (low(s.cfg.mode)) v < b.value else v > b.value)); if (cnt && dayBest(day, false) == null && dayBest(day, true) == null) fresh()
        sub("daily").put("$day" + (if (s.cfg.assist) "a" else ""), JSONObject().put("f", was?.first ?: if (cnt) v else -1.0).put("n", (was?.tries ?: 0) + 1).put("v", if (best) v else b?.value ?: -1.0).put("r", (if (best) file else b?.replay) ?: "")); return if (best) 1 else 0
    }
    fun done(kind: String, i: Int) = sub(kind).has("$i"); fun doneCount(kind: String) = sub(kind).length(); fun puzzlesDone(f: SetKind) = Data.puzzles.indices.count { Data.puzzles[it].set == f && done("puzzle", it) }; fun markDone(kind: String, i: Int) { sub(kind).put("$i", true); val paid = sub("paid"); if (!paid.has("$kind$i")) { paid.put("$kind$i", true); coins += if (kind == "puzzle") Catalog.PUZZLE else Catalog.LESSON }; checkAch(); save() }
    fun recent(): List<Pair<String, Replay>> = (replays.listFiles() ?: emptyArray()).sortedByDescending { it.name }.take(40).mapNotNull { f -> runCatching { f.name to f.inputStream().use { Replay.load(it) } }.getOrNull() }
    fun open(name: String) = File(replays, name).inputStream().use { Replay.load(it) }

    // ═══════════ 상점 · 도전과제 ═══════════
    var lastCoins = 0; var coins: Int get() = sub("shop").optInt("coins", Catalog.START).coerceIn(0, 9999999); private set(v) { sub("shop").put("coins", v) }
    fun owned(i: Item) = i.price == 0 || (if (i.price > 0) sub("owned").has(i.id) else i.need?.let { achDone(it) } ?: (paidLevel >= i.level))
    fun buy(i: Item): Boolean { if (i.price <= 0 || owned(i) || coins < i.price) return false; coins -= i.price; sub("owned").put(i.id, System.currentTimeMillis()); checkAch(); save(); return true }
    /** 묶음 사기: 가지지 않은 것만 깎은 값으로 */
    fun buy(b: ItemSet): Boolean { val l = b.items.filter { !owned(it) }; val p = b.price { owned(it) }; if (l.isEmpty() || l.any { it.price <= 0 } || coins < p) return false; coins -= p; for (i in l) sub("owned").put(i.id, System.currentTimeMillis()); checkAch(); save(); return true }
    fun achDone(id: String) = sub("ach").has(id); val achCount get() = Catalog.achs.count { achDone(it.id) }; fun stat(k: String): Double = when (k) {
        "puzzle", "lesson" -> doneCount(k).toDouble(); "owned" -> Catalog.items.count { it.price > 0 && owned(it) }.toDouble(); "gifts" -> Catalog.items.count { it.price < 0 && owned(it) }.toDouble(); "achs" -> achCount.toDouble(); "level" -> paidLevel.toDouble(); "hours" -> total("ticks") / 240 / 3600
        "modes" -> Menu.modes.count { total("plays.$it") > 0 }.toDouble(); "score" -> recs { true }.maxOfOrNull { it.score.toDouble() } ?: 0.0; "survive" -> recs { it.startsWith("Survive") }.maxOfOrNull { it.value / 240 } ?: 0.0; else -> total(k)
    }
    private fun recs(f: (String) -> Boolean) = keys.filter(f).flatMap { q -> runCatching { top(q) }.getOrDefault(emptyList()) }
    /** 기록을 지운 것까지 쳐서 한 번이라도 해낸 퍼즐 · 배우기 (다시 풀어도 경험치를 또 주지 않음) */
    private fun ever(kind: String) = sub("paid").keys().asSequence().filter { it.startsWith(kind) }.toSet() + sub(kind).keys().asSequence().map { kind + it }; private val xp0 get() = sub("shop").optDouble("xp", 0.0).let { if (it > 0) it else 0.0 }
    /** 경험치: 지금 통계 + 기록을 지우기 전에 모은 것 · 보상까지 받은 레벨 (내려가지 않음) */
    val xp get() = Catalog.xp { if (it == "puzzle" || it == "lesson") ever(it).size.toDouble() else stat(it) } + xp0; val paidLevel get() = sub("shop").optInt("level", 1).coerceIn(1, 999)
    /** 새로 달성한 도전과제: 코인을 주고 알림에 올림 (예전 기록으로 이미 채운 것도) */
    val news = ArrayList<Ach>()
    private fun checkAch(): Boolean { var all = false; var i = 0; while (i++ < 8 && checkOnce()) all = true; return all }   // 보상으로 다른 것이 또 채워질 수 있어 되풀이
    private fun checkOnce(): Boolean { var any = false; val lv = Catalog.levelOf(xp); val was = paidLevel; if (lv > was) { val sum = (was + 1..lv).sumOf { Catalog.levelCoins(it) }; coins += sum; sub("shop").put("level", lv); news.add(Ach("", "level", lv.toDouble(), sum, I18n.f("레벨 {0}", lv), "")); any = true }; for (a in Catalog.achs) if (!achDone(a.id) && stat(a.stat) >= a.goal) { sub("ach").put(a.id, System.currentTimeMillis()); coins += a.reward; news.add(a); any = true }; return any }
    fun checkNow() { if (checkAch()) save() }
    /** 기록만 지움: 코인 · 산 물건 · 달성한 도전과제는 남김 */
    fun wipe() { for (k in listOf("puzzle", "lesson")) for (q in ever(k)) sub("paid").put(q, true); sub("shop").put("xp", Catalog.xp { if (it == "puzzle" || it == "lesson") 0.0 else stat(it) } + xp0); val n = JSONObject(); for (k in listOf("shop", "owned", "ach", "paid")) n.put(k, sub(k)); d = n; save(); replays.listFiles()?.forEach { it.delete() } }
}
