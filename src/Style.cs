// 상점에서 고르는 꾸밈: 움직이는 배경 · 판 테두리 · 내려놓기 자취 · 숫자 모양 · 칭호 배지 (Android 판 Style.kt 와 같은 그림)
using System;
using System.Linq;
using C4 = SharpDX.Mathematics.Interop.RawColor4;

namespace StackNow
{
    public static class Deco
    {
        static float Rnd(int i, int n) { unchecked { int v = i * 374761393 + n * 668265263; v = (v ^ (int)((uint)v >> 13)) * 1274126177; return ((v ^ (int)((uint)v >> 16)) & 0xFFFF) / 65536f; } }
        static float Sin(float v) => (float)Math.Sin(v); static float Cos(float v) => (float)Math.Cos(v); static float Abs(float v) => Math.Abs(v); static float Min(float a, float b) => Math.Min(a, b); static float Max(float a, float b) => Math.Max(a, b);
        static float Mod(float a, float b) { float r = a % b; return r < 0 ? r + b : r; } static C4 A(C4 c, float a) => Gfx.A(c, Max(0, Min(1, a))); static C4 Hex(int c) => Gfx.Hex(c); static C4 White(float a) => new C4(1, 1, 1, a);
        public static C4 Gold(Skin k) => Hex(k.Dark ? 0xF0C95C : 0x96690C);

