// 그림: 테마 색 · 결 무늬가 있는 칸. 이웃과 이어진 쪽은 경계를 없애 조각 · 덩이가 한 덩어리로 보이게
using System;
using System.Collections.Generic;
using SharpDX.Direct2D1;
using SharpDX.Mathematics.Interop;
using StackNow.Core;
using C4 = SharpDX.Mathematics.Interop.RawColor4;
using RF = SharpDX.Mathematics.Interop.RawRectangleF;
using V2 = SharpDX.Mathematics.Interop.RawVector2;

namespace StackNow
{
    public sealed class Skin
    {
        public bool Dark; public C4 Bg, Panel, Panel2, Edge, Text, Sub, Accent, OnAccent, Tray, Grid, Bad, Good; public C4[] Grain = new C4[6]; public int Style, Back, Ghost, Fx, Frame, Drop, Num;   // 칸 모양 · 바탕 무늬
        static readonly Dictionary<string, Skin> _made = new Dictionary<string, Skin>();
        /// <summary>지금 쓰는 물건들로. it 이 있으면 그 종류만 it 으로 바꿔 봄 (사기 전 미리 보기)</summary>
        public static Skin Use(bool dark, params Item[] it) { var m = new Item[Catalog.Look.Length]; for (int i = 0; i < m.Length; i++) m[i] = Array.Find(it, q => q.Kind == Catalog.Look[i]) ?? Shop.Use(Catalog.Look[i]); return Make(dark, m); }
        /// <summary>밝기 + 고른 물건들(Catalog.Look 차례)을 합친 것 (같은 조합이면 같은 것을 돌려줌)</summary>
        public static Skin Make(bool dark, Item[] m)
        {
            Item theme = m[0], block = m[1], back = m[7]; int S(int i) => (int)m[i].Num("style", 0); var mine = theme.Id == Palette.Id ? MyColors.Of(dark) : null;
            string id = dark + string.Concat(Array.ConvertAll(m, i => i.Id)) + (mine == null ? "" : string.Join(",", mine.C)); if (_made.TryGetValue(id, out var k)) return k; if (_made.Count > 60) _made.Clear(); k = (Skin)(dark ? DarkSkin : LightSkin).MemberwiseClone(); k.Grain = (C4[])k.Grain.Clone(); string d = dark ? "dark" : "light"; var t = mine != null ? mine.Roles() : theme.Hex(d); var b = block.Hex(d);
            if (t != null) { k.Bg = Gfx.Hex(t[0]); k.Panel = Gfx.Hex(t[1]); k.Panel2 = Gfx.Hex(t[2]); k.Edge = Gfx.Hex(t[3]); k.Text = Gfx.Hex(t[4]); k.Sub = Gfx.Hex(t[5]); k.Accent = Gfx.Hex(t[6]); k.OnAccent = Gfx.Hex(t[7]); k.Tray = Gfx.Hex(t[8]); k.Grid = Gfx.Hex(t[9]); }
            if (b != null) for (int i = 0; i < 3; i++) k.Grain[i + 1] = Gfx.Hex(b[i]); k.Style = S(1); k.Back = S(7) > 0 ? S(7) : (int)theme.Num("back", 0); k.Ghost = S(2); k.Fx = S(3); k.Frame = S(4); k.Drop = S(5); k.Num = S(6); return _made[id] = k;
        }
        public static readonly Skin DarkSkin = new Skin
        {
            Dark = true, Bg = Gfx.Hex(0x14171B), Panel = Gfx.Hex(0x1D2126), Panel2 = Gfx.Hex(0x282D34), Edge = Gfx.Hex(0x363C45), Text = Gfx.Hex(0xEFEDE6), Sub = Gfx.Hex(0x9AA1AB), Accent = Gfx.Hex(0xEA6F2E), OnAccent = Gfx.Hex(0x101114),
            Tray = Gfx.Hex(0x0F1215), Grid = Gfx.Hex(0x1B1F24), Bad = Gfx.Hex(0xEE5478), Good = Gfx.Hex(0x7FCB6B),
            Grain = new[] { Gfx.Hex(0), Gfx.Hex(0x3BA7D9), Gfx.Hex(0xE79A3C), Gfx.Hex(0xA98BE0), Gfx.Hex(0xF3EAD3), Gfx.Hex(0x6F7780) },
        };
        public static readonly Skin LightSkin = new Skin
        {
            Dark = false, Bg = Gfx.Hex(0xF3F0E9), Panel = Gfx.Hex(0xFFFDF8), Panel2 = Gfx.Hex(0xE9E4D9), Edge = Gfx.Hex(0xD3CCBD), Text = Gfx.Hex(0x23272B), Sub = Gfx.Hex(0x6B6F73), Accent = Gfx.Hex(0xC74B0A), OnAccent = Gfx.Hex(0xFFFFFF),
            Tray = Gfx.Hex(0xE4DFD3), Grid = Gfx.Hex(0xDAD4C6), Bad = Gfx.Hex(0xBE2350), Good = Gfx.Hex(0x3F8F36),
            Grain = new[] { Gfx.Hex(0), Gfx.Hex(0x2487BD), Gfx.Hex(0xD07F1C), Gfx.Hex(0x8464C8), Gfx.Hex(0x3D444C), Gfx.Hex(0x9A968C) },
        };
    }

