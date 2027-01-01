// 메뉴: 첫 화면 · 모드와 규칙 섞기 · 퍼즐 · 배우기 · 기록과 다시 보기 · 도움말 · 처음 설정
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NowKit;
using StackNow.Core;
using C4 = SharpDX.Mathematics.Interop.RawColor4;

namespace StackNow
{
    public static class Menu
    {
        public static readonly Mode[] Modes = { Mode.Endless, Mode.Sprint, Mode.Timed, Mode.Four, Mode.Survive, Mode.Orders, Mode.Versus, Mode.Puzzle, Mode.Practice };
        // 고정 모드: 어떤 조각으로 할지. 아래 여덟 모드가 묶음마다 따로 있고 기록 · 규칙도 따로 남음
        public static readonly SetKind[] Fams = { SetKind.Full, SetKind.Four, SetKind.Five, SetKind.Six }; public static readonly string[] FamSub = { "2 · 3 · 4 · 5칸 조각", "4칸 조각만", "5칸 조각만 (펜토미노)", "2 · 3 · 4 · 5 · 6칸 조각" }; public static readonly int[] FamIcon = { 8, 12, 22, 66 };
        public static SetKind FamOf(SetKind s) => s == SetKind.Zig ? SetKind.Four : s == SetKind.Small || s == SetKind.Big ? SetKind.Full : s;
        public static string FamName(SetKind s) { switch (FamOf(s)) { case SetKind.Four: return "Ttacks"; case SetKind.Five: return "Ptacks"; case SetKind.Six: return "Htacks"; default: return "Stacks"; } }
        /// <summary>마지막에 고른 묶음</summary>
        public static SetKind Fam { get => Fams[Math.Max(0, Math.Min(3, (int)Kit.GetNum("family", 0)))]; set => Kit.Set("family", (double)Array.IndexOf(Fams, value)); }
        public static string Title(Config c) => c.Mode == Mode.Lesson ? I18n.T("배우기") : c.Mode == Mode.Quad || c.Mode == Mode.Penta ? I18n.T(PlayScreen.ModeName(c)) : FamName(c.Set) + " · " + I18n.T(PlayScreen.ModeName(c));
        public static string Desc(Mode m)
        {
            switch (m)
            {
                case Mode.Endless: return "점점 빨라지는 판에서 막힐 때까지"; case Mode.Sprint: return "정한 줄 수를 가장 빨리"; case Mode.Timed: return "정한 시간 안에 가장 높은 점수"; case Mode.Four: return "네 칸 너비에서 끊지 않고 이어 지우기"; case Mode.Survive: return "아래에서 줄이 올라오는 판에서 오래"; case Mode.Versus: return "사람 또는 컴퓨터와 줄을 주고받기"; case Mode.Orders: return "결로 하는 부탁을 정한 조각 안에"; case Mode.Quad: return "네 칸짜리 일곱 가지, 또는 S · L 모양만"; case Mode.Penta: return "펜토미노 열여덟 가지로 두는 어려운 판";
                case Mode.Puzzle: return "정해진 조각으로 판 비우기"; default: return "되돌리기 · 조각 고르기 · 시간 없음";
            }
        }
        /// <summary>기본과 다른 규칙만 글로</summary>
        public static string VariantText(Config c)
        {
            var l = new List<string>(); if (c.Mode != Mode.Four && c.Width != 12 && c.Mode != Mode.Puzzle) l.Add(I18n.F("너비 {0}칸", c.Width)); if (c.Gravity == GravityKind.Slow) l.Add("느린 낙하"); if (c.Gravity == GravityKind.Fast) l.Add("빠른 낙하"); if (c.Gravity == GravityKind.Instant) l.Add("바로 바닥"); if (c.Mirror) l.Add("거울"); if (c.Fade) l.Add("안 보이는 판"); if (c.Flow) l.Add("흘러내림"); if (c.NoHold) l.Add("홀드 없음"); if (c.Assist) l.Add("어시스트"); if (c.Set == SetKind.Small) l.Add("작은 조각"); if (c.Set == SetKind.Big) l.Add("큰 조각");  if (c.Set == SetKind.Zig) l.Add("S · L 모양만");
            if (c.Mode != Mode.Four && c.Mode != Mode.Puzzle && c.Mode != Mode.Lesson) { if (!c.GrainOn) l.Add("결 규칙 없음"); else if (!c.Rift && c.Mode != Mode.Practice) l.Add("갈라짐 없음"); } return string.Join(" · ", l.Select(I18n.T));
        }
    }