        // ═══════════ 움직이는 배경 (t = 초. 흔들림 줄이기를 켜면 멈춘 그림) ═══════════
        public static void Back(Gfx g, Skin k, int st, float t, float x, float y, float w, float h)
        {
            var e = k.Edge; float a = k.Dark ? .55f : .75f, z = Min(1, w / 360 + .25f); int many = w > 700 ? 2 : 1;   // 넓은 창에서는 허전하지 않게 두 배
            switch (st)
            {
                case 10: for (int i = 0; i < 46 * many; i++) { float tw = .35f + .65f * Abs(Sin(t * (.35f + Rnd(i, 3) * .5f) + i)), r = (i % 9 == 0 ? 1.9f : 1.1f) * z, sx = x + Rnd(i, 1) * w, sy = y + Rnd(i, 2) * h; g.Dot(sx, sy, r, A(k.Sub, .55f * tw)); if (i % 9 == 0) { g.Line(sx - r * 3, sy, sx + r * 3, sy, A(k.Sub, .30f * tw), .8f); g.Line(sx, sy - r * 3, sx, sy + r * 3, A(k.Sub, .30f * tw), .8f); } } break;
                case 11: for (int i = 0; i < 34 * many; i++) { float sp = 12 + Rnd(i, 4) * 16, sy = y + Mod(Rnd(i, 2) * h + t * sp, h), sx = x + Rnd(i, 1) * w + Sin(t * .6f + i) * 9; g.Dot(sx, sy, (1.6f + Rnd(i, 5) * 2.6f) * z, A(k.Dark ? k.Text : e, k.Dark ? .22f : .85f)); } break;
                case 12: for (int i = 0; i < 16 * many; i++) { float sp = 14 + Rnd(i, 4) * 12, q = t * (.7f + Rnd(i, 5) * .5f) + i * 2, sx = x + Rnd(i, 1) * w + Sin(q) * 22, sy = y + Mod(Rnd(i, 2) * h + t * sp, h); Leaf(g, sx, sy, 7 * z + 2, Sin(q * 1.3f) * 1.1f + i, A(i % 3 == 0 ? k.Grain[2] : e, i % 3 == 0 ? .30f : a)); } break;
                case 13: for (int i = 0; i < 14 * many; i++) { float sx = x + Rnd(i, 1) * w + Sin(t * .31f + i * 1.7f) * 26, sy = y + (.25f + Rnd(i, 2) * .72f) * h + Cos(t * .27f + i * 2.1f) * 20, on = Max(0, Sin(t * .9f + i * 2.4f)); var c = k.Dark ? Hex(0xE9E27A) : k.Accent; g.Dot(sx, sy, 7 * z, A(c, .10f * on)); g.Dot(sx, sy, 2.1f * z, A(c, .15f + .55f * on)); } break;
                case 14: for (int i = 0; i < 20 * many; i++) { float sp = 10 + Rnd(i, 4) * 18, r = (3 + Rnd(i, 5) * 10) * z, sy = y + h + r - Mod(Rnd(i, 2) * h + t * sp, h + r * 2), sx = x + Rnd(i, 1) * w + Sin(t * .8f + i) * 6; g.Ring(sx, sy, r, A(e, a), 1.2f); g.Dot(sx - r * .35f, sy - r * .35f, Max(.8f, r * .16f), A(e, a)); } break;
                case 15: for (int i = 0; i < 9; i++) { float px = 0, py = 0; int n = 14 * many; for (int j = 0; j <= n; j++) { float u = j / (float)n, sx = x + u * w, sy = y + h * (.16f + i * .105f) + Sin(u * 5.2f + i * .55f + t * .10f) * h * .045f + Sin(u * 11 - i * .8f) * h * .014f; if (j > 0) g.Line(px, py, sx, sy, A(e, i % 3 == 0 ? a : a * .55f), i % 3 == 0 ? 1.5f : 1); px = sx; py = sy; } } break;
                case 16:
                    {
                        float r = 24 * z + 4, dx = r * 1.732f, dy = r * 1.5f; int on = (int)(t * .8f), cols = (int)(w / dx) + 1, rows = (int)(h / dy) + 1; var c = A(e, a * .5f); float glow = .30f * a * Abs(Sin(t * .8f * 3.1416f));
                        for (int j = 0; j <= rows; j++) for (int i = 0; i <= cols; i++) { float cx = x + i * dx + (j % 2 == 1 ? dx / 2 : 0), cy = y + j * dy; g.Line(cx, cy - r, cx + dx / 2, cy - r / 2, c); g.Line(cx + dx / 2, cy - r / 2, cx + dx / 2, cy + r / 2, c); g.Line(cx, cy - r, cx - dx / 2, cy - r / 2, c); if ((i * 7 + j * 13 + on) % 23 == 0) g.Dot(cx, cy, r * .5f, A(e, glow)); }
                        break;
                    }
                case 17:
                    for (int i = 0; i < 20 * many; i++) g.Dot(x + Rnd(i, 1) * w, y + Rnd(i, 2) * h * .8f, 1.1f, A(k.Sub, .35f));
                    for (int i = 0; i < 3; i++) { float q0 = t * .16f + i * .37f, q = Mod(q0, 1); if (q > .28f) continue; float u = q / .28f; int s = i + (int)q0 * 5; float sx = x + w * (.25f + Rnd(s, 7) * .75f) - u * w * .5f, sy = y + h * .45f * Rnd(s, 8) + u * h * .22f, f = (1 - u) * Min(1, u * 6); for (int j = 0; j < 4; j++) g.Line(sx + j * 16 * z, sy - j * 7 * z, sx + (j + 1) * 16 * z, sy - (j + 1) * 7 * z, A(k.Accent, f * (.6f - j * .14f)), 2.2f - j * .4f); }
                    break;
                case 18: { float s = 46 * z + 6; int cols = (int)(w / s) + 1, rows = (int)(h / s) + 1; for (int j = 0; j <= rows; j++) for (int i = 0; i <= cols; i++) { int n = (i * 31 + j * 17) % 7; float sx = x + i * s, sy = y + j * s; if (n < 3) g.Rect(sx, sy, s, s, A(e, (k.Dark ? .13f : .22f) + .04f * Sin(t * .5f + i + j * 2))); if (n == 3) g.Line(sx, sy, sx + s, sy + s, A(e, a * .4f)); if (n == 4) g.Line(sx + s, sy, sx, sy + s, A(e, a * .4f)); } break; }
                case 19: for (int i = 0; i < 5; i++) { var c = k.Grain[1 + i % 3]; float px = 0, p0 = 0; int n = 16 * many; for (int j = 0; j <= n; j++) { float u = j / (float)n, sx = x + u * w, sy = y + h * (.10f + i * .055f) + Sin(u * 4.4f + t * .22f + i * .8f) * h * .05f + Sin(u * 9 - t * .13f) * h * .015f; if (j > 0) { float q = .5f + .5f * Sin(u * 7 + t * .35f + i); g.Line(px, p0, sx, sy, A(c, (k.Dark ? .10f : .13f) + .07f * q), 13 * z); g.Line(px, p0, sx, sy, A(c, .16f + .10f * q), 2); } px = sx; p0 = sy; } } break;
                case 20: for (int i = 0; i < 9 * many; i++) { float sp = 7 + Rnd(i, 4) * 9, s = (9 + Rnd(i, 5) * 9) * z, sy = y + h + s * 2 - Mod(Rnd(i, 2) * h + t * sp, h + s * 4), sx = x + Rnd(i, 1) * w + Sin(t * .35f + i * 2) * 14, f = .75f + .25f * Sin(t * 2.2f + i * 3); g.Dot(sx, sy, s * 1.7f, A(k.Grain[2], .05f * f)); g.Round(sx - s / 2, sy - s * .7f, s, s * 1.25f, s * .3f, A(k.Grain[2], .24f * f)); g.Rect(sx - s * .28f, sy + s * .5f, s * .56f, 1.6f, A(k.Grain[2], .5f)); } break;
            }
        }
        static void Leaf(Gfx g, float x, float y, float s, float r, C4 c) { float dx = Cos(r) * s, dy = Sin(r) * s; g.Line(x - dx, y - dy, x + dx, y + dy, c, s * .55f); g.Line(x + dx, y + dy, x + dx * 1.7f, y + dy * 1.7f, c, 1.2f); }