    /// <summary>칸 그림 모음 (결 6 × 이웃 16 × 보통/덩이). 칸 크기 · 테마가 바뀌면 다시 그림</summary>
    public sealed class Tiles : IDisposable
    {
        BitmapRenderTarget _rt; Bitmap _bmp; int _px, _gen; Skin _skin; bool _strong; readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.KeyValuePair<BitmapRenderTarget, Bitmap>> _all = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.KeyValuePair<BitmapRenderTarget, Bitmap>>();
        public void Prepare(Gfx g, Skin k, int px, bool strong)
        {
            if (_rt != null && _px == px && _gen == g.Generation && _skin == k && _strong == strong) return;
            if (_gen != g.Generation || _skin != k || _all.Count > 12) Dispose();   // 크기마다 하나씩 두고 다시 씀 (창 크기를 바꾸는 동안만 늘어남)
            _px = px; _gen = g.Generation; _skin = k; _strong = strong; int t = px + 2, key = px * 2 + (strong ? 1 : 0); if (_all.TryGetValue(key, out var was)) { _rt = was.Key; _bmp = was.Value; return; }
            _rt = g.Atlas(t * 16, t * 10); _rt.BeginDraw(); _rt.Clear(new C4(0, 0, 0, 0));
            using (var b = new SolidColorBrush(_rt, new C4(1, 1, 1, 1)))
                for (int gr = 1; gr <= 5; gr++) for (int bond = 0; bond < 2; bond++) for (int m = 0; m < 16; m++) Tile(g, b, k, m * t + 1, ((gr - 1) * 2 + bond) * t + 1, px, (Grain)gr, m, bond == 1, strong);
            _rt.EndDraw(); _bmp = _rt.Bitmap; _all[key] = new System.Collections.Generic.KeyValuePair<BitmapRenderTarget, Bitmap>(_rt, _bmp);
        }