    public sealed class HomeScreen : Screen
    {
        Session _demo; BoardView _v; Bot _bot; double _acc; float _over;
        void NewDemo() { var c = Config.For(Mode.Endless); c.Set = Menu.Fam; c.Seed = (ulong)Environment.TickCount; _demo = new Session(c) { Recording = false }; for (int i = 0; i < 4; i++) _demo.Me.Rise((i / 2 * 5 + 2) % 12); _bot = new Bot(4, c.Seed) { PaceTicks = 230 }; if (_v == null) _v = new BoardView(_demo.Me) { Mute = true }; else _v.SetGame(_demo.Me); _over = 0; }
        public override void Enter() { NewDemo(); }
        public override void Draw(float dt)
        {
            // 오른쪽: 스스로 두는 판
            _acc += dt * 240; while (_acc >= 1) { _acc--; _bot.Step(_demo.Me); _demo.Step(); } if (_demo.Ended) { _over += dt; if (_over > 2) NewDemo(); }
            float pw = Math.Min(620, W * 0.52f), px = 56; _v.Place(G, px + pw + (W - px - pw) / 2, H - 60, Math.Min((H - 130) / 23.5f, (W - px - pw - 90) / 12)); A.Tiles.Prepare(G, K, (int)Math.Round(_v.Cell * G.S), Opt.cPatterns); _v.Events(A); _v.Draw(A, dt);
            // 칭호 · 레벨
            { var ti = Shop.Use("title"); string tn = T(ti.Name), lv = I18n.F("레벨 {0}", Store.PaidLevel); float tw = Math.Min(230, Math.Max(G.Measure(tn, 15, 700), G.Measure(lv, 12.5f))), tx = px + pw - tw; Deco.Badge(G, K, ti, tx - 26, 62, 17); G.TextFit(tn, tx, 54, 15, tw + 1, K.Text, Al.Left, 700); G.TextFit(lv, tx, 73, 12.5f, tw + 1, K.Sub); }
            Logo(px, 62, 1); G.Text(T("결을 이어 녹이는 낙하 블록 퍼즐"), px + 2, 104, 14.5f, K.Sub);
            // 고정 모드 넷 → 그 안의 모드 여덟
            float y = 128, fw = (pw - 24) / 4; A.Tiles2.Prepare(G, K, (int)Math.Round(9 * G.S), Opt.cPatterns);
            for (int i = 0; i < 4; i++)
            {
                float fx = px + i * (fw + 8); bool on = Menu.Fams[i] == Menu.Fam; if (U.Card("f" + i, fx, y, fw, 92, out _, on) && !on) { Menu.Fam = Menu.Fams[i]; NewDemo(); A.Audio.Play(Snd.Hold); }
                if (on) G.Round(fx + 1, y + 1, fw - 2, 90, 11, Gfx.A(K.Accent, 0.13f)); A.Tiles2.Piece(G, new Piece(Menu.FamIcon[i], (Grain)(i == 3 ? 4 : i + 1)), fx + fw / 2, y + 24, 9); G.TextFit(Menu.FamName(Menu.Fams[i]), fx + fw / 2, y + 54, 18, fw - 14, on ? K.Accent : K.Text, Al.Center, 800); G.TextFit(T(Menu.FamSub[i]), fx + fw / 2, y + 75, 11.5f, fw - 12, K.Sub, Al.Center);
            }
            y += 108; float cw = (pw - 14) / 2, ch = Math.Min(78, (H - y - 150) / 5 - 10);
            for (int i = 0; i < Menu.Modes.Length; i++)
            {
                var m = Menu.Modes[i]; float cx = px + i % 2 * (cw + 14), cy = y + i / 2 * (ch + 10); bool hit = U.Card("m" + i, cx, cy, cw, ch, out _);
                A.Tiles2.Prepare(G, K, (int)Math.Round(12 * G.S), Opt.cPatterns); A.Tiles2.Piece(G, new Piece(new[] { 5, 3, 8, 4, 11, 9, 6, 10, 2 }[i], (Grain)(1 + i % 3)), cx + 34, cy + ch / 2, 12, 1, i == 1 ? 1 : 0);
                G.TextFit(T(m == Mode.Four ? "4와이드" : PlayScreen.ModeName(new Config { Mode = m })), cx + 68, cy + ch / 2 - 11, 17, cw - 80, K.Text, Al.Left, 700); G.TextFit(T(Menu.Desc(m)), cx + 68, cy + ch / 2 + 12, 12, cw - 80, K.Sub);
                if (hit) A.Go(m == Mode.Puzzle ? (Screen)new PuzzleScreen(Menu.Fam) : new ModeScreen(m, Menu.Fam));
            }
            {
                float cx = px + cw + 14, cy = y + 4 * (ch + 10); int day = Daily.Day(DateTime.Now); bool done = Store.DayBest(day, false) != null || Store.DayBest(day, true) != null, hit = U.Card("daily", cx, cy, cw, ch, out _); G.Round(cx + 20, cy + ch / 2 - 15, 28, 30, 6, Gfx.A(K.Accent, 0.18f)); G.Frame(cx + 20, cy + ch / 2 - 15, 28, 30, 6, K.Accent, 1.5f); G.Rect(cx + 20, cy + ch / 2 - 8, 28, 1.5f, K.Accent); G.Text(DateTime.Now.Day.ToString(), cx + 34, cy + ch / 2 + 4, 13, K.Accent, Al.Center, 800);
                G.TextFit(T("오늘의 판"), cx + 68, cy + ch / 2 - 11, 17, cw - 110, K.Text, Al.Left, 700); G.TextFit(T("모두에게 같은 하루 한 판 · 도전장"), cx + 68, cy + ch / 2 + 12, 12, cw - 80, K.Sub); if (done) G.Text("✓", cx + cw - 22, cy + ch / 2 - 11, 17, K.Good, Al.Center, 800); if (hit) A.Go(new DailyScreen());
            }
            y += 5 * (ch + 10) + 8; string[] b = { "배우기", "상점", "도전과제", "기록", "도움말", "설정" }; float bw = (pw - 40) / 6; for (int i = 0; i < 6; i++) if (U.Button("b" + i, px + i * (bw + 8), y, bw, 44, b[i], i == 0 && Store.DoneCount("lesson") == 0 ? 1 : 0, 14)) A.Go(i == 0 ? new LessonScreen() : i == 1 ? new ShopScreen() : i == 2 ? new AchScreen() : i == 3 ? new RecordScreen() : i == 4 ? new HelpScreen() : (Screen)new SettingsScreen());
            y += 66; var up = Updater.Pending; if (up != null) { if (U.Button("up", px, y, 300, 34, I18n.F("새 버전 {0} 업데이트", up.VerText), 1, 13)) A.OpenUpdate(); } else G.Text("NAMU.LABS · JustStack " + Kit.Version, px, y + 10, 12, K.Sub); if (U.Button("exit", px + pw - 90, y - 4, 90, 32, "끝내기", 2, 13)) A.Close();
        }
        public static void Logo(float x, float y, float s)
        {
            var a = App.I; var g = a.G; float c = 15 * s; a.Tiles2.Prepare(g, a.Skin, (int)Math.Round(c * g.S), false); int[,] at = { { 0, 0, 1, 2 }, { 1, 0, 1, 1 }, { 2, 0, 3, 0 }, { 0, 1, 2, 2 }, { 1, 1, 2, 1 }, { 0, 2, 3, 0 } }; for (int i = 0; i < 6; i++) a.Tiles2.Draw(g, x + at[i, 0] * c, y + 22 * s - (at[i, 1] + 1) * c, c, (Grain)at[i, 2], at[i, 3], false);
            g.Text("JustStack", x + 58 * s, y, 38 * s, a.Skin.Text, Al.Left, 800);
        }
        public override void Back() { }
    }

