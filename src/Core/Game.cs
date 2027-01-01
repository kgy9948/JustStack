// 판 하나의 규칙: 이동 · 회전 · 고정 · 홀드 · 줄 지우기 · 결 이음(덩이) · 울림 · 기운 능력 · 묵힘 · 갈라짐
using System;
using System.Collections.Generic;

namespace StackNow.Core
{
    public enum Ev { Move, Rotate, Land, Lock, Hard, Hold, Slot, Wave, Collapse, Tuck, Tilt, Root, Crush, Arm, Deny, RiftWarn, RiftOpen, RiftClose, SlotOpen, SlotClose, Ripe, Rise, LevelUp, Clean, Mirror, Over, Done, Attack, StreakEnd, BondMade, Rest, Shake, Rub, Pip, OrderDone, OrderMiss }
    public struct Event { public Ev T; public int A, B, C; }
    public enum Phase { Play, Clearing, Over, Done }

    public struct Piece { public int Shape; public Grain Grain; public Piece(int s, Grain g) { Shape = s; Grain = g; } }
    public struct Slot { public bool Full; public Piece P; public int Age; }

    public sealed class Game
    {
        public readonly Config Cfg;
        public readonly int W; public const int H = Spec.Rows;
        // 판
        public byte[] G; public int[] Id; public int[] Born;      // 결 · 조각 번호(그림 이어 붙이기) · 놓인 때
        public bool[] Bond;                                        // 덩이에 든 칸
        public bool[] Mask;                                        // 지금 지워지는 칸
        // 떨어지는 조각
        public Piece Cur; public int X, Y, R; public bool HasPiece;
        int _fall, _lock, _resets, _lowest, _up; public bool Grounded; bool _lastRot;
        public int LockLeft => _lock;
        // 대기열 · 홀드
        public readonly List<Piece> Queue = new List<Piece>(40);
        public Slot[] Slots = new Slot[3]; public int SlotsOpen = 1, Sel, ExtraLeft; public bool HoldUsed;
        // 기운
        public int[] Charge = new int[4]; public bool RootArmed, CrushArmed; public int Facing = 1;
        // 갈라짐
        public bool RiftOn; public int RiftCount; bool _hand;                   // 열리거나 닫힐 때까지 남은 조각
        // 손끝 (폰 전용 기믹)
        public int Pips = 1, PipGain, RubLeft, RubAt = -1; int _rubGrain, _rubHold; public bool Rubbing => RubAt >= 0;
        // 상태
        public Phase Phase = Phase.Play; public int Tick, Wait, WaitTotal, Wave;
        public int Level = 1, HalfLines, Pieces, Streak, BestStreak, Rests, Removed, LastGain;
        public long Score; public int Tucks, Cleans, Dissolved, Skills, Echoes, BestEcho, SentTotal, Inputs, MaxLines;
        public int Lines => HalfLines / 2;
        int _turnHalf, _turnCells, _turnMelt; bool _turnTuck;
        public int MirrorLeft = Spec.MirrorEvery;
        // 올라오는 줄
        public int RiseLeft, RiseTotal; public readonly List<int> Incoming = new List<int>();
        public OrderBook Orders; int _ordered = -1; readonly int[] _turnGrain = new int[6];   // 주문 모드
        int _hole = -1; public int OutAttack;                       // 상대에게 보낼 줄 (Session 이 가져감)
        public Rng Rng, RiseRng; int _nextId = 1;
        public bool FixedQueue, FreeHold;                           // 퍼즐 · 연습
        public readonly List<Event> Events = new List<Event>(64);
        // 입력
        readonly bool[] _down = new bool[14]; int _dir, _das, _arr, _soft; int _preRot, _preX; bool _preHold; List<int> _six = new List<int>();

        public Game(Config c)
        {
            Cfg = c; W = c.Width; int n = W * H;
            G = new byte[n]; Id = new int[n]; Born = new int[n]; Bond = new bool[n]; Mask = new bool[n]; _src = new int[n];
            Rng = new Rng(c.Seed); RiseRng = new Rng(c.Seed ^ 0x5bd1e995UL);
            RiftCount = Spec.RiftEvery;
            if (c.Mode == Mode.Four) { StartFour(); Rests = c.Challenge ? 2 : 0; }
            if (c.Mode == Mode.Survive) { RiseTotal = RiseLeft = RiseInterval(); }
            if (c.Mode == Mode.Timed) Level = 3; if (c.Mode == Mode.Survive || c.Mode == Mode.Versus) Level = 2;
            if (c.Mode == Mode.Orders) Orders = new OrderBook(c.Seed, W);
        }
        Game(Config c, int w) { Cfg = c; W = w; _src = new int[w * H]; }

        /// <summary>지금 판을 통째로 복제. as 를 주면 그 규칙으로 이어 둠 (복기에서 이어 두기)</summary>
        public Game Clone(Config to = null)
        {
            var g = new Game(to ?? Cfg, W)
            {
                G = (byte[])G.Clone(), Id = (int[])Id.Clone(), Born = (int[])Born.Clone(), Bond = (bool[])Bond.Clone(), Mask = (bool[])Mask.Clone(),
                Cur = Cur, X = X, Y = Y, R = R, HasPiece = HasPiece, _fall = _fall, _lock = _lock, _resets = _resets, _lowest = _lowest, _up = _up, Grounded = Grounded, _lastRot = _lastRot,
                Slots = (Slot[])Slots.Clone(), SlotsOpen = SlotsOpen, Sel = Sel, ExtraLeft = ExtraLeft, HoldUsed = HoldUsed, Charge = (int[])Charge.Clone(), RootArmed = RootArmed, CrushArmed = CrushArmed, Facing = Facing,
                RiftOn = RiftOn, RiftCount = RiftCount, Phase = Phase, Tick = Tick, Wait = Wait, WaitTotal = WaitTotal, Wave = Wave, Level = Level, HalfLines = HalfLines, Pieces = Pieces, Streak = Streak, BestStreak = BestStreak, Rests = Rests,
                Removed = Removed, LastGain = LastGain, Score = Score, Tucks = Tucks, Cleans = Cleans, Dissolved = Dissolved, Skills = Skills, Echoes = Echoes, BestEcho = BestEcho, SentTotal = SentTotal, Inputs = Inputs, MaxLines = MaxLines,
                _turnHalf = _turnHalf, _turnMelt = _turnMelt, _turnCells = _turnCells, _turnTuck = _turnTuck, MirrorLeft = MirrorLeft, RiseLeft = RiseLeft, RiseTotal = RiseTotal, _hole = _hole, OutAttack = OutAttack, Rng = Rng, RiseRng = RiseRng, _nextId = _nextId, FixedQueue = FixedQueue, FreeHold = FreeHold, _hand = _hand, Pips = Pips, PipGain = PipGain, RubLeft = RubLeft, RubAt = RubAt, _rubGrain = _rubGrain, _rubHold = _rubHold,
            };
            g.Orders = to == null || to.Mode == Mode.Orders ? Orders?.Clone() : null; g._ordered = _ordered; Array.Copy(_turnGrain, g._turnGrain, 6); Array.Copy(_segRow, g._segRow, _segRow.Length); Array.Copy(_src, g._src, _src.Length); g._settled = _settled; g.BondCount = BondCount;
            g._six.AddRange(_six); g.Queue.AddRange(Queue); g.Incoming.AddRange(Incoming);
            return g;
        }

