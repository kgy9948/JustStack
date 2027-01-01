// 오늘의 판 · 도전장: 서버 없이 같은 판을 두기. 날짜(또는 짧은 글)만으로 어느 기기에서나 같은 규칙 · 같은 조각 차례가 나온다 (Android 판 core/Daily.kt 와 같음)
using System;
using System.Text;
using System.Text.RegularExpressions;

namespace StackNow.Core
{
    public static class Daily
    {
        static readonly Mode[] Week = { Mode.Timed, Mode.Orders, Mode.Sprint, Mode.Survive, Mode.Four, Mode.Timed, Mode.Orders };
        public static int Day(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day;
        public static DateTime Date(int day) => new DateTime(day / 10000, day / 100 % 100, day % 100);
        /// <summary>그날의 규칙. 한 주에 일곱 모드를 섞어 한 번씩, 조각 묶음과 덤 규칙은 날마다</summary>
        public static Config For(int day)
        {
            int n = (int)(Date(day) - new DateTime(2024, 1, 1)).TotalDays, at = ((n % 7) + 7) % 7; var w = (Mode[])Week.Clone(); var r = new Rng((ulong)(n - at + 100000) * 31UL); for (int i = 6; i > 0; i--) { int j = r.Next(i + 1); var t = w[i]; w[i] = w[j]; w[j] = t; }
            r = new Rng((ulong)day * 7919UL); var c = Config.For(w[at]); c.Seconds = 120; c.Goal = 30; c.Previews = 5;
            int s = r.Next(8); c.Set = s < 4 ? SetKind.Full : s < 6 ? SetKind.Four : s == 6 ? SetKind.Five : SetKind.Six; int x = r.Next(8);
            if (c.Mode != Mode.Four) { if (x == 1) c.Width = 8; else if (x == 2) c.Width = 16; else if (x == 3) c.Flow = true; else if (x == 4) c.Rift = false; } if (x == 5) c.Mirror = true; if (x == 6) c.NoHold = true;
            c.Seed = r.S; return c;
        }
    }

    /// <summary>도전장: 규칙 · 조각 차례 · 이길 값을 담은 짧은 글 (JS1-…). 받은 사람은 같은 판을 둠</summary>
    public sealed class Ticket
    {
        public Config Cfg; public long Value;
        const string Abc = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"; static readonly Mode[] Modes = { Mode.Endless, Mode.Sprint, Mode.Timed, Mode.Four, Mode.Survive, Mode.Orders };
        /// <summary>도전장을 만들 수 있는 판인가</summary>
        public static bool Can(Config c) => Array.IndexOf(Modes, c.Mode) >= 0 && (c.Mode != Mode.Four || c.Challenge) && c.Rule >= 2;
        static int Sum(byte[] b, int n) { int a = 1, s = 0; for (int i = 0; i < n; i++) { a = (a + b[i]) % 251; s = (s + a) % 251; } return s << 8 | a; }
        public static string Make(Config c, long value)
        {
            var b = new byte[22]; b[0] = (byte)Array.IndexOf(Modes, c.Mode); b[1] = (byte)c.Set; b[2] = (byte)c.Width; b[3] = (byte)((c.GrainOn ? 1 : 0) | (c.Rift ? 2 : 0) | (c.Mirror ? 4 : 0) | (c.Fade ? 8 : 0) | (c.Flow ? 16 : 0) | (c.NoHold ? 32 : 0) | (c.Assist ? 64 : 0) | (c.Touch ? 128 : 0));
            b[4] = (byte)((int)c.Gravity | c.Previews << 4); b[5] = (byte)c.Goal; b[6] = (byte)c.Seconds; b[7] = (byte)(c.Seconds >> 8); for (int i = 0; i < 8; i++) b[8 + i] = (byte)(c.Seed >> i * 8); uint v = (uint)Math.Max(0, Math.Min(uint.MaxValue, value)); for (int i = 0; i < 4; i++) b[16 + i] = (byte)(v >> i * 8);
            int s = Sum(b, 20); b[20] = (byte)s; b[21] = (byte)(s >> 8); var t = new StringBuilder("JS1"); int bits = 0, n = 0, k = 0; foreach (byte q in b) { bits = bits << 8 | q; n += 8; while (n >= 5) { n -= 5; if (k++ % 6 == 0) t.Append('-'); t.Append(Abc[bits >> n & 31]); bits &= (1 << n) - 1; } } if (n > 0) t.Append(Abc[bits << 5 - n & 31]); return t.ToString();
        }
        /// <summary>글 속에서 도전장을 찾아 읽음. 없거나 잘못 옮겨 적었거나 있을 수 없는 규칙이면 null</summary>
        public static Ticket Read(string text)
        {
            if (text == null || text.Length > 20000) return null; var m = Regex.Match(text.ToUpperInvariant(), @"JS1((?:[- ]?[0-9A-Z]){36})(?![0-9A-Z])"); if (!m.Success) return null;
            var b = new byte[22]; int bits = 0, n = 0, k = 0; foreach (char ch in m.Groups[1].Value) { if (ch == '-' || ch == ' ') continue; int q = Abc.IndexOf(ch == 'O' ? '0' : ch == 'I' || ch == 'L' ? '1' : ch); if (q < 0) return null; bits = bits << 5 | q; n += 5; if (n >= 8) { n -= 8; if (k < 22) b[k++] = (byte)(bits >> n); bits &= (1 << n) - 1; } }
            if (k != 22 || (b[20] | b[21] << 8) != Sum(b, 20) || b[0] >= Modes.Length || b[1] > (int)SetKind.Six || (b[4] & 15) > 3 || b[4] >> 4 > 6) return null; var mode = Modes[b[0]]; int f = b[3];
            var c = Config.For(mode); c.Set = (SetKind)b[1]; c.Width = b[2]; c.GrainOn = (f & 1) != 0; c.Rift = (f & 2) != 0; c.Mirror = (f & 4) != 0; c.Fade = (f & 8) != 0; c.Flow = (f & 16) != 0; c.NoHold = (f & 32) != 0; c.Assist = (f & 64) != 0; c.Touch = (f & 128) != 0; c.Gravity = (GravityKind)(b[4] & 15); c.Previews = b[4] >> 4; c.Goal = b[5]; c.Seconds = b[6] | b[7] << 8;
            ulong seed = 0; for (int i = 0; i < 8; i++) seed |= (ulong)b[8 + i] << i * 8; c.Seed = seed; long v = b[16] | (long)b[17] << 8 | (long)b[18] << 16 | (long)b[19] << 24;
            if (mode == Mode.Four ? c.Width != 4 || c.GrainOn : c.Width != 8 && c.Width != 12 && c.Width != 16) return null; if (c.Goal < 1 || c.Goal > 200 || c.Seconds < 10 || c.Seconds > 3600 || mode == Mode.Orders && !c.GrainOn) return null; return new Ticket { Cfg = c, Value = v };
        }
    }
}
