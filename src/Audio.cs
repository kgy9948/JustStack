// 소리: WASAPI 공유 모드(이벤트 방식, 약 10 ms) + 직접 만든 합성기. 녹음 파일 없이 효과음 · 음악을 모두 계산으로 만든다
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace StackNow
{
    public enum Snd { Move, Rotate, Land, Lock, Drop, Hold, Deny, Clear, Melt, Echo, Water, Wood, Stone, Arm, RiftWarn, RiftOpen, RiftClose, SlotOpen, SlotClose, Ripe, Rise, Level, Clean, Over, Win, Click, Focus, Tuck, Bond, Go, Count }

    public sealed class Audio : IDisposable
    {
        public volatile float Sfx = 0.8f, Music = 0.5f; public volatile bool MusicOn; public volatile float Tension;   // 0~1: 판이 높을수록 음악이 촘촘해짐
        volatile bool _quit; Thread _th; public string Error; public double LatencyMs;
        sealed class Voice { public int Kind; public double F, Ph, T, Len, Vol, Decay, Slide, Pan; public double[] Buf; public int Pos; public double Lp; public bool Mus; }
        readonly List<Voice> _v = new List<Voice>(64); readonly Queue<Voice> _in = new Queue<Voice>(); int _rate = 48000;
        readonly Random _rnd = new Random();

        public void Start() { _th = new Thread(Loop) { IsBackground = true, Name = "audio", Priority = ThreadPriority.Highest }; _th.SetApartmentState(ApartmentState.MTA); _th.Start(); }
        public void Dispose() { _quit = true; _th?.Join(500); }

        void Add(int kind, double f, double len, double vol, double decay, double delay = 0, double slide = 0, double pan = 0) { Pack.Apply(ref kind, ref f, ref len, ref vol, ref decay, ref slide); lock (_in) if (_in.Count < 64) _in.Enqueue(new Voice { Kind = kind, F = f, Len = len, Vol = vol, Decay = decay, T = -delay, Slide = slide, Pan = pan }); }

        // 이 게임만의 음계: 레 기준 다섯 음 (1 · 9/8 · 21/16 · 3/2 · 7/4)
        static readonly double[] Scale = { 1, 9 / 8.0, 21 / 16.0, 3 / 2.0, 7 / 4.0 };
        static double Note(int n, double root = 146.83) { int o = (int)Math.Floor(n / 5.0); return root * Scale[n - o * 5] * Math.Pow(2, o); }

        // 소리 종류: 0 나무 막대 1 물방울 2 돌 3 바람(잡음) 4 부드러운 음 5 낮은 북 6 뜯는 줄
        public void Play(Snd s, int n = 0)
        {
            if (Sfx <= 0.001f) return;
            switch (s)
            {
                case Snd.Move: Add(0, 620, 0.05, 0.10, 60); break;
                case Snd.Rotate: Add(0, 880, 0.06, 0.13, 55); Add(0, 1180, 0.05, 0.07, 60, 0.018); break;
                case Snd.Land: Add(2, 210, 0.06, 0.12, 50); break;
                case Snd.Lock: Add(0, 230, 0.12, 0.30, 34); Add(3, 900, 0.03, 0.05, 90); break;
                case Snd.Drop: Add(5, 95, 0.18, 0.55, 22, 0, -40); Add(0, 190, 0.10, 0.25, 36); break;
                case Snd.Hold: Add(6, Note(7), 0.25, 0.20, 12); Add(6, Note(9), 0.22, 0.14, 13, 0.045); break;
                case Snd.Deny: Add(2, 130, 0.09, 0.22, 30); break;
                case Snd.Clear: for (int i = 0; i <= Math.Min(4, n); i++) Add(0, Note(8 + i * 2), 0.5, 0.26, 8, i * 0.045, 0, i * 0.2 - 0.4); Add(3, 2600, 0.22, 0.07, 14); break;
                case Snd.Melt: for (int i = 0; i < 6; i++) Add(1, Note(5 + i) * 1.01, 0.4, 0.18, 9, i * 0.035, 90, (i % 2) * 0.6 - 0.3); Add(3, 700, 0.5, 0.10, 6); break;
                case Snd.Echo: for (int i = 0; i < 4; i++) Add(4, Note(8 + n * 2 + i), 1.1, 0.20, 3.2, i * 0.07, 0, i * 0.3 - 0.45); break;
                case Snd.Water: Add(3, 500, 0.6, 0.20, 5, 0, 900); for (int i = 0; i < 5; i++) Add(1, 420 + i * 90, 0.25, 0.16, 12, i * 0.05, 200); break;
                case Snd.Wood: for (int i = 0; i < 5; i++) Add(0, Note(2 + i * 2), 0.3, 0.24, 12, i * 0.04); break;
                case Snd.Stone: Add(5, 62, 0.4, 0.75, 9, 0, -20); Add(3, 300, 0.25, 0.28, 13); Add(2, 160, 0.2, 0.4, 16); break;
                case Snd.Arm: Add(6, Note(n == 2 ? 6 : 4), 0.3, 0.24, 9); Add(6, Note(n == 2 ? 8 : 6), 0.3, 0.2, 9, 0.06); break;
                case Snd.RiftWarn: Add(2, 320, 0.25, 0.26, 10); Add(2, 320, 0.25, 0.26, 10, 0.18); break;
                case Snd.RiftOpen: Add(5, 55, 0.7, 0.8, 5); Add(3, 1500, 0.4, 0.22, 9, 0, -1100); Add(2, 240, 0.3, 0.35, 12, 0.03); break;
                case Snd.RiftClose: Add(5, 75, 0.35, 0.6, 9); Add(0, 300, 0.2, 0.3, 18, 0.05); break;
                case Snd.SlotOpen: Add(6, Note(5), 0.5, 0.22, 6); Add(6, Note(8), 0.5, 0.22, 6, 0.07); Add(6, Note(10), 0.6, 0.22, 5, 0.14); break;
                case Snd.SlotClose: Add(6, Note(8), 0.4, 0.18, 8); Add(6, Note(5), 0.4, 0.18, 8, 0.08); break;
                case Snd.Ripe: for (int i = 0; i < 3; i++) Add(4, Note(10 + i * 2), 0.9, 0.15, 4, i * 0.09); break;
                case Snd.Rise: Add(2, 110, 0.12, 0.25, 22); break;
                case Snd.Level: for (int i = 0; i < 4; i++) Add(0, Note(5 + i * 2), 0.4, 0.24, 9, i * 0.07); break;
                case Snd.Clean: for (int i = 0; i < 8; i++) Add(4, Note(5 + i), 1.4, 0.16, 2.6, i * 0.055, 0, i % 2 * 0.8 - 0.4); break;
                case Snd.Over: for (int i = 0; i < 5; i++) Add(6, Note(8 - i * 2), 0.9, 0.24, 4, i * 0.13); Add(5, 60, 0.8, 0.5, 5, 0.6); break;
                case Snd.Win: for (int i = 0; i < 7; i++) Add(0, Note(5 + new[] { 0, 2, 3, 5, 7, 8, 10 }[i]), 0.8, 0.24, 5, i * 0.085); break;
                case Snd.Click: Add(0, 740, 0.07, 0.18, 45); break;
                case Snd.Focus: Add(0, 540, 0.04, 0.06, 70); break;
                case Snd.Tuck: Add(0, 1320, 0.12, 0.2, 26); Add(0, 990, 0.12, 0.2, 26, 0.05); break;
                case Snd.Bond: Add(4, Note(5), 0.6, 0.13, 6); Add(4, Note(8), 0.6, 0.11, 6, 0.03); break;
                case Snd.Count: Add(0, 440, 0.12, 0.3, 24); break;
                case Snd.Go: Add(0, 880, 0.3, 0.34, 10); break;
            }
        }

        // ═══════════ 음악: 씨앗을 섞어 스스로 이어 가는 가락 (녹음 · 기존 곡 없음) ═══════════
        double _beat; int _step; int _mel = 7; int[] _motif = { 0, 2, -1, 1, 0, -2, 1, 0 }; readonly Random _mr = new Random(20261222); Bgm _now;
        /// <summary>지금 쓰는 음악 · 효과음 묶음 (상점에서 바꿈). 바꾸면 다음 박자부터</summary>
        public volatile Bgm Song = new Bgm(null); public volatile SfxPack Pack = new SfxPack(null);
        void MusicTick(double dt)
        {
            if (!MusicOn || Music <= 0.001f) return;
            var b = Song; if (b != _now) { _now = b; _step = 0; _beat = 1; _mel = 7; _motif = new[] { 0, 2, -1, 1, 0, -2, 1, 0 }; }
            double bpm = b.Bpm + Tension * b.Tens; _beat += dt * bpm / 60 * 4; if (_beat < 1) return; _beat -= 1;
            int s = _step++, bar = s / 16, q = s % 16, bit = 1 << q; int root = b.Bass[bar % b.Bass.Length] - 5;
            if (q == 0) { for (int i = 0; i < b.Chord.Length; i++) M(b.Pad, b.Note(root + b.Chord[i]), 3.2, i == 0 ? b.PadVol : b.PadVol * 0.6, b.PadDecay); if (bar % 4 == 3) for (int i = 0; i < 8; i++) _motif[i] = Math.Max(-3, Math.Min(3, _motif[i] + _mr.Next(3) - 1)); if (b.Rain > 0) { M(3, 5200, 4.4, b.Rain, 0.12, -0.2); M(3, 900, 4.4, b.Rain * 0.7, 0.1, 0.2); } }
            if (b.KickVol > 0 && (b.Kick & bit) != 0) M(5, 58, 0.25, b.KickVol + Tension * 0.2, 13);
            if (b.SnareVol > 0 && (b.Snare & bit) != 0) { M(3, 3000, 0.16, b.SnareVol, 22); M(2, 190, 0.08, b.SnareVol * 0.5, 34); }
            if (b.HatVol > 0 && (b.Hat & bit) != 0) M(3, 7000, 0.05, b.HatVol * (q % 4 == 0 ? 0.7 : 1), 60, 0.25);
            if (q % 2 == 0 && (q / 2 + bar) % 8 != 5)
            {
                int d = _motif[q / 2]; _mel = Math.Max(b.Lo, Math.Min(b.Hi, _mel + (d == 0 ? (_mel > (b.Lo + b.Hi) / 2 ? -1 : 1) : d)));
                if (_mr.Next(100) < b.Dens + Tension * 40) M(b.Lead, b.Note(_mel), Math.Max(0.6, 3 / b.LeadDecay), b.LeadVol, b.LeadDecay, (q % 4 - 1) * 0.25);
            }
            if (b.ArpVol > 0 && (b.ArpMask & bit) != 0) M(b.Arp, b.Note(root + 5 + b.Chord[(q / 2) % b.Chord.Length]), 0.3, b.ArpVol, 8, 0.4);
            if (Tension > 0.35f && q % 4 == 2) M(6, b.Note(root + 5 + q / 4), 0.3, 0.07, 9, 0.4);
            if (Tension > 0.65f && q % 2 == 1) M(3, 5200, 0.04, 0.022, 70, -0.3);
        }
        void M(int kind, double f, double len, double vol, double decay, double pan = 0) => _v.Add(new Voice { Kind = kind, F = f, Len = len, Vol = vol, Decay = decay, Mus = true, Pan = pan });

        // ═══════════ 합성 ═══════════
        double Sample(Voice v, double dt)
        {
            double t = v.T; v.T += dt; if (t < 0) return 0;
            double env = Math.Exp(-t * v.Decay) * Math.Min(1, t * 700) * Math.Min(1, (v.Len - t) * 60 + 0.0001), f = Math.Max(20, v.F + v.Slide * t); if (t >= v.Len) return 0;
            v.Ph += f * dt; double p = v.Ph * 2 * Math.PI;
            switch (v.Kind)
            {
                case 0: return env * (Math.Sin(p) + 0.35 * Math.Exp(-t * 40) * Math.Sin(p * 3.93) + 0.12 * Math.Exp(-t * 90) * Math.Sin(p * 9.2));
                case 1: return env * Math.Sin(p + 1.6 * Math.Exp(-t * 14) * Math.Sin(p * 1.5));
                case 2: return env * (Math.Sin(p) + 0.6 * Math.Sin(p * 1.71) + 0.4 * Math.Sin(p * 2.63) * Math.Exp(-t * 30)) * 0.6;
                case 3: { double w = _rnd.NextDouble() * 2 - 1, k = Math.Min(0.95, f / _rate * 6); v.Lp += (w - v.Lp) * k; return env * v.Lp; }
                case 4: { double a = Math.Min(1, t * 9); return env * a * (Math.Sin(p) + 0.3 * Math.Sin(p * 2.003) + 0.12 * Math.Sin(p * 3.01)); }
                case 7: return env * 0.8 * (Math.Sin(p) + Math.Sin(p * 3) / 3 + Math.Sin(p * 5) / 5 + Math.Sin(p * 7) / 7);                 // 네모파
                case 8: return env * Math.Sin(p + 1.9 * Math.Exp(-t * 5) * Math.Sin(p * 3.5)) * 0.9 + env * 0.2 * Math.Exp(-t * 12) * Math.Sin(p * 6.27);   // 종
                case 9: { double br = Math.Exp(-t * 3); return env * 0.7 * (Math.Sin(p) + Math.Sin(p * 2.004) / 2 + br * (Math.Sin(p * 3) / 3 + Math.Sin(p * 4.01) / 4 + Math.Sin(p * 5) / 5)); }   // 신스
                case 10: return Math.Min(1, (v.Len - t) * 200) * ((_rnd.NextDouble() * 2 - 1) * 0.7 * Math.Exp(-t * 420) + Math.Sin(p) * 0.5 * Math.Exp(-t * 150) + Math.Sin(p * 3.7) * 0.35 * Math.Exp(-t * 260));   // 키보드
                case 5: return env * Math.Sin((v.Ph + 1.5 * (1 - Math.Exp(-t * 34))) * 2 * Math.PI);
                default:
                    if (v.Buf == null) { v.Buf = new double[Math.Max(8, (int)(_rate / f))]; for (int i = 0; i < v.Buf.Length; i++) v.Buf[i] = _rnd.NextDouble() * 2 - 1; }
                    { int n = v.Pos, m = (n + 1) % v.Buf.Length; double o = v.Buf[n]; v.Buf[n] = (o + v.Buf[m]) * 0.4985; v.Pos = m; return o * Math.Min(1, (v.Len - t) * 30); }
            }
        }
        unsafe void Fill(float* o, int frames, int ch)
        {
            lock (_in) while (_in.Count > 0) _v.Add(_in.Dequeue());
            double dt = 1.0 / _rate; float sg = Sfx * Sfx, mg = Music * Music;
            for (int i = 0; i < frames; i++)
            {
                if ((i & 31) == 0) MusicTick(dt * 32);
                double l = 0, r = 0;
                for (int k = _v.Count - 1; k >= 0; k--)
                {
                    var v = _v[k]; if (v.T >= v.Len) { _v.RemoveAt(k); continue; }
                    double s = Sample(v, dt) * v.Vol * (v.Mus ? mg : sg); l += s * (1 - Math.Max(0, v.Pan)); r += s * (1 + Math.Min(0, v.Pan));
                }
                l = Math.Tanh(l * 1.15); r = Math.Tanh(r * 1.15);
                if (ch == 1) o[i] = (float)((l + r) / 2); else { o[i * ch] = (float)l; o[i * ch + 1] = (float)r; for (int c = 2; c < ch; c++) o[i * ch + c] = 0; }
            }
        }

        /// <summary>장치 없이 소리를 만들어 돌려줌 (시험: 크기 재기)</summary>
        public unsafe float[] Render(double sec) { var o = new float[(int)(_rate * sec) * 2]; fixed (float* p = o) Fill(p, o.Length / 2, 2); return o; }

        unsafe void Loop()
        {
            while (!_quit)
            {
                try { Device(); } catch (Exception e) { if (Error == null) NowKit.Kit.Log("소리: " + e.Message); Error = e.Message; }
                for (int i = 0; i < 20 && !_quit; i++) Thread.Sleep(100);   // 장치가 바뀌거나 없으면 2초 뒤 다시
            }
        }
        unsafe void Device()
        {
            var en = (IMMDeviceEnumerator)new MMDeviceEnumerator(); IMMDevice dev; Chk(en.GetDefaultAudioEndpoint(0, 0, out dev));
            string id; dev.GetId(out id); var iid = typeof(IAudioClient).GUID; object o; Chk(dev.Activate(ref iid, 23, IntPtr.Zero, out o)); var ac = (IAudioClient)o;
            IntPtr fmt; Chk(ac.GetMixFormat(out fmt)); int ch = Marshal.ReadInt16(fmt, 2); _rate = Marshal.ReadInt32(fmt, 4);
            var ev = new AutoResetEvent(false);
            try
            {
                if (Marshal.ReadInt16(fmt, 14) != 32) throw new NotSupportedException("mix format");
                Chk(ac.Initialize(0, 0x00040000, 0, 0, fmt, IntPtr.Zero)); Chk(ac.SetEventHandle(ev.SafeWaitHandle.DangerousGetHandle()));
                int size; Chk(ac.GetBufferSize(out size)); long lat; ac.GetStreamLatency(out lat); long def, min; ac.GetDevicePeriod(out def, out min); LatencyMs = (lat + def) / 1e4;
                var rid = typeof(IAudioRenderClient).GUID; Chk(ac.GetService(ref rid, out o)); var rc = (IAudioRenderClient)o; Error = null;
                int want = Math.Min(size, (int)(_rate * def / 1e7) * 2); Chk(ac.Start()); int n = 0;
                while (!_quit)
                {
                    if (!ev.WaitOne(1000)) break;
                    int pad; if (ac.GetCurrentPadding(out pad) < 0) break;
                    int f = want - pad; if (f > 0) { IntPtr p; if (rc.GetBuffer(f, out p) < 0) break; Fill((float*)p, f, ch); rc.ReleaseBuffer(f, 0); }
                    if (++n % 200 == 0) { IMMDevice d2; string id2; if (en.GetDefaultAudioEndpoint(0, 0, out d2) < 0 || d2.GetId(out id2) < 0 || id2 != id) break; }   // 기본 장치가 바뀌면 다시 엶
                }
                ac.Stop();
            }
            finally { Marshal.FreeCoTaskMem(fmt); Marshal.ReleaseComObject(ac); ev.Dispose(); }
        }
        static void Chk(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMMDeviceEnumerator { [PreserveSig] int EnumAudioEndpoints(int f, int m, out IntPtr c); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int a, out IntPtr p); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
        [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioClient
        {
            [PreserveSig] int Initialize(int mode, int flags, long dur, long per, IntPtr fmt, IntPtr session); [PreserveSig] int GetBufferSize(out int n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out int n);
            [PreserveSig] int IsFormatSupported(int m, IntPtr f, out IntPtr c); [PreserveSig] int GetMixFormat(out IntPtr f); [PreserveSig] int GetDevicePeriod(out long d, out long m); [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset(); [PreserveSig] int SetEventHandle(IntPtr h); [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        }
        [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAudioRenderClient { [PreserveSig] int GetBuffer(int n, out IntPtr p); [PreserveSig] int ReleaseBuffer(int n, int flags); }
    }

    /// <summary>음악 한 곡의 값: 음계 · 빠르기 · 악기 · 박자. 가락은 이 값 위에서 스스로 이어짐. 표에 없는 값은 처음 음악(결 따라)</summary>
    public sealed class Bgm
    {
        public readonly double Bpm = 84, Tens = 34, Root = 146.83, PadVol = 0.20, PadDecay = 1.1, LeadVol = 0.12, LeadDecay = 6, KickVol = 0.20, SnareVol, HatVol, ArpVol, Rain; public readonly double[] Scale = { 1, 9 / 8.0, 21 / 16.0, 3 / 2.0, 7 / 4.0 };
        public readonly int[] Bass = { 0, 0, 3, 2, 0, 4, 1, 3 }, Chord = { 0, 3 }; public readonly int Pad = 4, Lead, Lo = 4, Hi = 12, Dens = 52, Kick = 1 | 1 << 10, Snare, Hat, Arp = 6, ArpMask;
        public Bgm(Core.Item i)
        {
            if (i == null) return; int[] I(string k, int[] d) => i.Str(k) == null ? d : Array.ConvertAll(i.Nums(k), x => (int)x);
            Bpm = i.Num("bpm", Bpm); Tens = i.Num("tens", Tens); Root = i.Num("root", Root); Scale = i.Nums("scale", Scale); Bass = I("bass", Bass); Chord = I("chord", Chord); Pad = (int)i.Num("pad", Pad); PadVol = i.Num("padvol", PadVol); PadDecay = i.Num("paddec", PadDecay); Lead = (int)i.Num("lead", Lead); LeadVol = i.Num("leadvol", LeadVol); LeadDecay = i.Num("leaddec", LeadDecay);
            Lo = (int)i.Num("lo", Lo); Hi = (int)i.Num("hi", Hi); Dens = (int)i.Num("dens", Dens); Kick = i.Mask("kick", Kick); KickVol = i.Num("kickvol", KickVol); Snare = i.Mask("snare", 0); SnareVol = i.Num("snarevol", 0); Hat = i.Mask("hat", 0); HatVol = i.Num("hatvol", 0); Arp = (int)i.Num("arp", Arp); ArpMask = i.Mask("arpmask", 0); ArpVol = i.Num("arpvol", 0); Rain = i.Num("rain", 0);
        }
        public double Note(int n) { int l = Scale.Length, o = (int)Math.Floor(n / (double)l); return Root * Scale[n - o * l] * Math.Pow(2, o); }
    }

    /// <summary>효과음 묶음: 소리마다 악기를 바꿔 끼우고 높이 · 길이 · 크기를 맞춤 (바람 · 북은 높이를 그대로)</summary>
    public sealed class SfxPack
    {
        readonly int[] _map = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }; readonly double _pitch = 1, _vol = 1, _dec = 1, _min;
        public SfxPack(Core.Item i) { if (i == null) return; var m = i.Str("map"); if (m != null) foreach (var p in m.Split(',')) { var q = p.Split(':'); _map[int.Parse(q[0])] = int.Parse(q[1]); } _pitch = i.Num("pitch", 1); _vol = i.Num("vol", 1); _dec = i.Num("dec", 1); _min = i.Num("min", 0); }
        public void Apply(ref int kind, ref double f, ref double len, ref double vol, ref double decay, ref double slide)
        {
            int to = _map[kind]; if (kind != 3 && kind != 5) { f *= _pitch; slide *= _pitch; vol *= _vol; if (to != kind) { decay *= _dec; len = Math.Max(len / Math.Min(1, _dec), _min); if (_min > 0) decay = Math.Min(decay, 5 / _min); } } kind = to;
        }
    }
}
