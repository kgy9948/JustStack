// 화면: Direct3D 11 + Direct2D, 플립 방식 스왑 체인 + 대기 핸들(대기 프레임 1) → 모니터 주사율에 맞춰 고르게, 입력 지연은 작게
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using SharpDX;
using SharpDX.Direct2D1;
using SharpDX.DirectWrite;
using SharpDX.DXGI;
using SharpDX.Mathematics.Interop;
using D3D = SharpDX.Direct3D11;
using Bitmap1 = SharpDX.Direct2D1.Bitmap1;
using C4 = SharpDX.Mathematics.Interop.RawColor4;
using RF = SharpDX.Mathematics.Interop.RawRectangleF;
using V2 = SharpDX.Mathematics.Interop.RawVector2;

namespace StackNow
{
    public enum Al { Left, Center, Right }

    public sealed class Gfx : IDisposable
    {
        public D3D.Device Dev; SharpDX.Direct2D1.Factory1 _f2; public SharpDX.Direct2D1.DeviceContext C; SharpDX.Direct2D1.Device _d2; SharpDX.DirectWrite.Factory _fw;
        SwapChain2 _sc; Bitmap1 _target;  readonly IntPtr _hwnd;
        public int PxW, PxH; public float S = 1, W, H;             // 가상 높이 720 기준 배율 · 가상 크기
        SolidColorBrush _b; readonly Dictionary<long, TextFormat> _fmt = new Dictionary<long, TextFormat>();
        public string Font = "Malgun Gothic"; public int Generation; public string Adapter = "";
        RawMatrix3x2 _base; float _ox, _oy;

        public Gfx(IntPtr hwnd, int w, int h) { _hwnd = hwnd; _fw = new SharpDX.DirectWrite.Factory(SharpDX.DirectWrite.FactoryType.Shared); PickFont(); Create(w, h); }

        void PickFont()
        {
            using (var fc = _fw.GetSystemFontCollection(false))
                foreach (var n in new[] { "Pretendard", "Segoe UI Variable Display", "Segoe UI" })
                    if (fc.FindFamilyName(n, out _)) { Font = n; break; }
        }

        void Create(int w, int h)
        {
            const D3D.DeviceCreationFlags fl = D3D.DeviceCreationFlags.BgraSupport;
            try { Dev = new D3D.Device(SharpDX.Direct3D.DriverType.Hardware, fl); }
            catch (SharpDXException) { Dev = new D3D.Device(SharpDX.Direct3D.DriverType.Warp, fl); }
            using (var dx = Dev.QueryInterface<SharpDX.DXGI.Device1>())
            {
                _f2 = new SharpDX.Direct2D1.Factory1(SharpDX.Direct2D1.FactoryType.SingleThreaded);
                _d2 = new SharpDX.Direct2D1.Device(_f2, dx); C = new SharpDX.Direct2D1.DeviceContext(_d2, DeviceContextOptions.None);
                using (var ad = dx.Adapter)
                {
                    Adapter = ad.Description.Description;
                    using (var f = ad.GetParent<SharpDX.DXGI.Factory2>())
                    {
                        var d = new SwapChainDescription1
                        {
                            Width = Math.Max(8, w), Height = Math.Max(8, h), Format = Format.B8G8R8A8_UNorm, SampleDescription = new SampleDescription(1, 0), Usage = Usage.RenderTargetOutput,
                            BufferCount = 3, SwapEffect = SwapEffect.FlipDiscard, Scaling = Scaling.None, AlphaMode = SharpDX.DXGI.AlphaMode.Ignore, Flags = SwapChainFlags.None,
                        };
                        using (var s1 = new SwapChain1(f, Dev, _hwnd, ref d)) _sc = s1.QueryInterface<SwapChain2>();
                        f.MakeWindowAssociation(_hwnd, WindowAssociationFlags.IgnoreAll);
                    }
                }
            }
            using (var d1 = Dev.QueryInterface<SharpDX.DXGI.Device1>()) d1.MaximumFrameLatency = 1;
            C.TextAntialiasMode = SharpDX.Direct2D1.TextAntialiasMode.Grayscale;
            _b = new SolidColorBrush(C, new C4(1, 1, 1, 1));
            MakeTarget(w, h);
        }
        void MakeTarget(int w, int h)
        {
            PxW = Math.Max(8, w); PxH = Math.Max(8, h);
            using (var bb = _sc.GetBackBuffer<Surface>(0)) _target = new Bitmap1(C, bb, new BitmapProperties1(new SharpDX.Direct2D1.PixelFormat(Format.B8G8R8A8_UNorm, SharpDX.Direct2D1.AlphaMode.Ignore), 96, 96, BitmapOptions.Target | BitmapOptions.CannotDraw));
            C.Target = _target; Scale(); Generation++;
        }
        void Scale() { S = Math.Min(PxH / 720f, PxW / 1120f); W = PxW / S; H = PxH / S; _base = new RawMatrix3x2(S, 0, 0, S, 0, 0); }

