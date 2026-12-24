// 합성기: 효과음 · 음악을 녹음 파일 없이 계산으로 만든다. 장치와 떨어져 있어 소리를 내지 않고도 시험함 (Android 판 core/Synth.kt 와 같음)
using System;
using System.Collections.Generic;

namespace StackNow.Core
{
    /// <summary>음악 한 곡의 값: 음계 · 빠르기 · 악기 · 박자. 가락은 이 값 위에서 스스로 이어짐. 표에 없는 값은 처음 음악(결 따라)</summary>
    public sealed class Bgm
    {
        public readonly double Bpm = 84, Tens = 34, Root = 146.83, PadVol = 0.20, PadDecay = 1.1, LeadVol = 0.12, LeadDecay = 6, KickVol = 0.20, SnareVol, HatVol, ArpVol, Rain; public readonly double[] Scale = { 1, 9 / 8.0, 21 / 16.0, 3 / 2.0, 7 / 4.0 };
        public readonly int[] Bass = { 0, 0, 3, 2, 0, 4, 1, 3 }, Chord = { 0, 3 }; public readonly int Pad = 4, Lead, Lo = 4, Hi = 12, Dens = 52, Kick = 1 | 1 << 10, Snare, Hat, Arp = 6, ArpMask;
        // 1.4: 한 마디의 칸 수(3박 = 12) · 엇박 · 베이스 · 메아리 · 처음 가락 · 곡 전체 크기
        public readonly int Bar = 16, Low = 14, LowMask; public readonly double Swing, LowVol, LowDecay = 5, Echo, Gain = 1; public readonly int[] Motif = { 0, 2, -1, 1, 0, -2, 1, 0 }; public readonly ulong Seed = 20261222;
        public Bgm(Item i)
        {
            if (i == null) return; int[] I(string k, int[] d) => i.Str(k) == null ? d : Array.ConvertAll(i.Nums(k), x => (int)x);
            Bpm = i.Num("bpm", Bpm); Tens = i.Num("tens", Tens); Root = i.Num("root", Root); Scale = i.Nums("scale", Scale); Bass = I("bass", Bass); Chord = I("chord", Chord); Pad = (int)i.Num("pad", Pad); PadVol = i.Num("padvol", PadVol); PadDecay = i.Num("paddec", PadDecay); Lead = (int)i.Num("lead", Lead); LeadVol = i.Num("leadvol", LeadVol); LeadDecay = i.Num("leaddec", LeadDecay);
            Lo = (int)i.Num("lo", Lo); Hi = (int)i.Num("hi", Hi); Dens = (int)i.Num("dens", Dens); Kick = i.Mask("kick", Kick); KickVol = i.Num("kickvol", KickVol); Snare = i.Mask("snare", 0); SnareVol = i.Num("snarevol", 0); Hat = i.Mask("hat", 0); HatVol = i.Num("hatvol", 0); Arp = (int)i.Num("arp", Arp); ArpMask = i.Mask("arpmask", 0); ArpVol = i.Num("arpvol", 0); Rain = i.Num("rain", 0);
            Bar = Math.Max(4, Math.Min(16, (int)i.Num("bar", 16))); Swing = i.Num("swing", 0); Low = (int)i.Num("low", Low); LowMask = i.Mask("lowmask", 0); LowVol = i.Num("lowvol", 0); LowDecay = i.Num("lowdec", LowDecay); Echo = i.Num("echo", 0); Motif = I("mot", Motif); Seed = (ulong)i.Num("seed", Seed); Gain = i.Num("gain", 1);
        }
        public double Note(int n) { int l = Scale.Length, o = (int)Math.Floor(n / (double)l); return Root * Scale[n - o * l] * Math.Pow(2, o); }
    }

