// StackNow 전용 규격: 결 · 조각 28종(기본 12종) · 밀어내기 규칙 · 씨앗 무작위. 화면과 관계없는 정수 계산만 쓴다 (같은 씨앗 → 같은 결과).
using System;
using System.Collections.Generic;

namespace StackNow.Core
{
    public enum Grain : byte { None = 0, Water = 1, Wood = 2, Stone = 3, Wild = 4, Rubble = 5 }

    public struct Pt { public sbyte X, Y; public Pt(int x, int y) { X = (sbyte)x; Y = (sbyte)y; } }

    public static class Spec
    {
        public const int TicksPerSec = 240;
        public const int Visible = 22, Rows = 32;      // 보이는 22줄 + 위 숨은 줄
        public static int BondSize = 12;               // 이만큼 이어지면 '덩이'
        public const int Cost = 18, Cap = 36;          // 기운: 능력 한 번 값 · 최대
        public const int RipeAge = 8;                  // 홀드에서 이만큼 묵으면 온결
        public const int ExtraLife = 24;               // 덤 홀드 칸이 열려 있는 조각 수
        public const int RiftEvery = 36, RiftWarn = 6, RiftLen = 12;
        public const int TiltRows = 6, RootDepth = 4, CrushDepth = 2;
        public const int MirrorEvery = 8;
        // 손끝 (폰): 지운 칸 60개마다 하나, 최대 셋 · 문지르기 한 번에 다섯 칸, 그동안 최대 2초 멈춤 · 손으로 가른 판은 여덟 조각
        public const int PipEvery = 60, PipMax = 3, RubCells = 5, RubHold = 480, HandRift = 8;

