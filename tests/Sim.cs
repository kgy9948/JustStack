// 균형 재기: 컴퓨터가 모드마다 여러 판을 두고 기믹이 얼마나 나오는지 센다.  sim endless|dig [덩이 크기] · sim four · sim versus
using System;
using System.Linq;
using System.Threading.Tasks;
using StackNow.Core;

namespace StackNow.Tests
{
    static class Sim
    {
        static readonly ParallelOptions Par = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 3) };
        public static void Run(string[] a)
        {
            string what = a.Length > 1 ? a[1] : "endless";
            bool dig = what == "dig";
            if (what == "endless" || dig || what == "quad" || what == "zig" || what == "penta")
            {
                if (a.Length > 2) Spec.BondSize = int.Parse(a[2]);
                foreach (int skill in new[] { 2, 3, 5 })
                {
                    const int N = 12; var r = new double[N][];
                    Parallel.For(0, N, Par, s =>
                    {
                        var c = Config.For(what == "penta" ? Mode.Penta : what == "quad" || what == "zig" ? Mode.Quad : Mode.Endless); if (what == "zig") c.Set = SetKind.Zig; c.Gravity = GravityKind.None; c.Seed = (ulong)(s + 1); var g = new Game(c); g.Begin(); var b = new Bot(skill, c.Seed) { PaceTicks = 0 }; int slots = 0, big = 0, last = 0;
                        while (g.Phase < Phase.Over && g.Pieces < 300) { g.Step(); b.Step(g); if (dig && g.Phase == Phase.Play && g.Pieces >= last + 5) { last = g.Pieces; g.Rise((last * 7 + s) % g.W); } slots += g.Events.Count(e => e.T == Ev.SlotOpen); big += g.Events.Count(e => e.T == Ev.Wave && e.C > 0); g.Events.Clear(); }
                        r[s] = new double[] { g.Pieces, g.Lines, g.Dissolved, g.Echoes, g.Skills, slots, g.Phase == Phase.Over ? 1 : 0, big };
                    });
                    double S(int i) => r.Sum(x => x[i]); double p = S(0);
                    Console.WriteLine($"bond{Spec.BondSize} skill{skill}: over {S(6)}/{N} pieces {p / N:0} lines {S(1) / N:0} | per 100 pieces: dissolves {S(7) / p * 100:0.0} cells {S(2) / p * 100:0.0} echoes {S(3) / p * 100:0.00} skills {S(4) / p * 100:0.0} slotopen {S(5) / p * 100:0.00}");
                }
            }
            else if (what == "four")
            {
                var st = new int[24];
                Parallel.For(0, st.Length, Par, s =>
                {
                    var c = Config.For(Mode.Four); c.Gravity = GravityKind.None; c.Seed = (ulong)(s + 1); var g = new Game(c); g.Begin(); var b = new Bot(5, 1) { FourWide = true, PaceTicks = 0 };
                    while (g.Phase < Phase.Over && g.Pieces < 300) { g.Step(); b.Step(g); g.Events.Clear(); }
                    st[s] = g.BestStreak;
                });
                Array.Sort(st); Console.WriteLine("four-wide best streak: min " + st[0] + " median " + st[st.Length / 2] + " max " + st[st.Length - 1]);
            }
            else if (what == "versus")
            {
                foreach (int foe in new[] { 1, 2, 3, 4, 5 })
                {
                    const int N = 6; var r = new double[N][];
                    Parallel.For(0, N, Par, s =>
                    {
                        var c = Config.For(Mode.Versus); c.Foe = foe; c.Seed = (ulong)(s + 1); var ss = new Session(c); var b = new Bot(3, 9);
                        while (!ss.Ended && ss.Me.Tick < 240 * 360) { ss.Step(); b.Step(ss.Me); ss.Me.Events.Clear(); ss.Foe.Events.Clear(); }
                        r[s] = new double[] { ss.Winner == 1 ? 1 : 0, ss.Winner == 2 ? 1 : 0, ss.Me.Tick / 240.0, ss.Me.SentTotal, ss.Foe.SentTotal };
                    });
                    double S(int i) => r.Sum(x => x[i]);
                    Console.WriteLine($"versus skill3 vs {foe}: win {S(0)} lose {S(1)} of {N}, avg {S(2) / N:0}s, sent {S(3) / N:0} / {S(4) / N:0}");
                }
            }
        }
    }
}
