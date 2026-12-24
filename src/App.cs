// 창과 게임 루프: 모니터의 주사 신호 + 메시지를 함께 기다림. 주사마다 한 번 그리고, 키 · 단추를 누르면 기다리지 않고 바로 다시 그려 내보냄
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NowKit;

namespace StackNow
{
    public abstract class Screen
    {
        public App A => App.I; public Gfx G => App.I.G; public Ui U => App.I.U; public Skin K => App.I.Skin; public float W => App.I.G.W; public float H => App.I.G.H; protected static string T(string s) => I18n.T(s);
        public virtual void Enter() { } public virtual void Leave() { } public abstract void Draw(float dt); public virtual void Back() { } public virtual void Blur() { }
        /// <summary>눌린 키 · 단추를 화면이 직접 쓰면 true (메뉴 이동에 쓰지 않음)</summary>
        public virtual bool KeyDown(Keys k, long now) => false; public virtual void KeyUp(Keys k, long now) { } public virtual bool PadDown(int bit, long now) => false; public virtual void PadUp(int bit, long now) { }
        public virtual bool RawKey(Keys k) => false; public virtual void Update(long now) { }
        protected void Title(string s, string sub = null) { if (U.Button("back", 40, 28, 44, 40, "‹", 0, 24)) Back(); G.Text(T(s), 100, sub == null ? 48 : 40, 26, K.Text, Al.Left, 800); if (sub != null) G.TextFit(T(sub), 100, 66, 13, W - 140, K.Sub); }
    }

    public sealed class App : Form
    {
        public static App I; public Gfx G; public Ui U = new Ui(); public Audio Audio = new Audio(); public Skin Skin = Skin.DarkSkin; public Tiles Tiles = new Tiles(), Tiles2 = new Tiles(); public Screen Cur; float _fade; bool _full; FormWindowState _oldState; System.Drawing.Rectangle _oldBounds;
        static readonly double Freq = Stopwatch.Frequency; public static long Now => Stopwatch.GetTimestamp(); public static double Sec(long d) => d / Freq;
        long _last; bool _resize, _min, _focus = true, _occluded, _sizing; int _pad; long _padRepeat; int _padNav; public bool Hidden;
        // 프레임 시간 재기
        public readonly float[] Times = new float[4096], Work = new float[4096]; public int Frames; long _lastPresent; public readonly float[] Flip = new float[4096], Logic = new float[4096];

