// 플레이 화면의 1.6 몫: 주문 카드 · 내 최고 기록과 나란히 · 오늘의 판 · 도전장 · 복기(놓친 자리 · 이어 두기)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NowKit;
using StackNow.Core;
using C4 = SharpDX.Mathematics.Interop.RawColor4;

namespace StackNow
{
    public static class OrderText
    {
        static readonly string[] Grains = { "", "물결 {0}칸 지우기", "나뭇결 {0}칸 지우기", "돌결 {0}칸 지우기" };
        public static string Of(Order o)
        {
            switch (o.T) { case Ask.Grain: return I18n.F(Grains[o.Grain], o.Need); case Ask.Melt: return I18n.F("한 수에 {0}칸 녹이기", o.Need); case Ask.Echo: return I18n.T("울림 일으키기"); case Ask.Lines: return I18n.F("한 번에 {0}줄 지우기", o.Need); default: return I18n.F("{0}번 이어 지우기", o.Need); }
        }
    }

    public sealed partial class PlayScreen
    {
        int _daily; Ticket _ticket; Game _start; Player _rival; BoardView _rv; float _copied;
        public Player Rival => _rival;
        /// <summary>오늘(또는 지난 날)의 판</summary>
        public static PlayScreen Day(int day, Screen from) { var c = Daily.For(day); Opt.Speeds(c); return new PlayScreen(c, from, day, null, null); }
        /// <summary>받은 도전장: 같은 규칙 · 같은 조각 차례. 손끝은 폰에만 있어 끔</summary>
        public static PlayScreen Dare(Ticket t, Screen from) { var c = t.Cfg.Clone(); c.Assist = false; c.Touch = false; Opt.Speeds(c); return new PlayScreen(c, from, 0, t, null); }
        /// <summary>다시 보던 판의 지금 모습에서 연습장으로 이어 둠</summary>
        public static PlayScreen Continue(Game at, Screen from) { var c = at.Cfg.Clone(); c.Mode = Mode.Practice; c.Gravity = GravityKind.None; c.Touch = false; c.Assist = false; Opt.Speeds(c); c.Previews = Math.Max(1, Opt.Previews); return new PlayScreen(c, from, 0, null, at); }
        PlayScreen(Config c, Screen from, int day, Ticket t, Game at) { _cfg = c; _from = from; _daily = day; _ticket = t; _start = at; New(); }
        /// <summary>다시 시작해도 조각 차례가 그대로인 판인가</summary>
        bool Same => _daily > 0 || _ticket != null || _start != null;

        // ═══════════ 내 최고 기록과 나란히 ═══════════
        void FindRival()
        {
            _rival = null; _rv = null; if (!Opt.cRival || _p != null || _net != null || _two || CanUndo || Auto != null || _ticket != null || _cfg.Mode == Mode.Versus) return; string f;
            if (_daily > 0) f = Store.DayBest(_daily, Aid)?.Replay; else { var q = S.Cfg.Clone(); q.Assist = Aid; f = Store.Best(q.Key())?.Replay; }
            if (f == null) return; try { _rival = new Player(Replay.Load(Path.Combine(Store.ReplayDir, f))); _rv = new BoardView(_rival.S.Me) { Mute = true, Small = true }; } catch (Exception e) { Kit.Log("최고 기록 열기 실패: " + e.Message); _rival = null; }
        }
        void StepRival() { if (_rival == null) return; while (_rival.S.Me.Tick < S.Me.Tick && !_rival.Ended) _rival.Step(); }
        /// <summary>같은 시각의 최고 기록보다 얼마나 앞섰나 (1 앞섬 · -1 뒤짐 · 0 같음)</summary>
        int Lead(out string text)
        {
            var a = S.Me; var b = _rival.S.Me; double d; string t; switch (_cfg.Mode) { case Mode.Sprint: d = (a.HalfLines - b.HalfLines) / 2.0; t = I18n.F("{0}줄", Math.Abs(d).ToString("0.#")); break; case Mode.Four: d = a.BestStreak - b.BestStreak; t = I18n.F("{0}번", Math.Abs(d)); break; default: d = a.Score - b.Score; t = Math.Abs(d).ToString("#,0"); break; }
            text = d == 0 ? T("나란히") : I18n.F(d > 0 ? "{0} 앞섬" : "{0} 뒤짐", t); return Math.Sign(d);
        }
        void DrawRival(float rx, float bottom)
        {
            float c2 = V.Cell * 0.62f; if (_rv.G != _rival.S.Me) _rv.SetGame(_rival.S.Me); _rv.Place(G, rx + 170 + c2 * _rival.S.Me.W / 2, bottom - 40, c2); var main = A.Tiles; A.Tiles = A.Tiles2; A.Tiles.Prepare(G, K, (int)Math.Round(_rv.Cell * G.S), Opt.cPatterns); _rv.Events(A); _rv.Draw(A, U.Dt); A.Tiles = main;
            float mx = _rv.X + _rv.Bw / 2; G.TextFit(T("내 최고 기록"), mx, _rv.Y + 24, 13, 190, K.Sub, Al.Center, 600); int l = Lead(out string t); G.TextFit(t, mx, _rv.Y - _rv.Bh - 20, 16, Math.Max(130, _rv.Bw), l > 0 ? K.Good : l < 0 ? K.Bad : K.Sub, Al.Center, 800);
        }

