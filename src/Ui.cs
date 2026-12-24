// 화면 요소: 그리면서 바로 처리하는 방식. 마우스 · 키보드 · 게임패드로 모두 움직일 수 있게 초점을 관리
using System;
using System.Collections.Generic;
using NowKit;
using StackNow.Core;
using C4 = SharpDX.Mathematics.Interop.RawColor4;

namespace StackNow
{
    public sealed class Ui
    {
        struct Item { public string Id, Scroll; public float X, Y, W, H; }
        public Gfx G; public Skin K; public float Mx, My, Wheel; public bool Down, Pressed, Released, Right, Middle; public int NavX, NavY; public bool Accept, Cancel;
        public string Focus; string _active, _hot; public bool KeyMode; readonly List<Item> _items = new List<Item>(); bool _ate; public Action<Snd> Sound; public bool Disabled;
        readonly Dictionary<string, float> _scroll = new Dictionary<string, float>(), _anim = new Dictionary<string, float>(); string _in; float _cx, _cy, _cw, _ch; public float Dt;

        public void Begin() { _items.Clear(); _ate = false; _in = null; }
        public void End()
        {
            if ((NavX != 0 || NavY != 0) && !_ate && _items.Count > 0)
            {
                KeyMode = true; int cur = _items.FindIndex(i => i.Id == Focus), best = -1; float bc = 1e9f;
                if (cur < 0) best = 0;
                else
                {
                    var a = _items[cur];
                    for (int i = 0; i < _items.Count; i++)
                    {
                        if (i == cur) continue; var b = _items[i]; float along, across;
                        if (NavX != 0) { along = NavX > 0 ? b.X - (a.X + a.W * 0.6f) : a.X + a.W * 0.4f - (b.X + b.W); across = (b.Y >= a.Y + a.H || b.Y + b.H <= a.Y ? 150 : 0) + Math.Max(0, Math.Max(b.Y - (a.Y + a.H), a.Y - (b.Y + b.H))) + Math.Abs(a.Y + a.H / 2 - b.Y - b.H / 2) * 0.3f; if (along < -a.W * 0.4f + 0.5f && along < 0) continue; if (NavX > 0 ? b.X + b.W / 2 <= a.X + a.W / 2 : b.X + b.W / 2 >= a.X + a.W / 2) continue; }
                        else { along = NavY > 0 ? b.Y - (a.Y + a.H * 0.6f) : a.Y + a.H * 0.4f - (b.Y + b.H); if (NavY > 0 ? b.Y + b.H / 2 <= a.Y + a.H * 0.75f : b.Y + b.H / 2 >= a.Y + a.H * 0.25f) continue; across = Math.Max(0, Math.Max(b.X - (a.X + a.W), a.X - (b.X + b.W))) + Math.Abs(a.X + a.W / 2 - b.X - b.W / 2) * 0.15f; }
                        float c = Math.Max(0, along) + across * 2; if (c < bc) { bc = c; best = i; }
                    }
                }
                if (best >= 0) { Focus = _items[best].Id; Sound?.Invoke(Snd.Focus); Reveal(_items[best]); }
            }
            if (Released) _active = null;
            NavX = NavY = 0; Accept = Cancel = Pressed = Released = Right = Middle = false; Wheel = 0;
        }
        void Reveal(Item i)
        {
            if (i.Scroll == null || !_view.TryGetValue(i.Scroll, out var v)) return; _scroll.TryGetValue(i.Scroll, out float o);
            if (i.Y < v.Item1 + 6) o -= v.Item1 + 6 - i.Y; else if (i.Y + i.H > v.Item1 + v.Item2 - 6) o += i.Y + i.H - v.Item1 - v.Item2 + 6; _scroll[i.Scroll] = Math.Max(0, o);
        }
        readonly Dictionary<string, Tuple<float, float>> _view = new Dictionary<string, Tuple<float, float>>();
        public void ResetFocus(string id = null) { TextId = null; Chars = ""; Focus = id; _active = null; }

