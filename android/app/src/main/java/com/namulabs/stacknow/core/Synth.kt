// 합성기: 효과음 · 음악을 녹음 파일 없이 계산으로 만든다. 장치와 떨어져 있어 소리를 내지 않고도 시험함 (PC 판 src/Core/Synth.cs 와 같음)
package com.namulabs.stacknow.core

import kotlin.math.*

/** 음악 한 곡의 값: 음계 · 빠르기 · 악기 · 박자. 가락은 이 값 위에서 스스로 이어짐. 표에 없는 값은 처음 음악(결 따라) */
class Bgm(private val i: Item?) {
    private fun n(k: String, d: Double) = i?.num(k, d) ?: d; private fun l(k: String, d: IntArray) = i?.ints(k, d) ?: d; private fun m(k: String, d: Int) = i?.mask(k, d) ?: d
    val bpm = n("bpm", 84.0); val tens = n("tens", 34.0); val root = n("root", 146.83); val scale = DEF.let { i?.nums("scale", it) ?: it }; val bass = l("bass", intArrayOf(0, 0, 3, 2, 0, 4, 1, 3)); val chord = l("chord", intArrayOf(0, 3))
    val pad = n("pad", 4.0).toInt(); val padVol = n("padvol", .20); val padDec = n("paddec", 1.1); val lead = n("lead", 0.0).toInt(); val leadVol = n("leadvol", .12); val leadDec = n("leaddec", 6.0); val lo = n("lo", 4.0).toInt(); val hi = n("hi", 12.0).toInt(); val dens = n("dens", 52.0).toInt()
    val kick = m("kick", 1 or (1 shl 10)); val kickVol = n("kickvol", .20); val snare = m("snare", 0); val snareVol = n("snarevol", 0.0); val hat = m("hat", 0); val hatVol = n("hatvol", 0.0); val arp = n("arp", 6.0).toInt(); val arpMask = m("arpmask", 0); val arpVol = n("arpvol", 0.0)
    /** 빗방울: 잡음이 아니라 높이가 다른 작은 물방울 소리를 흩뿌림 */
    val rain = n("rain", 0.0)
    // 1.4: 한 마디의 칸 수(3박 = 12) · 엇박 · 베이스 · 메아리 · 처음 가락 · 곡 전체 크기
    val bar = n("bar", 16.0).toInt().coerceIn(4, 16); val swing = n("swing", 0.0); val low = n("low", 14.0).toInt(); val lowMask = m("lowmask", 0); val lowVol = n("lowvol", 0.0); val lowDec = n("lowdec", 5.0); val echo = n("echo", 0.0); val motif = l("mot", intArrayOf(0, 2, -1, 1, 0, -2, 1, 0)); val seed = n("seed", 20261222.0).toLong(); val gain = n("gain", 1.0)
    fun note(n: Int): Double { val l = scale.size; val o = Math.floorDiv(n, l); return root * scale[n - o * l] * 2.0.pow(o) }
    private companion object { val DEF = doubleArrayOf(1.0, 9 / 8.0, 21 / 16.0, 3 / 2.0, 7 / 4.0) }
}

/** 효과음 묶음: 소리마다 악기를 바꿔 끼우고 높이 · 길이 · 크기를 맞춤 (바람 · 북은 높이를 그대로) */
class SfxPack(i: Item?) { val map = IntArray(11) { it }.also { m -> i?.str("map")?.split(',')?.forEach { p -> m[p.substringBefore(':').toInt()] = p.substringAfter(':').toInt() } }; val pitch = i?.num("pitch", 1.0) ?: 1.0; val vol = i?.num("vol", 1.0) ?: 1.0; val dec = i?.num("dec", 1.0) ?: 1.0; val min = i?.num("min", 0.0) ?: 0.0 }

