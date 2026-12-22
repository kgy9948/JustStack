// 모니터가 화면을 새로 그릴 때마다 신호를 줌. 창이 있는 모니터를 따라가고, 알 수 없으면(원격 데스크톱 등) 시계로 대신함
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using SharpDX.DXGI;

namespace StackNow
{
    public sealed class Vblank : IDisposable
    {
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, int f);
        [DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms); [DllImport("winmm.dll")] static extern int timeEndPeriod(int ms);
        readonly AutoResetEvent _ev = new AutoResetEvent(false); readonly ManualResetEvent _run = new ManualResetEvent(true); readonly IntPtr _hwnd; volatile bool _quit; readonly Thread _th; volatile bool _moved = true;
        public IntPtr Handle => _ev.SafeWaitHandle.DangerousGetHandle();
        /// <summary>실제로 잰 주사율 (0 = 아직)</summary>
        public double Hz { get; private set; }
        public Vblank(IntPtr hwnd) { _hwnd = hwnd; timeBeginPeriod(1); _th = new Thread(Loop) { IsBackground = true, Name = "vblank", Priority = ThreadPriority.Highest }; _th.Start(); }
        /// <summary>창이 다른 모니터로 갔을 수 있음</summary>
        public void Moved() => _moved = true;
        /// <summary>최소화하거나 가려졌을 때는 쉼</summary>
        public bool Run { set { if (value) _run.Set(); else _run.Reset(); } }

        void Loop()
        {
            Output o = null; IntPtr mon = IntPtr.Zero; long last = 0; int fast = 0;
            while (!_quit)
            {
                _run.WaitOne(); if (_quit) break;
                if (_moved) { _moved = false; var m = MonitorFromWindow(_hwnd, 2); if (m != mon || o == null) { mon = m; o?.Dispose(); o = Find(m); Hz = 0; last = 0; } }
                bool ok = false; if (o != null) try { o.WaitForVerticalBlank(); ok = true; } catch (Exception) { o.Dispose(); o = null; }
                long now = Stopwatch.GetTimestamp(); double dt = last == 0 ? 0 : (now - last) / (double)Stopwatch.Frequency; last = now;
                if (ok && dt > 0 && dt < 0.0005) { if (++fast > 20) { ok = false; Thread.Sleep(7); } } else fast = 0;      // 모니터가 꺼져 바로 돌아올 때
                if (!ok && o == null) { Thread.Sleep(7); _moved = Environment.TickCount % 2000 < 10; }
                if (dt > 0.002 && dt < 0.1) Hz = Hz == 0 ? 1 / dt : Hz + (1 / dt - Hz) * 0.02;
                _ev.Set();
            }
            o?.Dispose();
        }
        static Output Find(IntPtr mon)
        {
            try { using (var f = new Factory1()) foreach (var ad in f.Adapters1) using (ad) foreach (var o in ad.Outputs) { if (o.Description.MonitorHandle == mon) return o; o.Dispose(); } } catch (Exception) { }
            return null;
        }
        public void Dispose() { _quit = true; _run.Set(); _th.Join(200); timeEndPeriod(1); }
    }
}