        public void Resize(int w, int h)
        {
            if (w < 8 || h < 8 || (w == PxW && h == PxH)) return;
            C.Target = null; _target.Dispose();
            _sc.ResizeBuffers(0, w, h, Format.Unknown, SwapChainFlags.None);
            MakeTarget(w, h);
        }

        /// <summary>마지막으로 내보낸 화면 번호 · 화면에 실제로 나온 번호와 시각 (지연 재기)</summary>
        public int PresentId => _sc.LastPresentCount; public bool Shown(out int id, out long qpc) { try { var s = _sc.FrameStatistics; id = s.PresentCount; qpc = s.SyncQPCTime; return true; } catch { id = 0; qpc = 0; return false; } }

        public void Begin(C4 clear) { C.BeginDraw(); C.Transform = _base; _ox = _oy = 0; C.Clear(clear); }
        // 간격 0 으로 내보냄: 창 관리자가 다음 주사 때 가장 새 화면을 가져가므로 찢어지지 않고, 줄을 서지 않아 지연이 짧음 (간격 1 은 3~4 화면이 대기열에 쌓였음)
        /// <summary>그리기 끝 + 화면에 내보내기. 그래픽 장치를 잃으면 다시 만듦</summary>
        public void End()
        {
            try { C.EndDraw(); _sc.Present(0, PresentFlags.None); }
            catch (SharpDXException e) when (e.ResultCode == SharpDX.DXGI.ResultCode.DeviceRemoved || e.ResultCode == SharpDX.DXGI.ResultCode.DeviceReset || e.ResultCode.Code == unchecked((int)0x8899000C)) { NowKit.Kit.Log("그래픽 장치 다시 만들기: " + e.ResultCode); int w = PxW, h = PxH; Free(); Create(w, h); }
        }
        public void Offset(float x, float y) { _ox = x; _oy = y; C.Transform = new RawMatrix3x2(S, 0, 0, S, x * S, y * S); }
        public void Clip(float x, float y, float w, float h) => C.PushAxisAlignedClip(new RF(x, y, x + w, y + h), AntialiasMode.Aliased);
        public void Unclip() => C.PopAxisAlignedClip();

        /// <summary>지금 화면을 PNG 로 (시험 · 소개 그림)</summary>
        public System.Drawing.Bitmap Grab(Action draw, bool read = true)
        {
            using (var rt = new Bitmap1(C, new Size2(PxW, PxH), new BitmapProperties1(new SharpDX.Direct2D1.PixelFormat(Format.B8G8R8A8_UNorm, SharpDX.Direct2D1.AlphaMode.Premultiplied), 96, 96, BitmapOptions.Target)))
            using (var cpu = new Bitmap1(C, new Size2(PxW, PxH), new BitmapProperties1(new SharpDX.Direct2D1.PixelFormat(Format.B8G8R8A8_UNorm, SharpDX.Direct2D1.AlphaMode.Premultiplied), 96, 96, BitmapOptions.CpuRead | BitmapOptions.CannotDraw)))
            {
                var old = C.Target; C.Target = rt; draw(); C.EndDraw(); C.Target = old; old.Dispose(); if (!read) return null;
                cpu.CopyFromBitmap(rt); var m = cpu.Map(MapOptions.Read);
                var bmp = new System.Drawing.Bitmap(PxW, PxH, System.Drawing.Imaging.PixelFormat.Format32bppRgb); var bd = bmp.LockBits(new System.Drawing.Rectangle(0, 0, PxW, PxH), System.Drawing.Imaging.ImageLockMode.WriteOnly, bmp.PixelFormat);
                for (int y = 0; y < PxH; y++) Utilities.CopyMemory(bd.Scan0 + y * bd.Stride, m.DataPointer + y * m.Pitch, PxW * 4);
                bmp.UnlockBits(bd); cpu.Unmap(); return bmp;
            }
        }

