// 어시스트: 지금 조각이 실제 움직임(옆으로 · 회전과 밀어내기 · 한 줄 내리기)으로 갈 수 있는 모든 자리를 찾고, 가리킨 곳에 맞는 자리를 고른다.
// 고른 자리까지는 같은 입력을 차례로 눌러 가므로 규칙 · 점수 · 다시 보기는 손으로 둔 것과 같다 (Android 판 core/Assist.kt 와 같음)
using System;
using System.Collections.Generic;
using System.Linq;

namespace StackNow.Core
{
    /// <summary>놓을 수 있는 자리 하나. Moves 뒤에 '바로 내리기'를 누르면 Cells 에 놓임</summary>
    public sealed class Place
    {
        public int X, Y, R; public int[] Cells; public byte[] Moves; public int[] At;
        /// <summary>얼마나 잘 맞는 자리인가 (클수록 좋음) · 밑으로 끼워 넣거나 돌려 넣는 자리인가 · 이 자리에서 바로 지워지는 반 줄</summary>
        public double Fit; public bool Tuck; public int Half, Holes;
        public bool Has(int c) { foreach (int v in Cells) if (v == c) return true; return false; }
        public bool Same(Place o) => o != null && Cells.SequenceEqual(o.Cells);
    }

    public sealed class Assist
    {
        public const byte Left = 0, Right = 1, Cw = 2, Ccw = 3, Flip = 4, Down = 5; const int OX = 6, OY = 6;
        /// <summary>모양 · 회전 → 자리를 뺀 생김새 번호 (돌려도 같은 모양이면 같은 번호)</summary>
        static readonly int[][] Sig = Enumerable.Range(0, Spec.Count).Select(s => { var k = Enumerable.Range(0, 4).Select(r => Norm(Spec.Cells[s][r])).ToArray(); return Enumerable.Range(0, 4).Select(r => Array.IndexOf(k, k[r])).ToArray(); }).ToArray();
        static string Norm(Pt[] c) { int x0 = c.Min(p => p.X), y0 = c.Min(p => p.Y); return string.Join(",", c.Select(p => p.X - x0 + (p.Y - y0) * 8).OrderBy(v => v)); }
        public static int Form(int shape, int r) => Sig[shape][r & 3];

        int _w, _bx, _by, _stamp, _tail; byte[] _fit = new byte[0], _how = new byte[0]; int[] _seen = new int[0], _q = new int[0], _from = new int[0];
        bool Ok(Game g, int x, int y, int r)
        {
            if (x < -OX || x >= _w || y < -OY || y >= Game.H) return false;
            int i = ((y + OY) * _bx + x + OX) * 4 + r; byte v = _fit[i]; if (v != 0) return v == 1; bool k = g.Fits(g.Cur.Shape, r, x, y); _fit[i] = (byte)(k ? 1 : 2); return k;
        }
        // 상태 = 자리 · 회전 · 위로 밀린 횟수 · 바라보는 쪽 (180도 돌릴 때 밀리는 쪽이 여기에 달려 있음)
        void Push(int x, int y, int r, int up, int f, int p, byte m) { int i = ((((y + OY) * _bx + x + OX) * 4 + r) * 5 + up) * 2 + f; if (_seen[i] == _stamp) return; _seen[i] = _stamp; _q[_tail] = i; _from[_tail] = p; _how[_tail++] = m; }

