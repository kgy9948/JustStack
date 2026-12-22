// 퍼즐 만들기: 무작위 판 · 조각을 던져 보고, 모든 수(능력 · 홀드 포함)를 훑어 답이 있고, 그 기믹이 꼭 필요한 것만 고른다
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using StackNow.Core;

namespace StackNow.Tests
{
    static class PuzzleGen
    {
        // 답 표기: 한 수 = [H][<|>][W][C]회전.열  (H 홀드 · < > 기울이기 · W 뿌리 · C 짓누르기)
        sealed class Ctx { public int Nodes, Limit; public bool Skills; public Dictionary<ulong, int> Seen = new Dictionary<ulong, int>(); }

        static void Settle(Game g) { while (g.Phase == Phase.Clearing) g.Step(); }
        static ulong Key(Game g) { ulong h = 1469598103934665603UL; foreach (var b in g.G) { h ^= b; h *= 1099511628211UL; } h ^= (ulong)(g.Charge[1] + g.Charge[2] * 40 + g.Charge[3] * 1600); h *= 1099511628211UL; h ^= (ulong)(g.Slots[0].Full ? 1 + (int)g.Slots[0].P.Grain * 20 + g.Slots[0].P.Shape : 0) * 1000 + (ulong)g.Queue.Count; h *= 1099511628211UL; h ^= g.HasPiece ? (ulong)(g.Cur.Shape * 8 + (int)g.Cur.Grain + 1) : 0; return h * 1099511628211UL; }

        public static bool Play(Game g, string move)
        {
            int i = 0;
            for (; i < move.Length; i++)
            {
                char c = move[i];
                if (c == 'H') Tap(g, Act.Hold); else if (c == '<' || c == '>') { g.Facing = c == '<' ? -1 : 1; Tap(g, Act.Water); } else if (c == 'W') Tap(g, Act.Wood); else if (c == 'C') Tap(g, Act.Stone); else break;
            }
            var q = move.Substring(i).Split('.'); int r = int.Parse(q[0]), col = int.Parse(q[1]);
            for (int k = 0; k < r; k++) Tap(g, Act.Cw);
            int min = Spec.Cells[g.Cur.Shape][g.R].Min(p => p.X); for (int k = 0; k < 20 && g.X + min != col; k++) Tap(g, g.X + min < col ? Act.Right : Act.Left);
            if (g.X + min != col) return false;
            Tap(g, Act.Hard); Settle(g); return true;
        }
        static void Tap(Game g, Act a) { g.Press(a); g.Release(a); }

        /// <summary>깊이 우선: 판을 비우는 수순 하나. 못 찾으면 null (한도를 넘겨도 null · Nodes 로 구별)</summary>
        static List<string> Solve(Game g, Ctx c, int left)
        {
            if (Puzzle.Solved(g)) return new List<string>();
            if (!g.HasPiece || g.Phase != Phase.Play || ++c.Nodes > c.Limit) return null;
            ulong key = Key(g); if (c.Seen.ContainsKey(key)) return null; c.Seen[key] = 1;
            int cells = g.G.Count(b => b != 0);
            if (cells > 60) return null;
            foreach (int hold in new[] { 0, 1 })
            {
                var h = g; if (hold == 1) { if (g.HoldUsed || (!g.Slots[0].Full && g.Queue.Count == 0)) continue; h = g.Clone(); Tap(h, Act.Hold); if (!h.HasPiece) continue; }
                var pre = new List<string> { "" };
                if (c.Skills && g.Cfg.GrainOn) { if (g.Charge[1] >= Spec.Cost) { pre.Add("<"); pre.Add(">"); } if (g.Charge[2] >= Spec.Cost) pre.Add("W"); if (g.Charge[3] >= Spec.Cost) pre.Add("C"); }
                foreach (var s in pre)
                {
                    var b = h.Clone(); if (s == "<" || s == ">") { b.Facing = s == "<" ? -1 : 1; if (!b.Tilt(b.Facing)) continue; b.Charge[1] -= Spec.Cost; } else if (s != "") Tap(b, s == "W" ? Act.Wood : Act.Stone);
                    var shapes = new HashSet<string>();
                    for (int r = 0; r < 4; r++)
                    {
                        var cs = Spec.Cells[b.Cur.Shape][r]; int min = cs.Min(p => p.X), max = cs.Max(p => p.X), my = cs.Min(p => p.Y);
                        if (!shapes.Add(string.Join(",", cs.Select(p => (p.X - min) * 10 + p.Y - my).OrderBy(v => v)))) continue;
                        for (int col = 0; col + max - min < b.W; col++)
                        {
                            var n = b.Clone(); n.R = r; n.X = col - min; n.Y = Spec.Visible; if (!n.Fits(n.Cur.Shape, r, n.X, n.Y)) continue;
                            n.HardDrop(); Settle(n);
                            var sub = Solve(n, c, left - 1); if (sub != null) { sub.Insert(0, (hold == 1 ? "H" : "") + s + r + "." + col); return sub; }
                            if (c.Nodes > c.Limit) return null;
                        }
                    }
                }
            }
            return null;
        }