        // ═══════════ 주문 ═══════════
        void Orders(float x, ref float y, float w, Game g)
        {
            G.Text(T("주문"), x, y, 12.5f, K.Sub, Al.Left, 600); G.Text(I18n.F("{0}개 마침", g.Orders.Done), x + w, y, 12.5f, K.Sub, Al.Right, 600); y += 14;
            for (int i = 0; i < 2; i++)
            {
                var o = g.Orders.Now[i]; var c = o.T == Ask.Grain ? K.Grain[o.Grain] : K.Accent; bool late = o.Left <= 5; float q = Math.Min(1, o.Got / (float)o.Need); G.Round(x, y, w, 62, 11, K.Panel); G.Frame(x + 0.5f, y + 0.5f, w - 1, 61, 11, late ? K.Bad : K.Edge, late ? 2 : 1);
                G.TextFit(OrderText.Of(o), x + 12, y + 17, 14.5f, w - 24, K.Text, Al.Left, 700); G.Round(x + 12, y + 30, w - 24, 6, 3, K.Edge); if (q > 0) G.Round(x + 12, y + 30, (w - 24) * q, 6, 3, c); G.Text(o.Got + " / " + o.Need, x + 12, y + 49, 12, K.Sub, Al.Left, 600); G.Text(I18n.F("{0}조각 남음", o.Left), x + w - 12, y + 49, 12, late ? K.Bad : K.Sub, Al.Right, 600); y += 70;
            }
            y += 12;
        }

        // ═══════════ 도전장 ═══════════
        bool CanDare => _p == null && _net == null && !_two && Ticket.Can(S.Cfg) && Store.Counts(S);
        static string DareText(Config c, double v) => "JustStack " + T("도전장") + " · " + Menu.Title(c) + " · " + Store.Show(c.Mode, v) + "\r\n" + Ticket.Make(c, (long)v);
        void CopyDare() { var c = S.Cfg.Clone(); c.Seed = S.Start.Seed; if (Clip.Write(DareText(c, Store.ValueOf(S)))) _copied = 2.5f; else A.Audio.Play(Snd.Deny); }
        /// <summary>도전장의 값과 견줌: 1 이김 · 0 같음 · -1 못 미침</summary>
        int DareResult() { if (!Store.Counts(S)) return -1; double v = Store.ValueOf(S); int s = Math.Sign(v - _ticket.Value); return Store.LowerBetter(S.Cfg.Mode) ? -s : s; }

