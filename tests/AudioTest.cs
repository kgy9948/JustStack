// 소리 시험: 모든 음악 · 곡 바꾸기 · 효과음 묶음을 장치 없이 계산해서 재 봄 (소리는 나지 않음). 길게 이어지는 잡음, 튀는 소리, 치우침, 넘침, 앞 곡이 남는 것, 곡마다 다른 크기, 빠르기
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using StackNow.Core;

namespace StackNow.Tests
{
    static partial class Program
    {
        const int Hz = 48000; const double Loud = -19;
        /// <summary>잡음(북채 · 뜯는 줄)이 들어 있어 같은 자리의 값이 매번 다른 곡</summary>
        static readonly HashSet<string> Noisy = new HashSet<string>("lofi moon arcade neon grand train market clock robot march jazz fest palace grain".Split(' ').Select(x => "bgm." + x));
        static Synth Syn() => new Synth(Hz) { Sfx = 1, Music = 1, MusicOn = true };
        static float[] Run(Synth s, double sec, int block = 480) { int n = (int)(sec * Hz); var o = new float[n * 2]; for (int i = 0; i < n; i += block) s.Fill(o, Math.Min(block, n - i), i * 2); return o; }
        static double[] Mono(float[] a) { var m = new double[a.Length / 2]; for (int i = 0; i < m.Length; i++) m[i] = (a[i * 2] + a[i * 2 + 1]) / 2.0; return m; }
        static double Rms(double[] m, int from = 0) { double s = 0; for (int i = from; i < m.Length; i++) s += m[i] * m[i]; return 20 * Math.Log10(Math.Sqrt(s / Math.Max(1, m.Length - from)) + 1e-9); }
        static void Fft(double[] re, double[] im) { int n = re.Length; for (int i = 1, j = 0; i < n; i++) { int b = n >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { var t = re[i]; re[i] = re[j]; re[j] = t; } } Array.Clear(im, 0, n); for (int l = 2; l <= n; l *= 2) { double wr = Math.Cos(-2 * Math.PI / l), wi = Math.Sin(-2 * Math.PI / l); for (int i = 0; i < n; i += l) { double c = 1, s = 0; for (int k = 0; k < l / 2; k++) { int p = i + k, q = p + l / 2; double x = re[q] * c - im[q] * s, y = re[q] * s + im[q] * c; re[q] = re[p] - x; im[q] = im[p] - y; re[p] += x; im[p] += y; double c2 = c * wr - s * wi; s = c * wi + s * wr; c = c2; } } } }
        /// <summary>1.5 ~ 16 kHz 가 잡음처럼 고르고(평탄도) 들릴 만큼 큰 상태가 가장 길게 이어진 시간(초)</summary>
        static double NoiseRun(double[] m)
        {
            int lo = 1500 * 2048 / Hz, hi = 16000 * 2048 / Hz, best = 0, cur = 0; var re = new double[2048]; var im = new double[2048];
            for (int i = 0; i + 2048 <= m.Length; i += 1024) { for (int k = 0; k < 2048; k++) re[k] = m[i + k] * (.5 - .5 * Math.Cos(2 * Math.PI * k / 2048)); Fft(re, im); double lg = 0, sum = 0; for (int k = lo; k < hi; k++) { double p = re[k] * re[k] + im[k] * im[k] + 1e-14; lg += Math.Log(p); sum += p; } int c = hi - lo; double flat = Math.Exp(lg / c) / (sum / c), db = 10 * Math.Log10(sum / (2048.0 * 2048 * .375 / 2) + 1e-12); cur = flat > .25 && db > -62 ? cur + 1 : 0; best = Math.Max(best, cur); }
            return best * 1024.0 / Hz;
        }
        /// <summary>귀에 들리는 크기에 가까운 값 (ITU BS.1770 의 거름 · 조용한 토막은 뺌)</summary>
        static double LoudOf(float[] a)
        {
            var z = new double[a.Length / 2]; for (int ch = 0; ch < 2; ch++) { double x1 = 0, x2 = 0, y1 = 0, y2 = 0, u1 = 0, u2 = 0, w1 = 0, w2 = 0; for (int i = 0; i < z.Length; i++) { double x = a[i * 2 + ch], y = 1.53512485958697 * x - 2.69169618940638 * x1 + 1.19839281085285 * x2 + 1.69065929318241 * y1 - .73248077421585 * y2; x2 = x1; x1 = x; double w = y - 2 * u1 + u2 + 1.99004745483398 * w1 - .99007225036621 * w2; u2 = u1; u1 = y; y2 = y1; y1 = y; w2 = w1; w1 = w; z[i] += w * w; } }
            int n = Hz * 2 / 5; var p = Enumerable.Range(0, z.Length / n).Select(b => { double s = 0; for (int i = b * n; i < b * n + n; i++) s += z[i]; return s / n; }).Where(v => v > 1e-7).ToList(); double g = p.Average() * .1; return -.691 + 10 * Math.Log10(p.Where(v => v > g).Average());
        }
        static bool Over(float[] a, float max) => a.Any(v => float.IsNaN(v) || float.IsInfinity(v) || Math.Abs(v) > max);
        static readonly ParallelOptions Few = new ParallelOptions { MaxDegreeOfParallelism = 4 };
        static void AudioTest()
        {
            var l = Catalog.Of("bgm"); Check(l.Count >= 22, "곡 수 " + l.Count); var ls = new Dictionary<string, double>();
            Parallel.ForEach(l, Few, it =>
            {
                foreach (float ten in new[] { 0f, 1f })
                {
                    var s = Syn(); s.Song = new Bgm(it); s.Tension = ten; var a = Run(s, ten == 0 ? 32 : 12); var m = Mono(a); double nr = NoiseRun(m), dc = m.Average(), v = LoudOf(a); int q = 0, gap = 0; foreach (double x in m) { q = Math.Abs(x) < 1e-4 ? q + 1 : 0; gap = Math.Max(gap, q); } if (ten == 0) lock (ls) ls[it.Id] = v;
                    Check(!Over(a, .95f), it.Id + " 넘침"); Check(Math.Abs(dc) <= .002, $"{it.Id} 치우침 {dc}"); Check(nr <= .30, $"{it.Id} 이어지는 잡음 {nr:0.00}초"); Check(gap <= Hz * 2.5, it.Id + " 소리가 빔"); Check(s.Voices <= 60, it.Id + " 음이 쌓임 " + s.Voices); if (ten == 0) Check(Math.Abs(v - Loud) <= 1.2, $"{it.Id} 크기 {v:0.0}");
                }
                { var s = Syn(); s.Song = new Bgm(it); Run(s, 4); s.MusicOn = false; Run(s, .6); double r = Rms(Mono(Run(s, 1))); Check(r <= -75 && s.Voices == 0, $"{it.Id} 끈 뒤에도 남음 {r:0}"); }
                // 장치가 한 번에 달라는 양이 달라도 (1.3 은 32 의 배수가 아니면 느려졌음) 같은 빠르기
                if (!Noisy.Contains(it.Id)) { var t = Syn(); t.Song = new Bgm(it); var a = Mono(Run(t, 8, 480)); var u = Syn(); u.Song = new Bgm(it); var b = Mono(Run(u, 8, 137)); double d = Rms(a.Zip(b, (x, y) => x - y).ToArray()) - Rms(a); Check(d <= -30, $"{it.Id} 토막 크기에 따라 달라짐 {d:0} dB"); }
            });
            Console.WriteLine($"  음악 {ls.Count}곡 크기 {ls.Values.Min():0.0} ~ {ls.Values.Max():0.0}");
            // 어떤 곡에서 어떤 곡으로 바꾸어도: 잡음 · 넘침 없이, 앞 곡이 남지 않고, 처음부터 튼 것과 같아짐
            var alone = new double[l.Count][]; Parallel.For(0, l.Count, Few, i => { var s = Syn(); s.Song = new Bgm(l[i]); Run(s, .3); alone[i] = Mono(Run(s, 2.2)); }); int pairs = 0; double far = -99;
            Parallel.For(0, l.Count, Few, i => { for (int j = 0; j < l.Count; j++) { if (i == j) continue; var s = Syn(); s.Song = new Bgm(l[i]); Run(s, 2.6); s.Song = new Bgm(l[j]); var t = Run(s, .3); var a = Run(s, 2.2); var m = Mono(a); string n = l[i].Id + " → " + l[j].Id; double nr = NoiseRun(Mono(t).Concat(m).ToArray()); Check(nr <= .30, $"{n} 잡음 {nr:0.00}"); Check(!Over(t, .95f) && !Over(a, .95f), n + " 넘침"); if (!Noisy.Contains(l[j].Id)) { double d = Rms(m.Zip(alone[j], (x, y) => x - y).ToArray()) - Rms(alone[j]); lock (ls) far = Math.Max(far, d); Check(d <= -12, $"{n} 앞 곡이 남음 {d:0} dB"); } lock (ls) pairs++; } });
            Console.WriteLine($"  곡 바꾸기 {pairs}가지, 처음부터 튼 것과의 가장 큰 차이 {far:0} dB");
            foreach (int ms in new[] { 5, 30, 90, 250 }) { var s = Syn(); var all = new List<float>(); for (int i = 0; i < 60; i++) { s.Song = new Bgm(l[i * 7 % l.Count]); all.AddRange(Run(s, ms / 1000.0)); } var a = all.ToArray(); Check(!Over(a, .95f), "빠르게 넘기기 넘침 " + ms); Check(NoiseRun(Mono(a)) <= .35, "빠르게 넘기기 잡음 " + ms); Check(s.Voices <= 88, "음이 쌓임 " + s.Voices); s.MusicOn = false; Run(s, .6); Check(Rms(Mono(Run(s, .5))) <= -75, "빠르게 넘긴 뒤 남음 " + ms); }
            // 묶음마다 모든 효과음
            Parallel.ForEach(Catalog.Of("sfx"), Few, p => { var pack = new SfxPack(p); foreach (Snd s in Enum.GetValues(typeof(Snd))) { var x = new Synth(Hz) { Sfx = 1, Music = 0 }; Sounds.Play(s, 3, (int kind, double f, double len, double vol, double dec, double at, double slide, double pan) => { pack.Apply(ref kind, ref f, ref len, ref vol, ref dec, ref slide); x.Add(kind, f, len, vol, dec, at, slide, pan); }); var o = Run(x, 6); var m = Mono(o); string n = p.Id + " " + s; Check(!Over(o, .97f), n + " 넘침"); Check(Math.Abs(m.Average()) <= .003, n + " 치우침"); Check(Rms(m, m.Length * 3 / 4) <= -70, n + " 끝나지 않음"); Check(m.Max(v => Math.Abs(v)) >= .004, n + " 안 들림"); } });
        }
    }
}