    /// <summary>효과음 묶음: 소리마다 악기를 바꿔 끼우고 높이 · 길이 · 크기를 맞춤 (바람 · 북은 높이를 그대로)</summary>
    public sealed class SfxPack
    {
        readonly int[] _map = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }; readonly double _pitch = 1, _vol = 1, _dec = 1, _min;
        public SfxPack(Item i) { if (i == null) return; var m = i.Str("map"); if (m != null) foreach (var p in m.Split(',')) { var q = p.Split(':'); _map[int.Parse(q[0])] = int.Parse(q[1]); } _pitch = i.Num("pitch", 1); _vol = i.Num("vol", 1); _dec = i.Num("dec", 1); _min = i.Num("min", 0); }
        public void Apply(ref int kind, ref double f, ref double len, ref double vol, ref double decay, ref double slide)
        {
            int to = _map[kind]; if (kind != 3 && kind != 5) { f *= _pitch; slide *= _pitch; vol *= _vol; if (to != kind) { decay *= _dec; len = Math.Max(len / Math.Min(1, _dec), _min); if (_min > 0) decay = Math.Min(decay, 5 / _min); } } kind = to;
        }
    }

    public sealed class Synth
    {
        // 악기: 0 나무 막대 1 물방울 2 돌 3 바람(짧은 잡음) 4 부드러운 음 5 낮은 북 6 뜯는 줄 7 네모파 8 종 9 신스 10 키보드 11 피리 12 마림바 13 풍금 14 베이스 15 손가락 건반 16 현
        sealed class V { public int Kind, Pos; public double F, Len, Vol, Slide, Pan, T, Ph, E = 1, A = 1, B = 1, Ek, Ak = 1, Bk = 1, Lp, G = 1, Out; public bool Mus; public double[] Buf; }
        public const int Block = 64, Max = 44; const double Fade = 0.09, Tau1 = 1 / (2 * Math.PI);
        static readonly double[] Sin = MakeSin(); static double[] MakeSin() { var a = new double[4098]; for (int i = 0; i < a.Length; i++) a[i] = Math.Sin(i * 2 * Math.PI / 4096); return a; }
        public readonly int Rate; readonly double _dt; readonly List<V> _v = new List<V>(96); double _sg, _mg; int _rs = unchecked((int)0x9E3779B9);
        public volatile float Sfx = 0.8f, Music = 0.4f, Tension; public volatile bool MusicOn; public volatile Bgm Song = new Bgm(null);
        public Synth(int rate) { Rate = rate; _dt = 1.0 / rate; _ck = 1 - 2 * Math.PI * 8 / rate; }
        /// <summary>-1 ~ 1 잡음</summary>
        double Noise() { _rs ^= _rs << 13; _rs ^= (int)((uint)_rs >> 17); _rs ^= _rs << 5; return _rs / 2147483648.0; }
        public int Voices => _v.Count;

        public void Add(int kind, double f, double len, double vol, double decay, double delay = 0, double slide = 0, double pan = 0, bool mus = false)
        {
            // 너무 많으면 가장 작게 들리는 것부터 짧게 줄여 끔 (뚝 끊으면 '틱' 소리가 남)
            if (_v.Count >= Max) { V q = null; foreach (var y in _v) if (y.Out == 0 && y.T > 0 && (q == null || y.E * y.Vol < q.E * q.Vol)) q = y; if (q != null) q.Out = _dt / 0.004; if (_v.Count >= Max * 2) return; }
            var x = new V { Kind = kind, F = Math.Max(20, f), Len = len, Vol = vol, Ek = Math.Exp(-decay * _dt), T = -delay, Slide = slide, Pan = pan, Mus = mus }; double K(double r) => Math.Exp(-r * _dt);
            switch (kind) { case 0: x.Ak = K(40); x.Bk = K(90); break; case 1: x.Ak = K(14); break; case 2: x.Ak = K(30); break; case 5: x.Ak = K(34); break; case 8: x.Ak = K(5); x.Bk = K(12); break; case 9: x.Ak = K(3); break; case 10: x.Ak = K(150); x.Bk = K(260); break; case 12: x.Ak = K(26); x.Bk = K(70); break; case 14: x.Ak = K(12); x.Bk = K(22); break; case 15: x.Ak = K(20); x.Bk = K(48); break; }
            _v.Add(x);
        }

        // ═══════════ 음악 ═══════════
        double _left, _eg; int _step, _mel = 7, _ep; int[] _motif = new int[8]; Bgm _now; Rng _mr = new Rng(1); double[] _ex = new double[0], _ey = new double[0]; bool _flush;
        void M(int kind, double f, double len, double vol, double decay, double at, double pan = 0, double slide = 0) => Add(kind, f, len, vol, decay, at, slide, pan, true);
        /// <summary>곡이 바뀌거나 꺼지면 남은 음 · 메아리를 짧게 줄여 끔: 앞 곡의 긴 소리가 다음 곡에 섞이지 않게</summary>
        void Hush() { foreach (var x in _v) if (x.Mus) { if (x.T <= 0) x.T = x.Len; else x.Out = Math.Max(x.Out, _dt / Fade); } }
        /// <summary>at0 초 뒤에 시작하는 한 칸(16분음표)</summary>
        void Tick(Bgm b, double at0, double one)
        {
            int s = _step++, n = b.Bar, bar = s / n, q = s % n, bit = 1 << q, l = b.Scale.Length, root = b.Bass[bar % b.Bass.Length] - l; double at = at0 + (q % 2 == 1 ? one * b.Swing : 0), ten = Tension, hold = one * n;
            if (q == 0) { for (int i = 0; i < b.Chord.Length; i++) M(b.Pad, b.Note(root + b.Chord[i]), Math.Min(3.4, hold * 1.25 + 0.4), i == 0 ? b.PadVol : b.PadVol * 0.6, b.PadDecay, at); if (bar % 4 == 3) for (int i = 0; i < 8; i++) _motif[i] = Math.Max(-3, Math.Min(3, _motif[i] + _mr.Next(3) - 1)); }
            // 빗방울: 잡음이 아니라 높이가 다른 작은 물방울 소리를 흩뿌림
            if (b.Rain > 0) for (int i = 0; i < 3; i++) if (_mr.Next(100) < 62) { double f = 1500 + _mr.Next(1000) * 2.6; double vol = b.Rain * (0.25 + _mr.Next(100) * 0.0075), w = at + one * _mr.Next(100) / 100, pan = (_mr.Next(160) - 80) / 100.0; M(1, f, 0.07, vol, 58, w, pan, f * 4); }
            if (b.KickVol > 0 && (b.Kick & bit) != 0) M(5, 58, 0.25, b.KickVol + ten * 0.2, 13, at); if (b.SnareVol > 0 && (b.Snare & bit) != 0) { M(3, 3000, 0.16, b.SnareVol, 22, at); M(2, 190, 0.08, b.SnareVol * 0.5, 34, at); } if (b.HatVol > 0 && (b.Hat & bit) != 0) M(3, 7000, 0.05, b.HatVol * (q % 4 == 0 ? 0.7 : 1), 60, at, 0.25);
            if (b.LowVol > 0 && (b.LowMask & bit) != 0) M(b.Low, b.Note(root + b.Chord[(q >= n * 3 / 4 ? 1 : 0) % b.Chord.Length]) / 2 * (b.Root < 100 ? 2 : 1), 0.7, b.LowVol, b.LowDecay, at);
            if (q % 2 == 0 && (q / 2 + bar) % 8 != 5) { int d = _motif[q / 2 % 8]; _mel = Math.Max(b.Lo, Math.Min(b.Hi, _mel + (d == 0 ? (_mel > (b.Lo + b.Hi) / 2 ? -1 : 1) : d))); if (_mr.Next(100) < b.Dens + ten * 40) M(b.Lead, b.Note(_mel), Math.Max(0.6, 3 / b.LeadDecay), b.LeadVol, b.LeadDecay, at, (q % 4 - 1) * 0.25); }
            if (b.ArpVol > 0 && (b.ArpMask & bit) != 0) M(b.Arp, b.Note(root + l + b.Chord[q / 2 % b.Chord.Length]), 0.3, b.ArpVol, 8, at, 0.4);
            if (ten > 0.35 && q % 4 == 2) M(6, b.Note(root + l + q / 4), 0.3, 0.07, 9, at, 0.4); if (ten > 0.65 && q % 2 == 1) M(3, 5200, 0.04, 0.022, 70, at, -0.3);
        }

        // ═══════════ 합성: 소리 하나씩 n 칸을 만들어 더함 ═══════════
        static double S1(double c) { double x = (c - Math.Floor(c)) * 4096; int i = (int)x; double a = Sin[i]; return a + (Sin[i + 1] - a) * (x - i); }
        void Voice(V x, double[] l, double[] r, int n)
        {
            int i = 0; if (x.T < 0) { int k = (int)Math.Min(n, Math.Ceiling(-x.T * Rate)); x.T += k * _dt; i = k; if (i >= n) return; }
            double pl = x.Vol * (1 - Math.Max(0, x.Pan)), pr = x.Vol * (1 + Math.Min(0, x.Pan)), inc = x.F * _dt; int kd = x.Kind; bool plain = x.Slide == 0;
            for (; i < n; i++)
            {
                double t = x.T; if (t >= x.Len || x.G <= 0) { x.T = x.Len; return; } x.T = t + _dt; double env = x.E * Math.Min(1, t * 700) * Math.Min(1, (x.Len - t) * 60); x.E *= x.Ek; x.Ph += plain ? inc : Math.Max(20, x.F + x.Slide * t) * _dt; double p = x.Ph, a = x.A, b = x.B, o; x.A *= x.Ak; x.B *= x.Bk;
                switch (kd)
                {
                    case 0: o = env * (S1(p) + 0.35 * a * S1(p * 3.93) + (b > 0.004 ? 0.12 * b * S1(p * 9.2) : 0)); break;
                    case 1: o = env * S1(p + 1.6 * a * S1(p * 1.5) * Tau1); break;
                    case 2: o = env * (S1(p) + 0.6 * S1(p * 1.71) + 0.4 * S1(p * 2.63) * a) * 0.6; break;
                    case 3: { double k = Math.Min(0.95, Math.Max(20, x.F + x.Slide * t) * _dt * 6); x.Lp += (Noise() - x.Lp) * k; o = env * x.Lp; break; }
                    case 4: o = env * Math.Min(1, t * 9) * (S1(p) + 0.3 * S1(p * 2.003) + 0.12 * S1(p * 3.01)); break;
                    case 5: o = env * S1(p + 1.5 * (1 - a)); break;
                    case 7: o = env * 0.8 * (S1(p) + S1(p * 3) / 3 + S1(p * 5) / 5 + S1(p * 7) / 7); break;
                    case 8: o = env * S1(p + 1.9 * a * S1(p * 3.5) * Tau1) * 0.9 + env * 0.2 * b * S1(p * 6.27); break;
                    case 9: o = env * 0.7 * (S1(p) + S1(p * 2.004) / 2 + a * (S1(p * 3) / 3 + S1(p * 4.01) / 4 + S1(p * 5) / 5)); break;
                    case 10: o = Math.Min(1, (x.Len - t) * 200) * (Noise() * 0.7 * Math.Exp(-t * 420) + S1(p) * 0.5 * a + S1(p * 3.7) * 0.35 * b); break;
                    case 11: { double w = p + 0.10 * x.F / 440 * S1(t * 5.1) * Math.Min(1, t * 3); o = env * Math.Min(1, t * 16) * (S1(w) + 0.22 * S1(w * 2) + 0.06 * S1(w * 3)); break; }
                    case 12: o = env * (S1(p) + 0.28 * a * S1(p * 4) + 0.10 * b * S1(p * 9.9)) * 1.1; break;
                    case 13: o = env * Math.Min(1, t * 40) * 0.62 * (S1(p) + 0.55 * S1(p * 2) + 0.28 * S1(p * 3) + 0.16 * S1(p * 4)); break;
                    case 14: o = env * (S1(p) + 0.5 * a * S1(p * 2) + 0.28 * b * S1(p * 3)); break;
                    case 15: o = env * (S1(p) + 0.30 * a * S1(p * 5.43) + 0.10 * b * S1(p * 8.9)) * 1.05; break;
                    case 16: o = env * Math.Min(1, t * 4) * 0.5 * (S1(p) + S1(p * 1.0035) + 0.45 * (S1(p * 2) + S1(p * 2.007)) + 0.22 * S1(p * 3) + 0.12 * S1(p * 4)); break;
                    default: { var z = x.Buf ?? (x.Buf = Pluck(x.F)); int h = x.Pos, q = h + 1 == z.Length ? 0 : h + 1; double y = z[h]; z[h] = (y + z[q]) * 0.4985; x.Pos = q; o = y * Math.Min(1, t * 500) * Math.Min(1, (x.Len - t) * 30); break; }
                }
                if (x.Out > 0) { x.G -= x.Out; o *= Math.Max(0, x.G); } l[i] += o * pl; r[i] += o * pr;
            }
        }
        /// <summary>뜯는 줄의 첫 떨림: 날카로운 잡음이 아니라 부드럽게 다듬은 모양으로 시작</summary>
        double[] Pluck(double f)
        {
            int n = Math.Max(8, (int)Math.Floor(Rate / f)); var a = new double[n]; for (int i = 0; i < n; i++) a[i] = Noise(); for (int j = 0; j < 3; j++) { double last = a[n - 1]; for (int i = 0; i < n; i++) { double y = a[i]; a[i] = (last + y * 2 + a[(i + 1) % n]) / 4; last = y; } }
            double avg = 0, top = 1e-9; foreach (double y in a) avg += y; avg /= n; for (int i = 0; i < n; i++) { a[i] -= avg; top = Math.Max(top, Math.Abs(a[i])); } for (int i = 0; i < n; i++) a[i] = a[i] / top * 0.85; return a;
        }

        readonly double[] _sl = new double[Block], _sr = new double[Block], _ml = new double[Block], _mrr = new double[Block]; double _dl, _dr, _ax, _cx; readonly double _ck;
        /// <summary>o 에 왼쪽 · 오른쪽을 번갈아 frames 칸 채움 (-1 ~ 1)</summary>
        public void Fill(float[] o, int frames, int at = 0)
        {
            for (int done = 0; done < frames;)
            {
                int n = Math.Min(Block, frames - done); bool on = MusicOn && Music > 0.001f; var b = Song;
                if (!on ? _now != null : b != _now) { if (_now != null) Hush(); if (on) { _now = b; _step = 0; _left = 0.03; _mel = (b.Lo + b.Hi) / 2; for (int i = 0; i < 8; i++) _motif[i] = b.Motif[i % b.Motif.Length]; _mr = new Rng(b.Seed); } else _now = null; _flush = true; }
                // 빠르기: 한 칸의 길이를 소리 칸 수로 정확히 셈 (토막 크기가 달라도 느려지거나 빨라지지 않음)
                if (_now != null) { double one = 60 / (b.Bpm + Tension * b.Tens) / 4; while (_left < n * _dt) { Tick(b, Math.Max(0, _left), one); _left += one; } _left -= n * _dt; }
                Array.Clear(_sl, 0, n); Array.Clear(_sr, 0, n); Array.Clear(_ml, 0, n); Array.Clear(_mrr, 0, n);
                for (int k = _v.Count - 1; k >= 0; k--) { var x = _v[k]; if (x.T >= x.Len) { _v[k] = _v[_v.Count - 1]; _v.RemoveAt(_v.Count - 1); } else if (x.Mus) Voice(x, _ml, _mrr, n); else Voice(x, _sl, _sr, n); }
                Echo(n, _now != null ? b.Echo : 0, 60 / b.Bpm / 4 * 3);
                // 크기를 바꿔도 '지직' 하지 않게 조금씩 따라감
                double s1 = Sfx * Sfx, m1 = Music * Music * (_now ?? b).Gain; for (int i = 0; i < n; i++) { _sg += (s1 - _sg) * 0.004; _mg += (m1 - _mg) * 0.004; double a = Soft(_sl[i] * _sg + _ml[i] * _mg), c = Soft(_sr[i] * _sg + _mrr[i] * _mg); _dl = a - _ax + _dl * _ck; _dr = c - _cx + _dr * _ck; _ax = a; _cx = c; int w = at + (done + i) * 2; o[w] = (float)_dl; o[w + 1] = (float)_dr; }
                done += n;
            }
        }
        /// <summary>메아리: 점 8분음표 뒤에 반대쪽에서 조금 작게</summary>
        void Echo(int n, double amount, double sec)
        {
            if (amount <= 0 && _eg < 1e-4) { if (_ex.Length > 0) _ex = _ey = new double[0]; _eg = 0; _flush = false; return; } int size = (int)(Rate * 1.2); if (_ex.Length == 0) { _ex = new double[size]; _ey = new double[size]; _ep = 0; } int d = Math.Min(size - 1, (int)(sec * Rate));
            for (int i = 0; i < n; i++) { _eg += ((_flush ? 0 : amount) - _eg) * 0.0012; int h = _ep - d; if (h < 0) h += size; double a = _ey[h], b = _ex[h]; _ex[_ep] = _ml[i] * 0.8 + a * 0.42; _ey[_ep] = _mrr[i] * 0.8 + b * 0.42; _ml[i] += a * _eg; _mrr[i] += b * _eg; if (++_ep == size) _ep = 0; }
            if (_flush && _eg < 1e-3) { Array.Clear(_ex, 0, size); Array.Clear(_ey, 0, size); _flush = false; }
        }
        static double Soft(double x) { double y = x * 1.15; return Math.Abs(y) < 0.3 ? y * (1 - y * y / 3) : Math.Tanh(y); }
        /// <summary>다시 켤 때: 끊긴 소리를 이어 내지 않게 모두 비움</summary>
        public void Reset() { _v.Clear(); _now = null; _ex = _ey = new double[0]; _eg = 0; _dl = _dr = _ax = _cx = 0; }
    }

    public enum Snd { Move, Rotate, Land, Lock, Drop, Hold, Deny, Clear, Melt, Echo, Water, Wood, Stone, Arm, RiftWarn, RiftOpen, RiftClose, SlotOpen, SlotClose, Ripe, Rise, Level, Clean, Over, Win, Click, Focus, Tuck, Bond, Go, Count }
    public delegate void AddNote(int kind, double f, double len, double vol, double decay, double delay = 0, double slide = 0, double pan = 0);

    /// <summary>효과음마다 어떤 음을 울리는가</summary>
    public static class Sounds
    {
        // 이 게임만의 음계: 레 기준 다섯 음 (1 · 9/8 · 21/16 · 3/2 · 7/4)
        static readonly double[] Scale = { 1, 9 / 8.0, 21 / 16.0, 3 / 2.0, 7 / 4.0 };
        static double Note(int n) { int o = (int)Math.Floor(n / 5.0); return 146.83 * Scale[n - o * 5] * Math.Pow(2, o); }
        public static void Play(Snd s, int n, AddNote Add)
        {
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
    }
}