    /// <summary>모드 하나: 목표 고르기 + 규칙 섞기 + 기록</summary>
    public sealed class ModeScreen : Screen
    {
        readonly Config C; readonly SetKind _fam; public ModeScreen(Mode m, SetKind fam) { _fam = fam; C = Store.LoadCfg(m, fam); }
        static readonly int[] Goals = { 10, 30, 60 }, Secs = { 60, 120, 300 }, Widths = { 8, 12, 16 };
        public override void Enter() { U.ResetFocus("start"); }
        public override void Draw(float dt)
        {
            var m = C.Mode; Title(Menu.FamName(_fam) + " · " + T(m == Mode.Four ? "4와이드" : PlayScreen.ModeName(C)), Menu.Desc(m)); float x = 56, w = Math.Min(620, W * 0.54f), y = 104; bool ch = false; int v; bool four = m == Mode.Four;
            bool user = m == Mode.Versus && C.Foe == 0, aid = !user && m != Mode.Practice, ord = m == Mode.Orders; float content = 770; float top = y; y = U.ScrollBegin("mode" + m, x, y, w + 8, H - y - 24, content);
            if (m == Mode.Sprint) { v = Array.IndexOf(Goals, C.Goal); if (U.Choice("goal", x, y, w, "목표", new[] { "10줄", "30줄", "60줄" }, ref v, 90)) { C.Goal = Goals[v]; ch = true; } y += 50; }
            if (m == Mode.Timed) { v = Array.IndexOf(Secs, C.Seconds); if (U.Choice("secs", x, y, w, "시간", new[] { "1분", "2분", "5분" }, ref v, 90)) { C.Seconds = Secs[v]; ch = true; } y += 50; }
            if (m == Mode.Versus) { v = C.Foe == 0 ? 0 : 1; if (U.Choice("who", x, y, w, "상대", new[] { "유저", "봇" }, ref v, 110)) { C.Foe = v == 0 ? 0 : 2; ch = true; } y += 50; }
            if (m == Mode.Versus && C.Foe > 0) { v = C.Foe - 1; if (U.Choice("foe", x, y, w, "상대 실력", new[] { "1", "2", "3", "4", "5" }, ref v, 54)) { C.Foe = v + 1; ch = true; } y += 50; }
            if (four) { v = C.Challenge ? 0 : 1; if (U.Choice("ch", x, y, w, "방식", new[] { "도전", "연습" }, ref v, 110)) { C.Challenge = v == 0; ch = true; } y += 50; y += G.Para(T(C.Challenge ? "지우지 못한 조각이 나오면 '쉼'을 하나 쓰고, 쉼이 없으면 끝납니다. 여덟 번 이어 지울 때마다 쉼이 하나 늘어납니다(최대 셋)." : "못 지워도 끝나지 않고 0부터 다시 셉니다. 막힐 때까지 마음껏 연습하세요."), x + 12, y, w - 24, 13, K.Sub) + 14; }
            if (!user) { bool q = Opt.Assist; if (U.Toggle("assist", x, y, w, "어시스트 (마우스 · 터치)", "판을 클릭하면 그곳에 가장 잘 맞는 자리로. 기록은 따로 남음", ref q)) { Kit.Set("assist", q); Opt.Cache(); } y += 60; }
            if (aid && m != Mode.Versus) { bool q = Opt.Rival; if (U.Toggle("rival", x, y, w, "내 최고 기록과 나란히", "가장 잘한 판을 옆에서 함께 돌리고 얼마나 앞섰는지 보여 줌", ref q)) { Kit.Set("rival", q); Opt.Cache(); } y += 60; }
            y += 6; if (ord) y += G.Para(T("주문 두 장이 늘 놓여 있습니다. 적힌 일을 정해진 조각 안에 해내면 점수와 기운을 받고 새 주문이 옵니다. 놓치면 아래에서 두 줄이 올라옵니다."), x + 12, y, w - 24, 13, K.Sub) + 14;
            G.Text(T("규칙 섞기"), x + 4, y + 10, 16, K.Text, Al.Left, 700); G.Text(T("기록은 규칙마다 따로 남습니다"), x + w - 4, y + 10, 12, K.Sub, Al.Right); y += 30;
            if (!four) { bool g = C.GrainOn; if (!ord) { if (U.Toggle("grain", x, y, w, "결 규칙", "덩이 · 울림 · 기운 능력 · 묵힌 조각", ref g)) { C.GrainOn = g; ch = true; } y += 58; } if (C.GrainOn && m != Mode.Practice) { bool r = C.Rift; if (U.Toggle("rift", x, y, w, "갈라짐", "서른여섯 조각마다 판이 둘로 갈라짐", ref r)) { C.Rift = r; ch = true; } y += 58; } v = Array.IndexOf(Widths, C.Width); if (U.Choice("width", x, y, w, "판 너비", new[] { "좁게 8", "보통 12", "넓게 16" }, ref v, 100)) { C.Width = Widths[v]; ch = true; } y += 46; }
            if (m != Mode.Practice) { v = (int)C.Gravity; if (v > 3) v = 0; if (U.Choice("grav", x, y, w, "낙하", new[] { "보통", "느리게", "빠르게", "바로 바닥" }, ref v, 84)) { C.Gravity = (GravityKind)v; ch = true; } y += 46; }
            if (_fam == SetKind.Four) { v = C.Set == SetKind.Zig ? 1 : 0; if (U.Choice("set", x, y, w, "조각", new[] { "일곱 가지 모두", "S · L 모양만" }, ref v, 140)) { C.Set = v == 1 ? SetKind.Zig : SetKind.Four; ch = true; } y += 46; }
            bool b = C.Mirror; if (U.Toggle("mirror", x, y, w, "거울", "여덟 조각마다 판의 왼쪽과 오른쪽이 바뀜", ref b)) { C.Mirror = b; ch = true; } y += 58; b = C.Fade; if (U.Toggle("fade", x, y, w, "안 보이는 판", "놓은 조각이 잠시 뒤 보이지 않음", ref b)) { C.Fade = b; ch = true; } y += 58; b = C.Flow; if (U.Toggle("flow", x, y, w, "흘러내림", "줄이 지워질 때마다 칸이 빈칸을 메우며 끝까지 내려앉음", ref b)) { C.Flow = b; ch = true; } y += 58; b = C.NoHold; if (U.Toggle("nohold", x, y, w, "홀드 없음", null, ref b)) { C.NoHold = b; ch = true; }
            U.ScrollEnd(); if (ch) Store.SaveCfg(C);
            // 오른쪽: 시작 · 기록
            float rx = x + w + 48, rw = W - rx - 56; if (U.Button("start", rx, 104, rw, 62, user ? "상대 찾기" : "시작", 1, 21)) A.Go(user ? (Screen)new LobbyScreen(C, this) : new PlayScreen(Store.Ready(C), this)); if (U.Button("reset", rx, 178, rw, 36, "규칙을 기본으로", 0, 13)) { var d = Config.For(m); C.Width = d.Width; C.GrainOn = d.GrainOn; C.Rift = d.Rift; C.Mirror = C.Fade = C.Flow = C.NoHold = false; C.Gravity = d.Gravity; C.Set = _fam; Store.SaveCfg(C); }
            if (m == Mode.Practice || (four && !C.Challenge)) return; if (user) { G.Para(T("같은 네트워크에 있는 사람, 주소를 아는 사람, 또는 한 PC 앞의 두 사람이 겨룹니다. PC 와 폰끼리도 됩니다. 규칙은 방을 만든 사람의 것을 따릅니다."), rx, 236, rw, 13.5f, K.Sub); G.Text(I18n.F("{0}승 {1}패", (int)Store.Total("uwins"), (int)Store.Total("uloss")), rx, 340, 22, K.Text, Al.Left, 800); return; } float ry = 250; var c2 = C.Clone(); c2.Previews = Opt.Previews; c2.Assist = aid && Opt.Assist; G.Text(T("이 규칙의 기록"), rx, ry, 15, K.Text, Al.Left, 700); string vt = Menu.VariantText(c2); if (vt.Length > 0) { ry += 22; G.TextFit(vt, rx, ry, 12, rw, K.Sub); } ry += 32; var top5 = Store.Top(c2.Key()); if (top5.Count == 0) G.Text(T("아직 없습니다"), rx, ry, 13.5f, K.Sub);
            for (int i = 0; i < top5.Count; i++) { var r = top5[i]; bool can = r.Replay != null && File.Exists(Path.Combine(Store.ReplayDir, r.Replay)); if (U.Card("r" + i, rx, ry - 14, rw, 40, out _) && can) PlayScreen.Watch(r.Replay, this); G.Text((i + 1).ToString(), rx + 20, ry + 6, 14, i == 0 ? K.Accent : K.Sub, Al.Center, 800); G.Text(Store.Show(m, r.Value), rx + 42, ry + 6, 16, K.Text, Al.Left, 700); G.Text(r.When.ToString("yyyy-MM-dd") + (can ? "  ▶" : ""), rx + rw - 12, ry + 6, 12, K.Sub, Al.Right); ry += 46; }
        }
        public override void Back() => A.Go(new HomeScreen());
    }

