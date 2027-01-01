// 플레이 화면: 한 판 진행 · 옆 정보 · 일시정지 · 결과 · 연습 도구 · 다시 보기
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
    public sealed partial class PlayScreen : Screen
    {
        enum St { Count, Run, Pause, End }
        public Session S; public BoardView V, V2; readonly Config _cfg; readonly Screen _from; Player _p; St _st; double _acc, _count; long _last; float _endT; int _rank; string _file; bool _saved, _settings;
        readonly List<Game> _undo = new List<Game>(); int _undoAt = -1; float _hold; bool _restartHeld; bool _solved, _failed; int _speed = 1; bool _rpPause; static readonly double[] Speeds = { 0.5, 1, 2, 4, 8 }; int _pal; int _palGrain = 1; bool _hint;
        public NetMatch Net => _net; public string Dev => (_net != null ? $"상대 {_net.Link.Peer} 승자 {S.Winner} 같음 {_net.Same} 핑 {_net.PingMs} 상대조각 {S.Foe.Pieces} " : "") + $"{_st} pieces {S.Me.Pieces} lines {S.Me.HalfLines / 2f} score {S.Me.Score} phase {S.Me.Phase}" + (_p != null ? $" replay match {_p.Matches}" : "") + (_file != null ? " saved" : ""); public bool Ended => _st == St.End || S.Ended; public bool Replaying => _p != null; public string File => _file;
        public void SkipCount() => _st = St.Run; public Bot Auto;                                                // 자동 진행 (시험 · 소개 그림)
        Puzzle Pz => _cfg.Mode == Mode.Puzzle ? PuzzleList.All[_cfg.Index] : null; Lesson Ls => _cfg.Mode == Mode.Lesson ? Lesson.All[_cfg.Index] : null; bool CanUndo => _p == null && (_cfg.Mode == Mode.Practice || Pz != null || Ls != null);

        public PlayScreen(Config c, Screen from) { _cfg = c; _from = from; New(); }
        // 사람과 대전: 네트워크(_net) 또는 한 PC 에서 둘이(_two)
        NetMatch _net; bool _two, _menu, _again; readonly Dictionary<int, bool> _down2 = new Dictionary<int, bool>(); public bool Live => (_net != null || _two) && !S.Ended;
        public PlayScreen(NetMatch m, Screen from) { _net = m; _cfg = m.S.Cfg; _from = from; New(); }
        public static PlayScreen Two(Config c, Screen from) => new PlayScreen(c, from, true);
        PlayScreen(Config c, Screen from, bool two) { _two = two; _cfg = c; _from = from; New(); }
        // ═══════════ 어시스트: 마우스(터치)로 가리킨 곳에 맞는 자리로 ═══════════
        readonly Assist _finder = new Assist(); AssistRun _run; List<Place> _all = new List<Place>(), _sug = new List<Place>(), _alts = new List<Place>(); Place _sel; readonly Marks _marks = new Marks(); int _alt, _form = -1, _aKey, _aPiece = -1, _born = -1, _mine = -1; long _bornAt, _click; float _hx = -1, _hy = -1; bool _grab, _byKey, _intro;
        /// <summary>지금 판에서 어시스트를 쓰는가 (사람과의 대전 · 둘이서 · 다시 보기에서는 쓰지 않음)</summary>
        public bool Aid => Opt.cAssist && _p == null && _net == null && !_two && Auto == null; bool AidLive => Aid && _st == St.Run && !_intro && !S.Ended && !_solved && !_failed; public Place Picked => _sel; public bool Busy => _run != null && _run.Busy;
        void Unpick() { _sel = null; _alts = new List<Place>(); _alt = 0; }
        /// <summary>조각 · 판이 바뀔 때마다 놓을 수 있는 자리를 다시 찾음</summary>
        void Seek()
        {
            var m = S.Me; if (m.Pieces != _born) { _born = m.Pieces; _bornAt = App.Now; } if (!AidLive || m.Phase != Phase.Play || !m.HasPiece || _run.Busy) { if (!m.HasPiece || m.Phase != Phase.Play) { _all = _sug = new List<Place>(); _aPiece = -1; Unpick(); } return; }   // 다음 조각이 나올 때까지 앞 조각의 자리를 남기지 않음
            bool same; unchecked
            {
                int piece = ((m.Pieces * 31 + m.Cur.Shape) * 31 + (int)m.Cur.Grain) * 2 + (m.HoldUsed ? 1 : 0); if (piece != _aPiece) { _aPiece = piece; _form = -1; _aKey = 0; _hx = -1; Unpick(); }
                int k = piece * 31 + m.Y; k = k * 31 + m.X; k = k * 31 + m.R; k = k * 31 + _form; k = k * 31 + Opt.cAssistN; k = k * 4 + (m.RiftOn ? 1 : 0) + (m.Instant ? 2 : 0); foreach (byte c in m.G) k = k * 31 + c; if (k == _aKey) return; same = _aKey != 0; _aKey = k;
            }
            _all = _finder.Find(m); var keep = same ? _sug.Select(o => _all.Find(o.Same)).Where(o => o != null).ToList() : null; _sug = keep != null && keep.Count > 0 && keep.Count == _sug.Count ? keep : _finder.Suggest(m, _all, Opt.cAssistN, _form); if (_sel != null) { _alts = _alts.Select(o => _all.Find(o.Same)).Where(o => o != null).ToList(); _sel = _all.Find(_sel.Same); _alt = Math.Max(0, _alts.FindIndex(o => o.Same(_sel))); } if (_sel == null) _hx = -1;
        }
        bool OnBoard(float x, float y) => x > V.X - 30 && x < V.X + V.Bw + 30 && y > V.Y - V.Bh - 40 && y < V.Y + 26;
        void Point(float x, float y)
        {
            _hx = x; _hy = y; if (_all.Count == 0 || !OnBoard(x, y)) { Unpick(); return; } double tx = V.CellX(x), ty = V.CellY(y); int cx = (int)Math.Floor(tx), cy = (int)Math.Floor(ty), c = cx >= 0 && cx < S.Me.W && cy >= 0 && cy < Game.H ? cy * S.Me.W + cx : -1;
            _alts = new List<Place>(); foreach (var p in _sug.Where(p => c >= 0 && p.Has(c)).Concat(_finder.Pick(S.Me, _all, tx, ty, _form))) if (!_alts.Exists(p.Same)) _alts.Add(p); _alt = 0; _sel = _alts.FirstOrDefault();
        }
        void Other(int d) { if (_alts.Count < 2) return; _alt = (_alt + d + _alts.Count) % _alts.Count; _sel = _alts[_alt]; A.Audio.Play(Snd.Focus); }
        /// <summary>조각을 돌리고, 그 방향으로 놓는 자리만 보여 줌</summary>
        void Turn() { if (!S.Me.HasPiece || _run.Busy) return; int r = S.Me.R; S.Tap(Act.Cw); if (S.Me.R != r) Formed(); else A.Audio.Play(Snd.Deny); }
        void Formed() { _form = Assist.Form(S.Me.Cur.Shape, S.Me.R); Unpick(); _aKey = 0; _hx = -1; }
        /// <summary>왼쪽 클릭(떼는 순간) = 놓기 · 오른쪽 = 홀드 · 가운데 = 돌리기 · 휠 = 다른 자리</summary>
        void AidMouse()
        {
            V.Marks = null; if (!AidLive) { _grab = false; _click = 0; return; } Seek(); bool over = OnBoard(U.Mx, U.My); if (U.Mx != _lx || U.My != _ly || U.Pressed) { _lx = U.Mx; _ly = U.My; _byKey = false; }
            if (over && !_byKey && (U.Mx != _hx || U.My != _hy) && !_run.Busy) Point(U.Mx, U.My); else if (!over && _sel != null) { Unpick(); _hx = -1; }
            if (over && U.Wheel != 0) { Other(U.Wheel < 0 ? 1 : -1); U.Wheel = 0; } if (over && U.Right) S.Tap(Act.Hold); if (over && U.Middle) Turn(); if (U.Pressed) _grab = over; if (U.Released) { if (_grab && over) _click = App.Now; _grab = false; }
            // 조각이 저절로 굳은 바로 뒤의 클릭은 앞 조각에 쓰려던 것일 때가 많아 받지 않음. 앞 조각이 가는 중이면 잠깐 기다림
            if (_click != 0) { if (App.Sec(App.Now - _click) > 0.4) _click = 0; else if (!_run.Busy && _sel != null && S.Me.HasPiece && S.Me.Phase == Phase.Play) { bool late = App.Sec(_click - _bornAt) < 0.13 && _mine != S.Me.Pieces - 1 && S.Me.Pieces > 0 && S.Cfg.Gravity != GravityKind.None; _click = 0; if (!late) { var t = _sel; _mine = S.Me.Pieces; Unpick(); _sug = new List<Place>(); _hx = -1; _run.Go(t); } } }
            if (!_byKey && !_run.Busy) { _marks.Some = _sug; _marks.One = _sel; V.Marks = _marks; }
        }
        float _lx = -1, _ly = -1; bool Hit(float x, float y, float w, float h) => AidLive && _hud == null && U.Pressed && U.Mx >= x && U.Mx < x + w && U.My >= y && U.My < y + h;
        void IntroBox()
        {
            Shade(); string[] rows = { "판의 아무 곳이나 클릭하면, 지금 조각이 그곳에 가장 잘 맞는 모양으로 들어갑니다. 놓일 자리가 먼저 보입니다.", "휠을 돌리면 그 근처의 다른 자리, 가운데 단추를 누르면 돌린 모양으로 바뀝니다. 오른쪽 단추는 홀드입니다.", "기운 능력과 홀드 칸은 왼쪽 그림을 클릭해도 됩니다. 키보드도 그대로 함께 쓸 수 있습니다.", "실제로 움직여 갈 수 있는 자리만 나옵니다. 기록은 손으로 둔 판과 따로 남습니다." }; float w = 460, h = 150; foreach (var r in rows) h += Math.Max(30, G.ParaHeight(T(r), w - 90, 14)) + 14;
            float x = W / 2 - w / 2, y = H / 2 - h / 2; G.Round(x, y, w, h, 20, K.Panel); G.Frame(x, y, w, h, 20, K.Accent, 1.5f); G.Text(T("어시스트"), W / 2, y + 38, 23, K.Text, Al.Center, 800); y += 72; for (int i = 0; i < rows.Length; i++) { G.Dot(x + 38, y + 11, 12, K.Accent); G.Text((i + 1).ToString(), x + 38, y + 11, 13, K.OnAccent, Al.Center, 800); y += Math.Max(30, G.Para(T(rows[i]), x + 62, y, w - 90, 14, K.Text)) + 14; } if (U.Button("asok", x + 30, y + 4, w - 60, 48, "시작", 1, 17)) { Kit.Set("assist.seen", true); _intro = false; _last = App.Now; }
        }

        static Config MySpeed() { var c = new Config { Previews = Opt.Previews }; Opt.Speeds(c); return c; }

        public PlayScreen(Replay r, Screen from) { _cfg = r.Cfg; _from = from; _p = new Player(r); Bind(); _st = St.Run; }

        void New()
        {
            var c = _cfg.Mode == Mode.Puzzle || _cfg.Mode == Mode.Lesson ? _cfg : _cfg.Clone(); if (S != null && !Same && _cfg.Mode != Mode.Puzzle && _cfg.Mode != Mode.Lesson) { c = Store.Ready(_cfg); }
            Opt.Speeds(c); if (_net != null) { S = _net.S; _again = false; _menu = false; } else S = new Session(c); if (_two) { var f = S.Start.Clone(); f.Fade = false; S.Foe = new Game(f); S.Foe.Begin(); _down2.Clear(); } if (_start != null) S.Me = _start.Clone(c); Pz?.Apply(S.Me); Ls?.Apply(S.Me); if (_cfg.Mode == Mode.Practice) S.Me.FreeHold = true; if (CanUndo) S.Recording = false;
            _run = new AssistRun(S); _aKey = 0; _aPiece = _born = _mine = -1; _click = 0; Unpick(); if (Aid && !Kit.GetBool("assist.seen", false)) _intro = true; S.Me.Events.Clear(); Bind(); _undo.Clear(); _undoAt = -1; _acc = 0; _endT = 0; _rank = 0; _saved = false; _solved = _failed = false; _hint = false; _last = App.Now;
            _st = CanUndo || Auto != null ? St.Run : St.Count; _count = _net != null ? 3 : 1.5; _hardAt = -1; _copied = 0; FindRival(); Snap(); A.Audio.MusicOn = true; A.Audio.Tension = 0;
        }
        void Bind() { if (_p != null) S = _p.S; if (V == null) V = new BoardView(S.Me); else V.SetGame(S.Me); V.Mute = false; V.OnEvent = Heard; if (S.Foe != null) { if (V2 == null) V2 = new BoardView(S.Foe) { Mute = !_two, Small = !_two }; else V2.SetGame(S.Foe); } else V2 = null; }
        void Heard(Event e) { if (e.T == Ev.Over) A.Audio.Play(Snd.Over); }
        public override void Enter() { _last = App.Now; A.Audio.MusicOn = true; }
        public override void Leave() { A.Audio.MusicOn = false; _moStop = true; if (_net != null) { if (!S.Ended) { S.GiveUp(); _net.Pump(MySpeed()); } _net.Link.Dispose(); } }
        void Snap() { if (!CanUndo || S.Me.Pieces == _undoAt || S.Me.Phase != Phase.Play || !S.Me.HasPiece) return; _undoAt = S.Me.Pieces; _undo.Add(S.Me.Clone()); if (_undo.Count > 300) _undo.RemoveAt(0); }
        void Undo()
        {
            if (!CanUndo || _undo.Count == 0) return; bool moved = S.Me.Pieces > _undo[_undo.Count - 1].Pieces || S.Me.Phase != Phase.Play || !S.Me.HasPiece; if (!moved && _undo.Count > 1) _undo.RemoveAt(_undo.Count - 1);
            _run.Stop(); _aKey = 0; _aPiece = -1; var g = _undo[_undo.Count - 1]; S.Me = g.Clone(); _undoAt = g.Pieces; V.SetGame(S.Me); _solved = _failed = false; _endT = 0; _st = St.Run; A.Audio.Play(Snd.SlotClose);
        }

        // ═══════════ 진행 ═══════════
        public override void Update(long now)
        {
            double dt = App.Sec(now - _last); _last = now; if (_net != null && NetPump()) return; if (dt <= 0) return; if (dt > 0.25 && _net == null) dt = 0.25;
            if (_intro) return; if (_st == St.Count) { int a = (int)Math.Ceiling(_count * 2); _count -= dt; if (_count <= 0) { _st = St.Run; A.Audio.Play(Snd.Go); foreach (var h in _held) S.Press(h); } else if ((int)Math.Ceiling(_count * 2) != a) A.Audio.Play(Snd.Count); return; }
            if (_st != St.Run) return;
            if (_p != null) { if (_view != null) { StepView(dt); return; } if (_rpPause) return; _acc += dt * Spec.TicksPerSec * Speeds[_speed]; while (_acc >= 1) { _acc--; if (!_p.Ended) _p.Step(); } return; }
            if (_solved || _failed) { _acc = 0; return; }
            _acc += dt * Spec.TicksPerSec;
            while (_acc >= 1)
            {
                _acc--; if (S.Ended) continue; Auto?.Step(S.Me); _run.Pump(); S.Step(); Born(); StepRival(); if (CanUndo) { Snap(); Judge(); if (_solved || _failed) break; }
            }
        }
        /// <summary>상대와 주고받기 (화면마다 · 키를 누를 때마다). 상대가 연 새 판으로 바뀌었으면 true</summary>
        bool NetPump()
        {
            bool began = _net.Pump(MySpeed()); if (!began && _again && _net.FoeReady && _net.Link.Host && !_net.Lost) { var c = _cfg.Clone(); c.Seed = (ulong)Guid.NewGuid().GetHashCode() * 7919UL ^ (ulong)DateTime.Now.Ticks; _net.Open(c, MySpeed()); began = true; }
            if (began) { _st = St.Count; New(); U.ResetFocus(); } _net.Link.Flush(); return began;
        }
        void Do2(int act, bool down, long now) { Advance(now); if (_st != St.Run || S.Ended || S.Foe == null) return; if (down) S.Foe.Press((Act)act); else S.Foe.Release((Act)act); }
        /// <summary>퍼즐 · 배우기: 다 됐는지</summary>
        void Judge()
        {
            var g = S.Me; if (g.Phase == Phase.Clearing || g.Pieces == 0) return;
            bool ok = Pz != null ? Puzzle.Solved(g) : Ls != null && Ls.Goal(g);
            if (ok) { _solved = true; Store.MarkDone(Pz != null ? "puzzle" : "lesson", _cfg.Index); A.Audio.Play(Snd.Win); } else if ((Pz != null || Ls != null) && g.Phase >= Phase.Over) { _failed = true; A.Audio.Play(Snd.Deny); }
        }
        void Advance(long now) => Update(now);
        // 저절로 굳은 바로 뒤의 '바로 내리기'는 앞 조각에 쓰려던 것일 때가 많아 잠깐 받지 않음 (스스로 내린 다음 조각은 바로 받음)
        int _hardAt = -1; void Born() { var m = S.Me; if (m.Pieces != _born) { _born = m.Pieces; _bornAt = App.Now; } }
        bool Early() => Opt.cGuard && S.Me.Pieces > 0 && S.Me.Pieces == _born && _hardAt != S.Me.Pieces - 1 && _mine != S.Me.Pieces - 1 && S.Cfg.Gravity != GravityKind.None && App.Sec(App.Now - _bornAt) < 0.13;

        readonly HashSet<Act> _held = new HashSet<Act>();
        void Do(int act, bool down, long now)
        {
            Advance(now);
            if (act < 12) { var a = (Act)act; if (down) _held.Add(a); else _held.Remove(a); if (_p != null || _st != St.Run || _solved || _failed) { if (!down && _p == null) S.Release(a); return; } if (down && a == Act.Hard) { if (Early()) return; _hardAt = S.Me.Pieces; } if (down) { _run.Stop(); S.Press(a); if (Aid) { _byKey = true; if (a >= Act.Cw && a <= Act.Flip && S.Me.HasPiece) Formed(); } } else S.Release(a); if (CanUndo) { Snap(); Judge(); } return; }
            if (act == Input.Undo && down) Undo();
            if (act == Input.Restart) { _restartHeld = down; if (down && CanUndo) { _restartHeld = false; New(); } }
        }
        public override bool KeyDown(Keys k, long now)
        {
            bool play = (_st == St.Run || _st == St.Count) && !(S.Ended && _p == null && !CanUndo); if (_intro) return false; if (k == Keys.None) return play;
            if (_p != null) { if (k == Keys.Space) { if (_view != null) { Unview(); _rpPause = false; } else _rpPause = !_rpPause; return true; } if (k == Keys.Left) { Unview(); Seek(S.Me.Tick - 1200); return true; } if (k == Keys.Right) { Unview(); Seek(S.Me.Tick + 1200); return true; } return false; }
            if (_menu) return false; if (_two) { int b = Input.Find2(k); if (b >= 0) { if (play) Do2(b, true, now); return true; } }
            int a = Input.Find(k); if (a == Input.Pause && play && !_solved) { Pause(); return true; } if (!play) return false; if ((_solved || _failed) && a != Input.Undo && a != Input.Restart) return false;
            if (a >= 0) { Do(a, true, now); return true; } return k != Keys.Escape;
        }
        public override void KeyUp(Keys k, long now) { if (_two) { int b = Input.Find2(k); if (b >= 0) { Do2(b, false, now); return; } } int a = Input.Find(k); if (a >= 0) Do(a, false, now); }
        public override bool PadDown(int bit, long now)
        {
            bool play = (_st == St.Run || _st == St.Count) && !(S.Ended && _p == null && !CanUndo); if (_p != null || !play || _intro) return false; if (_solved || _failed) return false; for (int i = 0; i < Input.Count; i++) if (Input.Pad[i] == bit) { if (i == Input.Pause) Pause(); else if (_two && i < 12) Do2(i, true, now); else Do(i, true, now); return true; }
            return bit <= 8 || bit == 0x1000 || bit == 0x2000;
        }
        public override void PadUp(int bit, long now) { for (int i = 0; i < Input.Count; i++) if (Input.Pad[i] == bit) { if (_two && i < 12) Do2(i, false, now); else Do(i, false, now); } }
        void Pause() { if (_st == St.Pause) return; _run?.Stop(); if (_net != null) { _menu = !_menu; foreach (var h in _held.ToArray()) S.Release(h); _held.Clear(); U.ResetFocus("resume"); return; } S.Me.ReleaseAll(); foreach (var h in _held.ToArray()) S.Release(h); _held.Clear(); _restartHeld = false; _st = St.Pause; U.ResetFocus("resume"); A.Audio.MusicOn = false; }
        void Resume() { _settings = false; _st = CanUndo ? St.Run : St.Count; _count = 1; _last = App.Now; A.Audio.MusicOn = true; Opt.Cache(); _aKey = 0; if (Aid && !Kit.GetBool("assist.seen", false)) _intro = true; S.Tune(Opt.Hund(Opt.Das), Opt.Hund(Opt.Move), Opt.Hund(Opt.Soft)); }
        public override void Blur() { if (_p == null && _net == null && Auto == null && Opt.AutoPause && (_st == St.Run || _st == St.Count) && !S.Ended && !CanUndo) Pause(); foreach (var h in _held.ToArray()) S.Release(h); _held.Clear(); }
        public override void Back() { if (_intro) { A.Go(_from); return; } if (_net != null && !S.Ended) { Pause(); return; } if (_p != null || _st == St.End || _solved || _failed) { A.Go(_from); return; } if (_st == St.Pause) Resume(); else Pause(); }
        void Seek(int t) { _p.SeekTo(Math.Max(0, t)); Bind(); _acc = 0; }
        void Finish()
        {
            _saved = true; if (_p != null || CanUndo || Auto != null || _two) { if (_two) A.Audio.Play(Snd.Win); return; } _rank = Store.Finish(S, out _file, _daily, _ticket == null); if (S.Winner == 1 || S.Me.Phase == Phase.Done) A.Audio.Play(Snd.Win); if (_two) _rank = 0;
        }

        // ═══════════ 그리기 ═══════════
        public override void Draw(float dt)
        {
            if (_restartHeld) { _hold += dt / 0.5f; if (_hold >= 1) { _hold = 0; _restartHeld = false; New(); } } else _hold = Math.Max(0, _hold - dt * 4);
            bool modal = _st == St.Pause || _st == St.End || _menu || _intro || ((_solved || _failed) && _endT > 0.5f); U.Disabled = modal;
            var g = S.Me; bool rev = _p != null && _rtab == 1, vs = S.Foe != null && !rev || _rival != null; float low = _p != null ? 62 : 0, bottom = H - 34 - low, cell = Math.Min((H - 96 - low) / 24.4f, (W - 560) / Math.Max(12, g.W)); float cx = _two ? W / 2 - Math.Min(W * 0.21f, 230) : vs ? W * 0.40f : W / 2; if (_two) cell = Math.Min(cell, (Math.Min(W * 0.42f, 460) - 44) / g.W);
            V.Place(G, cx, bottom, cell); A.Tiles.Prepare(G, K, (int)Math.Round(V.Cell * G.S), Opt.cPatterns); V.Events(A);
            if (_cfg.Mode == Mode.Four) Walls();
            AidMouse(); ShowSpot(); V.Draw(A, dt); V.Warm(G, K); A.Audio.Tension += ((float)Math.Max(0, Math.Min(1, (g.TopRow() - 3) / 14f)) - A.Audio.Tension) * Math.Min(1, dt * 1.5f);
            Next(cx); float side = Math.Max(V.Bw / 2 + 40, 165 + 24); LeftPanel(cx - side); float rx = cx + side + 4;
            if (_two)
            {
                float cb = W - cx; var main = A.Tiles; V2.Place(G, cb, bottom, cell); V2.Events(A); V2.Draw(A, dt); _hud = S.Foe; _hv = V2; Next(cb); LeftPanel(cb + side + 176); _hud = null; _hv = null; A.Tiles = main; G.Text(T("왼쪽 · 키보드"), cx, V.Y + 20, 13, K.Sub, Al.Center, 600); G.Text(T(Input.PadOn ? "오른쪽 · 게임패드 · 숫자판" : "오른쪽 · 숫자판"), cb, V.Y + 20, 13, K.Sub, Al.Center, 600);
            }
            else if (_rival != null) DrawRival(rx, bottom);
            else if (vs)
            {
                float c2 = V.Cell * 0.62f; V2.Place(G, rx + 170 + c2 * S.Foe.W / 2, bottom - 40, c2); var main = A.Tiles; A.Tiles = A.Tiles2; A.Tiles.Prepare(G, K, (int)Math.Round(V2.Cell * G.S), Opt.cPatterns); V2.Events(A); V2.Draw(A, dt); A.Tiles = main;
                G.TextFit(_net != null ? _net.Link.Peer + (_net.PingMs >= 0 ? "  " + _net.PingMs + " ms" : "") : I18n.F("컴퓨터 {0}단계", _cfg.Foe), V2.X + V2.Bw / 2, V2.Y + 24, 14, 200, K.Sub, Al.Center, 600);
            }
            if (_p != null) { ReviewPanel(rx); if (A.Cur != this) return; } else if (_cfg.Mode == Mode.Practice) PracticePanel(rx); else if (Ls != null) LessonPanel(rx); else if (!_two) Stats(rx, vs ? 150 : 210);
            if (_p != null) ReplayBar();
            if (_st == St.Count) { int n = (int)Math.Ceiling(_count * 2); G.Text(n > 0 ? n.ToString() : "", cx, V.Y - V.Bh * 0.55f, 72, K.Text, Al.Center, 800); }
            if (_restartHeld && _net != null) _restartHeld = false; if (_hold > 0.02f) { G.Round(cx - 90, H / 2 - 40, 180, 80, 14, Gfx.A(K.Panel, 0.95f)); G.Arc(cx - 56, H / 2, 18, _hold, K.Accent, 5); G.Text(T("다시 시작"), cx - 26, H / 2, 15, K.Text, Al.Left, 600); }
            if (S.Ended && !CanUndo) { if (!_saved) Finish(); _endT += dt; if (_endT > 0.9f && _st != St.End && _p == null) { _st = St.End; A.Audio.MusicOn = false; U.ResetFocus("again"); } }
            U.Disabled = false; if (_solved || _failed) { _endT += dt; if (_endT > 0.5f) SolvedBox(cx); }
            if (_st == St.Pause) PauseBox(); if (_st == St.End) ResultBox(); else if (_menu && _net != null) NetMenu(); if (_intro) IntroBox();
        }

        void Walls()
        {
            float c = V.Cell; for (int y = 0; y < 14; y++) for (int s = 0; s < 2; s++) for (int x = 0; x < 4; x++) { float px = s == 0 ? V.X - 6 - (x + 1) * c : V.X + V.Bw + 6 + x * c; int m = (x > 0 ? (s == 0 ? 2 : 1) : 0) | (x < 3 ? (s == 0 ? 1 : 2) : 0) | 4 | (y > 0 ? 8 : 0); A.Tiles.Draw(G, px, V.Y - (y + 1) * c, c, Grain.Rubble, m, false, 0.42f * (1 - y / 14f)); }
        }

        /// <summary>다음 조각: 판 위에 가로로 흐르는 띠. 왼쪽 끝이 바로 다음</summary>
Game _hud; BoardView _hv; string Lab(Act a) => _hud != null ? Input.Label2(a) : Input.Label(a);
        void Next(float cx)
        {
            var g = _hud ?? _view ?? S.Me; int n = Math.Min(S.Cfg.Mode == Mode.Puzzle || S.Cfg.Mode == Mode.Lesson ? 7 : S.Cfg.Previews, g.Queue.Count); float w = Math.Max((_hv ?? V).Bw + 20, 330), y = Math.Max(30, V.Y - V.Bh - V.Cell * 2.3f - 24), x = cx - w / 2; if (S.Cfg.Previews == 0 && n == 0) return;
            G.Round(x, y - 25, w, 50, 14, Gfx.A(K.Panel, 0.92f)); G.Frame(x, y - 25, w, 50, 14, K.Edge); float slot = (w - 52) / Math.Max(5, n); G.Text(T("다음"), x + 24, y, 12, K.Sub, Al.Center, 700);
            for (int i = 0; i < n; i++) A.Tiles.Piece(G, g.Queue[i], x + 48 + (i + 0.5f) * slot, y, Math.Min(i == 0 ? 14 : 11.5f, (slot - 5) / Spec.Wide[g.Queue[i].Shape]), i == 0 ? 1 : Math.Max(0.45f, 0.9f - i * 0.1f));
        }

        void LeftPanel(float right)
        {
            var g = _hud ?? _view ?? S.Me; float w = 176, x = right - w, y = 96; 
            if (!S.Cfg.NoHold)
            {
                G.Text(T("홀드"), x, y - 14, 13, K.Sub, Al.Left, 700); G.Text(Lab(Act.Hold), x + w, y - 14, 12, K.Sub, Al.Right);
                for (int i = 0; i < 3; i++)
                {
                    bool open = i < g.SlotsOpen; if (!open && !S.Cfg.GrainOn) continue; float h = i == 0 ? 74 : 56, bx = x, by = y + (i == 0 ? 0 : 82), bw = i == 0 ? w : (w - 8) / 2; if (i == 2) bx += bw + 8; if (open && Hit(bx, by, bw, h)) { for (int j = 0; j < 3 && g.Sel != i; j++) S.Tap(Act.Slot); S.Tap(Act.Hold); }
                    G.Round(bx, by, bw, h, 12, Gfx.A(K.Panel, open ? 0.95f : 0.4f)); G.Frame(bx + 0.5f, by + 0.5f, bw - 1, h - 1, 12, open && g.SlotsOpen > 1 && g.Sel == i ? K.Accent : K.Edge, open && g.SlotsOpen > 1 && g.Sel == i ? 2 : 1);
                    if (!open) { G.TextFit(T("울림으로 열림"), bx + bw / 2, by + h / 2, 11, bw - 10, Gfx.A(K.Sub, 0.7f), Al.Center); continue; }
                    var s = g.Slots[i]; if (s.Full)
                    {
                        A.Tiles.Piece(G, s.P, bx + bw / 2, by + h / 2 - (S.Cfg.GrainOn ? 5 : 0), i == 0 ? 17 : 12.5f, g.HoldUsed && !g.FreeHold ? 0.45f : 1);
                        if (S.Cfg.GrainOn) for (int k = 0; k < Spec.RipeAge; k++) G.Round(bx + bw / 2 - 36 + k * 9, by + h - 10, 7, 4, 2, k < s.Age ? K.Grain[4] : K.Edge);
                    }
                }
                if (g.SlotsOpen > 1) { G.Text(I18n.F("덤 칸 {0}조각", g.ExtraLeft), x, y + 152, 12, K.Sub); G.Text(I18n.F("{0} 칸 바꾸기", Lab(Act.Slot)), x + w, y + 152, 12, K.Sub, Al.Right); }
            }
            if (S.Cfg.GrainOn)
            {
                string[] nm = { "기울이기", "뿌리내리기", "짓누르기" }; float gy = y + 196; G.Text(T("기운"), x, gy - 18, 13, K.Sub, Al.Left, 700);
                for (int i = 0; i < 3; i++)
                {
                    float cy = gy + 30 + i * 66, q = g.Charge[i + 1]; bool ready = q >= Spec.Cost, armed = i == 1 && g.RootArmed || i == 2 && g.CrushArmed; var c = K.Grain[i + 1]; if (Hit(x, cy - 29, w, 58)) S.Tap((Act)((int)Act.Water + i));
                    G.Round(x, cy - 29, w, 58, 29, Gfx.Mix(Gfx.A(K.Panel, 0.95f), c, armed ? 0.45f : ready ? 0.16f : 0)); G.Ring(x + 29, cy, 21, K.Edge, 5); G.Arc(x + 29, cy, 21, q >= Spec.Cost ? 1 : q / (float)Spec.Cost, c, 5); if (q > Spec.Cost) G.Arc(x + 29, cy, 15, (q - Spec.Cost) / (float)Spec.Cost, Gfx.A(c, 0.75f), 3);
                    G.Text(ready ? Lab((Act)((int)Act.Water + i)) : q.ToString(), x + 29, cy, ready ? 15 : 12, ready ? K.Text : K.Sub, Al.Center, 700); G.TextFit(T(nm[i]), x + 62, cy - 9, 14, w - 74, ready ? K.Text : K.Sub, Al.Left, 700);
                    string sub = armed ? "준비됨 · 다시 누르면 취소" : i == 0 ? (g.Facing < 0 ? "← 왼쪽으로 몰기" : "오른쪽으로 몰기 →") : i == 1 ? "아래 빈칸 채우기" : "두 줄 파고들기"; G.TextFit(T(sub), x + 62, cy + 10, 11.5f, w - 74, K.Sub);
                }
                if (S.Cfg.Rift)
                {
                    float ry = gy + 218; bool on = g.RiftOn; G.TextFit(on ? I18n.F("갈라짐 — {0}조각 남음", g.RiftCount) : I18n.F("갈라짐까지 {0}조각", g.RiftCount), x, ry, 13, w, on || g.RiftCount <= Spec.RiftWarn ? K.Bad : K.Sub, Al.Left, 600);
                    float full = on ? Spec.RiftLen : Spec.RiftEvery; G.Round(x, ry + 14, w, 5, 2.5f, K.Edge); G.Round(x, ry + 14, w * Math.Min(1, g.RiftCount / full), 5, 2.5f, on ? K.Bad : K.Accent);
                }
            }
            if (S.Cfg.Mirror) G.Text(I18n.F("거울까지 {0}조각", g.MirrorLeft), x, y + 446, 13, g.MirrorLeft <= 2 ? K.Bad : K.Sub, Al.Left, 600);
        }

        void Row(float x, ref float y, float w, string name, string val, bool big = false) { G.Text(T(name), x, y, 12.5f, K.Sub, Al.Left, 600); if (big) { y += 28; Deco.Num(G, K, val, x, y, 32, w, K.Text); y += 40; } else { G.Text(val, x + w, y, 15, K.Text, Al.Right, 700); y += 26; } }
        public static string ModeName(Config c) { switch (c.Mode) { case Mode.Endless: return "끝없이"; case Mode.Sprint: return "줄 빨리 지우기"; case Mode.Timed: return "제한 시간"; case Mode.Four: return c.Challenge ? "4와이드 도전" : "4와이드 연습"; case Mode.Survive: return "버티기"; case Mode.Puzzle: return "퍼즐"; case Mode.Versus: return "대전"; case Mode.Practice: return "연습장"; case Mode.Quad: return "4칸 조각만"; case Mode.Penta: return "5칸 조각만"; case Mode.Orders: return "주문"; default: return "배우기"; } }
        void Stats(float x, float w)
        {
            var g = _hud ?? _view ?? S.Me; var c = _cfg; float y = _top; G.TextFit(Menu.Title(c), x, y, 19, w, K.Text, Al.Left, 800); if (_daily > 0 || _ticket != null) { y += 24; G.TextFit(_ticket != null ? I18n.F("도전장 목표 {0}", Store.Show(c.Mode, _ticket.Value)) : I18n.F("{0} 오늘의 판", DailyScreen.Nice(Daily.Date(_daily), false)), x, y, 13.5f, w, K.Accent, Al.Left, 700); } y += 34; string time = Store.Time(g.Tick);
            switch (c.Mode)
            {
                case Mode.Sprint: Row(x, ref y, w, "남은 줄", Math.Max(0, c.Goal - g.HalfLines / 2f).ToString("0.#"), true); Row(x, ref y, w, "시간", time, true); break;
                case Mode.Timed: Row(x, ref y, w, "남은 시간", Store.Time(Math.Max(0, c.Seconds * 240 - g.Tick)), true); Row(x, ref y, w, "점수", g.Score.ToString("#,0"), true); break;
                case Mode.Four: Row(x, ref y, w, "이어 지우기", g.Streak.ToString(), true); if (c.Challenge) { G.Text(T("쉼"), x, y, 12.5f, K.Sub, Al.Left, 600); for (int i = 0; i < 3; i++) G.Dot(x + w - 12 - i * 22, y, 7, i < g.Rests ? K.Accent : K.Edge); y += 26; } Row(x, ref y, w, "최고", g.BestStreak.ToString()); break;
                case Mode.Survive: Row(x, ref y, w, "버틴 시간", time, true); G.Round(x, y, w, 6, 3, K.Edge); G.Round(x, y, w * g.RiseLeft / Math.Max(1, g.RiseTotal), 6, 3, K.Bad); G.Text(T("다음 줄이 올라올 때까지"), x, y + 18, 11.5f, K.Sub); y += 44; Row(x, ref y, w, "점수", g.Score.ToString("#,0")); break;
                case Mode.Versus: Row(x, ref y, w, "시간", time, true); Row(x, ref y, w, "보낸 줄", g.SentTotal.ToString()); Row(x, ref y, w, "받을 줄", g.Incoming.Sum().ToString()); break;
                case Mode.Orders: Row(x, ref y, w, "점수", g.Score.ToString("#,0"), true); Orders(x, ref y, w, g); Row(x, ref y, w, "단계", g.Level.ToString()); break;
                case Mode.Puzzle: Row(x, ref y, w, "퍼즐", Puzzles.Place(c.Index), true); G.Para(T(Puzzles.Hint(Pz.Kind)), x, y - 6, w, 13.5f, K.Sub); y += G.ParaHeight(T(Puzzles.Hint(Pz.Kind)), w, 13.5f) + 12; Row(x, ref y, w, "남은 조각", (g.Queue.Count + (g.HasPiece ? 1 : 0) + g.Slots.Count(s => s.Full)).ToString()); if (U.Button("undo", x, y, w, 36, T("되돌리기") + "  " + Input.Label(Input.Undo), 0, 13)) Undo(); y += 42; if (U.Button("re", x, y, w, 36, T("처음부터") + "  " + Input.Label(Input.Restart), 0, 13)) New(); y += 42; if (U.Button("hint", x, y, w, 36, _hint ? "답 숨기기" : "답 한 수 보기", 0, 13)) _hint = !_hint; if (_hint) HintMove(x, y + 44, w); return;
                default: Row(x, ref y, w, "점수", g.Score.ToString("#,0"), true); Row(x, ref y, w, "단계", g.Level.ToString()); break;
            }
            if (c.Mode != Mode.Sprint) Row(x, ref y, w, "줄", (g.HalfLines / 2f).ToString("0.#")); if (c.Endless) Row(x, ref y, w, "시간", time); Row(x, ref y, w, "조각", g.Pieces.ToString()); if (c.Mode != Mode.Four) Row(x, ref y, w, "이어 지우기", g.Streak.ToString());
            if (g.Tick > 480) Row(x, ref y, w, "1초에 놓은 조각", (g.Pieces * 240.0 / g.Tick).ToString("0.00")); if (S.Cfg.GrainOn) { Row(x, ref y, w, "녹인 칸", g.Dissolved.ToString()); Row(x, ref y, w, "울림", g.Echoes.ToString()); }
            if (_best == null) { var q = c.Clone(); q.Assist = S.Cfg.Assist || Aid; _best = (_daily > 0 ? Store.DayBest(_daily, q.Assist) : _ticket != null ? null : Store.Best(q.Key())) ?? new Rec { Value = -1 }; } if (_best.Value >= 0) { y += 8; G.Line(x, y - 8, x + w, y - 8, K.Edge); y += 8; Row(x, ref y, w, _daily > 0 ? "이 날의 최고" : "내 최고 기록", Store.Show(c.Mode, _best.Value)); }
            string v = Menu.VariantText(S.Cfg); if (v.Length > 0) G.Para(v, x, y, w, 12, K.Sub);
        }
        Rec _best; float _top = 96;
        void HintMove(float x, float y, float w)
        {
            // 처음 상태에서 답대로 온 만큼의 다음 수
            var ans = Pz.Answer.Split(' '); int i = S.Me.Pieces; G.Para(i < ans.Length ? Puzzles.Explain(ans[i]) : "", x, y, w, 13, K.Text); y += 62; G.Para(T("처음부터 답대로 두었을 때의 다음 수입니다."), x, y, w, 11.5f, K.Sub);
        }

        // ── 배우기 ──
        void LessonPanel(float x)
        {
            float w = Math.Min(330, W - x - 30), y = 96; G.Text(I18n.F("배우기 {0} / {1}", _cfg.Index + 1, Lesson.All.Length), x, y, 13, K.Accent, Al.Left, 700); y += 30; G.TextFit(T(Ls.Title), x, y, 24, w, K.Text, Al.Left, 800); y += 26; y += G.Para(T(Ls.Text), x, y, w, 14.5f, K.Text) + 18;
            string goal = T(Ls.GoalText); float gh = G.ParaHeight(goal, w - 32, 15, 700); G.Round(x, y, w, gh + 40, 12, Gfx.Mix(K.Panel, K.Accent, 0.16f)); G.Text(T("목표"), x + 16, y + 17, 12, K.Accent, Al.Left, 700); G.Para(goal, x + 16, y + 28, w - 32, 15, K.Text, Al.Left, 700); y += gh + 58;
            string[] ks = Keys4(_cfg.Index); foreach (var s in ks) { var p = s.Split('|'); int a = int.Parse(p[0]); string l = Input.Label(a); float kw = Math.Max(30, G.Measure(l, 13, 700) + 18); G.Round(x, y - 13, kw, 26, 7, K.Panel2); G.Frame(x, y - 13, kw, 26, 7, K.Edge); G.Text(l, x + kw / 2, y, 13, K.Text, Al.Center, 700); G.Text(T(Input.ActNames[a]), x + kw + 12, y, 13.5f, K.Sub); y += 32; }
            y += 4; if (U.Button("undo", x, y, w / 2 - 5, 36, T("되돌리기") + "  " + Input.Label(Input.Undo), 0, 13)) Undo(); if (U.Button("re", x + w / 2 + 5, y, w / 2 - 5, 36, T("처음부터") + "  " + Input.Label(Input.Restart), 0, 13)) New();
        }
        static string[] Keys4(int i) { switch (i) { case 0: return new[] { "0", "1", "2", "3" }; case 1: return new[] { "4", "5", "6", "3" }; case 5: return new[] { "0", "1", "9" }; case 6: return new[] { "10", "3" }; case 7: return new[] { "11", "3" }; case 8: return new[] { "7", "8" }; default: return new[] { "4", "5", "3", "7" }; } }
        void SolvedBox(float cx)
        {
            bool les = Ls != null; int nx = les ? (_cfg.Index + 1 < Lesson.All.Length ? _cfg.Index + 1 : -1) : Puzzles.Next(_cfg.Index); bool last = nx < 0; float w = 340, h = _solved ? 190 : 150, x = cx - w / 2, y = H / 2 - h / 2; if (U.Focus != "next" && U.Focus != "same" && U.Focus != "list" && U.KeyMode) U.Focus = "next"; G.Round(x, y, w, h, 18, K.Panel); G.Frame(x, y, w, h, 18, _solved ? K.Accent : K.Edge, 2);
            G.Text(T(_solved ? (les ? "잘했어요!" : "모두 비웠습니다!") : "조각이 떨어졌습니다"), cx, y + 40, 23, K.Text, Al.Center, 800);
            if (_solved) { if (U.Button("next", x + 30, y + 74, w - 60, 44, last ? "끝! 돌아가기" : "다음", 1)) { if (last) A.Go(_from); else { var c = les ? Lesson.All[nx].Config(nx) : PuzzleList.All[nx].Config(nx); A.Go(new PlayScreen(c, _from)); } } if (U.Button("same", x + 30, y + 128, 135, 38, "다시 하기", 0, 13)) New(); if (U.Button("list", x + w - 165, y + 128, 135, 38, "목록", 0, 13)) A.Go(_from); }
            else { if (U.Button("next", x + 30, y + 80, 135, 42, "되돌리기", 1)) Undo(); if (U.Button("same", x + w - 165, y + 80, 135, 42, "처음부터")) New(); }
        }

        // ── 연습장 도구 ──
        int _six; int[] Shapes() => S.Cfg.Set == SetKind.Six ? (_six == 1 ? Enumerable.Range(Spec.Six0, 60).ToArray() : Spec.Bags[0]) : Spec.Bags[(int)S.Cfg.Set].Distinct().ToArray();
        void PracticePanel(float x)
        {
            var g = S.Me; float w = Math.Min(300, W - x - 24), y = 88; G.Text(T("연습장"), x, y, 19, K.Text, Al.Left, 800); G.Text(T("조각을 눌러 바꾸세요"), x + w, y, 12, K.Sub, Al.Right); y += 24; var ps = Shapes(); if (S.Cfg.Set == SetKind.Six) { if (U.Choice("six", x, y, w, null, new[] { "2 ~ 5칸", "6칸" }, ref _six, (w - 12) / 2)) { } y += 44; }
            int per = ps.Length > 40 ? 10 : 7; float gp = per == 10 ? 3 : 5, cw = (w - gp * (per - 1)) / per, rh = per == 10 ? 25 : 37;
            for (int i = 0; i < ps.Length; i++) { int sh = ps[i]; float px = x + i % per * (cw + gp), py = y + i / per * (rh + gp); bool hit = U.Card("p" + sh, px, py, cw, rh, out _, g.HasPiece && g.Cur.Shape == sh); A.Tiles.Piece(G, new Piece(sh, (Grain)_palGrain), px + cw / 2, py + rh / 2, per == 10 ? 3.9f : 6.2f); if (hit) { g.SetPiece(new Piece(sh, (Grain)_palGrain)); _pal = sh; } }
            y += (ps.Length + per - 1) / per * (rh + gp) + 8;
            int gr = _palGrain - 1; if (U.Choice("grain", x, y, w, null, new[] { "물결", "나뭇결", "돌결", "온결" }, ref gr, (w - 12) / 4)) { _palGrain = gr + 1; g.SetPiece(new Piece(g.Cur.Shape, (Grain)_palGrain)); }
            y += 50; if (U.Button("undo", x, y, w / 2 - 4, 36, T("되돌리기") + "  " + Input.Label(Input.Undo), 0, 13)) Undo(); if (U.Button("re", x + w / 2 + 4, y, w / 2 - 4, 36, T("처음부터") + "  " + Input.Label(Input.Restart), 0, 13)) New();
            y += 42; if (U.Button("fill", x, y, w / 2 - 4, 36, "기운 채우기", 0, 13)) for (int i = 1; i < 4; i++) g.Charge[i] = Spec.Cap; if (U.Button("wipe", x + w / 2 + 4, y, w / 2 - 4, 36, "판 비우기", 0, 13)) { Array.Clear(g.G, 0, g.G.Length); Array.Clear(g.Id, 0, g.Id.Length); g.FindBonds(); }
            y += 46; bool f = S.Cfg.Gravity != GravityKind.None; if (U.Toggle("grav", x, y, w, "저절로 내려오기", null, ref f)) S.Cfg.Gravity = f ? GravityKind.Normal : GravityKind.None; y += 42; bool r = g.RiftOn; if (U.Toggle("rift", x, y, w, "판 갈라 두기", null, ref r)) { g.RiftOn = r; g.RiftCount = 9999; }
            y += 42; bool h = !g.FreeHold; if (U.Toggle("hold1", x, y, w, "홀드는 조각마다 한 번", null, ref h)) g.FreeHold = !h; y += 54;
            Row(x, ref y, w, "줄", (g.HalfLines / 2f).ToString("0.#")); Row(x, ref y, w, "이어 지우기", g.Streak.ToString()); Row(x, ref y, w, "녹인 칸 · 울림", g.Dissolved + " · " + g.Echoes);
        }

        // ── 다시 보기 ──
        void ReplayBar()
        {
            float w = 560, x = W / 2 - w / 2, y = H - 74; G.Round(x, y, w, 56, 16, Gfx.A(K.Panel, 0.97f)); G.Frame(x, y, w, 56, 16, K.Edge); if (U.Button("rp", x + 10, y + 10, 64, 36, _view != null ? "계속" : _p.Ended ? "처음부터" : _rpPause ? "계속" : "멈춤", 1, 13)) { if (_view != null) { Unview(); _rpPause = false; } else if (_p.Ended) { Seek(0); _rpPause = false; } else _rpPause = !_rpPause; }
            float bx = x + 88, bw = w - 330; float v = S.Me.Tick; G.Round(bx, y + 25, bw, 6, 3, K.Edge); G.Round(bx, y + 25, bw * v / Math.Max(1, _p.R.Ticks), 6, 3, K.Accent); if (U.Down && U.Mx >= bx && U.Mx <= bx + bw && U.My > y + 8 && U.My < y + 48) { int t = (int)((U.Mx - bx) / bw * _p.R.Ticks); if (Math.Abs(t - S.Me.Tick) > 60) { Unview(); Seek(t); } } if (_mo != null) foreach (var m in _mo) G.Dot(bx + bw * m.Tick / Math.Max(1, _p.R.Ticks), y + 17, 3, m.Good ? K.Good : K.Accent);
            G.Text(Store.Time((int)v), bx + bw + 10, y + 28, 12.5f, K.Sub); if (U.Choice("sp", x + w - 178, y + 8, 172, null, new[] { "½", "1", "2", "4", "8" }, ref _speed, 32)) { }
        }

        /// <summary>네트워크 대전 중 메뉴: 게임은 멈추지 않음</summary>
        void NetMenu()
        {
            Shade(); float w = 320, x = W / 2 - w / 2, y = H / 2 - 110; G.Round(x - 26, y - 20, w + 52, 236, 20, K.Panel); G.Frame(x - 26, y - 20, w + 52, 236, 20, K.Edge); G.Text(T("게임은 계속되고 있습니다"), W / 2, y + 16, 18, K.Text, Al.Center, 800);
            if (U.Button("resume", x, y + 46, w, 46, "계속하기", 1)) _menu = false; if (U.Button("quit", x, y + 104, w, 42, "항복하기")) { _menu = false; S.GiveUp(); } if (U.Button("leave", x, y + 156, w, 38, "나가기", 2, 13)) A.Go(_from);
        }
        void Shade() => G.Rect(0, 0, W, H, Gfx.A(K.Bg, 0.72f));
        void PauseBox()
        {
            Shade(); if (_settings) { SettingsScreen.Panel(this, W / 2 - 340, 70, 680, H - 170); if (U.Button("sclose", W / 2 - 90, H - 76, 180, 44, "닫기", 1)) { _settings = false; U.ResetFocus("resume"); } return; }
            float w = 300, x = W / 2 - w / 2, y = H / 2 - 170; G.Round(x - 26, y - 26, w + 52, 380, 20, K.Panel); G.Frame(x - 26, y - 26, w + 52, 380, 20, K.Edge); G.Text(T("일시정지"), W / 2, y + 14, 24, K.Text, Al.Center, 800); G.Text(Menu.Title(_cfg), W / 2, y + 44, 13, K.Sub, Al.Center);
            if (U.Button("resume", x, y + 70, w, 46, "계속하기", 1)) Resume(); if (U.Button("again", x, y + 126, w, 42, "다시 시작")) New(); if (U.Button("set", x, y + 176, w, 42, "설정")) { _settings = true; U.ResetFocus(); } if (_cfg.Endless || _cfg.Mode == Mode.Survive || _cfg.Mode == Mode.Four) { if (U.Button("giveup", x, y + 226, w, 42, "여기서 끝내고 기록하기")) { S.GiveUp(); _st = St.Run; } }
            if (U.Button("quit", x, y + 276, w, 42, "그만두기")) A.Go(_from);
        }
        void ResultBox()
        {
            Shade(); var g = S.Me; var c = _cfg; float w = 460, h = 430, x = W / 2 - w / 2, y = H / 2 - h / 2; G.Round(x, y, w, h, 20, K.Panel); G.Frame(x, y, w, h, 20, _rank == 1 ? K.Accent : K.Edge, _rank == 1 ? 2 : 1);
            string t = _two ? (S.Winner == 1 ? "왼쪽이 이겼습니다!" : S.Winner == 2 ? "오른쪽이 이겼습니다!" : "비겼습니다") : c.Mode == Mode.Versus ? (S.Winner == 1 ? "이겼습니다!" : S.Winner == 3 ? "비겼습니다" : "졌습니다") : c.Mode == Mode.Sprint ? (g.Phase == Phase.Done ? "다 지웠습니다!" : "막혔습니다") : c.Mode == Mode.Timed && g.Phase == Phase.Done ? "시간 끝!" : c.Mode == Mode.Four ? "이어 지우기 끝" : "막혔습니다"; G.Text(T(t), W / 2, y + 40, 25, K.Text, Al.Center, 800);
            string tag = S.Cfg.Assist ? " · " + T("어시스트") : ""; bool cnt = Store.Counts(S); Deco.Num(G, K, cnt || c.Mode == Mode.Four ? Store.Show(c.Mode, Store.ValueOf(S)) : c.Mode == Mode.Sprint ? I18n.F("{0}줄 남음", Math.Max(0, c.Goal - g.Lines)) : Store.Time(g.Tick), W / 2, y + 88, 42, w - 50, _rank == 1 ? K.Accent : K.Text, Al.Center);
            if (_ticket != null) { int q = DareResult(); G.TextFit(I18n.F(q > 0 ? "도전장을 이겼습니다! (목표 {0})" : q == 0 ? "도전장과 똑같습니다! (목표 {0})" : "도전장 목표 {0} 에는 못 미쳤습니다", Store.Show(c.Mode, _ticket.Value)) + tag, W / 2, y + 124, 15, w - 40, q >= 0 ? K.Good : K.Sub, Al.Center, 700); } else if (_rank == 1) G.Text(T(_daily > 0 ? "이 날의 새 기록!" : "새 기록!") + tag, W / 2, y + 124, 15, K.Accent, Al.Center, 700); else if (_rank > 0) G.Text(I18n.F("내 기록 {0}위", _rank) + tag, W / 2, y + 124, 14, K.Sub, Al.Center, 600); else if (S.Cfg.Assist) G.Text(T("어시스트로 둔 판"), W / 2, y + 124, 14, K.Sub, Al.Center, 600);
            float ry = y + 156, cw = (w - 90) / 2; float a = ry, b = ry; Row(x + 32, ref a, cw, "점수", g.Score.ToString("#,0")); Row(x + 32, ref a, cw, "줄", (g.HalfLines / 2f).ToString("0.#")); Row(x + 32, ref a, cw, "조각", g.Pieces.ToString()); Row(x + 32, ref a, cw, "1초에 놓은 조각", (g.Pieces * 240.0 / Math.Max(1, g.Tick)).ToString("0.00"));
            float x2 = x + 58 + cw; Row(x2, ref b, cw, "가장 길게 이어 지우기", g.BestStreak.ToString()); Row(x2, ref b, cw, "녹인 칸", g.Dissolved.ToString()); Row(x2, ref b, cw, "울림 · 최고", g.Echoes + " · " + g.BestEcho); Row(x2, ref b, cw, "능력 · 끼움", g.Skills + " · " + g.Tucks);
            if (_net != null) { if (_net.Lost) G.TextFit(T(_net.Why), W / 2, y + h - 122, 15, w - 64, K.Sub, Al.Center, 600); else if (U.Button("again", x + 32, y + h - 146, w - 64, 48, _again ? "상대를 기다리는 중…" : _net.FoeReady ? "상대가 다시 하자고 합니다 — 받기" : "다시 하기", _again ? 2 : 1, 16) && !_again) { _again = true; _net.Ready(); } } else if (U.Button("again", x + 32, y + h - 146, w - 64, 48, "다시 하기", 1, 16)) New(); float bw = (w - 64 - 24) / 4; if (U.Button("watch", x + 32, y + h - 86, bw, 42, "다시 보기", _file == null ? 2 : 0, 14) && _file != null) Watch(_file, _from); if (U.Button("review", x + 32 + bw + 8, y + h - 86, bw, 42, "복기", _file == null ? 2 : 0, 14) && _file != null) Watch(_file, _from, true); bool dare = CanDare; if (_copied > 0) _copied -= U.Dt; if (U.Button("dare", x + 32 + (bw + 8) * 2, y + h - 86, bw, 42, _copied > 0 ? "복사함 ✓" : "도전장", dare ? 0 : 2, 14)) { if (dare) CopyDare(); else A.Audio.Play(Snd.Deny); } if (U.Button("quit", x + 32 + (bw + 8) * 3, y + h - 86, bw, 42, "나가기", 0, 14)) A.Go(_from);
            if (_saved && !_two && _p == null) G.Text(I18n.F("+{0} 코인 · 모두 {1}", Store.LastCoins, Store.Coins.ToString("#,0")), W / 2, y + h - 22, 13, K.Accent, Al.Center, 700);
            _best = null;
        }
        public static void Watch(string file, Screen from, bool review = false) { try { var p = new PlayScreen(Replay.Load(Path.Combine(Store.ReplayDir, file)), from); if (review) p.OpenReview(); App.I.Go(p); } catch (Exception e) { Kit.Log("다시 보기 열기 실패: " + e.Message); App.I.Audio.Play(Snd.Deny); } }
    }

    public static class Puzzles
    {
        public static readonly string[] Kinds = { "plain", "bond", "rift", "tilt", "root", "crush" };
        public static string KindName(string k) => k == "plain" ? "기본" : k == "bond" ? "덩이" : k == "rift" ? "갈라짐" : k == "tilt" ? "기울이기" : k == "root" ? "뿌리" : "짓누르기";
        /// <summary>같은 묶음 안에서 몇 번째 / 모두 · 다음 퍼즐 (없으면 -1)</summary>
        public static string Place(int i) { var f = PuzzleList.All[i].Set; int at = 0, n = 0; for (int k = 0; k < PuzzleList.All.Length; k++) if (PuzzleList.All[k].Set == f) { n++; if (k <= i) at++; } return at + " / " + n; }
        public static int Next(int i) { for (int k = i + 1; k < PuzzleList.All.Length; k++) if (PuzzleList.All[k].Set == PuzzleList.All[i].Set) return k; return -1; }
        public static string Hint(string k) => k == "plain" ? "조각을 모두 써서 판을 완전히 비우세요. 결 규칙은 꺼져 있습니다." : k == "bond" ? "같은 결 열두 칸을 이어 덩이째 녹여야 판이 비워집니다." : k == "rift" ? "판이 갈라져 있습니다. 여섯 칸짜리 반 줄씩 지워집니다." : k == "tilt" ? "물결 기운이 한 번 있습니다. 언제 어느 쪽으로 기울일지 고르세요." : k == "root" ? "나뭇결 기운이 한 번 있습니다. 어느 조각에 뿌리를 내릴지 고르세요." : "돌결 기운이 한 번 있습니다. 어디를 짓누를지 고르세요.";
        public static string Explain(string m)
        {
            var l = new List<string>(); int i = 0; for (; i < m.Length; i++) { char c = m[i]; if (c == 'H') l.Add(I18n.T("홀드")); else if (c == '<') l.Add(I18n.T("왼쪽으로 기울이기")); else if (c == '>') l.Add(I18n.T("오른쪽으로 기울이기")); else if (c == 'W') l.Add(I18n.T("뿌리내리기")); else if (c == 'C') l.Add(I18n.T("짓누르기")); else break; }
            var q = m.Substring(i).Split('.'); if (q[0] != "0") l.Add(I18n.F("오른쪽으로 {0}번 돌리기", q[0])); l.Add(I18n.F("왼쪽 끝을 {0}번째 칸에 놓기", int.Parse(q[1]) + 1)); return string.Join(" → ", l);
        }
    }
}