        bool Reg(string id, float x, float y, float w, float h, out bool hot, out bool foc)
        {
            hot = foc = false; if (Disabled) return false;
            _items.Add(new Item { Id = id, X = x, Y = y, W = w, H = h, Scroll = _in }); bool vis = _in == null || (Mx >= _cx && Mx < _cx + _cw && My >= _cy && My < _cy + _ch);
            hot = !KeyMode && vis && Mx >= x && Mx < x + w && My >= y && My < y + h; if (hot && _hot != id) { _hot = id; Focus = id; }
            if (hot && Pressed) { _active = id; Focus = id; }
            foc = Focus == id && KeyMode;
            return (hot && Released && _active == id) || (Focus == id && KeyMode && Accept);
        }
        /// <summary>방금 그린 누를 곳의 가운데 (시험)</summary>
        public bool At(string id, out float x, out float y) { int i = _items.FindIndex(q => q.Id == id); x = i < 0 ? 0 : _items[i].X + _items[i].W / 2; y = i < 0 ? 0 : _items[i].Y + _items[i].H / 2; return i >= 0; }
        float Anim(string id, bool on, float speed = 14) { _anim.TryGetValue(id, out float v); v += ((on ? 1 : 0) - v) * Math.Min(1, Dt * speed); return _anim[id] = v; }
        void FocusRing(float x, float y, float w, float h, float r) => G.Frame(x - 3, y - 3, w + 6, h + 6, r + 3, K.Accent, 2);