class Synth(val rate: Int) {
    // 악기: 0 나무 막대 1 물방울 2 돌 3 바람(짧은 잡음) 4 부드러운 음 5 낮은 북 6 뜯는 줄 7 네모파 8 종 9 신스 10 키보드 11 피리 12 마림바 13 풍금 14 베이스 15 손가락 건반 16 현
    private class V(val kind: Int, val f: Double, val len: Double, val vol: Double, val decay: Double, delay: Double, val slide: Double, val pan: Double, val mus: Boolean, dt: Double) { var t = -delay; var ph = 0.0; var e = 1.0; var a = 1.0; var b = 1.0; val ek = exp(-decay * dt); var ak = 1.0; var bk = 1.0; var buf: DoubleArray? = null; var pos = 0; var lp = 0.0; var g = 1.0; var out = 0.0 }
    private val dt = 1.0 / rate; private val v = ArrayList<V>(64); private var sg = 0.0; private var mg = 0.0; private var rs = 0x9E3779B9.toInt()
    @Volatile var sfx = .8f; @Volatile var music = .4f; @Volatile var musicOn = false; @Volatile var tension = 0f; @Volatile var song = Bgm(null)
    /** 0 ~ 1 사이가 아니라 -1 ~ 1 잡음 */
    private fun noise(): Double { rs = rs xor (rs shl 13); rs = rs xor (rs ushr 17); rs = rs xor (rs shl 5); return rs / 2147483648.0 }
    val voices get() = v.size

    fun add(kind: Int, f: Double, len: Double, vol: Double, decay: Double, delay: Double = 0.0, slide: Double = 0.0, pan: Double = 0.0, mus: Boolean = false) {
        // 너무 많으면 가장 작게 들리는 것부터 짧게 줄여 끔 (뚝 끊으면 '틱' 소리가 남)
        if (v.size >= MAX) { var q: V? = null; for (x in v) if (x.out == 0.0 && x.t > 0 && (q == null || x.e * x.vol < q.e * q.vol)) q = x; q?.let { it.out = dt / .004 }; if (v.size >= MAX * 2) return }
        val x = V(kind, max(20.0, f), len, vol, decay, delay, slide, pan, mus, dt); when (kind) { 0 -> { x.ak = exp(-40 * dt); x.bk = exp(-90 * dt) }; 1 -> x.ak = exp(-14 * dt); 2 -> x.ak = exp(-30 * dt); 5 -> x.ak = exp(-34 * dt); 8 -> { x.ak = exp(-5 * dt); x.bk = exp(-12 * dt) }; 9 -> x.ak = exp(-3 * dt); 10 -> { x.ak = exp(-150 * dt); x.bk = exp(-260 * dt) }; 12 -> { x.ak = exp(-26 * dt); x.bk = exp(-70 * dt) }; 14 -> { x.ak = exp(-12 * dt); x.bk = exp(-22 * dt) }; 15 -> { x.ak = exp(-20 * dt); x.bk = exp(-48 * dt) } }; v.add(x)
    }

