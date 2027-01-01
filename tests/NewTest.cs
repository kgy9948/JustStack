// 1.6 시험: 주문 모드 · 오늘의 판 · 도전장 · 복기 · 망가진 다시 보기 파일 · 지우는 도중의 복제
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using StackNow.Core;

namespace StackNow.Tests
{
    static partial class Program
    {
        /// <summary>주문을 보고 두는 사람 흉내: 놓을 수 있는 자리를 모두 놓아 보고 주문 · 지운 칸 · 모양으로 고름</summary>
        internal static void OrderMove(Game g, Assist a, double care, Random slip = null)
        {
            double Value(Game s, Place p) { var c = s.Clone(); c.X = p.X; c.Y = p.Y; c.R = p.R; c.HardDrop(); for (int k = 0; k < 4000 && c.Phase == Phase.Clearing; k++) c.Step(); double v = p.Fit * 1.0 + (c.Orders.Done - g.Orders.Done) * 12 * care - (c.Orders.Missed - g.Orders.Missed) * 6 - (c.Phase == Phase.Over ? 500 : 0); for (int i = 0; i < 2; i++) v += care * 4.0 * Math.Min(1, c.Orders.Now[i].Got / (double)c.Orders.Now[i].Need); v += c.BondCount * care - Math.Max(0, c.TopRow() - 12) * 1.5; return v; }
            Place best = null; double bv = double.NegativeInfinity; bool hold = false; foreach (var p in a.Find(g)) { double v = Value(g, p); if (slip != null) v += slip.NextDouble() * 4; if (v > bv) { bv = v; best = p; hold = false; } }
            var h = g.Clone(); h.Press(Act.Hold); h.Release(Act.Hold); if (h.HasPiece && h.Phase == Phase.Play) foreach (var p in a.Find(h)) { double v = Value(h, p) - 0.4; if (slip != null) v += slip.NextDouble() * 4; if (v > bv) { bv = v; best = p; hold = true; } }
            if (best == null) { g.HardDrop(); return; } if (hold) { g.Press(Act.Hold); g.Release(Act.Hold); } g.X = best.X; g.Y = best.Y; g.R = best.R; g.HardDrop();
        }
        static void OrderTest()
        {
            // 규칙: 마치면 점수 · 기운, 놓치면 두 줄
            { var c = Config.For(Mode.Orders); c.Seed = 5; var g = new Game(c); g.Begin(); Eq(g.Orders.Now[0].T, Ask.Grain, "첫 주문은 결 모으기"); Eq(g.Orders.Now[1].T, Ask.Lines, "둘째는 한꺼번에 줄");
              g.Load("wwwwwwwwwww./wwwwwwwwwww./wwwwwwwwwww./wwwwwwwwwww."); g.Orders.Now[0].Grain = 1; g.SetPiece(new Piece(3, Grain.Water)); g.Rotate(1); while (g.Fits(g.Cur.Shape, g.R, g.X + 1, g.Y)) g.X++; long s0 = g.Score; g.HardDrop(); for (int k = 0; k < 2000 && g.Phase == Phase.Clearing; k++) g.Step();
              Eq(g.Orders.Done, 2, "네 줄로 주문 둘을 한 번에"); Check(g.Score > s0 + 1000, "주문 점수"); Check(g.Charge[2] >= 12 && g.Charge[3] >= 12, "주문의 기운"); Check(g.Orders.Now[0].T != g.Orders.Now[1].T, "새 주문은 서로 다른 종류"); Check(g.Events.Count(e => e.T == Ev.OrderDone) == 2, "알림"); }
            { var c = Config.For(Mode.Orders); c.Seed = 6; c.Gravity = GravityKind.None; var g = new Game(c); g.Begin(); g.Orders.Now[0] = new Order { T = Ask.Echo, Need = 1, Left = 1, Total = 9 }; g.Orders.Now[1] = new Order { T = Ask.Lines, Need = 4, Left = 9, Total = 9 }; g.HardDrop(); Eq(g.Orders.Missed, 1, "놓침"); Check(Enumerable.Range(0, 2).All(y => Enumerable.Range(0, 12).Count(x => g.G[g.At(x, y)] != 0) == 11), "두 줄이 올라옴"); Eq(g.Orders.Now[1].Left, 8, "남은 조각"); }
            { var b = new OrderBook(1, 12); b.Now[0] = new Order { T = Ask.Streak, Need = 3, Left = 9 }; b.Now[1] = new Order { T = Ask.Melt, Need = 10, Left = 9 }; var z = new int[6]; b.Turn(2, 0, 1, z, true); b.Turn(2, 6, 1, z, true); Eq(b.Now[0].Got, 2, "이어 지우기 셈"); b.Turn(0, 0, 0, z, true); Eq(b.Now[0].Got, 0, "끊기면 0"); Eq(b.Now[1].Got, 6, "녹이기는 한 번에 가장 많이"); Eq(b.Turn(2, 10, 1, z, true) & 2, 2, "녹이기 마침"); int l = b.Now[0].Left; b.Turn(0, 0, 0, z, false); Eq(b.Now[0].Left, l, "같은 조각은 한 번만 셈"); }
            // 너비 · 묶음 · 규칙을 바꿔도 끝까지 탈 없이, 다시 보기와 복제도 같게
            Parallel.For(0, 18, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i => { var c = Config.For(Mode.Orders); c.Seed = (ulong)i + 1; c.Width = new[] { 12, 8, 16 }[i % 3]; c.Set = new[] { SetKind.Full, SetKind.Four, SetKind.Five, SetKind.Six }[i % 4]; c.Flow = i % 5 == 0; c.Mirror = i % 4 == 0; c.Touch = i % 2 == 0; var s = i % 2 == 0 ? Play(c, (ulong)i * 31 + 3, 240 * 60) : BotPlay(c, 240 * 90); string f = Path.GetTempFileName(); try { Replay.From(s).Save(f); var r = Replay.Load(f); Eq(r.Cfg.Mode, Mode.Orders, "주문 기록"); Check(new Player(r).Matches, "주문 다시 보기 " + i); } finally { File.Delete(f); } foreach (var o in s.Me.Orders.Now) Check(o.Left > 0 && o.Got < o.Need, "주문 상태"); });
        }
        static Session BotPlay(Config c, int ticks, int skill = 3) { var s = new Session(c); var bot = new Bot(skill, c.Seed) { PaceTicks = 60, FourWide = c.Mode == Mode.Four, Press = s.Press, Release = s.Release }; while (!s.Ended && s.Me.Tick < ticks) { bot.Step(s.Me); s.Step(); s.Me.Events.Clear(); s.Foe?.Events.Clear(); } return s; }