        // ═══════════ 판 테두리: 왼 · 오른 · 바닥 세 토막. w = 처음 두께, u = 한 칸 ═══════════
        public static void Frame(Gfx g, Skin k, int st, float l, float r, float top, float b, float w, float u, C4 rim, float hot, float t)
        {
            float h = b - top; var c = hot > 0 ? Gfx.Mix(rim, k.Bad, .3f) : rim;
            void Box(C4 q, float zz, float i) { g.Round(l - i - zz, top - 5, zz, h + 5 + i + zz, zz / 2, q); g.Round(r + i, top - 5, zz, h + 5 + i + zz, zz / 2, q); g.Rect(l - i - zz / 2, b + i, r - l + i * 2 + zz, zz, q); }
            switch (st)
            {
                case 1: Box(c, w * .45f, 0); Box(c, w * .45f, w * .85f); break;
                case 2: { Box(A(c, .55f), w * .4f, 0); float n = u * 1.5f, z = w * 1.05f; for (int s = 0; s < 2; s++) { float x = s == 0 ? l - z : r; g.Rect(x, b - n, z, n + z, c); g.Rect(s == 0 ? l - z : r - n, b, n + z, z, c); g.Rect(x, top - 5, z, n, c); g.Rect(s == 0 ? l - z - n * .35f : r, top - 5, n * .35f + z, z, c); } break; }
                case 3: { float z = w * 1.7f; C4 q = Hex(k.Dark ? 0x6E4A2C : 0xB98A56), d = Hex(k.Dark ? 0x4C311B : 0x8C6236); Box(q, z, 0); for (int s = 0; s < 2; s++) { float x = s == 0 ? l - z : r; g.Line(x + z * .34f, top + 4, x + z * .34f, b, A(d, .7f)); g.Line(x + z * .70f, top + u, x + z * .70f, b - u, A(d, .5f)); for (float y = top + u * 2; y < b; y += u * 6) g.Dot(x + z / 2, y, z * .16f, d); } g.Line(l, b + z * .5f, r, b + z * .5f, A(d, .6f)); if (hot > 0) Box(A(k.Bad, .5f * hot), 1.5f, 0); break; }
                case 4: { var q = hot > 0 ? k.Bad : k.Accent; float f = .82f + .18f * Sin(t * 2.4f); Box(A(q, .16f * f), w * 2.2f, 0); Box(A(q, .34f * f), w * 1.2f, w * .3f); Box(Gfx.Mix(q, k.Text, .35f), w * .45f, w * .65f); break; }
                case 5:
                    {
                        float z = w * 1.8f, bh = u * .62f, bw = u * 1.2f; C4 q = Hex(k.Dark ? 0x7C4433 : 0xC27A62), m = Gfx.Mix(q, k.Bg, .72f); Box(m, z, 0);
                        for (int s = 0; s < 2; s++) { float x = s == 0 ? l - z : r, y = b; for (int i = 0; y - bh > top - 5; i++) { y -= bh; if (i % 2 == 0) g.Round(x + .5f, y + .8f, z - 1, bh - 1.6f, 1, q); else { g.Round(x + .5f, y + .8f, z * .45f - 1, bh - 1.6f, 1, q); g.Round(x + z * .45f + .6f, y + .8f, z * .55f - 1.2f, bh - 1.6f, 1, q); } } }
                        for (float x = l - z; x < r + z - 1; x += bw) g.Round(x + .6f, b + .8f, Min(bw, r + z - x) - 1.2f, z - 1.6f, 1, q); if (hot > 0) Box(A(k.Bad, .5f * hot), 1.5f, 0); break;
                    }
                case 6: { float z = w * 1.3f, n = z * 1.15f; C4 q = Hex(k.Dark ? 0xB99B6B : 0xA9824A), d = Gfx.Mix(q, k.Bg, .5f); Box(d, z, 0); for (int s = 0; s < 2; s++) { float x = s == 0 ? l - z : r; for (float y = top - 4; y < b; y += n) g.Line(x, y + n, x + z, y, q, z * .5f); } for (float x = l - z; x < r + z - n * .5f; x += n) g.Line(x, b + z, x + n, b, q, z * .5f); if (hot > 0) Box(A(k.Bad, .5f * hot), 1.5f, 0); break; }
                case 7: { float z = w * 1.9f, n = u * .5f; Box(Gfx.Mix(c, k.Bg, .35f), z, 0); for (int s = 0; s < 2; s++) { float x = s == 0 ? l - z : r; for (float y = top; y < b - n / 2; y += n) g.Round(x + z * .28f, y, z * .44f, n * .55f, 1.2f, k.Bg); } g.Rect(l, b + z * .72f, r - l, 1.2f, A(k.Bg, .6f)); break; }
                case 8: { float z = w * 1.5f; C4 q = Hex(k.Dark ? 0x5E8F4E : 0x6FA052), d = Gfx.Mix(q, Hex(0), .32f); Box(q, z, 0); for (int s = 0; s < 2; s++) { float x = s == 0 ? l - z : r; g.Rect(x + z * .22f, top, z * .16f, h, White(.22f)); for (float y = b - u * 1.5f; y > top; y -= u * 3) g.Rect(x - 1, y, z + 2, 2.2f, d); } for (float x = l + u; x < r; x += u * 3) g.Rect(x, b - 1, 2.2f, z + 2, d); if (hot > 0) Box(A(k.Bad, .5f * hot), 1.5f, 0); break; }
                case 9: { var q = hot > 0 ? Gfx.Mix(Gold(k), k.Bad, .5f * hot) : Gold(k); Box(q, w * .5f, 0); Box(A(q, .55f), w * .3f, w * .85f); float z = w * 1.1f; for (int s = 0; s < 2; s++) { float x = s == 0 ? l - z * .6f : r + z * .6f; g.Dot(x, b + z * .6f, z, q); g.Dot(x, b + z * .6f, z * .45f, k.Bg); g.Dot(x, top - 5, z * .8f, q); } break; }
                default: Box(c, w, 0); break;
            }
        }

