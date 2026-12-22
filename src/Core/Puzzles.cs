// 퍼즐: 정해진 조각을 모두 써서 판을 비우기. 판 · 조각 · 답은 tests 의 PuzzleGen 이 만들고, 답이 맞는지 자동 시험이 확인한다
using System;
using System.Collections.Generic;

namespace StackNow.Core
{
    public sealed class Puzzle
    {
        public string Kind, Board, Pieces, Answer; public int W, C1, C2, C3; public bool Rift;
        const string Letters = "23vIOTSZPQVU";
        public static Piece Parse(string t) => new Piece(Letters.IndexOf(t[0]), (Grain)" wts*o".IndexOf(t[1]));
        public static string Name(Piece p) => "" + Letters[p.Shape] + " wts*o"[(int)p.Grain];

        public Config Config(int index) => new Config { Mode = Mode.Puzzle, Index = index, Width = W, Gravity = GravityKind.None, Rift = false, GrainOn = Kind != "plain", Previews = 6, NoHold = false };
        public void Apply(Game g)
        {
            g.FixedQueue = true; g.HasPiece = false; g.Queue.Clear(); foreach (var t in Pieces.Split(' ')) g.Queue.Add(Parse(t));
            g.Load(Board); g.Charge[1] = C1; g.Charge[2] = C2; g.Charge[3] = C3; g.RiftOn = Rift; g.RiftCount = 99;
            g.Begin();
        }
        public static bool Solved(Game g) => g.Phase != Phase.Clearing && g.TopRow() < 0;
    }
}