    // ═══════════ 음악 ═══════════
    private var left = 0.0; private var step = 0; private var mel = 7; private var motif = IntArray(8); private var now: Bgm? = null; private var mr = Rng(1); private var ex = DoubleArray(0); private var ey = DoubleArray(0); private var ep = 0; private var eg = 0.0; private var flush = false
    private fun m(kind: Int, f: Double, len: Double, vol: Double, decay: Double, at: Double, pan: Double = 0.0, slide: Double = 0.0) = add(kind, f, len, vol, decay, at, slide, pan, true)
    /** 곡이 바뀌거나 꺼지면 남은 음 · 메아리를 짧게 줄여 끔: 앞 곡의 긴 소리가 다음 곡에 섞이지 않게 */
    private fun hush() { for (x in v) if (x.mus) { if (x.t <= 0) x.t = x.len else x.out = max(x.out, dt / FADE) } }
    /** at 초 뒤에 시작하는 한 칸(16분음표) */
    private fun tick(b: Bgm, at0: Double, one: Double) {
        val s = step++; val n = b.bar; val bar = s / n; val q = s % n; val bit = 1 shl q; val l = b.scale.size; val root = b.bass[bar % b.bass.size] - l; val at = at0 + (if (q % 2 == 1) one * b.swing else 0.0); val ten = tension.toDouble(); val hold = one * n
        if (q == 0) { b.chord.forEachIndexed { i, c -> m(b.pad, b.note(root + c), min(3.4, hold * 1.25 + .4), if (i == 0) b.padVol else b.padVol * .6, b.padDec, at) }; if (bar % 4 == 3) for (i in 0 until 8) motif[i] = (motif[i] + mr.next(3) - 1).coerceIn(-3, 3) }
        if (b.rain > 0) for (i in 0 until 3) if (mr.next(100) < 62) { val f = 1500.0 + mr.next(1000) * 2.6; m(1, f, .07, b.rain * (.25 + mr.next(100) * .0075), 58.0, at + one * mr.next(100) / 100, (mr.next(160) - 80) / 100.0, f * 4) }
        if (b.kickVol > 0 && b.kick and bit != 0) m(5, 58.0, .25, b.kickVol + ten * .2, 13.0, at); if (b.snareVol > 0 && b.snare and bit != 0) { m(3, 3000.0, .16, b.snareVol, 22.0, at); m(2, 190.0, .08, b.snareVol * .5, 34.0, at) }; if (b.hatVol > 0 && b.hat and bit != 0) m(3, 7000.0, .05, b.hatVol * (if (q % 4 == 0) .7 else 1.0), 60.0, at, .25)
        if (b.lowVol > 0 && b.lowMask and bit != 0) m(b.low, b.note(root + b.chord[(if (q >= n * 3 / 4) 1 else 0) % b.chord.size]) / 2 * (if (b.root < 100) 2 else 1), .7, b.lowVol, b.lowDec, at)
        if (q % 2 == 0 && (q / 2 + bar) % 8 != 5) { val d = motif[q / 2 % 8]; mel = (mel + (if (d == 0) (if (mel > (b.lo + b.hi) / 2) -1 else 1) else d)).coerceIn(b.lo, b.hi); if (mr.next(100) < b.dens + ten * 40) m(b.lead, b.note(mel), max(.6, 3 / b.leadDec), b.leadVol, b.leadDec, at, (q % 4 - 1) * .25) }
        if (b.arpVol > 0 && b.arpMask and bit != 0) m(b.arp, b.note(root + l + b.chord[(q / 2) % b.chord.size]), .3, b.arpVol, 8.0, at, .4)
        if (ten > .35 && q % 4 == 2) m(6, b.note(root + l + q / 4), .3, .07, 9.0, at, .4); if (ten > .65 && q % 2 == 1) m(3, 5200.0, .04, .022, 70.0, at, -.3)
    }

