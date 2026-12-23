// 소리: 게임에서 나는 효과음 목록 + AudioTrack 저지연 출력. 소리를 만드는 것은 core/Synth.kt
package com.namulabs.stacknow

import android.media.*
import com.namulabs.stacknow.core.*
import java.util.concurrent.ConcurrentLinkedQueue
import kotlin.math.*

enum class Snd { Move, Rotate, Land, Lock, Drop, Hold, Deny, Clear, Melt, Echo, Water, Wood, Stone, Arm, RiftWarn, RiftOpen, RiftClose, SlotOpen, SlotClose, Ripe, Rise, Level, Clean, Over, Win, Click, Focus, Tuck, Bond, Go, Count, Rub, Shake, Pip }

class Sfx {
    private val syn = Synth(AudioTrack.getNativeOutputSampleRate(AudioManager.STREAM_MUSIC).takeIf { it in 22050..96000 } ?: 48000)
    var sfx by syn::sfx; var music by syn::music; var musicOn by syn::musicOn; var tension by syn::tension
    /** 지금 쓰는 음악 · 효과음 묶음 (상점에서 바꿈) */
    var song by syn::song; @Volatile var pack = SfxPack(null)
    private class Q(val kind: Int, val f: Double, val len: Double, val vol: Double, val decay: Double, val delay: Double, val slide: Double, val pan: Double); private val q = ConcurrentLinkedQueue<Q>(); private var th: Thread? = null; @Volatile private var paused = true
    fun resume() { paused = false; if (th == null) th = Thread({ loop() }, "audio").apply { start() } }
    fun pause() { paused = true; th = null }
    private fun add(kind: Int, f: Double, len: Double, vol: Double, decay: Double, delay: Double = 0.0, slide: Double = 0.0, pan: Double = 0.0) {
        if (q.size >= 64) return; val p = pack; val to = p.map[kind]; if (kind == 3 || kind == 5) { q.add(Q(to, f, len, vol, decay, delay, slide, pan)); return }
        var l = len; var d = decay; if (to != kind) { d *= p.dec; l = max(len / min(1.0, p.dec), p.min); if (p.min > 0) d = min(d, 5 / p.min) }; q.add(Q(to, f * p.pitch, l, vol * p.vol, d, delay, slide * p.pitch, pan))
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
    /** o 에 소리를 만들어 넣음 (장치 없이 시험할 때도) */
    fun render(o: FloatArray, frames: Int) { while (true) { val e = q.poll() ?: break; syn.add(e.kind, e.f, e.len, e.vol, e.decay, e.delay, e.slide, e.pan) }; syn.fill(o, frames) }
    val rate get() = syn.rate
    private fun loop() {
        android.os.Process.setThreadPriority(android.os.Process.THREAD_PRIORITY_URGENT_AUDIO); val me = Thread.currentThread()
        while (th === me) {
            try { play(me) } catch (e: Exception) { android.util.Log.w("JustStack", "소리: $e") }
            if (th === me) Thread.sleep(300)   // 이어폰을 뽑는 등 장치가 사라지면 다시 엶
        }
    }
    private fun play(me: Thread) {
        val rate = syn.rate; val min = AudioTrack.getMinBufferSize(rate, AudioFormat.CHANNEL_OUT_STEREO, AudioFormat.ENCODING_PCM_FLOAT)
        val t = AudioTrack.Builder().setAudioAttributes(AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_GAME).setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION).build()).setAudioFormat(AudioFormat.Builder().setSampleRate(rate).setChannelMask(AudioFormat.CHANNEL_OUT_STEREO).setEncoding(AudioFormat.ENCODING_PCM_FLOAT).build()).setBufferSizeInBytes(max(min, 2048) * 2).setPerformanceMode(AudioTrack.PERFORMANCE_MODE_LOW_LATENCY).build()
        try {
            // 짧은 버퍼로 시작하고, 소리가 끊긴 적이 있으면(지직거림) 한 토막씩 늘림
            val n = 192; val top = t.bufferCapacityInFrames; var size = t.setBufferSizeInFrames(min(top, n * 4)); var miss = 0; val b = FloatArray(n * 2); synchronized(syn) { syn.reset() }; q.clear(); var fade = 0f; t.play()
            while (th === me) { synchronized(syn) { render(b, n) }; if (fade < 1f) for (i in 0 until n) { fade = min(1f, fade + 1f / (rate * .02f)); b[i * 2] *= fade; b[i * 2 + 1] *= fade }; if (t.write(b, 0, b.size, AudioTrack.WRITE_BLOCKING) < 0) break; val u = t.underrunCount; if (u > miss) { miss = u; if (size < top) size = t.setBufferSizeInFrames(min(top, size + n)) } }
            // 끌 때 뚝 끊기지 않게 마지막 토막을 줄이며 내보냄
            synchronized(syn) { render(b, n) }; for (i in 0 until n) { val g = 1 - i / n.toFloat(); b[i * 2] *= g; b[i * 2 + 1] *= g }; t.write(b, 0, b.size, AudioTrack.WRITE_BLOCKING); t.stop()
        } finally { t.release() }
    }
}
