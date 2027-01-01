// 복기: 끝난 판의 다시 보기를 처음부터 돌리며, 조각마다 놓을 수 있던 모든 자리를 실제 규칙으로 놓아 본다.
// 훨씬 많이 지울 수 있었는데 그 뒤로도 살리지 못한 때와, 가장 크게 지운 때를 골라 그 순간의 판을 통째로 남긴다 (Android 판 core/Review.kt 와 같음)
using System;
using System.Collections.Generic;
using System.Linq;

namespace StackNow.Core
{
    /// <summary>되짚어 볼 순간 하나. Good = 잘 둔 수. At = 그때의 판, To = 놓았으면 좋았을(또는 잘 놓은) 자리, Held = 홀드를 먼저 씀</summary>
    public sealed class Moment { public bool Good, Held; public int Tick, Piece, Cells, Did; public Game At; public Place To; }

    public static class Review
    {
        public const int Window = 6, Gap = 4, Most = 5;
        /// <summary>이만큼(한 줄 반) 넘게 더 지울 수 있었을 때만 아쉬운 수로 침</summary>
        public static int Least(int w) => w * 3 / 2;
        sealed class Seen { public Game G; public int Tick, Removed, Best; public Place To; public bool Held; }

        /// <summary>오래 걸릴 수 있으니 화면과 다른 갈래에서 부름. stop = 그만둘까, part = 얼마나 했나(0~1)</summary>
        public static List<Moment> Run(Replay r, Func<bool> stop = null, Action<float> part = null)
        {
            var p = new Player(r); var l = new List<Seen>(); var a = new Assist(); int last = -1;
            while (!p.Ended)
            {
                var g = p.S.Me; if (g.Phase == Phase.Play && g.HasPiece && g.Pieces != last) { last = g.Pieces; l.Add(Look(g, a)); part?.Invoke(Math.Min(1, g.Tick / (float)Math.Max(1, r.Ticks))); if (stop != null && stop()) return new List<Moment>(); }
                p.Step(); p.S.Me.Events.Clear(); p.S.Foe?.Events.Clear();
            }
            int end = p.S.Me.Removed, n = l.Count; int Did(int i, int k) => (i + k < n ? l[i + k].Removed : end) - l[i].Removed; var o = new List<Moment>();
            // 그 조각부터 여섯 조각 가운데 한 수에 가장 많이 지운 칸보다 얼마나 더 지울 수 있었나
            int Lost(int i) { int m = 0; for (int k = i; k < Math.Min(n, i + Window); k++) m = Math.Max(m, Did(k, 1)); return l[i].Best - m; }
            // 아쉬운 수: 한 줄 반 넘게 더 지울 수 있었고, 여섯 조각 안에도 그만한 수를 두지 못한 때
            foreach (int i in Enumerable.Range(0, n).Where(i => Lost(i) >= Least(r.Cfg.Width)).OrderByDescending(Lost).ThenBy(i => i)) { if (o.Count >= Most) break; if (o.Exists(m => Math.Abs(m.Piece - i) < Gap)) continue; o.Add(new Moment { Tick = l[i].Tick, Piece = i, Cells = l[i].Best, Did = Did(i, 1), At = l[i].G, To = l[i].To, Held = l[i].Held }); }
            int top = -1; for (int i = 0; i < n; i++) if (Did(i, 1) >= 24 && (top < 0 || Did(i, 1) > Did(top, 1))) top = i; if (top >= 0 && !o.Exists(m => m.Piece == top)) o.Add(new Moment { Good = true, Tick = l[top].Tick, Piece = top, Cells = Did(top, 1), Did = Did(top, 1), At = l[top].G });
            return o.OrderBy(m => m.Piece).ToList();
        }
        static Seen Look(Game g, Assist a)
        {
            var s = new Seen { G = g.Clone(), Tick = g.Tick, Removed = g.Removed }; Try(s, s.G, a, false); if (!g.Cfg.NoHold) { var h = s.G.Clone(); h.Release(Act.Hold); h.Press(Act.Hold); h.Release(Act.Hold); if (h.HasPiece && h.Phase == Phase.Play && (h.Cur.Shape != g.Cur.Shape || h.Cur.Grain != g.Cur.Grain)) Try(s, h, a, true); } return s;
        }
        static void Try(Seen s, Game g, Assist a, bool held) { foreach (var t in a.Find(g)) { if (t.Half == 0) continue; int n = Drop(g, t); if (n > s.Best) { s.Best = n; s.To = t; s.Held = held; } } }
        /// <summary>그 자리에 놓으면 울림까지 모두 몇 칸이 사라지는가</summary>
        public static int Drop(Game g, Place t) { var c = g.Clone(); c.X = t.X; c.Y = t.Y; c.R = t.R; int was = c.Removed; c.HardDrop(); for (int k = 0; k < 4000 && c.Phase == Phase.Clearing; k++) c.Step(); return c.Removed - was; }
    }
}