        /// <summary>지금 자리에서 갈 수 있는 모든 자리 (같은 칸이면 가장 적게 누르는 길 하나만)</summary>
        public List<Place> Find(Game g)
        {
            if (g.Phase != Phase.Play || !g.HasPiece) return new List<Place>();
            _w = g.W; _bx = _w + OX; _by = Game.H + OY; int size = _bx * _by * 4; if (_fit.Length != size) { _fit = new byte[size]; _seen = new int[size * 10]; _q = new int[size * 10]; _from = new int[size * 10]; _how = new byte[size * 10]; _stamp = 0; } else Array.Clear(_fit, 0, size);
            _stamp++; int sh = g.Cur.Shape, head = 0; _tail = 0; bool fall = g.Instant;
            Push(g.X, g.Y, g.R, Math.Min(4, g.UpKicks), g.Facing > 0 ? 1 : 0, -1, Down); var out1 = new Dictionary<long, Place>(); var list = new List<Place>();
            while (head < _tail)
            {
                int at = head++, i = _q[at], f = i & 1; i >>= 1; int up = i % 5; i /= 5; int r = i & 3; i >>= 2; int x = i % _bx - OX, y = i / _bx - OY;
                int gy = y; while (Ok(g, x, gy - 1, r)) gy--;
                Add(g, sh, x, gy, r, at, out1, list);
                if (Ok(g, x - 1, y, r)) Push(x - 1, y, r, up, 0, at, Left); if (Ok(g, x + 1, y, r)) Push(x + 1, y, r, up, 1, at, Right);
                for (int m = 0; m < 3; m++)
                {
                    int t = m == 0 ? 1 : m == 1 ? 3 : 2, d = t == 1 ? 1 : t == 3 ? -1 : f == 1 ? 1 : -1, nr = (r + t) & 3;
                    foreach (var k in Spec.Kicks) { int kx = k[0] * d, ky = k[1]; if (ky > 0 && up >= Spec.UpKicks) continue; if (!Ok(g, x + kx, y + ky, nr)) continue; Push(x + kx, y + ky, nr, ky > 0 ? up + 1 : up, f, at, m == 0 ? Cw : m == 1 ? Ccw : Flip); break; }
                }
                if (gy < y) Push(x, fall ? gy : y - 1, r, up, f, at, Down);
            }
            return list;
        }
        void Add(Game g, int sh, int x, int y, int r, int at, Dictionary<long, Place> out1, List<Place> list)
        {
            // 같은 칸을 차지하면 같은 자리: 생김새 번호 + 가장 왼쪽 아래 칸
            var cs = Spec.Cells[sh][r]; int x0 = 99, y0 = 99; foreach (var c in cs) { x0 = Math.Min(x0, c.X); y0 = Math.Min(y0, c.Y); } long key = ((long)Form(sh, r) * 64 + y + y0) * 64 + x + x0; if (out1.ContainsKey(key)) return;
            var cells = new int[cs.Length]; for (int j = 0; j < cells.Length; j++) cells[j] = (y + cs[j].Y) * _w + x + cs[j].X; Array.Sort(cells); int n = 0, i = at; while (_from[i] >= 0) { n++; i = _from[i]; } var mv = new byte[n]; var st = new int[n]; bool tuck = false;
            i = at; while (_from[i] >= 0) { n--; mv[n] = _how[i]; if (mv[n] == Down) tuck = true; int v = (_q[i] >> 1) / 5, xy = v >> 2; st[n] = (xy % _bx) << 16 | (xy / _bx) << 8 | v & 3; i = _from[i]; }
            var p = new Place { X = x, Y = y, R = r, Cells = cells, Moves = mv, At = st, Tuck = tuck }; Rate(g, p); out1[key] = p; list.Add(p);
        }
        /// <summary>At 의 한 값 → 그 걸음 뒤의 x · y · r</summary>
        public static int AtX(int v) => (v >> 16) - OX; public static int AtY(int v) => (v >> 8 & 255) - OY; public static int AtR(int v) => v & 3;

        /// <summary>잘 맞는 정도: 맞닿은 변이 많을수록, 구멍을 덜 만들수록, 낮을수록, 줄을 지울수록 좋음</summary>
        void Rate(Game g, Place p)
        {
            int touch = 0, holes = 0, high = 0, kin = 0, n = g.W;
            foreach (int c in p.Cells)
            {
                int cx = c % n, cy = c / n; high += cy;
                for (int k = 0; k < 4; k++) { int ax = cx + (k == 0 ? -1 : k == 1 ? 1 : 0), ay = cy + (k == 2 ? -1 : k == 3 ? 1 : 0); bool inside = ax >= 0 && ax < n && ay >= 0 && ay < Game.H; if (inside && p.Has(ay * n + ax)) continue; if (g.Filled(ax, ay)) { touch++; if (inside && g.G[ay * n + ax] == (byte)g.Cur.Grain) kin++; } }
                int q = cy - 1; while (q >= 0 && g.G[q * n + cx] == 0 && !p.Has(q * n + cx)) { holes++; q--; }
            }
            int half = 0, parts = g.RiftOn ? 2 : 1, y0 = p.Cells[0] / n, y1 = p.Cells[p.Cells.Length - 1] / n;
            for (int y = y0; y <= y1; y++) for (int s = 0; s < parts; s++) { bool full = true; for (int x = s * n / parts, e = (s + 1) * n / parts; x < e && full; x++) { int i = y * n + x; full = g.G[i] != 0 || p.Has(i); } if (full) half += 2 / parts; }
            p.Half = half; p.Holes = holes; p.Fit = touch - holes * 2.4 - (double)high / p.Cells.Length * 0.45 + half * 0.85 + (g.Cfg.GrainOn ? kin * 0.15 : 0) - (y1 >= Spec.Visible ? 6 : 0);
        }

