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
            Kit.Meta = new AppMeta { Name = "JustStack", OldNames = new[] { "StackNow" }, Repo = "kgy9948/JustStack", Brand = Color.FromArgb(0xC7, 0x4B, 0x0A), BrandDark = Color.FromArgb(0xEA, 0x6F, 0x2E), DescKo = "결을 이어 녹이는 낙하 블록 퍼즐", DescEn = "A falling-block puzzle about joining grains", NeedsAdmin = false, ExtraThemes = false, Cli = false, UpdateKo = "기록 · 다시 보기 · 설정은 그대로 남습니다. 하던 판은 저장되지 않으니 끝낸 뒤에 업데이트하세요.", UpdateEn = "Your records, replays and settings stay as they are. A game in progress is not saved, so finish it before updating." };
            if (Updater.HandleApplyUpdate(args)) return 0;
            if (args.Length > 0 && args[0] == "--unregister") return 0;
            if (args.Length > 1 && args[0] == "--shot") { Dev.Shot(args); return 0; }
            if (args.Length > 1 && args[0] == "--play") { Dev.Play(args); return 0; }
            if (args.Length > 1 && args[0] == "--cost") { Dev.Cost = args[1]; Dev.Shot(new[] { "--shot", Path.GetDirectoryName(args[1]) }); return 0; }
            if (args.Length > 2 && args[0] == "--netplay") { Dev.NetPlay(args); return 0; }
            if (args.Length > 1 && args[0] == "--lag") { Dev.Lag(args); return 0; }
            if (args.Length > 1 && args[0] == "--shoptest") { Dev.ShopPlay(args[1]); return 0; }
            if (args.Length > 1 && args[0] == "--newtest") { Dev.NewPlay(args[1]); return 0; }
            if (args.Length > 1 && args[0] == "--assisttest") { Dev.AssistPlay(args[1]); return 0; }
            if (args.Length > 1 && args[0] == "--sound") { Dev.Sound(args[1]); return 0; }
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
            string d = Path.Combine(Path.GetTempPath(), "JustStack-dev-" + System.Diagnostics.Process.GetCurrentProcess().Id); Directory.CreateDirectory(d);
            typeof(Kit).GetField("_data", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, d); Audio.Silent = true;   // 시험에서는 소리 장치를 열지 않음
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
            Store.News.Clear();
            for (int i = 0; i <= Catalog.Kinds.Length; i++) { ShopScreen sh = null; Save("shop" + i, sh = new ShopScreen(i), 12, 0, () => sh.Select(3)); } { ShopScreen sh = null; Save("ask", sh = new ShopScreen("bgm"), 12, 0, () => { sh.Select(1); sh.Ask(); }); } { ShopScreen sh = null; Save("mine", sh = new ShopScreen("theme"), 12, 0, () => { ((Dictionary<string, object>)typeof(Store).GetMethod("Sub", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { "owned" }))[Palette.Id] = "x"; sh.Select(Palette.Id); }); } Save("ach", new AchScreen(), 12); Save("toast", new HomeScreen(), 12, 0, () => Store.News.Enqueue(Catalog.Achs[4])); Toast.Clear();
            // 물건마다 실제 판에서: 블록 · 테마 · 배경 · 테두리를 서로 다르게 짝지어 한 장씩
            { var bl = Catalog.Of("block"); var th = Catalog.Of("theme"); int n = Math.Max(bl.Count, th.Count); for (int i = 0; i < n; i++) { if (only != null && !only.Contains("skins")) break; Item At(string kd, int q) { var l = Catalog.Of(kd); return l[q % l.Count]; } app.Skin = Skin.Use(theme != "light", bl[i % bl.Count], th[i % th.Count], At("back", i), At("frame", i), At("ghost", i), At("fx", i), At("num", i), At("drop", i)); var c = Store.Ready(Config.For(Mode.Endless)); c.Seed = 7; var p = new PlayScreen(c, new HomeScreen()); string was = only; only = null; Save("skin-" + i.ToString("00") + "-" + th[i % th.Count].Id, p, 30, 0, () => Scene(p.S.Me, false)); only = was; } app.ApplySkin(); }
            // 어시스트: 추천 자리 · 가리킨 자리 · 처음 설명
            { Kit.Set("assist", true); Opt.Cache(); var c = Store.Ready(Config.For(Mode.Endless)); c.Seed = 7; var p = new PlayScreen(c, new HomeScreen()); Save("assist-intro", p, 6, 0, () => Scene(p.S.Me, false)); Kit.Set("assist.seen", true); p = new PlayScreen(c, new HomeScreen()); int f = 0; Save("assist", p, 30, 0, () => { Scene(p.S.Me, false); }); p = new PlayScreen(c, new HomeScreen()); Save("assist-point", p, 30, 0, () => { Scene(p.S.Me, false); app.G.Grab(() => { app.G.Begin(app.Skin.Bg); app.Paint2(0); }).Dispose(); f++; app.U.Mx = p.V.X + p.V.Cell * 1.5f; app.U.My = p.V.Y - p.V.Cell * 9; }); app.U.Mx = app.U.My = 0; Kit.Set("assist", null); Opt.Cache(); }
            var home = new HomeScreen(); Save("home", home, 40); Save("mode", new ModeScreen(Mode.Endless, SetKind.Full), 12); Save("mode-four", new ModeScreen(Mode.Four, SetKind.Four), 12); Save("mode-versus", new ModeScreen(Mode.Versus, SetKind.Six), 12); Save("lobby", new LobbyScreen(Store.LoadCfg(Mode.Versus, SetKind.Full), home), 12); { var c2 = Store.Ready(Config.For(Mode.Versus)); c2.Foe = 0; Save("two", PlayScreen.Two(c2, home), 30); } Save("puzzles", new PuzzleScreen(SetKind.Six), 12); Save("lessons", new LessonScreen(), 12); Save("records", new RecordScreen(), 12); Save("help", new HelpScreen(), 12); for (int i = 0; i < 5; i++) Save("settings" + i, new SettingsScreen(i), 12); Save("first", new FirstRun(), 12);
            foreach (var m in new[] { Mode.Endless, Mode.Sprint, Mode.Timed, Mode.Four, Mode.Survive, Mode.Versus, Mode.Practice })
            {
                var c = Config.For(m); c.Set = m == Mode.Practice ? SetKind.Six : m == Mode.Sprint ? SetKind.Four : m == Mode.Timed ? SetKind.Five : m == Mode.Survive || m == Mode.Four ? SetKind.Six : SetKind.Full; c = Store.Ready(c); c.Seed = 42; var p = new PlayScreen(c, home) { Auto = new Bot(3, 3) { FourWide = m == Mode.Four, PaceTicks = 60 } }; Save("play-" + m.ToString().ToLowerInvariant(), p, 150, 16, () => { if (m == Mode.Endless) for (int i = 0; i < 6; i++) p.S.Me.Rise((i / 3 * 5 + 3) % 12); });
            }
            { var c = Store.Ready(Config.For(Mode.Endless)); c.Seed = 7; var p = new PlayScreen(c, home); Save("rift", p, 40, 0, () => Scene(p.S.Me, true)); p = new PlayScreen(c, home); Save("bond", p, 30, 0, () => Scene(p.S.Me, false)); p = new PlayScreen(c, home); Save("pause", p, 20, 0, () => p.Back()); }
            Save("lesson", new PlayScreen(Lesson.All[4].Config(4), home), 20); Save("puzzle", new PlayScreen(PuzzleList.All[20].Config(20), home), 20);
            { var s = new Session(Store.Ready(Config.For(Mode.Timed))); var c = Store.Ready(Config.For(Mode.Timed)); c.Seed = 3; c.Seconds = 60; var p = new PlayScreen(c, home); Save("result", p, 80, 0, () => { var b = new Bot(3, 1); var f = typeof(PlayScreen); while (!p.S.Ended) { b.Step(p.S.Me); p.S.Step(); p.S.Me.Events.Clear(); } }); }
            // 1.6: 주문 · 나란히 · 오늘의 판 · 도전장 · 복기
            Save("mode-orders", new ModeScreen(Mode.Orders, SetKind.Full), 12);
            { var c = Store.Ready(Config.For(Mode.Orders)); c.Seed = 12; var p = new PlayScreen(c, home) { Auto = new Bot(4, 3) { PaceTicks = 60 } }; Save("play-orders", p, 150, 30); }
            { Kit.Set("rival", true); Opt.Cache(); var c = Store.Ready(Config.For(Mode.Timed)); var p = new PlayScreen(c, home); var b = new Bot(4, 2) { PaceTicks = 70 }; Save("rival", p, 120, 0, () => { for (int i = 0; i < 240 * 50 && !p.S.Ended; i++) { b.Step(p.S.Me); p.S.Step(); while (p.Rival != null && p.Rival.S.Me.Tick < p.S.Me.Tick && !p.Rival.Ended) p.Rival.Step(); } }); Kit.Set("rival", null); Opt.Cache(); }
            { int day = Daily.Day(DateTime.Now); for (int i = 0; i < 4; i++) { var c = Daily.For(Daily.Day(DateTime.Now.AddDays(-i * 2))); Opt.Speeds(c); var s = new Session(c); var b = new Bot(3, 1) { FourWide = c.Mode == Mode.Four }; while (!s.Ended && s.Me.Tick < 240 * 130) { b.Step(s.Me); s.Step(); s.Me.Events.Clear(); } if (!s.Ended) s.Me.GiveUp(); Store.Finish(s, out _, Daily.Day(DateTime.Now.AddDays(-i * 2))); } Store.News.Clear(); var d = new DailyScreen(); Save("daily", d, 12); d = new DailyScreen(); Save("daily-dare", d, 12, 0, () => d.Paste("JS1-080101-TG3SW0-041JAH-V9HEPW-ZRE620-00SVNG")); d = new DailyScreen(); Save("daily-bad", d, 12, 0, () => d.Paste("hello")); }
            { string file = null; for (int k = 3; k < 40 && file == null; k++) { var c = Store.Ready(Config.For(Mode.Endless)); c.Seed = (ulong)k; var s = new Session(c); var b = new Bot(1, (ulong)k) { PaceTicks = 170, Press = s.Press, Release = s.Release }; while (!s.Ended && s.Me.Tick < 240 * 220) { b.Step(s.Me); s.Step(); s.Me.Events.Clear(); } s.GiveUp(); if (Review.Run(Replay.From(s)).Count(m => !m.Good) < 2) continue; Store.Finish(s, out file); } Store.News.Clear();
              PlayScreen R(int go, bool held = false) { var p = new PlayScreen(Replay.Load(Path.Combine(Store.ReplayDir, file)), home); p.OpenReview(); return p; } var q = R(0); Save("review", q, 400, 0, () => { }); void Ready(PlayScreen p) { for (int i = 0; i < 4000 && p.Found < 0; i++) { app.G.Grab(() => { app.G.Begin(app.Skin.Bg); app.Paint2(0); }).Dispose(); System.Threading.Thread.Sleep(5); } }
              var r1 = R(0); Save("review-spot", r1, 30, 0, () => { Ready(r1); r1.Show(0); }); var r2 = R(0); Save("review-drop", r2, 10, 0, () => { Ready(r2); r2.Show(0); r2.Drop(); for (int i = 0; i < 60; i++) r2.Update(App.Now); }); var r3 = R(0); Save("review-on", r3, 20, 0, () => { Ready(r3); r3.Show(0); r3.ContinueHere(); }); }
            app.Dispose(); try { Directory.Delete(Kit.DataDir, true); } catch { }
        }
        /// <summary>실제 창에 실제 키로 상점에서 사고 · 쓰고 · 저장되는지:  --shoptest 폴더</summary>
        public static void ShopPlay(string dir)
        {
            Directory.CreateDirectory(dir); Sandbox("dark", "ko"); Kit.Set("music", 0.0); Kit.Set("sfx", 0.0); Kit.Set("boot.anim", false); var log = new System.Text.StringBuilder(); var app = new App { Keep = true, Quiet = true }; int bad = 0; void Ok(bool c, string n) { if (!c) bad++; log.AppendLine((c ? "ok   " : "FAIL ") + n); }
            async System.Threading.Tasks.Task Wait(int ms) { await System.Threading.Tasks.Task.Delay(ms); }
            async System.Threading.Tasks.Task Hit(string id) { app.U.ResetFocus(id); app.U.KeyMode = true; await Wait(60); PostMessage(app.Handle, 0x100, (IntPtr)(int)Keys.Return, (IntPtr)1); await Wait(20); PostMessage(app.Handle, 0x101, (IntPtr)(int)Keys.Return, (IntPtr)0xC0000001); await Wait(120); }
            app.Shown += async (s, e) =>
            {
                try
                {
                    await Wait(400); await Hit("b1"); Ok(app.Cur is ShopScreen, "홈 → 상점"); Ok(Store.Coins == 300, "처음 코인 " + Store.Coins);
                    await Hit("iblock.neon"); await Hit("act"); Ok(!Store.Owned(Catalog.Get("block.neon")) && Store.Coins == 300, "모자라면 안 사짐");
                    await Hit("iblock.jelly"); await Hit("act"); Ok(Store.Coins == 300 && !Store.Owned(Catalog.Get("block.jelly")), "사기 전에 물어봄"); await Hit("no"); Ok(Store.Coins == 300, "취소"); await Hit("act"); await Wait(350); await Hit("yes"); Ok(Store.Owned(Catalog.Get("block.jelly")) && Store.Coins == 30, "젤리 사기 (첫 쇼핑 보상 30) " + Store.Coins); Ok(app.Skin.Style == 1, "산 블록이 바로 쓰임"); await Hit("act"); Ok(Store.Coins == 30, "다시 눌러도 또 사지 않음");
                    await Hit("iblock.gold"); await Hit("act"); Ok(Shop.Use("block").Id == "block.jelly", "도전과제 물건은 못 삼");
                    for (int i = 0; i < 20; i++) Store.MarkDone("puzzle", i); int lvc = 0; for (int i = 2; i <= Store.PaidLevel; i++) lvc += Catalog.LevelCoins(i); Ok(Store.PaidLevel == Catalog.LevelOf(800) && Store.Coins == 30 + 20 * 15 + 50 + 250 + lvc, "퍼즐 20개 + 레벨 " + Store.PaidLevel + " 코인 " + Store.Coins); int c0 = Store.Coins; Store.MarkDone("puzzle", 0); Ok(Store.Coins == c0, "같은 퍼즐은 한 번만");
                    await Hit("shop4"); await Hit("ibgm.lofi"); Ok(app.Audio.MusicOn && app.Audio.Song == Shop.Song(Catalog.Get("bgm.lofi")), "사기 전 미리 듣기"); await Hit("act"); await Wait(350); await Hit("yes"); Ok(Shop.Use("bgm").Id == "bgm.lofi", "음악 바꾸기");
                    await Hit("shop5"); await Hit("isfx.soft"); await Hit("act"); await Wait(350); await Hit("yes"); Ok(Shop.Use("sfx").Id == "sfx.soft" && app.Audio.Pack == Shop.Pack(Catalog.Get("sfx.soft")), "효과음 바꾸기"); await Hit("isfx.glass"); await Hit("back"); Ok(app.Cur is HomeScreen && !app.Audio.MusicOn && app.Audio.Pack == Shop.Pack(Catalog.Get("sfx.soft")), "나가면 미리 듣기가 끝나고 고른 소리로");
                    app.Go(new SettingsScreen(3)); await Wait(100); await Hit("pk.bgm"); Ok(Shop.Use("bgm").Id == "bgm.grain", "설정에서 음악 넘기기 " + Shop.Use("bgm").Id);
                    int c = Store.Coins; Store.Wipe(); Ok(Store.Coins == c && Store.Owned(Catalog.Get("block.jelly")) && Store.Stat("puzzle") == 0, "기록을 지워도 산 것은 남음"); Store.MarkDone("puzzle", 3); Ok(Store.Coins == c, "지운 뒤 같은 퍼즐로 코인을 또 받지 않음");
                    typeof(Store).GetField("_d", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null); Ok(Store.Coins == c && Store.Owned(Catalog.Get("sfx.soft")) && Store.AchDone("puz2"), "파일에서 다시 읽어도 같음"); Store.CheckNow(); Ok(Store.Coins == c, "다시 켜도 보상을 또 주지 않음"); Ok(app.Skin.Style == 1 && Shop.Use("block").Id == "block.jelly", "고른 블록 유지");
                    // 깨진 저장 데이터
                    string rec = Path.Combine(Kit.DataDir, "records.json"); void Load(string t) { File.WriteAllText(rec, t); typeof(Store).GetField("_d", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null); }
                    foreach (var t in new[] { "", "{ 깨짐", "[]", "null", "{\"shop\":5,\"owned\":[1],\"ach\":\"x\",\"total\":null,\"best\":{\"Endless|w12\":3}}", "{\"shop\":{\"coins\":\"abc\",\"level\":\"z\",\"xp\":-5}}" }) { Load(t); Store.CheckNow(); Ok(Store.Coins == 300 && Shop.Use("block").Id == "block.grain" && Store.PaidLevel == 1, "깨진 기록 → 처음 값: " + t); app.ApplySkin(); app.Go(new AchScreen()); await Wait(60); app.Go(new ShopScreen()); await Wait(60); }
                    Load("{\"shop\":{\"coins\":-50},\"owned\":{\"block.nope\":true}}"); Ok(Store.Coins == 0 && Store.Stat("owned") == 0, "음수 코인 · 모르는 물건"); Kit.Set("use.block", "block.nope"); Kit.Set("use.bgm", 7.0); app.ApplySkin(); app.ApplySound(); Ok(Shop.Use("block").Id == "block.grain" && Shop.Use("bgm").Id == "bgm.grain", "모르는 값 → 처음 것");
                    // 예전 사용자의 기록 (상점 항목 없음)
                    Load("{\"total\":{\"plays\":60,\"lines\":1200,\"melted\":300,\"ticks\":2000000,\"pieces\":4000}}"); Store.CheckNow(); Ok(Store.AchDone("line2") && Store.AchDone("play2") && !Store.AchDone("play3") && Store.PaidLevel > 5, "예전 기록을 인정: 레벨 " + Store.PaidLevel + ", 도전과제 " + Store.AchCount + ", 코인 " + Store.Coins); Ok(Store.Total("plays") == 60, "예전 통계 유지");
                    // 마우스만으로: 홈 → 상점 → 탭 → 사기 → 설정에서 넘기기 → 도전과제
                    async System.Threading.Tasks.Task Click(string id, float dx = 0) { if (!app.U.At(id, out float mx, out float my)) { Ok(false, "마우스로 누를 곳이 없음 " + id); return; } var at = (IntPtr)((int)((mx + dx) * app.G.S) & 0xFFFF | (int)(my * app.G.S) << 16); PostMessage(app.Handle, 0x200, IntPtr.Zero, at); await Wait(40); PostMessage(app.Handle, 0x201, (IntPtr)1, at); await Wait(50); PostMessage(app.Handle, 0x202, IntPtr.Zero, at); await Wait(120); }
                    Load("{\"shop\":{\"coins\":1000}}"); app.Go(new HomeScreen()); await Wait(150); await Click("b1"); Ok(app.Cur is ShopScreen, "마우스: 상점 열기"); await Click("shop6"); await Click("ighost.corner"); await Click("act"); Ok(Store.Coins == 1000, "마우스: 사기 전에 물어봄"); await Wait(350); await Click("yes"); Ok(Shop.Use("ghost").Id == "ghost.corner" && app.Skin.Ghost == 3 && Store.Coins == 730, "마우스: 고스트 사기 " + Store.Coins);
                    await Click("back"); await Click("b5"); Ok(app.Cur is SettingsScreen, "마우스: 설정 열기"); await Click("st2"); float sw = Math.Min(820, app.G.W - 112), vw = Math.Min(250, sw * 0.45f); await Click("pk.ghost", sw / 2 - 23); Ok(Shop.Use("ghost").Id == "ghost.base", "마우스: 오른쪽 단추로 넘기기"); await Click("pk.ghost", sw / 2 - 6 - vw + 17); Ok(Shop.Use("ghost").Id == "ghost.corner", "마우스: 왼쪽 단추로 넘기기");
                    await Click("back"); await Click("b1"); await Click("shop11"); Load("{\"shop\":{\"coins\":5000}}"); var st = Catalog.Sets[3]; int sp = st.Price(Store.Owned), sc = Store.Coins; await Click("s3"); await Click("act"); Ok(Store.Coins == sc, "마우스: 묶음도 사기 전에 물어봄"); await Wait(350); await Click("yes"); Ok(st.Items.All(q => Store.Owned(q) && Shop.Use(q.Kind) == q) && Store.Coins >= sc - sp && app.Skin.Num == 2 && app.Skin.Frame == 7, "마우스: 묶음 사서 한꺼번에 쓰기 " + sp + " → " + Store.Coins);
                    foreach (var k in Catalog.Kinds) { await Click("shop" + Array.IndexOf(Catalog.Kinds, k)); } Load("{\"shop\":{\"coins\":5000},\"owned\":{\"theme.mine\":\"x\"}}"); app.Go(new ShopScreen("theme")); await Wait(100); ((ShopScreen)app.Cur).Select("theme.mine"); await Wait(60); await Click("act"); var c0k = app.Skin.Accent; await Click("phue", 30); Ok(Shop.Use("theme").Id == Palette.Id && (app.Skin.Accent.R != c0k.R || app.Skin.Accent.B != c0k.B), "나만의 색: 막대를 누르면 바로 바뀜"); Kit.Set("use.theme", null); app.ApplySkin();
                    // 화면을 그리기 전에 몰아서 온 클릭도 하나씩 다 받음 · 한 번에 바뀜
                    app.Go(new ModeScreen(Mode.Versus, SetKind.Full)); await Wait(120); void Fast(string id, int n) { app.U.At(id, out float mx, out float my); var at = (IntPtr)((int)(mx * app.G.S) & 0xFFFF | (int)(my * app.G.S) << 16); PostMessage(app.Handle, 0x200, IntPtr.Zero, at); for (int i = 0; i < n; i++) { PostMessage(app.Handle, 0x201, (IntPtr)1, at); PostMessage(app.Handle, 0x202, IntPtr.Zero, at); } }
                    foreach (int n in new[] { 1, 2, 3, 2, 1 }) { bool b0 = Store.LoadCfg(Mode.Versus, SetKind.Full).Mirror; Fast("mirror", n); await Wait(120); bool b1 = Store.LoadCfg(Mode.Versus, SetKind.Full).Mirror; Ok(b1 == (n % 2 == 1 ? !b0 : b0), "빠른 클릭 " + n + "번"); }
                    app.Go(new RecordScreen()); await Wait(100); await Click("rt2"); Fast("wipe", 1); await Wait(80); Ok(app.U.At("keep", out _, out _), "기록 지우기: 한 번 누르면 확인이 보임"); app.Go(new HomeScreen()); await Wait(100);
                    await Click("b2"); Ok(app.Cur is AchScreen, "마우스: 도전과제 열기"); await Click("ag3"); await Click("back"); Ok(app.Cur is HomeScreen, "마우스: 돌아가기");
                }
                catch (Exception x) { bad++; log.AppendLine("EXCEPTION " + x); }
                log.AppendLine("실패 " + bad); File.WriteAllText(Path.Combine(dir, "shop.txt"), log.ToString()); app.Close();
            };
            Application.Run(app); try { Directory.Delete(Kit.DataDir, true); } catch { }
        }
        /// <summary>1.6 의 새 것을 실제 창에서 실제 키로: 주문 · 나란히 · 오늘의 판 · 도전장 · 복기 · 이어 두기 · 잘못 내리기 막기:  --newtest 폴더</summary>
        public static void NewPlay(string dir)
        {
            Directory.CreateDirectory(dir); Sandbox("light", "ko"); Kit.Set("music", 0.0); Kit.Set("sfx", 0.0); Kit.Set("boot.anim", false); string clip = null; Clip.Read = () => clip; Clip.Write = t => { clip = t; return true; }; var log = new System.Text.StringBuilder(); var app = new App { Keep = true, Quiet = true }; int bad = 0; void Ok(bool c, string n) { if (!c) bad++; log.AppendLine((c ? "ok   " : "FAIL ") + n); }
            async System.Threading.Tasks.Task Wait(int ms) { await System.Threading.Tasks.Task.Delay(ms); }
            async System.Threading.Tasks.Task Hit(string id) { app.U.ResetFocus(id); app.U.KeyMode = true; await Wait(60); await Tap(Keys.Return); await Wait(120); }
            async System.Threading.Tasks.Task Tap(Keys k) { PostMessage(app.Handle, 0x100, (IntPtr)(int)k, (IntPtr)1); await Wait(14); PostMessage(app.Handle, 0x101, (IntPtr)(int)k, (IntPtr)0xC0000001); await Wait(10); }
            async System.Threading.Tasks.Task Bash(PlayScreen p, int seed, int smart = 40) { var r = new Random(seed); var bt = new Bot(3, 1) { PaceTicks = 24, FourWide = p.S.Cfg.Mode == Mode.Four, Press = p.S.Press, Release = p.S.Release }; for (int i = 0; i < 20000 && p.S.Me.Pieces < smart && !p.S.Ended; i++) { bt.Step(p.S.Me); await Wait(1); } while (!p.S.Ended) { for (int j = r.Next(9); j > 0; j--) await Tap(r.Next(2) == 0 ? Keys.Left : Keys.Right); await Tap(Keys.Space); } for (int i = 0; i < 40 && !p.Ended; i++) await Wait(50); await Wait(1100); }
            void Shot(string n) { using (var b = app.G.Grab(() => { app.G.Begin(app.Skin.Bg); app.Paint2(0); })) b.Save(Path.Combine(dir, n + ".png"), System.Drawing.Imaging.ImageFormat.Png); }
            app.Shown += async (s, e) =>
            {
                try
                {
                    await Wait(400); await Hit("m5"); Ok(app.Cur is ModeScreen, "홈 → 주문"); await Hit("rival"); Ok(Opt.cRival, "나란히 켜기"); await Hit("start"); var p = app.Cur as PlayScreen; Ok(p != null && p.S.Me.Orders != null && p.Rival == null, "주문 시작 (아직 최고 기록 없음)"); await Wait(1700); await Bash(p, 1); Ok(Store.Top("Orders|w12").Count == 1 && p.File != null, "주문 기록 " + p.S.Me.Score + "점"); Shot("orders-end");
                    await Hit("dare"); var t = Ticket.Read(clip); Ok(t != null && t.Value == p.S.Me.Score && t.Cfg.Seed == p.S.Start.Seed && t.Cfg.Mode == Mode.Orders, "도전장 복사: " + clip?.Replace("\r\n", " / ")); ulong seed = p.S.Start.Seed; long first = p.S.Me.Score;
                    await Hit("again"); p = app.Cur as PlayScreen; Ok(p.Rival != null && p.S.Start.Seed != seed, "다시 하기: 최고 기록과 나란히, 새 조각 차례"); await Wait(1700); await Tap(Keys.Space); await Wait(1500); Ok(p.Rival.S.Me.Tick == p.S.Me.Tick && p.Rival.S.Me.Tick > 300, "나란히 같은 시각 " + p.Rival.S.Me.Tick + " · " + p.S.Me.Tick); Shot("rival"); await Bash(p, 2); await Hit("quit"); await Hit("back");
                    await Hit("daily"); Ok(app.Cur is DailyScreen, "홈 → 오늘의 판"); int day = Daily.Day(DateTime.Now); var plays = Store.Total("plays"); await Hit("start"); p = app.Cur as PlayScreen; var want = Daily.For(day); Ok(p.S.Start.Seed == want.Seed && p.S.Cfg.Key() == want.Key(), "오늘의 규칙 " + want.Key()); await Wait(1700); await Bash(p, 3); Ok(Store.Day(day, false)?.Tries == 1 && Store.Top(want.Key()).Count == 0, "오늘의 판은 따로 남음"); await Hit("again"); Ok(((PlayScreen)app.Cur).S.Start.Seed == want.Seed, "다시 해도 같은 조각"); await Wait(1700); await Bash((PlayScreen)app.Cur, 4); Ok(Store.Day(day, false).Tries == 2, "두 번째"); Shot("daily-end"); await Hit("quit"); Ok(app.Cur is DailyScreen, "돌아오기");
                    await Hit("paste"); Shot("dare"); await Hit("dare"); p = app.Cur as PlayScreen; Ok(p != null && p.S.Start.Seed == seed, "도전장과 같은 조각 차례"); await Wait(1700); int before = Store.Top("Orders|w12").Count; await Bash(p, 1); Ok(Store.Top("Orders|w12").Count == before, "도전장은 기록에 넣지 않음"); Shot("dare-end"); await Hit("quit"); clip = "안녕"; await Hit("paste"); Shot("dare-bad"); Ok(app.Cur is DailyScreen, "도전장이 아닌 글");
                    // 복기: 이어 둘 수 있는 판을 하나 만들어 둠
                    string file = null; for (int k = 3; k < 60 && file == null; k++) { var c = Store.Ready(Config.For(Mode.Endless)); c.Seed = (ulong)k; var q = new Session(c); var b = new Bot(2, 2) { PaceTicks = 60, Press = q.Press, Release = q.Release }; while (!q.Ended && q.Me.Tick < 240 * 150) { b.Step(q.Me); q.Step(); q.Me.Events.Clear(); } q.GiveUp(); if (Review.Run(Replay.From(q)).Count(m => !m.Good && m.To != null) >= 2) Store.Finish(q, out file); }
                    Ok(file != null, "아쉬운 수가 있는 판"); PlayScreen.Watch(file, new HomeScreen(), true); p = (PlayScreen)app.Cur; for (int i = 0; i < 400 && p.Found < 0; i++) await Wait(25); Ok(p.Found >= 2, "복기 끝 " + p.Found); await Hit("mo0"); Ok(p.Viewed != null, "그 순간으로"); Shot("spot"); int rem = p.Viewed.Removed; await Hit("drop"); await Wait(900); Ok(p.Viewed.Removed - rem >= 18, "놓아 보기: " + (p.Viewed.Removed - rem) + "칸"); Shot("dropped"); double np = Store.Total("plays"); await Hit("cont"); var on = app.Cur as PlayScreen; Ok(on != null && on != p && !on.Replaying && on.S.Me.Pieces > 0 && on.S.Cfg.Mode == Mode.Practice, "이어 두기 (조각 " + on?.S.Me.Pieces + "개부터)"); int n0 = on.S.Me.Pieces; await Tap(Keys.Space); await Wait(300); Ok(on.S.Me.Pieces == n0 + 1, "한 수 둠"); await Tap(Input.Key[Input.Undo, 0]); await Wait(60); Ok(on.S.Me.Pieces == n0, "되돌리기"); Shot("continued"); await Tap(Keys.Escape); await Wait(200); if (app.Cur == on) await Hit("quit"); Ok(app.Cur == p && Store.Total("plays") == np, "다시 보기로 돌아옴, 기록은 그대로"); await Tap(Keys.Space); int k0 = p.S.Me.Tick; await Wait(600); Ok(p.Viewed == null && p.S.Me.Tick > k0, "이어서 재생"); await Tap(Keys.Escape);
                    // 잘못 내리기 막기: 저절로 굳은 바로 뒤의 내리기만 막힘
                    Kit.Set("rival", null); Opt.Cache(); var g = Store.Ready(Config.For(Mode.Endless)); app.Go(p = new PlayScreen(g, new HomeScreen())); p.SkipCount(); int guard = 0, tries = 0; for (int i = 0; i < 3; i++) { int was = p.S.Me.Pieces; p.S.Me.Y = p.S.Me.GhostY(); for (int j = 0; j < 3000 && p.S.Me.Pieces == was; j++) await Wait(1); tries++; PostMessage(app.Handle, 0x100, (IntPtr)(int)Keys.Space, (IntPtr)1); await Wait(30); PostMessage(app.Handle, 0x101, (IntPtr)(int)Keys.Space, (IntPtr)0xC0000001); await Wait(20); if (p.S.Me.Pieces == was + 1) guard++; await Wait(200); } Ok(guard >= 2, "저절로 굳은 직후의 내리기를 막음 " + guard + "/" + tries); int c0 = p.S.Me.Pieces; for (int i = 0; i < 6; i++) await Tap(Keys.Space); await Wait(50); Ok(p.S.Me.Pieces == c0 + 6, "이어서 빠르게 내리는 것은 그대로 " + (p.S.Me.Pieces - c0));
                }
                catch (Exception x) { bad++; log.AppendLine("FAIL " + x); }
                log.AppendLine(bad == 0 ? "통과" : "실패 " + bad); File.WriteAllText(Path.Combine(dir, "log.txt"), log.ToString()); app.Close();
            };
            Application.Run(app); try { Directory.Delete(Kit.DataDir, true); } catch { }
        }
        /// <summary>실제 창에서 마우스만으로 어시스트 판을 처음부터 끝까지:  --assisttest 폴더</summary>
        public static void AssistPlay(string dir)
        {
            Directory.CreateDirectory(dir); Sandbox("dark", "ko"); Kit.Set("boot.anim", false); var log = new System.Text.StringBuilder(); var app = new App { Keep = true, Quiet = true }; int bad = 0; void Ok(bool c, string n) { if (!c) bad++; log.AppendLine((c ? "ok   " : "FAIL ") + n); }
            async System.Threading.Tasks.Task Wait(int ms) { await System.Threading.Tasks.Task.Delay(ms); } IntPtr Pt(float x, float y) => (IntPtr)((int)(x * app.G.S) & 0xFFFF | (int)(y * app.G.S) << 16); void To(float x, float y) => PostMessage(app.Handle, 0x200, IntPtr.Zero, Pt(x, y));
            void Btn(uint m, float x, float y) { PostMessage(app.Handle, m, (IntPtr)1, Pt(x, y)); PostMessage(app.Handle, m + 1, IntPtr.Zero, Pt(x, y)); } async System.Threading.Tasks.Task Click(string id) { if (!app.U.At(id, out float x, out float y)) { Ok(false, "누를 곳이 없음 " + id); return; } To(x, y); await Wait(40); Btn(0x201, x, y); await Wait(130); }
            void Shot(string n) { using (var b = app.G.Grab(() => { app.G.Begin(app.Skin.Bg); app.Paint2(0); })) b.Save(Path.Combine(dir, n + ".png"), System.Drawing.Imaging.ImageFormat.Png); }
            app.Shown += async (s, e) =>
            {
                try
                {
                    await Wait(400); int games = 0; foreach (var fam in new[] { "f0", "f1", "f2", "f3" })
                    {
                        if (games > 0) app.Go(new HomeScreen()); await Wait(120); await Click(fam); await Click("m0"); Ok(app.Cur is ModeScreen, "모드 화면"); if (games++ == 0) { await Click("assist"); Ok(Opt.cAssist, "어시스트 켜기"); Shot("mode"); } await Click("start"); var p = app.Cur as PlayScreen; Ok(p != null && p.Aid, "판 열기"); if (games == 1) { await Wait(100); Shot("intro"); await Click("asok"); } await Wait(1700); var g = p.S; var r = new Random(games); int clicks = 0, wrong = 0; string want = null; g.OnInput = k => { if (k.Code == ((int)Act.Hard | 0x80)) { var m = g.Me; string got = string.Join(",", Spec.Cells[m.Cur.Shape][m.R].Select(q => m.At(m.X + q.X, m.GhostY() + q.Y)).OrderBy(v => v)); if (got != want) { wrong++; log.AppendLine($"  놓인 곳 {got} ≠ 보인 곳 {want}"); } } };
                        for (int i = 0; i < 34 && !g.Ended; i++)
                        {
                            float x = p.V.X + p.V.Cell * (0.5f + (i * 5 + r.Next(3)) % g.Me.W), y = p.V.Y - p.V.Cell * (2 + r.Next(8)); To(x, y); await Wait(45); for (int w = 0; w < 80 && p.Picked == null && !g.Ended; w++) await Wait(10); if (g.Ended) break; if (p.Picked == null) { Ok(false, "가리켰는데 자리가 안 보임 " + i); continue; } if (i % 5 == 3) { var was = p.Picked; PostMessage(app.Handle, 0x20A, (IntPtr)(-120 << 16), Pt(x, y)); await Wait(40); Ok(p.Picked != null && !p.Picked.Same(was), "휠: 다른 자리"); } if (i == 6) { bool f0 = g.Me.Slots[0].Full; Btn(0x204, x, y); await Wait(60); Ok(g.Me.Slots[0].Full && !f0, "오른쪽 단추: 홀드"); } if (i == 9) { int r0 = g.Me.R; Btn(0x207, x, y); await Wait(60); if (g.Me.Cur.Shape != 11) Ok(g.Me.R != r0, "가운데 단추: 돌리기"); } if (i == 12) Shot("play-" + fam); if (p.Picked == null) continue;
                            int n = g.Me.Pieces; want = string.Join(",", p.Picked.Cells); Btn(0x201, x, y); clicks++; for (int w = 0; w < 80 && g.Me.Pieces == n && !g.Ended; w++) await Wait(8); if (g.Me.Pieces != n + 1) Ok(false, $"클릭 {i}: 조각 {n} → {g.Me.Pieces}");
                        }
                        Ok(wrong == 0 && clicks > 12, $"{fam}: 클릭 {clicks}번, 보인 곳과 다른 곳 {wrong}"); g.OnInput = null; if (!g.Ended) g.GiveUp(); await Wait(1300); Shot("end-" + fam); string key = g.Cfg.Key(); Ok(key.EndsWith("-assist") && (Store.Best(key) != null || g.Me.Score == 0) && Store.Best(key.Replace("-assist", "")) == null, "기록은 따로 " + key); Ok(p.File != null && new Player(Replay.Load(Path.Combine(Store.ReplayDir, p.File))).Matches, "다시 보기가 똑같음");
                    }
                    app.Go(new RecordScreen()); await Wait(150); Shot("records");
                }
                catch (Exception x) { bad++; log.AppendLine("EXCEPTION " + x); }
                log.AppendLine("실패 " + bad); File.WriteAllText(Path.Combine(dir, "assist.txt"), log.ToString()); app.Close();
            };
            Application.Run(app); try { Directory.Delete(Kit.DataDir, true); } catch { }
        }
        /// <summary>모든 음악 · 효과음을 만들어 파일로 남기고 크기를 잼 (소리는 내지 않음):  --sound 폴더</summary>
        public static void Sound(string dir)
        {
            Directory.CreateDirectory(dir); Shop.Init(); var log = new System.Text.StringBuilder();
            void Out(string n, float[] o) { double sq = 0, pk = 0; foreach (var v in o) { sq += v * v; pk = Math.Max(pk, Math.Abs(v)); } lock (log) log.AppendLine($"{n,-14} rms {20 * Math.Log10(Math.Sqrt(sq / o.Length) + 1e-9):0.0} dB  peak {pk:0.00}"); using (var w = new BinaryWriter(File.Create(Path.Combine(dir, n + ".wav")))) { w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + o.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(48000); w.Write(192000); w.Write((short)4); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(o.Length * 2); foreach (var v in o) w.Write((short)(v * 32000)); } }
            System.Threading.Tasks.Parallel.ForEach(Catalog.Items.Where(i => i.Kind == "bgm"), i => Out(i.Id, new Audio { Music = 1, MusicOn = true, Tension = 0.2f, Song = Shop.Song(i) }.Render(40)));
            System.Threading.Tasks.Parallel.ForEach(Catalog.Items.Where(i => i.Kind == "sfx"), i => { var a = new Audio { Sfx = 0.8f, Pack = Shop.Pack(i) }; var all = new List<float>(); foreach (var s in new[] { Snd.Move, Snd.Rotate, Snd.Hold, Snd.Drop, Snd.Clear, Snd.Melt, Snd.Echo, Snd.Level, Snd.Win }) { a.Play(s, 2); all.AddRange(a.Render(s >= Snd.Clear ? 1.2 : 0.35)); } Out(i.Id, all.ToArray()); });
            File.WriteAllText(Path.Combine(dir, "levels.txt"), string.Join("\n", log.ToString().Split('\n').OrderBy(x => x)));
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
            int sec = int.Parse(a[1]); Sandbox("dark", "ko"); Kit.Set("music", 0.0); Kit.Set("sfx", 0.0); Kit.Set("boot.anim", false); Kit.Set("win.w", 900.0); Kit.Set("win.h", 600.0); var app = new App { Keep = true, Quiet = true, TopMost = true, Text = "JustStack 지연 재기" };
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