        // 이웃: 1 왼 · 2 오른 · 4 위 · 8 아래
        void Tile(Gfx g, SolidColorBrush b, Skin k, float x, float y, float s, Grain gr, int m, bool bond, bool strong)
        {
            bool L = (m & 1) != 0, R = (m & 2) != 0, U = (m & 4) != 0, D = (m & 8) != 0;
            float gap = Math.Max(0.5f, s * 0.03f), l = x + (L ? 0 : gap), r = x + s - (R ? 0 : gap), t = y + (U ? 0 : gap), d = y + s - (D ? 0 : gap), q = s * Corner[k.Style];
            var c = k.Grain[(int)gr]; var fill = bond ? Gfx.Mix(c, new C4(1, 1, 1, 1), k.Dark ? 0.10f : 0.04f) : c; if (k.Style == 4) fill = Gfx.A(fill, 0.66f); if (k.Style == 5) fill = Gfx.Mix(Gfx.Hex(0x0A0C12), c, bond ? 0.34f : 0.18f); if (k.Style == 13) fill = Gfx.Mix(Gfx.Hex(0x10142A), c, bond ? 0.52f : 0.36f);
            using (var geo = g.Path(p =>
            {
                float a = !L && !U ? q : 0, bb = !R && !U ? q : 0, cc = !R && !D ? q : 0, dd = !L && !D ? q : 0;
                p.BeginFigure(new V2(l + a, t), FigureBegin.Filled);
                p.AddLine(new V2(r - bb, t)); if (bb > 0) p.AddArc(Q(r, t + bb, bb)); p.AddLine(new V2(r, d - cc)); if (cc > 0) p.AddArc(Q(r - cc, d, cc)); p.AddLine(new V2(l + dd, d)); if (dd > 0) p.AddArc(Q(l, d - dd, dd)); p.AddLine(new V2(l, t + a)); if (a > 0) p.AddArc(Q(l + a, t, a));
                p.EndFigure(FigureEnd.Closed);
            }))
            {
                b.Color = fill; _rt.FillGeometry(geo, b);
                // 새 모양(8 이상)은 바탕을 넓게 칠하므로 둥근 모서리 밖으로 나가지 않게 모양 그대로 자름
                Layer layer = null; if (k.Style >= 8) { layer = new Layer(_rt); var lp = new LayerParameters { ContentBounds = new RF(l, t, r, d), GeometricMask = geo, MaskAntialiasMode = AntialiasMode.PerPrimitive, MaskTransform = new RawMatrix3x2(1, 0, 0, 1, 0, 0), Opacity = 1 }; _rt.PushLayer(ref lp, layer); } else _rt.PushAxisAlignedClip(new RF(l, t, r, d), AntialiasMode.Aliased);
                if (k.Style >= 8) Under(g, b, k, x, y, s);
                if (k.Style == 6) Facets(g, b, x, y, s);
                if (k.Style == 3) Dots(b, k, x, y, s, gr, strong); else Pattern(g, b, k, x, y, s, gr, strong || k.Style == 16);
                if (k.Style == 4) { b.Color = new C4(1, 1, 1, 0.20f); using (var p = g.Path(z => { z.BeginFigure(new V2(x + s * 0.12f, y + s), FigureBegin.Filled); z.AddLine(new V2(x + s * 0.62f, y)); z.AddLine(new V2(x + s * 0.86f, y)); z.AddLine(new V2(x + s * 0.36f, y + s)); z.EndFigure(FigureEnd.Closed); })) _rt.FillGeometry(p, b); }
                if (layer != null) { _rt.PopLayer(); layer.Dispose(); } else _rt.PopAxisAlignedClip();
            }
            // 바깥 테두리만 (이웃과 이어진 쪽은 비움)
            float e = q * 0.75f; void Side(C4 col, float w, int which, float inset = 0)
            {
                b.Color = col; float o = w / 2 + inset; if (!U && (which & 4) != 0) _rt.DrawLine(new V2(L ? x : l + e, t + o), new V2(R ? x + s : r - e, t + o), b, w); if (!D && (which & 8) != 0) _rt.DrawLine(new V2(L ? x : l + e, d - o), new V2(R ? x + s : r - e, d - o), b, w);
                if (!L && (which & 1) != 0) _rt.DrawLine(new V2(l + o, U ? y : t + e), new V2(l + o, D ? y + s : d - e), b, w); if (!R && (which & 2) != 0) _rt.DrawLine(new V2(r - o, U ? y : t + e), new V2(r - o, D ? y + s : d - e), b, w);
            }
            var hi = new C4(1, 1, 1, k.Dark ? 0.34f : 0.55f); var lo = new C4(0, 0, 0, k.Dark ? 0.30f : 0.20f); float one = Math.Max(1, s * 0.055f);
            switch (k.Style)
            {
                case 1: Side(new C4(1, 1, 1, 0.55f), Math.Max(1, s * 0.12f), 4, s * 0.09f); Side(new C4(0, 0, 0, 0.16f), Math.Max(1, s * 0.14f), 8); break;
                case 2: Side(new C4(0, 0, 0, 0.22f), Math.Max(1, s * 0.035f), 15); break;
                case 3: Side(hi, Math.Max(1, s * 0.11f), 5); Side(lo, Math.Max(1, s * 0.11f), 10); break;
                case 4: Side(Gfx.Mix(c, new C4(1, 1, 1, 1), k.Dark ? 0.55f : 0.25f), one, 15); break;
                case 5: Side(Gfx.A(c, 0.28f), Math.Max(2, s * 0.22f), 15); Side(c, Math.Max(1, s * 0.09f), 15); break;
                case 7: Side(Gfx.Hex(k.Dark ? 0xE8BF55 : 0xB8871B), Math.Max(1, s * 0.09f), 15); Side(new C4(1, 1, 1, 0.45f), Math.Max(1, s * 0.03f), 4); break;
                case 10: Side(lo, one, 15); Stitch(b, x, y, s, l, r, t, d, L, R, U, D); break;
                case 12: Side(new C4(0, 0, 0, 0.18f), Math.Max(1, s * 0.03f), 15); break;
                case 13: Side(Gfx.A(c, 0.30f), Math.Max(2, s * 0.16f), 15); Side(Gfx.Mix(c, new C4(1, 1, 1, 1), 0.25f), Math.Max(1, s * 0.07f), 15); break;
                case 14: Side(new C4(0, 0, 0, k.Dark ? 0.42f : 0.30f), Math.Max(1, s * 0.07f), 15); Side(new C4(1, 1, 1, k.Dark ? 0.55f : 0.8f), Math.Max(1, s * 0.05f), 15, s * 0.13f); break;
                case 15: Side(Gfx.Hex(k.Dark ? 0xD5DCE6 : 0x7C8796), Math.Max(1, s * 0.10f), 15); Side(new C4(1, 1, 1, 0.6f), Math.Max(1, s * 0.03f), 4); break;
                case 16: Side(Gfx.Hex(k.Dark ? 0 : 0x1A1A1A), Math.Max(1, s * 0.06f), 15); break;
                default: Side(hi, one, 4); Side(lo, one, 8); break;
            }
            if (bond)
            {
                // 덩이: 바깥 둘레를 두껍게 감쌈
                b.Color = k.Dark ? new C4(1, 1, 1, 0.9f) : new C4(0.1f, 0.1f, 0.1f, 0.75f); float v = Math.Max(1.2f, s * 0.075f);
                if (!U) _rt.DrawLine(new V2(L ? x : l + e, t + v / 2), new V2(R ? x + s : r - e, t + v / 2), b, v); if (!D) _rt.DrawLine(new V2(L ? x : l + e, d - v / 2), new V2(R ? x + s : r - e, d - v / 2), b, v);
                if (!L) _rt.DrawLine(new V2(l + v / 2, U ? y : t + e), new V2(l + v / 2, D ? y + s : d - e), b, v); if (!R) _rt.DrawLine(new V2(r - v / 2, U ? y : t + e), new V2(r - v / 2, D ? y + s : d - e), b, v);
            }
        }
        static ArcSegment Q(float x, float y, float r) => new ArcSegment { Point = new V2(x, y), Size = new SharpDX.Size2F(r, r), SweepDirection = SweepDirection.Clockwise, ArcSize = ArcSize.Small };

