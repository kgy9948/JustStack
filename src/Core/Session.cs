// 한 판: 내 판 (+ 상대 판) + 입력 기록. 씨앗 · 규칙 · 입력 기록만으로 똑같이 다시 만들 수 있다
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace StackNow.Core
{
    public struct Key3 { public int Tick; public byte Code; public ushort Arg; }     // Code = Act | (누름 ? 0x80 : 0) · 문지르기는 0x20 시작 / 0x21 끌기 / 0x22 떼기 + 칸(Arg) · 0x23 기울이는 쪽 (Arg 0 왼쪽 1 오른쪽, 폰을 기울일 때) · 0x24 사람 상대가 보낸 줄 (Arg 줄 수) · 0x25~0x27 게임 중에 바꾼 속도 (Das100 · Move100 · Soft100) · 0x28 스스로 끝냄

    public sealed class Session
    {
        public readonly Config Cfg, Start; public Game Me, Foe; public Bot Bot;
        public readonly List<Key3> Log = new List<Key3>(4096); public bool Recording = true;
        public bool Remote;                                         // 상대 판이 네트워크로 움직임
        public int Winner;                                          // 0 아직 · 1 나 · 2 상대 · 3 비김

        public Session(Config c)
        {
            Cfg = c; Start = c.Clone(); Me = new Game(c);
            if (c.Mode == Mode.Versus && c.Foe > 0)
            {
                var f = c.Clone(); f.Seed = c.Seed ^ 0x77UL; f.Fade = false;
                Foe = new Game(f); Bot = new Bot(c.Foe, c.Seed); Foe.Begin();
            }
            Me.Begin();
        }
        public bool Ended => Me.Phase >= Phase.Over || Winner != 0;

        public void Press(Act a) { if (Ended) return; Rec((int)a | 0x80); Me.Press(a); }
        public void Release(Act a) { if (Ended) return; Rec((int)a); Me.Release(a); }

        public void Tap(Act a) { Press(a); Release(a); }

        /// <summary>입력 하나가 기록될 때마다 (네트워크 대전에서 상대에게 보냄)</summary>
        public Action<Key3> OnInput;
        void Rec(int code, int arg = 0) { var k = new Key3 { Tick = Me.Tick, Code = (byte)code, Arg = (ushort)arg }; if (Recording) Log.Add(k); OnInput?.Invoke(k); }
        public void Extra(int code, int arg)
        {
            if (code == 0x24) { Garbage(arg); return; } if (Ended) return; Rec(code, arg); if (code == 0x28) { Me.GiveUp(); return; }
            if (code == 0x25) Cfg.Das100 = arg; else if (code == 0x26) Cfg.Move100 = arg; else Cfg.Soft100 = arg;
        }
        public void GiveUp() => Extra(0x28, 0);
        /// <summary>게임 중에 속도를 바꿈: 다시 보기에도 그 순간부터 바뀌게 기록</summary>
        public void Tune(int das, int move, int soft) { if (Cfg.Das100 != das) Extra(0x25, das); if (Cfg.Move100 != move) Extra(0x26, move); if (Cfg.Soft100 != soft) Extra(0x27, soft); }
        /// <summary>사람 상대가 보낸 줄: 받은 틱과 함께 기록해 어디서 다시 돌려도 같게</summary>
        public void Garbage(int n) { if (Ended || n <= 0) return; n = Math.Min(n, 40); Rec(0x24, n); Me.Incoming.Add(n); }
        /// <summary>문지르기: 0 시작 · 1 끌기 · 2 떼기</summary>
        public bool Rub(int kind, int cell) { if (Ended) return false; Rec(0x20 | kind, cell); if (kind == 0) return Me.RubStart(cell); if (kind == 1) return Me.RubTo(cell); if (kind == 3) { Me.Facing = cell == 0 ? -1 : 1; return true; } Me.RubEnd(); return true; }

        public void Step()
        {
            if (Ended) return;
            Me.Step();
            if (Foe != null)
            {
                if (Remote) return;                         // 사람 상대의 판은 받은 입력으로 따로 돌아감 (NetFoe)
                Foe.Step(); Bot?.Step(Foe);
                if (Me.OutAttack > 0) { Foe.Incoming.Add(Me.OutAttack); Me.OutAttack = 0; }
                if (Foe.OutAttack > 0) { if (Bot == null) Garbage(Foe.OutAttack); else Me.Incoming.Add(Foe.OutAttack); Foe.OutAttack = 0; }
                if (Me.Phase == Phase.Over) Winner = 2; else if (Foe.Phase == Phase.Over) Winner = 1;
            }
        }
    }

    /// <summary>다시 보기 파일: 설정 · 입력 기록 · 결과(맞는지 확인용). gzip</summary>
    public sealed class Replay
    {
        const int Ver = 4;   // 4 = 주문 모드 (1.6) · 3 = 어시스트로 둔 판. 손으로 둔 판은 1.2 · 1.3 도 열 수 있게 2 로 씀
        public Config Cfg; public List<Key3> Log; public DateTime When; public long Score; public int Lines, Ticks; public ulong Hash; public int Winner;

        public static Replay From(Session s) => new Replay { Cfg = s.Start.Clone(), Log = new List<Key3>(s.Log), When = DateTime.Now, Score = s.Me.Score, Lines = s.Me.Lines, Ticks = s.Me.Tick, Hash = s.Me.Hash(), Winner = s.Winner };

        public void Save(string path)
        {
            using (var f = File.Create(path)) using (var z = new GZipStream(f, CompressionLevel.Optimal)) using (var w = new BinaryWriter(z))
            {
                var c = Cfg; int ver = c.Mode == Mode.Orders ? 4 : c.Assist ? 3 : 2; w.Write("SNRP"); w.Write(ver);
                w.Write((int)c.Mode); w.Write(c.Seed); w.Write(c.Width); w.Write(c.GrainOn); w.Write(c.Rift); w.Write(c.Mirror); w.Write(c.Fade); w.Write(c.Flow); w.Write(c.NoHold); w.Write(c.Touch);
                w.Write((int)c.Gravity); w.Write((int)c.Set); w.Write(c.Previews); w.Write(c.Goal); w.Write(c.Seconds); w.Write(c.Foe); w.Write(c.Index); w.Write(c.Challenge); w.Write(c.Das); w.Write(c.Arr); w.Write(c.SoftArr); w.Write(c.Rule); w.Write(c.Das100); w.Write(c.Move100); w.Write(c.Soft100); if (ver >= 3) w.Write(c.Assist ? 1 : 0);
                w.Write(When.ToBinary()); w.Write(Score); w.Write(Lines); w.Write(Ticks); w.Write(Hash); w.Write(Winner); w.Write(Log.Count);
                int t = 0; foreach (var k in Log) { int d = k.Tick - t; t = k.Tick; while (d >= 0x80) { w.Write((byte)(d | 0x80)); d >>= 7; } w.Write((byte)d); w.Write(k.Code); if ((k.Code & 0xE0) == 0x20) w.Write(k.Arg); }
            }
        }
        const int MaxTicks = 240 * 3600 * 24;
        /// <summary>있을 수 있는 규칙인가. 망가졌거나 남이 손댄 파일이 게임을 멈추게 하지 못하게</summary>
        static bool Sane(Config c)
        {
            bool In(int v, int a, int b) => v >= a && v <= b;
            return In((int)c.Mode, 0, (int)Mode.Orders) && c.Mode != Mode.Puzzle && c.Mode != Mode.Lesson && (c.Width == 4 || c.Width == 8 || c.Width == 12 || c.Width == 16) && In((int)c.Gravity, 0, (int)GravityKind.None) && In((int)c.Set, 0, (int)SetKind.Six)
                && In(c.Previews, 0, 20) && In(c.Goal, 1, 10000) && In(c.Seconds, 1, 36000) && In(c.Foe, 0, 5) && In(c.Das, 0, 100000) && In(c.Arr, 0, 100000) && In(c.SoftArr, 0, 100000) && In(c.Rule, 1, 2) && In(c.Das100, 0, 0xffff) && In(c.Move100, 0, 0xffff) && In(c.Soft100, 0, 0xffff);
        }
        public static Replay Load(string path, bool headOnly = false)
        {
            using (var f = File.OpenRead(path)) using (var z = new GZipStream(f, CompressionMode.Decompress)) using (var r = new BinaryReader(z))
            {
                int ver = 0; if (r.ReadString() != "SNRP" || (ver = r.ReadInt32()) < 1 || ver > Ver) throw new InvalidDataException("JustStack replay");
                var c = new Config();
                c.Mode = (Mode)r.ReadInt32(); c.Seed = r.ReadUInt64(); c.Width = r.ReadInt32(); c.GrainOn = r.ReadBoolean(); c.Rift = r.ReadBoolean(); c.Mirror = r.ReadBoolean(); c.Fade = r.ReadBoolean(); c.Flow = r.ReadBoolean(); c.NoHold = r.ReadBoolean(); c.Touch = r.ReadBoolean();
                c.Gravity = (GravityKind)r.ReadInt32(); c.Set = (SetKind)r.ReadInt32(); c.Previews = r.ReadInt32(); c.Goal = r.ReadInt32(); c.Seconds = r.ReadInt32(); c.Foe = r.ReadInt32(); c.Index = r.ReadInt32(); c.Challenge = r.ReadBoolean(); c.Das = r.ReadInt32(); c.Arr = r.ReadInt32(); c.SoftArr = r.ReadInt32(); c.Rule = 1; if (ver >= 2) { c.Rule = r.ReadInt32(); c.Das100 = r.ReadInt32(); c.Move100 = r.ReadInt32(); c.Soft100 = r.ReadInt32(); } if (ver >= 3) c.Assist = (r.ReadInt32() & 1) != 0;
                if (!Sane(c)) throw new InvalidDataException("JustStack replay");
                var p = new Replay { Cfg = c, When = DateTime.FromBinary(r.ReadInt64()), Score = r.ReadInt64(), Lines = r.ReadInt32(), Ticks = r.ReadInt32(), Hash = r.ReadUInt64(), Winner = r.ReadInt32() };
                int n = r.ReadInt32(); if (n < 0 || n > 1 << 22 || p.Ticks < 0 || p.Ticks > MaxTicks) throw new InvalidDataException("JustStack replay"); p.Log = new List<Key3>(headOnly ? 0 : Math.Min(n, 1 << 20)); if (headOnly) return p;
                int t = 0;
                for (int i = 0; i < n; i++)
                {
                    int d = 0, s = 0; byte b; do { b = r.ReadByte(); d |= (b & 0x7f) << s; s += 7; } while (b >= 0x80 && s < 28);
                    t += d; if (t > MaxTicks) throw new InvalidDataException("JustStack replay"); byte code = r.ReadByte(); bool rub = (code & 0xE0) == 0x20; if (rub ? code > 0x28 : (code & 0x7f) > 13) throw new InvalidDataException("JustStack replay");
                    p.Log.Add(new Key3 { Tick = t, Code = code, Arg = rub ? r.ReadUInt16() : (ushort)0 });
                }
                return p;
            }
        }
    }

    /// <summary>다시 보기 돌리기</summary>
    public sealed class Player
    {
        public readonly Replay R; public Session S; int _i;
        public Player(Replay r) { R = r; Restart(); }
        public void Restart() { S = new Session(R.Cfg.Clone()) { Recording = false }; _i = 0; }
        public bool Ended => S.Ended || (S.Me.Tick >= R.Ticks && _i >= R.Log.Count);
        public void Step()
        {
            while (_i < R.Log.Count && R.Log[_i].Tick <= S.Me.Tick) { var k = R.Log[_i++]; if (k.Code >= 0x24 && k.Code <= 0x28) S.Extra(k.Code, k.Arg); else if ((k.Code & 0xE0) == 0x20) S.Rub(k.Code & 3, k.Arg); else if ((k.Code & 0x80) != 0) S.Press((Act)(k.Code & 0x7f)); else S.Release((Act)k.Code); }
            if (S.Me.Tick < R.Ticks) S.Step();
        }
        public void SeekTo(int tick) { if (tick < S.Me.Tick) Restart(); while (!Ended && S.Me.Tick < tick) { Step(); S.Me.Events.Clear(); S.Foe?.Events.Clear(); } }
        public bool Matches { get { while (!Ended) Step(); return S.Me.Score == R.Score && S.Me.Hash() == R.Hash; } }
    }
}
