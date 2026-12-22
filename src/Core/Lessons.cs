// 배우기: 규칙마다 작은 판 하나. 목표를 이루면 다음으로, 조각이 떨어지면 다시. 모범 답은 자동 시험이 확인한다
using System;

namespace StackNow.Core
{
    public sealed class Lesson
    {
        public string Title, Text, Board = "", Pieces, Answer; public int C1, C2, C3, Age; public bool Rift; public bool Grain = true; public Func<Game, bool> Goal; public string GoalText;

        public Config Config(int i) => new Config { Mode = Mode.Lesson, Index = i, Gravity = GravityKind.None, Rift = false, GrainOn = Grain, Previews = 5 };
        public void Apply(Game g)
        {
            g.FixedQueue = true; g.HasPiece = false; g.Queue.Clear(); foreach (var t in Pieces.Split(' ')) g.Queue.Add(Puzzle.Parse(t));
            g.Load(Board); g.Charge[1] = C1; g.Charge[2] = C2; g.Charge[3] = C3; g.RiftOn = Rift; g.RiftCount = 99;
            if (Age > 0) g.Slots[0] = new Slot { Full = true, P = Puzzle.Parse("Os"), Age = Age };
            g.Begin();
        }

        public static readonly Lesson[] All =
        {
            new Lesson { Title = "옮기고 내리기", Grain = false, Text = "조각을 옮겨 빈자리에 놓고, 바로 내리기로 떨어뜨리세요. 흐린 그림자가 떨어질 자리입니다. 가로 열두 칸이 차면 줄이 지워집니다.", GoalText = "줄 하나 지우기",
                Board = "wtswts..wtsw", Pieces = "2t Ow Tt", Goal = g => g.Lines >= 1, Answer = "0.6" },
            new Lesson { Title = "돌려 넣기", Grain = false, Text = "양쪽 회전과 180도 회전이 있습니다. 벽이나 다른 조각에 걸리면 도는 쪽 옆 → 아래 → 위 순서로 살짝 밀려 들어갑니다.", GoalText = "네 줄 한꺼번에 지우기",
                Board = "wtswtswtsws./tswtswtswtw./swtswtswtst./wtswtswtsws.", Pieces = "It It Ow", Goal = g => g.MaxLines >= 4, Answer = "1.11" },
            new Lesson { Title = "결 잇기", Text = "조각에는 물결 · 나뭇결 · 돌결이 있습니다. 같은 결이 맞닿아 열두 칸 이상 이어지면 '덩이'가 되고 둘레가 밝아집니다.", GoalText = "덩이 만들기",
                Board = "wwww......../wwwwt.......", Pieces = "Ow Os Ow", Goal = g => g.BondCount >= 1, Answer = "0.4" },
            new Lesson { Title = "덩이 녹이기", Text = "지워지는 줄이 덩이를 지나면 덩이가 통째로 녹아 사라집니다. 줄 하나로 훨씬 많이 지우고, 녹은 칸만큼 기운도 모입니다.", GoalText = "덩이 녹이기",
                Board = "wwwww......./wwwww......./wwwwwtstsst.", Pieces = "2t 3s Ow", Goal = g => g.Dissolved >= 8, Answer = "1.11" },
            new Lesson { Title = "울림", Text = "덩이가 녹은 세로줄은 헐거워져 빈칸까지 메우며 내려앉습니다. 이때 새로 맞춰진 반 줄(여섯 칸)도 저절로 지워지는데, 이것이 울림입니다. 울리거나 한 번에 열두 칸 넘게 녹이면 덤 홀드 칸이 스물네 조각 동안 열립니다.", GoalText = "울림 일으키기",
                Board = "tsts......../wwww......../wwwwwwtstst./wwwwtt......", Pieces = "2s 3t Os", Goal = g => g.Echoes >= 1, Answer = "1.11" },
            new Lesson { Title = "물결 기운: 기울이기", Text = "지워진 칸은 그 결의 기운이 됩니다. 열여덟이 모이면 능력을 씁니다. 물결은 위쪽 여섯 줄을 마지막으로 움직인 쪽으로 기울여 빈칸을 반대쪽에 모읍니다.", GoalText = "기울인 뒤 세 줄 한꺼번에 지우기", C1 = 18,
                Board = "wts.wtstwtst/stwtswt.stws/wtwt.stwtsts", Pieces = "3t 3s Ow", Goal = g => g.MaxLines >= 3, Answer = "<1.11" },
            new Lesson { Title = "나뭇결 기운: 뿌리내리기", Text = "나뭇결은 채웁니다. 지금 조각이 놓일 때 바로 아래 빈칸으로 뿌리가 자라, 칸마다 네 칸까지 메웁니다. 다시 누르면 취소됩니다.", GoalText = "뿌리로 메워 두 줄 지우기", C2 = 18,
                Board = "wtst...swtst/tswtt.tstwts/wtsws.wtswtw", Pieces = "3w Os Os", Goal = g => g.Lines >= 2 && g.Skills > 0, Answer = "W0.4" },
            new Lesson { Title = "돌결 기운: 짓누르기", Text = "돌결은 부숩니다. 지금 조각이 놓일 때 두 줄 더 파고들며 걸리는 칸을 부수고 그 자리를 차지합니다. 덮인 빈칸을 다시 채울 때 쓰세요.", GoalText = "짓눌러서 두 줄 지우기", C3 = 18,
                Board = "wtstwt....../stwtstwts.wt/wtswtswtw.ts", Pieces = "2w 2s Os", Goal = g => g.Lines >= 2 && g.Skills > 0, Answer = "C1.9" },
            new Lesson { Title = "묵힌 조각", Text = "홀드에 넣어 둔 조각은 조각을 놓을 때마다 묵습니다. 여덟 번 묵으면 어떤 결과도 이어지는 '온결'이 됩니다. 오래 아낄수록 좋지만 그동안 칸을 못 씁니다. 지금 홀드의 네모는 한 번만 더 묵으면 됩니다.", GoalText = "온결로 두 결을 이어 덩이 만들기", Age = 7,
                Board = "wwwww..tttt./wwwww..tttt.", Pieces = "2s Tw Ts", Goal = g => g.BondCount >= 1 || g.Dissolved > 0, Answer = "0.0 H0.5" },
            new Lesson { Title = "갈라짐", Text = "판은 서른여섯 조각마다 가운데가 갈라집니다(여섯 조각 앞서 알림). 열두 조각 동안은 왼쪽 여섯 칸, 오른쪽 여섯 칸이 따로 지워지고 따로 내려앉습니다. 반 줄 둘이 한 줄입니다.", GoalText = "양쪽 반 줄 모두 지우기", Rift = true,
                Board = "wtsw........", Pieces = "2t Is 2w Tw", Goal = g => g.HalfLines >= 2, Answer = "0.4 0.6 0.10" },
        };
    }
}
