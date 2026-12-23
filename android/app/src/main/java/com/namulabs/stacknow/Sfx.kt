// 소리: 녹음 파일 없이 그 자리에서 만드는 효과음 · 음악 (PC 판 src/Audio.cs 와 같은 합성기) + AudioTrack 저지연 출력
package com.namulabs.stacknow

import android.media.*
import com.namulabs.stacknow.core.Item
import java.util.concurrent.ConcurrentLinkedQueue
import kotlin.math.*
import kotlin.random.Random

enum class Snd { Move, Rotate, Land, Lock, Drop, Hold, Deny, Clear, Melt, Echo, Water, Wood, Stone, Arm, RiftWarn, RiftOpen, RiftClose, SlotOpen, SlotClose, Ripe, Rise, Level, Clean, Over, Win, Click, Focus, Tuck, Bond, Go, Count, Rub, Shake, Pip }

class Sfx {
    @Volatile var sfx = 0.8f; @Volatile var music = 0.4f; @Volatile var musicOn = false; @Volatile var tension = 0f; @Volatile private var quit = false; private var th: Thread? = null; @Volatile private var paused = true
    private class V(val kind: Int, val f: Double, val len: Double, val vol: Double, val decay: Double, var t: Double, val slide: Double, val pan: Double, val mus: Boolean) { var ph = 0.0; var buf: DoubleArray? = null; var pos = 0; var lp = 0.0 }
    private val v = ArrayList<V>(64); private val q = ConcurrentLinkedQueue<V>(); private var rate = 48000; private val rnd = Random(7)
    fun resume() { paused = false; if (th == null) { quit = false; th = Thread({ loop() }, "audio").apply { start() } } }
    fun pause() { paused = true; quit = true; th = null }
    /** 지금 쓰는 음악 · 효과음 묶음 (상점에서 바꿈) */
    @Volatile var song = Bgm(null); @Volatile var pack = SfxPack(null)
    private fun add(kind: Int, f: Double, len: Double, vol: Double, decay: Double, delay: Double = 0.0, slide: Double = 0.0, pan: Double = 0.0) {
        if (q.size >= 64) return; val p = pack; val to = p.map[kind]; if (kind == 3 || kind == 5) { q.add(V(to, f, len, vol, decay, -delay, slide, pan, false)); return }
        var l = len; var d = decay; if (to != kind) { d *= p.dec; l = max(len / min(1.0, p.dec), p.min); if (p.min > 0) d = min(d, 5 / p.min) }; q.add(V(to, f * p.pitch, l, vol * p.vol, d, -delay, slide * p.pitch, pan, false))
    }
    private val scale = doubleArrayOf(1.0, 9 / 8.0, 21 / 16.0, 3 / 2.0, 7 / 4.0)
    private fun note(n: Int): Double { val o = Math.floorDiv(n, 5); return 146.83 * scale[n - o * 5] * 2.0.pow(o) }