        void Emit(Ev t, int a = 0, int b = 0, int c = 0) { if (Events.Count < 512) Events.Add(new Event { T = t, A = a, B = b, C = c }); }
        public int At(int x, int y) => y * W + x;
        public bool Filled(int x, int y) => x < 0 || x >= W || y < 0 || (y < H && G[y * W + x] != 0);

        // ═══════════ 가방 ═══════════
        public void FillQueue(int want)
        {
            if (FixedQueue) return;
            while (Queue.Count < want)
            {
                var bag = Spec.Bags[(int)Cfg.Set]; if (Cfg.Set == SetKind.Six) bag = WithSix(bag); int n = bag.Length;
                var s = new int[n]; var g = new int[n];
                int off = n % 3 == 0 ? 0 : Rng.Next(3);
                for (int i = 0; i < n; i++) { s[i] = bag[i]; g[i] = 1 + (i + off) % 3; }
                for (int i = n - 1; i > 0; i--) { int j = Rng.Next(i + 1); int t = s[i]; s[i] = s[j]; s[j] = t; j = Rng.Next(i + 1); t = g[i]; g[i] = g[j]; g[j] = t; }
                for (int i = 0; i < n; i++) Queue.Add(new Piece(s[i], Cfg.GrainOn ? (Grain)g[i] : (Grain)(1 + s[i] % 3)));
            }
        }

        /// <summary>여섯 칸 조각은 60가지를 섞어 두고 차례로 여덟 개씩</summary>
        int[] WithSix(int[] b)
        {
            var r = new int[b.Length + Spec.SixPer]; Array.Copy(b, r, b.Length);
            for (int i = 0; i < Spec.SixPer; i++)
            {
                if (_six.Count == 0) { for (int k = Spec.Six0; k < Spec.Count; k++) _six.Add(k); for (int k = _six.Count - 1; k > 0; k--) { int j = Rng.Next(k + 1), t = _six[k]; _six[k] = _six[j]; _six[j] = t; } }
                r[b.Length + i] = _six[_six.Count - 1]; _six.RemoveAt(_six.Count - 1);
            }
            return r;
        }

        void StartFour()
        {
            // 네 칸 너비: 다섯 칸을 깔고 시작 (어느 조각이든 이어 갈 길이 있는 모양 가운데 하나)
            string[] a = { "###.|##..", "###.|#..#", "##.#|##..", ".###|..##", "#.##|..##", "###.|.##." };
            var p = a[Rng.Next(a.Length)].Split('|');
            for (int y = 0; y < 2; y++) for (int x = 0; x < 4; x++) if (p[y][x] == '#') Put(x, y, Grain.Rubble, 0);
        }

        public void Put(int x, int y, Grain g, int id) { int i = At(x, y); G[i] = (byte)g; Id[i] = id; Born[i] = Tick; }

        // ═══════════ 조각 ═══════════
        public bool Fits(int shape, int r, int x, int y)
        {
            var c = Spec.Cells[shape][r & 3];
            for (int i = 0; i < c.Length; i++) if (y + c[i].Y >= H || Filled(x + c[i].X, y + c[i].Y)) return false;
            return true;
        }

        public void Begin() { FillQueue(8); if (!HasPiece && Phase == Phase.Play) Spawn(); }

        void Spawn()
        {
            FillQueue(8);
            HoldUsed = false;
            if (Queue.Count == 0 && _preHold == false)
            {
                // 퍼즐: 남은 조각이 없으면 홀드에서 꺼냄
                for (int i = 0; i < SlotsOpen; i++) if (Slots[i].Full) { var p = Slots[i].P; Slots[i] = default(Slot); Enter(p); return; }
                HasPiece = false; Phase = Phase.Done; Emit(Ev.Done); return;
            }
            if (Queue.Count == 0) { _preHold = false; Spawn(); return; }
            var q = Queue[0]; Queue.RemoveAt(0); FillQueue(8);
            Enter(q);
            if (_preHold && Phase == Phase.Play) { _preHold = false; DoHold(); }
        }

        void Enter(Piece p)
        {
            Cur = p; R = 0; HasPiece = true; _fall = 0; _lock = 0; _resets = 0; _up = 0; Grounded = false; _lastRot = false;
            int n = Spec.Box[p.Shape]; X = (W - n + (W - n) % 2 * (Facing > 0 ? 1 : -1)) / 2;
            if (Spec.Wide[p.Shape] > W) R = 1;           // 판보다 넓은 조각은 세워서
            int low = 9; foreach (var c in Spec.Cells[p.Shape][R]) low = Math.Min(low, c.Y);
            Y = Spec.Visible - low; _lowest = Y;
            if (_preRot != 0) { int d = (R + _preRot) & 3; _preRot = 0; if (Fits(p.Shape, d & 3, X, Y)) R = d & 3; }
            if (!Fits(p.Shape, R, X, Y)) { if (Fits(p.Shape, R, X, Y + 1)) Y++; else { GameOver(); return; } }
            int f = FallNow(); if (f != 0 && f != int.MaxValue && Fits(p.Shape, R, X, Y - 1)) Y--;
            CheckGround(false);
            if (_preX != 0) { int k = _preX; _preX = 0; for (; k != 0 && TryMove(Math.Sign(k)); k -= Math.Sign(k)) { } }
        }