        /// <summary>가리킨 곳(칸 단위, 왼쪽 아래가 0,0)에 맞는 자리들을 알맞은 차례로. form ≥ 0 이면 그 방향으로 돌린 모양만</summary>
        public List<Place> Pick(Game g, List<Place> all, double tx, double ty, int form = -1)
        {
            var l = form < 0 ? all : all.FindAll(p => Form(g.Cur.Shape, p.R) == form); if (l.Count == 0) l = all; if (l.Count == 0) return l;
            var s = l.Select(p => new KeyValuePair<double, Place>(Cost(g, p, tx, ty), p)).OrderBy(p => p.Key).ToList(); double lim = s[0].Key + 5; return s.Where((p, i) => i < 2 || i < 10 && p.Key <= lim).Select(p => p.Value).ToList();
        }
        static double Cost(Game g, Place p, double tx, double ty)
        {
            int n = g.W, cx = Math.Max(0, Math.Min(n - 1, (int)Math.Floor(tx))), cy = (int)Math.Floor(ty); double best = 1e9, mid = 0, midY = 0; bool hit = false;
            foreach (int c in p.Cells)
            {
                int x = c % n, y = c / n; mid += x + 0.5; midY += y + 0.5; if (x == cx && y == cy) hit = true;
                // 옆으로 벗어난 만큼은 크게, 짚은 곳 아래로 떨어지는 자리는 거의 치지 않음 (빈 하늘을 짚으면 '이 열' 이라는 뜻)
                double dx = tx < x ? x - tx : tx > x + 1 ? tx - x - 1 : 0, dy = ty > y + 1 ? (Open(g, x, y, cy) ? (ty - y - 1) * 0.02 : (ty - y - 1) * 0.5) : ty < y ? (y - ty) * 0.8 : 0; best = Math.Min(best, dx * 2.2 + dy);
            }
            mid /= p.Cells.Length; midY /= p.Cells.Length; return best + Math.Abs(mid - tx) * 0.45 + (hit ? Math.Abs(midY - ty) * 0.15 - 2.6 : 0) - p.Fit * 0.24;
        }
        /// <summary>(x, y) 칸 위에서 짚은 높이까지 막힌 데가 없는가</summary>
        static bool Open(Game g, int x, int y, int to) { for (int q = y + 1; q <= Math.Min(to, Game.H - 1); q++) if (g.G[q * g.W + x] != 0) return false; return true; }

        /// <summary>먼저 보여 줄 자리: 잘 맞는 차례로, 서로 겹치지 않게 n 개</summary>
        public List<Place> Suggest(Game g, List<Place> all, int n, int form = -1)
        {
            var o = new List<Place>(); if (n <= 0) return o; foreach (var p in all.Where(p => form < 0 || Form(g.Cur.Shape, p.R) == form).OrderByDescending(p => p.Fit)) { if (o.Count >= n) break; if (!o.Exists(q => q.Cells.Any(p.Has))) o.Add(p); } return o;
        }
    }

    /// <summary>고른 자리까지 입력을 차례로 누름. 내려가야 하는 걸음은 한 틱에 한 줄씩 (천천히 내리기를 가장 빠르게 해서)</summary>
    public sealed class AssistRun
    {
        readonly Session _s; readonly Assist _a = new Assist(); Place _p; int _i, _n0, _tries, _soft0; bool _soft; public bool Busy => _p != null; public Place Target => _p;
        static readonly Act[] Hand = { Act.Left, Act.Right, Act.Soft, Act.Hard, Act.Cw, Act.Ccw, Act.Flip };
        public AssistRun(Session s) { _s = s; }
        public void Go(Place t) { Stop(); foreach (var k in Hand) if (_s.Me.Held(k)) _s.Release(k); _s.Cfg.Assist = _s.Start.Assist = true; _p = t; _i = 0; _n0 = _s.Me.Pieces; _tries = 0; Pump(); }
        public void Stop() { _p = null; Lift(); }
        void Lift() { if (!_soft) return; _soft = false; _s.Release(Act.Soft); _s.Tune(_s.Cfg.Das100, _s.Cfg.Move100, _soft0); }
        /// <summary>한 틱을 돌리기 바로 전에 부름</summary>
        public void Pump()
        {
            while (true)
            {
                var t = _p; if (t == null) return; var g = _s.Me; if (_s.Ended || g.Phase != Phase.Play || !g.HasPiece || g.Pieces != _n0 || g.Rubbing) { Stop(); return; }
                // 그 사이 판이 올라오거나 조각이 내려가 길이 어긋났으면 같은 칸으로 가는 길을 다시 찾음
                if (_i > 0) { int v = t.At[_i - 1]; if (Assist.AtX(v) != g.X || Assist.AtY(v) != g.Y || Assist.AtR(v) != g.R) { if (!Again(t)) { Stop(); return; } continue; } }
                if (_i == t.Moves.Length) { Lift(); if (g.X != t.X || g.R != t.R || g.GhostY() != t.Y) { if (!Again(t)) { Stop(); return; } continue; } _p = null; _s.Tap(Act.Hard); return; }
                byte m = t.Moves[_i]; if (m == Assist.Down) { if (!_soft && !g.Instant) { _soft = true; _soft0 = _s.Cfg.Soft100; _s.Tune(_s.Cfg.Das100, _s.Cfg.Move100, 24000); if (g.Held(Act.Soft)) _s.Release(Act.Soft); _s.Press(Act.Soft); } _i++; return; }
                _s.Tap(m == Assist.Left ? Act.Left : m == Assist.Right ? Act.Right : m == Assist.Cw ? Act.Cw : m == Assist.Ccw ? Act.Ccw : Act.Flip); _i++;
            }
        }
        bool Again(Place t) { if (_tries++ > 3) return false; var q = _a.Find(_s.Me).Find(p => p.Same(t)); if (q == null) return false; _p = q; _i = 0; return true; }
    }
}