    public sealed class PuzzleScreen : Screen
    {
        readonly SetKind _fam; readonly int[] _ix; public PuzzleScreen(SetKind fam) { _fam = fam; _ix = Enumerable.Range(0, PuzzleList.All.Length).Where(i => PuzzleList.All[i].Set == fam).ToArray(); }
        public override void Draw(float dt)
        {
            Title(Menu.FamName(_fam) + " · " + T("퍼즐"), I18n.F("{0}개 가운데 {1}개 풀었습니다", _ix.Length, Store.PuzzlesDone(_fam))); int cols = Math.Max(5, (int)((W - 112) / 150)); float cw = (W - 112 - (cols - 1) * 12) / cols, ch = 118; int rows = (_ix.Length + cols - 1) / cols; float y = U.ScrollBegin("pz", 56, 100, W - 104, H - 120, rows * (ch + 12) + 10) + 5; int px = (int)Math.Round(9 * G.S); A.Tiles.Prepare(G, K, px, false); float c = px / G.S;
            for (int i = 0; i < _ix.Length; i++)
            {
                float x = 56 + i % cols * (cw + 12), py = y + i / cols * (ch + 12); int at = _ix[i]; var p = PuzzleList.All[at]; bool done = Store.Done("puzzle", at); bool hit = U.Card("z" + i, x, py, cw, ch, out _); G.Text((i + 1).ToString(), x + 14, py + 20, 17, K.Text, Al.Left, 800); if (done) G.Text("✓", x + cw - 18, py + 20, 17, K.Good, Al.Center, 800); G.TextFit(T(Puzzles.KindName(p.Kind)) + " · " + I18n.F("{0}조각", p.Pieces.Split(' ').Length), x + 14, py + ch - 16, 12, cw - 24, K.Sub);
                var r = p.Board.Split('/'); float bw = p.W * c, bx = x + (cw - bw) / 2, by = py + ch - 32; for (int yy = 0; yy < r.Length; yy++) for (int q = 0; q < p.W; q++) { int g = ".wts*o".IndexOf(r[r.Length - 1 - yy][q]); if (g > 0) A.Tiles.Draw(G, bx + q * c, by - (yy + 1) * c, c, (Grain)g, 0, false); } G.Rect(bx, by, bw, 2, K.Edge);
                if (hit) { U.ScrollEnd(); A.Go(new PlayScreen(p.Config(at), this)); return; }
            }
            U.ScrollEnd();
        }
        public override void Back() => A.Go(new HomeScreen());
    }

    public sealed class LessonScreen : Screen
    {
        public override void Draw(float dt)
        {
            Title("배우기", "규칙마다 작은 판 하나씩. 처음이라면 차례대로 해 보세요."); float w = (W - 124) / 2, h = Math.Min(92, (H - 130) / 5 - 12);
            for (int i = 0; i < Lesson.All.Length; i++) { var l = Lesson.All[i]; float x = 56 + i / 5 * (w + 12), y = 104 + i % 5 * (h + 12); bool hit = U.Card("l" + i, x, y, w, h, out _); bool d = Store.Done("lesson", i); G.Text(d ? "✓" : (i + 1).ToString(), x + 34, y + h / 2, 22, d ? K.Good : K.Accent, Al.Center, 800); G.TextFit(T(l.Title), x + 68, y + h / 2 - 12, 17, w - 84, K.Text, Al.Left, 700); G.TextFit(T("목표") + ": " + T(l.GoalText), x + 68, y + h / 2 + 13, 12.5f, w - 84, K.Sub); if (hit) { A.Go(new PlayScreen(l.Config(i), this)); return; } }
        }
        public override void Back() => A.Go(new HomeScreen());
    }