        /// <summary>연습: 지금 조각을 바꿈</summary>
        public void SetPiece(Piece p) { if (Phase == Phase.Play && HasPiece) Enter(p); }
        public float FallPart { get { int f = FallNow(); if (_down[(int)Act.Soft]) { if (Cfg.Rule >= 2) return Phase != Phase.Play || Grounded || Cfg.Soft100 == 0 ? 0 : Math.Min(1, _soft / 24000f); f = Math.Min(f, Cfg.SoftArr); } return f <= 1 || f == int.MaxValue || Grounded || Phase != Phase.Play ? 0 : (float)_fall / f; } }
        public int CrushSink() { int y = GhostY(), k = 0; for (; k < Spec.CrushDepth; k++) foreach (var p in Spec.Cells[Cur.Shape][R]) if (y - k + p.Y - 1 < 0) return k; return k; }
        public bool Held(Act a) => _down[(int)a];

        void GameOver() { Phase = Phase.Over; HasPiece = HasPiece && Fits(Cur.Shape, R, X, Y); Emit(Ev.Over); }
        public void GiveUp() { if (Phase < Phase.Over) GameOver(); }

        /// <summary>이 조각이 위로 밀린 횟수 · 저절로 바닥까지 떨어지는 빠르기인가 (자리 찾기)</summary>
        public int UpKicks => _up; public bool Instant => FallNow() == 0;
        int FallNow()
        {
            switch (Cfg.Gravity)
            {
                case GravityKind.None: return int.MaxValue;
                case GravityKind.Instant: return 0;
                case GravityKind.Slow: { int f = Spec.FallTicks(Level); return f == 0 ? 1 : f * 2; }
                case GravityKind.Fast: { int f = Spec.FallTicks(Level + 6); return f; }
            }
            return Spec.FallTicks(Level);
        }

        public int GhostY() { int y = Y; while (Fits(Cur.Shape, R, X, y - 1)) y--; return y; }

        bool TryMove(int dx)
        {
            if (!HasPiece || !Fits(Cur.Shape, R, X + dx, Y)) return false;
            X += dx; _lastRot = false; Touched(); return true;
        }
        void Touched()
        {
            // 버티기: 움직이면 다시 시작 (조각마다 정해진 횟수만)
            if (Grounded && _resets < Spec.LockResets) { _resets++; _lock = 0; }
            CheckGround(true);
        }
        void CheckGround(bool sound)
        {
            if (!HasPiece) return;
            if (Y < _lowest) { _lowest = Y; _resets = 0; _lock = 0; }
            bool g = !Fits(Cur.Shape, R, X, Y - 1);
            if (g && !Grounded && sound) Emit(Ev.Land);
            Grounded = g;
        }

        public bool Rotate(int q)
        {
            if (!HasPiece) return false;
            int d = q == 1 ? 1 : q == 3 ? -1 : Facing;
            int nr = (R + q) & 3;
            for (int i = 0; i < Spec.Kicks.Length; i++)
            {
                int kx = Spec.Kicks[i][0] * d, ky = Spec.Kicks[i][1];
                if (ky > 0 && _up >= Spec.UpKicks) continue;
                if (!Fits(Cur.Shape, nr, X + kx, Y + ky)) continue;
                if (ky > 0) _up++;
                X += kx; Y += ky; R = nr; _lastRot = true; Touched(); Emit(Ev.Rotate, i); return true;
            }
            return false;
        }

        // ═══════════ 입력 ═══════════
        public void Press(Act a)
        {
            if (_down[(int)a] || Phase >= Phase.Over) return;
            _down[(int)a] = true; Inputs++;
            if (a == Act.Left || a == Act.Right)
            {
                _dir = a == Act.Left ? -1 : 1; Facing = _dir; _das = 0; _arr = 0;
                if (Phase == Phase.Play) { if (TryMove(_dir)) Emit(Ev.Move); } else if (Cfg.Rule >= 2 && Phase == Phase.Clearing && Math.Abs(_preX + _dir) < W) _preX += _dir;   // 지우는 동안 누른 이동은 다음 조각에
                return;
            }
            if (Phase == Phase.Clearing)
            {
                // 지워지는 동안 누른 회전 · 홀드는 다음 조각에 바로 적용
                if (a == Act.Cw) _preRot = (_preRot + 1) & 3; else if (a == Act.Ccw) _preRot = (_preRot + 3) & 3; else if (a == Act.Flip) _preRot = (_preRot + 2) & 3;
                else if (a == Act.Hold) _preHold = true; else if (a == Act.Slot) CycleSlot(); else if (a == Act.Wood || a == Act.Stone) Skill(a);
                return;
            }
            switch (a)
            {
                case Act.Cw: Rotate(1); break;
                case Act.Ccw: Rotate(3); break;
                case Act.Flip: Rotate(2); break;
                case Act.Hard: HardDrop(); break;
                case Act.Hold: DoHold(); break;
                case Act.Slot: CycleSlot(); break;
                case Act.Water: case Act.Wood: case Act.Stone: Skill(a); break;
                case Act.Shake: Shake(); break;
                case Act.Split: Split(); break;
            }
        }
        public void Release(Act a)
        {
            _down[(int)a] = false;
            if (a == Act.Left && _dir < 0) { _dir = _down[(int)Act.Right] ? 1 : 0; _das = 0; _arr = 0; if (_dir != 0) Facing = _dir; }
            if (a == Act.Right && _dir > 0) { _dir = _down[(int)Act.Left] ? -1 : 0; _das = 0; _arr = 0; if (_dir != 0) Facing = _dir; }
        }
        public void ReleaseAll() { for (int i = 0; i < 14; i++) if (_down[i]) Release((Act)i); }

        public void HardDrop()
        {
            if (!HasPiece) return;
            int y = GhostY(); int d = Y - y; if (d > 0) _lastRot = false;
            Y = y; Emit(Ev.Hard, d, Cur.Shape * 4 + R, (X + 16) * 64 + y + 16); LockPiece();   // B · C 는 자취 그리기용
        }

