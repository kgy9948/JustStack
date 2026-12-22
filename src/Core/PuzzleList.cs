// tests/run.sh puzzles 가 만든 퍼즐 (쉬운 것부터). 답은 자동 시험이 확인한다
namespace StackNow.Core
{
    public static class PuzzleList
    {
        public static readonly Puzzle[] All =
        {
            new Puzzle { Kind = "plain", W = 6, Board = "....../t....t", Pieces = "Pt Qs", Answer = "2.0 2.3" },
            new Puzzle { Kind = "plain", W = 6, Board = "..t.ss/..s.ws", Pieces = "2t Os", Answer = "1.3 0.0" },
            new Puzzle { Kind = "bond", W = 8, Board = "...s.sss/.s.s.sss", Pieces = "Ts vs", Answer = "0.0 1.4" },
            new Puzzle { Kind = "bond", W = 8, Board = "s..sssss/....ssss", Pieces = "Vs Os", Answer = "0.3 0.1" },
            new Puzzle { Kind = "tilt", W = 6, Board = "ss..../sww.w.", Pieces = "Qs Os", Answer = "1.2 <0.4", C1 = 18 },
            new Puzzle { Kind = "tilt", W = 6, Board = "..w.../.wwsw.", Pieces = "2w Pw", Answer = "0.0 <2.3", C1 = 18 },
            new Puzzle { Kind = "root", W = 6, Board = "..t.ss/.ttttt/.twwss", Pieces = "St Iw", Answer = "W0.0 0.0", C2 = 18 },
            new Puzzle { Kind = "root", W = 8, Board = "t.s.st../t.ssssss", Pieces = "2s Vs", Answer = "0.6 W0.1", C2 = 18 },
            new Puzzle { Kind = "crush", W = 8, Board = "..swtttt/.tssssss", Pieces = "Sw 3t", Answer = "0.0 C0.0", C3 = 18 },
            new Puzzle { Kind = "crush", W = 6, Board = "s.ww.w/ssws.w", Pieces = "Us Ss", Answer = "H1.0 C2.2", C3 = 18 },
            new Puzzle { Kind = "plain", W = 6, Board = "....../s...tw", Pieces = "2w 3w Tt", Answer = "0.2 0.3 2.0" },
            new Puzzle { Kind = "plain", W = 6, Board = "ss.t.s/ww.ttt", Pieces = "2t vw Is", Answer = "1.2 1.4 0.0" },
            new Puzzle { Kind = "plain", W = 8, Board = "....w..s/..wss..s", Pieces = "Ow 2t It", Answer = "0.5 0.0 0.0" },
            new Puzzle { Kind = "bond", W = 8, Board = ".tt.t.tt/ttttt.t.", Pieces = "2t Tt 3s", Answer = "0.3 0.5 0.0" },
            new Puzzle { Kind = "bond", W = 8, Board = "w..s..../s.s...ss", Pieces = "Ps 2s Is", Answer = "1.1 0.0 0.4" },
            new Puzzle { Kind = "bond", W = 8, Board = "ttt..ww./ttt.wwts/.twwwwww", Pieces = "Zt vt 3w", Answer = "0.0 0.0 1.3" },
            new Puzzle { Kind = "rift", W = 12, Board = "wswst.....ss/wwwwww.w..tt", Pieces = "Us St Qs", Answer = "1.10 0.5 1.8", Rift = true },
            new Puzzle { Kind = "tilt", W = 8, Board = ".ww...s./s.s...s./sts.t...", Pieces = "Os 2s Ss", Answer = "H1.3 >0.1 0.0", C1 = 18 },
            new Puzzle { Kind = "tilt", W = 8, Board = "..tt.s../t..t.ww.", Pieces = "Qs Zs 3s", Answer = "<0.4 0.2 1.7", C1 = 18 },
            new Puzzle { Kind = "tilt", W = 8, Board = "tww..t../ttwt.t..", Pieces = "Vt Tt Is", Answer = "<0.1 H0.4 0.5", C1 = 18 },
            new Puzzle { Kind = "root", W = 6, Board = "w.s.w./tws.s.", Pieces = "Tw 2t 3s", Answer = "2.0 1.3 W0.3", C2 = 18 },
            new Puzzle { Kind = "root", W = 8, Board = ".w.ts.tt/ww.wwttt", Pieces = "Qw Sw Pw", Answer = "W0.0 1.3 1.5", C2 = 18 },
            new Puzzle { Kind = "crush", W = 6, Board = ".wswst/wwwwwt/ww.wwt", Pieces = "Vt Qw Pt", Answer = "1.0 H2.3 C2.1", C3 = 18 },
            new Puzzle { Kind = "crush", W = 6, Board = "....tt/.t.sst/.t.sss", Pieces = "Pt 2w Tt", Answer = "1.3 1.0 C3.1", C3 = 18 },
            new Puzzle { Kind = "plain", W = 6, Board = "....../....../s..w../ss.wws", Pieces = "Ts 3t Vt Pt", Answer = "2.0 0.3 2.0 2.3" },
            new Puzzle { Kind = "plain", W = 6, Board = "w.s.../ssst.w", Pieces = "vw Zt Vs Pt", Answer = "H1.1 0.3 1.4 1.0" },
            new Puzzle { Kind = "plain", W = 6, Board = "w...../s..w.s/swww.s", Pieces = "vw Iw 3s Qw", Answer = "2.4 0.0 1.4 2.1" },
            new Puzzle { Kind = "bond", W = 8, Board = "sssss..s/ss.ss..s", Pieces = "Ow Pw Uw vs", Answer = "0.0 0.2 0.0 1.5" },
            new Puzzle { Kind = "root", W = 6, Board = ".tt.../ssss.w", Pieces = "2t Ts Ot Is", Answer = "0.0 1.0 0.4 W0.1", C2 = 18 },
            new Puzzle { Kind = "root", W = 6, Board = ".ssss./ttttt./ss.stt/sw.sss", Pieces = "Tw Zt 2w Us", Answer = "0.1 0.3 1.5 W2.0", C2 = 18 },
            new Puzzle { Kind = "root", W = 6, Board = "wss.w./www.ws", Pieces = "Ow Vs vs 2s", Answer = "0.0 1.3 1.2 W0.4", C2 = 18 },
            new Puzzle { Kind = "crush", W = 6, Board = "wtw.../wss.ws", Pieces = "Ow vw St It", Answer = "0.4 0.0 1.2 C0.0", C3 = 18 },
            new Puzzle { Kind = "crush", W = 6, Board = ".swwww/.wwsss/wwwt.t", Pieces = "Qt 3w Tt vs", Answer = "0.1 1.0 C2.3 1.0", C3 = 18 },
            new Puzzle { Kind = "crush", W = 8, Board = "ww..s.ww/.w..w.ww/....w.w./t.wws.ww", Pieces = "Pw 3s Ow It", Answer = "1.2 0.2 C0.4 <0.4", C3 = 18 },
            new Puzzle { Kind = "plain", W = 6, Board = "....../....../w..t../s..t..", Pieces = "2t Os Pw Iw Qs", Answer = "0.1 0.4 2.0 H0.3 0.0" },
        };
    }
}
