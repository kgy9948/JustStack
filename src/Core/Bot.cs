// 컴퓨터 상대: 줄을 비트로 바꿔 놓을 자리를 모두 훑고, 사람과 같은 입력(회전 · 이동 · 바로 내리기)으로만 둔다
using System;
using System.Collections.Generic;

namespace StackNow.Core
{
    public sealed class Bot
    {
        public struct Plan { public bool Hold; public int Rot, X, N; public double Score; }
        // 점수가 같으면 훑은 순서대로 (정렬 방식이 다른 폰에서도 같은 수를 두게)
        static int Order(Plan a, Plan b) { int c = b.Score.CompareTo(a.Score); return c != 0 ? c : a.N.CompareTo(b.N); }
        static readonly int[] Pace = { 0, 460, 300, 190, 120, 72 };
        public readonly int Skill; Rng _rng; int _next, _planFor = -1; Plan _plan; bool _held;
        public bool FourWide; public int PaceTicks;
        readonly uint[] _rows = new uint[Game.H], _tmp = new uint[Game.H], _tmp2 = new uint[Game.H];

        public Bot(int skill, ulong seed) { Skill = Math.Max(1, Math.Min(5, skill)); PaceTicks = Pace[Skill]; _rng = new Rng(seed ^ 0xB07UL); }

        public void Step(Game g)
        {
            if (g.Phase != Phase.Play || !g.HasPiece) return;
            if (_planFor != g.Pieces) { _planFor = g.Pieces; _plan = Think(g); _held = false; _next = g.Tick + PaceTicks / 2; }
            if (g.Tick < _next) return;
            int step = Math.Max(4, PaceTicks / 10);
            if (_plan.Hold && !_held) { _held = true; Tap(g, Act.Hold); _next = g.Tick + step; return; }
            if (g.R != _plan.Rot)
            {
                int d = (_plan.Rot - g.R) & 3, r0 = g.R; Tap(g, d == 1 ? Act.Cw : d == 3 ? Act.Ccw : Act.Flip); _next = g.Tick + step;
                if (g.R != r0) return;
            }
            else if (g.X != _plan.X)
            {
                int x0 = g.X; Tap(g, g.X < _plan.X ? Act.Right : Act.Left); _next = g.Tick + step;
                if (g.X != x0) return;
            }
            if (g.Cfg.GrainOn && Skill >= 2) UseSkills(g);
            Tap(g, Act.Hard);
        }
        /// <summary>입력을 기록하며 두게 할 때 (시험)</summary>
        public Action<Act> Press, Release;
        void Tap(Game g, Act a) { if (Press != null) { Press(a); Release(a); } else { g.Press(a); g.Release(a); } }

        void UseSkills(Game g)
        {
            if (g.Charge[2] >= Spec.Cost && !g.RootArmed)
            {
                int y = g.GhostY(), under = 0;
                foreach (var p in Spec.Cells[g.Cur.Shape][g.R]) for (int k = 1; k <= Spec.RootDepth && y + p.Y - k >= 0 && !g.Filled(g.X + p.X, y + p.Y - k) && !Own(g, p.X, p.Y - k); k++) under++;
                if (under >= 2 || (under >= 1 && g.Charge[2] >= Spec.Cap)) Tap(g, Act.Wood);
            }
            if (g.Charge[1] >= Spec.Cost)
            {
                Read(g, _rows); double a = Eval(_rows, g.W, false);
                var c = g.Clone(); if (c.Tilt(g.Facing)) { Read(c, _tmp); if (Eval(_tmp, g.W, false) > a + 6) Tap(g, Act.Water); }
            }
        }
        static bool Own(Game g, int x, int y) { foreach (var p in Spec.Cells[g.Cur.Shape][g.R]) if (p.X == x && p.Y == y) return true; return false; }

        public static void Read(Game g, uint[] rows)
        {
            for (int y = 0; y < Game.H; y++) { uint m = 0; int o = y * g.W; for (int x = 0; x < g.W; x++) if (g.G[o + x] != 0) m |= 1u << x; rows[y] = m; }
        }