        // ═══════════ 복기 ═══════════
        List<Moment> _mo; Task<List<Moment>> _moTask; volatile float _moPart; volatile bool _moStop; int _moAt = -1, _rtab; Game _view; double _viewAcc; public int Found => _mo?.Count ?? -1; public Game Viewed => _view;
        public void OpenReview() { _rtab = 1; }
        void StartReview() { if (_mo != null || _moTask != null) return; _moStop = false; _moPart = 0; var r = _p.R; _moTask = Task.Run(() => { Thread.CurrentThread.Priority = ThreadPriority.BelowNormal; try { return Review.Run(r, () => _moStop, v => _moPart = v); } finally { Thread.CurrentThread.Priority = ThreadPriority.Normal; } }); }
        void ReviewDone() { if (_moTask == null || !_moTask.IsCompleted) return; if (_moTask.IsFaulted) { Kit.Log("복기 실패: " + _moTask.Exception.GetBaseException()); _mo = new List<Moment>(); } else if (!_moStop) _mo = _moTask.Result; _moTask = null; }
        void Unview() { if (_view == null) return; _view = null; _moAt = -1; V.Marks = null; V.SetGame(S.Me); }
        /// <summary>그 순간으로 가서 멈추고, 놓았으면 좋았을 자리를 보여 줌</summary>
        public void Show(int i) { _view = null; var m = _mo[i]; Seek(m.Tick); _rpPause = true; _moAt = i; _view = m.At.Clone(); if (m.Held) { _view.Press(Act.Hold); _view.Release(Act.Hold); } _view.Events.Clear(); V.SetGame(_view); }
        /// <summary>그 자리에 실제로 놓아 봄 (녹고 울리는 것까지)</summary>
        public void Drop() { var m = _mo[_moAt]; if (m.To == null || _view.Phase != Phase.Play || _view.Pieces != m.At.Pieces) { Show(_moAt); m = _mo[_moAt]; if (m.To == null) { Unview(); _rpPause = false; return; } } _view.X = m.To.X; _view.Y = m.To.Y; _view.R = m.To.R; _view.HardDrop(); _viewAcc = 0; }
        void StepView(double dt) { if (_view.Phase != Phase.Clearing) { _viewAcc = 0; return; } _viewAcc += dt * Spec.TicksPerSec; while (_viewAcc >= 1 && _view.Phase == Phase.Clearing) { _viewAcc--; _view.Step(); } }
        public void ContinueHere() { var at = _moAt >= 0 && _view != null ? _mo[_moAt].At : S.Me; if (at.Phase >= Phase.Over) { A.Audio.Play(Snd.Deny); return; } _rpPause = true; A.Go(Continue(at, this)); }
        void ShowSpot() { if (_view == null || _moAt < 0) return; var m = _mo[_moAt]; if (m.To != null && _view.Phase == Phase.Play && _view.Pieces == m.At.Pieces) { _marks.Some = new List<Place>(); _marks.One = m.To; V.Marks = _marks; } }
        void ReviewPanel(float x)
        {
            float w = Math.Min(330, W - x - 24), y = 96; if (U.Choice("rtab", x, y - 20, w, null, new[] { "판 정보", "복기" }, ref _rtab, (w - 12) / 2)) { if (_rtab == 0) Unview(); } y += 44; if (_rtab == 0) { _top = y; Stats(x, Math.Min(w, 210)); _top = 96; return; }
            StartReview(); ReviewDone();
            if (_mo == null) { G.TextFit(T("한 수씩 되짚어 보는 중…"), x, y + 8, 15, w, K.Text, Al.Left, 700); G.Round(x, y + 28, w, 8, 4, K.Edge); G.Round(x, y + 28, Math.Max(8, w * _moPart), 8, 4, K.Accent); G.Para(T("조각마다 놓을 수 있던 자리를 모두 놓아 봅니다. 그동안 다시 보기는 그대로 볼 수 있습니다."), x, y + 48, w, 12.5f, K.Sub); return; }
            int miss = _mo.Count(m => !m.Good); y += G.Para(miss == 0 ? T("훨씬 많이 지울 수 있던 때가 없었습니다.") : I18n.F("훨씬 많이 지울 수 있던 때 {0}곳입니다. 누르면 그 순간으로 갑니다.", miss), x, y - 4, w, 13.5f, K.Sub) + 10;
            for (int i = 0; i < _mo.Count; i++)
            {
                var m = _mo[i]; bool on = _moAt == i; if (U.Card("mo" + i, x, y, w, 50, out _, on)) Show(i); var c = m.Good ? K.Good : K.Accent; G.Round(x + 10, y + 12, 4, 26, 2, c); G.Text(Store.Time(m.Tick).Split('.')[0], x + 24, y + 25, 14, K.Text, Al.Left, 700);
                G.TextFit(m.Good ? I18n.F("잘 둔 수: {0}칸을 한 번에", m.Cells) : I18n.F("{0}칸을 지울 수 있었습니다", m.Cells), x + 74, y + 17, 14, w - 84, K.Text, Al.Left, 700); G.TextFit(m.Good ? T("이 판에서 가장 크게 지운 수") : I18n.F(m.Held ? "홀드를 써서 · 실제로는 {0}칸" : "실제로는 {0}칸", m.Did), x + 74, y + 35, 12, w - 84, K.Sub); y += 56;
            }
            y += 6; if (_moAt >= 0 && _view != null)
            {
                var m = _mo[_moAt]; if (U.Button("drop", x, y, w / 2 - 4, 40, m.To == null ? "이 수 보기" : _view.Pieces == m.At.Pieces ? "놓아 보기" : "다시 놓아 보기", 1, 13.5f)) { Drop(); if (_view == null) return; } if (U.Button("cont", x + w / 2 + 4, y, w / 2 - 4, 40, "여기서 이어 두기", 0, 13.5f)) { ContinueHere(); return; }
            }
            else if (U.Button("cont", x, y, w, 40, "지금 모습에서 이어 두기", 0, 13.5f)) { ContinueHere(); return; }
            G.Para(T("이어 두기는 연습장에서 열립니다. 되돌리기를 쓸 수 있고 기록에는 남지 않습니다."), x, y + 50, w, 12, K.Sub);
        }
    }
}