    // ═══════════ 합성: 소리 하나씩 n 칸을 만들어 더함 ═══════════
    private fun sin1(c: Double): Double { val x = (c - floor(c)) * 4096; val i = x.toInt(); val a = SIN[i]; return a + (SIN[i + 1] - a) * (x - i) }
    private fun voice(x: V, l: DoubleArray, r: DoubleArray, n: Int) {
        var i = 0; if (x.t < 0) { val k = min(n.toDouble(), ceil(-x.t * rate)).toInt(); x.t += k * dt; i = k; if (i >= n) return }
        val pl = x.vol * (1 - max(0.0, x.pan)); val pr = x.vol * (1 + min(0.0, x.pan)); val kd = x.kind; val plain = x.slide == 0.0; val inc = x.f * dt
        while (i < n) {
            val t = x.t; if (t >= x.len || x.g <= 0) { x.t = x.len; return }; x.t = t + dt; val env = x.e * min(1.0, t * 700) * min(1.0, (x.len - t) * 60); x.e *= x.ek; x.ph += if (plain) inc else max(20.0, x.f + x.slide * t) * dt; val p = x.ph; val a = x.a; val b = x.b; x.a *= x.ak; x.b *= x.bk
            var o = when (kd) {
                0 -> env * (sin1(p) + .35 * a * sin1(p * 3.93) + (if (b > .004) .12 * b * sin1(p * 9.2) else 0.0))
                1 -> env * sin1(p + 1.6 * a * sin1(p * 1.5) * TAU1)
                2 -> env * (sin1(p) + .6 * sin1(p * 1.71) + .4 * sin1(p * 2.63) * a) * .6
                3 -> { val k = min(.95, max(20.0, x.f + x.slide * t) * dt * 6); x.lp += (noise() - x.lp) * k; env * x.lp }
                4 -> env * min(1.0, t * 9) * (sin1(p) + .3 * sin1(p * 2.003) + .12 * sin1(p * 3.01))
                5 -> env * sin1(p + 1.5 * (1 - a))
                7 -> env * .8 * (sin1(p) + sin1(p * 3) / 3 + sin1(p * 5) / 5 + sin1(p * 7) / 7)
                8 -> env * sin1(p + 1.9 * a * sin1(p * 3.5) * TAU1) * .9 + env * .2 * b * sin1(p * 6.27)
                9 -> env * .7 * (sin1(p) + sin1(p * 2.004) / 2 + a * (sin1(p * 3) / 3 + sin1(p * 4.01) / 4 + sin1(p * 5) / 5))
                10 -> min(1.0, (x.len - t) * 200) * (noise() * .7 * exp(-t * 420) + sin1(p) * .5 * a + sin1(p * 3.7) * .35 * b)
                11 -> { val w = p + .10 * x.f / 440 * sin1(t * 5.1) * min(1.0, t * 3); env * min(1.0, t * 16) * (sin1(w) + .22 * sin1(w * 2) + .06 * sin1(w * 3)) }
                12 -> env * (sin1(p) + .28 * a * sin1(p * 4) + .10 * b * sin1(p * 9.9)) * 1.1
                13 -> env * min(1.0, t * 40) * .62 * (sin1(p) + .55 * sin1(p * 2) + .28 * sin1(p * 3) + .16 * sin1(p * 4))
                14 -> env * (sin1(p) + .5 * a * sin1(p * 2) + .28 * b * sin1(p * 3))
                15 -> env * (sin1(p) + .30 * a * sin1(p * 5.43) + .10 * b * sin1(p * 8.9)) * 1.05
                16 -> { val h = min(1.0, t * 4); env * h * .5 * (sin1(p) + sin1(p * 1.0035) + .45 * (sin1(p * 2) + sin1(p * 2.007)) + .22 * sin1(p * 3) + .12 * sin1(p * 4)) }
                else -> { val z = x.buf ?: pluck(x.f).also { x.buf = it }; val h = x.pos; val q = if (h + 1 == z.size) 0 else h + 1; val y = z[h]; z[h] = (y + z[q]) * .4985; x.pos = q; y * min(1.0, t * 500) * min(1.0, (x.len - t) * 30) }
            }
            if (x.out > 0) { x.g -= x.out; o *= max(0.0, x.g) }; l[i] += o * pl; r[i] += o * pr; i++
        }
    }
    /** 뜯는 줄의 첫 떨림: 날카로운 잡음이 아니라 부드럽게 다듬은 모양으로 시작 */
    private fun pluck(f: Double): DoubleArray { val n = max(8, (rate / f - .5).roundToInt()); val a = DoubleArray(n) { noise() }; repeat(3) { var last = a[n - 1]; for (i in 0 until n) { val y = a[i]; a[i] = (last + y * 2 + a[(i + 1) % n]) / 4; last = y } }; val avg = a.average(); var top = 1e-9; for (i in 0 until n) { a[i] -= avg; top = max(top, abs(a[i])) }; for (i in 0 until n) a[i] = a[i] / top * .85; return a }