    public sealed class RecordScreen : Screen
    {
        int _tab; List<Tuple<string, Replay>> _list; bool _ask;
        public override void Draw(float dt)
        {
            Title("기록 · 다시 보기"); if (U.Tabs("rt", 56, 88, 480, new[] { "기록", "다시 보기", "통계" }, ref _tab)) _ask = false; float y0 = 140, w = W - 112;
            if (_tab == 0)
            {
                var keys = Store.Keys.Where(k => Store.Top(k).Count > 0).OrderBy(k => k).ToList(); if (keys.Count == 0) { G.Text(T("아직 기록이 없습니다. 한 판 해 보세요!"), 56, y0 + 20, 15, K.Sub); return; }
                float y = U.ScrollBegin("rec", 56, y0, w + 8, H - y0 - 20, keys.Count * 62 + 10) + 4; int i = 0;
                foreach (var k in keys) { var r = Store.Best(k); var m = (Mode)Enum.Parse(typeof(Mode), new string(k.TakeWhile(char.IsLetter).ToArray())); bool can = r.Replay != null && File.Exists(Path.Combine(Store.ReplayDir, r.Replay)); bool hit = U.Card("k" + i, 56, y, w, 54, out _); G.TextFit(Label(k, m), 76, y + 18, 15, w * 0.55f, K.Text, Al.Left, 700); G.TextFit(Parts(k), 76, y + 38, 12, w * 0.55f, K.Sub); G.Text(Store.Show(m, r.Value), 56 + w - 150, y + 27, 20, K.Accent, Al.Right, 800); G.Text(r.When.ToString("yyyy-MM-dd") + (can ? "  ▶" : ""), 56 + w - 16, y + 27, 12, K.Sub, Al.Right); if (hit && can) { U.ScrollEnd(); PlayScreen.Watch(r.Replay, this); return; } y += 62; i++; }
                U.ScrollEnd();
            }
            else if (_tab == 1)
            {
                if (_list == null) { _list = new List<Tuple<string, Replay>>(); try { if (Directory.Exists(Store.ReplayDir)) foreach (var f in Directory.GetFiles(Store.ReplayDir, "*.snr").OrderByDescending(f => f).Take(100)) try { _list.Add(Tuple.Create(Path.GetFileName(f), Replay.Load(f, true))); } catch { } } catch { } }
                if (_list.Count == 0) { G.Text(T("아직 다시 볼 판이 없습니다"), 56, y0 + 20, 15, K.Sub); return; } float y = U.ScrollBegin("rps", 56, y0, w + 8, H - y0 - 20, _list.Count * 54 + 10) + 4;
                for (int i = 0; i < _list.Count; i++) { var r = _list[i].Item2; bool hit = U.Card("v" + i, 56, y, w, 46, out _); G.Text("▶", 78, y + 23, 13, K.Accent, Al.Center); G.TextFit(Menu.Title(r.Cfg), 98, y + 23, 15, 170, K.Text, Al.Left, 700); G.TextFit(Menu.VariantText(r.Cfg), 280, y + 23, 12, w - 640, K.Sub); G.Text(I18n.F("{0}점 · {1}줄 · {2}", r.Score.ToString("#,0"), r.Lines, Store.Time(r.Ticks)), 56 + w - 150, y + 23, 13.5f, K.Text, Al.Right, 600); G.Text(r.When.ToString("yyyy-MM-dd HH:mm"), 56 + w - 16, y + 23, 12, K.Sub, Al.Right); if (hit) { U.ScrollEnd(); PlayScreen.Watch(_list[i].Item1, this); return; } y += 54; }
                U.ScrollEnd();
            }
            else
            {
                string[] n = { "플레이한 판", "플레이 시간", "놓은 조각", "지운 줄", "녹인 칸", "울림", "쓴 능력", "끼움", "말끔히 비움", "가장 길게 이어 지우기", "가장 긴 울림", "컴퓨터에게 이김", "사람과 승 · 패", "푼 퍼즐", "마친 배우기" }; var tt = TimeSpan.FromSeconds(Store.Total("ticks") / 240); string N(string k) => Store.Total(k).ToString("#,0.#");
                string[] v = { N("plays"), I18n.F("{0}시간 {1}분", (int)tt.TotalHours, tt.Minutes), N("pieces"), N("lines"), N("melted"), N("echoes"), N("skills"), N("tucks"), N("cleans"), N("streak"), N("echo"), N("wins"), N("uwins") + " · " + N("uloss"), Store.DoneCount("puzzle") + " / " + PuzzleList.All.Length, Store.DoneCount("lesson") + " / " + Lesson.All.Length };
                int cols = 4; float cw = (w - (cols - 1) * 12) / cols; for (int i = 0; i < n.Length; i++) { float x = 56 + i % cols * (cw + 12), y = y0 + 8 + i / cols * 96; G.Round(x, y, cw, 84, 12, K.Panel); G.TextFit(T(n[i]), x + 16, y + 24, 12.5f, cw - 28, K.Sub, Al.Left, 600); G.TextFit(v[i], x + 16, y + 54, 25, cw - 28, K.Text, Al.Left, 800); }
                if (U.Button("wipe", 56, H - 66, 260, 40, _ask ? "정말 지웁니다 (되돌릴 수 없음)" : "기록 · 다시 보기 모두 지우기", _ask ? 1 : 0, 13)) { if (_ask) { Store.Wipe(); _list = null; _ask = false; } else _ask = true; } if (_ask && U.Button("keep", 328, H - 66, 100, 40, "취소", 0, 13)) _ask = false;
            }
        }
        static string Label(string k, Mode m) { var c = CfgOf(k); return m == Mode.Quad || m == Mode.Penta ? Label1(k, m) : Menu.FamName(c.Set) + " · " + Label1(k, m); }
        static string Label1(string k, Mode m) { string num = new string(k.SkipWhile(char.IsLetter).TakeWhile(char.IsDigit).ToArray()); string s = T(m == Mode.Four ? "4와이드 도전" : PlayScreen.ModeName(new Config { Mode = m })); return m == Mode.Sprint ? s + " · " + I18n.F("{0}줄", num) : m == Mode.Timed ? s + " · " + I18n.F("{0}초", num) : m == Mode.Versus ? s + " · " + I18n.F("컴퓨터 {0}단계", num) : s; }
        static string Parts(string k)
        {
            var c = CfgOf(k); if (k.StartsWith("Four")) { c.GrainOn = true; c.Rift = true; } string t = Menu.VariantText(c); return t.Length > 0 ? t : T("기본 규칙");
        }
        static Config CfgOf(string k)
        {
            var c = new Config(); foreach (var p in k.Substring(k.IndexOf('|') + 1).Split('-')) { if (p[0] == 'w' && int.TryParse(p.Substring(1), out int w)) c.Width = w == 4 ? 12 : w; else if (p == "plain") c.GrainOn = false; else if (p == "norift") c.Rift = false; else if (p == "mirror") c.Mirror = true; else if (p == "fade") c.Fade = true; else if (p == "flow") c.Flow = true; else if (p == "nohold") c.NoHold = true; else if (p == "assist") c.Assist = true; else if (Enum.TryParse(p, out GravityKind g)) c.Gravity = g; else if (Enum.TryParse(p, out SetKind s)) c.Set = s; }
            return c;
        }
        public override void Back() => A.Go(new HomeScreen());
    }