        void CycleSlot()
        {
            if (SlotsOpen < 2) { Emit(Ev.Deny); return; }
            Sel = (Sel + 1) % SlotsOpen; Emit(Ev.Slot, Sel);
        }

        void DoHold()
        {
            if (!HasPiece || Cfg.NoHold || (HoldUsed && !FreeHold)) { Emit(Ev.Deny); return; }
            var old = Slots[Sel]; var mine = Cur;
            if (!old.Full && FixedQueue && Queue.Count == 0) { Emit(Ev.Deny); return; }
            Slots[Sel] = new Slot { Full = true, P = mine, Age = mine.Grain == Grain.Wild ? Spec.RipeAge : 0 };
            Emit(Ev.Hold, Sel);
            if (old.Full) Enter(old.P); else { var q = Queue[0]; Queue.RemoveAt(0); FillQueue(8); Enter(q); }
            HoldUsed = true;
        }

        // ═══════════ 기운 능력: 옮기기(물결) · 채우기(나뭇결) · 부수기(돌결) ═══════════
        void Skill(Act a)
        {
            int g = a == Act.Water ? 1 : a == Act.Wood ? 2 : 3;
            if (!Cfg.GrainOn) { Emit(Ev.Deny); return; }
            if (g == 2 && RootArmed) { RootArmed = false; Charge[2] = Math.Min(Spec.Cap, Charge[2] + Spec.Cost); Emit(Ev.Arm, 2, 0); return; }
            if (g == 3 && CrushArmed) { CrushArmed = false; Charge[3] = Math.Min(Spec.Cap, Charge[3] + Spec.Cost); Emit(Ev.Arm, 3, 0); return; }
            if (Charge[g] < Spec.Cost || (g == 1 && !Tilt(_dir != 0 ? _dir : Facing))) { Emit(Ev.Deny, g); return; }
            Charge[g] -= Spec.Cost;
            if (g == 1) Skills++;
            if (g == 2) { RootArmed = true; Emit(Ev.Arm, 2, 1); }
            if (g == 3) { CrushArmed = true; Emit(Ev.Arm, 3, 1); }
        }

        // ═══════════ 손끝: 문지르기 · 털기 · 가르기 (폰의 터치 · 흔들기 · 두 손가락) ═══════════
        bool PipReady() { if (Cfg.Touch && Cfg.GrainOn && Pips > 0 && Phase == Phase.Play && HasPiece) return true; Emit(Ev.Deny); return false; }

        /// <summary>쌓인 칸에 손가락을 댐: 그 결로 문지르기 시작 (칠하기 전에는 손끝을 쓰지 않음)</summary>
        public bool RubStart(int cell)
        {
            if (cell < 0 || cell >= W * H || Rubbing || !PipReady()) return false; int g = G[cell]; if (g < 1 || g > 3) return false;
            RubAt = cell; _rubGrain = g; RubLeft = Spec.RubCells; _rubHold = Spec.RubHold; Inputs++; return true;
        }
        /// <summary>옆 칸으로 끌기: 다른 결이나 자갈이면 처음 칸의 결로 물듦</summary>
        public bool RubTo(int cell)
        {
            if (!Rubbing || cell < 0 || cell >= W * H || G[cell] == 0) return false; int dx = Math.Abs(cell % W - RubAt % W), dy = Math.Abs(cell / W - RubAt / W); if (dx + dy != 1) return false;
            if (G[cell] != _rubGrain && G[cell] != (byte)Grain.Wild)
            {
                if (RubLeft <= 0) return false; if (RubLeft == Spec.RubCells) { Pips--; Skills++; }
                RubLeft--; G[cell] = (byte)_rubGrain; Id[cell] = Id[RubAt]; FindBonds(); Emit(Ev.Rub, cell, _rubGrain, RubLeft);
            }
            RubAt = cell; return true;
        }
        public void RubEnd() { RubAt = -1; }

        /// <summary>털기: 위쪽 여섯 줄의 칸이 세로줄마다 빈칸으로 내려앉음. 찬 줄은 다음 조각을 놓을 때 지워짐</summary>
        void Shake()
        {
            if (!PipReady()) return; int top = TopRow(), lo = Math.Max(0, top - Spec.TiltRows + 1), moved = 0;
            for (int x = 0; x < W; x++)
            {
                int w = lo; for (int y = lo; y <= top; y++) { int i = At(x, y); if (G[i] == 0) continue; if (w != y) { int j = At(x, w); G[j] = G[i]; Id[j] = Id[i]; Born[j] = Born[i]; G[i] = 0; Id[i] = 0; moved++; } w++; }
            }
            if (moved == 0) { Emit(Ev.Deny); return; }
            Pips--; Skills++; FindBonds(); BumpPiece(); Emit(Ev.Shake, moved, top);
        }
        /// <summary>가르기: 판을 바로 둘로 갈라 여덟 조각 동안 반 줄씩 지움</summary>
        void Split()
        {
            if (W < 8 || RiftOn) { Emit(Ev.Deny); return; } if (!PipReady()) return;
            Pips--; Skills++; _hand = true; RiftOn = true; RiftCount = Spec.HandRift; Emit(Ev.RiftOpen, 1);
        }

        public int TopRow() { for (int y = H - 1; y >= 0; y--) for (int x = 0; x < W; x++) if (G[At(x, y)] != 0) return y; return -1; }

        /// <summary>기울이기: 맨 위에서 여섯 줄의 칸을 한쪽으로 몰아 빈칸을 반대쪽에 모은다 (갈라져 있으면 반쪽마다)</summary>
        public bool Tilt(int dir)
        {
            int top = TopRow(); if (top < 0) return false;
            bool moved = false; int parts = RiftOn ? 2 : 1, pw = W / parts;
            for (int y = top; y > top - Spec.TiltRows && y >= 0; y--)
                for (int p = 0; p < parts; p++)
                {
                    int a = p * pw, b = a + pw - 1, w = dir < 0 ? a : b;
                    for (int x = dir < 0 ? a : b; x >= a && x <= b; x -= dir)
                    {
                        int i = At(x, y); if (G[i] == 0) continue;
                        if (x != w) { int j = At(w, y); G[j] = G[i]; Id[j] = Id[i]; Born[j] = Born[i]; G[i] = 0; Id[i] = 0; moved = true; }
                        w -= dir;
                    }
                }
            if (!moved) return false;
            FindBonds(); BumpPiece(); Emit(Ev.Tilt, dir, top); return true;
        }
        void BumpPiece()
        {
            if (!HasPiece) return;
            while (!Fits(Cur.Shape, R, X, Y)) { Y++; if (Y >= H) { GameOver(); return; } }
            CheckGround(false);
        }