        // ── 그리기 도구 ──
        public SolidColorBrush B(C4 c) { _b.Color = c; return _b; }
        public static C4 Hex(int rgb, float a = 1) => new C4(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        public static C4 A(C4 c, float a) => new C4(c.R, c.G, c.B, c.A * a);
        public static C4 Mix(C4 a, C4 b, float t) => new C4(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
        public void Rect(float x, float y, float w, float h, C4 c) => C.FillRectangle(new RF(x, y, x + w, y + h), B(c));
        public void Round(float x, float y, float w, float h, float r, C4 c) => C.FillRoundedRectangle(new RoundedRectangle { Rect = new RF(x, y, x + w, y + h), RadiusX = r, RadiusY = r }, B(c));
        public void Frame(float x, float y, float w, float h, float r, C4 c, float t = 1) => C.DrawRoundedRectangle(new RoundedRectangle { Rect = new RF(x, y, x + w, y + h), RadiusX = r, RadiusY = r }, B(c), t);
        public void Line(float x1, float y1, float x2, float y2, C4 c, float t = 1) => C.DrawLine(new V2(x1, y1), new V2(x2, y2), B(c), t);
        public void Dot(float x, float y, float r, C4 c) => C.FillEllipse(new Ellipse(new V2(x, y), r, r), B(c));
        public void Ring(float x, float y, float r, C4 c, float t = 1) => C.DrawEllipse(new Ellipse(new V2(x, y), r, r), B(c), t);
        /// <summary>둥근 게이지: 위에서 시계 방향으로 k (0~1)</summary>
        public void Arc(float x, float y, float r, float k, C4 c, float t)
        {
            if (k <= 0.002f) return; if (k >= 0.999f) { Ring(x, y, r, c, t); return; }
            double a = -Math.PI / 2 + k * Math.PI * 2;
            using (var g = new PathGeometry(_f2)) { using (var s = g.Open()) { s.BeginFigure(new V2(x, y - r), FigureBegin.Hollow); s.AddArc(new ArcSegment { Point = new V2(x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r), Size = new Size2F(r, r), SweepDirection = SweepDirection.Clockwise, ArcSize = k > 0.5f ? ArcSize.Large : ArcSize.Small }); s.EndFigure(FigureEnd.Open); s.Close(); } C.DrawGeometry(g, B(c), t); }
        }
        public PathGeometry Path(Action<GeometrySink> make) { var g = new PathGeometry(_f2); using (var s = g.Open()) { make(s); s.Close(); } return g; }

        TextFormat Fmt(float size, int weight, Al al, bool wrap)
        {
            long k = (long)(size * 8) | (long)weight << 16 | (long)al << 28 | (wrap ? 1L << 31 : 0);
            if (_fmt.TryGetValue(k, out var f)) return f;
            f = new TextFormat(_fw, Font, (FontWeight)weight, FontStyle.Normal, size) { TextAlignment = al == Al.Center ? TextAlignment.Center : al == Al.Right ? TextAlignment.Trailing : TextAlignment.Leading, ParagraphAlignment = wrap ? ParagraphAlignment.Near : ParagraphAlignment.Center, WordWrapping = wrap ? WordWrapping.Wrap : WordWrapping.NoWrap };
            if (wrap) f.SetLineSpacing(LineSpacingMethod.Uniform, size * 1.5f, size * 1.15f);
            return _fmt[k] = f;
        }
        // 글자 배치는 비싸서 그대로 다시 씀. 많아지면 지난 묶음에서 한동안 쓰지 않은 것만, 한 화면에 몇 개씩 버림 (한꺼번에 비우면 그 순간 화면이 끊김)
        struct Lk : IEquatable<Lk> { public string S; public float Z, W; public int K; public bool Equals(Lk o) => Z == o.Z && W == o.W && K == o.K && S == o.S; public override int GetHashCode() => S.GetHashCode() ^ (int)(Z * 64) * 397 ^ K * 7919 ^ (int)W; }
        Dictionary<Lk, TextLayout> _lay = new Dictionary<Lk, TextLayout>(), _layOld = new Dictionary<Lk, TextLayout>(); readonly Stack<TextLayout> _layBin = new Stack<TextLayout>();
        TextLayout Lay(string s, float size, int weight, Al al, float w, float h, bool wrap)
        {
            var k = new Lk { S = s, Z = size, W = w, K = weight * 8 + (int)al * 2 + (wrap ? 1 : 0) }; if (_lay.TryGetValue(k, out var l)) return l;
            for (int i = 0; i < 2 && _layBin.Count > 0; i++) _layBin.Pop().Dispose();
            if (_lay.Count > 400) { foreach (var o in _layOld.Values) _layBin.Push(o); _layOld = _lay; _lay = new Dictionary<Lk, TextLayout>(); }
            if (_layOld.TryGetValue(k, out l)) { _layOld.Remove(k); return _lay[k] = l; }
            return _lay[k] = new TextLayout(_fw, s, Fmt(size, weight, al, wrap), w, h);
        }
        /// <summary>한 줄 글: y 는 가운데</summary>
        public void Text(string s, float x, float y, float size, C4 c, Al al = Al.Left, int weight = 400)
        {
            if (string.IsNullOrEmpty(s)) return; const float w = 1200;
            float l = al == Al.Left ? x : al == Al.Center ? x - w / 2 : x - w;
            C.DrawTextLayout(new V2(l, y - size), Lay(s, size, weight, al, w, size * 2, false), B(c), DrawTextOptions.None);
        }
        /// <summary>한 줄 글을 폭 안에: 넘치면 글씨를 줄임</summary>
        public void TextFit(string s, float x, float y, float size, float width, C4 c, Al al = Al.Left, int weight = 400)
        {
            float m = Measure(s, size, weight); while (m > width && size > 8) { size = Math.Max(8, Math.Min(size - 0.5f, size * width / m)); m = Measure(s, size, weight); }
            Text(s, x, y, size, c, al, weight);
        }
        /// <summary>여러 줄 글. 돌려주는 값 = 높이</summary>
        public float Para(string s, float x, float y, float w, float size, C4 c, Al al = Al.Left, int weight = 400)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            float h = ParaHeight(s, w, size, weight, al);
            C.DrawTextLayout(new V2(x, y), Lay(s, size, weight, al, w, h + size, true), B(c), DrawTextOptions.None); return h;
        }
        readonly Dictionary<string, float> _mw = new Dictionary<string, float>();
        public float ParaHeight(string s, float w, float size, int weight = 400, Al al = Al.Left)
        {
            string k = "p" + size + "|" + weight + "|" + w + "|" + s; if (_mw.TryGetValue(k, out float v)) return v; if (_mw.Count > 4000) _mw.Clear();
            using (var l = new TextLayout(_fw, s, Fmt(size, weight, al, true), w, 4000)) return _mw[k] = l.Metrics.Height;
        }
        public float Measure(string s, float size, int weight = 400)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            string k = size + "|" + weight + "|" + s; if (_mw.TryGetValue(k, out float v)) return v; if (_mw.Count > 4000) _mw.Clear();
            using (var l = new TextLayout(_fw, s, Fmt(size, weight, Al.Left, false), 4000, 100)) return _mw[k] = l.Metrics.WidthIncludingTrailingWhitespace;
        }

        public SharpDX.Direct2D1.BitmapRenderTarget Atlas(int w, int h) => new SharpDX.Direct2D1.BitmapRenderTarget(C, CompatibleRenderTargetOptions.None, new Size2F(w, h), new Size2(w, h), new SharpDX.Direct2D1.PixelFormat(Format.B8G8R8A8_UNorm, SharpDX.Direct2D1.AlphaMode.Premultiplied));

        void Free()
        {
            _b?.Dispose(); if (C != null) C.Target = null; _target?.Dispose(); C?.Dispose(); _d2?.Dispose(); _f2?.Dispose(); _sc?.Dispose(); Dev?.Dispose();
        }
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        public void Dispose() { foreach (var l in _lay.Values.Concat(_layOld.Values).Concat(_layBin)) l.Dispose(); foreach (var f in _fmt.Values) f.Dispose(); Free(); _fw?.Dispose(); }
    }
}