        // 칸 모양: 0 기본 1 젤리 2 색종이 3 픽셀 4 유리 5 네온 6 보석 7 금테 8 사탕 9 얼음 10 바느질 11 등불 12 종이접기 13 밤하늘 14 겹테 15 은테 16 또렷한 세 색
        static readonly float[] Corner = { 0.26f, 0.42f, 0.05f, 0, 0.18f, 0.22f, 0.10f, 0.26f, 0.30f, 0.12f, 0.20f, 0.34f, 0.04f, 0.20f, 0.16f, 0.26f, 0.12f };
        /// <summary>새 블록들의 바탕: 이웃 칸과 이어져도 끊기지 않게 한 칸 주기로</summary>
        void Under(Gfx g, SolidColorBrush b, Skin k, float x, float y, float s)
        {
            void F(C4 c, params float[] p) { b.Color = c; using (var q = g.Path(z => { z.BeginFigure(new V2(x + s * p[0], y + s * p[1]), FigureBegin.Filled); for (int i = 2; i < p.Length; i += 2) z.AddLine(new V2(x + s * p[i], y + s * p[i + 1])); z.EndFigure(FigureEnd.Closed); })) _rt.FillGeometry(q, b); }
            void Ln(float x1, float y1, float x2, float y2) => _rt.DrawLine(new V2(x + s * x1, y + s * y1), new V2(x + s * x2, y + s * y2), b, Math.Max(1, s * 0.035f)); void Dot(float px, float py, float r) => _rt.FillEllipse(new Ellipse(new V2(x + s * px, y + s * py), r, r), b);
            switch (k.Style)
            {
                case 8: { var w = new C4(1, 1, 1, k.Dark ? 0.20f : 0.30f); F(w, 0, 0.5f, 0.5f, 0, 0.78f, 0, 0, 0.78f); F(w, 0.5f, 1, 1, 0.5f, 1, 0.78f, 0.78f, 1); break; }
                case 9: F(new C4(1, 1, 1, k.Dark ? 0.30f : 0.42f), 0, 0, 1, 0, 1, 0.20f, 0, 0.42f); b.Color = new C4(1, 1, 1, 0.5f); Ln(0.62f, 0.98f, 0.74f, 0.66f); Ln(0.74f, 0.66f, 0.98f, 0.54f); Ln(0.74f, 0.66f, 0.60f, 0.52f); break;
                case 11: b.Color = new C4(1, 1, 1, k.Dark ? 0.10f : 0.13f); for (int i = 0; i < 4; i++) Dot(0.5f, 0.5f, s * (0.46f - i * 0.10f)); break;
                case 12: F(new C4(0, 0, 0, 0.16f), 1, 0, 1, 1, 0, 1); F(new C4(1, 1, 1, 0.13f), 0, 0, 1, 0, 0, 1); break;
                case 13: b.Color = new C4(1, 1, 1, 0.75f); foreach (var v in new[] { new[] { 0.22f, 0.24f, 0.035f }, new[] { 0.76f, 0.16f, 0.025f }, new[] { 0.84f, 0.62f, 0.035f }, new[] { 0.14f, 0.80f, 0.025f } }) Dot(v[0], v[1], Math.Max(0.5f, s * v[2])); break;
            }
        }
        void Stitch(SolidColorBrush b, float x, float y, float s, float l, float r, float t, float d, bool L, bool R, bool U, bool D)
        {
            b.Color = new C4(1, 1, 1, 0.72f); float w = Math.Max(1, s * 0.05f), o = s * 0.13f; for (int i = 0; i < 3; i++) { float p = s * (0.10f + i * 0.30f), q = p + s * 0.20f; if (!U) _rt.DrawLine(new V2(x + p, t + o), new V2(x + q, t + o), b, w); if (!D) _rt.DrawLine(new V2(x + p, d - o), new V2(x + q, d - o), b, w); if (!L) _rt.DrawLine(new V2(l + o, y + p), new V2(l + o, y + q), b, w); if (!R) _rt.DrawLine(new V2(r - o, y + p), new V2(r - o, y + q), b, w); }
        }
        void Facets(Gfx g, SolidColorBrush b, float x, float y, float s)
        {
            float m = s * 0.30f; void F(C4 c, params float[] p) { b.Color = c; using (var q = g.Path(z => { z.BeginFigure(new V2(x + p[0], y + p[1]), FigureBegin.Filled); for (int i = 2; i < p.Length; i += 2) z.AddLine(new V2(x + p[i], y + p[i + 1])); z.EndFigure(FigureEnd.Closed); })) _rt.FillGeometry(q, b); }
            F(new C4(1, 1, 1, 0.34f), 0, 0, s, 0, s - m, m, m, m); F(new C4(1, 1, 1, 0.14f), 0, 0, m, m, m, s - m, 0, s); F(new C4(0, 0, 0, 0.14f), s, 0, s, s, s - m, s - m, s - m, m); F(new C4(0, 0, 0, 0.30f), 0, s, m, s - m, s - m, s - m, s, s);
        }
        /// <summary>픽셀 무늬: 6 × 6 도트로 그린 물결 · 나이테 · 돌</summary>
        static readonly string[] Bits = { "", "......" + ".##..#" + "#..##." + "......" + ".##..#" + "#..##.", ".####." + "#....#" + "#.##.#" + "#.##.#" + "#....#" + ".####.", "##...." + "###..." + ".....#" + "...###" + ".#..##" + "......", "", "#....." + "....#." + "......" + ".#...." + "......" + "....#." };
        void Dots(SolidColorBrush b, Skin k, float x, float y, float s, Grain gr, bool strong)
        {
            if (gr == Grain.Wild) { for (int i = 0; i < 3; i++) { b.Color = k.Grain[1 + i]; float w = s / 4; _rt.FillRectangle(new RF(x + s * (0.17f + i * 0.21f), y + s * 0.38f, x + s * (0.17f + i * 0.21f) + w, y + s * 0.38f + w), b); } return; }
            string m = Bits[(int)gr]; float a = strong ? 0.7f : 0.24f; b.Color = gr == Grain.Water ? new C4(1, 1, 1, a) : new C4(0, 0, 0, a); float c = s / 6; for (int i = 0; i < 36; i++) if (m[i] == '#') _rt.FillRectangle(new RF(x + i % 6 * c, y + i / 6 * c, x + (i % 6 + 1) * c, y + (i / 6 + 1) * c), b);
        }