        // ═══════════ 고정 ═══════════
        void LockPiece()
        {
            if (!HasPiece) return;
            var c = Spec.Cells[Cur.Shape][R];
            _turnTuck = !Fits(Cur.Shape, R, X - 1, Y) && !Fits(Cur.Shape, R, X + 1, Y) && !Fits(Cur.Shape, R, X, Y + 1);
            if (CrushArmed)
            {
                // 짓누르기: 바닥까지 최대 두 줄 더 파고들며 겹치는 칸을 부숨
                CrushArmed = false; Skills++; int broke = 0, sank = 0;
                for (int k = 0; k < Spec.CrushDepth; k++)
                {
                    bool ok = true; foreach (var p in c) if (Y + p.Y - 1 < 0) ok = false;
                    if (!ok) break;
                    Y--; sank++;
                    foreach (var p in c) { int i = At(X + p.X, Y + p.Y); if (G[i] != 0) { G[i] = 0; Id[i] = 0; broke++; } }
                }
                Emit(Ev.Crush, broke, sank);
            }
            int id = _nextId++; bool above = true;
            foreach (var p in c) { Put(X + p.X, Y + p.Y, Cur.Grain, id); if (Y + p.Y < Spec.Visible) above = false; }
            if (RootArmed)
            {
                // 뿌리내리기: 조각 바로 아래 빈칸을 칸마다 최대 네 칸 채움
                RootArmed = false; Skills++; int grew = 0;
                foreach (var p in c)
                {
                    int x = X + p.X, y = Y + p.Y - 1;
                    for (int k = 0; k < Spec.RootDepth && y >= 0 && G[At(x, y)] == 0; k++, y--) { Put(x, y, Grain.Wood, id); grew++; }
                }
                Emit(Ev.Root, grew, X);
            }
            RubEnd(); HasPiece = false; Pieces++; Array.Clear(_turnGrain, 0, 6); _turnHalf = 0; _turnCells = 0; _turnMelt = 0; Wave = 0; LastGain = 0;
            Emit(Ev.Lock, X, Y);
            if (_turnTuck) { Tucks++; Score += 100; Emit(Ev.Tuck); }
            for (int i = 0; i < SlotsOpen; i++) if (Slots[i].Full && Cfg.GrainOn)
                {
                    if (++Slots[i].Age == Spec.RipeAge && Slots[i].P.Grain != Grain.Wild) { Slots[i].P.Grain = Grain.Wild; Emit(Ev.Ripe, i); }
                }
            FindBonds();
            if (above) { if (!StartWave()) GameOver(); return; }
            if (!StartWave()) EndTurn();
        }

        // ═══════════ 덩이 ═══════════
        [ThreadStatic] static int[] _stack; [ThreadStatic] static int[] _mark; [ThreadStatic] static int _stamp;
        public int BondCount;
        public void FindBonds()
        {
            int n = W * H; int before = BondCount; BondCount = 0;
            Array.Clear(Bond, 0, n);
            if (!Cfg.GrainOn) return;
            if (_stack == null || _stack.Length < n) { _stack = new int[n]; _mark = new int[n]; _stamp = 0; }
            for (int g = 1; g <= 3; g++)
            {
                _stamp++;
                for (int i = 0; i < n; i++)
                {
                    if (G[i] != g || _mark[i] == _stamp) continue;
                    int size = Flood(i, g);
                    if (size >= Spec.BondSize) { BondCount++; for (int k = 0; k < size; k++) Bond[_stack[k]] = true; }
                }
            }
            if (BondCount > before) Emit(Ev.BondMade);
        }
        /// <summary>같은 결(온결 포함)로 이어진 칸을 _stack 앞쪽에 모음</summary>
        int Flood(int start, int g)
        {
            int head = 0, tail = 0; _stack[tail++] = start; _mark[start] = _stamp;
            while (head < tail)
            {
                int i = _stack[head++], x = i % W;
                if (x > 0) Visit(i - 1, g, ref tail); if (x < W - 1) Visit(i + 1, g, ref tail);
                if (i >= W) Visit(i - W, g, ref tail); if (i + W < W * H) Visit(i + W, g, ref tail);
            }
            return tail;
        }
        void Visit(int j, int g, ref int tail) { if (_mark[j] != _stamp && (G[j] == g || G[j] == (byte)Grain.Wild)) { _mark[j] = _stamp; _stack[tail++] = j; } }

        // ═══════════ 지우기 · 울림 ═══════════
        bool SegFull(int y, int a, int b) { int o = y * W; for (int x = a; x < b; x++) if (G[o + x] == 0) return false; return true; }

