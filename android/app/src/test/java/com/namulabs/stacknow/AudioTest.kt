package com.namulabs.stacknow

import com.namulabs.stacknow.core.*
import org.junit.Assert.*
import org.junit.Before
import org.junit.Test
import java.io.File
import java.nio.ByteBuffer
import java.nio.ByteOrder
import kotlin.math.*

/**
 * 모든 음악 · 곡 바꾸기 · 효과음 묶음을 장치 없이 계산해서 재 봄: 길게 이어지는 잡음(1.3 의 '비 오는 창가'), 튀는 소리, 치우침, 넘침, 앞 곡이 남는 것, 곡마다 다른 크기.
 * SN_SND 폴더를 주면 들어 볼 수 있는 파일로도 남김
 */
@org.junit.runner.RunWith(org.robolectric.RobolectricTestRunner::class)
@org.robolectric.annotation.Config(sdk = [35])
class AudioTest {
    private val rate = 48000
    @Before fun table() { Catalog.load(File("../../src/shop.tsv").readText()) }
    private fun songs() = Catalog.of("bgm")
    private fun synth(r: Int = rate) = Synth(r).apply { sfx = 1f; music = 1f; musicOn = true }
    /** 두 채널을 이어 붙인 sec 초 */
    private fun Synth.run(sec: Double, block: Int = 192): FloatArray { val n = (sec * rate).toInt(); val o = FloatArray(n * 2); val b = FloatArray(block * 2); var i = 0; while (i < n) { val k = min(block, n - i); fill(b, k); b.copyInto(o, i * 2, 0, k * 2); i += k }; return o }
    private fun mono(a: FloatArray) = DoubleArray(a.size / 2) { (a[it * 2] + a[it * 2 + 1]) / 2.0 }
    private fun save(n: String, a: FloatArray) { val d = System.getProperty("sn.snd") ?: ""; if (d.isEmpty()) return; File(d).mkdirs(); val b = ByteBuffer.allocate(44 + a.size * 2).order(ByteOrder.LITTLE_ENDIAN); b.put("RIFF".toByteArray()).putInt(36 + a.size * 2).put("WAVEfmt ".toByteArray()).putInt(16).putShort(1).putShort(2).putInt(rate).putInt(rate * 4).putShort(4).putShort(16).put("data".toByteArray()).putInt(a.size * 2); for (x in a) b.putShort((x * 32767).roundToInt().coerceIn(-32768, 32767).toShort()); File(d, "$n.wav").writeBytes(b.array()) }

    private val re = DoubleArray(2048); private val im = DoubleArray(2048); private val ct = DoubleArray(1024) { cos(-2 * PI * it / 2048) }; private val st = DoubleArray(1024) { sin(-2 * PI * it / 2048) }; private val win = DoubleArray(2048) { .5 - .5 * cos(2 * PI * it / 2048) }
    private fun fft() { val n = 2048; var j = 0; for (i in 1 until n) { var b = n shr 1; while (j and b != 0) { j = j xor b; b = b shr 1 }; j = j xor b; if (i < j) { val t = re[i]; re[i] = re[j]; re[j] = t } }; im.fill(0.0); var l = 2; while (l <= n) { val a = n / l; for (i in 0 until n step l) for (k in 0 until l / 2) { val c = ct[a * k]; val s = st[a * k]; val p = i + k; val q = p + l / 2; val x = re[q] * c - im[q] * s; val y = re[q] * s + im[q] * c; re[q] = re[p] - x; im[q] = im[p] - y; re[p] += x; im[p] += y }; l *= 2 } }
    /** 1.5 ~ 16 kHz 가 잡음처럼 고르고(평탄도) 들릴 만큼 큰 상태가 가장 길게 이어진 시간(초) */
    private fun noiseRun(m: DoubleArray): Double {
        val hop = 1024; val lo = 1500 * 2048 / rate; val hi = 16000 * 2048 / rate; var best = 0; var cur = 0; var i = 0
        while (i + 2048 <= m.size) { for (k in 0 until 2048) re[k] = m[i + k] * win[k]; fft(); var lg = 0.0; var sum = 0.0; for (k in lo until hi) { val p = re[k] * re[k] + im[k] * im[k] + 1e-14; lg += ln(p); sum += p }; val c = hi - lo; val flat = exp(lg / c) / (sum / c); val db = 10 * log10(sum / (2048.0 * 2048 * .375 / 2) + 1e-12); cur = if (flat > .25 && db > -62) cur + 1 else 0; best = max(best, cur); i += hop }
        return best * hop / rate.toDouble()
    }
    /** 귀에 들리는 크기에 가까운 값 (ITU BS.1770 의 거름 · 조용한 토막은 뺌) */
    private fun loud(a: FloatArray): Double {
        val z = DoubleArray(a.size / 2); for (ch in 0..1) { var x1 = 0.0; var x2 = 0.0; var y1 = 0.0; var y2 = 0.0; var u1 = 0.0; var u2 = 0.0; var w1 = 0.0; var w2 = 0.0; for (i in z.indices) { val x = a[i * 2 + ch].toDouble(); val y = 1.53512485958697 * x - 2.69169618940638 * x1 + 1.19839281085285 * x2 + 1.69065929318241 * y1 - .73248077421585 * y2; x2 = x1; x1 = x; val w = y - 2 * u1 + u2 + 1.99004745483398 * w1 - .99007225036621 * w2; u2 = u1; u1 = y; y2 = y1; y1 = y; w2 = w1; w1 = w; z[i] += w * w } }
        val n = rate * 2 / 5; val p = (0 until z.size / n).map { b -> var s = 0.0; for (i in b * n until b * n + n) s += z[i]; s / n }.filter { it > 1e-7 }; val g = p.average() * .1; return -.691 + 10 * log10(p.filter { it > g }.average())
    }
    /** 앞뒤와 이어지지 않고 한 칸에서 툭 끊긴 정도: 네 칸 이웃으로 짐작한 값과의 차이 */
    private fun click(m: DoubleArray, from: Int = 0, to: Int = m.size): Double { var t = 0.0; for (i in max(4, from) until to) t = max(t, abs(m[i] - 4 * m[i - 1] + 6 * m[i - 2] - 4 * m[i - 3] + m[i - 4])); return t }
    private fun rms(m: DoubleArray, from: Int = 0, to: Int = m.size): Double { var s = 0.0; for (i in from until to) s += m[i] * m[i]; return 20 * log10(sqrt(s / max(1, to - from)) + 1e-9) }