        public App()
        {
            NowBoot.Load = () => Kit.GetBool("boot.anim", true); NowBoot.Save = v => Kit.Set("boot.anim", v);
            Shown += (s, e) => { if (!Hidden) NowBoot.Play(this, null, true, System.Drawing.Color.FromArgb((int)(Skin.Bg.R * 255), (int)(Skin.Bg.G * 255), (int)(Skin.Bg.B * 255))); };
            I = this; Text = "JustStack"; AutoScaleMode = AutoScaleMode.None; BackColor = Kit.SystemDark ? System.Drawing.Color.FromArgb(0x14, 0x17, 0x1B) : System.Drawing.Color.FromArgb(0xF3, 0xF0, 0xE9); SetStyle(ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true); SetStyle(ControlStyles.OptimizedDoubleBuffer, false);
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Kit.ExePath); } catch { }
            float d = DeviceDpi / 96f; var wa = System.Windows.Forms.Screen.FromPoint(Cursor.Position).WorkingArea; MinimumSize = new System.Drawing.Size((int)(800 * d), (int)(520 * d));
            int w = (int)Kit.GetNum("win.w", Math.Min(1280 * d, wa.Width * 0.9)), h = (int)Kit.GetNum("win.h", Math.Min(760 * d, wa.Height * 0.9)); ClientSize = new System.Drawing.Size(Math.Min(w, wa.Width), Math.Min(h, wa.Height)); StartPosition = FormStartPosition.CenterScreen; if (Kit.GetBool("win.max", false)) WindowState = FormWindowState.Maximized;
        }
        public void ApplySkin()
        {
            string t = Kit.Get("theme", "auto"); Skin = Skin.Use(t == "auto" ? Kit.SystemDark : t == "dark"); Kit.ApplyTheme();
            if (IsHandleCreated) ImmAssociateContext(Handle, IntPtr.Zero);   // 한글 입력 상태여도 글자 키가 입력기로 가지 않고 바로 옴
            int dark = Skin.Dark ? 1 : 0; if (IsHandleCreated) DwmSetWindowAttribute(Handle, 20, ref dark, 4);
        }
        [DllImport("imm32.dll")] static extern IntPtr ImmAssociateContext(IntPtr h, IntPtr c);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        public void ApplySound() { Audio.Sfx = Opt.Sfx; Audio.Music = Opt.Music; Audio.Song = Shop.Song(Shop.Use("bgm")); Audio.Pack = Shop.Pack(Shop.Use("sfx")); }

        [DllImport("avrt.dll", CharSet = CharSet.Unicode)] static extern IntPtr AvSetMmThreadCharacteristicsW(string task, ref uint index);
        public void Init()
        {
            try { uint ix = 0; AvSetMmThreadCharacteristicsW("Games", ref ix); } catch { }   // 다른 프로그램이 바빠도 화면 · 입력이 밀리지 않게
            Shop.Init(); Opt.Migrate(); Input.Load(); Opt.Cache(); System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency; G = new Gfx(Handle, ClientSize.Width, ClientSize.Height); _vb = new Vblank(Handle); U.G = G; U.Sound = s => Audio.Play(s); ApplySkin(); ApplySound(); _last = Now;
        }
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e); Init(); Audio.Start(); if (Cur == null) Store.CheckNow(); Go(Kit.GetBool("setup.done", false) ? (Screen)new HomeScreen() : new FirstRun());
            if (Kit.GetBool("full", false)) SetFull(true); Frame(); Application.Idle += Idle;
            Updater.StateChanged += () => { }; if (Kit.GetBool("setup.done", false)) System.Threading.Tasks.Task.Run(() => Updater.CheckAsync(false));
        }
        sealed class UpdateHost : KitForm { public override string UpdateBlock => I?.Cur is PlayScreen p && !p.Ended && !p.Replaying ? "판이 진행 중입니다. 끝내거나 그만둔 뒤에 업데이트할 수 있습니다." : null; }
        /// <summary>업데이트 창 (NowKit 공용): 확인 → 달라진 점 → 받기 → 설치 → 다시 열기</summary>
        public void OpenUpdate() { BeginInvoke((Action)(() => { using (var h = new UpdateHost()) using (var f = new UpdateForm(h, null)) f.ShowDialog(this); })); }
        public void Go(Screen s) { Cur?.Leave(); Cur = s; U.ResetFocus(); _fade = 1; s.Enter(); }

        public void SetFull(bool on)
        {
            if (on == _full) return; _full = on;
            if (on) { _oldState = WindowState; _oldBounds = Bounds; var b = System.Windows.Forms.Screen.FromControl(this).Bounds; WindowState = FormWindowState.Normal; FormBorderStyle = FormBorderStyle.None; Bounds = b; } else { FormBorderStyle = FormBorderStyle.Sizable; Bounds = _oldBounds; WindowState = _oldState; }
            Kit.Set("full", on);
        }
        public bool Full => _full;

        // ═══════════ 루프 ═══════════
        [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
        [DllImport("user32.dll")] static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint r);
        [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjectsEx(uint n, ref IntPtr h, uint ms, uint mask, uint flags);
        void Idle(object s, EventArgs e)
        {
            while (!IsDisposed && !PeekMessage(out _, IntPtr.Zero, 0, 0, 0))
            {
                IntPtr h = _vb.Handle; bool rest = _min || _occluded || !Visible;
                if (rest) { _vb.Run = false; if (MsgWaitForMultipleObjectsEx(0, ref h, 60, 0x4FF, 4) == 0 && PeekMessage(out _, IntPtr.Zero, 0, 0, 0)) return; _occluded = false; if (_min) { Cur?.Update(Now); continue; } }
                _vb.Run = true; PollPad();
                if (_dirty && _focus) { Frame(); continue; }   // 방금 입력이 있었음: 다음 주사를 기다리지 않음
                uint r = MsgWaitForMultipleObjectsEx(1, ref h, Input.PadOn ? 1u : 100u, 0x4FF, 4);
                if (r == 1) continue;                     // 메시지 먼저 (키 입력의 시각을 정확하게). 큐가 비었는데 나가면 WinForms 가 다음 메시지까지 잠들어 화면이 멈춤
                if (r != 0 && Input.PadOn) continue;
                Frame();
            }
        }
        Vblank _vb; bool _dirty;
        void Frame()
        {
            _dirty = false; if (_resize) { _resize = false; G.Resize(ClientSize.Width, ClientSize.Height); }
            long now = Now; float dt = (float)Math.Min(0.1, Sec(now - _last)); _last = now;
            PollPad(); Cur.Update(now); long upd = Now; Render(dt); long done = Now; G.End(); long p = Now; AfterFrame?.Invoke();
            if (_lastPresent != 0) { Times[Frames & 4095] = (float)(Sec(now - _lastPresent) * 1000); Work[Frames & 4095] = (float)(Sec(done - now) * 1000); Flip[Frames & 4095] = (float)(Sec(p - done) * 1000); Logic[Frames & 4095] = (float)(Sec(upd - now) * 1000); Frames++; } _lastPresent = now;
            if (!_focus && !Keep) System.Threading.Thread.Sleep(25);   // 뒤에 있을 때는 아껴 돌림
        }
        /// <summary>뒤에 있어도 그대로 돌림 (성능 재기)</summary>
        /// <summary>한 화면을 내보낸 뒤 (시험)</summary>
        public Action AfterFrame; public Action<long> OnKey; 
        public bool Keep; public string Note() => Cur is PlayScreen p ? $"tick {p.S.Me.Tick} pieces {p.S.Me.Pieces} ended {p.S.Ended}" : "";

        /// <summary>앞 창의 초점을 뺏지 않고 뜸 (시험)</summary>
        public bool Quiet; protected override bool ShowWithoutActivation => Quiet;

        void Render(float dt)
        {
            G.Begin(Skin.Bg); Paint2(dt);
            if (Opt.Fps && Frames > 60) { int n = Math.Min(Frames, 240); float s = 0, mx = 0, wk = 0; for (int i = 1; i <= n; i++) { float t = Times[(Frames - i) & 4095]; s += t; mx = Math.Max(mx, t); wk += Work[(Frames - i) & 4095]; } G.Text($"{1000 * n / s:0} fps · max {mx:0.0} ms · cpu {wk / n:0.00} ms", G.W - 10, G.H - 10, 11, Skin.Sub, Al.Right); }
        }
        /// <summary>화면 내용 (화면 밖 그림에도 같이 씀)</summary>
        public void Paint2(float dt)
        {
            U.K = Skin; U.Dt = dt; Backdrop(dt); U.Begin(); Cur.Draw(dt); Toast.Draw(this, dt); if (U.Cancel) { var c = Cur; U.Cancel = false; c.Back(); } U.End();
            if (_fade > 0.01f) { G.Rect(0, 0, G.W, G.H, Gfx.A(Skin.Bg, _fade)); _fade -= dt * 7; }
        }
        float _bt = 2.5f; void Backdrop(float dt) { if (!Opt.cCalm) _bt += dt; Shop.Back(G, Skin, _bt, 0, 0, G.W, G.H); }

        // ═══════════ 게임패드 ═══════════
        void PollPad()
        {
            int b = Input.Poll(), diff = b ^ _pad; long now = Now; if (!_focus) { if (_pad != 0) { for (int i = 0; i < 22; i++) if ((_pad & 1 << i) != 0) Cur?.PadUp(1 << i, now); _pad = 0; } return; }
            if (diff != 0)
            {
                _dirty = true;
                Input.PadLast = true; for (int i = 0; i < 22; i++)
                {
                    int bit = 1 << i; if ((diff & bit) == 0) continue;
                    if ((b & bit) == 0) { Cur.PadUp(bit, now); continue; }
                    if (Cur.PadDown(bit, now)) continue;
                    if (bit == 0x1000) { U.Accept = true; U.KeyMode = true; } else if (bit == 0x2000) U.Cancel = true; else if (bit <= 8) { PadNav(bit); _padNav = bit; _padRepeat = now + (long)(Freq * 0.35); }
                }
                _pad = b; if ((b & _padNav) == 0) _padNav = 0;
            }
            else if (_padNav != 0 && now > _padRepeat) { PadNav(_padNav); _padRepeat = now + (long)(Freq * 0.09); }
        }
        void PadNav(int bit) { if (bit == 1) U.NavY = -1; if (bit == 2) U.NavY = 1; if (bit == 4) U.NavX = -1; if (bit == 8) U.NavX = 1; U.KeyMode = true; }

        // ═══════════ 창 메시지 ═══════════
        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x100: case 0x104:
                    {
                        _dirty = true; OnKey?.Invoke(Now);
                        var k = Input.Decode(m.WParam, m.LParam); bool rep = (m.LParam.ToInt64() >> 30 & 1) != 0; bool alt = m.Msg == 0x104 && (m.LParam.ToInt64() >> 29 & 1) != 0; if (alt && k == Keys.F4) break;
                        Input.PadLast = false; if (!rep && (k == Keys.F11 || (alt && k == Keys.Return))) { SetFull(!_full); return; }
                        if (!rep && k == Keys.F3) { Kit.Set("fps", !Opt.Fps); return; }
                        if (U.TextId != null) { if (k == Keys.Escape) U.TextId = null; else if (k == Keys.V && (ModifierKeys & Keys.Control) != 0) try { foreach (char ch in Clipboard.GetText().Trim()) if (ch >= ' ') U.Chars += ch; } catch (ExternalException) { } return; }
                        if (Cur == null || (!rep && Cur.RawKey(k)) || (rep && Cur.KeyDown(Keys.None, 0))) return; if (!rep && Cur.KeyDown(k, Now)) return; Catch();
                        switch (k) { case Keys.Left: U.NavX = -1; U.KeyMode = true; break; case Keys.Right: U.NavX = 1; U.KeyMode = true; break; case Keys.Up: U.NavY = -1; U.KeyMode = true; break; case Keys.Down: U.NavY = 1; U.KeyMode = true; break; case Keys.Return: case Keys.Space: if (!rep) { if (!U.KeyMode) U.KeyMode = true; U.Accept = true; } break; case Keys.Escape: case Keys.Back: if (!rep) U.Cancel = true; break; case Keys.Tab: U.NavY = 1; U.KeyMode = true; break; }
                        return;
                    }
                case 0x101: case 0x105: _dirty = true; Cur?.KeyUp(Input.Decode(m.WParam, m.LParam), Now); if (m.Msg == 0x105) return; break;
                case 0x102: if (U.TextId != null && ((int)m.WParam >= 32 || (int)m.WParam == 8 || (int)m.WParam == 13)) { U.Chars += (char)(int)m.WParam; _dirty = true; } return;
                case 0x106: return;                                               // 글자 (삑 소리 막기)
                case 0x112: if (((int)m.WParam & 0xFFF0) == 0xF100) return; break;            // Alt 로 창 메뉴 열지 않기
                case 0x14: m.Result = (IntPtr)1; return;
                case 0x0F: if (G != null) { ValidateRect(Handle, IntPtr.Zero); if (_sizing) Frame(); return; } break;
                case 0x2CC: m.Result = (IntPtr)0x10009; return;                    // 터치로 꾹 누르기가 오른쪽 클릭(홀드)이 되거나 튕기기 동작이 끼어들지 않게
                case 0x03: _vb?.Moved(); break;
                case 0x231: _sizing = true; SetTimer(Handle, (IntPtr)7, 15, IntPtr.Zero); break; case 0x232: _sizing = false; KillTimer(Handle, (IntPtr)7); break; case 0x113: if ((int)m.WParam == 7) { Frame(); return; } break;
                case 0x05: _min = (int)m.WParam == 1; if (G != null && !_min) { _resize = true; if (_sizing) { base.WndProc(ref m); Frame(); return; } } break;
                case 0x1A: if (G != null && Kit.Get("theme", "auto") == "auto") ApplySkin(); break;
            }
            base.WndProc(ref m);
        }
        [DllImport("user32.dll")] static extern bool ValidateRect(IntPtr h, IntPtr r); [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, uint ms, IntPtr f); [DllImport("user32.dll")] static extern bool KillTimer(IntPtr h, IntPtr id);
        /// <summary>앞의 누름을 아직 그리지 않았는데 다음 입력이 옴: 먼저 한 번 처리해서 빠른 두 번 누르기 · 끌다 떼기가 하나로 합쳐지지 않게</summary>
        void Catch(bool up = false) { if (G != null && Cur != null && !_min && (U.Pressed || !up && U.Released || U.Accept || U.NavX != 0 || U.NavY != 0)) Frame(); }
        void Mouse(MouseEventArgs e) { if (G == null) return; float x = e.X / G.S, y = e.Y / G.S; if (Math.Abs(x - U.Mx) + Math.Abs(y - U.My) > 1) U.KeyMode = false; U.Mx = x; U.My = y; }
        protected override void OnMouseMove(MouseEventArgs e) { Mouse(e); } protected override void OnMouseDown(MouseEventArgs e) { Catch(); _dirty = true; U.KeyMode = false; Mouse(e); if (e.Button == MouseButtons.Left) U.Down = U.Pressed = true; else if (e.Button == MouseButtons.Right) U.Right = true; else if (e.Button == MouseButtons.Middle) U.Middle = true; }
        protected override void OnMouseUp(MouseEventArgs e) { Catch(true); _dirty = true; Mouse(e); if (e.Button == MouseButtons.Left) { U.Down = false; U.Released = true; } } protected override void OnMouseWheel(MouseEventArgs e) { U.Wheel += e.Delta / 120f; }
        protected override void OnActivated(EventArgs e) { base.OnActivated(e); _focus = true; } protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); _focus = false; Cur?.Blur(); }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e); Application.Idle -= Idle; Cur?.Leave();
            if (!_full && WindowState != FormWindowState.Minimized) { Kit.Set("win.max", WindowState == FormWindowState.Maximized); if (WindowState == FormWindowState.Normal) { Kit.Set("win.w", ClientSize.Width); Kit.Set("win.h", ClientSize.Height); } }
            _vb?.Dispose(); Audio.Dispose(); if (e.CloseReason != CloseReason.ApplicationExitCall && Updater.Pending != null && Updater.AutoInstall) Updater.ApplyPending(false);   // 업데이트 창에서 이미 시작했으면 다시 하지 않음
        }
    }
}