        /// <summary>결 무늬: 물결은 흐르는 두 줄, 나뭇결은 나이테, 돌결은 깎인 면. 색을 못 가려도 무늬로 구별됨</summary>
        void Pattern(Gfx g, SolidColorBrush b, Skin k, float x, float y, float s, Grain gr, bool strong)
        {
            float a = strong ? 0.75f : 0.28f, w = Math.Max(1, s * (strong ? 0.10f : 0.065f));
            var dark = strong ? new C4(0, 0, 0, a) : new C4(0, 0, 0, a * 0.8f); var light = new C4(1, 1, 1, a); if (k.Style == 5 && gr != Grain.Wild) { dark = Gfx.A(k.Grain[(int)gr], strong ? 0.95f : 0.55f); light = dark; }
            switch (gr)
            {
                case Grain.Water:
                    b.Color = light;
                    foreach (float h in new[] { 0.36f, 0.72f })
                        using (var p = g.Path(q => { q.BeginFigure(new V2(x, y + s * h), FigureBegin.Hollow); q.AddQuadraticBezier(new QuadraticBezierSegment { Point1 = new V2(x + s * 0.25f, y + s * (h - 0.2f)), Point2 = new V2(x + s * 0.5f, y + s * h) }); q.AddQuadraticBezier(new QuadraticBezierSegment { Point1 = new V2(x + s * 0.75f, y + s * (h + 0.2f)), Point2 = new V2(x + s, y + s * h) }); q.EndFigure(FigureEnd.Open); })) _rt.DrawGeometry(p, b, w);
                    break;
                case Grain.Wood:
                    b.Color = dark;
                    foreach (float r in new[] { 0.16f, 0.36f, 0.56f }) _rt.DrawEllipse(new Ellipse(new V2(x + s * 0.5f, y + s * 0.5f), s * r * 0.8f, s * r), b, w);
                    break;
                case Grain.Stone:
                    b.Color = k.Style == 5 ? Gfx.A(light, light.A * 0.6f) : new C4(1, 1, 1, a * 0.7f);
                    using (var p = g.Path(q => { q.BeginFigure(new V2(x + s * 0.14f, y + s * 0.62f), FigureBegin.Filled); q.AddLine(new V2(x + s * 0.44f, y + s * 0.14f)); q.AddLine(new V2(x + s * 0.60f, y + s * 0.58f)); q.EndFigure(FigureEnd.Closed); })) _rt.FillGeometry(p, b);
                    b.Color = dark;
                    using (var p = g.Path(q => { q.BeginFigure(new V2(x + s * 0.60f, y + s * 0.58f), FigureBegin.Filled); q.AddLine(new V2(x + s * 0.88f, y + s * 0.34f)); q.AddLine(new V2(x + s * 0.74f, y + s * 0.86f)); q.EndFigure(FigureEnd.Closed); })) _rt.FillGeometry(p, b);
                    break;
                case Grain.Wild:
                    for (int i = 0; i < 3; i++) { double t = -Math.PI / 2 + i * Math.PI * 2 / 3; b.Color = k.Grain[1 + i]; _rt.FillEllipse(new Ellipse(new V2(x + s * 0.5f + (float)Math.Cos(t) * s * 0.2f, y + s * 0.53f + (float)Math.Sin(t) * s * 0.2f), s * 0.13f, s * 0.13f), b); }
                    break;
                case Grain.Rubble:
                    b.Color = dark; foreach (var v in new[] { new V2(0.3f, 0.3f), new V2(0.7f, 0.45f), new V2(0.4f, 0.72f) }) _rt.FillEllipse(new Ellipse(new V2(x + s * v.X, y + s * v.Y), s * 0.06f, s * 0.06f), b);
                    break;
            }
        }