        // ═══════════ 내려놓기 자취. x = 왼쪽, y0 → y1 떨어진 길 (한 열), q = 지난 만큼 0~1 ═══════════
        public const float DropTime = .34f;
        public static void Drop(Gfx g, Skin k, int st, float x, float y0, float y1, float c, int gr, float q, int i)
        {
            float f = 1 - q, h = y1 - y0; var col = k.Grain[gr]; if (h < 1) return; var soft = k.Dark ? k.Text : k.Sub;
            switch (st)
            {
                case 1: for (int j = 0; j < 3; j++) { float sx = x + c * (.2f + j * .3f), a = y0 + h * Min(1, q * 1.2f + Rnd(i, j) * .3f); if (a < y1) g.Line(sx, a, sx, y1, A(col, .55f * f), j == 1 ? 2 : 1.2f); } break;
                case 2: for (int j = 0; j < 4; j++) { float y = y1 - h * (j + 1) / 5 * (1 - q * .5f); g.Rect(x, y - c, c, c, A(col, .26f * f * (1 - j * .2f))); } break;
                case 3: for (int j = 0; j < 5; j++) { float y = y0 + h * Rnd(i, j + 4) + q * 14, r = c * .13f * f, sx = x + c * Rnd(i, j); g.Line(sx - r * 2, y, sx + r * 2, y, A(col, f), 1.4f); g.Line(sx, y - r * 2, sx, y + r * 2, A(col, f), 1.4f); } break;
                case 4: for (int j = 0; j < 2; j++) { float r = c * (.5f + q * 1.7f + j * .5f); g.Line(x + c / 2 - r, y1 + c - j * 3, x + c / 2 + r, y1 + c - j * 3, A(col, .6f * f), 1.8f - j * .6f); } g.Rect(x + c * .35f, y1 - h * f, c * .3f, h * f, A(col, .18f * f)); break;
                case 5: for (int j = 0; j < 4; j++) { int s = j % 2 == 0 ? -1 : 1; float px = x + c / 2 + s * (c * (.3f + Rnd(i, j)) + q * c * (1 + Rnd(i, j + 9))); g.Dot(px, y1 + c - q * c * (.3f + Rnd(i, j + 5)) - 1, c * (.10f + .12f * Rnd(i, j + 2)) * (1 + q), A(k.Sub, .42f * f)); } break;
                case 6: { float z = c * (.75f + .25f * f); g.Round(x + (c - z) / 2, y0, z, h + c, z / 2, A(soft, .20f * f)); g.Round(x + c * .34f, y0 + h * q, c * .32f, h * f + c * .5f, c * .16f, A(soft, .24f * f)); break; }
                case 7: for (int j = 0; j < 3; j++) { float y = y1 - h * Mod(Rnd(i, j) + q * .5f, 1), a = q * 6 + i + j * 2, sx = x + c / 2 + Sin(a) * c * .5f; g.Dot(sx, y, c * .15f, A(col, .8f * f)); g.Dot(sx + Cos(a) * c * .14f, y + Sin(a) * c * .14f, c * .11f, A(col, .8f * f)); } break;
                case 8: { float y = y0 + h * Min(1, q * 2.2f); g.Rect(x + c * .38f, y0, c * .24f, Max(0, y - y0), A(Gold(k), .30f * f)); for (int j = 0; j < 3; j++) g.Dot(x + c * Rnd(i, j), y0 + h * Rnd(i, j + 3), c * .09f * (1 + Sin(q * 12 + j)), A(Gold(k), f)); break; }
            }
        }