        public int SegRowsLow, SegRowsHigh;
        bool StartWave()
        {
            int half = 0, n = W * H; Array.Clear(Mask, 0, n); SegRowsLow = H; SegRowsHigh = -1;
            for (int y = 0; y < H; y++)
            {
                if (RiftOn)
                {
                    for (int p = 0; p < 2; p++) if (SegFull(y, p * W / 2, (p + 1) * W / 2)) { half++; Mark(y, p * W / 2, (p + 1) * W / 2); }
                }
                else if (SegFull(y, 0, W)) { half += 2; Mark(y, 0, W); }
                else if (_settled && W >= 8)
                {
                    for (int p = 0; p < 2; p++) if (SegFull(y, p * W / 2, (p + 1) * W / 2) && Fresh(y, p * W / 2, (p + 1) * W / 2)) { half++; Mark(y, p * W / 2, (p + 1) * W / 2); }
                }
            }
            _settled = false;
            if (half == 0) return false;
            Wave++;
            int cells = 0, extra = 0;
            for (int i = 0; i < n; i++) if (Mask[i]) cells++;
            if (Cfg.GrainOn && BondCount > 0)
            {
                // 지워지는 줄에 걸린 덩이는 통째로 사라짐
                for (int g = 1; g <= 3; g++)
                {
                    _stamp++;
                    for (int i = 0; i < n; i++)
                    {
                        if (G[i] != g || !Bond[i] || _mark[i] == _stamp) continue;
                        int size = Flood(i, g); bool hit = false;
                        for (int k = 0; k < size && !hit; k++) hit = Mask[_stack[k]] && InSeg(_stack[k]);
                        if (hit) for (int k = 0; k < size; k++) if (!Mask[_stack[k]]) { Mask[_stack[k]] = true; extra++; }
                    }
                }
            }
            int total = cells + extra;
            if (Gone.Count > 2000) Gone.Clear(); for (int i = 0; i < n; i++) if (Mask[i]) Gone.Add(i | G[i] << 12 | (InSeg(i) ? 0 : 1 << 16));
            for (int i = 0; i < n; i++) if (Mask[i]) { Gain(G[i]); _turnGrain[G[i]]++; }
            HalfLines += half; _turnHalf += half; _turnCells += total; Removed += total; Dissolved += extra; _turnMelt += extra;
            if (Cfg.Touch && Cfg.GrainOn) { PipGain += total; while (PipGain >= Spec.PipEvery) { PipGain -= Spec.PipEvery; if (Pips < Spec.PipMax) { Pips++; Emit(Ev.Pip, Pips); } } }
            int pts = total * (5 * half + 10 * (Wave - 1)) * (10 + Math.Min(Streak, 10)) / 10;
            Score += pts; LastGain += pts;
            if (Wave > 1) { Echoes++; BestEcho = Math.Max(BestEcho, Wave); }
            Emit(Ev.Wave, Wave, half, extra);
            WaitTotal = Wait = !Cfg.GrainOn ? 0 : Cfg.Rule >= 2 ? (Wave > 1 ? 24 : extra > 0 ? 12 : 0) : Wave == 1 && extra == 0 ? 30 : 66;
            Phase = Phase.Clearing;
            if (Wait == 0) FinishWave();
            return true;
        }
        readonly bool[] _segRow = new bool[H * 2];
        void Mark(int y, int a, int b)
        {
            if (SegRowsHigh < 0) Array.Clear(_segRow, 0, _segRow.Length);
            SegRowsLow = Math.Min(SegRowsLow, y); SegRowsHigh = Math.Max(SegRowsHigh, y);
            for (int x = a; x < b; x++) Mask[y * W + x] = true;
            if (a == 0) _segRow[y * 2] = true; if (b == W) _segRow[y * 2 + 1] = true;
        }
        // 내려앉을 때 칸마다 원래 있던 줄. 서로 다른 줄에서 온 칸으로 새로 맞춰진 반 줄은 울림으로 지워짐
        readonly int[] _src; bool _settled; public int SrcRow(int i) => _src[i];
        public readonly List<int> Gone = new List<int>(); // 화면용: 이번에 사라진 칸 (자리 | 결 << 12 | 덩이로 녹음 << 16)
        bool Fresh(int y, int a, int b) { int o = y * W, s = _src[o + a]; for (int x = a + 1; x < b; x++) if (_src[o + x] != s) return true; return false; }

        /// <summary>줄이 차서 지워지는 칸인가 (덩이로 딸려 사라지는 칸과 구별)</summary>
        public bool InSeg(int i) => _segRow[i / W * 2 + (i % W < W / 2 ? 0 : 1)];
        void Gain(int g)
        {
            if (!Cfg.GrainOn) return;
            if (g >= 1 && g <= 3) Charge[g] = Math.Min(Spec.Cap, Charge[g] + 1);
            else if (g == (int)Grain.Wild) for (int k = 1; k <= 3; k++) Charge[k] = Math.Min(Spec.Cap, Charge[k] + 1);
        }

        void FinishWave()
        {
            // 칸이 빠진 만큼 세로줄마다 위가 내려앉음 (이미 있던 빈칸은 그대로).
            // 덩이가 녹은 세로줄은 헐거워져 빈칸까지 메우며 끝까지 내려앉음 → 울림. '흘러내림' 이면 늘 그렇게
            for (int x = 0; x < W; x++)
            {
                int w = 0; bool loose = Cfg.Flow;
                for (int y = 0; y < H && !loose; y++) { int i = At(x, y); loose = Mask[i] && !InSeg(i); }
                _settled |= loose && Cfg.GrainOn && !Cfg.Flow;
                for (int y = 0; y < H; y++)
                {
                    int i = At(x, y);
                    if (Mask[i] || (loose && G[i] == 0)) continue;
                    _src[At(x, w)] = y;
                    if (w != y) { int j = At(x, w); G[j] = G[i]; Id[j] = Id[i]; Born[j] = Born[i]; }
                    w++;
                }
                for (; w < H; w++) { int j = At(x, w); G[j] = 0; Id[j] = 0; }
            }
            Array.Clear(Mask, 0, Mask.Length);
            FindBonds(); Emit(Ev.Collapse);
            Phase = Phase.Play;
            if (Goal()) return;
            if (!StartWave()) EndTurn();
        }

        bool Goal()
        {
            if (Cfg.Mode == Mode.Sprint && Lines >= Cfg.Goal) { Phase = Phase.Done; Emit(Ev.Done); return true; }
            return false;
        }