        public void Draw(Gfx g, float x, float y, float size, Grain gr, int m, bool bond, float a = 1)
        {
            if (gr == 0) return; int t = _px + 2; float sx = m * t + 1, sy = (((int)gr - 1) * 2 + (bond ? 1 : 0)) * t + 1;
            g.C.DrawBitmap(_bmp, new RF(x, y, x + size, y + size), a, BitmapInterpolationMode.Linear, new RF(sx, sy, sx + _px, sy + _px));
        }
        /// <summary>조각 하나를 상자 가운데에 (다음 · 홀드 · 고르기)</summary>
        public void Piece(Gfx g, Piece p, float cx, float cy, float cell, float a = 1, int r = 0)
        {
            var cs = Spec.Cells[p.Shape][r]; float x0 = 9, x1 = -9, y0 = 9, y1 = -9; foreach (var c in cs) { x0 = Math.Min(x0, c.X); x1 = Math.Max(x1, c.X + 1); y0 = Math.Min(y0, c.Y); y1 = Math.Max(y1, c.Y + 1); }
            float ox = cx - (x0 + x1) / 2 * cell, oy = cy + (y0 + y1) / 2 * cell;
            foreach (var c in cs) Draw(g, ox + c.X * cell, oy - (c.Y + 1) * cell, cell, p.Grain, Near(cs, c), false, a);
        }
        /// <summary>떨어질 자리 한 칸 (모양은 상점에서 고름). fill = 칠하는 진하기</summary>
        public void Ghost(Gfx g, Skin k, float x, float y, float c, Grain gr, int m, float fill, float al = 1)
        {
            var col = k.Ghost == 5 ? Gfx.Hex(k.Dark ? 0xF0C95C : 0x96690C) : k.Grain[(int)gr]; float w = k.Ghost == 1 || k.Ghost == 5 ? 2.6f : 1.6f; bool heavy = fill > 0.3f, thin = k.Ghost >= 3 && k.Ghost <= 6 || k.Ghost == 9 || k.Ghost == 11;
            if (k.Ghost == 2) Draw(g, x, y, c, gr, m, false, (heavy ? 0.6f : 0.36f) * al); else if (k.Ghost != 1 && k.Ghost != 10 || heavy) g.Rect(x, y, c, c, Gfx.A(col, (thin && !heavy ? 0.09f : fill) * al)); var ec = Gfx.A(col, 0.85f * al);
            if (k.Ghost == 3) { float n = c * 0.28f, q = c * 0.08f, r = x + c - q, d = y + c - q; x += q; y += q; g.Rect(x, y, n, 2, ec); g.Rect(x, y, 2, n, ec); g.Rect(r - n, y, n, 2, ec); g.Rect(r - 2, y, 2, n, ec); g.Rect(x, d - 2, n, 2, ec); g.Rect(x, d - n, 2, n, ec); g.Rect(r - n, d - 2, n, 2, ec); g.Rect(r - 2, d - n, 2, n, ec); return; }
            void Sides(C4 a, C4 b, C4 t, C4 d, float z) { if ((m & 1) == 0) g.Rect(x, y, z, c, a); if ((m & 2) == 0) g.Rect(x + c - z, y, z, c, b); if ((m & 4) == 0) g.Rect(x, y, c, z, t); if ((m & 8) == 0) g.Rect(x, y + c - z, c, z, d); }
            switch (k.Ghost)
            {
                case 4: g.Dot(x + c / 2, y + c / 2, c * 0.17f, ec); return;
                case 6: for (int i = 0; i < 2; i++) { float p = c * (0.10f + i * 0.5f), n = c * 0.30f, z = 1.8f; if ((m & 1) == 0) g.Rect(x, y + p, z, n, ec); if ((m & 2) == 0) g.Rect(x + c - z, y + p, z, n, ec); if ((m & 4) == 0) g.Rect(x + p, y, n, z, ec); if ((m & 8) == 0) g.Rect(x + p, y + c - z, n, z, ec); } return;
                case 7: { var q = Gfx.A(ec, 0.55f); g.Line(x, y + c * 0.5f, x + c * 0.5f, y, q, 1.4f); g.Line(x + c * 0.5f, y + c, x + c, y + c * 0.5f, q, 1.4f); break; }
                case 8: for (int i = 1; i < 4; i++) { var q = Gfx.A(col, (0.34f - i * 0.08f) * al); Sides(q, q, q, q, c * 0.10f * i); } break;
                case 9: g.Ring(x + c / 2, y + c / 2, c * 0.30f, ec, Math.Max(1.4f, c * 0.10f)); return;
                case 10: g.Rect(x, y, c, c, Gfx.A(col, (heavy ? 0.30f : 0.32f) * al)); return;
                case 11: { float q = c * 0.09f; g.Rect(x + c / 2 - q, y + c * 0.24f, q * 2, c * 0.52f, ec); g.Rect(x + c * 0.24f, y + c / 2 - q, c * 0.52f, q * 2, ec); return; }
                case 12: Sides(Gfx.A(k.Grain[1], 0.95f * al), Gfx.A(k.Grain[2], 0.95f * al), Gfx.A(k.Grain[3], 0.95f * al), Gfx.A(k.Accent, 0.95f * al), 2.4f); return;
            }
            if ((m & 1) == 0) g.Rect(x, y, w, c, ec); if ((m & 2) == 0) g.Rect(x + c - w, y, w, c, ec); if ((m & 4) == 0) g.Rect(x, y, c, w, ec); if ((m & 8) == 0) g.Rect(x, y + c - w, c, w, ec);
        }
        /// <summary>지울 때 튀는 가루 하나. q = 지나온 만큼(0~1), n = 가루마다 다른 수</summary>
        public static void Spark(Gfx g, Skin k, float x, float y, float s, Grain gr, float q, int n)
        {
            var c = Gfx.A(k.Grain[(int)gr], 1 - q); float cx = x + s / 2, cy = y + s / 2; float Cos(double v) => (float)Math.Cos(v); float Sin(double v) => (float)Math.Sin(v);
            switch (k.Fx)
            {
                case 1: g.Ring(x + s / 2, y + s / 2, s * (0.45f + q * 0.35f), c, 1.8f); g.Dot(x + s * 0.35f, y + s * 0.35f, s * 0.1f, Gfx.A(k.Text, (1 - q) * 0.6f)); break;
                case 2: { float a = q * 5 + n; g.Dot(x + s / 2, y + s / 2, s * 0.42f, c); g.Dot(x + s / 2 + (float)Math.Cos(a) * s * 0.4f, y + s / 2 + (float)Math.Sin(a) * s * 0.4f, s * 0.3f, c); break; }
                case 3: { float r = s * (0.5f + 0.5f * (float)Math.Abs(Math.Sin(q * 9 + n))); g.Line(cx - r, cy, cx + r, cy, c, 2); g.Line(cx, cy - r, cx, cy + r, c, 2); g.Dot(cx, cy, s * 0.2f, Gfx.A(k.Text, 1 - q)); break; }
                case 4: { float w = s * (0.25f + 0.75f * (float)Math.Abs(Math.Cos(q * 10 + n))); g.Rect(x + (s - w) / 2, y, w, s * 0.6f, Gfx.A(k.Grain[1 + (n & 0xFFFF) % 3], 1 - q)); break; }
                case 5: g.Dot(x + s / 2, y + s / 2, s * (0.18f + (n & 3) * 0.06f), Gfx.A(Gfx.Hex(k.Dark ? 0xF0C95C : 0x96690C), 1 - q)); break;
                case 6: g.Ring(cx, cy, s * (0.3f + q * 1.9f), c, 2.2f * (1 - q) + 0.4f); break;
                case 7: { float z = s * 0.9f; g.Line(cx + z * 0.3f, cy - z, cx - z * 0.35f, cy, c, 2.2f); g.Line(cx - z * 0.35f, cy, cx + z * 0.35f, cy - z * 0.1f, c, 2.2f); g.Line(cx + z * 0.35f, cy - z * 0.1f, cx - z * 0.3f, cy + z, c, 2.2f); break; }
                case 8: { float a = n + Sin(q * 7 + n) * 1.2f, dx = Cos(a) * s * 0.8f, dy = Sin(a) * s * 0.8f; g.Line(cx - dx, cy - dy, cx + dx, cy + dy, c, s * 0.6f); g.Line(cx + dx, cy + dy, cx + dx * 1.7f, cy + dy * 1.7f, c, 1.3f); break; }
                case 9: for (int i = 0; i < 3; i++) { float a = q * 2.4f + n + i * 1.0472f, dx = Cos(a) * s * 0.75f, dy = Sin(a) * s * 0.75f; g.Line(cx - dx, cy - dy, cx + dx, cy + dy, c, 1.5f); } break;
                case 10: g.Dot(cx - s * 0.15f, cy + s * 0.4f, s * 0.34f, c); g.Line(cx + s * 0.14f, cy + s * 0.4f, cx + s * 0.14f, cy - s * 0.8f, c, 1.8f); g.Line(cx + s * 0.14f, cy - s * 0.8f, cx + s * 0.62f, cy - s * 0.42f, c, 2); break;
                case 11: { float u = Math.Max(2, s * 0.5f); g.Rect((float)Math.Round(x / u) * u, (float)Math.Round(y / u) * u, u * 1.7f, u * 1.7f, c); break; }
                case 12: g.Dot(cx, cy, s * (0.4f + q * 1.1f), Gfx.A(k.Grain[(int)gr], (1 - q) * 0.28f)); g.Dot(cx + s * 0.3f, cy - s * 0.2f, s * (0.25f + q * 0.8f), Gfx.A(k.Sub, (1 - q) * 0.22f)); break;
                case 13: { var v = Gfx.A(Gfx.Hex(k.Dark ? 0xDDE5F0 : 0x6B7688), 1 - q); float r = s * (0.4f + 0.5f * Math.Abs(Cos(q * 8 + n))); g.Line(cx - r, cy, cx + r, cy, v, 1.6f); g.Line(cx, cy - r, cx, cy + r, v, 1.6f); g.Dot(cx, cy, s * 0.16f, v); break; }
                default: g.Round(x, y, s, s, s * 0.3f, c); break;
            }
        }
        /// <summary>가루가 떨어지는 세기 (물거품은 떠오름)</summary>
        public static float Fall(int fx) => fx == 1 ? -260 : fx == 2 ? 160 : fx == 3 ? 60 : fx == 4 ? 420 : fx == 6 ? 0 : fx == 7 ? 500 : fx == 8 ? 150 : fx == 9 ? 110 : fx == 10 ? -190 : fx == 11 ? 760 : fx == 12 ? -150 : fx == 13 ? 260 : 900;
        public static int Near(Pt[] cs, Pt c) { int m = 0; foreach (var o in cs) { if (o.Y == c.Y && o.X == c.X - 1) m |= 1; if (o.Y == c.Y && o.X == c.X + 1) m |= 2; if (o.X == c.X && o.Y == c.Y + 1) m |= 4; if (o.X == c.X && o.Y == c.Y - 1) m |= 8; } return m; }
        public void Dispose() { foreach (var e in _all.Values) { e.Value.Dispose(); e.Key.Dispose(); } _all.Clear(); _bmp = null; _rt = null; }
    }
}