    fun play(s: Snd, n: Int = 0) {
        if (sfx <= 0.001f || paused) return
        when (s) {
            Snd.Move -> add(0, 620.0, 0.05, 0.10, 60.0); Snd.Rotate -> { add(0, 880.0, 0.06, 0.13, 55.0); add(0, 1180.0, 0.05, 0.07, 60.0, 0.018) }; Snd.Land -> add(2, 210.0, 0.06, 0.12, 50.0); Snd.Lock -> { add(0, 230.0, 0.12, 0.30, 34.0); add(3, 900.0, 0.03, 0.05, 90.0) }
            Snd.Drop -> { add(5, 95.0, 0.18, 0.55, 22.0, 0.0, -40.0); add(0, 190.0, 0.10, 0.25, 36.0) }; Snd.Hold -> { add(6, note(7), 0.25, 0.20, 12.0); add(6, note(9), 0.22, 0.14, 13.0, 0.045) }; Snd.Deny -> add(2, 130.0, 0.09, 0.22, 30.0)
            Snd.Clear -> { for (i in 0..min(4, n)) add(0, note(8 + i * 2), 0.5, 0.26, 8.0, i * 0.045, 0.0, i * 0.2 - 0.4); add(3, 2600.0, 0.22, 0.07, 14.0) }
            Snd.Melt -> { for (i in 0 until 6) add(1, note(5 + i) * 1.01, 0.4, 0.18, 9.0, i * 0.035, 90.0, (i % 2) * 0.6 - 0.3); add(3, 700.0, 0.5, 0.10, 6.0) }
            Snd.Echo -> for (i in 0 until 4) add(4, note(8 + n * 2 + i), 1.1, 0.20, 3.2, i * 0.07, 0.0, i * 0.3 - 0.45)
            Snd.Water -> { add(3, 500.0, 0.6, 0.20, 5.0, 0.0, 900.0); for (i in 0 until 5) add(1, 420.0 + i * 90, 0.25, 0.16, 12.0, i * 0.05, 200.0) }
            Snd.Wood -> for (i in 0 until 5) add(0, note(2 + i * 2), 0.3, 0.24, 12.0, i * 0.04); Snd.Stone -> { add(5, 62.0, 0.4, 0.75, 9.0, 0.0, -20.0); add(3, 300.0, 0.25, 0.28, 13.0); add(2, 160.0, 0.2, 0.4, 16.0) }
            Snd.Arm -> { add(6, note(if (n == 2) 6 else 4), 0.3, 0.24, 9.0); add(6, note(if (n == 2) 8 else 6), 0.3, 0.2, 9.0, 0.06) }; Snd.RiftWarn -> { add(2, 320.0, 0.25, 0.26, 10.0); add(2, 320.0, 0.25, 0.26, 10.0, 0.18) }
            Snd.RiftOpen -> { add(5, 55.0, 0.7, 0.8, 5.0); add(3, 1500.0, 0.4, 0.22, 9.0, 0.0, -1100.0); add(2, 240.0, 0.3, 0.35, 12.0, 0.03) }; Snd.RiftClose -> { add(5, 75.0, 0.35, 0.6, 9.0); add(0, 300.0, 0.2, 0.3, 18.0, 0.05) }
            Snd.SlotOpen -> { add(6, note(5), 0.5, 0.22, 6.0); add(6, note(8), 0.5, 0.22, 6.0, 0.07); add(6, note(10), 0.6, 0.22, 5.0, 0.14) }; Snd.SlotClose -> { add(6, note(8), 0.4, 0.18, 8.0); add(6, note(5), 0.4, 0.18, 8.0, 0.08) }
            Snd.Ripe -> for (i in 0 until 3) add(4, note(10 + i * 2), 0.9, 0.15, 4.0, i * 0.09); Snd.Rise -> add(2, 110.0, 0.12, 0.25, 22.0); Snd.Level -> for (i in 0 until 4) add(0, note(5 + i * 2), 0.4, 0.24, 9.0, i * 0.07)
            Snd.Clean -> for (i in 0 until 8) add(4, note(5 + i), 1.4, 0.16, 2.6, i * 0.055, 0.0, i % 2 * 0.8 - 0.4); Snd.Over -> { for (i in 0 until 5) add(6, note(8 - i * 2), 0.9, 0.24, 4.0, i * 0.13); add(5, 60.0, 0.8, 0.5, 5.0, 0.6) }
            Snd.Win -> intArrayOf(0, 2, 3, 5, 7, 8, 10).forEachIndexed { i, m -> add(0, note(5 + m), 0.8, 0.24, 5.0, i * 0.085) }; Snd.Click -> add(0, 740.0, 0.07, 0.18, 45.0); Snd.Focus -> add(0, 540.0, 0.04, 0.06, 70.0)
            Snd.Tuck -> { add(0, 1320.0, 0.12, 0.2, 26.0); add(0, 990.0, 0.12, 0.2, 26.0, 0.05) }; Snd.Bond -> { add(4, note(5), 0.6, 0.13, 6.0); add(4, note(8), 0.6, 0.11, 6.0, 0.03) }; Snd.Count -> add(0, 440.0, 0.12, 0.3, 24.0); Snd.Go -> add(0, 880.0, 0.3, 0.34, 10.0)
            Snd.Rub -> { add(3, 1400.0 + n * 260, 0.12, 0.30, 22.0); add(6, note(6 + n), 0.2, 0.16, 12.0) }; Snd.Shake -> for (i in 0 until 9) add(if (i % 2 == 0) 3 else 2, 900.0 - i * 60, 0.10, 0.26, 26.0, i * 0.028, 0.0, (i % 3 - 1) * 0.4); Snd.Pip -> { add(4, note(12), 0.5, 0.14, 7.0); add(4, note(14), 0.5, 0.12, 7.0, 0.05) }
        }
    }
    private var beat = 0.0; private var step = 0; private var mel = 7; private var motif = intArrayOf(0, 2, -1, 1, 0, -2, 1, 0); private var now: Bgm? = null; private val mr = Random(20261222)
    private fun m(kind: Int, f: Double, len: Double, vol: Double, decay: Double, pan: Double = 0.0) { v.add(V(kind, f, len, vol, decay, 0.0, 0.0, pan, true)) }
    private fun musicTick(dt: Double) {
        if (!musicOn || music <= 0.001f) return; val b = song; if (b !== now) { now = b; step = 0; beat = 1.0; mel = 7; motif = intArrayOf(0, 2, -1, 1, 0, -2, 1, 0) }
        beat += dt * (b.bpm + tension * b.tens) / 60 * 4; if (beat < 1) return; beat -= 1.0; val s = step++; val bar = s / 16; val q = s % 16; val bit = 1 shl q; val root = b.bass[bar % b.bass.size] - 5
        if (q == 0) { b.chord.forEachIndexed { i, c -> m(b.pad, b.note(root + c), 3.2, if (i == 0) b.padVol else b.padVol * .6, b.padDec) }; if (bar % 4 == 3) for (i in 0 until 8) motif[i] = (motif[i] + mr.nextInt(3) - 1).coerceIn(-3, 3); if (b.rain > 0) { m(3, 5200.0, 4.4, b.rain, .12, -.2); m(3, 900.0, 4.4, b.rain * .7, .1, .2) } }
        if (b.kickVol > 0 && b.kick and bit != 0) m(5, 58.0, 0.25, b.kickVol + tension * 0.2, 13.0); if (b.snareVol > 0 && b.snare and bit != 0) { m(3, 3000.0, .16, b.snareVol, 22.0); m(2, 190.0, .08, b.snareVol * .5, 34.0) }; if (b.hatVol > 0 && b.hat and bit != 0) m(3, 7000.0, .05, b.hatVol * (if (q % 4 == 0) .7 else 1.0), 60.0, .25)
        if (q % 2 == 0 && (q / 2 + bar) % 8 != 5) { val d = motif[q / 2]; mel = (mel + (if (d == 0) (if (mel > (b.lo + b.hi) / 2) -1 else 1) else d)).coerceIn(b.lo, b.hi); if (mr.nextInt(100) < b.dens + tension * 40) m(b.lead, b.note(mel), max(.6, 3 / b.leadDec), b.leadVol, b.leadDec, (q % 4 - 1) * 0.25) }
        if (b.arpVol > 0 && b.arpMask and bit != 0) m(b.arp, b.note(root + 5 + b.chord[(q / 2) % b.chord.size]), .3, b.arpVol, 8.0, .4)
        if (tension > 0.35f && q % 4 == 2) m(6, b.note(root + 5 + q / 4), 0.3, 0.07, 9.0, 0.4); if (tension > 0.65f && q % 2 == 1) m(3, 5200.0, 0.04, 0.022, 70.0, -0.3)
    }
    private fun sample(v: V, dt: Double): Double {
        val t = v.t; v.t += dt; if (t < 0 || t >= v.len) return 0.0; val env = exp(-t * v.decay) * min(1.0, t * 700) * min(1.0, (v.len - t) * 60 + 0.0001); val f = max(20.0, v.f + v.slide * t); v.ph += f * dt; val p = v.ph * 2 * PI
        return when (v.kind) {
            0 -> env * (sin(p) + 0.35 * exp(-t * 40) * sin(p * 3.93) + (if (t < 0.06) 0.12 * exp(-t * 90) * sin(p * 9.2) else 0.0)); 1 -> env * sin(p + 1.6 * exp(-t * 14) * sin(p * 1.5)); 2 -> env * (sin(p) + 0.6 * sin(p * 1.71) + 0.4 * sin(p * 2.63) * exp(-t * 30)) * 0.6
            3 -> { val k = min(0.95, f / rate * 6); v.lp += (rnd.nextDouble() * 2 - 1 - v.lp) * k; env * v.lp }; 4 -> env * min(1.0, t * 9) * (sin(p) + 0.3 * sin(p * 2.003) + 0.12 * sin(p * 3.01)); 5 -> env * sin((v.ph + 1.5 * (1 - exp(-t * 34))) * 2 * PI)
            7 -> env * .8 * (sin(p) + sin(p * 3) / 3 + sin(p * 5) / 5 + sin(p * 7) / 7); 8 -> env * sin(p + 1.9 * exp(-t * 5) * sin(p * 3.5)) * .9 + env * .2 * exp(-t * 12) * sin(p * 6.27)
            9 -> { val br = exp(-t * 3); env * .7 * (sin(p) + sin(p * 2.004) / 2 + br * (sin(p * 3) / 3 + sin(p * 4.01) / 4 + sin(p * 5) / 5)) }
            10 -> min(1.0, (v.len - t) * 200) * ((rnd.nextDouble() * 2 - 1) * .7 * exp(-t * 420) + sin(p) * .5 * exp(-t * 150) + sin(p * 3.7) * .35 * exp(-t * 260))
            else -> { val b = v.buf ?: DoubleArray(max(8, (rate / f).toInt())) { rnd.nextDouble() * 2 - 1 }.also { v.buf = it }; val n = v.pos; val m = (n + 1) % b.size; val o = b[n]; b[n] = (o + b[m]) * 0.4985; v.pos = m; o * min(1.0, (v.len - t) * 30) }
        }
    }
    private fun fill(o: ShortArray, frames: Int) {
        while (true) v.add(q.poll() ?: break); while (v.size > 48) v.removeAt(0); val dt = 1.0 / rate; val sg = sfx * sfx; val mg = music * music
        for (i in 0 until frames) {
            if (i and 31 == 0) musicTick(dt * 32); var l = 0.0; var r = 0.0; var k = v.size - 1
            while (k >= 0) { val e = v[k]; if (e.t >= e.len) { v.removeAt(k); k--; continue }; val s = sample(e, dt) * e.vol * (if (e.mus) mg else sg); l += s * (1 - max(0.0, e.pan)); r += s * (1 + min(0.0, e.pan)); k-- }
            o[i * 2] = (tanh(l * 1.15) * 32000).toInt().toShort(); o[i * 2 + 1] = (tanh(r * 1.15) * 32000).toInt().toShort()
        }
    }
    private fun loop() {
        android.os.Process.setThreadPriority(android.os.Process.THREAD_PRIORITY_URGENT_AUDIO); val me = Thread.currentThread()
        try {
            rate = AudioTrack.getNativeOutputSampleRate(AudioManager.STREAM_MUSIC).takeIf { it in 22050..96000 } ?: 48000; val min = AudioTrack.getMinBufferSize(rate, AudioFormat.CHANNEL_OUT_STEREO, AudioFormat.ENCODING_PCM_16BIT)
            val t = AudioTrack.Builder().setAudioAttributes(AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_GAME).setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION).build()).setAudioFormat(AudioFormat.Builder().setSampleRate(rate).setChannelMask(AudioFormat.CHANNEL_OUT_STEREO).setEncoding(AudioFormat.ENCODING_PCM_16BIT).build()).setBufferSizeInBytes(max(min, 1024)).setPerformanceMode(AudioTrack.PERFORMANCE_MODE_LOW_LATENCY).build()
            t.play(); val n = 192; val b = ShortArray(n * 2); while (th === me || th == null && !quit) { synchronized(v) { fill(b, n) }; if (t.write(b, 0, b.size) < 0) break }; t.stop(); t.release()
        } catch (e: Exception) { android.util.Log.w("StackNow", "소리: $e") }
        if (th === me) th = null
    }
}

