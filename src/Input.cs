// 입력: 키보드(누른 순간을 틱에 맞춰 넣음) · 게임패드(XInput) · 키 바꾸기
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NowKit;
using StackNow.Core;

namespace StackNow
{
    public static class Input
    {
        public static readonly string[] ActNames = { "왼쪽으로", "오른쪽으로", "천천히 내리기", "바로 내리기", "오른쪽 회전", "왼쪽 회전", "180도 회전", "홀드", "홀드 칸 고르기", "물결: 기울이기", "나뭇결: 뿌리내리기", "돌결: 짓누르기", "되돌리기 (연습)", "다시 시작", "일시정지" };
        public const int Undo = 12, Restart = 13, Pause = 14, Count = 15;
        // 동작마다 키 두 개 · 게임패드 단추 하나
        public static Keys[,] Key = new Keys[Count, 2]; public static int[] Pad = new int[Count];
        static readonly Keys[,] DefKey =
        {
            { Keys.Left, Keys.None }, { Keys.Right, Keys.None }, { Keys.Down, Keys.None }, { Keys.Space, Keys.None }, { Keys.Up, Keys.X }, { Keys.Z, Keys.LControlKey }, { Keys.A, Keys.None }, { Keys.C, Keys.LShiftKey }, { Keys.V, Keys.Tab },
            { Keys.Q, Keys.D1 }, { Keys.W, Keys.D2 }, { Keys.E, Keys.D3 }, { Keys.Back, Keys.U }, { Keys.R, Keys.None }, { Keys.Escape, Keys.P },
        };
        // XInput 비트: 1 위 2 아래 4 왼 8 오른 10 시작 20 뒤로 40 L3 80 R3 100 LB 200 RB 1000 A 2000 B 4000 X 8000 Y · 10000 LT 20000 RT · 오른 막대 왼/위/오른 40000 80000 100000
        static readonly int[] DefPad = { 4, 8, 2, 1, 0x2000, 0x1000, 0x8000, 0x100, 0x4000, 0x40000, 0x80000, 0x100000, 0x20, 0x80, 0x10 };