        /// <summary>폰 엔진과 맞춰 볼 주문 모드 기록 + 복기 결과 + 오늘의 판 · 도전장:  vectors4 폴더</summary>
        static void Vectors4(string dir)
        {
            Directory.CreateDirectory(dir); var all = new string[12];
            Parallel.For(0, 12, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
            {
                var c = Config.For(i < 9 ? Mode.Orders : new[] { Mode.Endless, Mode.Timed, Mode.Versus }[i - 9]); c.Seed = (ulong)i * 104729 + 3; c.Width = new[] { 12, 12, 8, 16 }[i % 4]; c.Set = new[] { SetKind.Full, SetKind.Four, SetKind.Five, SetKind.Six }[i % 4]; c.Flow = i == 4; c.Mirror = i == 5; c.Touch = i % 3 == 0; c.Assist = i == 7;
                var s = i == 1 || i == 2 ? Play(c, (ulong)i + 50, 240 * 60) : BotPlay(c, 240 * 100, 1 + i % 5); string n = i.ToString("00"); Replay.From(s).Save(Path.Combine(dir, n + ".snr")); var l = Review.Run(Replay.Load(Path.Combine(dir, n + ".snr")));
                all[i] = n + " " + string.Join(" ", l.Select(m => $"{m.Piece}:{m.Tick}:{m.Cells}:{m.Did}:{(m.Good ? 1 : 0)}{(m.Held ? 1 : 0)}:{(m.To == null ? "-" : string.Join(".", m.To.Cells))}"));
            });
            File.WriteAllLines(Path.Combine(dir, "review.txt"), all); File.WriteAllLines(Path.Combine(dir, "daily.txt"), Enumerable.Range(0, 60).Select(i => Daily.Day(new DateTime(2027, 1, 1).AddDays(i * 23))).Select(d => { var c = Daily.For(d); return d + " " + c.Key() + " " + Ticket.Make(c, d); })); Console.WriteLine(string.Join("\n", all.Select(x => x.Length > 150 ? x.Substring(0, 150) : x)));
        }
        static void DailyTest()
        {
            var seen = new HashSet<Mode>(); var seeds = new HashSet<ulong>(); var sets = new HashSet<SetKind>(); var d = new DateTime(2027, 1, 4);
            for (int i = 0; i < 400; i++) { int day = Daily.Day(d.AddDays(i)); var a = Daily.For(day); var b = Daily.For(day); Eq(a.Key(), b.Key(), "같은 날 같은 규칙"); Eq(a.Seed, b.Seed, "같은 날 같은 조각"); Check(Ticket.Can(a), "도전장이 되는 모드"); Check(a.Mode != Mode.Orders || a.GrainOn && a.Width >= 8, "주문에는 결 규칙"); seen.Add(a.Mode); sets.Add(a.Set); Check(seeds.Add(a.Seed), "날마다 다른 씨앗"); var s = new Session(a); for (int k = 0; k < 300; k++) s.Step(); Check(!s.Ended, "바로 끝나지 않음 " + day); }
            Eq(seen.Count, 5, "모드 다섯"); Eq(sets.Count, 4, "묶음 넷"); for (int w = 0; w < 8; w++) Eq(Enumerable.Range(0, 7).Select(i => Daily.For(Daily.Day(new DateTime(2024, 1, 1).AddDays(1099 / 7 * 7 + w * 7 + i))).Mode).Count(m => m == Mode.Timed), 2, "한 주에 제한 시간 두 번");
            // 폰과 같은 값인지 견줄 기준
            Console.WriteLine("  오늘의 판 기준: " + string.Join(" ", new[] { 20270102, 20270103, 20270228, 20280229, 20301231 }.Select(x => { var c = Daily.For(x); return c.Key() + ":" + c.Seed.ToString("x"); })));
        }
        static void TicketTest()
        {
            var r = new Random(4); int n = 0;
            foreach (var m in new[] { Mode.Endless, Mode.Sprint, Mode.Timed, Mode.Four, Mode.Survive, Mode.Orders }) for (int i = 0; i < 60; i++)
                {
                    var c = Config.For(m); c.Seed = (ulong)r.Next() << 33 ^ (ulong)r.Next() << 7 ^ (ulong)r.Next(); c.Set = (SetKind)r.Next(7); if (m != Mode.Four) { c.Width = new[] { 8, 12, 16 }[r.Next(3)]; c.Rift = r.Next(2) == 0; c.GrainOn = m == Mode.Orders || r.Next(2) == 0; c.Flow = r.Next(2) == 0; } c.Mirror = r.Next(2) == 0; c.Fade = r.Next(2) == 0; c.NoHold = r.Next(2) == 0; c.Touch = r.Next(2) == 0; c.Assist = r.Next(2) == 0; c.Gravity = (GravityKind)r.Next(4); c.Previews = r.Next(7); c.Goal = new[] { 10, 30, 60 }[r.Next(3)]; c.Seconds = new[] { 60, 120, 300 }[r.Next(3)]; long v = r.Next() * 2L;
                    string t = Ticket.Make(c, v); var q = Ticket.Read("JustStack 도전장\n목표 1:23.45 " + t + "\n고마워요"); Check(q != null, "읽기 " + t); if (q == null) continue; Eq(q.Cfg.Key(), c.Key(), "규칙"); Eq(q.Cfg.Seed, c.Seed, "씨앗"); Eq(q.Value, v, "값"); Eq(q.Cfg.Previews, c.Previews, "미리 보기"); Check(Ticket.Read(t.Replace("-", " ").ToLowerInvariant()) != null, "소문자 · 띄어쓰기");
                    for (int k = 0; k < 12; k++) { var ch = t.ToCharArray(); int at = 4 + r.Next(ch.Length - 5); if (ch[at] == '-') continue; char nw = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"[r.Next(32)]; if (nw == ch[at]) continue; ch[at] = nw; var z = Ticket.Read(new string(ch)); n++; Check(z == null, "잘못 옮겨 적은 글자"); }
                }
            foreach (var bad in new[] { null, "", "JS1", "JS1-", "NOWP1.abc", "JS1-ZZZZZZ-ZZZZZZ-ZZZZZZ-ZZZZZZ-ZZZZZZ-ZZZZZZ", new string('J', 30000), "JS1-" + new string('0', 36) }) Check(Ticket.Read(bad) == null, "아닌 글");
            Check(n > 2000, "바꿔 본 글자 " + n); var fx = Config.For(Mode.Timed); fx.Seed = 0xFEDCBA9876543210UL; fx.Width = 16; fx.Mirror = true; Eq(Ticket.Make(fx, 24860), "JS1-080101-TG3SW0-041JAH-V9HEPW-ZRE620-00SVNG", "폰과 같은 글");
        }
        static void ReviewTest()
        {
            // 줄 하나로 큰 덩이를 녹일 수 있는데 다른 곳에 놓고 덮어 버림
            var c = Config.For(Mode.Endless); c.Rift = false; c.Gravity = GravityKind.None; c.Seed = 9; int found = 0, good = 0; double ms = 0; int pieces = 0;
            Parallel.For(0, 9, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
            {
                var q = c.Clone(); q.Seed = (ulong)i + 3; if (i == 4) q.Rift = true; var s = BotPlay(q, 240 * 200, i % 2 + 1); var r = Replay.From(s); var sw = Stopwatch.StartNew(); var l = Review.Run(r); lock (L) { ms += sw.Elapsed.TotalMilliseconds; pieces += s.Me.Pieces; found += l.Count(m => !m.Good); good += l.Count(m => m.Good); }
                Check(l.Count(m => !m.Good) <= Review.Most, "많아야 다섯"); foreach (var m in l)
                {
                    Check(m.At.Phase == Phase.Play && m.At.HasPiece, "그때의 판"); Check(m.At.Y >= 19, $"막 나온 조각 Y {m.At.Y} 조각 {m.At.Pieces} 단계 {m.At.Level} 바닥 {m.At.Instant} {m.At.Grounded}"); if (m.Good) { Check(m.Cells >= 24, "잘 둔 수"); continue; }
                    var g = m.At.Clone(); if (m.Held) { g.Press(Act.Hold); g.Release(Act.Hold); } Eq(Review.Drop(g, m.To), m.Cells, "말한 만큼 지워짐"); Check(m.Cells >= m.Did + Review.Least(q.Width), "아쉬운 만큼");
                    // 그 자리까지 사람의 입력만으로 갈 수 있음
                    var to = Config.For(Mode.Practice); to.Width = g.W; var e = m.At.Clone(to); Check(e.Cfg.Mode == Mode.Practice && e.Phase == Phase.Play && e.Queue.Take(5).Select(p => p.Shape).SequenceEqual(m.At.Queue.Take(5).Select(p => p.Shape)), "이어 두기"); var ses = new Session(to) { Recording = false }; ses.Me = e; e.ReleaseAll(); if (m.Held) { e.Press(Act.Hold); e.Release(Act.Hold); } var t = new Assist().Find(e).Find(p => p.Same(m.To)); Check(t != null, "갈 수 있는 자리"); if (t != null) { int was = e.Removed; var run = new AssistRun(ses); run.Go(t); for (int k = 0; k < 6000 && (run.Busy || e.Phase == Phase.Clearing); k++) { run.Pump(); ses.Step(); } Eq(e.Removed - was, m.Cells, "직접 두어도 같은 만큼"); }
                }
                Check(new Player(r).Matches, "복기한 뒤에도 기록은 그대로");
            });
            Check(found > 0, "아쉬운 수를 찾음"); Check(good > 0, "잘 둔 수를 찾음"); Console.WriteLine($"  복기: 조각 {pieces}개에 {ms:0} ms, 아쉬운 수 {found} · 잘 둔 수 {good}"); bool stop = false; Eq(Review.Run(Replay.From(BotPlay(c, 240 * 60)), () => stop = true).Count, 0, "그만두기"); Check(stop, "그만두기를 물어봄");
        }
        static void CloneMidTest()
        {
            int mid = 0; Parallel.For(1, 24, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i => { var c = Config.For(i % 2 == 0 ? Mode.Orders : Mode.Endless); c.Seed = (ulong)i; var s = new Session(c); var bot = new Bot(4, 1) { PaceTicks = 30 }; while (!s.Ended && s.Me.Tick < 240 * 120) { bot.Step(s.Me); s.Step(); if (s.Me.Phase == Phase.Clearing && s.Me.Wait % 7 == 3) { s.Me.ReleaseAll(); var a = s.Me.Clone(); var b = s.Me.Clone(); var t = s.Me.Clone(); for (int k = 0; k < 900; k++) { a.Step(); b.Step(); } Eq(a.Hash(), b.Hash(), "지우는 중 복제"); var o = new Session(c); System.Threading.Interlocked.Increment(ref mid); ulong h = t.Hash(); Eq(h, s.Me.Hash(), "복제 상태"); var live = s.Me; var twin = t; for (int k = 0; k < 120 && live.Phase == Phase.Clearing; k++) { live.Step(); twin.Step(); } Eq(twin.Hash(), live.Hash(), "울림까지 원본과 같음"); } } });
            Check(mid > 20, "지우는 중에 복제 " + mid);
        }
        static void BrokenReplayTest()
        {
            string dir = Path.Combine(Path.GetTempPath(), "sn_bad_" + Process.GetCurrentProcess().Id); Directory.CreateDirectory(dir); var s = BotPlay(Config.For(Mode.Orders), 240 * 20); string f = Path.Combine(dir, "a.snr"); Replay.From(s).Save(f); byte[] raw; using (var z = new GZipStream(File.OpenRead(f), CompressionMode.Decompress)) using (var m = new MemoryStream()) { z.CopyTo(m); raw = m.ToArray(); }
            int bad = 0, fine = 0; Parallel.For(0, 4000, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
            {
                var r = new Random(i); var b = (byte[])raw.Clone(); int n = 1 + r.Next(4); for (int k = 0; k < n; k++) { int at = i % 2 == 0 ? r.Next(Math.Min(160, b.Length)) : r.Next(b.Length); b[at] = (byte)(r.Next(3) == 0 ? 255 : r.Next(256)); } if (i % 9 == 0) Array.Resize(ref b, r.Next(b.Length)); string p = Path.Combine(dir, i + ".snr"); using (var z = new GZipStream(File.Create(p), CompressionLevel.Fastest)) z.Write(b, 0, b.Length);
                try { var q = Replay.Load(p); System.Threading.Interlocked.Increment(ref fine); var y = new Player(q); for (int k = 0; k < 9000 && !y.Ended; k++) { y.Step(); y.S.Me.Events.Clear(); y.S.Foe?.Events.Clear(); } } catch (Exception e) when (e is IOException || e is InvalidDataException || e is ArgumentException) { System.Threading.Interlocked.Increment(ref bad); } catch (Exception e) { Check(false, "망가진 파일 " + i + ": " + e.GetType().Name + " " + e.StackTrace.Split('\n')[0]); } File.Delete(p);
            });
            Check(bad > 500 && fine > 500, $"거절 {bad} · 열림 {fine}"); File.Delete(f); Directory.Delete(dir); string deep = new string('[', 100000); bool threw = false; try { NowKit.MiniJson.Parse(deep); } catch (FormatException) { threw = true; } Check(threw, "너무 깊은 JSON");
        }
    }
}