    public sealed class HelpScreen : Screen
    {
        public static readonly string[,] Text =
        {
            { "판과 조각", "판은 가로 열두 칸, 세로 스물두 칸입니다. 조각은 두 칸짜리부터 다섯 칸짜리까지 열두 가지이고, 한 가방에 하나씩 섞여 나옵니다. 한 가방은 모두 마흔여덟 칸 — 정확히 네 줄입니다. 여기까지가 Stacks 이고, Ttacks 는 네 칸짜리 일곱 가지, Ptacks 는 다섯 칸짜리 열여덟 가지, Htacks 는 기본 열두 가지에 여섯 칸짜리 예순 가지를 여덟 개씩 섞어 씁니다." },
            { "밀어내기", "돌릴 자리가 막혀 있으면 도는 쪽 옆 → 반대쪽 옆 → 아래 → 위 → 두 칸 옆 순서로 자리를 찾습니다. 위로 밀리는 것은 조각마다 네 번까지입니다. 사방이 막힌 자리에 넣으면 '끼움'으로 100점을 더 받습니다." },
            { "결과 덩이", "조각은 물결 · 나뭇결 · 돌결 가운데 하나입니다. 한 가방에 결마다 네 조각씩 들어 있습니다. 같은 결이 변으로 맞닿아 열두 칸 이상 이어지면 덩이가 됩니다. 지워지는 줄이 덩이를 지나면 덩이가 통째로 녹습니다." },
            { "울림", "덩이가 녹은 세로줄은 헐거워져, 빈칸까지 메우며 끝까지 내려앉습니다. 이때 다 찬 줄, 그리고 서로 다른 줄의 칸으로 새로 맞춰진 반 줄(여섯 칸)이 저절로 지워집니다. 울림이 거듭될수록 점수가 커집니다." },
            { "기운과 능력", "지워지거나 녹은 칸은 그 결의 기운이 됩니다. 열여덟이면 능력을 한 번 쓰고, 서른여섯까지 모입니다. 물결은 위쪽 여섯 줄을 한쪽으로 기울이고(옮기기), 나뭇결은 조각 아래 빈칸을 네 칸까지 메우고(채우기), 돌결은 두 줄을 파고들며 부숩니다(부수기)." },
            { "묵힌 조각과 덤 칸", "홀드에 넣은 조각은 여덟 조각이 지나면 온결이 되어 모든 결과 이어집니다. 울림을 일으키거나 한 번에 열두 칸 넘게 녹이면 덤 홀드 칸이 스물네 조각 동안 열립니다. 닫힐 때 들어 있던 조각은 바로 다음 차례로 나옵니다." },
            { "갈라짐", "서른여섯 조각마다 판 가운데가 갈라져 열두 조각 동안 이어집니다. 왼쪽 여섯 칸과 오른쪽 여섯 칸이 따로 지워지고 따로 내려앉습니다. 갈라지는 순간 이미 차 있던 반 줄도 지워집니다. 여섯 조각 앞서 금이 자라며 알려 줍니다." },
            { "점수", "사라진 칸 × 10 × 지운 줄 수. 울림은 두 번째부터 칸마다 10점씩 더 붙고, 이어 지우기는 한 번에 10%씩 최대 두 배까지 올립니다. 판을 말끔히 비우면 2,000점입니다." },
            { "주문", "주문 두 장이 늘 놓여 있습니다. 한 가지 결을 모아 지우기, 한 수에 여러 칸 녹이기, 울림 일으키기, 한 번에 여러 줄, 이어 지우기 다섯 가지이고, 적힌 조각 수 안에 해내야 합니다. 마치면 점수와 함께 세 결의 기운을 여섯씩 받고, 일찍 마칠수록 · 많이 마칠수록 점수가 커집니다. 놓치면 두 줄이 올라옵니다. 세 장을 마칠 때마다 한 단계 빨라집니다." },
            { "복기", "다시 보기에서 '복기'를 누르면 조각마다 놓을 수 있던 모든 자리를 실제 규칙으로 놓아 봅니다. 한 수에 한 줄 반 넘게 더 지울 수 있었고 그 뒤 여섯 조각 안에도 살리지 못한 때를 다섯 곳까지 골라, 어디에 놓으면 됐는지 보여 줍니다. 그 자리에 놓아 보거나, 그 순간부터 연습장에서 이어 둘 수 있습니다." },
            { "오늘의 판과 도전장", "오늘의 판은 날짜로 정해집니다. 같은 날이면 PC 와 폰 어디서나 규칙과 조각 차례가 같습니다. 도전장은 방금 한 판의 규칙 · 조각 차례 · 내 기록을 담은 짧은 글입니다. 결과 화면에서 복사해 보내면 받은 사람이 똑같은 판에 도전합니다. 서버에 아무것도 올리지 않습니다." },
            { "대전", "사라진 칸 열두 칸마다 한 줄을 보냅니다(한 줄 몫만 지우면 0, 네 줄 몫부터 하나 더). 울림마다 두 줄, 이어 지우기 세 번마다 한 줄, 끼움은 한 줄을 더하고, 40초마다 한 줄씩 세집니다. 내가 받을 줄부터 깎입니다." },
        };
        int _tab;
        public override void Draw(float dt)
        {
            Title("도움말"); U.Tabs("ht", 56, 88, 360, new[] { "규칙", "조작" }, ref _tab); float y0 = 140, w = Math.Min(900, W - 112);
            if (_tab == 0)
            {
                float total = 20; for (int i = 0; i < Text.GetLength(0); i++) total += 36 + G.ParaHeight(T(Text[i, 1]), w - 20, 14.5f) + 20; float y = U.ScrollBegin("help", 56, y0, w + 8, H - y0 - 20, total);
                for (int i = 0; i < Text.GetLength(0); i++) { G.Text(T(Text[i, 0]), 60, y + 14, 18, K.Accent, Al.Left, 800); y += 36; y += G.Para(T(Text[i, 1]), 60, y, w - 20, 14.5f, K.Text) + 20; } U.ScrollEnd();
            }
            else { float cw = w / 2; for (int i = 0; i < Input.Count; i++) { float x = 60 + i / 8 * cw, y = y0 + 20 + i % 8 * 46; string l = Input.KeyName(Input.Key[i, 0]) + (Input.Key[i, 1] != Keys.None ? " / " + Input.KeyName(Input.Key[i, 1]) : ""); G.TextFit(T(Input.ActNames[i]), x, y, 14.5f, 170, K.Text, Al.Left, 600); G.TextFit(l, x + 180, y, 14, 130, K.Accent, Al.Left, 700); G.Text(Input.PadName(Input.Pad[i]), x + 320, y, 13, K.Sub); } G.Text(T("다시 시작은 잠깐 누르고 있어야 합니다. F11 전체 화면 · F3 프레임 표시"), 60, y0 + 400, 13, K.Sub); if (U.Button("keys", 56, y0 + 430, 200, 42, "키 바꾸기", 0, 14)) A.Go(new SettingsScreen(1)); }
        }
        public override void Back() => A.Go(new HomeScreen());
    }

    public sealed class SettingsScreen : Screen
    {
        static int _tab, _bind = -1, _slot; int _open; static bool _keyReset; public SettingsScreen(int tab = 0) { _open = tab; }
        public override void Enter() { _tab = _open; _bind = -1; }
        public override void Draw(float dt) { Title("설정"); Panel(this, 56, 88, Math.Min(820, W - 112), H - 110); }
        public override bool RawKey(Keys k) => Capture(k); public override bool PadDown(int bit, long now) => CapturePad(bit);
        public static bool Capture(Keys k) { if (_bind < 0 || _slot > 1) { if (_bind >= 0 && k == Keys.Escape) { _bind = -1; return true; } return false; } if (k == Keys.Escape && _bind != Input.Pause) { _bind = -1; return true; } if (k == Keys.Delete) k = Keys.None; if (k == Keys.F11 || k == Keys.F3 || k == Keys.LWin || k == Keys.RWin) return true; Input.Bind(_bind, _slot, k); _bind = -1; App.I.Audio.Play(Snd.Click); return true; }
        public static bool CapturePad(int bit) { if (_bind < 0 || _slot != 2) return false; Input.BindPad(_bind, bit); _bind = -1; App.I.Audio.Play(Snd.Click); return true; }