    @Test fun everySong() {
        val bad = ArrayList<String>(); val ls = LinkedHashMap<String, Double>(); val rep = StringBuilder()
        for (it in songs()) for (ten in listOf(0f, 1f)) {
            val s = synth(); s.song = Bgm(it); s.tension = ten; val a = s.run(if (ten == 0f) 32.0 else 12.0); val m = mono(a); if (ten == 0f) { save(it.id, a); ls[it.id] = loud(a) }
            val peak = a.maxOf { abs(it) }; val dc = m.average(); val nr = noiseRun(m); val ck = click(m); var q = 0; var gap = 0; for (x in m) { if (abs(x) < 1e-4) q++ else q = 0; gap = max(gap, q) }
            rep.append(String.format("%-11s %.0f loud %6.1f peak %.2f dc %+.4f noise %.2f click %.3f gap %.2f voices %d\n", it.id, ten, loud(a), peak, dc, nr, ck, gap / rate.toDouble(), s.voices))
            if (a.any { !it.isFinite() }) bad.add("${it.id} 숫자가 아님"); if (peak > .95f) bad.add("${it.id} 넘침 $peak"); if (abs(dc) > .002) bad.add("${it.id} 치우침 $dc"); if (nr > .30) bad.add("${it.id} 이어지는 잡음 ${nr}초"); if (gap > rate * 2.5) bad.add("${it.id} 소리가 빔"); if (s.voices > 60) bad.add("${it.id} 음이 쌓임 ${s.voices}")
        }
        println(rep); val mid = ls.values.sorted()[ls.size / 2]; println("가운데 크기 $mid"); for ((n, v) in ls) if (abs(v - LOUD) > 1.2) bad.add("$n 크기 $v (맞출 값 $LOUD, gain × ${10.0.pow((LOUD - v) / 20)})"); assertEquals("", bad.joinToString("\n"))
    }
    /** 어떤 곡에서 어떤 곡으로 바꾸어도: 잡음 · 튀는 소리 없이, 앞 곡이 남지 않고, 처음부터 튼 것과 같아짐 */
    @Test fun everySwitch() {
        val l = songs(); val bad = ArrayList<String>(); val alone = l.map { val s = synth(); s.song = Bgm(it); s.run(.3); mono(s.run(2.2)) }; var worst = 0.0; var far = -99.0
        for (x in l) for ((j, y) in l.withIndex()) { if (x === y) continue; val s = synth(); s.song = Bgm(x); s.run(2.6); s.song = Bgm(y); val t = s.run(.3); val m = mono(s.run(2.2)); val w = mono(t); val n = "${x.id} → ${y.id}"
            val c = click(w); worst = max(worst, c); val nr = noiseRun(w + m); if (nr > .30) bad.add("$n 잡음 $nr"); if ((w + m).any { !it.isFinite() || abs(it) > .95 }) bad.add("$n 넘침")
            val a = alone[j]; val d = rms(DoubleArray(m.size) { m[it] - a[it] }) - rms(a); if (y.id !in NOISY) { far = max(far, d); if (d > -12) bad.add("$n 앞 곡이 남음 $d dB") }
        }
        println("바꿀 때 가장 큰 튐 $worst · 처음부터 튼 것과의 차이 $far dB"); assertEquals("", bad.joinToString("\n"))
    }
    @Test fun stopPauseAndQuickSwitch() {
        val l = songs(); val bad = ArrayList<String>()
        for (x in l) {
            var s = synth(); s.song = Bgm(x); s.run(4.0); s.musicOn = false; s.run(.6); var r = rms(mono(s.run(1.0))); if (r > -75) bad.add("${x.id} 끈 뒤에도 남음 $r"); if (s.voices > 0) bad.add("${x.id} 끈 뒤 음 ${s.voices}")
            s = synth(); s.song = Bgm(x); s.run(3.3); s.reset(); val m = mono(s.run(.05)); r = m.take(48).maxOf { abs(it) }; if (r > .02) bad.add("${x.id} 다시 켤 때 튐 $r")
            val t = synth(); t.song = Bgm(x); val a = mono(t.run(6.0, 192)); val q = synth(); q.song = Bgm(x); val b = mono(q.run(6.0, 137)); if (x.id !in NOISY) { val d = rms(DoubleArray(a.size) { a[it] - b[it] }) - rms(a); if (d > -30) bad.add("${x.id} 토막 크기에 따라 달라짐 $d dB") }
        }
        // 상점에서 곡을 빠르게 넘겨 보기
        for (ms in listOf(5, 30, 90, 250)) { val s = synth(); var a = DoubleArray(0); for (i in 0 until 60) { s.song = Bgm(l[i * 7 % l.size]); a += mono(s.run(ms / 1000.0)) }; if (a.any { abs(it) > .95 }) bad.add("빠르게 넘기기 $ms 넘침"); if (noiseRun(a) > .35) bad.add("빠르게 넘기기 $ms 잡음 ${noiseRun(a)}"); if (s.voices > 88) bad.add("음이 쌓임 ${s.voices}"); s.musicOn = false; s.run(.6); if (rms(mono(s.run(.5))) > -75) bad.add("빠르게 넘긴 뒤 남음") }
        assertEquals("", bad.joinToString("\n"))
    }
    /** 묶음마다 모든 효과음: 넘치거나 치우치지 않고 끝나며, 음악 위에 겹쳐도 넘치지 않음 */
    @Test fun everySoundPack() {
        val bad = ArrayList<String>(); val base = HashMap<Snd, Double>()
        for (p in Catalog.of("sfx")) for (s in Snd.entries) {
            val x = Sfx(); x.sfx = 1f; x.music = 0f; x.pack = SfxPack(p); Sfx::class.java.getDeclaredField("paused").apply { isAccessible = true }.setBoolean(x, false); x.play(s, 3); val o = FloatArray(x.rate * 6 * 2); x.render(o, x.rate * 6); val m = mono(o); val at = "${p.id} $s"
            if (o.any { !it.isFinite() }) bad.add("$at 숫자가 아님"); if (o.maxOf { abs(it) } > .97f) bad.add("$at 넘침 ${o.maxOf { abs(it) }}"); if (abs(m.average()) > .003) bad.add("$at 치우침"); if (rms(m, m.size * 3 / 4) > -70) bad.add("$at 끝나지 않음 ${rms(m, m.size * 3 / 4)}"); if (m.maxOf { abs(it) } < .004) bad.add("$at 안 들림 ${m.maxOf { abs(it) }}")
            val e = 20 * log10(m.maxOf { abs(it) }); if (p.price == 0 && s !in base) base[s] = e else if (abs(e - (base[s] ?: e)) > 14) bad.add("$at 처음 소리와 크기가 너무 다름 ${e - base[s]!!} dB")
        }
        assertEquals("", bad.joinToString("\n"))
    }
    private companion object { const val LOUD = -19.0
        /** 잡음(북채 · 뜯는 줄)이 들어 있어 같은 자리의 값이 매번 다른 곡 */
        val NOISY = setOf("bgm.lofi", "bgm.moon", "bgm.arcade", "bgm.neon", "bgm.grand", "bgm.train", "bgm.market", "bgm.clock", "bgm.robot", "bgm.march", "bgm.jazz", "bgm.fest", "bgm.palace", "bgm.grain") }
}
