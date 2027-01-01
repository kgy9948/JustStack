// 판 하나를 그리고, 규칙이 알려 준 일을 효과 · 소리로 바꾼다 (규칙에는 영향을 주지 않음)
using System;
using System.Collections.Generic;
using NowKit;
using StackNow.Core;
using C4 = SharpDX.Mathematics.Interop.RawColor4;

namespace StackNow
{
    /// <summary>어시스트가 보여 줄 자리: 추천 여럿 · 고른 하나</summary>
    public sealed class Marks { public List<Place> Some; public Place One; }

    public sealed class BoardView
    {
        sealed class Falling { public int[] Col, From, To; public int Grain; public float T; } readonly List<Falling> _falls = new List<Falling>(); int _lastGrain = 1; public Marks Marks;
        struct Bit { public float X, Y, Vx, Vy, T, Life, S; public Grain G; public bool Melt; }
        struct Pop { public string S; public float T, X, Y, Size; public C4 C; public int Slot; }
        readonly List<Bit> _bits = new List<Bit>(512); readonly List<Pop> _pops = new List<Pop>(); public Game G; public bool Mute, Small, Replay;
        public float X, Y, Cell, Bw, Bh; float _gap, _shake, _tilt, _fallT = 9, _flash, _warn, _mirror; int _goneAt; float[] _off = new float[0]; public float Time; float _dangerA; public Action<Event> OnEvent;

        public BoardView(Game g) { G = g; _goneAt = g.Gone.Count; }
        public void SetGame(Game g) { G = g; _goneAt = g.Gone.Count; _fallT = 9; _falls.Clear(); }
        /// <summary>화면 좌표 → 칸 단위 (왼쪽 아래가 0,0)</summary>
        public double CellX(float mx) => (mx - X) / Cell; public double CellY(float my) => (Y - my) / Cell;
        static string T(string s) => I18n.T(s);

        /// <summary>자리 잡기: 가운데 x · 바닥 y · 칸 크기 (화소에 맞춤)</summary>
        public void Place(Gfx g, float cx, float bottom, float cell) { Cell = (float)Math.Max(4, Math.Floor(cell * g.S)) / g.S; Bw = Cell * G.W; Bh = Cell * Spec.Visible; X = (float)Math.Round((cx - Bw / 2) * g.S) / g.S; Y = (float)Math.Round(bottom * g.S) / g.S; }
        float Cx(int x) => X + x * Cell + (_gap == 0 ? 0 : (x < G.W / 2 ? -_gap : _gap)); float Cy(float y) => Y - (y + 1) * Cell;

        void Say(string s, C4 c, float size = 24) { if (Small) return; if (_pops.Count > 5) _pops.RemoveAt(0); int slot = 0; while (_pops.Exists(q => q.Slot == slot)) slot++; _pops.Add(new Pop { S = s, C = c, Size = size, X = X + Bw / 2, Y = Y - Bh * 0.70f + slot * 46, Slot = slot }); }