        // ═══════════ 숫자 모양 (점수 · 시간). y = 가운데 ═══════════
        static readonly int[] Seg7 = { 0x77, 0x24, 0x5D, 0x6D, 0x2E, 0x6B, 0x7B, 0x25, 0x7F, 0x6F };
        /// <summary>3 × 5 점 글자: 줄마다 세 비트</summary>
        static readonly int[][] Bits = { new[] { 7, 5, 5, 5, 7 }, new[] { 2, 6, 2, 2, 7 }, new[] { 7, 1, 7, 4, 7 }, new[] { 7, 1, 7, 1, 7 }, new[] { 5, 5, 7, 1, 1 }, new[] { 7, 4, 7, 1, 7 }, new[] { 7, 4, 7, 5, 7 }, new[] { 7, 1, 1, 2, 2 }, new[] { 7, 5, 7, 5, 7 }, new[] { 7, 5, 7, 1, 7 } };
        static bool Digit(char c) => c >= '0' && c <= '9'; static bool Own(int st, string s) => (st == 1 || st == 2 || st == 5) && s.All(c => Digit(c) || c == ',' || c == '.' || c == ':' || c == '-');
        static float Wide(char c, float s) => Digit(c) || c == '-' ? s * .62f : s * .26f;
        public static float NumW(Gfx g, int st, string s, float size) { if (!Own(st, s)) return g.Measure(s, size, 800); float w = 0; foreach (char c in s) w += Wide(c, size); return w; }
        public static void Num(Gfx g, Skin k, string s, float x, float y, float size, float max, C4 col, Al al = Al.Left)
        {
            int st = k.Num; if (string.IsNullOrEmpty(s)) return; float m = NumW(g, st, s, size); if (m > max) { size *= max / m; size = (float)Math.Floor(size * 4) / 4; m = NumW(g, st, s, size); } float w = m;
            if (!Own(st, s))
            {
                switch (st)
                {
                    case 3: { float o = Max(1, size * .055f); for (int i = 0; i < 8; i++) g.Text(s, x + Cos(i * .7854f) * o, y + Sin(i * .7854f) * o, size, col, al, 800); g.Text(s, x, y, size, k.Bg, al, 800); break; }
                    case 4: g.Text(s, x + size * .07f, y + size * .07f, size, A(k.Accent, .55f), al, 800); g.Text(s, x, y, size, col, al, 800); break;
                    case 6: g.Text(s, x, y + size * .055f, size, A(Hex(k.Dark ? 0x6B4A0E : 0xE3C77A), .9f), al, 800); g.Text(s, x, y, size, Gold(k), al, 800); break;
                    default: g.Text(s, x, y, size, col, al, 800); break;
                }
                return;
            }
            float q = al == Al.Left ? x : al == Al.Center ? x - w / 2 : x - w, h = size * .74f, top = y - h / 2;
            foreach (char ch in s)
            {
                float cw = Wide(ch, size), dw = size * .46f, l = q + (cw - dw) / 2;
                if (Digit(ch)) { int d = ch - '0'; if (st == 1) Seg(g, l, top, dw, h, Seg7[d], size * .10f, col); else if (st == 2) { float u = h / 5; for (int r = 0; r < 5; r++) for (int c = 0; c < 3; c++) if ((Bits[d][r] & 4 >> c) != 0) g.Rect(q + (cw - u * 3) / 2 + c * u, top + r * u, u * .92f, u * .92f, col); } else Thread(g, d, l, top, dw, h, size * .085f, col); }
                else if (ch == '-') g.Rect(l + dw * .15f, y - size * .04f, dw * .7f, size * .08f, col);
                else if (st == 2) { float u = h / 5, cx = q + cw / 2 - u / 2; if (ch == ':') { g.Rect(cx, top + u, u * .92f, u * .92f, col); g.Rect(cx, top + u * 3, u * .92f, u * .92f, col); } else { g.Rect(cx, top + u * 4, u * .92f, u * .92f, col); if (ch == ',') g.Rect(cx, top + u * 5, u * .92f, u * .5f, col); } }
                else { float r = size * .055f; if (ch == ':') { g.Dot(q + cw / 2, y - h * .2f, r, col); g.Dot(q + cw / 2, y + h * .2f, r, col); } else { g.Dot(q + cw / 2, top + h - r, r, col); if (ch == ',') g.Line(q + cw / 2 + r * .4f, top + h - r, q + cw / 2 - r * .8f, top + h + r * 1.8f, col, r * 1.1f); } }
                q += cw;
            }
        }
        /// <summary>일곱 토막: 1 위 · 2 왼위 · 4 오위 · 8 가운데 · 16 왼아래 · 32 오아래 · 64 아래</summary>
        static void Seg(Gfx g, float x, float y, float w, float h, int m, float t, C4 c)
        {
            var off = A(c, .10f); float e = t * .55f, v = h / 2, n = v - e * 1.4f; C4 P(int b) => (m & b) != 0 ? c : off;
            g.Round(x + e, y, w - e * 2, t, t / 2, P(1)); g.Round(x + e, y + v - t / 2, w - e * 2, t, t / 2, P(8)); g.Round(x + e, y + h - t, w - e * 2, t, t / 2, P(64)); g.Round(x, y + e, t, n, t / 2, P(2)); g.Round(x + w - t, y + e, t, n, t / 2, P(4)); g.Round(x, y + v + e * .4f, t, n, t / 2, P(16)); g.Round(x + w - t, y + v + e * .4f, t, n, t / 2, P(32));
        }
        /// <summary>실로 이은 듯한 숫자: 지나가는 점 (x * 10 + y, 0~4 칸)</summary>
        static readonly int[][] Paths = { new[] { 10, 30, 41, 43, 34, 14, 3, 1, 10 }, new[] { 11, 20, 24, 14, 34 }, new[] { 1, 10, 30, 41, 4, 44 }, new[] { 0, 40, 22, 32, 43, 34, 14, 3 }, new[] { 34, 30, 3, 43 }, new[] { 40, 10, 1, 2, 32, 43, 34, 4 }, new[] { 30, 10, 1, 3, 14, 34, 43, 32, 2 }, new[] { 0, 40, 14 }, new[] { 12, 1, 10, 30, 41, 32, 12, 3, 14, 34, 43, 32 }, new[] { 42, 12, 1, 10, 30, 41, 43, 34, 14 } };
        static void Thread(Gfx g, int d, float x, float y, float w, float h, float t, C4 c) { var p = Paths[d]; float X(int v) => x + v / 10 * w / 4; float Y(int v) => y + t / 2 + v % 10 * (h - t) / 4; for (int i = 0; i < p.Length; i++) { g.Dot(X(p[i]), Y(p[i]), t / 2, c); if (i > 0) g.Line(X(p[i - 1]), Y(p[i - 1]), X(p[i]), Y(p[i]), c, t); } }