        void EndTurn()
        {
            Phase = Phase.Play; bool cleared = _turnHalf > 0;
            if (cleared)
            {
                Streak++; BestStreak = Math.Max(BestStreak, Streak); MaxLines = Math.Max(MaxLines, _turnHalf / 2);
                if (Cfg.Mode == Mode.Four && Cfg.Challenge && Streak % 8 == 0) { Rests = Math.Min(3, Rests + 1); Emit(Ev.Rest, Rests, 1); }
                if (TopRow() < 0) { Cleans++; Score += 2000; Emit(Ev.Clean); }
                if ((Wave >= 2 || _turnMelt >= Spec.BondSize) && Cfg.GrainOn && !Cfg.NoHold)
                {
                    if (SlotsOpen < 3) { SlotsOpen++; Emit(Ev.SlotOpen, SlotsOpen); }
                    ExtraLeft = Spec.ExtraLife + 1;
                }
                // 공격: 사라진 칸 12칸마다 한 줄 (한 줄뿐이면 0, 넷부터 +1) + 울림마다 2 + 이어 지우기 3번마다 1 + 끼움 1, 40초마다 1 씩 세짐
                int rows = _turnCells / 12, atk = (rows < 2 ? 0 : rows < 4 ? rows : rows + 1) + (Wave - 1) * 2 + (Streak - 1) / 3 + (_turnTuck ? 1 : 0);
                if (atk > 0) atk += Tick / (40 * Spec.TicksPerSec);
                if (atk > 0 && Cfg.Mode == Mode.Versus)
                {
                    while (atk > 0 && Incoming.Count > 0) { if (--Incoming[0] <= 0) Incoming.RemoveAt(0); atk--; }
                    if (atk > 0) { OutAttack += atk; SentTotal += atk; Emit(Ev.Attack, atk); }
                }
                if (Cfg.Endless) { int lv = 1 + Lines / 10; if (lv > Level) { Level = lv; Emit(Ev.LevelUp, lv); } }
            }
            else
            {
                if (Streak > 1) Emit(Ev.StreakEnd, Streak);
                if (Cfg.Mode == Mode.Four && Cfg.Challenge)
                {
                    if (Rests > 0) { Rests--; Emit(Ev.Rest, Rests, 0); }
                    else { Phase = Phase.Done; Emit(Ev.Done); return; }
                }
                else Streak = 0;
                int room = 5;
                while (Incoming.Count > 0 && room > 0)
                {
                    int k = Math.Min(room, Incoming[0]); int hole = RiseRng.Next(W);
                    for (int i = 0; i < k; i++) if (!Rise(hole)) return;
                    room -= k; if ((Incoming[0] -= k) <= 0) Incoming.RemoveAt(0);
                }
            }
            if (Orders != null && !TurnOrders()) return;
            if (ExtraLeft > 0 && SlotsOpen > 1 && --ExtraLeft == 0)
            {
                int s = SlotsOpen - 1;
                if (Slots[s].Full) Queue.Insert(0, Slots[s].P);     // 닫히는 칸의 조각은 바로 다음 차례로
                Slots[s] = default(Slot); SlotsOpen--; Sel = Math.Min(Sel, SlotsOpen - 1);
                if (SlotsOpen > 1) ExtraLeft = Spec.ExtraLife;
                Emit(Ev.SlotClose, SlotsOpen);
            }
            if (Cfg.GrainOn && (Cfg.Rift || _hand) && W >= 8)
            {
                RiftCount--;
                if (!RiftOn && RiftCount == Spec.RiftWarn) Emit(Ev.RiftWarn);
                if (RiftCount <= 0)
                {
                    RiftOn = !RiftOn; _hand = false; RiftCount = RiftOn ? Spec.RiftLen : Spec.RiftEvery - Spec.RiftLen; Emit(RiftOn ? Ev.RiftOpen : Ev.RiftClose);
                    // 갈라지는 순간 이미 차 있는 반 줄도 지워짐
                    if (RiftOn) { _turnHalf = 0; _turnCells = 0; _turnMelt = 0; _turnTuck = false; Wave = 0; if (StartWave()) return; }
                }
            }
            if (Cfg.Mirror && --MirrorLeft <= 0) { MirrorLeft = Spec.MirrorEvery; FlipBoard(); Emit(Ev.Mirror); }
            if (Phase == Phase.Play) Spawn();
        }

        /// <summary>주문 모드: 이번 조각으로 한 일을 주문에 셈. 줄이 올라와 막히면 false</summary>
        bool TurnOrders()
        {
            // 갈라지는 순간 저절로 지워진 것은 같은 조각의 두 번째 마무리: 더하기만 하고 남은 조각은 줄이지 않음
            bool first = _ordered != Pieces; _ordered = Pieces; int r = Orders.Turn(_turnHalf, _turnMelt, Wave, _turnGrain, first); Array.Clear(_turnGrain, 0, 6);
            for (int i = 0; i < 2; i++)
            {
                if ((r >> i & 1) != 0)
                {
                    int pay = Orders.Worth(i); Score += pay; LastGain += pay; Orders.Done++; for (int k = 1; k <= 3; k++) Charge[k] = Math.Min(Spec.Cap, Charge[k] + OrderBook.Gift);
                    Orders.Next(i); Emit(Ev.OrderDone, i, pay); int lv = 1 + Orders.Done / 3; if (lv > Level) { Level = lv; Emit(Ev.LevelUp, lv); }
                }
                else if ((r >> i & 4) != 0) { Orders.Missed++; Orders.Next(i); Emit(Ev.OrderMiss, i); int hole = RiseRng.Next(W); for (int k = 0; k < OrderBook.MissRows; k++) if (!Rise(hole)) return false; }
            }
            return true;
        }