        public void Events(App a)
        {
            var k = a.Skin; void S(Snd s, int n = 0) { if (!Mute) a.Audio.Play(s, n); }
            for (int i = 0; i < G.Events.Count; i++)
            {
                var e = G.Events[i]; OnEvent?.Invoke(e);
                switch (e.T)
                {
                    case Ev.Move: S(Snd.Move); break; case Ev.Rotate: S(Snd.Rotate); break; case Ev.Land: S(Snd.Land); break; case Ev.Lock: S(Snd.Lock); break; case Ev.Hold: S(Snd.Hold); break; case Ev.Slot: S(Snd.Focus); break; case Ev.Deny: S(Snd.Deny); break;
                    case Ev.Hard: S(Snd.Drop); if (k.Drop > 0 && !Opt.cCalm && !Small && e.A > 1) Trail(e); _shake = Math.Min(1, 0.25f + e.A * 0.03f); break;
                    case Ev.Wave:
                        if (_goneAt > G.Gone.Count) _goneAt = 0;
                        for (; _goneAt < G.Gone.Count; _goneAt++)
                        {
                            int v = G.Gone[_goneAt], c = v & 4095; bool m = v >> 16 != 0; int n = Opt.cCalm || Small ? 0 : 2;
                            _bits.Add(new Bit { X = Cx(c % G.W), Y = Cy(c / G.W), Life = m ? 0.42f : 0.24f, S = 1, G = (Grain)(v >> 12 & 15), Melt = m, T = m ? 0 : -(c % G.W) * 0.006f });
                            for (int j = 0; j < n && _bits.Count < 700; j++) _bits.Add(new Bit { X = Cx(c % G.W) + Cell * 0.3f, Y = Cy(c / G.W) + Cell * 0.3f, Vx = (float)(_r.NextDouble() - 0.5) * 260, Vy = (float)(-_r.NextDouble() * 220 - 20), Life = 0.45f + (float)_r.NextDouble() * 0.25f, S = 0.24f, G = (Grain)(v >> 12 & 15) });
                        }
                        S(Snd.Clear, e.B / 2); if (e.C > 0) S(Snd.Melt); if (e.A > 1) S(Snd.Echo, e.A);
                        _flash = Opt.cCalm ? 0 : Math.Min(0.5f, 0.12f * e.B + (e.A > 1 ? 0.15f : 0));
                        if (e.A > 1) Say(I18n.F("울림 {0}", e.A), k.Accent, 30); else if (e.B >= 6) Say(I18n.F("{0}줄 한꺼번에", e.B / 2), k.Text, 26); if (e.C > 0) Say(I18n.F("덩이 녹음 +{0}칸", e.C), k.Grain[2], 21); if (G.Streak >= 2 && e.A == 1) Say(I18n.F("이어 지우기 {0}", G.Streak + 1), k.Sub, 18);
                        break;
                    case Ev.Collapse:
                        if (_off.Length != G.G.Length) _off = new float[G.G.Length]; for (int c = 0; c < _off.Length; c++) _off[c] = G.G[c] != 0 ? G.SrcRow(c) - c / G.W : 0; _fallT = 0; break;
                    case Ev.Tuck: S(Snd.Tuck); Say(T("끼움 +100"), k.Good, 19); break;
                    case Ev.Tilt: S(Snd.Water); _tilt = e.A; break; case Ev.Root: S(Snd.Wood); break; case Ev.Crush: S(Snd.Stone); _shake = 1.4f; break; case Ev.Arm: if (e.B == 1) S(Snd.Arm, e.A); else S(Snd.SlotClose); break;
                    case Ev.RiftWarn: S(Snd.RiftWarn); Say(T("곧 판이 갈라집니다"), k.Bad, 20); break; case Ev.RiftOpen: S(Snd.RiftOpen); _shake = 1.2f; Say(T("갈라짐! 반 줄씩"), k.Bad, 24); break; case Ev.RiftClose: S(Snd.RiftClose); break;
                    case Ev.SlotOpen: S(Snd.SlotOpen); Say(T("덤 홀드 칸"), k.Good, 20); break; case Ev.SlotClose: S(Snd.SlotClose); break; case Ev.Ripe: S(Snd.Ripe); Say(T("온결이 됐습니다"), k.Grain[4], 19); break; case Ev.BondMade: S(Snd.Bond); break;
                    case Ev.Rise: S(Snd.Rise); _shake = Math.Max(_shake, 0.4f); break; case Ev.LevelUp: S(Snd.Level); Say(I18n.F("{0}단계", e.A), k.Accent, 26); break; case Ev.Clean: S(Snd.Clean); Say(T("말끔히! +2,000"), k.Good, 30); break;
                    case Ev.Mirror: S(Snd.Water); _mirror = 1; break; case Ev.Attack: Say(I18n.F("{0}줄 보냄", e.A), k.Bad, 18); break; case Ev.Rest: if (e.B == 1) { S(Snd.SlotOpen); Say(T("쉼 +1"), k.Good, 20); } else S(Snd.Deny); break;
                    case Ev.OrderDone: S(Snd.SlotOpen); S(Snd.Level); Say(I18n.F("주문 완료 +{0}", e.B.ToString("#,0")), k.Good, 24); break; case Ev.OrderMiss: S(Snd.RiftWarn); Say(T("주문을 놓쳐 두 줄이 올라옵니다"), k.Bad, 18); break;
                }
            }
            G.Events.Clear();
        }
        static readonly Random _r = new Random();
        /// <summary>떨어진 길: 열마다 조각의 맨 위에서 맨 아래까지</summary>
        void Trail(Event e)
        {
            var cs = Spec.Cells[e.B >> 2][e.B & 3]; int x0 = (e.C >> 6) - 16, gy = (e.C & 63) - 16; if (_falls.Count > 3) _falls.RemoveAt(0); var xs = new List<int>(); foreach (var p in cs) if (!xs.Contains(p.X)) xs.Add(p.X); int gr = _lastGrain; foreach (var p in cs) { int i = (gy + p.Y) * G.W + x0 + p.X; if (gy + p.Y >= 0 && i >= 0 && i < G.G.Length && G.G[i] >= 1 && G.G[i] <= 4) { gr = G.G[i]; break; } }
            var f = new Falling { Col = new int[xs.Count], From = new int[xs.Count], To = new int[xs.Count], Grain = gr }; for (int i = 0; i < xs.Count; i++) { int hi = -9, lo = 9; foreach (var p in cs) if (p.X == xs[i]) { hi = Math.Max(hi, p.Y); lo = Math.Min(lo, p.Y); } f.Col[i] = x0 + xs[i]; f.From[i] = Math.Min(Spec.Visible - 1, gy + e.A + hi); f.To[i] = gy + lo; } _falls.Add(f);
        }
        /// <summary>어시스트가 고른 자리 하나. 파고들기를 준비했으면 실제로 멈출 깊이로</summary>
        void DrawPlace(Gfx g, Skin k, Tiles t, Place p, float fill, float al, int top)
        {
            int w = G.W, sink = G.CrushArmed ? Math.Min(Spec.CrushDepth, p.Cells[0] / w) : 0; foreach (int c in p.Cells) { int x = c % w, y = c / w - sink; if (y >= top) continue; int m = 0; if (x > 0 && p.Has(c - 1)) m = 1; if (x < w - 1 && p.Has(c + 1)) m |= 2; if (p.Has(c + w)) m |= 4; if (p.Has(c - w)) m |= 8; t.Ghost(g, k, Cx(x), Cy(y), Cell, G.Cur.Grain, m, fill, al); }
        }