        // ═══════════ 칭호 배지: 그림 0~7 ═══════════
        public static void Badge(Gfx g, Skin k, Core.Item it, float x, float y, float r) => Badge(g, k, (int)it.Num("icon", 0), (int)it.Num("gr", 1), x, y, r);
        public static void Badge(Gfx g, Skin k, int icon, int gr, float x, float y, float r)
        {
            C4 c = gr == 5 ? Gold(k) : gr == 4 ? k.Accent : k.Grain[Math.Max(1, gr)], o = Hex(k.Dark ? 0x14171B : 0xFFFFFF); g.Dot(x, y, r, c); g.Ring(x, y, r * .84f, A(o, .45f), Max(1, r * .07f)); float u = r * .42f, t = Max(1.4f, r * .17f);
            void L(float x1, float y1, float x2, float y2, float w) => g.Line(x + x1 * u, y + y1 * u, x + x2 * u, y + y2 * u, o, w);
            switch (icon)
            {
                case 0: L(0, 1, 0, -.1f, t); L(0, 0, -.9f, -.7f, t * 1.3f); L(0, -.1f, .9f, -.9f, t * 1.3f); break;
                case 1: for (int i = 0; i < 3; i++) g.Rect(x - u + i * u * .7f, y + u * .9f - (i + 1) * u * .6f, u * .62f, (i + 1) * u * .6f, o); break;
                case 2: g.Ring(x, y, u * .95f, o, t * .8f); g.Ring(x, y, u * .45f, o, t * .8f); break;
                case 3: L(.3f, -1, -.4f, .15f, t); L(-.4f, .15f, .4f, -.05f, t); L(.4f, -.05f, -.3f, 1, t); break;
                case 4: for (int i = 0; i < 5; i++) { float a = -1.5708f + i * 2.5133f, b = a + 2.5133f; L(Cos(a) * 1.15f, Sin(a) * 1.15f, Cos(b) * 1.15f, Sin(b) * 1.15f, t * .8f); } break;
                case 5: L(-1, -.5f, -.6f, .7f, t); L(-.6f, .7f, .6f, .7f, t); L(.6f, .7f, 1, -.5f, t); L(-1, -.5f, -.3f, .1f, t); L(1, -.5f, .3f, .1f, t); L(-.3f, .1f, 0, -.8f, t); L(.3f, .1f, 0, -.8f, t); break;
                case 6: g.Ring(x, y, u, o, t * .8f); L(0, 0, 0, -.6f, t * .8f); L(0, 0, .45f, .2f, t * .8f); break;
                default: g.Rect(x - u, y, u * 2, u * .62f, o); g.Rect(x - u * .33f, y - u * .72f, u * .66f, u * .66f, o); break;
            }
        }
    }
}