    private val sl = DoubleArray(BLOCK); private val sr = DoubleArray(BLOCK); private val ml = DoubleArray(BLOCK); private val mr2 = DoubleArray(BLOCK)
    /** o 에 왼쪽 · 오른쪽을 번갈아 frames 칸 채움 (-1 ~ 1) */
    fun fill(o: FloatArray, frames: Int) {
        var done = 0
        while (done < frames) {
            val n = min(BLOCK, frames - done); val on = musicOn && music > .001f; val b = song
            if (if (!on) now != null else b !== now) { if (now != null) hush(); if (on) { now = b; step = 0; left = 0.03; mel = (b.lo + b.hi) / 2; motif = IntArray(8) { b.motif[it % b.motif.size] }; mr = Rng(b.seed) } else now = null; flush = true }
            if (now != null) { val one = 60 / (b.bpm + tension * b.tens) / 4; while (left < n * dt) { tick(b, max(0.0, left), one); left += one }; left -= n * dt }
            sl.fill(0.0, 0, n); sr.fill(0.0, 0, n); ml.fill(0.0, 0, n); mr2.fill(0.0, 0, n)
            var k = v.size - 1; while (k >= 0) { val x = v[k]; if (x.t >= x.len) { v[k] = v[v.size - 1]; v.removeAt(v.size - 1) } else if (x.mus) voice(x, ml, mr2, n) else voice(x, sl, sr, n); k-- }
            echo(n, if (now != null) b.echo else 0.0, 60 / b.bpm / 4 * 3)
            // 크기를 바꿔도 '지직' 하지 않게 조금씩 따라감
            val s1 = (sfx * sfx).toDouble(); val m1 = music * music * (now?.gain ?: b.gain); for (i in 0 until n) { sg += (s1 - sg) * .004; mg += (m1 - mg) * .004; val a = soft(sl[i] * sg + ml[i] * mg); val c = soft(sr[i] * sg + mr2[i] * mg); dl = a - ax + dl * ck; dr = c - cx + dr * ck; ax = a; cx = c; o[(done + i) * 2] = dl.toFloat(); o[(done + i) * 2 + 1] = dr.toFloat() }
            done += n
        }
    }
    /** 메아리: 점 8분음표 뒤에 반대쪽에서 조금 작게 */
    private fun echo(n: Int, amount: Double, sec: Double) {
        if (amount <= 0 && eg < 1e-4) { if (ex.isNotEmpty()) { ex.fill(0.0); ey.fill(0.0); ex = DoubleArray(0); ey = ex }; eg = 0.0; flush = false; return }; val size = (rate * 1.2).toInt(); if (ex.isEmpty()) { ex = DoubleArray(size); ey = DoubleArray(size); ep = 0 }; val d = min(size - 1, (sec * rate).toInt())
        for (i in 0 until n) { eg += ((if (flush) 0.0 else amount) - eg) * .0012; var h = ep - d; if (h < 0) h += size; val a = ey[h]; val b = ex[h]; ex[ep] = ml[i] * .8 + a * .42; ey[ep] = mr2[i] * .8 + b * .42; ml[i] += a * eg; mr2[i] += b * eg; if (++ep == size) ep = 0 }
        if (flush && eg < 1e-3) { ex.fill(0.0); ey.fill(0.0); flush = false }
    }
    // 낮은 북 · 베이스를 부드럽게 누를 때 한쪽으로 치우치는 것을 되돌림 (8 Hz 아래만 뺌)
    private var dl = 0.0; private var dr = 0.0; private var ax = 0.0; private var cx = 0.0; private val ck = 1 - 2 * PI * 8 / rate
    private fun soft(x: Double): Double { val y = x * 1.15; return if (abs(y) < .3) y * (1 - y * y / 3) else tanh(y) }
    /** 다시 켤 때: 끊긴 소리를 이어 내지 않게 모두 비움 */
    fun reset() { v.clear(); now = null; ex = DoubleArray(0); ey = ex; eg = 0.0; dl = 0.0; dr = 0.0; ax = 0.0; cx = 0.0 }
    companion object { const val BLOCK = 64; const val MAX = 44; const val FADE = .09; private const val TAU1 = 1 / (2 * PI); private val SIN = DoubleArray(4098) { sin(it * 2 * PI / 4096) } }
}