        static string _warm = ""; static int _warmAt;
        /// <summary>판 위에 뜨는 글자를 시작하기 전에 한 번씩 아주 옅게 그려 둠: 처음 뜨는 순간에 글꼴을 준비하느라 끊기지 않게</summary>
        public void Warm(Gfx g, Skin k)
        {
            string key = I18n.En + "|" + g.S; if (_warm != key) { _warm = key; _warmAt = 0; } if (_warmAt >= 12) return; int i = _warmAt++; string s; float z;
            switch (i) { case 0: s = I18n.F("울림 {0}", 23); z = 30; break; case 1: s = I18n.F("{0}줄 한꺼번에", 34); z = 26; break; case 2: s = I18n.F("덩이 녹음 +{0}칸", "1234567890"); z = 21; break; case 3: s = I18n.F("이어 지우기 {0}", "1234567890"); z = 18; break; case 4: s = T("끼움 +100"); z = 19; break; case 5: s = T("곧 판이 갈라집니다"); z = 20; break; case 6: s = T("갈라짐! 반 줄씩"); z = 24; break; case 7: s = T("덤 홀드 칸"); z = 20; break; case 8: s = T("온결이 됐습니다"); z = 19; break; case 9: s = I18n.F("주문 완료 +{0}", "1,234,567,890"); z = 24; break; case 10: s = T("주문을 놓쳐 두 줄이 올라옵니다"); z = 18; break; default: s = T("말끔히! +2,000"); z = 30; break; }
            g.Measure(s, z, 800); g.Text(s, X + Bw / 2, Y - Bh / 2, z, Gfx.A(k.Text, 0.004f), Al.Center, 800);
        }