/** 음악 한 곡의 값: 음계 · 빠르기 · 악기 · 박자. 표에 없는 값은 처음 음악(결 따라). PC 판 Bgm 과 같음 */
class Bgm(i: Item?) {
    private val i0 = i; private fun n(k: String, d: Double) = i0?.num(k, d) ?: d
    val bpm = n("bpm", 84.0); val tens = n("tens", 34.0); val root = n("root", 146.83); val scale = i?.nums("scale", DEF) ?: DEF; val bass = intArrayOf(0, 0, 3, 2, 0, 4, 1, 3).let { i?.ints("bass", it) ?: it }; val chord = intArrayOf(0, 3).let { i?.ints("chord", it) ?: it }
    val pad = n("pad", 4.0).toInt(); val padVol = n("padvol", .20); val padDec = n("paddec", 1.1); val lead = n("lead", 0.0).toInt(); val leadVol = n("leadvol", .12); val leadDec = n("leaddec", 6.0); val lo = n("lo", 4.0).toInt(); val hi = n("hi", 12.0).toInt(); val dens = n("dens", 52.0).toInt()
    val kick = i?.mask("kick", KICK) ?: KICK; val kickVol = n("kickvol", .20); val snare = i?.mask("snare", 0) ?: 0; val snareVol = n("snarevol", 0.0); val hat = i?.mask("hat", 0) ?: 0; val hatVol = n("hatvol", 0.0); val arp = n("arp", 6.0).toInt(); val arpMask = i?.mask("arpmask", 0) ?: 0; val arpVol = n("arpvol", 0.0); val rain = n("rain", 0.0)
    fun note(n: Int): Double { val l = scale.size; val o = Math.floorDiv(n, l); return root * scale[n - o * l] * 2.0.pow(o) }
    private companion object { val DEF = doubleArrayOf(1.0, 9 / 8.0, 21 / 16.0, 3 / 2.0, 7 / 4.0); const val KICK = 1 or (1 shl 10) }
}

/** 효과음 묶음: 소리마다 악기를 바꿔 끼우고 높이 · 길이 · 크기를 맞춤 (바람 · 북은 그대로) */
class SfxPack(i: Item?) { val map = IntArray(11) { it }.also { m -> i?.str("map")?.split(',')?.forEach { p -> m[p.substringBefore(':').toInt()] = p.substringAfter(':').toInt() } }; val pitch = i?.num("pitch", 1.0) ?: 1.0; val vol = i?.num("vol", 1.0) ?: 1.0; val dec = i?.num("dec", 1.0) ?: 1.0; val min = i?.num("min", 0.0) ?: 0.0 }