        // 앞의 12종이 기본 가방: 합계 48칸 = 12칸 판의 네 줄. 뒤의 16종은 네 칸 · 다섯 칸 전용 가방에만 나옴
        public static readonly string[] Names = { "두알", "막대", "꺾쇠", "장대", "네모", "가지", "번개", "맞번개", "주걱", "맞주걱", "모서리", "그릇",
            "낫", "맞낫", "긴장대", "긴낫", "맞긴낫", "어긋", "맞어긋", "갈고리", "맞갈고리", "기둥", "계단", "열십", "곁가지", "맞곁가지", "굽이", "맞굽이" };   // 뒤는 여섯 칸 60가지 (이름 없음)
        static readonly string[] Art =
        {
            "##/..", ".../###/...", "#./##", "..../####/..../....", "##/##", ".#./###/...",
            ".##/##./...", "##./.##/...", "##./###/...", ".##/###/...", "#../#../###", "#.#/###/...",
            "..#/###/...", "#../###/...", "...../...../#####/...../.....", "...#/####/..../....", "#.../####/..../....", "##../.###/..../....", "..##/###./..../....",
            ".##/##./.#.", "##./.##/.#.", "###/.#./.#.", "#../##./.##", ".#./###/.#.", "..#./####/..../....", ".#../####/..../....", "##./.#./.##", ".##/.#./##.",
            // <six>
            "....../....../######/....../....../......", "###/###/...", "..../####/##../....", "..../##../####/....",
            "..../####/#.#./....", "..../###./#.##/....", "..../####/#..#/....", "...../#####/#..../...../.....",
            "..../#.##/###./....", "..../#.#./####/....", "...../#..../#####/...../.....", "..../####/.##./....",
            "..../###./.###/....", "...../#####/.#.../...../.....", "...../##.../.####/...../.....", "...../#####/..#../...../.....",
            "...../###../..###/...../.....", "...../#####/...#./...../.....", "..../.###/###./....", "...../.####/##.../...../.....",
            "...../..###/###../...../.....", "###/##./#..", "##./###/#..", "###/#../##.",
            "##./#../###", "####/#.../#.../....", "#../###/##.", "#.#/###/#..",
            "#../###/#.#", "#.../####/#.../....", "#.../#.../####/....", "##./###/.#.",
            "##./##./.##", "##./###/..#", "#.#/###/.#.", "#.../####/.#../....",
            "#.../##../.###/....", "#.../####/..#./....", "#.../###./..##/....", "#.../####/...#/....",
            "####/.#../.#../....", "##../.###/.#../....", "##../.#../.###/....", "##../.###/..#./....",
            "##../.##./..##/....", "####/..#./..#./....", "###./..##/..#./....", ".###/##../#.../....",
            ".#../####/#.../....", "..##/###./#.../....", "..#./####/#.../....", "...#/####/#.../....",
            ".###/##../.#../....", ".#../####/.#../....", ".#../####/..#./....", "..##/###./.#../....",
            "..#./####/.#../....", "..##/###./..#./....", ".###/.#../##../....", "..##/.##./##../....",
            // </six>
        };
        public const int Six0 = 28, SixPer = 8;        // 여섯 칸 조각의 첫 번호 · 한 가방에 섞이는 수
        public const int Base = 12;                    // 기본 가방의 가짓수
        public static readonly int Count = Art.Length;
        /// <summary>가방에 들어가는 조각 (SetKind 순서)</summary>
        public static readonly int[][] Bags =
        {
            new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }, new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, new[] { 3, 5, 6, 7, 8, 9, 10, 11 },
            new[] { 3, 4, 5, 6, 7, 12, 13 }, new[] { 6, 7, 12, 13, 6, 7, 12, 13 }, new[] { 8, 9, 10, 11, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27 },
            new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 },      // 여섯 칸 묶음: 기본 12종 + 여섯 칸 60가지에서 돌아가며 8개 = 96칸 (여덟 줄)
        };
        public static readonly int[] Box = new int[Count];
        public static readonly Pt[][][] Cells = Build();   // [조각][회전][칸] · y 는 위로

        static Pt[][][] Build()
        {
            var all = new Pt[Art.Length][][];
            for (int s = 0; s < Art.Length; s++)
            {
                var rows = Art[s].Split('/'); int n = rows.Length; Box[s] = n;
                var l = new List<Pt>();
                for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) if (rows[r][c] == '#') l.Add(new Pt(c, n - 1 - r));
                all[s] = new Pt[4][]; all[s][0] = l.ToArray();
                for (int q = 1; q < 4; q++)
                {
                    var a = new Pt[l.Count];
                    for (int i = 0; i < a.Length; i++) { var p = all[s][q - 1][i]; a[i] = new Pt(p.Y, n - 1 - p.X); }
                    all[s][q] = a;
                }
            }
            return all;
        }

        /// <summary>놓인 방향 그대로의 너비 (미리 보기 크기 맞추기)</summary>
        public static readonly int[] Wide = Array.ConvertAll(Cells, c => { int a = 9, b = 0; foreach (var p in c[0]) { a = Math.Min(a, p.X); b = Math.Max(b, p.X + 1); } return b - a; });

        /// <summary>밀어내기: 제자리 → 도는 쪽 옆 → 반대 옆 → 아래 → 위 → 두 칸 옆 → 두 칸 아래 → 두 칸 위. d = 도는 쪽 (+1 오른쪽)</summary>
        public static readonly int[][] Kicks =
        {
            new[]{0,0}, new[]{1,0}, new[]{-1,0}, new[]{0,-1}, new[]{1,-1}, new[]{-1,-1}, new[]{0,1}, new[]{1,1}, new[]{-1,1},
            new[]{2,0}, new[]{-2,0}, new[]{0,-2}, new[]{1,-2}, new[]{-1,-2}, new[]{0,2},
        };
        public const int UpKicks = 4;                  // 조각마다 위로 밀릴 수 있는 횟수

        public const int LockDelay = 120, LockResets = 15;
        // 단계별 한 줄 내려오는 시간 (1/240초). 0 = 바로 바닥
        static readonly int[] Fall = { 216, 176, 143, 116, 93, 74, 58, 45, 34, 26, 19, 14, 10, 7, 5, 3, 2, 1 };
        public static int FallTicks(int level) => level < 1 ? Fall[0] : level > Fall.Length ? 0 : Fall[level - 1];
        public static int LockTicks(int level) => level <= 20 ? LockDelay : Math.Max(60, LockDelay - (level - 20) * 6);
    }

    /// <summary>씨앗 무작위 (xorshift64*) — .NET 판에 따라 달라지지 않게 직접</summary>
    public struct Rng
    {
        public ulong S;
        public Rng(ulong seed) { S = seed * 0x9E3779B97F4A7C15UL ^ 0xD1B54A32D192ED03UL; if (S == 0) S = 1; Next(100); Next(100); }
        public int Next(int n)
        {
            S ^= S >> 12; S ^= S << 25; S ^= S >> 27;
            return (int)(((S * 0x2545F4914F6CDD1DUL) >> 33) % (ulong)n);
        }
    }

    public enum Mode { Endless, Sprint, Timed, Four, Survive, Puzzle, Versus, Practice, Lesson, Quad, Penta, Orders }
    public enum Act : byte { Left, Right, Soft, Hard, Cw, Ccw, Flip, Hold, Slot, Water, Wood, Stone, Shake, Split }
    public enum GravityKind { Normal, Slow, Fast, Instant, None }
    public enum SetKind { Full, Small, Big, Four, Zig, Five, Six }

    /// <summary>한 판의 모든 규칙. 다시 보기에 그대로 저장</summary>
    public sealed class Config
    {
        public Mode Mode; public ulong Seed = 1;
        public int Width = 12; public bool GrainOn = true, Rift = true, Mirror, Fade, Flow, NoHold, Touch;
        public GravityKind Gravity; public SetKind Set; public int Previews = 5;
        public int Goal = 30, Seconds = 120, Foe = 2, Index; public bool Challenge = true;
        // 조작 느낌 (1/240초)
        public int Das = 36, Arr = 6, SoftArr = 6;                      // 옛 규칙(1)
        // 규칙 2 (1.2.0): 지우는 동안 멈추지 않음 · 속도를 0.01 단위로. Das100 = 0.01 ms, Move100 · Soft100 = 1초에 몇 칸 × 100 (0 = 즉시)
        public int Rule = 2, Das100 = 15000, Move100 = 4000, Soft100 = 4000;
        /// <summary>어시스트로 둔 판인가 (규칙은 같고 기록만 따로)</summary>
        public bool Assist;

        /// <summary>기록을 나누는 이름: 모드 + 규칙 (조작 느낌 · 씨앗은 빼고)</summary>
        public string Key()
        {
            string s = Mode.ToString();
            if (Mode == Mode.Sprint) s += Goal; if (Mode == Mode.Timed) s += Seconds; if (Mode == Mode.Versus) s += Foe; if (Mode == Mode.Puzzle) s += Index;
            return s + "|" + Variant();
        }
        public string Variant()
        {
            string s = "w" + Width;
            if (!GrainOn) s += "-plain"; if (!Rift || !GrainOn) s += "-norift"; if (Mirror) s += "-mirror"; if (Fade) s += "-fade"; if (Flow) s += "-flow";
            if (NoHold) s += "-nohold"; if (Gravity != 0) s += "-" + Gravity; if (Set != 0) s += "-" + Set; if (Previews == 0) s += "-blind"; if (Touch) s += "-touch"; if (Assist) s += "-assist";
            return s;
        }
        /// <summary>끝없이 두는 모드 (네 칸 · 다섯 칸 조각 전용도 같은 진행)</summary>
        public bool Endless => Mode == Mode.Endless || Mode == Mode.Quad || Mode == Mode.Penta;
        /// <summary>이 모드에서 고를 수 있는 가방</summary>
        public static bool SetOk(Mode m, SetKind s) => m == Mode.Quad ? s == SetKind.Four || s == SetKind.Zig : m == Mode.Penta ? s == SetKind.Five : s >= 0 && s <= SetKind.Six;
        public Config Clone() => (Config)MemberwiseClone();
        public static Config For(Mode m)
        {
            var c = new Config { Mode = m };
            if (m == Mode.Four) { c.Width = 4; c.GrainOn = false; c.Rift = false; }
            if (m == Mode.Quad) c.Set = SetKind.Four; if (m == Mode.Penta) c.Set = SetKind.Five;
            if (m == Mode.Practice) { c.Gravity = GravityKind.None; c.Rift = false; }
            return c;
        }
    }
}