        public void Draw(App a, float dt)
        {
            var g = a.G; var k = a.Skin; var t = a.Tiles; Time += dt; _fallT += dt; _shake *= (float)Math.Exp(-dt * 16); _tilt *= (float)Math.Exp(-dt * 9); _flash *= (float)Math.Exp(-dt * 10); _mirror *= (float)Math.Exp(-dt * 6);
            float want = G.RiftOn ? Cell * 0.28f : 0; _gap += (want - _gap) * Math.Min(1, dt * 12); if (Math.Abs(_gap - want) < 0.05f) _gap = want;
            float sh = Opt.cShake, ox = _tilt * 5 * sh, oy = _shake * 7 * sh; g.Offset(ox, oy); int W = G.W; float c = Cell;
            // ── 그릇: 위가 열린 판. 세로 띠로 열을 구별 ──
            float top = Y - Bh; float wall = Small ? 3 : 5;
            for (int p = 0; p < 2; p++) { float x0 = Cx(p * W / 2), w2 = c * W / 2; g.Rect(x0, top, w2, Bh, k.Tray); }
            for (int x = 1; x < W; x += 2) g.Rect(Cx(x), top, c, Bh, k.Grid);
            if (!Small) for (int y = 4; y < Spec.Visible; y += 4) { g.Rect(Cx(0) - wall - 5, Cy(y - 1) - 0.5f, 4, 1, k.Sub); }
            var rim = Gfx.Mix(k.Edge, k.Bad, G.RiftOn ? 0.7f : 0); float lx = Cx(0) - wall, rx = Cx(W - 1) + c; if (!Small && k.Frame > 0 && _gap <= 0) Deco.Frame(g, k, k.Frame, Cx(0), rx, top, Y, wall, c, rim, _warn, Opt.cCalm ? 0 : Time); else { g.Round(lx, top - 6, wall, Bh + 6 + wall, wall / 2, rim); g.Round(rx, top - 6, wall, Bh + 6 + wall, wall / 2, rim); g.Round(lx, Y, Cx(W / 2 - 1) + c - lx + (_gap > 0 ? 0 : 1), wall, wall / 2, rim); g.Round(Cx(W / 2), Y, rx + wall - Cx(W / 2), wall, wall / 2, rim); }
            // 갈라질 금
            bool warn = !G.RiftOn && G.Cfg.Rift && G.Cfg.GrainOn && G.RiftCount <= Spec.RiftWarn && G.Phase != Phase.Over && W >= 8; _warn += ((warn ? 1 - (G.RiftCount - 1f) / Spec.RiftWarn : 0) - _warn) * Math.Min(1, dt * 8);
            if (_warn > 0.02f || _gap > 0)
            {
                float mx = X + Bw / 2, n = Spec.Visible * (_gap > 0 ? 1 : _warn), px = mx, py = Y; var cc = Gfx.A(k.Bad, _gap > 0 ? 0.55f : 0.9f);
                for (int i = 1; i <= n; i++) { float qx = mx + ((i * 7919 % 5) - 2) * (_gap > 0 ? _gap * 0.22f : c * 0.09f), qy = Y - i * c; g.Line(px, py, qx, qy, cc, 2); px = qx; py = qy; }
            }
            // ── 놓인 칸 ──
            var cells = G.G; int hTop = Math.Min(Game.H, Spec.Visible + 3); bool over = G.Phase == Phase.Over; float drop = _fallT < 0.11f ? 1 - _fallT / 0.11f : 0; drop *= drop; float beat = Opt.cCalm ? 0 : (float)(0.5 + 0.5 * Math.Sin(Time * 4));
            for (int y = 0; y < hTop; y++) for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; int v = cells[i]; if (v == 0 || G.Mask[i]) continue; float al = y >= Spec.Visible ? 0.55f : 1;
                    if (G.Cfg.Fade && !over) { float age = (G.Tick - G.Born[i]) / 240f; al *= age < 0.8f ? 1 : Math.Max(0, 1 - (age - 0.8f) * 2.5f); if (al <= 0) continue; }
                    int m = 0; if (x > 0 && Join(i, i - 1) && (x != W / 2 || _gap == 0)) m |= 1; if (x < W - 1 && Join(i, i + 1) && (x != W / 2 - 1 || _gap == 0)) m |= 2; if (y < Game.H - 1 && Join(i, i + W)) m |= 4; if (y > 0 && Join(i, i - W)) m |= 8;
                    float off = drop > 0 && i < _off.Length ? _off[i] * drop : 0; if (_mirror > 0.02f) al *= 1 - _mirror * 0.7f;
                    float sx = Cx(x), sy = Cy(y + off); t.Draw(g, sx, sy, c, (Grain)v, m, G.Bond[i], al); if (G.Bond[i] && beat > 0 && !Small) g.Rect(sx, sy, c, c, new C4(1, 1, 1, 0.10f * beat * al));
                    if (over) g.Rect(sx, sy, c, c, Gfx.A(k.Tray, 0.45f));
                }
            // ── 떨어지는 조각 ──
            if (G.HasPiece && G.Phase == Phase.Play)
            {
                var cs = Spec.Cells[G.Cur.Shape][G.R]; int gy = G.GhostY(); int sink = G.CrushArmed ? G.CrushSink() : 0;
                if (Marks != null) { var one = Marks.One; for (int i = 0; i < Marks.Some.Count; i++) if (!Marks.Some[i].Same(one)) DrawPlace(g, k, t, Marks.Some[i], i == 0 ? 0.20f : 0.12f, one != null ? 0.4f : i == 0 ? 1 : 0.75f, hTop); if (one != null) DrawPlace(g, k, t, one, 0.42f, 1, hTop); }
                else if (Opt.cGhost || sink > 0 || G.RootArmed)
                {
                    foreach (var p in cs)
                    {
                        int m = Tiles.Near(cs, p); float sx = Cx(G.X + p.X), sy = Cy(gy + p.Y - sink);  if (gy + p.Y - sink >= hTop) continue;
                        t.Ghost(g, k, sx, sy, c, G.Cur.Grain, m, sink > 0 ? 0.36f : 0.16f);
                        if (G.RootArmed) for (int q = 1; q <= Spec.RootDepth; q++) { int ry = gy - sink + p.Y - q; if (ry < 0 || G.Filled(G.X + p.X, ry) || Has(cs, p.X, p.Y - q)) break; g.Rect(Cx(G.X + p.X) + c * 0.2f, Cy(ry), c * 0.6f, c, Gfx.A(k.Grain[2], 0.45f)); }
                    }
                }
                float part = Opt.cSmooth ? G.FallPart : 0; float lk = G.Grounded && G.Cfg.Gravity != GravityKind.None ? Math.Min(1, G.LockLeft / (float)Spec.LockTicks(G.Level)) : 0;
                foreach (var p in cs) { float sx = Cx(G.X + p.X), sy = Cy(G.Y + p.Y - part); t.Draw(g, sx, sy, c, G.Cur.Grain, Tiles.Near(cs, p), false); if (lk > 0) g.Rect(sx, sy, c, c, new C4(1, 1, 1, lk * 0.32f)); }
                if (G.RootArmed || G.CrushArmed) { var ac = k.Grain[G.CrushArmed ? 3 : 2]; float r = c * (0.12f + 0.04f * beat); foreach (var p in cs) g.Dot(Cx(G.X + p.X) + c / 2, Cy(G.Y + p.Y - part) + c / 2, r * 1.4f, new C4(1, 1, 1, 0.9f)); foreach (var p in cs) g.Dot(Cx(G.X + p.X) + c / 2, Cy(G.Y + p.Y - part) + c / 2, r, ac); }
            }
            // ── 떨어진 자취 ──
            if (G.HasPiece) _lastGrain = (int)G.Cur.Grain; for (int j = _falls.Count - 1; j >= 0; j--) { var f = _falls[j]; f.T += dt / Deco.DropTime; if (f.T >= 1) { _falls.RemoveAt(j); continue; } for (int i = 0; i < f.Col.Length; i++) if (f.From[i] > f.To[i]) Deco.Drop(g, k, k.Drop, Cx(Math.Max(0, Math.Min(W - 1, f.Col[i]))), Cy(f.From[i]), Cy(f.To[i]), c, f.Grain, f.T, f.Col[i] * 7 + i); }
            // ── 사라지는 칸 · 조각 ──
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                var b = _bits[i]; b.T += dt; if (b.T >= b.Life) { _bits.RemoveAt(i); continue; }
                b.X += b.Vx * dt; b.Y += b.Vy * dt; if (b.S < 1) b.Vy += Tiles.Fall(k.Fx) * dt; _bits[i] = b; float q = Math.Max(0, b.T / b.Life), s = c * b.S;
                if (b.S < 1) Tiles.Spark(g, k, b.X, b.Y, s, b.G, q, (int)(b.Life * 9973)); else if (b.Melt) { float h = c * (1 - q * 0.55f); g.Round(b.X + c * q * 0.12f, b.Y + (c - h) + c * q * 0.8f, c * (1 - q * 0.24f), h, c * 0.3f, Gfx.A(k.Grain[(int)b.G], (1 - q) * 0.95f)); } else { float z = 1 - q; g.Rect(b.X, b.Y + c * (1 - z) / 2, c, c * z, Gfx.Mix(k.Grain[(int)b.G], new C4(1, 1, 1, 1), Opt.cCalm ? 0.1f : 0.55f * (1 - q))); }
            }
            if (_flash > 0.01f) g.Rect(X - _gap, top, Bw + _gap * 2, Bh, new C4(1, 1, 1, _flash * 0.35f));
            // 위험: 높이 쌓이면 위쪽이 붉어짐
            int tr = G.TopRow(); float dg = tr >= 16 && !over ? (tr - 15) / 7f : 0; _dangerA += (Math.Min(1, dg) - _dangerA) * Math.Min(1, dt * 4); if (_dangerA > 0.01f) for (int i = 0; i < 6; i++) g.Rect(X - _gap, top + i * 9, Bw + _gap * 2, 9, Gfx.A(k.Bad, _dangerA * 0.32f * (1 - i / 6f)));
            // 올 줄
            int inc = 0; foreach (int v in G.Incoming) inc += v; if (inc > 0) { float h = Math.Min(inc, Spec.Visible) * c; g.Round(rx + wall + 4, Y - h, Small ? 4 : 7, h, 3, k.Bad); }
            for (int i = _pops.Count - 1; i >= 0; i--)
            {
                var p = _pops[i]; p.T += dt; _pops[i] = p; if (p.T > 1.15f) { _pops.RemoveAt(i); continue; }
                float al = Math.Min(1, p.T * 12) * Math.Min(1, (1.15f - p.T) * 4), yy = p.Y - p.T * 22, q = p.T < 0.09f && !Opt.cCalm ? 0.8f + p.T * 2.2f : 1, mw = (g.Measure(p.S, p.Size, 800) + 22) * q, mh = p.Size * 1.56f * q; g.Round(p.X - mw / 2, yy - mh / 2, mw, mh, p.Size * 0.5f, Gfx.A(k.Bg, al * 0.82f)); g.Text(p.S, p.X, yy, p.Size, Gfx.A(p.C, al), Al.Center, 800);   // 글자 크기를 프레임마다 바꾸면 그때마다 글꼴을 새로 그려 잠깐 끊기므로 바탕만 커짐
            }
            g.Offset(0, 0);
        }
        static bool Has(Pt[] cs, int x, int y) { foreach (var p in cs) if (p.X == x && p.Y == y) return true; return false; }
        bool Join(int i, int j)
        {
            if (G.G[j] == 0 || G.Mask[j]) return false; if (G.Id[i] != 0 && G.Id[i] == G.Id[j] && G.G[i] == G.G[j]) return true;
            return G.Bond[i] && G.Bond[j] && (G.G[i] == G.G[j] || G.G[i] == 4 || G.G[j] == 4);
        }
    }
}