        public static void Panel(Screen s, float x, float y, float w, float h)
        {
            var U = s.U; var G = s.G; var K = s.K; if (U.Tabs("st", x, y, Math.Min(w, 620), new[] { "조작 느낌", "키", "화면", "소리", "앱" }, ref _tab)) { _bind = -1; _keyReset = false; } float y0 = y + 50; float hh = h - 50; float yy = U.ScrollBegin("set" + _tab, x, y0, w + 8, hh, _tab == 1 ? 15 * 44 + 90 : _tab == 0 ? 660 : _tab == 2 ? 910 : 440) + 5; bool c = false;
            bool Sl(string key, string name, float def, float min, float max, float step, string unit, string sub) { float v = (float)Kit.GetNum(key, def); string val = v.ToString("0") + unit; bool r = U.Slider(key, x, yy, w, name, val, ref v, min, max, step, sub); if (r) { Kit.Set(key, (double)v); c = true; } yy += sub == null ? 46 : 60; return r; }
            bool Tg(string key, string name, bool def, string sub) { bool v = Kit.GetBool(key, def); bool r = U.Toggle(key, x, yy, w, name, sub, ref v); if (r) { Kit.Set(key, v); c = true; } yy += sub == null ? 46 : 60; return r; }
            // 가진 것 가운데 고르기 (더 많은 것은 상점에서)
            void Pick(string kind, string name) { var l = Catalog.Of(kind).Where(Store.Owned).ToList(); int at = l.IndexOf(Shop.Use(kind)), d = U.Stepper("pk." + kind, x, yy, w, name, I18n.T(l[at].Name) + "  " + (at + 1) + "/" + l.Count); if (d != 0) { Shop.Equip(l[(at + d + l.Count) % l.Count]); if (kind == "sfx") App.I.Audio.Play(Snd.Rotate); } yy += 46; }
            switch (_tab)
            {
                case 0:
                    bool Sp(string key, string name, string sub, string unit, double def, double min, double max, bool inst) { double v = Kit.GetNum(key, def); bool r = U.Speed(key, x, yy, w, name, sub, unit, ref v, min, max, 0.1, inst); if (r) { Kit.Set(key, v); c = true; } yy += 60; return r; }
                    Sp("mv", "좌우 이동 속도", "옆 키를 누르고 있을 때 1초에 몇 칸. 끝까지 올리면 벽까지 바로", "칸/초", Opt.DefMove, 5, Opt.MaxSpeed, true); Sp("das", "이동 반복 시작", "누르고 있을 때 저절로 움직이기 시작하기까지의 시간", "ms", Opt.DefDas, 30, 350, false); Sp("sdf", "소프트 드롭 속도", "천천히 내리기를 누를 때 1초에 몇 줄. 끝까지 올리면 바닥까지 바로", "줄/초", Opt.DefSoft, 2, Opt.MaxSpeed, true); Sl("previews", "다음 조각 미리 보기", 5, 0, 6, 1, "", "0은 기록이 따로 남습니다"); Tg("ghost", "떨어질 자리 표시", true, null); Tg("autopause", "다른 창으로 가면 일시정지", true, null); if (Tg("guard", "잘못 내리기 막기", true, "조각이 저절로 굳은 바로 뒤의 '바로 내리기'는 받지 않음")) Opt.Cache();
                    if (Tg("assist", "어시스트 (마우스 · 터치)", false, "판을 클릭하면 그곳에 가장 잘 맞는 자리로 들어감. 기록은 따로 남음")) Opt.Cache(); if (Opt.cAssist) Sl("assist.n", "먼저 보여 줄 추천 자리", 3, 0, 5, 1, "", null);
                    if (U.Button("fast", x, yy + 6, 200, 38, "빠른 손 값으로", 0, 13)) { Kit.Set("das", 95.0); Kit.Set("mv", 0.0); Kit.Set("sdf", 0.0); } if (U.Button("norm", x + 212, yy + 6, 200, 38, "기본값으로", 0, 13)) { Kit.Set("das", null); Kit.Set("mv", null); Kit.Set("sdf", null); } break;
                case 1:
                    float c1 = x + w - 330, bw = 104; G.Text(I18n.T("키보드"), c1 + bw, yy + 8, 12.5f, K.Sub, Al.Center, 700); G.Text(I18n.T("게임패드") + (Input.PadOn ? " ●" : ""), c1 + bw * 2 + 16 + bw / 2, yy + 8, 12.5f, Input.PadOn ? K.Good : K.Sub, Al.Center, 700); yy += 24;
                    for (int i = 0; i < Input.Count; i++) { G.TextFit(I18n.T(Input.ActNames[i]), x + 8, yy + 19, 14.5f, c1 - x - 20, K.Text, Al.Left, 600); for (int j = 0; j < 3; j++) { bool on = _bind == i && _slot == j; string l = on ? "누르세요…" : j < 2 ? Input.KeyName(Input.Key[i, j]) : Input.PadName(Input.Pad[i]); if (U.Button("k" + i + "." + j, c1 + j * (bw + 8), yy, bw, 36, l, 0, 13, on)) { _bind = i; _slot = j; } } yy += 44; }
                    if (U.Button("kreset", x, yy + 6, 220, 38, _keyReset ? "정말 되돌릴까요?" : "모두 처음 키로", 0, 13)) { if (_keyReset) Input.Reset(); _keyReset = !_keyReset; } G.Text(I18n.T("Esc 취소 · Delete 비우기"), x + 236, yy + 25, 12, K.Sub); break;
                case 2:
                    { var th = new[] { "auto", "light", "dark" }; int v = Math.Max(0, Array.IndexOf(th, Kit.Get("theme", "auto"))); if (U.Choice("theme", x, yy, w, "테마", new[] { "자동", "라이트", "다크" }, ref v, 90)) { Kit.Set("theme", th[v]); App.I.ApplySkin(); } yy += 46; Pick("theme", "색 테마"); Pick("back", "배경"); Pick("block", "블록 모양"); Pick("frame", "판 테두리"); Pick("ghost", "고스트"); Pick("fx", "지우기 효과"); Pick("drop", "내려놓기 자취"); Pick("num", "숫자 모양"); Pick("title", "칭호"); bool f = App.I.Full; if (U.Toggle("full", x, yy, w, "전체 화면", "F11 또는 Alt+Enter", ref f)) App.I.SetFull(f); yy += 60; Tg("patterns", "무늬 진하게 (색약 보조)", false, "결을 색이 아니라 무늬로도 뚜렷하게 구별"); Tg("calm", "번쩍임 · 흔들림 줄이기", false, "흔들림 · 번쩍임 · 조각 튀기 · 바탕 움직임을 끔"); Sl("shake", "화면 흔들림", 60, 0, 100, 10, "%", null); Tg("smooth", "부드러운 낙하", true, "한 칸씩 끊기지 않고 미끄러지듯 내려옴"); Tg("fps", "프레임 표시", false, null); Tg("boot.anim", "앱을 켤 때 부팅 애니메이션 보기", true, null); }
                    break;
                case 3: Sl("sfx", "효과음", 80, 0, 100, 5, "%", null); Sl("music", "음악", 45, 0, 100, 5, "%", null); Pick("bgm", "음악 종류"); Pick("sfx", "효과음 종류"); if (s is SettingsScreen && U.Button("toshop", x, yy + 4, 260, 38, "상점에서 들어 보고 고르기", 0, 13)) { U.ScrollEnd(); App.I.Go(new ShopScreen("bgm")); return; } if (s is SettingsScreen) yy += 48; G.Para(I18n.T("효과음과 음악은 모두 JustStack 이 그 자리에서 만들어 냅니다. 음악은 정해진 곡이 아니라 곡마다 정한 음계 위에서 스스로 이어 가는 가락이고, 판이 높아지면 촘촘해집니다."), x + 12, yy + 6, w - 30, 13, K.Sub); if (App.I.Audio.Error != null) G.Text(I18n.T("소리 장치를 찾지 못했습니다"), x + 12, yy + 90, 13, K.Bad); break;
                case 4:
                    { var lg = new[] { "auto", "ko", "en" }; int v = Math.Max(0, Array.IndexOf(lg, Kit.Get("lang", "auto"))); if (U.Choice("lang", x, yy, w, "언어", new[] { "자동", "한국어", "English" }, ref v, 100)) { Kit.Set("lang", lg[v]); I18n.Init(lg[v]); } yy += 50; Tg("update.auto", "새 버전 자동 확인", true, null); Tg("update.install", "끝낼 때 새 버전 설치", true, null); Tg("update.relaunch", "업데이트한 뒤 다시 켜기", true, "끄면 새 버전으로 바꾸기만 하고 다시 켜지 않음"); if (U.Button("upd", x, yy + 6, 200, 38, "새 버전 확인", 0, 13)) App.I.OpenUpdate(); G.TextFit(Updater.Pending != null ? I18n.F("새 버전 {0} 을 받아 두었습니다", Updater.Pending.VerText) : "JustStack " + Kit.Version, x + 216, yy + 25, 13, w - 220, K.Sub); yy += 56;
                        if (U.Button("bug", x, yy, 200, 38, "버그 리포트", 0, 13)) App.I.BeginInvoke((Action)(() => Support.BugReport(App.I))); if (U.Button("web", x + 212, yy, 200, 38, "웹사이트", 0, 13)) Kit.Open("https://kgy9948.github.io/StackNow/"); if (U.Button("folder", x + 424, yy, 200, 38, "기록 폴더 열기", 0, 13)) Kit.Open(Kit.DataDir); yy += 50; if (U.Button("first", x, yy, 200, 38, "처음 설정 다시", 0, 13) && s is SettingsScreen) App.I.Go(new FirstRun()); }
                    break;
            }
            U.ScrollEnd(); if (c) { Opt.Cache(); App.I.ApplySound(); }
        }
        public override void Back() { if (_bind >= 0) { _bind = -1; return; } A.Go(new HomeScreen()); }
    }

