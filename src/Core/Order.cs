// 주문: 이 게임의 결 규칙으로만 이룰 수 있는 일을 정해진 조각 수 안에. 두 장이 나란히 놓이고, 마치면 새 주문이 온다 (Android 판 core/Order.kt 와 같음)
using System;

namespace StackNow.Core
{
    /// <summary>결 모으기 · 한꺼번에 녹이기 · 울림 · 한꺼번에 몇 줄 · 이어 지우기</summary>
    public enum Ask { Grain, Melt, Echo, Lines, Streak }
    public struct Order { public Ask T; public int Grain, Need, Got, Left, Total, Pay; }

    public sealed class OrderBook
    {
        public const int MissRows = 2, Gift = 6;       // 놓친 주문 하나에 올라오는 줄 · 마친 주문 하나에 결마다 받는 기운
        public readonly Order[] Now = new Order[2]; public int Done, Missed; public Rng Rng; readonly int _w; int _made;
        public OrderBook(ulong seed, int width) { Rng = new Rng(seed ^ 0x0DE5UL); _w = width; Now[0] = Make(-1); Now[1] = Make((int)Now[0].T); }
        OrderBook(OrderBook o) { Now[0] = o.Now[0]; Now[1] = o.Now[1]; Done = o.Done; Missed = o.Missed; Rng = o.Rng; _w = o._w; _made = o._made; }
        public OrderBook Clone() => new OrderBook(this);

        /// <summary>새 주문. 옆에 놓인 것과 다른 종류로, 마친 수가 늘수록 조금씩 어렵게</summary>
        Order Make(int other)
        {
            int n = _made++, t = Math.Min(6, Done / 3), k = n == 0 ? (int)Ask.Grain : n == 1 ? (int)Ask.Lines : Rng.Next(5); if (k == other) k = (k + 1 + Rng.Next(4)) % 5;
            var o = new Order { T = (Ask)k }; int left;
            switch (o.T)
            {
                case Ask.Grain: o.Grain = 1 + Rng.Next(3); o.Need = 16 + 3 * t; left = 20 + t; o.Pay = 600 + 75 * t; break;
                case Ask.Melt: o.Need = 6 + 2 * t; left = 30 + t; o.Pay = 900 + 150 * t; break;
                case Ask.Echo: o.Need = 1; left = 44 - t; o.Pay = 1800; break;
                case Ask.Lines: o.Need = t < 2 ? 2 : t < 5 ? 3 : 4; left = 14 + o.Need * 7; o.Pay = 400 * o.Need; break;
                default: o.Need = t < 4 ? 2 : 3; left = 14 + o.Need * 7; o.Pay = 450 * o.Need; break;
            }
            o.Left = o.Total = left * _w / 12; return o;
        }

        /// <summary>조각 하나를 놓고 난 뒤. half 지운 반 줄 · melt 덩이로 녹은 칸 · wave 울림 차례 · grain 결마다 사라진 칸. 돌려주는 값 = 이번에 마친(1 · 2) · 놓친(4 · 8) 자리</summary>
        public int Turn(int half, int melt, int wave, int[] grain, bool count)
        {
            int r = 0;
            for (int i = 0; i < 2; i++)
            {
                switch (Now[i].T)
                {
                    case Ask.Grain: Now[i].Got += grain[Now[i].Grain] + grain[4]; break; case Ask.Melt: Now[i].Got = Math.Max(Now[i].Got, melt); break; case Ask.Echo: if (wave >= 2) Now[i].Got++; break;
                    case Ask.Lines: Now[i].Got = Math.Max(Now[i].Got, half / 2); break; default: if (count) Now[i].Got = half > 0 ? Now[i].Got + 1 : 0; break;
                }
                if (Now[i].Got >= Now[i].Need) { Now[i].Got = Now[i].Need; r |= 1 << i; } else if (count && --Now[i].Left <= 0) r |= 4 << i;
            }
            return r;
        }
        /// <summary>마친 주문의 값: 남긴 조각마다 20점, 마친 수마다 5%씩 두 배까지</summary>
        public int Worth(int i) => (Now[i].Pay + Now[i].Left * 20) * (20 + Math.Min(Done, 20)) / 20;
        public void Next(int i) => Now[i] = Make((int)Now[1 - i].T);
    }
}