        public Plan Think(Game g)
        {
            Read(g, _rows);
            var best = new List<Plan>();
            var slot = g.Slots[g.Sel];
            int hold = g.Cfg.NoHold || g.HoldUsed ? -1 : slot.Full ? slot.P.Shape : g.Queue.Count > 0 ? g.Queue[0].Shape : -1;
            int next = g.Queue.Count > 0 ? g.Queue[0].Shape : -1, next2 = g.Queue.Count > 1 ? g.Queue[1].Shape : -1;
            Search(g, g.Cur.Shape, g.Cur.Grain, false, best);
            if (hold >= 0) Search(g, hold, slot.Full ? slot.P.Grain : g.Queue[0].Grain, true, best);
            if (best.Count == 0) return new Plan { Rot = g.R, X = g.X };
            best.Sort(Order);
            if (Skill >= 3 && next >= 0)
            {
                // 두 수 앞: 좋은 자리 몇 개만
                int n = Math.Min(best.Count, FourWide ? 40 : Skill == 3 ? 5 : 10);
                for (int i = 0; i < n; i++)
                {
                    var p = best[i]; int shape = p.Hold ? hold : g.Cur.Shape;
                    Drop(_rows, _tmp, g.W, shape, p.Rot, p.X, g.RiftOn, out int l1);
                    int nx = p.Hold && !slot.Full ? next2 : next; double b2 = -1e9;
                    if (nx >= 0) b2 = Best(_tmp, g.W, nx, g.RiftOn, l1 > 0);
                    int other = p.Hold ? g.Cur.Shape : slot.Full ? slot.P.Shape : next2;
                    if (other >= 0) b2 = Math.Max(b2, Best(_tmp, g.W, other, g.RiftOn, l1 > 0));
                    p.Score = (FourWide ? (l1 > 0 ? 100 : 0) : LineValue(l1)) + b2 + (p.Score * 0.15); best[i] = p;
                }
                best.RemoveRange(n, best.Count - n);
                best.Sort(Order);
            }
            int slip = Skill == 1 ? 30 : Skill == 2 ? 12 : Skill == 3 ? 4 : 0;
            return best.Count > 3 && _rng.Next(100) < slip ? best[1 + _rng.Next(3)] : best[0];
        }

        double LineValue(int half) => half <= 0 ? 0 : Skill >= 4 ? (half < 4 ? 0.4 : half * 1.6) : half * 1.2;

        void Search(Game g, int shape, Grain grain, bool hold, List<Plan> into)
        {
            for (int r = 0; r < 4; r++)
            {
                if (r > 0 && Same(shape, r)) continue;
                for (int x = -4; x < g.W; x++)
                {
                    if (!Drop(_rows, _tmp, g.W, shape, r, x, g.RiftOn, out int half, out int y)) continue;
                    double s = (FourWide ? (half > 0 ? 100 : 0) : LineValue(half)) + Eval(_tmp, g.W, FourWide);
                    if (g.Cfg.GrainOn && Skill >= 3)
                        foreach (var p in Spec.Cells[shape][r]) s += 0.12 * (Touch(g, x + p.X - 1, y + p.Y, grain) + Touch(g, x + p.X + 1, y + p.Y, grain) + Touch(g, x + p.X, y + p.Y - 1, grain));
                    into.Add(new Plan { N = into.Count, Hold = hold, Rot = r, X = x, Score = s });
                }
            }
        }
        static int Touch(Game g, int x, int y, Grain a) { if (x < 0 || y < 0 || x >= g.W || y >= Game.H) return 0; return g.G[g.At(x, y)] == (byte)a ? 1 : 0; }

        /// <summary>앞의 어느 방향과 같은 모양인 방향 (네모 · 막대 · 열십의 되풀이)</summary>
        static bool Same(int shape, int r) => Dup[shape, r];
        static readonly bool[,] Dup = MakeDup();
        static bool[,] MakeDup()
        {
            var d = new bool[Spec.Count, 4];
            for (int s = 0; s < Spec.Count; s++) { var seen = new HashSet<ulong>(); for (int r = 0; r < 4; r++) { int mx = 9, my = 9; foreach (var p in Spec.Cells[s][r]) { mx = Math.Min(mx, p.X); my = Math.Min(my, p.Y); } ulong m = 0; foreach (var p in Spec.Cells[s][r]) m |= 1UL << (p.Y - my) * 8 + p.X - mx; d[s, r] = !seen.Add(m); } }
            return d;
        }

        double Best(uint[] rows, int w, int shape, bool rift, bool prevCleared)
        {
            double b = -1e9;
            for (int r = 0; r < 4; r++)
            {
                if (r > 0 && Same(shape, r)) continue;
                for (int x = -4; x < w; x++) if (Drop(rows, _tmp2, w, shape, r, x, rift, out int half)) b = Math.Max(b, (FourWide ? (half > 0 ? 100 : 0) : LineValue(half)) + Eval(_tmp2, w, FourWide));
            }
            return b;
        }

