// 어시스트 시험: 엔진을 직접 돌려 얻은 자리와 똑같은지, 고른 자리까지 정말 가는지, 다시 보기가 맞는지 (Android 판 AssistTest.kt 와 같은 내용)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StackNow.Core;

namespace StackNow.Tests
{
    static partial class Program
    {
        static readonly SetKind[] Fams = { SetKind.Full, SetKind.Four, SetKind.Five, SetKind.Six };
        static void Fill(Game g, Random r, int high) { Array.Clear(g.G, 0, g.G.Length); for (int x = 0; x < g.W; x++) { int h = r.Next(high + 1); for (int y = 0; y < h; y++) if (r.Next(100) < 82) g.Put(x, y, (Grain)(1 + r.Next(3)), 0); } for (int y = 0; y < high; y++) if (Enumerable.Range(0, g.W).All(x => g.G[g.At(x, y)] != 0)) g.G[g.At(r.Next(g.W), y)] = 0; g.FindBonds(); }
        static string Cells(Game g, int y) => string.Join(",", Spec.Cells[g.Cur.Shape][g.R].Select(p => g.At(g.X + p.X, y + p.Y)).OrderBy(v => v)); static string Cells(Place p) => string.Join(",", p.Cells);
        /// <summary>엔진 자체를 눌러 가며 갈 수 있는 곳을 모두 (느리지만 틀릴 수 없는 답)</summary>
        static HashSet<string> Brute(Game g0)
        {
            var o = new HashSet<string>(); var seen = new HashSet<long>(); var q = new Queue<Game>(); g0.Cfg.Soft100 = 24000; q.Enqueue(g0.Clone());
            while (q.Count > 0)
            {
                var g = q.Dequeue(); long k = ((((g.X + 9L) * 64 + g.Y + 9) * 4 + g.R) * 8 + g.UpKicks) * 2 + (g.Facing > 0 ? 1 : 0); if (!seen.Add(k)) continue; o.Add(Cells(g, g.GhostY()));
                foreach (var a in new[] { Act.Left, Act.Right, Act.Cw, Act.Ccw, Act.Flip }) { var n = g.Clone(); int x = n.X; n.Press(a); n.Release(a); if (a <= Act.Right && n.X == x) continue; q.Enqueue(n); }
                if (g.GhostY() < g.Y) { var n = g.Clone(); n.Press(Act.Soft); n.Step(); n.Release(Act.Soft); q.Enqueue(n); }
            }
            return o;
        }
        static void AssistTest()
        {
            var r = new Random(11); var a = new Assist(); int total = 0, tucks = 0, w4 = 0;
            for (int t = 0; t < 44; t++)
            {
                int w = new[] { 12, 8, 16, 12, 4 }[t % 5]; if (w == 4 && t % 4 > 1) w = 8; if (w == 4) w4++; var c = new Config { Mode = Mode.Practice, Gravity = GravityKind.None, Seed = (ulong)t + 1, Set = Fams[t % 4], Width = w, Rift = false }; var g = new Session(c).Me; Fill(g, r, 3 + r.Next(7)); var bag = Spec.Bags[(int)c.Set]; g.SetPiece(new Piece(c.Set == SetKind.Six && t % 2 == 0 ? Spec.Six0 + r.Next(60) : bag[r.Next(bag.Length)], Grain.Water)); if (g.Phase != Phase.Play) continue;
                for (int i = r.Next(5); i > 0; i--) { g.Press(Act.Left); g.Release(Act.Left); } var want = Brute(g); var l = a.Find(g); var got = new HashSet<string>(l.Select(Cells)); Eq(l.Count, got.Count, "겹치는 자리 없음"); Check(got.SetEquals(want), $"어시스트 판 {t} {c.Set} 너비 {w}: {got.Count} ≠ {want.Count}"); total += l.Count; tucks += l.Count(p => p.Tuck);
            }
            Check(total > 800 && tucks > 40, $"자리 {total} 끼우기 {tucks}"); int went = 0;
            // 모든 자리로 실제로 보내 봄: 낙하 빠르기마다
            for (int t = 0; t < 36; t++)
            {
                var c = new Config { Mode = Mode.Endless, Gravity = (GravityKind)(t % 5), Seed = (ulong)t + 7, Set = Fams[t / 5 % 4], Width = t % 3 == 0 ? 8 : 12, Das100 = 13000, Soft100 = t % 2 == 0 ? 0 : 4000 }; var s0 = new Session(c); Fill(s0.Me, r, 3 + r.Next(6)); s0.Me.Level = t % 4 == 3 ? 17 : 3; for (int i = r.Next(30); i > 0; i--) s0.Me.Step(); if (s0.Me.Phase != Phase.Play || !s0.Me.HasPiece) continue;
                foreach (var p in a.Find(s0.Me))
                {
                    var s = new Session(c); s.Me = s0.Me.Clone(); var run = new AssistRun(s); string hit = null; s.OnInput = k => { if (k.Code == ((int)Act.Hard | 0x80)) hit = Cells(s.Me, s.Me.GhostY()); }; int sf = c.Soft100; run.Go(p); for (int k = 0; run.Busy && k < 400; k++) { s.Step(); run.Pump(); }
                    Eq(hit, Cells(p), $"가는 길 판 {t} {c.Gravity} 끼우기 {p.Tuck}"); Eq(c.Soft100, sf, "속도 되돌림"); Check(!s.Me.Held(Act.Soft), "내리기 뗌"); c.Assist = false; went++;
                }
            }
            Check(went > 500, "보내 본 자리 " + went); string dir = Path.Combine(Path.GetTempPath(), "sn_as_" + System.Diagnostics.Process.GetCurrentProcess().Id + ".snr");
            // 처음부터 끝까지 어시스트로만 둔 판
            var modes = new[] { Mode.Endless, Mode.Sprint, Mode.Timed, Mode.Four, Mode.Survive, Mode.Versus, Mode.Endless, Mode.Endless };
            for (int i = 0; i < modes.Length; i++)
            {
                var c = Config.For(modes[i]); c.Set = Fams[i % 4]; c.Seed = 100UL + (ulong)i; c.Seconds = 40; c.Goal = 10; if (i == 6) c.Gravity = GravityKind.Instant; if (i == 7) { c.Width = 16; c.Mirror = c.Flow = true; }
                var s = new Session(c); var run = new AssistRun(s); int wait = 0; while (!s.Ended && s.Me.Tick < 240 * 60) { if (!run.Busy && s.Me.Phase == Phase.Play && s.Me.HasPiece && --wait < 0) { var l = a.Find(s.Me); if (l.Count > 0) run.Go(r.Next(4) == 0 ? l[r.Next(l.Count)] : a.Suggest(s.Me, l, 1)[0]); wait = 10 + r.Next(40); } run.Pump(); s.Step(); s.Me.Events.Clear(); }
                if (!s.Ended) s.GiveUp(); Check(s.Me.Pieces > 3, modes[i] + " 조각 " + s.Me.Pieces); Check(s.Cfg.Key().EndsWith("-assist"), "기록은 따로"); Replay.From(s).Save(dir); string keep = Environment.GetEnvironmentVariable("SN_AV"); if (!string.IsNullOrEmpty(keep)) File.Copy(dir, Path.Combine(keep, i + ".snr"), true);   // 폰 엔진 시험에 쓸 파일 (android/app/src/test/resources/snr3)
                var q = Replay.Load(dir); Check(q.Cfg.Assist, "다시 보기에 어시스트 표시"); Check(new Player(q).Matches, modes[i] + " 어시스트 다시 보기");
            }
            { var s = new Session(new Config { Seed = 3 }); s.Tap(Act.Hard); Replay.From(s).Save(dir); using (var z = new System.IO.Compression.GZipStream(File.OpenRead(dir), System.IO.Compression.CompressionMode.Decompress)) { var b = new byte[6]; z.Read(b, 0, 6); Eq((int)b[5], 2, "손으로 둔 판은 1.3 도 여는 형식 그대로"); } Check(!s.Cfg.Key().Contains("assist"), "손으로 둔 기록 이름"); } File.Delete(dir);
            // 짚은 곳에 사람이 바라는 자리가 나오는지
            Game G(string art, int sh) { var g = new Session(new Config { Mode = Mode.Practice, Gravity = GravityKind.None, Rift = false }).Me; g.Load(art); g.SetPiece(new Piece(sh, Grain.Water)); return g; }
            { var g = G("wwwttsswwtt./wwwttsswwtt./wwwttsswwtt./wwwttsswwtt.", 3); var l = a.Find(g); foreach (double y in new[] { .5, 2.5, 8.5, 18.0 }) { var p = a.Pick(g, l, 11.4, y)[0]; Eq(Cells(p), "11,23,35,47", "세로 구멍 높이 " + y); Eq(p.Half, 8, "네 줄"); } }
            { var g = G("............", 5); var l = a.Find(g); for (int x = 1; x <= 10; x++) { var p = a.Pick(g, l, x + .5, 10)[0]; Check(Math.Abs(p.Cells.Average(v => v % 12 + .5) - x - .5) <= 1.3 && p.Cells.Any(v => v % 12 == x), "빈 판 열 " + x); } var alt = a.Pick(g, l, 5.5, .5); Check(alt.Count >= 3 && alt.Select(Cells).Distinct().Count() == alt.Count, "다른 자리"); for (int f = 0; f < 4; f++) Check(a.Pick(g, l, 5.5, .5, Assist.Form(5, f)).All(p => Assist.Form(5, p.R) == Assist.Form(5, f)), "방향만"); for (int n = 1; n <= 5; n++) { var q = a.Suggest(g, l, n); Eq(q.Count, n, "추천 수"); Eq(q.SelectMany(p => p.Cells).Distinct().Count(), q.Sum(p => p.Cells.Length), "추천은 겹치지 않음"); } var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 200; i++) a.Find(g); Console.WriteLine($"  자리 찾기 한 번 {sw.Elapsed.TotalMilliseconds / 200:0.00} ms"); }
        }

