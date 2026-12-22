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
        public bool Dark; public C4 Bg, Panel, Panel2, Edge, Text, Sub, Accent, OnAccent, Tray, Grid, Bad, Good; public C4[] Grain = new C4[6];
        public static readonly Skin DarkSkin = new Skin
        {
            Dark = true, Bg = Gfx.Hex(0x14171B), Panel = Gfx.Hex(0x1D2126), Panel2 = Gfx.Hex(0x282D34), Edge = Gfx.Hex(0x363C45), Text = Gfx.Hex(0xEFEDE6), Sub = Gfx.Hex(0x9AA1AB), Accent = Gfx.Hex(0x4FBF9F), OnAccent = Gfx.Hex(0x0E1513),
            Tray = Gfx.Hex(0x0F1215), Grid = Gfx.Hex(0x1B1F24), Bad = Gfx.Hex(0xEE6C5D), Good = Gfx.Hex(0x7FCB6B),
            Grain = new[] { Gfx.Hex(0), Gfx.Hex(0x3BA7D9), Gfx.Hex(0xE79A3C), Gfx.Hex(0xA98BE0), Gfx.Hex(0xF3EAD3), Gfx.Hex(0x6F7780) },
        };
        public static readonly Skin LightSkin = new Skin
        {
            Dark = false, Bg = Gfx.Hex(0xF3F0E9), Panel = Gfx.Hex(0xFFFDF8), Panel2 = Gfx.Hex(0xE9E4D9), Edge = Gfx.Hex(0xD3CCBD), Text = Gfx.Hex(0x23272B), Sub = Gfx.Hex(0x6B6F73), Accent = Gfx.Hex(0x1F8A6D), OnAccent = Gfx.Hex(0xFFFFFF),
            Tray = Gfx.Hex(0xE4DFD3), Grid = Gfx.Hex(0xDAD4C6), Bad = Gfx.Hex(0xC9402F), Good = Gfx.Hex(0x3F8F36),
            Grain = new[] { Gfx.Hex(0), Gfx.Hex(0x2487BD), Gfx.Hex(0xD07F1C), Gfx.Hex(0x8464C8), Gfx.Hex(0x3D444C), Gfx.Hex(0x9A968C) },
        };
    }

    /// <summary>칸 그림 모음 (결 6 × 이웃 16 × 보통/덩이). 칸 크기 · 테마가 바뀌면 다시 그림</summary>
    public sealed class Tiles : IDisposable
    {
        BitmapRenderTarget _rt; Bitmap _bmp; int _px, _gen; bool _dark, _strong; readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.KeyValuePair<BitmapRenderTarget, Bitmap>> _all = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.KeyValuePair<BitmapRenderTarget, Bitmap>>();
        public void Prepare(Gfx g, Skin k, int px, bool strong)
        {
            if (_rt != null && _px == px && _gen == g.Generation && _dark == k.Dark && _strong == strong) return;
            if (_gen != g.Generation || _dark != k.Dark || _all.Count > 12) Dispose();   // 크기마다 하나씩 두고 다시 씀 (창 크기를 바꾸는 동안만 늘어남)
            _px = px; _gen = g.Generation; _dark = k.Dark; _strong = strong; int t = px + 2, key = px * 2 + (strong ? 1 : 0); if (_all.TryGetValue(key, out var was)) { _rt = was.Key; _bmp = was.Value; return; }
            _rt = g.Atlas(t * 16, t * 10); _rt.BeginDraw(); _rt.Clear(new C4(0, 0, 0, 0));
            using (var b = new SolidColorBrush(_rt, new C4(1, 1, 1, 1)))
                for (int gr = 1; gr <= 5; gr++) for (int bond = 0; bond < 2; bond++) for (int m = 0; m < 16; m++) Tile(g, b, k, m * t + 1, ((gr - 1) * 2 + bond) * t + 1, px, (Grain)gr, m, bond == 1, strong);
            _rt.EndDraw(); _bmp = _rt.Bitmap; _all[key] = new System.Collections.Generic.KeyValuePair<BitmapRenderTarget, Bitmap>(_rt, _bmp);
        }

        // 이웃: 1 왼 · 2 오른 · 4 위 · 8 아래
        void Tile(Gfx g, SolidColorBrush b, Skin k, float x, float y, float s, Grain gr, int m, bool bond, bool strong)
        {
            bool L = (m & 1) != 0, R = (m & 2) != 0, U = (m & 4) != 0, D = (m & 8) != 0;
            float gap = Math.Max(0.5f, s * 0.03f), l = x + (L ? 0 : gap), r = x + s - (R ? 0 : gap), t = y + (U ? 0 : gap), d = y + s - (D ? 0 : gap), q = s * 0.26f;
            var c = k.Grain[(int)gr]; var fill = bond ? Gfx.Mix(c, new C4(1, 1, 1, 1), k.Dark ? 0.10f : 0.04f) : c;
            using (var geo = g.Path(p =>
            {
                float a = !L && !U ? q : 0, bb = !R && !U ? q : 0, cc = !R && !D ? q : 0, dd = !L && !D ? q : 0;
                p.BeginFigure(new V2(l + a, t), FigureBegin.Filled);
                p.AddLine(new V2(r - bb, t)); if (bb > 0) p.AddArc(Q(r, t + bb, bb)); p.AddLine(new V2(r, d - cc)); if (cc > 0) p.AddArc(Q(r - cc, d, cc)); p.AddLine(new V2(l + dd, d)); if (dd > 0) p.AddArc(Q(l, d - dd, dd)); p.AddLine(new V2(l, t + a)); if (a > 0) p.AddArc(Q(l + a, t, a));
                p.EndFigure(FigureEnd.Closed);
            }))
            {
                b.Color = fill; _rt.FillGeometry(geo, b);
                _rt.PushAxisAlignedClip(new RF(l, t, r, d), AntialiasMode.Aliased);
                Pattern(g, b, k, x, y, s, gr, strong);
                _rt.PopAxisAlignedClip();
            }
            // 바깥 테두리만: 위는 밝게, 아래는 어둡게
            var hi = new C4(1, 1, 1, k.Dark ? 0.34f : 0.55f); var lo = new C4(0, 0, 0, k.Dark ? 0.30f : 0.20f); float w = Math.Max(1, s * 0.055f), e = q * 0.75f;
            b.Color = hi; if (!U) _rt.DrawLine(new V2(L ? x : l + e, t + w / 2), new V2(R ? x + s : r - e, t + w / 2), b, w);
            b.Color = lo; if (!D) _rt.DrawLine(new V2(L ? x : l + e, d - w / 2), new V2(R ? x + s : r - e, d - w / 2), b, w);
            if (bond)
            {
                // 덩이: 바깥 둘레를 두껍게 감쌈
                b.Color = k.Dark ? new C4(1, 1, 1, 0.9f) : new C4(0.1f, 0.1f, 0.1f, 0.75f); float v = Math.Max(1.2f, s * 0.075f);
                if (!U) _rt.DrawLine(new V2(L ? x : l + e, t + v / 2), new V2(R ? x + s : r - e, t + v / 2), b, v); if (!D) _rt.DrawLine(new V2(L ? x : l + e, d - v / 2), new V2(R ? x + s : r - e, d - v / 2), b, v);
                if (!L) _rt.DrawLine(new V2(l + v / 2, U ? y : t + e), new V2(l + v / 2, D ? y + s : d - e), b, v); if (!R) _rt.DrawLine(new V2(r - v / 2, U ? y : t + e), new V2(r - v / 2, D ? y + s : d - e), b, v);
            }
        }
        static ArcSegment Q(float x, float y, float r) => new ArcSegment { Point = new V2(x, y), Size = new SharpDX.Size2F(r, r), SweepDirection = SweepDirection.Clockwise, ArcSize = ArcSize.Small };

        /// <summary>결 무늬: 물결은 흐르는 두 줄, 나뭇결은 나이테, 돌결은 깎인 면. 색을 못 가려도 무늬로 구별됨</summary>
        void Pattern(Gfx g, SolidColorBrush b, Skin k, float x, float y, float s, Grain gr, bool strong)
        {
            float a = strong ? 0.75f : 0.28f, w = Math.Max(1, s * (strong ? 0.10f : 0.065f));
            var dark = strong ? new C4(0, 0, 0, a) : new C4(0, 0, 0, a * 0.8f); var light = strong ? new C4(1, 1, 1, a) : new C4(1, 1, 1, a);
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
                    b.Color = new C4(1, 1, 1, a * 0.7f);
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
        public static int Near(Pt[] cs, Pt c) { int m = 0; foreach (var o in cs) { if (o.Y == c.Y && o.X == c.X - 1) m |= 1; if (o.Y == c.Y && o.X == c.X + 1) m |= 2; if (o.X == c.X && o.Y == c.Y + 1) m |= 4; if (o.X == c.X && o.Y == c.Y - 1) m |= 8; } return m; }
        public void Dispose() { foreach (var e in _all.Values) { e.Value.Dispose(); e.Key.Dispose(); } _all.Clear(); _bmp = null; _rt = null; }
    }
}