        void FlipBoard()
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W / 2; x++)
                {
                    int i = At(x, y), j = At(W - 1 - x, y);
                    var g = G[i]; G[i] = G[j]; G[j] = g; int t = Id[i]; Id[i] = Id[j]; Id[j] = t; t = Born[i]; Born[i] = Born[j]; Born[j] = t;
                }
            FindBonds();
        }

        // ═══════════ 올라오는 줄 ═══════════
        int RiseInterval() => Math.Max(300, 1560 - Tick / 240 * 7);    // 6.5초 → 1.25초 (3분쯤)

        /// <summary>아래에서 한 줄. 결이 있는 지층이라 덩이로 엮을 수 있음</summary>
        public bool Rise(int hole)
        {
            for (int x = 0; x < W; x++) if (G[At(x, H - 1)] != 0) { GameOver(); return false; }
            Array.Copy(G, 0, G, W, W * (H - 1)); Array.Copy(Id, 0, Id, W, W * (H - 1)); Array.Copy(Born, 0, Born, W, W * (H - 1));
            int g = 0, left = 0, id = 0;
            for (int x = 0; x < W; x++)
            {
                if (left-- <= 0) { g = 1 + RiseRng.Next(3); left = 2 + RiseRng.Next(3); id = _nextId++; }
                if (x == hole) { G[x] = 0; Id[x] = 0; } else Put(x, 0, Cfg.GrainOn ? (Grain)g : Grain.Rubble, id);
            }
            FindBonds(); BumpPiece(); Emit(Ev.Rise);
            return Phase < Phase.Over;
        }

        // ═══════════ 한 틱 (1/240초) ═══════════
        public void Step()
        {
            if (Phase >= Phase.Over) return;
            Tick++;
            if (Cfg.Mode == Mode.Timed && Tick >= Cfg.Seconds * Spec.TicksPerSec) { Phase = Phase.Done; Emit(Ev.Done); return; }
            if (Cfg.Mode == Mode.Versus && Tick % (45 * 240) == 0 && Level < 14) { Level++; }
            if (_dir != 0) _das++;
            if (Phase == Phase.Clearing) { if (--Wait <= 0) FinishWave(); return; }
            if (!HasPiece) return;
            if (Cfg.Mode == Mode.Survive && --RiseLeft <= 0)
            {
                RiseTotal = RiseLeft = RiseInterval(); Level = Math.Min(12, 2 + Tick / (30 * 240));
                if (_hole < 0 || RiseRng.Next(100) < 45) { int h = RiseRng.Next(W); _hole = h == _hole ? (h + 1 + RiseRng.Next(W - 1)) % W : h; }
                if (!Rise(_hole)) return;
            }
            if (Rubbing) { if (--_rubHold <= 0) RubEnd(); return; }      // 문지르는 동안은 조각이 멈춤 (최대 2초)
            // 옆으로 누르고 있기
            bool soft = _down[(int)Act.Soft];
            if (Cfg.Rule >= 2)
            {
                // 한 틱 = 1/240초. 속도는 1/100칸 단위로 쌓아 24000 마다 한 칸 → 소수점 속도가 그대로 나옴
                if (_dir != 0 && _das * 100000L >= Cfg.Das100 * 240L)
                {
                    bool m = false; if (Cfg.Move100 == 0) while (TryMove(_dir)) m = true;
                    else { if (_arr == 0) _arr = 24000; else _arr += Cfg.Move100; while (_arr >= 24000) { _arr -= 24000; if (TryMove(_dir)) m = true; else _arr %= 24000; } if (_arr == 0) _arr = 1; }
                    if (m) Emit(Ev.Move);
                }
            }
            else if (_dir != 0 && _das >= Cfg.Das)
            {
                if (Cfg.Arr == 0) { bool m = false; while (TryMove(_dir)) m = true; if (m) Emit(Ev.Move); }
                else if (_arr-- <= 0) { if (TryMove(_dir)) Emit(Ev.Move); _arr = Cfg.Arr - 1; }
            }
            // 내려오기
            int f = FallNow(); if (Cfg.Rule < 2) { if (soft) f = Math.Min(f, Cfg.SoftArr); }
            else if (soft && Cfg.Soft100 == 0) f = 0;
            else if (soft && (f == int.MaxValue || (f != 0 && 24000L < (long)f * Cfg.Soft100)))
            {
                // 천천히 내리기: 누르는 순간 한 칸, 그 뒤로 정한 속도
                if (_soft == 0) _soft = 24000; else _soft += Cfg.Soft100; bool m = false;
                while (_soft >= 24000) { _soft -= 24000; if (Fits(Cur.Shape, R, X, Y - 1)) { Y--; m = true; } } if (_soft == 0) _soft = 1; _fall = 0;
                if (m) { _lastRot = false; CheckGround(true); } f = -1;
            }
            if (!soft) _soft = 0;
            if (f < 0) { }
            else if (f == 0) { bool m = false; while (Fits(Cur.Shape, R, X, Y - 1)) { Y--; m = true; } if (m) { _lastRot = false; CheckGround(true); } _fall = 0; }
            else if (f != int.MaxValue)
            {
                if (Fits(Cur.Shape, R, X, Y - 1)) { if (++_fall >= f) { _fall = 0; Y--; _lastRot = false; CheckGround(true); } }
                else _fall = 0;
            }
            CheckGround(false);
            if (Grounded && Cfg.Gravity != GravityKind.None) { if (++_lock >= Spec.LockTicks(Level)) LockPiece(); }
        }

        /// <summary>시험용: 판 · 점수 · 무작위 상태를 한 수로</summary>
        public ulong Hash()
        {
            ulong h = 14695981039346656037UL;
            void A(ulong v) { h ^= v; h *= 1099511628211UL; }
            foreach (var b in G) A(b);
            A((ulong)Score); A((ulong)Tick); A(Rng.S); A(RiseRng.S); A((ulong)Pieces); A((ulong)(X + 50)); A((ulong)Y); A((ulong)R); A((ulong)Phase);
            for (int i = 1; i <= 3; i++) A((ulong)Charge[i]);
            if (Orders != null) { A((ulong)Orders.Done); A((ulong)Orders.Missed); A(Orders.Rng.S); foreach (var o in Orders.Now) { A((ulong)o.T); A((ulong)o.Got); A((ulong)o.Left); } }
            if (Cfg.Touch) { A((ulong)Pips); A((ulong)PipGain); }
            return h;
        }

        // ═══════════ 시험 · 퍼즐 · 배우기용 판 그리기 ═══════════
        /// <summary>글자 판: . 빈칸 w 물결 t 나뭇결 s 돌결 * 온결 o 자갈 (맨 아랫줄이 마지막)</summary>
        public void Load(string art)
        {
            Array.Clear(G, 0, G.Length); Array.Clear(Id, 0, Id.Length);
            var rows = art.Split('/');
            for (int r = 0; r < rows.Length; r++) for (int x = 0; x < W && x < rows[r].Length; x++)
                {
                    int k = ".wts*o".IndexOf(rows[r][x]); if (k > 0) Put(x, rows.Length - 1 - r, (Grain)k, x > 0 && rows[r][x - 1] == rows[r][x] ? _nextId - 1 : _nextId++);
                }
            BondCount = 0; FindBonds(); Events.Clear();
        }
        public string Dump()
        {
            int top = Math.Max(0, TopRow()); var sb = new System.Text.StringBuilder();
            for (int y = top; y >= 0; y--) { for (int x = 0; x < W; x++) sb.Append(".wts*o"[G[At(x, y)]]); if (y > 0) sb.Append('/'); }
            return sb.ToString();
        }
    }
}
