// 소리 장치: WASAPI 공유 모드(이벤트 방식, 약 10 ms). 소리를 만드는 것은 Core/Synth.cs
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using StackNow.Core;

namespace StackNow
{
    public sealed class Audio : IDisposable
    {
        volatile Synth _syn = new Synth(48000);
        public float Sfx { get => _syn.Sfx; set { lock (_in) _syn.Sfx = value; } } public float Music { get => _syn.Music; set { lock (_in) _syn.Music = value; } } public bool MusicOn { get => _syn.MusicOn; set { lock (_in) _syn.MusicOn = value; } }
        /// <summary>0~1: 판이 높을수록 음악이 촘촘해짐</summary>
        public float Tension { get => _syn.Tension; set { lock (_in) _syn.Tension = value; } }
        /// <summary>지금 쓰는 음악 · 효과음 묶음 (상점에서 바꿈)</summary>
        public Bgm Song { get => _syn.Song; set { lock (_in) _syn.Song = value; } } public volatile SfxPack Pack = new SfxPack(null);
        /// <summary>끄면 장치를 열지 않음 (시험: 소리가 나지 않게)</summary>
        public static bool Silent;
        volatile bool _quit; Thread _th; public string Error; public double LatencyMs;
        struct Q { public int Kind; public double F, Len, Vol, Decay, Delay, Slide, Pan; } readonly Queue<Q> _in = new Queue<Q>(); float[] _buf = new float[0];

        public void Start() { if (Silent) return; _th = new Thread(Loop) { IsBackground = true, Name = "audio", Priority = ThreadPriority.Highest }; _th.SetApartmentState(ApartmentState.MTA); _th.Start(); }
        public void Dispose() { _quit = true; _th?.Join(500); }

        void Add(int kind, double f, double len, double vol, double decay, double delay = 0, double slide = 0, double pan = 0) { Pack.Apply(ref kind, ref f, ref len, ref vol, ref decay, ref slide); lock (_in) if (_in.Count < 64) _in.Enqueue(new Q { Kind = kind, F = f, Len = len, Vol = vol, Decay = decay, Delay = delay, Slide = slide, Pan = pan }); }
        public void Play(Snd s, int n = 0) { if (Sfx > 0.001f && (_th != null || Silent)) Sounds.Play(s, n, Add); }

        void Make(int frames) { lock (_in) while (_in.Count > 0) { var q = _in.Dequeue(); _syn.Add(q.Kind, q.F, q.Len, q.Vol, q.Decay, q.Delay, q.Slide, q.Pan); } if (_buf.Length < frames * 2) _buf = new float[frames * 2]; _syn.Fill(_buf, frames); }
        unsafe void Fill(float* o, int frames, int ch)
        {
            Make(frames); for (int i = 0; i < frames; i++) { float l = _buf[i * 2], r = _buf[i * 2 + 1]; if (ch == 1) o[i] = (l + r) / 2; else { o[i * ch] = l; o[i * ch + 1] = r; for (int c = 2; c < ch; c++) o[i * ch + c] = 0; } }
        }
        /// <summary>장치 없이 소리를 만들어 돌려줌 (시험: 크기 재기)</summary>
        public float[] Render(double sec) { int n = (int)(_syn.Rate * sec); Make(n); var o = new float[n * 2]; Array.Copy(_buf, o, n * 2); return o; }
        /// <summary>장치가 바뀌면 그 장치의 빠르기로 새로 만들고, 끊긴 소리는 이어 내지 않음</summary>
        void Ready(int rate) { lock (_in) { if (_syn.Rate != rate) { var s = _syn; _syn = new Synth(rate) { Sfx = s.Sfx, Music = s.Music, MusicOn = s.MusicOn, Tension = s.Tension, Song = s.Song }; } else _syn.Reset(); _in.Clear(); } }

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
            IntPtr fmt; Chk(ac.GetMixFormat(out fmt)); int ch = Marshal.ReadInt16(fmt, 2); int rate = Marshal.ReadInt32(fmt, 4);
            var ev = new AutoResetEvent(false);
            try
            {
                if (Marshal.ReadInt16(fmt, 14) != 32) throw new NotSupportedException("mix format");
                Chk(ac.Initialize(0, 0x00040000, 0, 0, fmt, IntPtr.Zero)); Chk(ac.SetEventHandle(ev.SafeWaitHandle.DangerousGetHandle()));
                int size; Chk(ac.GetBufferSize(out size)); long lat; ac.GetStreamLatency(out lat); long def, min; ac.GetDevicePeriod(out def, out min); LatencyMs = (lat + def) / 1e4;
                var rid = typeof(IAudioRenderClient).GUID; Chk(ac.GetService(ref rid, out o)); var rc = (IAudioRenderClient)o; Error = null; Ready(rate);
                int want = Math.Min(size, (int)(rate * def / 1e7) * 2); Chk(ac.Start()); int n = 0;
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
}