        static void PaletteTest()
        {
            for (int h = 0; h < 360; h += 15) foreach (double s in new[] { 0.0, .5, 1 }) foreach (bool d in new[] { true, false })
            {
                var p = Palette.Make(h, s, d); var c = p.Roles(); string n = $"나만의 색 {h} {s} {d}"; for (int i = 0; i < 3; i++) { Check(Palette.Contrast(c[4], c[i]) >= 7, n + " 글"); Check(Palette.Contrast(c[5], c[i]) >= 4.4, n + " 작은 글"); } Check(Palette.Contrast(c[7], c[6]) >= 4.5, n + " 단추 글"); foreach (var b in Catalog.Of("block")) { var q = b.Hex(d ? "dark" : "light"); if (q != null) foreach (int v in q) Check(Seen(b, d ? "dark" : "light", v, c[8]) >= 1.8, $"{b.Id} 이 {n} 판에서 {Seen(b, d ? "dark" : "light", v, c[8]):0.0}"); }
                var r = Palette.Parse(" " + p.Write() + "\r\n"); Check(r != null && r.Dark == d && r.C.SequenceEqual(p.C), n + " 코드 주고받기");
            }
            string ok = Palette.Make(200, .5, true).Write(); foreach (var t in new[] { null, "", "NOWP1.", "NOWP1.!!!", "NOWP2." + ok.Substring(6), ok.Substring(0, ok.Length - 9), "NOWP1." + new string('A', 5000), "NOWP1." + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("{\"v\":1,\"n\":\"x\",\"d\":true,\"c\":[\"#12345\"]}")) }) Check(Palette.Parse(t) == null, "틀린 코드는 받지 않음 " + (t ?? "null").Substring(0, Math.Min(12, (t ?? "null").Length)));
            // 글자가 안 보이는 코드를 받아도 읽을 수 있게 고침
            var bad = new Palette { Dark = true, C = Enumerable.Repeat(0x808080, 12).ToArray() }.Roles(); Check(Palette.Contrast(bad[4], bad[0]) >= 7 && Palette.Contrast(bad[7], bad[6]) >= 4.5, "안 보이는 색 고치기");
        }
    }
}
