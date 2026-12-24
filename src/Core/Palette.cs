// 나만의 색: 색 하나로 팔레트를 만들거나 NOWP1 코드로 나눔 (다른 Now 앱의 팔레트 코드와 같은 형식 · Android 판 Palette.kt 와 같은 계산). 색 = 0xRRGGBB
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NowKit;

namespace StackNow.Core
{
    /// <summary>색 열둘: window surface surface2 line text sub accent onAccent accent2 good warn danger</summary>
    public sealed class Palette
    {
        public const string Id = "theme.mine", Head = "NOWP1."; public string Name = ""; public bool Dark; public int[] C;

        /// <summary>게임 화면 색 열 가지로: 바탕 · 판 · 판2 · 선 · 글 · 작은 글 · 강조 · 강조 위 글 · 그릇 · 줄무늬</summary>
        public int[] Roles() { var c = Safe(C, Dark); int tray = Dark ? Mix(c[0], 0, 0.32) : Mix(c[2], c[3], 0.30); return new[] { c[0], c[1], c[2], c[3], c[4], c[5], c[6], c[7], tray, Dark ? Mix(tray, c[2], 0.45) : Mix(tray, c[3], 0.40) }; }

        public string Write()
        {
            string j = MiniJson.Write(MiniJson.O("v", 1.0, "n", Name, "d", Dark, "c", C.Select(v => (object)("#" + (v & 0xFFFFFF).ToString("X6"))).ToList()));
            return Head + Convert.ToBase64String(Encoding.UTF8.GetBytes(j)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
        /// <summary>코드를 읽음. 모양이 하나라도 다르면 null</summary>
        public static Palette Parse(string t)
        {
            try
            {
                t = (t ?? "").Trim(); if (!t.StartsWith(Head, StringComparison.Ordinal) || t.Length > 4000) return null; string b = t.Substring(Head.Length).TrimEnd('=').Replace('-', '+').Replace('_', '/');
                var o = MiniJson.Obj(MiniJson.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(b + new string('=', (4 - b.Length % 4) % 4))))); if (o == null || !o.TryGetValue("v", out var v) || !(v is double d) || d != 1 || !o.TryGetValue("d", out var dk) || !(dk is bool dark)) return null;
                var l = o.TryGetValue("c", out var q) ? q as List<object> : null; if (l == null || l.Count != 12 || l.Any(x => !(x is string s) || !Regex.IsMatch(s, "^#[0-9A-Fa-f]{6}$"))) return null;
                return new Palette { Name = new string(((o.TryGetValue("n", out var n) ? n as string : null) ?? "").Where(x => !char.IsControl(x)).Take(40).ToArray()), Dark = dark, C = l.Select(x => Convert.ToInt32(((string)x).Substring(1), 16)).ToArray() };
            }
            catch (Exception) { return null; }
        }

        static int Mix(int a, int b, double t) { int F(int s) { int x = a >> s & 255, y = b >> s & 255; return (int)(x + (y - x) * t) << s; } return F(16) | F(8) | F(0); }
        public static double Lum(int c) { double L(int v) { double x = (v & 255) / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); } return 0.2126 * L(c >> 16) + 0.7152 * L(c >> 8) + 0.0722 * L(c); }
        public static double Contrast(int a, int b) { double x = Lum(a), y = Lum(b); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }
        static int Push(int c, int[] on, double need, bool dark) { for (int i = 0; i < 40 && on.Any(b => Contrast(c, b) < need); i++) c = Mix(c, dark ? 0xFFFFFF : 0, 0.08); return c; }
        /// <summary>남이 준 코드라도 글자가 안 읽히는 화면이 되지 않게 모자란 대비를 채움</summary>
        static int[] Safe(int[] c, bool dark)
        {
            var o = (int[])c.Clone(); for (int i = 0; i < 4; i++) if (dark && Lum(o[i]) > 0.16) o[i] = Mix(o[i], 0, 0.6); else if (!dark && Lum(o[i]) < 0.40) o[i] = Mix(o[i], 0xFFFFFF, 0.65);
            var b = new[] { o[0], o[1], o[2] }; o[4] = Push(o[4], b, 7, dark); o[5] = Push(o[5], b, 4.5, dark); o[6] = Push(o[6], b, 3, dark); if (Contrast(o[7], o[6]) < 4.5) o[7] = Contrast(0xFFFFFF, o[6]) >= Contrast(0, o[6]) ? 0xFFFFFF : 0x101010; return o;
        }

        /// <summary>색조(0~360) · 진하기(0~1) 하나로 만든 팔레트</summary>
        public static Palette Make(double h, double s, bool dark)
        {
            double c = 0.008 + s * 0.030, ac = 0.06 + s * 0.12; int Q(double l, double k, double a = -1000) => Oklch(l, k, a < -900 ? h : a);
            var r = dark ? new[] { Q(0.215, c), Q(0.265, c * 1.1), Q(0.325, c * 1.2), Q(0.405, c * 1.4), Q(0.955, c * 0.35), Q(0.74, c * 0.9), Q(0.77, ac), Q(0.20, ac * 0.25), Q(0.74, ac, h + 150), Q(0.76, 0.13, 145), Q(0.80, 0.13, 80), Q(0.70, 0.16, 25) }
                         : new[] { Q(0.957, c * 0.55), Q(0.992, c * 0.25), Q(0.918, c * 0.8), Q(0.848, c * 1.2), Q(0.27, c * 1.2), Q(0.49, c * 1.4), Q(0.50, ac), 0xFFFFFF, Q(0.52, ac, h + 150), Q(0.50, 0.12, 145), Q(0.55, 0.12, 75), Q(0.52, 0.18, 27) };
            return new Palette { Dark = dark, C = Safe(r, dark) };
        }
        static int Oklch(double l, double c, double h)
        {
            for (; ; c = Math.Max(0, c - 0.004))
            {
                double a = c * Math.Cos(h * Math.PI / 180), b = c * Math.Sin(h * Math.PI / 180), x = Math.Pow(l + 0.3963377774 * a + 0.2158037573 * b, 3), y = Math.Pow(l - 0.1055613458 * a - 0.0638541728 * b, 3), z = Math.Pow(l - 0.0894841775 * a - 1.2914855480 * b, 3);
                var v = new[] { 4.0767416621 * x - 3.3077115913 * y + 0.2309699292 * z, -1.2684380046 * x + 2.6097574011 * y - 0.3413193965 * z, -0.0041960863 * x - 0.7034186147 * y + 1.7076147010 * z }; if (c > 0 && v.Any(q => q <= -0.0005 || q >= 1.0005)) continue;
                int E(double q) { double w = Math.Max(0, Math.Min(1, q)); return (int)Math.Floor((w <= 0.0031308 ? 12.92 * w : 1.055 * Math.Pow(w, 1 / 2.4) - 0.055) * 255 + 0.5); } return E(v[0]) << 16 | E(v[1]) << 8 | E(v[2]);
            }
        }
    }
}