        public static void Load()
        {
            for (int i = 0; i < Count; i++) { for (int k = 0; k < 2; k++) Key[i, k] = (Keys)(int)Kit.GetNum("key." + i + "." + k, (int)DefKey[i, k]); Pad[i] = (int)Kit.GetNum("pad." + i, DefPad[i]); }
        }
        public static void Reset() { for (int i = 0; i < Count; i++) { Kit.Set("key." + i + ".0", null); Kit.Set("key." + i + ".1", null); Kit.Set("pad." + i, null); } Load(); }
        public static void Bind(int act, int slot, Keys k)
        {
            // 같은 키가 다른 동작에 있으면 거기서 뺌
            for (int i = 0; i < Count; i++) for (int j = 0; j < 2; j++) if (k != Keys.None && Key[i, j] == k && (i != act || j != slot)) { Key[i, j] = Keys.None; Kit.Set("key." + i + "." + j, 0); }
            Key[act, slot] = k; Kit.Set("key." + act + "." + slot, (int)k);
        }
        public static void BindPad(int act, int b) { for (int i = 0; i < Count; i++) if (Pad[i] == b && i != act) { Pad[i] = 0; Kit.Set("pad." + i, 0); } Pad[act] = b; Kit.Set("pad." + act, b); }
        public static int Find(Keys k) { for (int i = 0; i < Count; i++) if (Key[i, 0] == k || Key[i, 1] == k) return i; return -1; }

        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint c, uint t);
        /// <summary>왼쪽 · 오른쪽 Shift/Ctrl/Alt 구별</summary>
        public static Keys Decode(IntPtr w, IntPtr l)
        {
            int vk = (int)w; long lp = l.ToInt64(); bool ext = (lp >> 24 & 1) != 0;
            if (vk == 0x10) return (Keys)MapVirtualKey((uint)(lp >> 16 & 0xff), 3); if (vk == 0x11) return ext ? Keys.RControlKey : Keys.LControlKey; if (vk == 0x12) return ext ? Keys.RMenu : Keys.LMenu;
            // 숫자판(NumLock 이 꺼져 있어도)을 화살표와 구별 → 둘이서 할 때 둘째 사람의 키
            if (!ext) switch ((Keys)vk) { case Keys.Left: return Keys.NumPad4; case Keys.Right: return Keys.NumPad6; case Keys.Up: return Keys.NumPad8; case Keys.Down: return Keys.NumPad2; case Keys.Clear: return Keys.NumPad5; case Keys.Home: return Keys.NumPad7; case Keys.PageUp: return Keys.NumPad9; case Keys.End: return Keys.NumPad1; case Keys.PageDown: return Keys.NumPad3; case Keys.Insert: return Keys.NumPad0; case Keys.Delete: return Keys.Decimal; }
            return (Keys)vk;
        }
        /// <summary>둘이서 할 때 둘째 사람: 숫자판 (게임패드가 있으면 게임패드도)</summary>
        public static readonly Keys[] Key2 = { Keys.NumPad4, Keys.NumPad6, Keys.NumPad5, Keys.NumPad0, Keys.NumPad8, Keys.NumPad7, Keys.NumPad9, Keys.Decimal, Keys.Add, Keys.NumPad1, Keys.NumPad2, Keys.NumPad3 };
        public static int Find2(Keys k) => Array.IndexOf(Key2, k);
        public static string Label2(Act a) => PadOn && Pad[(int)a] != 0 ? PadName(Pad[(int)a]) : KeyName(Key2[(int)a]);
        public static string KeyName(Keys k)
        {
            switch (k)
            {
                case Keys.None: return "—"; case Keys.Left: return "←"; case Keys.Right: return "→"; case Keys.Up: return "↑"; case Keys.Down: return "↓"; case Keys.Space: return "Space"; case Keys.LShiftKey: return "L Shift"; case Keys.RShiftKey: return "R Shift";
                case Keys.LControlKey: return "L Ctrl"; case Keys.RControlKey: return "R Ctrl"; case Keys.LMenu: return "L Alt"; case Keys.RMenu: return "R Alt"; case Keys.Back: return "Backspace"; case Keys.Return: return "Enter"; case Keys.Escape: return "Esc"; case Keys.Capital: return "Caps";
                case Keys.Oemcomma: return ","; case Keys.OemPeriod: return "."; case Keys.OemQuestion: return "/"; case Keys.OemSemicolon: return ";"; case Keys.OemQuotes: return "'"; case Keys.OemOpenBrackets: return "["; case Keys.OemCloseBrackets: return "]"; case Keys.OemMinus: return "-"; case Keys.Oemplus: return "="; case Keys.Oemtilde: return "`";
            }
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return "Num " + ((int)k - (int)Keys.NumPad0); if (k == Keys.Decimal) return "Num ."; if (k == Keys.Add) return "Num +";
            if (k >= Keys.D0 && k <= Keys.D9) return ((int)k - (int)Keys.D0).ToString();
            return k.ToString();
        }
        public static string PadName(int b)
        {
            switch (b)
            {
                case 0: return "—"; case 1: return "D↑"; case 2: return "D↓"; case 4: return "D←"; case 8: return "D→"; case 0x10: return "Menu"; case 0x20: return "View"; case 0x40: return "L3"; case 0x80: return "R3"; case 0x100: return "LB"; case 0x200: return "RB";
                case 0x1000: return "A"; case 0x2000: return "B"; case 0x4000: return "X"; case 0x8000: return "Y"; case 0x10000: return "LT"; case 0x20000: return "RT"; case 0x40000: return "RS←"; case 0x80000: return "RS↑"; case 0x100000: return "RS→"; case 0x200000: return "RS↓";
            }
            return "?";
        }
        /// <summary>화면에 보일 이름: 마지막으로 쓴 장치에 맞춤</summary>
        public static bool PadLast;
        public static string Label(int act) => PadLast && Pad[act] != 0 ? PadName(Pad[act]) : KeyName(Key[act, 0] != Keys.None ? Key[act, 0] : Key[act, 1]);
        public static string Label(Act a) => Label((int)a);

        // ── 게임패드 ──
        [StructLayout(LayoutKind.Sequential)] struct XState { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
        [DllImport("xinput1_4.dll")] static extern int XInputGetState(int i, out XState s);
        static int _pad = -1; static long _nextScan; public static bool PadOn => _pad >= 0;
        public static int PadState;
        /// <summary>지금 눌린 단추 (왼 막대는 십자 단추로). 없을 때는 2초에 한 번만 찾음 (찾기는 느림)</summary>
        public static int Poll()
        {
            try
            {
                if (_pad < 0)
                {
                    long now = Environment.TickCount & 0x7fffffff; if (now < _nextScan) return PadState = 0; _nextScan = now + 2000;
                    for (int i = 0; i < 4; i++) if (XInputGetState(i, out _) == 0) { _pad = i; break; }
                    if (_pad < 0) return PadState = 0;
                }
                if (XInputGetState(_pad, out var s) != 0) { _pad = -1; return PadState = 0; }
                int b = s.Buttons; if (s.LT > 60) b |= 0x10000; if (s.RT > 60) b |= 0x20000;
                const int D = 16000; if (s.LX < -D) b |= 4; if (s.LX > D) b |= 8; if (s.LY < -D) b |= 2; if (s.LY > 26000) b |= 1;
                if (s.RX < -D) b |= 0x40000; if (s.RY > D) b |= 0x80000; if (s.RX > D) b |= 0x100000; if (s.RY < -D) b |= 0x200000;
                return PadState = b;
            }
            catch (DllNotFoundException) { _nextScan = long.MaxValue; return PadState = 0; }
        }
    }
}