        static bool Drop(uint[] rows, uint[] to, int w, int shape, int r, int x, bool rift, out int half) => Drop(rows, to, w, shape, r, x, rift, out half, out _);
        static readonly uint[][][] Bits = MakeBits();
        static uint[][][] MakeBits()
        {
            var a = new uint[Spec.Count][][];
            for (int s = 0; s < Spec.Count; s++) { a[s] = new uint[4][]; for (int r = 0; r < 4; r++) { a[s][r] = new uint[5]; foreach (var p in Spec.Cells[s][r]) a[s][r][p.Y] |= 1u << p.X; } }
            return a;
        }
        static bool Hit(uint[] rows, uint[] b, int x, int y, uint full)
        {
            for (int k = 0; k < 5; k++)
            {
                if (b[k] == 0) continue;
                if (y + k < 0) return true;
                uint m = x >= 0 ? b[k] << x : b[k] >> -x;
                if (y + k < rows.Length && (rows[y + k] & m) != 0) return true;
            }
            return false;
        }
        static bool Drop(uint[] rows, uint[] to, int w, int shape, int r, int x, bool rift, out int half, out int y)
        {
            half = 0; y = 0; uint full = (1u << w) - 1; var b = Bits[shape][r];
            for (int k = 0; k < 5; k++)
            {
                if (b[k] == 0) continue;
                if (x < 0 && (b[k] & ((1u << -x) - 1)) != 0) return false;
                uint m = x >= 0 ? b[k] << x : b[k] >> -x; if ((m & ~full) != 0) return false;
            }
            y = Spec.Visible; if (Hit(rows, b, x, y, full)) return false;
            while (!Hit(rows, b, x, y - 1, full)) y--;
            Array.Copy(rows, to, rows.Length);
            for (int k = 0; k < 5; k++) if (b[k] != 0 && y + k < rows.Length) to[y + k] |= x >= 0 ? b[k] << x : b[k] >> -x;
            if (!rift)
            {
                int d = 0; for (int i = 0; i < to.Length; i++) if (to[i] == full) half += 2; else to[d++] = to[i];
                for (; d < to.Length; d++) to[d] = 0;
            }
            else
            {
                uint lo = (1u << w / 2) - 1, hi = full & ~lo; int d1 = 0, d2 = 0;
                for (int i = 0; i < to.Length; i++)
                {
                    uint v = to[i]; to[i] = 0;
                    if ((v & lo) == lo) half++; else { to[d1] = (to[d1] & ~lo) | (v & lo); d1++; }
                    if ((v & hi) == hi) half++; else { to[d2] = (to[d2] & ~hi) | (v & hi); d2++; }
                }
            }
            return true;
        }

        /// <summary>판의 좋고 나쁨: 높이 · 덮인 빈칸 · 울퉁불퉁함</summary>
        static double Eval(uint[] rows, int w, bool four)
        {
            // 위에서부터 줄을 훑으며: 이미 덮인 열의 빈칸 = 구멍, 처음 나온 칸 = 그 열의 높이
            uint full = (1u << w) - 1, seen = 0; int bump = 0, holes = 0, agg = 0, max = 0, prev = 0; ulong lo = 0, hi = 0;   // 열마다 높이 8비트
            int y = rows.Length - 1; while (y >= 0 && rows[y] == 0) y--;
            for (; y >= 0; y--)
            {
                uint r = rows[y], fresh = r & ~seen; for (uint g = seen & ~r & full; g != 0; g &= g - 1) holes++;
                for (int x = 0; fresh != 0; x++, fresh >>= 1) if ((fresh & 1) != 0) { if (x < 8) lo |= (ulong)(y + 1) << x * 8; else hi |= (ulong)(y + 1) << (x - 8) * 8; }
                seen |= r;
            }
            for (int x = 0; x < w; x++) { int h = (int)(x < 8 ? lo >> x * 8 : hi >> (x - 8) * 8) & 255; agg += h; if (h > max) max = h; if (x > 0) bump += Math.Abs(h - prev); prev = h; }
            if (four) return -agg * 0.6 - holes * 9 - bump * 0.35 - max * 0.5;
            return -agg * 0.42 - holes * 3.2 - bump * 0.36 - (max > 14 ? (max - 14) * 3 : 0);
        }
    }
}