    /// <summary>처음 설정: 언어 · 모양 → 조작 → 화면 효과 → 시작</summary>
    public sealed class FirstRun : Screen
    {
        int _step; static readonly string[] Names = { "언어와 모양", "조작", "화면과 소리", "준비 완료" };
        public override void Enter() { Kit.Set("setup.done", true); U.ResetFocus("next"); }
        public override void Draw(float dt)
        {
            float w = 640, x = W / 2 - w / 2, y = Math.Max(60, H / 2 - 270); HomeScreen.Logo(x, y + 10, 0.9f); G.Text(I18n.F("처음 설정 {0} / {1}", _step + 1, Names.Length), x + w, y + 10, 13, K.Sub, Al.Right); for (int i = 0; i < Names.Length; i++) G.Round(x + i * (w + 8) / 4, y + 52, (w - 24) / 4, 5, 2.5f, i <= _step ? K.Accent : K.Edge); y += 88; G.Text(T(Names[_step]), x, y, 24, K.Text, Al.Left, 800); y += 34; bool ch = false;
            if (_step == 0)
            {
                var lg = new[] { "auto", "ko", "en" }; int v = Math.Max(0, Array.IndexOf(lg, Kit.Get("lang", "auto"))); if (U.Choice("lang", x, y, w, "언어", new[] { "자동", "한국어", "English" }, ref v, 100)) { Kit.Set("lang", lg[v]); I18n.Init(lg[v]); } y += 54; var th = new[] { "auto", "light", "dark" }; v = Math.Max(0, Array.IndexOf(th, Kit.Get("theme", "auto"))); if (U.Choice("theme", x, y, w, "테마", new[] { "자동", "라이트", "다크" }, ref v, 100)) { Kit.Set("theme", th[v]); A.ApplySkin(); } y += 60; G.Para(T("자동은 Windows 설정을 따라갑니다. 모두 설정에서 언제든 바꿀 수 있습니다."), x + 12, y, w - 24, 13, K.Sub);
            }
            else if (_step == 1)
            {
                double mv = Opt.Move, ds = Opt.Das; if (U.Speed("mv", x, y, w, "좌우 이동 속도", "누르고 있을 때 1초에 몇 칸", "칸/초", ref mv, 5, Opt.MaxSpeed, 0.1, true)) { Kit.Set("mv", mv); ch = true; } y += 56; if (U.Speed("das", x, y, w, "이동 반복 시작", "저절로 움직이기 시작하기까지", "ms", ref ds, 30, 350, 0.1, false)) { Kit.Set("das", ds); ch = true; } y += 62;
                int[] show = { 0, 1, 2, 3, 4, 5, 6, 7, 9, 10, 11, 14 }; for (int i = 0; i < show.Length; i++) { float px = x + i / 6 * (w / 2), py = y + 10 + i % 6 * 32; int a = show[i]; string l = Input.Label(a); float kw = Math.Max(34, G.Measure(l, 13, 700) + 18); G.Round(px + 8, py - 13, kw, 27, 7, K.Panel2); G.Text(l, px + 8 + kw / 2, py, 13, K.Text, Al.Center, 700); G.TextFit(T(Input.ActNames[a]), px + 100, py, 13.5f, w / 2 - 110, K.Sub); }
            }
            else if (_step == 2)
            {
                bool p = Opt.Patterns, c = Opt.Calm; if (U.Toggle("pat", x, y, w, "무늬 진하게 (색약 보조)", "결을 색이 아니라 무늬로도 뚜렷하게 구별", ref p)) { Kit.Set("patterns", p); ch = true; } y += 60; if (U.Toggle("calm", x, y, w, "번쩍임 · 흔들림 줄이기", "흔들림 · 번쩍임 · 조각 튀기 · 바탕 움직임을 끔", ref c)) { Kit.Set("calm", c); ch = true; } y += 60; float s = Opt.Sfx * 100, m = Opt.Music * 100; if (U.Slider("sfx", x, y, w, "효과음", s.ToString("0") + "%", ref s, 0, 100, 5)) { Kit.Set("sfx", (double)s); ch = true; A.Audio.Play(Snd.Click); } y += 46; if (U.Slider("mus", x, y, w, "음악", m.ToString("0") + "%", ref m, 0, 100, 5)) { Kit.Set("music", (double)m); ch = true; }
                A.Tiles.Prepare(G, K, (int)Math.Round(22 * G.S), p); int[] sh = { 5, 8, 10, 4 }; for (int i = 0; i < 4; i++) A.Tiles.Piece(G, new Piece(sh[i], (Grain)(i + 1)), x + 80 + i * 160, y + 92, 22);
            }
            else
            {
                G.Para(T("JustStack 은 결을 잇는 게임입니다. 같은 결을 열두 칸 이어 덩이를 만들고, 줄로 그 덩이를 건드려 녹이세요. 처음이라면 '배우기'부터 — 열 판이면 모든 규칙을 익힙니다."), x, y, w, 15.5f, K.Text); y += 110; if (U.Button("learn", x, y, w / 2 - 8, 60, "배우기부터", 1, 18)) { A.Go(new LessonScreen()); return; } if (U.Button("home", x + w / 2 + 8, y, w / 2 - 8, 60, "첫 화면으로", 0, 16)) { A.Go(new HomeScreen()); return; }
            }
            if (ch) { Opt.Cache(); A.ApplySound(); } float by = Math.Max(60, H / 2 - 270) + 430; if (_step > 0 && U.Button("prev", x, by, 110, 44, "이전")) { _step--; U.ResetFocus("next"); } if (_step < 3 && U.Button("skip", x + w - 270, by, 130, 44, "건너뛰기", 2, 14)) A.Go(new HomeScreen()); if (_step < 3 && U.Button("next", x + w - 130, by, 130, 44, "다음", 1)) { _step++; U.ResetFocus(_step == 3 ? "learn" : "next"); }
        }
        public override void Back() { if (_step > 0) _step--; }
    }
}
