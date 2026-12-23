// 시험용(debug 빌드에만): adb am start --es screen play --es mode Penta --es bot 4 …  화면을 바로 열고, 자동 진행 · 프레임 시간 기록
package com.namulabs.stacknow
import com.namulabs.stacknow.core.*
object Dev {
    fun start(m: MainActivity, a: App): Screen? {
        val i = m.intent; i.getStringExtra("lang")?.let { Opt.lang = it }; i.getStringExtra("theme")?.let { Opt.theme = it }; i.getStringExtra("control")?.let { Opt.control = it.toInt() }; i.getStringExtra("site")?.let { Update.site = it; Update.api = "$it/api" }; if (i.hasExtra("screen")) { Opt.ready = true; a.applyOptions() }
        val sec = i.getStringExtra("bench")?.toLong(); if (sec != null) android.os.Handler(m.mainLooper).postDelayed({ a.frames = 0; android.os.Handler(m.mainLooper).postDelayed({ report(a, sec) }, sec * 1000) }, 2500)
        // 손가락 신호 → 화면: adb shell am start … --es lag 20 (초마다 모아서 한 줄)
        i.getStringExtra("lag")?.toLong()?.let { s -> val h = android.os.Handler(m.mainLooper); h.postDelayed({ val v = (m.findViewById<android.view.ViewGroup>(android.R.id.content)).getChildAt(0) as GameView; for ((nm, l) in listOf("drawn" to v.drawLag.sorted(), "on screen" to v.lag.sorted())) if (l.isNotEmpty()) android.util.Log.i("SNLAG", "$nm n ${l.size} median ${l[l.size / 2]} p95 ${l[(l.size * .95).toInt().coerceAtMost(l.size - 1)]} max ${l.last()} ms @ ${m.windowManager.defaultDisplay.refreshRate} Hz") }, s * 1000) }
        val home = { HomeScreen(a) }
        return when (i.getStringExtra("screen")) { "home" -> home(); "mode" -> ModeScreen(a, Mode.valueOf(i.getStringExtra("mode")!!)); "puzzles" -> PuzzleScreen(a); "lessons" -> LessonScreen(a); "records" -> RecordScreen(a); "help" -> HelpScreen(a); "settings" -> SettingsScreen(a); "first" -> FirstRun(a); "shop" -> ShopScreen(a, i.getStringExtra("index")?.toInt() ?: 0); "ach" -> AchScreen(a); "update" -> UpdateScreen(a) { HomeScreen(a) }; "editor" -> PlayScreen.editor(a) { SettingsScreen(a) }
            "lesson" -> { val k = i.getStringExtra("index")!!.toInt(); PlayScreen(a, Lessons.all[k].phoneConfig(k)) { LessonScreen(a) } }; "puzzle" -> { val k = i.getStringExtra("index")!!.toInt(); PlayScreen(a, Data.puzzles[k].config(k)) { PuzzleScreen(a) } }
            "play" -> PlayScreen(a, Opt.mode(Mode.valueOf(i.getStringExtra("mode")!!))) { HomeScreen(a) }.also { p -> i.getStringExtra("bot")?.let { b -> p.auto = Bot(b.toInt(), 3).apply { pace = 60; fourWide = i.getStringExtra("mode") == "Four" } } }
            else -> null }
    }
    private fun report(a: App, sec: Long) {
        val n = minOf(a.frames, 4096); val t = a.times.take(n).sorted(); val w = a.work.take(n).sorted(); val c = a.cpu.take(n).sorted(); fun p(x: List<Float>, q: Double) = x[(x.size * q).toInt().coerceAtMost(x.size - 1)]
        android.util.Log.i("SNBENCH", "frames $n fps ${n / sec} | interval median ${p(t, .5)} p99 ${p(t, .99)} max ${t.last()} | draw median ${p(w, .5)} p99 ${p(w, .99)} max ${w.last()} | cpu median ${p(c, .5)} p99 ${p(c, .99)} max ${c.last()} | java heap ${(Runtime.getRuntime().totalMemory() - Runtime.getRuntime().freeMemory()) / 1048576} MB pss ${android.os.Debug.getPss() / 1024} MB")
    }
}