        /// <summary>단추. style: 0 보통 1 강조 2 글자만</summary>
        public bool Button(string id, float x, float y, float w, float h, string text, int style = 0, float size = 15, bool on = false)
        {
            bool hit = Reg(id, x, y, w, h, out bool hot, out bool foc); float a = Anim(id, hot || foc); bool act = _active == id && hot && Down;
            var bg = style == 1 ? Gfx.Mix(K.Accent, new C4(1, 1, 1, 1), a * 0.12f) : style == 2 ? Gfx.A(K.Panel2, a) : Gfx.Mix(K.Panel, K.Panel2, a);
            if (on && style != 1) bg = Gfx.Mix(K.Panel2, K.Accent, 0.28f);
            float d = act ? 1 : 0; G.Round(x, y + d, w, h, 9, bg); if (style == 0) G.Frame(x + 0.5f, y + d + 0.5f, w - 1, h - 1, 9, on ? K.Accent : K.Edge);
            G.TextFit(T(text), x + w / 2, y + h / 2 + d, size, w - 14, style == 1 ? K.OnAccent : K.Text, Al.Center, style == 1 || on ? 700 : 600);
            if (foc) FocusRing(x, y, w, h, 9); if (hit) Sound?.Invoke(Snd.Click); return hit;
        }
        /// <summary>내용은 부르는 쪽이 그리는 카드</summary>
        public bool Card(string id, float x, float y, float w, float h, out float a, bool on = false)
        {
            bool hit = Reg(id, x, y, w, h, out bool hot, out bool foc); a = Anim(id, hot || foc);
            G.Round(x, y, w, h, 12, Gfx.Mix(K.Panel, K.Panel2, a * 0.8f)); G.Frame(x + 0.5f, y + 0.5f, w - 1, h - 1, 12, on ? K.Accent : Gfx.Mix(K.Edge, K.Accent, a * 0.5f), on ? 2 : 1);
            if (foc) FocusRing(x, y, w, h, 12); if (hit) Sound?.Invoke(Snd.Click); return hit;
        }
        /// <summary>켜기/끄기 한 줄</summary>
        public bool Toggle(string id, float x, float y, float w, string text, string sub, ref bool v)
        {
            float h = sub == null ? 40 : 54; bool hit = Reg(id, x, y, w, h, out bool hot, out bool foc); float a = Anim(id, hot || foc), k = Anim(id + "#", v, 18);
            G.Round(x, y, w, h, 9, Gfx.A(K.Panel2, a * 0.6f)); Label(x, y, w - 70, h, text, sub);
            float sx = x + w - 54, sy = y + h / 2 - 11; G.Round(sx, sy, 42, 22, 11, Gfx.Mix(K.Edge, K.Accent, k)); G.Dot(sx + 11 + k * 20, sy + 11, 8, Gfx.Hex(0xFFFFFF));
            if (foc) FocusRing(x, y, w, h, 9); if (hit) { v = !v; Sound?.Invoke(Snd.Click); } return hit;
        }
        void Label(float x, float y, float w, float h, string text, string sub)
        {
            if (sub == null) G.TextFit(T(text), x + 12, y + h / 2, 15, w - 12, K.Text, Al.Left, 600); else { G.TextFit(T(text), x + 12, y + 18, 15, w - 12, K.Text, Al.Left, 600); G.TextFit(T(sub), x + 12, y + 38, 12, w - 12, K.Sub); }
        }
        /// <summary>여러 값 가운데 하나 (칸으로 늘어놓기)</summary>
        public bool Choice(string id, float x, float y, float w, string text, string[] opts, ref int v, float optW = 0, string sub = null)
        {
            float h = sub == null ? 40 : 54; Reg(id, x, y, w, h, out bool hot, out bool foc); float a = Anim(id, hot || foc); G.Round(x, y, w, h, 9, Gfx.A(K.Panel2, a * 0.45f)); int old = v;
            float total = optW > 0 ? optW * opts.Length : w - (text == null ? 0 : 150), ow = total / opts.Length, ox = x + w - total - 6; if (text != null) Label(x, y, w - total - 14, h, text, sub);
            float oy = y + h / 2 - 15; G.Round(ox, oy, total, 30, 8, K.Panel2);
            for (int i = 0; i < opts.Length; i++)
            {
                bool over = hot && Mx >= ox + i * ow && Mx < ox + (i + 1) * ow; if (over && Released && _active == id) v = i;
                if (i == v) G.Round(ox + i * ow + 2, oy + 2, ow - 4, 26, 7, K.Accent); else if (over) G.Round(ox + i * ow + 2, oy + 2, ow - 4, 26, 7, Gfx.A(K.Edge, 0.7f));
                G.TextFit(T(opts[i]), ox + (i + 0.5f) * ow, oy + 15, 13, ow - 8, i == v ? K.OnAccent : K.Text, Al.Center, i == v ? 700 : 500);
            }
            if (foc) { FocusRing(x, y, w, h, 9); if (NavX != 0) { v = Math.Max(0, Math.Min(opts.Length - 1, v + NavX)); _ate = true; } if (Accept) v = (v + 1) % opts.Length; }
            if (v != old) Sound?.Invoke(Snd.Click); return v != old;
        }
        /// <summary>‹ 값 › 로 하나씩 넘기기. 돌려주는 값 = 넘긴 쪽 (-1 · 0 · 1)</summary>
        public int Stepper(string id, float x, float y, float w, string text, string val)
        {
            const float h = 40; bool hit = Reg(id, x, y, w, h, out bool hot, out bool foc); float a = Anim(id, hot || foc), bw = 34, vw = Math.Min(250, w * 0.45f), vx = x + w - vw - 6; G.Round(x, y, w, h, 9, Gfx.A(K.Panel2, a * 0.45f)); Label(x, y, w - vw - 14, h, text, null); G.Round(vx, y + 5, vw, 30, 8, K.Panel2);
            int d = 0; for (int i = 0; i < 2; i++) { float bx = i == 0 ? vx : vx + vw - bw; bool ov = hot && Mx >= bx && Mx < bx + bw; if (ov) { G.Round(bx + 2, y + 7, bw - 4, 26, 7, Gfx.A(K.Edge, 0.8f)); if (hit) d = i * 2 - 1; } G.Text(i == 0 ? "‹" : "›", bx + bw / 2, y + 19, 18, K.Text, Al.Center, 700); }
            if (hit && KeyMode) d = 1; if (foc) { FocusRing(x, y, w, h, 9); if (NavX != 0) { d = NavX; _ate = true; } } G.TextFit(val, vx + vw / 2, y + 20, 13, vw - bw * 2 - 8, K.Text, Al.Center, 700); if (d != 0) Sound?.Invoke(Snd.Click); return d;
        }
        public bool Slider(string id, float x, float y, float w, string text, string val, ref float v, float min, float max, float step, string sub = null)
        {
            float h = sub == null ? 40 : 54; Reg(id, x, y, w, h, out bool hot, out bool foc); float a = Anim(id, hot || foc), old = v; G.Round(x, y, w, h, 9, Gfx.A(K.Panel2, a * 0.45f)); float sw = Math.Min(240, w * 0.4f), sx = x + w - sw - 78; Label(x, y, w - sw - 96, h, text, sub);
            if (_active == id && Down) v = min + (max - min) * Math.Max(0, Math.Min(1, (Mx - sx) / sw));
            if (foc && NavX != 0) { v += NavX * step; _ate = true; }
            v = Math.Max(min, Math.Min(max, (float)Math.Round(v / step) * step)); float k = (v - min) / (max - min), cy = y + h / 2;
            G.Round(sx, cy - 3, sw, 6, 3, K.Edge); G.Round(sx, cy - 3, Math.Max(6, sw * k), 6, 3, K.Accent); G.Dot(sx + sw * k, cy, 9, K.Accent); G.Dot(sx + sw * k, cy, 4, K.Panel); G.TextFit(val, x + w - 10, cy, 13, 60, K.Text, Al.Right, 600);
            if (foc) FocusRing(x, y, w, h, 9); return v != old;
        }
        /// <summary>속도 고르기: 끌면 크게, 양옆 단추 · 휠 · ← → 로 한 눈금씩. max 를 넘기면 0(즉시)</summary>
        public bool Speed(string id, float x, float y, float w, string text, string sub, string unit, ref double v, double min, double max, double step, bool instant)
        {
            float h = 54, bw = 30, sw = Math.Min(230, w * 0.36f), vx = x + w - 96, sx = vx - 14 - bw - 10 - sw; Reg(id, x, y, w, h, out bool hot, out bool foc); float a = Anim(id, hot || foc); double old = v; G.Round(x, y, w, h, 9, Gfx.A(K.Panel2, a * 0.45f)); Label(x, y, sx - bw - 22 - x, h, text, sub);
            double top = max + (instant ? (max - min) * 0.04 : 0), cur = v <= 0 && instant ? top : v; float cy = y + h / 2; bool over = hot && Mx >= sx - 10 && Mx <= sx + sw + 10; if (Pressed && over) _drag = id; if (!Down) _drag = null;
            if (_active == id && Down && _drag == id) cur = min + (top - min) * Math.Max(0, Math.Min(1, (Mx - sx) / sw)); double d = 0;
            if (foc && NavX != 0) { d = NavX; _ate = true; } if (hot && Wheel != 0 && Mx > sx - bw - 20) { d = Math.Sign(Wheel); Wheel = 0; }
            for (int i = 0; i < 2; i++)
            {
                float bx = i == 0 ? sx - 10 - bw : sx + sw + 10; bool ov = hot && Mx >= bx && Mx < bx + bw && My >= cy - 15 && My < cy + 15; G.Round(bx, cy - 15, bw, 30, 8, ov ? Gfx.Mix(K.Panel2, K.Accent, 0.3f) : K.Panel2); G.Text(i == 0 ? "−" : "+", bx + bw / 2, cy - 1, 17, K.Text, Al.Center, 700);
                if (ov && Pressed) { d = i * 2 - 1; _rep = 0.35f; } else if (ov && Down && _active == id && _drag == null) { _rep -= Dt; if (_rep <= 0) { d = i * 2 - 1; _rep = 0.035f; } }
            }
            if (d != 0) cur = cur > max ? (d < 0 ? max : top) : cur + d * step; if (cur > max) v = instant && cur > max + (top - max) * 0.3 ? 0 : max; else v = Math.Max(min, Math.Min(max, Math.Round(cur / step) * step)); v = Math.Round(v, 2);
            float k = (float)(((v <= 0 && instant ? top : v) - min) / (top - min)); G.Round(sx, cy - 3, sw, 6, 3, K.Edge); G.Round(sx, cy - 3, Math.Max(6, sw * k), 6, 3, K.Accent); G.Dot(sx + sw * k, cy, 9, K.Accent); G.Dot(sx + sw * k, cy, 4, K.Panel);
            G.TextFit(v <= 0 && instant ? T("즉시") : v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " " + T(unit), x + w - 8, cy, 13.5f, 82, K.Text, Al.Right, 700); if (foc) FocusRing(x, y, w, h, 9); return v != old;
        }
        string _drag; float _rep;
        /// <summary>한 줄 글 상자 (주소 · 이름)</summary>
        public string TextId; public string Chars = "";
        public bool TextBox(string id, float x, float y, float w, float h, ref string v, string hint, int max)
        {
            bool hit = Reg(id, x, y, w, h, out bool hot, out bool foc); if (hit) TextId = id; else if (Pressed && !hot && TextId == id) TextId = null; bool on = TextId == id, enter = false; G.Round(x, y, w, h, 9, K.Panel); G.Frame(x + 0.5f, y + 0.5f, w - 1, h - 1, 9, on ? K.Accent : K.Edge, on ? 2 : 1);
            if (on) { foreach (char c in Chars) if (c == '\b') { if (v.Length > 0) v = v.Substring(0, v.Length - 1); } else if (c == '\r') { enter = true; TextId = null; } else if (!char.IsControl(c) && v.Length < max) v += c; Chars = ""; }
            _blink += Dt; G.TextFit(v.Length > 0 ? v + (on && _blink % 1 < 0.5f ? "|" : "") : on ? "|" : T(hint), x + 14, y + h / 2, 15, w - 24, v.Length > 0 || on ? K.Text : K.Sub); if (foc && !on) FocusRing(x, y, w, h, 9); return enter;
        }
        float _blink;
        public bool Tabs(string id, float x, float y, float w, string[] tabs, ref int v)
        {
            int old = v; float ow = w / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                bool hit = Reg(id + i, x + i * ow, y, ow, 36, out bool hot, out bool foc); float a = Anim(id + i, hot || foc); if (hit) v = i;
                G.TextFit(T(tabs[i]), x + (i + 0.5f) * ow, y + 17, 15, ow - 10, i == v ? K.Text : Gfx.Mix(K.Sub, K.Text, a), Al.Center, i == v ? 700 : 500); if (i == v) G.Round(x + i * ow + 14, y + 33, ow - 28, 3, 1.5f, K.Accent);
                if (foc) FocusRing(x + i * ow + 3, y + 2, ow - 6, 32, 8);
            }
            G.Line(x, y + 36, x + w, y + 36, K.Edge); if (v != old) Sound?.Invoke(Snd.Click); return v != old;
        }
        /// <summary>스크롤 영역 시작. 돌려주는 값 = 내용이 시작할 y</summary>
        public float ScrollBegin(string id, float x, float y, float w, float h, float content)
        {
            _in = id; _cx = x; _cy = y; _cw = w; _ch = h; _view[id] = Tuple.Create(y, h); _scroll.TryGetValue(id, out float o); float max = Math.Max(0, content - h);
            if (Mx >= x && Mx < x + w && My >= y && My < y + h) o -= Wheel * 70; o = Math.Max(0, Math.Min(max, o)); _scroll[id] = o; _anim.TryGetValue(id, out float s); s += (o - s) * Math.Min(1, Dt * 20); if (Math.Abs(o - s) < 0.3f) s = o; _anim[id] = s;
            if (max > 0) { float bh = Math.Max(30, h * h / content); G.Round(x + w - 5, y + (h - bh) * (s / max), 4, bh, 2, K.Edge); }
            G.Clip(x - 5, y, w + 10, h); return y - s;
        }
        public void ScrollEnd() { G.Unclip(); _in = null; }
        public void ScrollTop(string id) { _scroll[id] = 0; _anim[id] = 0; }

        public static string T(string s) => I18n.T(s);
    }
}
