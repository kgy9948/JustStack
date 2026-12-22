// 퍼즐: 정해진 조각을 모두 써서 판을 비우기. 판 · 조각 · 답은 tests 의 PuzzleGen 이 만들고, 답이 맞는지 자동 시험이 확인한다
using System;
using System.Collections.Generic;

namespace StackNow.Core
{
    public sealed class Puzzle
    {
        public string Kind, Board, Pieces, Answer; public int W, C1, C2, C3; public bool Rift; public SetKind Set;
        const string Letters = "23vIOTSZPQVU";
        // 조각 표기: 기본 12종은 글자 하나, 나머지는 #번호. 끝 글자는 결
        public static Piece Parse(string t) => new Piece(t[0] == '#' ? int.Parse(t.Substring(1, t.Length - 2)) : Letters.IndexOf(t[0]), (Grain)" wts*o".IndexOf(t[t.Length - 1]));
        public static string Name(Piece p) => (p.Shape < 12 ? "" + Letters[p.Shape] : "#" + p.Shape) + " wts*o"[(int)p.Grain];

        public Config Config(int index) => new Config { Mode = Mode.Puzzle, Index = index, Width = W, Gravity = GravityKind.None, Rift = false, GrainOn = Kind != "plain", Previews = 6, NoHold = false, Set = Set };
        public void Apply(Game g)
        {
            g.FixedQueue = true; g.HasPiece = false; g.Queue.Clear(); foreach (var t in Pieces.Split(' ')) g.Queue.Add(Parse(t));
            g.Load(Board); g.Charge[1] = C1; g.Charge[2] = C2; g.Charge[3] = C3; g.RiftOn = Rift; g.RiftCount = 99;
            g.Begin();
        }
        public static bool Solved(Game g) => g.Phase != Phase.Clearing && g.TopRow() < 0;
    }
}