        static Puzzle Random(Random r, string kind, int n, SetKind set)
        {
            int w = kind == "rift" ? 12 : kind == "bond" ? 8 : r.Next(2) == 0 ? 6 : 8, rows = kind == "rift" ? 2 : 2 + r.Next(n > 3 ? 3 : 2);
            var g = new char[rows, w]; int fill = kind == "tilt" ? 55 : kind == "root" || kind == "crush" ? 78 : 62;
            int a = r.Next(3);
            for (int y = 0; y < rows; y++) for (int x = 0; x < w; x++)
                {
                    bool below = y == 0 || g[y - 1, x] != '.';
                    bool on = r.Next(100) < fill && (below || (kind != "plain" && kind != "rift" && r.Next(3) == 0));
                    int near = x > 0 && g[y, x - 1] != '.' ? "wts".IndexOf(g[y, x - 1]) : y > 0 && g[y - 1, x] != '.' ? "wts".IndexOf(g[y - 1, x]) : a;
                    g[y, x] = on ? "wts"[r.Next(100) < (kind == "bond" ? 85 : 55) ? near : r.Next(3)] : '.';
                }
            var sb = new StringBuilder(); for (int y = rows - 1; y >= 0; y--) { for (int x = 0; x < w; x++) sb.Append(g[y, x]); if (y > 0) sb.Append('/'); }
            var pool = set == SetKind.Four || set == SetKind.Five ? Spec.Bags[(int)set] : Enumerable.Range(0, 12).ToArray(); int sixes = set == SetKind.Six ? (n + 1) / 2 : 0;
            var bag = pool.OrderBy(_ => r.Next()).Take(n - sixes).Concat(Enumerable.Range(Spec.Six0, 60).OrderBy(_ => r.Next()).Take(sixes)).OrderBy(_ => r.Next()).Select(s => Puzzle.Name(new Piece(s, (Grain)(1 + r.Next(3)))));
            return new Puzzle { Kind = kind, W = w, Board = sb.ToString(), Pieces = string.Join(" ", bag), C1 = kind == "tilt" ? 18 : 0, C2 = kind == "root" ? 18 : 0, C3 = kind == "crush" ? 18 : 0, Rift = kind == "rift", Set = set };
        }
        static Game New(Puzzle p, bool grain = true) { var c = p.Config(0); if (!grain) c.GrainOn = false; var g = new Game(c); p.Apply(g); return g; }

        public static void Run(string[] a)
        {
            // puzzles <종류> <조각 수> <몇 개>  · 여러 종류를 동시에 돌릴 수 있음
            string kind = a[1]; int n = int.Parse(a[2]), want = int.Parse(a[3]); var set = a.Length > 4 ? (SetKind)Enum.Parse(typeof(SetKind), a[4]) : SetKind.Full; var found = new List<string>(); var end = DateTime.UtcNow.AddSeconds(45); int tried = 0;
            {
                var r = new Random(1000 * n + kind.Length * 13 + kind[0] + 7777 * (int)set);
                while (DateTime.UtcNow < end && found.Count < want)
                {
                    tried++;
                    var p = Random(r, kind, n, set); var g = New(p); if (g.BondCount > 0 && kind != "bond") continue; if (g.G.All(b => b == 0) || g.G.Take(p.W).Count(b => b != 0) == p.W) continue;
                    if (kind == "plain" || kind == "rift") { int cells = g.G.Count(b => b != 0) + p.Pieces.Split(' ').Sum(t => Spec.Cells[Puzzle.Parse(t).Shape][0].Length); if (cells % (kind == "rift" ? 6 : p.W) != 0) continue; }
                    var c = new Ctx { Limit = 60000, Skills = true }; var s = Solve(g, c, n); if (s == null || s.Count < n) continue;
                    if (kind == "tilt" && !s.Any(m => m.Contains("<") || m.Contains(">")) || kind == "root" && !s.Any(m => m.Contains("W")) || kind == "crush" && !s.Any(m => m.Contains("C"))) continue;
                    // 기믹 없이는 풀리지 않아야 함
                    if (kind != "plain")
                    {
                        var c2 = new Ctx { Limit = 60000, Skills = false }; var g2 = New(p, kind != "bond"); if (kind == "rift") g2.RiftOn = false;
                        if (Solve(g2, c2, n) != null || c2.Nodes > c2.Limit) continue;
                    }
                    found.Add($"            new Puzzle {{ Kind = \"{p.Kind}\", W = {p.W}, Board = \"{p.Board}\", Pieces = \"{p.Pieces}\", Answer = \"{string.Join(" ", s)}\"{(p.C1 > 0 ? ", C1 = 18" : "")}{(p.C2 > 0 ? ", C2 = 18" : "")}{(p.C3 > 0 ? ", C3 = 18" : "")}{(p.Rift ? ", Rift = true" : "")}{(p.Set != SetKind.Full ? ", Set = SetKind." + p.Set : "")} }},");
                }
            }
            Console.Error.WriteLine($"{kind} {n}: {found.Count}/{want} (tried {tried})"); foreach (var f in found) Console.WriteLine(f);
        }

        public static void Test()
        {
            for (int k = 0; k < Lesson.All.Length; k++)
            {
                var l = Lesson.All[k]; var g = new Game(l.Config(k)); l.Apply(g); Program.Check(!l.Goal(g), "배우기 " + (k + 1) + " 처음부터 이뤄져 있지 않음");
                foreach (var m in l.Answer.Split(' ')) Program.Check(Play(g, m), "배우기 " + (k + 1) + " 수 " + m);
                Program.Check(l.Goal(g), "배우기 " + (k + 1) + " 목표: " + g.Dump());
            }
            int i = 0;
            foreach (var p in PuzzleList.All)
            {
                var g = New(p); foreach (var m in p.Answer.Split(' ')) Program.Check(Play(g, m), "퍼즐 " + (i + 1) + " 수 " + m);
                Program.Check(Puzzle.Solved(g), "퍼즐 " + (i + 1) + " 답으로 비워짐: " + g.Dump()); i++;
            }
        }
    }
}
