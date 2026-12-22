// StackNow 시작점 + 개발용: --shot <폴더> [테마] [언어] (창을 띄우지 않고 화면을 그림으로) · --bench <초> [모드] (실제 창에서 프레임 시간 재기)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NowKit;
using StackNow.Core;

namespace StackNow
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Kit.Meta = new AppMeta { Name = "StackNow", Repo = "kgy9948/StackNow", Brand = Color.FromArgb(0x2F, 0x9E, 0x82), DescKo = "결을 이어 녹이는 낙하 블록 퍼즐", DescEn = "A falling-block puzzle about joining grains", NeedsAdmin = false, ExtraThemes = false, Cli = false, UpdateKo = "기록 · 다시 보기 · 설정은 그대로 남습니다. 하던 판은 저장되지 않으니 끝낸 뒤에 업데이트하세요.", UpdateEn = "Your records, replays and settings stay as they are. A game in progress is not saved, so finish it before updating." };
            if (Updater.HandleApplyUpdate(args)) return 0;
            if (args.Length > 0 && args[0] == "--unregister") return 0;
            if (args.Length > 1 && args[0] == "--shot") { Dev.Shot(args); return 0; }
            if (args.Length > 1 && args[0] == "--play") { Dev.Play(args); return 0; }
            if (args.Length > 1 && args[0] == "--cost") { Dev.Cost = args[1]; Dev.Shot(new[] { "--shot", Path.GetDirectoryName(args[1]) }); return 0; }
            if (args.Length > 2 && args[0] == "--netplay") { Dev.NetPlay(args); return 0; }
            if (args.Length > 1 && args[0] == "--lag") { Dev.Lag(args); return 0; }
            if (args.Length > 1 && args[0] == "--bench") { Dev.Bench(args); return 0; }
            if (!Kit.SingleInstance()) return 0;
            Kit.RunGui(() => new App());
            return 0;
        }
    }

    static class Dev
    {
        /// <summary>설정 · 기록을 건드리지 않게 임시 폴더를 씀</summary>
        static void Sandbox(string theme, string lang)
        {
            string d = Path.Combine(Path.GetTempPath(), "StackNow-dev-" + System.Diagnostics.Process.GetCurrentProcess().Id); Directory.CreateDirectory(d);
            typeof(Kit).GetField("_data", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, d);
            Kit.Set("theme", theme); Kit.Set("lang", lang); Kit.Set("setup.done", true); Kit.Set("update.auto", false); I18n.Init(lang); Application.EnableVisualStyles();
        }

        public static string Cost;
        public static void Shot(string[] a)
        {
            string dir = a[1], theme = a.Length > 2 ? a[2] : "dark", lang = a.Length > 3 ? a[3] : "ko"; int w = a.Length > 4 ? int.Parse(a[4].Split('x')[0]) : 1280, h = a.Length > 4 ? int.Parse(a[4].Split('x')[1]) : 760; string only = a.Length > 5 ? a[5] : null;
            Sandbox(theme, lang); Directory.CreateDirectory(dir); var app = new App { WindowState = FormWindowState.Normal, MinimumSize = Size.Empty, ClientSize = new Size(w, h) }; app.CreateControl(); app.Handle.ToString(); app.Init(); app.G.Resize(w, h);
            void Save(string n, Screen s, int frames, int ticksPerFrame = 0, Action before = null)
            {
                if (only != null && !only.Split(',').Contains(n)) return;
                app.Go(s); if (s is PlayScreen ps) ps.SkipCount(); before?.Invoke(); Bitmap b = null; for (int i = 0; i < frames; i++) { b?.Dispose(); b = app.G.Grab(() => { app.G.Begin(app.Skin.Bg); app.Paint2(1 / 60f); }, i == frames - 1); if (ticksPerFrame > 0 && s is PlayScreen p) Advance(p, ticksPerFrame); }
                if (Cost != null) { var tm = new System.Collections.Generic.List<double>(); int gc = GC.CollectionCount(0); for (int i = 0; i < 240; i++) app.G.Grab(() => { long t0 = App.Now; app.G.Begin(app.Skin.Bg); app.Paint2(1 / 144f); if (i >= 40) tm.Add(App.Sec(App.Now - t0) * 1000); }, false); tm.Sort(); File.AppendAllText(Cost, $"{n,-14} median {tm[100]:0.00} p95 {tm[190]:0.00} max {tm[199]:0.00} ms gc {GC.CollectionCount(0) - gc}\n"); b.Dispose(); return; }
                b.Save(Path.Combine(dir, n + ".png"), System.Drawing.Imaging.ImageFormat.Png); b.Dispose();
            }
            // 기록이 있는 모습
            for (int i = 0; i < 3; i++) { var c = Store.Ready(Config.For(new[] { Mode.Endless, Mode.Timed, Mode.Survive }[i])); c.Seed = (ulong)i + 5; var s = new Session(c); var b = new Bot(3, 1); while (!s.Ended && s.Me.Tick < 240 * 130) { b.Step(s.Me); s.Step(); s.Me.Events.Clear(); } if (!s.Ended) s.Me.GiveUp(); Store.Finish(s, out _); }
            var home = new HomeScreen(); Save("home", home, 40); Save("mode", new ModeScreen(Mode.Endless, SetKind.Full), 12); Save("mode-four", new ModeScreen(Mode.Four, SetKind.Four), 12); Save("mode-versus", new ModeScreen(Mode.Versus, SetKind.Six), 12); Save("lobby", new LobbyScreen(Store.LoadCfg(Mode.Versus, SetKind.Full), home), 12); { var c2 = Store.Ready(Config.For(Mode.Versus)); c2.Foe = 0; Save("two", PlayScreen.Two(c2, home), 30); } Save("puzzles", new PuzzleScreen(SetKind.Six), 12); Save("lessons", new LessonScreen(), 12); Save("records", new RecordScreen(), 12); Save("help", new HelpScreen(), 12); for (int i = 0; i < 5; i++) Save("settings" + i, new SettingsScreen(i), 12); Save("first", new FirstRun(), 12);
            foreach (var m in new[] { Mode.Endless, Mode.Sprint, Mode.Timed, Mode.Four, Mode.Survive, Mode.Versus, Mode.Practice })
            {
                var c = Config.For(m); c.Set = m == Mode.Practice ? SetKind.Six : m == Mode.Sprint ? SetKind.Four : m == Mode.Timed ? SetKind.Five : m == Mode.Survive || m == Mode.Four ? SetKind.Six : SetKind.Full; c = Store.Ready(c); c.Seed = 42; var p = new PlayScreen(c, home) { Auto = new Bot(3, 3) { FourWide = m == Mode.Four, PaceTicks = 60 } }; Save("play-" + m.ToString().ToLowerInvariant(), p, 150, 16, () => { if (m == Mode.Endless) for (int i = 0; i < 6; i++) p.S.Me.Rise((i / 3 * 5 + 3) % 12); });
            }
            { var c = Store.Ready(Config.For(Mode.Endless)); c.Seed = 7; var p = new PlayScreen(c, home); Save("rift", p, 40, 0, () => Scene(p.S.Me, true)); p = new PlayScreen(c, home); Save("bond", p, 30, 0, () => Scene(p.S.Me, false)); p = new PlayScreen(c, home); Save("pause", p, 20, 0, () => p.Back()); }
            Save("lesson", new PlayScreen(Lesson.All[4].Config(4), home), 20); Save("puzzle", new PlayScreen(PuzzleList.All[20].Config(20), home), 20);
            { var s = new Session(Store.Ready(Config.For(Mode.Timed))); var c = Store.Ready(Config.For(Mode.Timed)); c.Seed = 3; c.Seconds = 60; var p = new PlayScreen(c, home); Save("result", p, 80, 0, () => { var b = new Bot(3, 1); var f = typeof(PlayScreen); while (!p.S.Ended) { b.Step(p.S.Me); p.S.Step(); p.S.Me.Events.Clear(); } }); }
            app.Dispose(); try { Directory.Delete(Kit.DataDir, true); } catch { }
        }
        static void Advance(PlayScreen p, int n) { for (int i = 0; i < n && !p.S.Ended; i++) { p.Auto?.Step(p.S.Me); p.S.Step(); } }
        /// <summary>소개 그림용 판: 덩이 · 능력 · 갈라짐이 한눈에</summary>
        static void Scene(Game g, bool rift)
        {
            g.Load(rift ? "t.........../tt...s..wwww/ttsssssw.www/tttssswwwtts/wttswwwttts./wwt.sswwttss/wwwtssw.tsss" : "ww........../www.....ss../wwwwtt.sssst/wwwwttt.ssstt/wwtttsswsttt/.tttssswwwtt/tttsswwww.tt".Replace("sssst", "ssst").Replace("t.ssstt", "tssstt"));
            g.Charge[1] = 24; g.Charge[2] = 18; g.Charge[3] = 11; g.RiftOn = rift; g.RiftCount = rift ? 9 : 4; g.Slots[0] = new Slot { Full = true, P = new Piece(5, Grain.Wild), Age = 8 }; g.SlotsOpen = 2; g.ExtraLeft = 17; g.Slots[1] = new Slot { Full = true, P = new Piece(8, Grain.Stone), Age = 3 }; g.SetPiece(new Piece(10, Grain.Wood)); g.Y = 14; g.Score = 24860; g.HalfLines = 77; g.Level = 4; g.Pieces = 122; g.Streak = 2; g.Tick = 240 * 141; g.Dissolved = 96; g.Echoes = 5; if (!rift) { g.Charge[2] = 0; g.RootArmed = true; g.X = 5; }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        /// <summary>실제 창에 실제 키 메시지를 넣어 모든 모드를 홈에서 끝까지 돌림:  --play 폴더 [모드,모드…]</summary>
        public static void Play(string[] a)
        {
            string dir = a[1]; Directory.CreateDirectory(dir); Sandbox("dark", "ko"); Kit.Set("music", 0.0); Kit.Set("sfx", 0.0); var log = new System.Text.StringBuilder(); var app = new App { Keep = true, Quiet = true };
            var only = a.Length > 2 && a[2] != "-" ? a[2].Split(',') : null; if (a.Length > 3) Menu.Fam = (SetKind)Enum.Parse(typeof(SetKind), a[3]); if (only != null) { Kit.Set("win.w", 1000.0); }
            async System.Threading.Tasks.Task Wait(int ms) { await System.Threading.Tasks.Task.Delay(ms); }
            async System.Threading.Tasks.Task Tap(Keys k, int hold = 12) { long x = k >= Keys.PageUp && k <= Keys.Delete ? 1 << 24 : 0; PostMessage(app.Handle, 0x100, (IntPtr)(int)k, (IntPtr)(1 | x)); await Wait(hold); PostMessage(app.Handle, 0x101, (IntPtr)(int)k, (IntPtr)(0xC0000001 | x)); await Wait(18); }
            void Shot(string n) { using (var b = app.G.Grab(() => { app.G.Begin(app.Skin.Bg); app.Paint2(0); })) b.Save(Path.Combine(dir, n + ".png"), System.Drawing.Imaging.ImageFormat.Png); }
            void Say(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(dir, "log.txt"), log.ToString()); }
            app.Shown += async (s, e) =>
            {
                try
                {
                    await Wait(400); for (int mi = 0; mi < Menu.Modes.Length; mi++)
                    {
                        var m = Menu.Modes[mi]; if (only != null && !only.Contains(m.ToString())) continue; if (!(app.Cur is HomeScreen)) { app.Go(new HomeScreen()); await Wait(150); }
                        app.U.ResetFocus("m0"); app.U.KeyMode = true; await Wait(60); for (int i = 0; i < mi / 2; i++) await Tap(Keys.Down); if (mi % 2 == 1) await Tap(Keys.Right); await Tap(Keys.Return); await Wait(120);
                        string at = app.Cur.GetType().Name; if (m == Mode.Puzzle) app.U.ResetFocus("z0"); else app.U.ResetFocus("start"); await Wait(60); await Tap(Keys.Return); await Wait(120); if (!(app.Cur is PlayScreen p)) { Say($"{Menu.Fam} {m}: FAIL {at} -> {app.Cur.GetType().Name}"); continue; }
                        await Wait(m == Mode.Practice || m == Mode.Puzzle ? 200 : 1700); var g = p.S.Me; int x0 = g.X; await Tap(Keys.Left); await Tap(Keys.Left); int x1 = p.S.Me.X; int r0 = p.S.Me.R; await Tap(Keys.Up); int r1 = p.S.Me.R; await Tap(Keys.C); bool held = p.S.Me.Slots[0].Full; await Tap(Keys.Right, 260); int x2 = p.S.Me.X; await Tap(Keys.Space); await Wait(250); int n1 = p.S.Me.Pieces;
                        string first = $"{Menu.Fam} {m}: {at} move {x0}->{x1} dasright {x2} rot {r0}->{r1} hold {held} pieces {n1}"; await Tap(Keys.Escape); await Wait(80); Shot(m + "-pause"); await Tap(Keys.Return); await Wait(m == Mode.Practice || m == Mode.Puzzle ? 100 : 1150);
                        var rnd = new Random(mi); for (int i = 0; i < 90 && !p.Ended; i++) { var k = rnd.Next(2) == 0 ? Keys.Left : Keys.Right; for (int j = i < 14 ? rnd.Next(6) : 0; j > 0 && !p.Ended; j--) await Tap(k, 4); if (p.Ended) break; await Tap(Keys.Space, 4); if (i == 13) Shot(m + "-mid"); }
                        await Wait(1500); Shot(m + "-end"); Say(first + " | " + p.Dev);
                        if (p.File != null) { app.U.ResetFocus("watch"); app.U.KeyMode = true; await Wait(80); await Tap(Keys.Return); await Wait(300); if (app.Cur is PlayScreen r && r.Replaying) { for (int i = 0; i < 40 && !r.Ended; i++) await Tap(Keys.Right); await Wait(200); if (mi == 0) Shot("replay"); Say("    replay: " + r.Dev); } else Say("    replay FAIL"); }
                        if (m == Mode.Practice) { int n = p.S.Me.Pieces; await Tap(Keys.Back); Say($"    undo pieces {n}->{p.S.Me.Pieces}"); }
                    }
                }
                catch (Exception x) { Say("EXCEPTION " + x); }
                Say("done"); app.Close();
            };
            Application.Run(app); try { Directory.Delete(Kit.DataDir, true); } catch { }
        }

        /// <summary>앱 두 개로 사람 대전을 화면에서 끝까지:  --netplay 폴더 host|join</summary>
        public static void NetPlay(string[] a)
        {
            string dir = a[1]; bool host = a[2] == "host"; Directory.CreateDirectory(dir); Sandbox(host ? "dark" : "light", host ? "ko" : "en"); Kit.Set("music", 0.0); Kit.Set("sfx", 0.0); Kit.Set("boot.anim", false); Kit.Set("nick", host ? "나무" : "Oak"); NetHost.LocalOnly = true; var log = new System.Text.StringBuilder(); var app = new App { Keep = true, Quiet = true };
            async System.Threading.Tasks.Task Wait(int ms) { await System.Threading.Tasks.Task.Delay(ms); }
            async System.Threading.Tasks.Task Tap(Keys k) { long x = k >= Keys.PageUp && k <= Keys.Delete ? 1 << 24 : 0; PostMessage(app.Handle, 0x100, (IntPtr)(int)k, (IntPtr)(1 | x)); await Wait(12); PostMessage(app.Handle, 0x101, (IntPtr)(int)k, (IntPtr)(0xC0000001 | x)); await Wait(14); }
            void Shot(string n) { using (var b = app.G.Grab(() => { app.G.Begin(app.Skin.Bg); app.Paint2(0); })) b.Save(Path.Combine(dir, (host ? "host-" : "join-") + n + ".png"), System.Drawing.Imaging.ImageFormat.Png); }
            app.Shown += async (s, e) =>
            {
                try
                {
                    await Wait(300); var c = Store.LoadCfg(Mode.Versus, host ? SetKind.Five : SetKind.Full); c.Foe = 0; Store.SaveCfg(c); app.Go(new ModeScreen(Mode.Versus, c.Set)); app.U.ResetFocus("start"); app.U.KeyMode = true; await Wait(80); await Tap(Keys.Return); await Wait(200); log.AppendLine(app.Cur.GetType().Name);
                    if (host) { app.U.ResetFocus("host"); app.U.KeyMode = true; await Wait(60); await Tap(Keys.Return); await Wait(200); Shot("lobby"); }
                    for (int i = 0; i < 400 && !(app.Cur is PlayScreen); i++) { if (!host && i > 10 && i % 20 == 0) { if (i == 20) Shot("lobby"); app.U.ResetFocus("r0"); app.U.KeyMode = true; await Wait(40); await Tap(Keys.Return); } await Wait(25); }
                    for (int game = 0; game < 2; game++)
                    {
                        var p = app.Cur as PlayScreen; if (p == null) { log.AppendLine("판이 열리지 않음 " + app.Cur.GetType().Name); break; } await Wait(3300); var r = new Random(host ? 1 : 2); var g0 = p.S; bool slow = host == (game == 0);
                        for (int i = 0; i < 400 && !p.S.Ended; i++) { if (i == 9) Shot("mid" + game); for (int j = r.Next(slow ? 5 : 2); j > 0; j--) await Tap(r.Next(2) == 0 ? Keys.Left : Keys.Right); await Tap(Keys.Space); if (slow) await Wait(260); }
                        await Wait(2200); Shot("end" + game); log.AppendLine($"판 {game}: {p.Dev}"); if (game == 1) break; app.U.ResetFocus("again"); app.U.KeyMode = true; await Wait(60); await Tap(Keys.Return); for (int i = 0; i < 200 && ReferenceEquals(p.S, g0); i++) await Wait(25); log.AppendLine(ReferenceEquals(p.S, g0) ? "다시 하기 안 됨" : "다시 하기 됨");
                    }
                    if (!host) app.Go(new HomeScreen()); await Wait(host ? 1500 : 300); if (host) { Shot("left"); log.AppendLine("상대 나감: " + ((app.Cur as PlayScreen)?.Net.Why ?? "-")); }
                }
                catch (Exception x) { log.AppendLine("EXCEPTION " + x); }
                File.WriteAllText(Path.Combine(dir, (host ? "host" : "join") + ".txt"), log.ToString()); app.Close();
            };
            Application.Run(app); try { Directory.Delete(Kit.DataDir, true); } catch { }
        }

        /// <summary>키 메시지를 보낸 때 → 처리한 때 → 그 화면이 모니터에 나온 때 (활성화하지 않는 창):  --lag 초 파일</summary>
        public static void Lag(string[] a)
        {
            int sec = int.Parse(a[1]); Sandbox("dark", "ko"); Kit.Set("music", 0.0); Kit.Set("sfx", 0.0); Kit.Set("boot.anim", false); Kit.Set("win.w", 900.0); Kit.Set("win.h", 600.0); var app = new App { Keep = true, Quiet = true, TopMost = true, Text = "StackNow 지연 재기" };
            var posted = new long[4096]; int n = 0, seen = 0; var wait = new System.Collections.Generic.List<int>(); var ids = new System.Collections.Generic.Dictionary<int, int[]>(); var handle = new System.Collections.Generic.List<double>(); var present = new System.Collections.Generic.List<double>(); var show = new System.Collections.Generic.List<double>(); var q = new System.Collections.Generic.Queue<int>();
            app.Shown += (s, e) =>
            {
                var c = Store.Ready(Config.For(Mode.Practice)); c.Seed = 11; var ps = new PlayScreen(c, new HomeScreen()); app.Go(ps); var h = app.Handle; bool quit = false;
                app.OnKey = t => { int i = seen++; if (i < n) { handle.Add(App.Sec(t - posted[i]) * 1000); wait.Add(i); } };
                app.AfterFrame = () => { long now = App.Now; int id = app.G.PresentId; if (wait.Count > 0) { ids[id] = wait.ToArray(); foreach (int i in wait) present.Add(App.Sec(now - posted[i]) * 1000); wait.Clear(); } if (app.G.Shown(out int sid, out long qpc) && qpc != 0) foreach (var k in ids.Keys.Where(k => k <= sid).ToArray()) { foreach (int i in ids[k]) show.Add(App.Sec(qpc - posted[i]) * 1000); ids.Remove(k); } };
                new System.Threading.Thread(() => { var r = new Random(5); System.Threading.Thread.Sleep(1500); while (!quit && n < 4000) { posted[n] = App.Now; n++; PostMessage(h, 0x100, (IntPtr)(int)(n / 6 % 2 == 0 ? Keys.Left : Keys.Right), (IntPtr)0x01000001); System.Threading.Thread.Sleep(15 + r.Next(9)); PostMessage(h, 0x101, (IntPtr)(int)((n) / 6 % 2 == 0 ? Keys.Left : Keys.Right), (IntPtr)0xC1000001); System.Threading.Thread.Sleep(15 + r.Next(9)); } }) { IsBackground = true }.Start();
                var end = new System.Windows.Forms.Timer { Interval = sec * 1000 }; end.Tick += (s3, e3) => { end.Stop(); quit = true; string F(System.Collections.Generic.List<double> l) { l.Sort(); return l.Count == 0 ? "-" : $"중앙 {l[l.Count / 2]:0.0} · 95% {l[(int)(l.Count * .95)]:0.0} · 최대 {l[l.Count - 1]:0.0} ({l.Count})"; } File.WriteAllText(a[2], $"키 → 처리 {F(handle)} | 키 → 내보냄 {F(present)} | 키 → 모니터 {F(show)} ms | PC 부하 {SysLoad():0}% | {app.G.PxW}x{app.G.PxH}"); app.Close(); }; SysLoad(); end.Start();
            };
            Application.Run(app); try { Directory.Delete(Kit.DataDir, true); } catch { }
        }

        public static void Bench(string[] a)
        {
            int sec = int.Parse(a[1]); string mode = a.Length > 2 ? a[2] : "Endless", outp = a.Length > 3 ? a[3] : null; Sandbox("dark", "ko"); Kit.Set("music", 3.0); Kit.Set("sfx", 3.0);
            var app = new App { Keep = true, TopMost = true, Quiet = true }; app.Shown += (s, e) =>
            {
                var c = Store.Ready(Config.For((Mode)Enum.Parse(typeof(Mode), mode))); c.Seed = 11; app.Go(new PlayScreen(c, new HomeScreen()) { Auto = new Bot(4, 3) { FourWide = mode == "Four" } });
                var warm = new System.Windows.Forms.Timer { Interval = 1500 }; warm.Tick += (s2, e2) => { warm.Stop(); app.Frames = 0; SysLoad(); int gc0 = GC.CollectionCount(0), gc2 = GC.CollectionCount(2); var cpu0 = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime; var end = new System.Windows.Forms.Timer { Interval = sec * 1000 }; end.Tick += (s3, e3) => { end.Stop(); Report(app, mode, sec, gc0, gc2, cpu0, outp); app.Close(); }; end.Start(); }; warm.Start();
            };
            Application.Run(app); try { Directory.Delete(Kit.DataDir, true); } catch { }
        }
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user); static long _i, _t;
        static double SysLoad() { GetSystemTimes(out long i, out long k, out long u); double r = _t == 0 ? 0 : 100 * (1 - (i - _i) / (double)Math.Max(1, k + u - _t)); _i = i; _t = k + u; return r; }
        static void Report(App app, string mode, int sec, int gc0, int gc2, TimeSpan cpu0, string outp)
        {
            int n = Math.Min(app.Frames, 4096); var t = app.Times.Take(n).OrderBy(v => v).ToArray(); var w = app.Work.Take(n).OrderBy(v => v).ToArray(); var p = System.Diagnostics.Process.GetCurrentProcess(); p.Refresh(); double P(float[] x, double q) => x[(int)Math.Min(x.Length - 1, x.Length * q)];
            double med = P(t, 0.5); int late = t.Count(v => v > med * 1.5); string s = $"{mode}: frames {app.Frames} fps {app.Frames / (double)sec:0.0} | interval ms median {med:0.00} p99 {P(t, 0.99):0.00} p99.9 {P(t, 0.999):0.00} max {t[n - 1]:0.00} late {late}/{n} | cpu work ms median {P(w, 0.5):0.00} p99 {P(w, 0.99):0.00} max {w[n - 1]:0.00} (logic median {P(app.Logic.Take(n).OrderBy(v => v).ToArray(), 0.5):0.00} max {app.Logic.Take(n).Max():0.00}) | present ms max {app.Flip.Take(n).Max():0.00} | cpu {(p.TotalProcessorTime - cpu0).TotalSeconds / sec * 100:0.0}% of one core (whole PC {SysLoad():0}%) | private {p.PrivateMemorySize64 / 1048576.0:0} MB ws {p.WorkingSet64 / 1048576.0:0} MB | screen {app.Cur.GetType().Name} {app.Note()} | gc0 {GC.CollectionCount(0) - gc0} gc2 {GC.CollectionCount(2) - gc2} | audio {(app.Audio.Error ?? app.Audio.LatencyMs.ToString("0.0") + " ms")} | {app.G.Adapter} {app.G.PxW}x{app.G.PxH}";
            if (outp != null) File.WriteAllText(outp, s); else Console.WriteLine(s);
        }
    }
}
