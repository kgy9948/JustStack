// 규칙 자동 시험: 회전 · 밀어내기 · 줄 · 홀드 · 덩이 · 울림 · 능력 · 묵힘 · 갈라짐 · 네 칸 · 되살리기(씨앗 · 다시 보기)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using StackNow.Core;

namespace StackNow.Tests
{
    static partial class Program
    {
        static int _fail, _ok; static readonly object L = new object();
        internal static void Check(bool c, string what) { lock (L) { if (c) _ok++; else { _fail++; Console.WriteLine("  ✗ " + what); } } }
        internal static void Eq(object a, object b, string what) => Check(Equals(a, b), what + ": " + a + " ≠ " + b);

        [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms);
        static int Main(string[] a)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8; timeBeginPeriod(1);
            if (a.Length > 0 && a[0] == "none") return 0;
            if (a.Length > 0 && a[0] == "sim") { Sim.Run(a); return 0; }
            if (a.Length > 0 && a[0] == "nethost") { using (var h = new NetHost("PC", SetKind.Full, int.Parse(a[1]), true)) { Console.WriteLine("port " + h.Port); for (int i = 0; i < 6000 && h.Link == null; i++) System.Threading.Thread.Sleep(5); if (h.Link == null) return 3; Console.WriteLine(NetPlay(h.Link, 5, 3)); } return 0; }
            if (a.Length > 0 && a[0] == "nets") { int bad = 0; Parallel.For(0, int.Parse(a[1]), new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => { using (var h = new NetHost("a", SetKind.Full, 0, true)) { string b = null; var t = new System.Threading.Thread(() => { using (var l = NetLink.Join(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, h.Port), "b")) b = NetPlay(l, 2 + i % 3, 3, i + 1); }); t.Start(); while (h.Link == null) System.Threading.Thread.Sleep(2); var r = NetPlay(h.Link, 5 - i % 3, 3, i + 1); t.Join(); if ((r + b).Contains("False") || (r + b).Contains("승자 0")) { System.Threading.Interlocked.Increment(ref bad); Console.WriteLine(i + ": " + r + " || " + b); } } }); Console.WriteLine("어긋남 " + bad); return bad; }
            if (a.Length > 0 && a[0] == "lost")
            {
                foreach (var f in Directory.GetFiles(a[1], "*.snr"))
                {
                    var r = Replay.Load(f); var p = new Player(r); int i = 0, inClear = 0, taps = 0, lost = 0, clearTicks = 0; var down = new int[32]; var dc = new bool[32];
                    while (!p.Ended) { bool cl = p.S.Me.Phase == Phase.Clearing; if (cl) clearTicks++; while (i < r.Log.Count && r.Log[i].Tick <= p.S.Me.Tick) { var k = r.Log[i++]; int c = k.Code & 31; if ((k.Code & 0x80) != 0) { if (c != 2) taps++; dc[c] = cl; if (cl && c != 2) inClear++; } else if (dc[c] && cl && (c < 2 || c == 3)) lost++; else if (dc[c] && c == 3) lost++; } p.Step(); p.S.Me.Events.Clear(); }
                    Console.WriteLine($"{Path.GetFileName(f)}: 누름 {taps}, 지워지는 동안 누름 {inClear}, 그중 사라진 이동·바로내리기 {lost}, 지워지는 시간 합 {clearTicks / 240.0:0.0}초 / {r.Ticks / 240.0:0.0}초");
                }
                return 0;
            }
            if (a.Length > 0 && a[0] == "verify") { int n = 0, ok = 0; foreach (var f in Directory.GetFiles(a[1], "*.snr")) { n++; try { var r = Replay.Load(f); if (new Player(r).Matches) ok++; else Console.WriteLine("다름 " + Path.GetFileName(f)); } catch (Exception e) { Console.WriteLine("못 엶 " + Path.GetFileName(f) + " " + e.Message); } } Console.WriteLine($"다시 보기 {ok}/{n}"); return ok == n ? 0 : 1; }
            if (a.Length > 0 && a[0] == "vectors") { Vectors(a[1]); return 0; }
            if (a.Length > 0 && a[0] == "vectors4") { Vectors4(a[1]); return 0; }
            if (a.Length > 0 && a[0] == "puzzles") { PuzzleGen.Run(a); return 0; }
            Catalog.Load(File.ReadAllText("src/shop.tsv"));
            var tests = new Dictionary<string, Action>
            {
                { "주문", OrderTest }, { "오늘의 판", DailyTest }, { "도전장", TicketTest }, { "복기", ReviewTest }, { "지우는 중 복제", CloneMidTest }, { "망가진 다시 보기", BrokenReplayTest }, { "상점 표", ShopTest }, { "어시스트", AssistTest }, { "나만의 색", PaletteTest }, { "소리", AudioTest }, { "규격", SpecTest }, { "가방", BagTest }, { "회전 · 밀어내기", RotateTest }, { "이동 · 반복 입력", MoveTest }, { "내려오기 · 버티기", LockTest }, { "줄 지우기 · 점수", LineTest },
                { "홀드 · 묵힘 · 덤 칸", HoldTest }, { "덩이 · 녹음", BondTest }, { "울림", EchoTest }, { "능력", SkillTest }, { "갈라짐", RiftTest }, { "네 칸 너비", FourTest },
                { "변형", VariantTest }, { "생존 · 대전", RiseTest }, { "같은 씨앗 · 다시 보기", ReplayTest }, { "되돌리기(복제)", CloneTest }, { "마구 누르기", FuzzTest }, { "손끝 (폰)", TouchTest }, { "속도 · 규칙 2", SpeedTest }, { "사람 대전 (네트워크)", NetTest }, { "퍼즐 답", PuzzleGen.Test }, 
            };
            if (a.Length > 1 && a[0] == "only") foreach (var k in tests.Keys.Where(k => !k.Contains(a[1])).ToList()) tests.Remove(k);
            var sw = Stopwatch.StartNew();
            Parallel.ForEach(tests, new ParallelOptions { MaxDegreeOfParallelism = 4 }, t => { try { t.Value(); } catch (Exception e) { Check(false, t.Key + ": " + e); } });
            Console.WriteLine($"{(_fail == 0 ? "통과" : "실패")}: {_ok} 확인 통과, {_fail} 실패 · 묶음 {tests.Count} · {sw.ElapsedMilliseconds} ms");
            return _fail == 0 ? 0 : 1;
        }

        // ── 도우미 ──
        static Game Make(string board = null, string queue = null, Action<Config> cfg = null, Mode m = Mode.Practice)
        {
            var c = Config.For(m); cfg?.Invoke(c); var g = new Game(c);
            if (queue != null) { g.FixedQueue = true; g.Queue.Clear(); foreach (var t in queue.Split(' ')) g.Queue.Add(new Piece(Shapes.IndexOf(t[0]), (Grain)" wts*o".IndexOf(t[1]))); }
            if (board != null) g.Load(board);
            g.Begin(); g.Events.Clear(); return g;
        }
        const string Shapes = "23vIOTSZPQVU";    // 규격 순서와 같게
        static void Tap(Game g, Act a) { g.Press(a); g.Release(a); }
        static void Settle(Game g) { for (int i = 0; i < 2000 && g.Phase == Phase.Clearing; i++) g.Step(); }
        /// <summary>회전 r · 왼쪽 끝 칸이 x 열에 오게 옮겨 바로 내리기</summary>
        static void Drop(Game g, int r, int x)
        {
            for (int i = 0; i < r; i++) Tap(g, Act.Cw);
            int min = Spec.Cells[g.Cur.Shape][g.R].Min(p => p.X);
            for (int i = 0; i < 30 && g.X + min != x; i++) Tap(g, g.X + min < x ? Act.Right : Act.Left);
            Eq(g.X + min, x, "목표 열"); Tap(g, Act.Hard); Settle(g);
        }
        static bool Has(Game g, Ev e) => g.Events.Any(x => x.T == e);
        static string Bottom(Game g) => g.Dump().Split('/').Last();

        static void SpecTest()
        {
            Eq(Spec.Cells.Take(Spec.Base).Sum(s => s[0].Length), 48, "한 가방 = 48칸 (12칸 네 줄)");
            Eq(Spec.Count, 88, "조각 88종"); Check(Spec.Names.Length == Spec.Six0, "이름 수"); Eq(Enumerable.Range(0, Spec.Count).Count(s => Spec.Cells[s][0].Length == 6), 60, "여섯 칸 조각 예순 가지");
            Eq(Enumerable.Range(0, Spec.Count).Count(s => Spec.Cells[s][0].Length == 4), 7, "네 칸 조각 일곱 가지"); Eq(Enumerable.Range(0, Spec.Count).Count(s => Spec.Cells[s][0].Length == 5), 18, "다섯 칸 조각 열여덟 가지");
            for (int s = 0; s < Spec.Count; s++) { var c = Spec.Cells[s][0]; var got = new HashSet<int> { 0 }; for (int k = 0; k < 6; k++) for (int i = 0; i < c.Length; i++) if (got.Any(j => Math.Abs(c[j].X - c[i].X) + Math.Abs(c[j].Y - c[i].Y) == 1)) got.Add(i); Eq(got.Count, c.Length, "이어진 모양 " + s); }
            for (int s = 0; s < Spec.Count; s++) for (int r = 0; r < 4; r++)
                {
                    var c = Spec.Cells[s][r]; Check(c.All(p => p.X >= 0 && p.Y >= 0 && p.X < Spec.Box[s] && p.Y < Spec.Box[s]), "상자 안 " + s + r);
                    Check(c.Select(p => p.X * 10 + p.Y).Distinct().Count() == c.Length, "겹친 칸 없음");
                }
            var norm = new HashSet<string>();
            for (int s = 0; s < Spec.Count; s++) norm.Add(Enumerable.Range(0, 4).Select(r => { var c = Spec.Cells[s][r]; int mx = c.Min(p => p.X), my = c.Min(p => p.Y); return string.Join(",", c.Select(p => (p.X - mx) * 10 + p.Y - my).OrderBy(v => v)); }).OrderBy(v => v, StringComparer.Ordinal).First());
            Eq(norm.Count, Spec.Count, "돌려도 서로 다른 모양");
        }

        static void BagTest()
        {
            for (ulong seed = 1; seed < 40; seed++)
            {
                var g = new Game(new Config { Seed = seed }); g.FillQueue(120);
                for (int b = 0; b < 10; b++)
                {
                    var bag = g.Queue.Skip(b * 12).Take(12).ToList();
                    Eq(bag.Select(p => p.Shape).Distinct().Count(), 12, "가방에 12종 하나씩");
                    for (int k = 1; k <= 3; k++) Eq(bag.Count(p => (int)p.Grain == k), 4, "결마다 네 조각");
                }
            }
        }

        static void RotateTest()
        {
            for (int s = 0; s < 12; s++)
            {
                var g = Make(null, Shapes[s] + "w 2w"); int x = g.X, y = g.Y;
                for (int i = 0; i < 4; i++) Tap(g, Act.Cw); Check(g.R == 0 && g.X == x && g.Y == y, "네 번 돌면 제자리 " + s);
                Tap(g, Act.Cw); Tap(g, Act.Ccw); Check(g.R == 0 && g.X == x, "양방향 " + s);
                Tap(g, Act.Flip); Eq(g.R, 2, "180도"); Tap(g, Act.Flip); Eq(g.R, 0, "180도 두 번");
            }
            foreach (var a in new[] { Act.Left, Act.Right })
            {
                var g = Make(null, "Iw 2w"); Tap(g, Act.Cw); for (int i = 0; i < 12; i++) Tap(g, a);
                Tap(g, Act.Cw); Eq(g.R, 2, "벽에서 회전"); Check(Spec.Cells[3][2].All(p => g.X + p.X >= 0 && g.X + p.X < 12), "판 안");
            }
            var u = Make(null, "Iw 2w"); int ups = 0;
            for (int i = 0; i < 40; i++) { u.Y = u.GhostY(); int y0 = u.Y; if (u.Rotate(1) && u.Y > y0) ups++; }
            Check(ups <= Spec.UpKicks, "위로 밀리기는 네 번까지: " + ups);
            // 끼움: 지붕 밑으로 돌려 넣기
            var t = Make("wtswts..swts/tswts...tswt/wtswts.tswts", "Tw 2w", c => c.GrainOn = false); Tap(t, Act.Cw); while (t.X < 5) Tap(t, Act.Right); while (t.X > 5) Tap(t, Act.Left);
            t.Y = t.GhostY(); Eq(t.Y, 0, "바닥까지"); Tap(t, Act.Cw); Eq(t.R, 2, "지붕 밑에서 회전"); Tap(t, Act.Hard); Eq(t.Tucks, 1, "끼움"); Eq(t.Lines, 2, "끼워서 두 줄");
        }

        static void MoveTest()
        {
            var g = Make(null, "Ow Ow", c => { c.Das100 = 15000; c.Move100 = 4000; }); int x = g.X; g.Press(Act.Right); Eq(g.X, x + 1, "누르자마자 한 칸");
            for (int i = 0; i < 35; i++) g.Step(); Eq(g.X, x + 1, "반복 전"); g.Step(); Eq(g.X, x + 2, "반복 시작");
            for (int i = 0; i < 6; i++) g.Step(); Eq(g.X, x + 3, "반복 속도");
            g = Make(null, "Ow Ow", c => { c.Das100 = 10000; c.Move100 = 0; }); g.Press(Act.Left); for (int i = 0; i < 24; i++) g.Step(); Eq(g.X, 0, "즉시 반복은 벽까지");
            g.Press(Act.Right); for (int i = 0; i < 24; i++) g.Step(); Eq(g.X, 10, "나중에 누른 쪽이 이김");
            g.Release(Act.Right); for (int i = 0; i < 24; i++) g.Step(); Eq(g.X, 0, "떼면 남은 쪽으로");
        }

        /// <summary>규칙 2: 소수점 속도가 실제로 그 속도로 나오는지 · 지우는 동안 멈추지 않는지</summary>
        static void SpeedTest()
        {
            foreach (int mv in new[] { 1250, 3370, 3380, 12345 })
            {
                var g = Make(null, "2w 2w", c => { c.Width = 16; c.Das100 = 10000; c.Move100 = mv; }); g.Press(Act.Left); g.Release(Act.Left); while (g.X > -1 && g.Fits(g.Cur.Shape, g.R, g.X - 1, g.Y)) Tap(g, Act.Left); int x0 = g.X, t = 0; g.Press(Act.Right); int x1 = g.X; Eq(x1, x0 + 1, "누르면 바로 한 칸");
                while (g.X == x1) { g.Step(); t++; } Check(Math.Abs(t - 24) <= 1, "반복 시작 100 ms: " + t); int n = 0, x2 = g.X; while (g.X < x2 + 10) { g.Step(); n++; } double v = 10 * 240.0 / n; Check(Math.Abs(v - mv / 100.0) / (mv / 100.0) < 0.06, $"이동 속도 {mv / 100.0}: {v:0.00}");
            }
            foreach (int sp in new[] { 730, 2050, 6600 }) { var g = Make(null, "2w 2w", c => c.Soft100 = sp); int y0 = g.Y; g.Press(Act.Soft); int n = 0; while (g.Y > y0 - 1) { g.Step(); n++; } Check(n <= 1, "누르면 바로 한 줄"); n = 0; while (g.Y > y0 - 19) { g.Step(); n++; } double v = 18 * 240.0 / n; Check(Math.Abs(v - sp / 100.0) / (sp / 100.0) < 0.04, $"소프트 드롭 {sp / 100.0}: {v:0.00}"); }
            { var a = Make(null, "2w 2w", c => { c.Move100 = 0; c.Soft100 = 0; c.Das100 = 5000; }); a.Press(Act.Right); for (int i = 0; i < 13; i++) a.Step(); Check(!a.Fits(a.Cur.Shape, a.R, a.X + 1, a.Y), "즉시 이동"); a.Press(Act.Soft); a.Step(); Eq(a.Y, a.GhostY(), "즉시 내리기"); }
            { var c = Make("wtswtswtswt.", "2w Ow Os 2t", x => x.Rift = false); Drop(c, 1, 11); Check(c.Phase == Phase.Play && c.HasPiece, "줄만 지울 때는 멈추지 않음"); }
            { var c = Make("wwwwwwwwwww.", "2w Ow Os 2t"); c.Press(Act.Cw); c.Release(Act.Cw); while (c.X < 11 && c.Fits(c.Cur.Shape, c.R, c.X + 1, c.Y)) Tap(c, Act.Right); c.HardDrop(); if (c.Phase == Phase.Clearing) { int mid = 0; Tap(c, Act.Left); Tap(c, Act.Left); while (c.Phase == Phase.Clearing) { c.Step(); mid++; } Check(mid <= 24, "녹는 동안 짧게: " + mid); Check(c.X <= (12 - 2) / 2 - 1, "지우는 동안 누른 이동이 다음 조각에: " + c.X); } }
            // 옛 다시 보기(규칙 1)도 그대로 재생
            string old = Path.Combine("android", "app", "src", "test", "resources", "snr"); if (Directory.Exists(old)) foreach (var f in Directory.GetFiles(old, "*.snr")) Check(new Player(Replay.Load(f)).Matches, "다시 보기 " + Path.GetFileName(f));
        }
        /// <summary>한쪽 끝: 컴퓨터가 두며 판마다 승부 · 상대 판과의 일치를 확인. 시간은 실제보다 빠르게</summary>
        static string NetPlay(NetLink l, int skill, int games, int salt = 0)
        {
            var o = new List<string>(); var m = new NetMatch(l); var my = new Config { Das100 = 9000 + skill * 111, Move100 = 5550, Soft100 = 7000 }; var rnd = new Random(skill); bool next = false;
            for (int k = 0; k < games; k++)
            {
                if (l.Host) m.Open(new Config { Mode = Mode.Versus, Foe = 0, Seed = (ulong)(k * 77 + 5 + salt * 1000), Set = (SetKind)new[] { 0, 5, 6 }[(k + salt) % 3], Width = 12 }, my); else { int w = 0; while (!next && !m.Pump(my) && w++ < 4000) { l.Flush(); System.Threading.Thread.Sleep(2); } next = false; if (m.S == null) return "시작 못 함"; }
                var s = m.S; var b = new Bot(skill, (ulong)k) { PaceTicks = skill > 3 ? 40 : 90, Press = s.Press, Release = s.Release }; int n = 0;
                while (s.Winner == 0 && n++ < 3000) { for (int i = 0; i < 160 && !s.Ended; i++) { b.Step(s.Me); if (rnd.Next(600) == 0) { s.Press(Act.Left); } if (rnd.Next(300) == 0) s.Release(Act.Left); s.Step(); s.Me.Events.Clear(); } m.Pump(my); s.Foe.Events.Clear(); l.Flush(); System.Threading.Thread.Sleep(1); if (Environment.GetEnvironmentVariable("SN_NET") != null && n % 100 == 0) Console.WriteLine($"{l.Host} 판{k} n{n} 나 {s.Me.Tick} {s.Me.Phase} 상대 {s.Foe.Tick} {s.Foe.Phase} 살아있음 {l.Alive} {l.Error} 조용 {l.Silence}"); if (s.Me.Tick > 240 * 40 && !s.Ended && !l.Host) s.GiveUp(); }
                for (int i = 0; i < 500 && m.Same == null; i++) { if (s.Winner != 0 && s.Me.Phase < Phase.Over) { for (int j = 0; j < 1; j++) { } l.Hash(s.Me.Hash()); break; } m.Pump(my); l.Flush(); System.Threading.Thread.Sleep(2); }
                o.Add($"승자 {s.Winner} 같음 {m.Same?.ToString() ?? "-"} 받은줄 {s.Log.Count(x => x.Code == 0x24)}"); var r = Replay.From(s); o[k] += " 다시보기 " + (s.Me.Phase >= Phase.Over ? new Player(r).Matches.ToString() : "-");
                m.Ready(); for (int i = 0; i < 15000 && !m.FoeReady && !next && l.Alive; i++) { next = m.Pump(my); l.Flush(); System.Threading.Thread.Sleep(2); }
            }
            System.Threading.Thread.Sleep(100); return string.Join(" / ", o);
        }
        static void NetTest()
        {
            using (var h = new NetHost("방 주인", SetKind.Five, 0, true)) using (var f = new NetFinder(true))
            {
                for (int i = 0; i < 300 && !f.Rooms.Any(r => r.At.Port == h.Port); i++) System.Threading.Thread.Sleep(10); var room = f.Rooms.FirstOrDefault(r => r.At.Port == h.Port); Check(room != null && room.Name == "방 주인" && room.Set == SetKind.Five, "방 찾기");
                string a = null, b = null; var t = new System.Threading.Thread(() => { try { using (var l = NetLink.Join(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, h.Port), "손님")) b = NetPlay(l, 2, 3); } catch (Exception e) { b = e.ToString(); } }); t.Start();
                for (int i = 0; i < 500 && h.Link == null; i++) System.Threading.Thread.Sleep(10); Check(h.Link != null && h.Link.Peer == "손님", "들어오기"); if (h.Link == null) return; a = NetPlay(h.Link, 4, 3); t.Join(20000); Console.WriteLine("    주인: " + a + "\n    손님: " + b);
                Check(!a.Contains("False") && !b.Contains("False") && (a + b).Contains("같음 True"), "두 쪽의 판이 끝까지 같음"); var wa = a.Split('/').Select(x => x.Trim()[3]).ToArray(); var wb = b.Split('/').Select(x => x.Trim()[3]).ToArray(); for (int i = 0; i < 3; i++) Check((wa[i] == '1' && wb[i] == '2') || (wa[i] == '2' && wb[i] == '1') || (wa[i] == '3' && wb[i] == '3'), "승패가 두 쪽에서 맞음 " + wa[i] + wb[i]); h.Link.Dispose();
            }
        }
        static void LockTest()
        {
            var g = Make(null, null, c => c.Gravity = GravityKind.Normal); int y = g.Y; for (int i = 0; i < Spec.FallTicks(1); i++) g.Step(); Eq(g.Y, y - 1, "1단계 한 칸");
            g = Make(null, null, c => { c.Gravity = GravityKind.Instant; }); g.Step(); Check(g.Grounded, "바로 바닥");
            for (int i = 0; i < Spec.LockDelay - 2; i++) g.Step(); Eq(g.Pieces, 0, "버티는 중"); g.Step(); g.Step(); Eq(g.Pieces, 1, "버티기 끝");
            g = Make(null, "Ow Ow Ow", c => c.Gravity = GravityKind.Instant); g.Step(); int n = 0;
            while (g.Pieces == 0 && n < 5000) { if (n % 40 == 0) Tap(g, n % 80 == 0 ? Act.Left : Act.Right); g.Step(); n++; }
            Check(n > 40 * (Spec.LockResets - 1) && n < 40 * Spec.LockResets + Spec.LockDelay + 60, "다시 버티기는 정해진 횟수까지: " + n);
            Eq(Spec.FallTicks(19), 0, "높은 단계는 바로 바닥");
        }

        static void LineTest()
        {
            var g = Make("wtswtswtswt.", "2w Ow Ow", c => c.GrainOn = false); Drop(g, 1, 11); Eq(g.Lines, 1, "한 줄"); Eq(g.Score, 120L, "한 줄 점수"); Eq(g.Dump(), "...........w", "남은 칸");
            g = Make("wtswtswtswt./wtswtswtswt./wtswtswtswt./wtswtswtswt.", "Iw Ow Ow", c => c.GrainOn = false); Drop(g, 1, 11); Eq(g.Lines, 4, "네 줄"); Eq(g.Score, 48L * 40 + 2000, "네 줄 + 말끔"); Eq(g.Cleans, 1, "말끔");
            g = Make("wtswtswtswt.", "2w Ow Ow"); Drop(g, 1, 11); Eq(g.Lines, 1, "한 줄 (결)"); Eq(g.Charge[1], 5, "물결 기운"); Eq(g.Charge[2], 4, "나뭇결 기운"); Eq(g.Charge[3], 3, "돌결 기운");
            g = Make("t.........../wtswtswtswt./.tswtswtswt.", "2w Ow Ow", c => c.GrainOn = false); Drop(g, 1, 11); Eq(g.Lines, 1, "빈칸 있는 줄은 남음"); Eq(g.Dump(), "t.........../.tswtswtswtw", "덮인 빈칸은 그대로");
        }

        static void HoldTest()
        {
            var g = Make(null, "Tw Ow Iw 2w 2w 2w"); Tap(g, Act.Hold); Eq(g.Cur.Shape, 4, "다음 조각"); Eq(g.Slots[0].P.Shape, 5, "넣음"); Tap(g, Act.Hold); Eq(g.Cur.Shape, 4, "조각마다 한 번"); Check(Has(g, Ev.Deny), "거절 알림");
            Drop(g, 0, 0); Tap(g, Act.Hold); Eq(g.Cur.Shape, 5, "바꿔 꺼냄");
            g = Make(null, "Tw Ow Os Ot Ow Os Ot Ow Os Ot 2w"); Tap(g, Act.Hold);
            for (int i = 0; i < 8; i++) { Eq(g.Slots[0].P.Grain, Grain.Water, "아직 " + i); Drop(g, 0, i % 6 * 2); }
            Eq(g.Slots[0].P.Grain, Grain.Wild, "여덟 조각 묵으면 온결"); Tap(g, Act.Hold); Eq(g.Cur.Grain, Grain.Wild, "온결 조각을 꺼냄");
            g = Make("wwwwwwww..../wwwwwwww..../wwwwwwwwtst."); g.Cur = new Piece(0, Grain.Stone); g.R = 0; Drop(g, 1, 11);
            Eq(g.SlotsOpen, 2, "크게 녹이면 덤 칸이 열림"); Tap(g, Act.Slot); Eq(g.Sel, 1, "칸 고르기"); int held = g.Cur.Shape; Tap(g, Act.Hold); Eq(g.Slots[1].P.Shape, held, "덤 칸에 넣음");
            int left = g.ExtraLeft; Eq(left, Spec.ExtraLife, "남은 조각");
            for (int i = 0; i < left; i++) { g.Load("w..........."); Tap(g, Act.Hard); Settle(g); }
            Eq(g.SlotsOpen, 1, "닫힘"); Eq(g.Cur.Shape, held, "닫힌 칸의 조각이 다음으로");
            g = Make(null, "Tw Ow", c => c.NoHold = true); Tap(g, Act.Hold); Eq(g.Cur.Shape, 5, "홀드 없음");
        }

        static void BondTest()
        {
            var g = Make("wwwwww....../wwwww......."); Eq(g.BondCount, 0, "11칸은 아직"); g.Load("wwwwww....../wwwwww......"); Eq(g.BondCount, 1, "12칸이면 덩이"); g.Load("wwwwww....../wwwwwt......"); Eq(g.BondCount, 0, "결이 다르면 끊김");
            g.Load("ww****....../wwwwww......"); Eq(g.BondCount, 1, "온결은 이어 줌"); g.Load("......wwwwww/wwwwww......"); Eq(g.BondCount, 0, "대각선은 안 이어짐");
            g = Make("t.........../wwww......../wwwwwwtstst./wwww........", "2s Ow Ow"); Eq(g.BondCount, 1, "덩이");
            Drop(g, 1, 11); Eq(g.Lines, 1, "한 줄"); Eq(g.Dissolved, 8, "딸려 녹은 칸"); Eq(g.Dump(), "t..........s", "녹은 세로줄은 끝까지 내려앉음");
            g = Make("wwww......../wwwwwwtstst./wwww........", "2s Ow Ow", c => c.GrainOn = false); Drop(g, 1, 11); Eq(g.Dissolved, 0, "결 규칙을 끄면 녹지 않음");
        }

        static void EchoTest()
        {
            var g = Make("tsts......../wwww......../wwwwwwtstst./wwwwtt......", "2s Ow Ow");
            Drop(g, 1, 11); Eq(g.Echoes, 1, "새로 맞춰진 반 줄이 울림"); Eq(g.BestEcho, 2, "두 번째 울림"); Eq(g.SlotsOpen, 2, "울림이 덤 칸을 엶"); Eq(g.HalfLines, 3, "한 줄 + 반 줄"); Eq(g.Dump(), "...........s", "남은 칸");
            // 원래부터 차 있던 반 줄이 통째로 내려온 것은 울림이 아님
            g = Make("......ststst/wwwwww....../wwwwwwtstst.".Replace("ststst", "tststs"), "2s Ow Ow"); Drop(g, 1, 11); Eq(g.Echoes, 0, "그대로 내려온 반 줄은 아님");
        }

        static void SkillTest()
        {
            var g = Make("w.t.s.w.t.s./.w.t.s.w.t.s"); Tap(g, Act.Water); Check(Has(g, Ev.Deny), "기운이 없으면 거절"); g.Charge[1] = 20; Tap(g, Act.Left); Tap(g, Act.Water);
            Eq(g.Dump(), "wtswts....../wtswts......", "왼쪽으로 기울이기"); Eq(g.Charge[1], 2, "기운 18 씀"); g.Charge[1] = 18; Tap(g, Act.Right); Tap(g, Act.Water); Eq(g.Dump(), "......wtswts/......wtswts", "오른쪽으로");
            g = Make("w.........../.w........../..w........./...w......../....w......./.....w....../......w....."); g.Charge[1] = 18; g.Facing = -1; Tap(g, Act.Water); Eq(Bottom(g), "......w.....", "위에서 여섯 줄만"); Eq(g.Dump().Split('/')[5], "w...........", "여섯째 줄은 기움");
            g = Make("tts...stswts/tts...stswts", "Os Ow Ow"); g.Charge[2] = 18; Tap(g, Act.Wood); Check(g.RootArmed, "준비"); Tap(g, Act.Wood); Check(!g.RootArmed && g.Charge[2] == 18, "취소하면 돌려받음"); Tap(g, Act.Wood);
            Drop(g, 0, 2); Eq(Bottom(g), "ttst..stswts", "아래 빈칸을 채움"); Eq(g.Charge[2], 0, "기운 씀");
            g = Make("tst........./s.t.........", "2w Ow Ow"); g.Charge[3] = 18; Tap(g, Act.Stone); Drop(g, 1, 1); Eq(g.Dump(), "twt........./swt.........", "두 줄 파고듦");
            g = Make(null, "2w Ow"); g.Charge[3] = 18; Tap(g, Act.Stone); Drop(g, 0, 0); Eq(g.Dump(), "ww..........", "바닥은 못 뚫음");
            g = Make(null, null, c => c.GrainOn = false); g.Charge[1] = 36; Tap(g, Act.Water); Eq(g.Charge[1], 36, "결 규칙을 끄면 능력도 없음");
        }

        static void RiftTest()
        {
            var g = Make(null, null, c => c.Rift = true); int warn = -1, open = -1, close = -1;
            for (int i = 1; i <= 60; i++) { g.Load("w..........."); Tap(g, Act.Hard); if (Has(g, Ev.RiftWarn) && warn < 0) warn = i; if (Has(g, Ev.RiftOpen) && open < 0) open = i; if (Has(g, Ev.RiftClose) && close < 0) close = i; }
            Eq(warn, 30, "예고"); Eq(open, 36, "갈라짐"); Eq(close, 48, "다시 붙음");
            g = Make("wtswt.......", "2s Ow Ow"); g.RiftOn = true; Drop(g, 1, 5); Eq(g.HalfLines, 1, "반 줄이 지워짐"); Eq(g.Dump(), ".....s......", "반쪽만 내려앉음");
            g = Make("wtswt.......", "2s Ow Ow"); Drop(g, 1, 5); Eq(g.HalfLines, 0, "안 갈라졌으면 그대로");
            g = Make("w.t...s.w...", "Ow Ow"); g.RiftOn = true; g.Charge[1] = 18; g.Facing = -1; Tap(g, Act.Water); Eq(g.Dump(), "wt....sw....", "갈라지면 반쪽마다 기울어짐");
        }

        static void FourTest()
        {
            for (ulong s = 1; s < 60; s++) { var q = new Game(new Config { Mode = Mode.Four, Width = 4, GrainOn = false, Seed = s }); Eq(q.G.Count(v => v != 0), 5, "다섯 칸으로 시작"); }
            var g = Make("ooo./ooo./ooo./ooo./ooo./ooo./ooo./ooo./ooo.", "Iw Iw 2w Ow Ow Ow Ow Ow", null, Mode.Four);
            Drop(g, 1, 3); Eq(g.Streak, 1, "이어 지우기 1"); Eq(g.Lines, 4, "네 줄"); Drop(g, 1, 3); Eq(g.Streak, 2, "이어 지우기 2"); Drop(g, 1, 3); Eq(g.Streak, 3, "이어 지우기 3");
            Eq(g.Rests, 2, "쉼 2"); Drop(g, 0, 0); Eq(g.Rests, 1, "못 지우면 쉼을 씀"); Eq(g.Streak, 3, "쉼이 이어 줌"); Drop(g, 0, 0); Drop(g, 0, 0); Eq(g.Phase, Phase.Done, "쉼이 없으면 끝");
            var best = new int[8]; Parallel.For(0, 8, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
            {
                var c = Config.For(Mode.Four); c.Gravity = GravityKind.None; c.Seed = (ulong)i + 1; var q = new Game(c); q.Begin(); var b = new Bot(5, 1) { FourWide = true, PaceTicks = 0 };
                while (q.Phase < Phase.Over && q.Pieces < 200) { q.Step(); b.Step(q); q.Events.Clear(); } best[i] = q.BestStreak;
            });
            Check(best.OrderBy(v => v).ElementAt(4) >= 20, "이어 갈 수 있는 규격 (가운데 값 20 이상): " + string.Join(",", best));
        }

        static void VariantTest()
        {
            foreach (int w in new[] { 8, 12, 16 })
            {
                var g = Make(null, null, c => { c.Width = w; c.GrainOn = false; }); g.Load(new string('w', w - 1) + "."); g.Cur = new Piece(1, Grain.Stone); Drop(g, 1, w - 1); Eq(g.Lines, 1, "너비 " + w);
            }
            var m = Make(null, null, c => c.Mirror = true); for (int i = 0; i < 8; i++) { m.Load("wt.........s"); Tap(m, Act.Hard); if (i < 7) Check(!Has(m, Ev.Mirror), "아직"); }
            Check(Has(m, Ev.Mirror), "여덟 조각마다 거울"); Eq(Bottom(m)[0], 's', "좌우가 바뀜");
            var f = Make("t.........../............/wtswtswtswt.", "2w Ow Ow", c => { c.Flow = true; c.GrainOn = false; }); Drop(f, 1, 11); Eq(f.Dump(), "t..........w", "흘러내림은 빈칸을 메움");
            var sm = new Game(new Config { Set = SetKind.Small }); sm.FillQueue(80); Check(sm.Queue.All(p => Spec.Cells[p.Shape][0].Length <= 4), "작은 조각만");
            var bg = new Game(new Config { Set = SetKind.Big }); bg.FillQueue(80); Check(bg.Queue.All(p => Spec.Cells[p.Shape][0].Length >= 4), "큰 조각만");
            foreach (var (k, n, cells) in new[] { (SetKind.Four, 7, 4), (SetKind.Zig, 4, 4), (SetKind.Five, 18, 5) })
            {
                var q = new Game(new Config { Set = k, Seed = 9 }); q.FillQueue(180); Check(q.Queue.All(p => Spec.Cells[p.Shape][0].Length == cells), k + ": 칸 수"); int bag = Spec.Bags[(int)k].Length;
                for (int b = 0; b + bag <= 180; b += bag) Eq(q.Queue.Skip(b).Take(bag).Select(p => p.Shape).Distinct().Count(), n, k + ": 가방마다 모든 모양");
            }
            Eq(Config.For(Mode.Quad).Set, SetKind.Four, "4칸 모드"); Eq(Config.For(Mode.Penta).Set, SetKind.Five, "5칸 모드"); Check(Config.SetOk(Mode.Four, SetKind.Five) && !Config.SetOk(Mode.Penta, SetKind.Full) && Config.SetOk(Mode.Quad, SetKind.Zig), "모드에 맞는 가방만");
            {
                var five = new Game(Config.For(Mode.Penta)); five.Begin();   // 긴 장대: 양쪽 벽에서 세우고 눕히기
                foreach (var side in new[] { Act.Left, Act.Right }) { five.SetPiece(new Piece(14, Grain.Wood)); Tap(five, Act.Cw); for (int i = 0; i < 12; i++) Tap(five, side); Tap(five, Act.Cw); Eq(five.R, 2, "벽에서 긴 장대 눕히기"); Check(Spec.Cells[14][2].All(p => five.X + p.X >= 0 && five.X + p.X < 12), "판 안"); }
                for (int s = 0; s < Spec.Count; s++) { five.SetPiece(new Piece(s, Grain.Wood)); int x = five.X, y = five.Y; for (int i = 0; i < 4; i++) Tap(five, Act.Cw); Check(five.R == 0 && five.X == x && five.Y == y, "네 번 돌면 제자리 " + s); }
            }
            {
                // Htacks: 한 가방 = 기본 12종 + 여섯 칸 8개 = 96칸, 여섯 칸은 60가지가 다 나온 뒤에야 되풀이
                var six = new Game(new Config { Set = SetKind.Six, Seed = 4 }); six.FillQueue(20 * 15); var h = six.Queue.Take(300).Where(p => p.Shape >= Spec.Six0).Select(p => p.Shape).ToList(); Eq(h.Take(56).Distinct().Count(), 56, "여섯 칸 60가지가 고루");
                for (int b = 0; b < 15; b++) { var bag = six.Queue.Skip(b * 20).Take(20).ToList(); Eq(bag.Sum(p => Spec.Cells[p.Shape][0].Length), 96, "한 가방 96칸"); Eq(bag.Count(p => p.Shape < 12), 12, "기본 12종"); }
                // 네 칸 너비 판: 넓은 조각은 세워서 나옴
                foreach (var k in new[] { SetKind.Five, SetKind.Six }) { var c4 = Config.For(Mode.Four); c4.Set = k; var g4 = new Game(c4); g4.Begin(); for (int s = 0; s < Spec.Count; s++) { g4.SetPiece(new Piece(s, Grain.Wood)); Check(g4.Phase == Phase.Play && Spec.Cells[s][g4.R].All(p => g4.X + p.X >= 0 && g4.X + p.X < 4), "네 칸 판에 " + s); } }
            }
            Check(new Config().Key() != new Config { Mirror = true }.Key(), "기록은 변형마다 따로");
        }

        static void RiseTest()
        {
            var g = Make("wwww........", null, null, Mode.Survive); int n = 0; while (!Has(g, Ev.Rise) && n++ < 3000) g.Step(); Check(n < 1600, "줄이 올라옴 " + n); Eq(Bottom(g).Count(c => c == '.'), 1, "빈칸 하나");
            n = 0; while (g.Phase < Phase.Over && n++ < 240 * 600) { g.Step(); g.Events.Clear(); } Eq(g.Phase, Phase.Over, "막히면 끝");
            var c2 = Config.For(Mode.Versus); c2.GrainOn = false; var s = new Session(c2); s.Me.Load("wtswtswtswt./wtswtswtswt./wtswtswtswt./wtswtswtswt."); s.Me.Incoming.Add(2); s.Me.Cur = new Piece(3, Grain.Water); Drop(s.Me, 1, 11);
            Eq(s.Me.Incoming.Count, 0, "받은 줄을 깎음"); Eq(s.Me.OutAttack, 3, "남은 만큼 보냄"); s.Step(); Eq(s.Foe.Incoming.Sum(), 3, "상대에게 도착");
            s.Foe.GiveUp(); s.Step(); Eq(s.Winner, 1, "이김"); Check(s.Ended, "끝");
        }

        static Session Play(Config c, ulong inputSeed, int ticks)
        {
            var s = new Session(c); var r = new Rng(inputSeed); var down = new bool[14]; int acts = c.Touch ? 14 : 12, at = 0;
            for (int t = 0; t < ticks && !s.Ended; t++)
            {
                if (r.Next(9) == 0) { int a = r.Next(acts); if (a == 3 && r.Next(3) > 0) a = 0; down[a] = !down[a]; if (down[a]) s.Press((Act)a); else s.Release((Act)a); }
                if (c.Touch && r.Next(20) == 0)
                {
                    int w = c.Width, k = r.Next(9); if (k == 0) s.Rub(2, 0); else if (k == 8) s.Rub(3, r.Next(2)); else if (!s.Me.Rubbing) { at = r.Next(w * 6); s.Rub(0, at); } else { int d = r.Next(4); int to = s.Me.RubAt + (d == 0 ? 1 : d == 1 ? -1 : d == 2 ? w : -w); if (to >= 0) s.Rub(1, to); }
                }
                s.Step(); s.Me.Events.Clear(); s.Foe?.Events.Clear();
            }
            return s;
        }
        static void TouchTest()
        {
            Game T(string b, string q = "2w Ow Os") { var g = Make(b, q, c => c.Touch = true); g.Pips = 3; return g; }
            // 문지르기: 처음 칸의 결로 물들고, 다섯 칸까지, 손끝은 한 번에 하나
            var a = T("wwwwwtttttss"); Check(a.RubStart(4), "문지르기 시작"); Eq(a.Pips, 3, "대기만 하면 안 씀"); for (int x = 5; x < 12; x++) a.RubTo(x);
            Eq(Bottom(a), "wwwwwwwwwwss", "다섯 칸까지"); Eq(a.Pips, 2, "한 번에 하나"); a.RubEnd();
            Check(!a.RubTo(3), "뗀 뒤에는 안 됨"); Check(a.RubStart(9) && a.RubTo(10) && a.RubTo(11), "이어서"); Check(a.BondCount == 1, "문질러 덩이 완성"); a.RubEnd();
            var b2 = T("w.t........."); Check(b2.RubStart(0) && !b2.RubTo(1) && !b2.RubTo(2), "빈칸 · 떨어진 칸은 못 지남"); Eq(b2.Pips, 3, "실패는 공짜"); b2.RubEnd(); Check(!b2.RubStart(1), "빈칸에서 시작 못 함");
            var h = T("wt.........."); h.Cfg.Gravity = GravityKind.Fast; int y = h.Y; h.RubStart(0); for (int i = 0; i < 300; i++) h.Step(); Eq(h.Y, y, "문지르는 동안 멈춤"); for (int i = 0; i < 500; i++) h.Step(); Check(h.Y < y && !h.Rubbing, "2초 뒤 다시 내려옴");
            // 털기: 위 여섯 줄이 빈칸으로
            var s = T("w...........\n............\nt...........".Replace("\n", "/")); Tap(s, Act.Shake); Eq(s.Dump().Replace("/", "|"), "w...........|t...........", "털기"); Eq(s.Pips, 2, "털기 값"); Tap(s, Act.Shake); Eq(s.Pips, 2, "움직일 칸이 없으면 공짜");
            // 가르기: 바로 갈라지고 여덟 조각 뒤 닫힘
            var r = T("wwtt........", "2w Ow Os 2w 2w 2w 2w 2w 2w 2w 2w"); Tap(r, Act.Split); Check(r.RiftOn && r.Pips == 2, "가르기"); Tap(r, Act.Split); Eq(r.Pips, 2, "이미 갈라졌으면 공짜"); Drop(r, 0, 4); Eq(r.HalfLines, 1, "반 줄이 지워짐");
            for (int i = 0; i < 7; i++) { Check(r.RiftOn, "아직 갈라짐 " + i); Drop(r, 0, i % 2 * 4 + 4); } Check(!r.RiftOn, "여덟 조각 뒤 닫힘");
            // 모으기 · 꺼져 있으면 아무 일 없음
            var p = T(null); p.Pips = 0; p.PipGain = 55; p.Load("wtswtswtsw.."); Drop(p, 0, 10); Eq(p.Pips, 1, "60칸마다 하나"); var off = Make("wt..........", "2w Ow"); Check(!off.RubStart(0), "PC 규칙에서는 꺼짐"); Tap(off, Act.Shake); Tap(off, Act.Split); Check(!off.RiftOn && off.Pips == 1, "꺼짐");
            Check(new Config().Key() != new Config { Touch = true }.Key(), "기록은 따로");
        }

        /// <summary>폰 엔진과 맞춰 볼 다시 보기 파일: 모드 · 변형 · 손끝을 섞어 마구 둔 판</summary>
        static void Vectors(string dir)
        {
            Directory.CreateDirectory(dir); var modes = new[] { Mode.Endless, Mode.Sprint, Mode.Timed, Mode.Four, Mode.Survive, Mode.Versus, Mode.Quad, Mode.Penta };
            Parallel.For(0, 48, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
            {
                var c = Config.For(modes[i % 8]); c.Seed = (ulong)i * 7919 + 1; if (c.Mode != Mode.Four) c.Width = new[] { 12, 12, 8, 16 }[i / 8 % 4]; c.Mirror = i % 5 == 0; c.Flow = i % 7 == 0; c.Touch = i % 3 != 0; c.Arr = i % 4 * 3; c.Move100 = i % 4 * 1733; c.Soft100 = i % 5 * 1111; c.Das100 = 8000 + i * 137; c.Gravity = (GravityKind)(i % 4); c.Foe = 1 + i % 5; if (i >= 40) c.GrainOn = false; if (i % 6 == 5 && i % 8 != 7) c.Set = SetKind.Six;
                if (i % 2 == 0) { Replay.From(Play(c, (ulong)i + 5, 240 * 90)).Save(Path.Combine(dir, i.ToString("00") + ".snr")); return; }
                // 잘 두는 판: 컴퓨터가 두는 입력을 그대로 기록
                var s = new Session(c); var bot = new Bot(3, (ulong)i) { PaceTicks = 60, FourWide = c.Mode == Mode.Four, Press = s.Press, Release = s.Release }; int n = 0; while (!s.Ended && s.Me.Tick < 240 * 60) { bot.Step(s.Me); if (c.Touch && ++n % 1900 == 0) { s.Press(n % 3800 == 0 ? Act.Shake : Act.Split); s.Release(n % 3800 == 0 ? Act.Shake : Act.Split); } s.Step(); s.Me.Events.Clear(); s.Foe?.Events.Clear(); }
                Replay.From(s).Save(Path.Combine(dir, i.ToString("00") + ".snr"));
            });
            Console.WriteLine(string.Join("\n", Directory.GetFiles(dir, "*.snr").Select(f => { var r = Replay.Load(f); return $"{Path.GetFileName(f)} {r.Cfg.Key()} ticks {r.Ticks} score {r.Score} lines {r.Lines} ok {new Player(r).Matches}"; })));
        }

        static void ReplayTest()
        {
            string dir = Path.Combine(Path.GetTempPath(), "sn_test_" + Process.GetCurrentProcess().Id); Directory.CreateDirectory(dir);
            var modes = new[] { Mode.Endless, Mode.Sprint, Mode.Timed, Mode.Four, Mode.Survive, Mode.Versus, Mode.Quad, Mode.Penta };
            Parallel.For(0, 32, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
            {
                var m = modes[i % 8]; ulong seed = (ulong)(i / 8 + 1);
                var c = Config.For(m); c.Seed = seed; c.Mirror = seed == 2; c.Flow = seed == 3; c.Move100 = seed == 4 ? 0 : 3150; c.Touch = seed % 2 == 0;
                var a = Play(c, seed * 31, 240 * 60); var b = Play(c.Clone(), seed * 31, 240 * 60); Eq(a.Me.Hash(), b.Me.Hash(), "같은 씨앗 · 같은 입력 " + m);
                string f = Path.Combine(dir, i + ".snr"); Replay.From(a).Save(f); var p = new Player(Replay.Load(f)); Check(p.Matches, "다시 보기가 똑같음 " + m + seed);
                p.SeekTo(800); ulong h = p.S.Me.Hash(); p.SeekTo(1500); p.SeekTo(800); Eq(p.S.Me.Hash(), h, "뒤로 가기");
                var d = c.Clone(); d.Seed += 100; Check(Play(d, seed * 31, 2400).Me.Hash() != Play(c, seed * 31, 2400).Me.Hash(), "씨앗이 다르면 다름");
                File.Delete(f);
            });
            Directory.Delete(dir);
        }
        static void CloneTest()
        {
            var s = Play(Config.For(Mode.Endless), 5, 3000); var a = s.Me; var b = a.Clone(); Eq(a.Hash(), b.Hash(), "복제");
            ulong h = b.Hash(); for (int i = 0; i < 2000; i++) a.Step(); Eq(b.Hash(), h, "원본이 바뀌어도 그대로");
        }
        static void FuzzTest()
        {
            Parallel.For(0, 48, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
            {
                var c = Config.For((Mode)new[] { 0, 1, 2, 4, 6, 7, 9, 10 }[i % 8]); c.Seed = (ulong)i + 1; c.Width = new[] { 8, 12, 16 }[i % 3]; c.Mirror = i % 4 == 0; c.Flow = i % 5 == 0; c.Set = (SetKind)(i % 7); if (c.Mode != Mode.Practice) c.Gravity = (GravityKind)(i % 4); c.Arr = i % 2 * 6;
                var s = Play(c, (ulong)i * 77 + 1, 240 * 45); var g = s.Me;
                for (int y = 0; y < Game.H && g.Phase == Phase.Play; y++) { bool full = true; for (int x = 0; x < g.W; x++) full &= g.G[g.At(x, y)] != 0; Check(!full, "다 찬 줄이 남지 않음"); }
                Check(g.Charge.All(v => v >= 0 && v <= Spec.Cap), "기운 범위"); Check(!g.HasPiece || g.Phase != Phase.Play || g.Fits(g.Cur.Shape, g.R, g.X, g.Y), "조각이 겹치지 않음");
            });
        }
    }
}
