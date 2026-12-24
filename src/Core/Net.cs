// 사람끼리 대전. 두 쪽이 자기 판을 기다림 없이 돌리고 누른 것만 보내면, 받는 쪽이 같은 규칙 · 같은 씨앗으로 상대 판을 똑같이 되살린다.
// PC 와 폰이 같은 형식을 쓴다 (android/.../core/Net.kt). TCP 로 주고받고, 같은 공유기 안의 방은 UDP 로 찾는다. 서버는 없다.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace StackNow.Core
{
    public sealed class NetRoom { public string Name; public IPEndPoint At; public SetKind Set; public DateTime Seen; }

    /// <summary>상대와 이어진 줄: 보내고 받기만 함</summary>
    public sealed class NetLink : IDisposable
    {
        public const int Port = 47824, FindPort = 47825; const string Magic = "SNV2";
        public enum M : byte { Input = 1, Tick = 2, Start = 3, Ready = 4, Bye = 5, Speed = 6, Ping = 7, Pong = 8, Hash = 9 }
        public struct Msg { public M T; public uint A; public byte Code; public ushort Arg; public ulong L; public Config Cfg; public int D, V, S; }

        readonly TcpClient _c; readonly NetworkStream _s; readonly BlockingCollection<byte[]> _out = new BlockingCollection<byte[]>(); readonly ConcurrentQueue<Msg> _in = new ConcurrentQueue<Msg>(); volatile bool _dead; MemoryStream _buf = new MemoryStream(); long _lastIn;
        public string Peer { get; private set; } public string Error { get; private set; } public bool Host { get; } public bool Alive => !_dead;
        /// <summary>마지막으로 무언가 받은 뒤 지난 시간 (ms)</summary>
        public int Silence => (int)((System.Diagnostics.Stopwatch.GetTimestamp() - Interlocked.Read(ref _lastIn)) * 1000 / System.Diagnostics.Stopwatch.Frequency);

        NetLink(TcpClient c, bool host, string me)
        {
            Host = host; _c = c; c.NoDelay = true; c.SendTimeout = 4000; c.ReceiveTimeout = 5000; _s = c.GetStream();
            var n = Encoding.UTF8.GetBytes(me.Length > 24 ? me.Substring(0, 24) : me); var h = Encoding.ASCII.GetBytes(Magic).Concat(new[] { (byte)n.Length }).Concat(n).ToArray(); _s.Write(h, 0, h.Length);
            var m = Read(4); if (Encoding.ASCII.GetString(m) != Magic) throw new IOException("JustStack 이 아니거나 판이 다릅니다"); Peer = Clean(Encoding.UTF8.GetString(Read(Read(1)[0])));
            c.ReceiveTimeout = 0; _lastIn = System.Diagnostics.Stopwatch.GetTimestamp(); new Thread(Reader) { IsBackground = true, Name = "net-in" }.Start(); new Thread(Writer) { IsBackground = true, Name = "net-out" }.Start();
        }
        static string Clean(string s) => new string(s.Where(ch => !char.IsControl(ch)).Take(24).ToArray());
        byte[] Read(int n) { var b = new byte[n]; int p = 0; while (p < n) { int k = _s.Read(b, p, n - p); if (k <= 0) throw new IOException("연결이 끊겼습니다"); p += k; } return b; }

        public static NetLink Join(IPEndPoint at, string me, int timeoutMs = 5000)
        {
            var c = new TcpClient(at.AddressFamily); try { if (!c.ConnectAsync(at.Address, at.Port).Wait(timeoutMs)) throw new IOException("상대가 응답하지 않습니다"); return new NetLink(c, false, me); } catch (AggregateException e) { c.Close(); throw new IOException(e.GetBaseException() is SocketException ? "방을 찾지 못했습니다. 상대가 방을 열어 두었는지, 주소가 맞는지 확인해 주세요" : e.GetBaseException().Message); } catch { c.Close(); throw; }
        }
        internal static NetLink Accept(TcpClient c, string me) => new NetLink(c, true, me);

        void Reader()
        {
            try
            {
                while (!_dead)
                {
                    var t = (M)Read(1)[0]; var m = new Msg { T = t }; byte[] b;
                    switch (t)
                    {
                        case M.Input: b = Read(7); m.A = BitConverter.ToUInt32(b, 0); m.Code = b[4]; m.Arg = BitConverter.ToUInt16(b, 5); break;
                        case M.Tick: case M.Ping: case M.Pong: m.A = BitConverter.ToUInt32(Read(4), 0); break;
                        case M.Speed: b = Read(12); m.D = BitConverter.ToInt32(b, 0); m.V = BitConverter.ToInt32(b, 4); m.S = BitConverter.ToInt32(b, 8); break;
                        case M.Hash: m.L = BitConverter.ToUInt64(Read(8), 0); break;
                        case M.Start:
                            b = Read(12); m.Cfg = new Config { Mode = Mode.Versus, Foe = 0, Seed = BitConverter.ToUInt64(b, 0), Width = b[8], Set = (SetKind)Math.Min((int)SetKind.Six, (int)b[9]), Gravity = (GravityKind)Math.Min(3, (int)b[11]), GrainOn = (b[10] & 1) != 0, Rift = (b[10] & 2) != 0, Mirror = (b[10] & 4) != 0, Fade = (b[10] & 8) != 0, Flow = (b[10] & 16) != 0, NoHold = (b[10] & 32) != 0 };
                            if (m.Cfg.Width != 8 && m.Cfg.Width != 12 && m.Cfg.Width != 16) throw new IOException("판이 다릅니다"); break;
                        case M.Ready: case M.Bye: break;
                        default: throw new IOException("알 수 없는 신호");
                    }
                    Interlocked.Exchange(ref _lastIn, System.Diagnostics.Stopwatch.GetTimestamp()); if (t == M.Ping) { Put(w => { w.Write((byte)M.Pong); w.Write(m.A); }); Flush(); continue; }
                    if (_in.Count > 200000) throw new IOException("신호가 너무 많습니다"); _in.Enqueue(m); if (t == M.Bye) break;
                }
            }
            catch (Exception e) { if (!_dead) Error = e.Message; }
            _dead = true; _out.CompleteAdding();
        }
        void Writer() { try { foreach (var b in _out.GetConsumingEnumerable()) _s.Write(b, 0, b.Length); } catch (Exception e) { if (!_dead) Error = e.Message; _dead = true; } }
        void Put(Action<BinaryWriter> f) { lock (_buf) { var w = new BinaryWriter(_buf); f(w); w.Flush(); } }
        /// <summary>모아 둔 것을 한 번에 보냄 (화면마다 한 번)</summary>
        public void Flush() { byte[] b; lock (_buf) { if (_buf.Length == 0) return; b = _buf.ToArray(); _buf.SetLength(0); } try { if (!_out.IsAddingCompleted) _out.Add(b); } catch (InvalidOperationException) { } }
        public bool TryGet(out Msg m) => _in.TryDequeue(out m);
        public void Input(Key3 k) => Put(w => { w.Write((byte)M.Input); w.Write((uint)k.Tick); w.Write(k.Code); w.Write(k.Arg); });
        public void Tick(int t) => Put(w => { w.Write((byte)M.Tick); w.Write((uint)t); });
        public void Speed(Config c) => Put(w => { w.Write((byte)M.Speed); w.Write(c.Das100); w.Write(c.Move100); w.Write(c.Soft100); });
        public void Start(Config c) => Put(w => { w.Write((byte)M.Start); w.Write(c.Seed); w.Write((byte)c.Width); w.Write((byte)c.Set); w.Write((byte)((c.GrainOn ? 1 : 0) | (c.Rift ? 2 : 0) | (c.Mirror ? 4 : 0) | (c.Fade ? 8 : 0) | (c.Flow ? 16 : 0) | (c.NoHold ? 32 : 0))); w.Write((byte)c.Gravity); });
        public void Hash(ulong h) => Put(w => { w.Write((byte)M.Hash); w.Write(h); });
        public void Simple(M m, uint a = 0) => Put(w => { w.Write((byte)m); if (m == M.Ping) w.Write(a); });
        public void Dispose() { if (!_dead) { Simple(M.Bye); Flush(); Thread.Sleep(30); } _dead = true; try { _out.CompleteAdding(); } catch (ObjectDisposedException) { } try { _c.Close(); } catch (SocketException) { } }
    }

    /// <summary>방: 상대가 들어오기를 기다리며, 같은 공유기에서 찾는 사람에게 답함</summary>
    public sealed class NetHost : IDisposable
    {
        /// <summary>시험: 이 PC 안에서만</summary>
        public static bool LocalOnly;
        TcpListener _l; UdpClient _u; volatile bool _quit; public volatile NetLink Link; public string Error; public int Port { get; private set; }
        public NetHost(string me, SetKind set, int port = NetLink.Port, bool local = false)
        {
            var any = local || LocalOnly ? IPAddress.Loopback : IPAddress.Any;      // local: 이 PC 안에서만 (시험 · 방화벽 물음 없음)
            try { _l = new TcpListener(any, port); _l.Start(1); } catch (SocketException) { _l = new TcpListener(any, 0); _l.Start(1); }
            Port = ((IPEndPoint)_l.LocalEndpoint).Port;
            new Thread(() => { while (!_quit && Link == null) try { var c = _l.AcceptTcpClient(); try { Link = NetLink.Accept(c, me); } catch (Exception) { c.Close(); } } catch (Exception e) { if (!_quit) Error = e.Message; break; } }) { IsBackground = true, Name = "net-host" }.Start();
            try { _u = new UdpClient(); _u.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); _u.Client.Bind(new IPEndPoint(any, NetLink.FindPort)); new Thread(() => Answer(me, set)) { IsBackground = true, Name = "net-answer" }.Start(); } catch (SocketException e) { Error = e.Message; }
        }
        void Answer(string me, SetKind set)
        {
            var a = Encoding.UTF8.GetBytes("SNA2|" + Port + "|" + (int)set + "|" + me.Replace("|", " "));
            while (!_quit) try { var from = new IPEndPoint(IPAddress.Any, 0); var b = _u.Receive(ref from); if (Link == null && b.Length == 4 && Encoding.ASCII.GetString(b) == "SNQ2") _u.Send(a, a.Length, from); } catch (SocketException) { if (_quit) break; Thread.Sleep(50); } catch (ObjectDisposedException) { break; }
        }
        /// <summary>상대에게 알려 줄 이 기기의 주소들</summary>
        public static List<string> Addresses() { try { return NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).OrderBy(n => n.GetIPProperties().GatewayAddresses.Count == 0).SelectMany(n => n.GetIPProperties().UnicastAddresses).Where(u => u.Address.AddressFamily == AddressFamily.InterNetwork && !u.Address.ToString().StartsWith("169.254")).Select(u => u.Address.ToString()).Distinct().Take(3).ToList(); } catch (NetworkInformationException) { return new List<string>(); } }
        public void Dispose() { _quit = true; try { _l.Stop(); } catch (SocketException) { } _u?.Close(); }
    }

    /// <summary>같은 공유기 안의 방 찾기</summary>
    public sealed class NetFinder : IDisposable
    {
        readonly UdpClient _u = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true }; readonly bool _local; volatile bool _quit; readonly Dictionary<string, NetRoom> _r = new Dictionary<string, NetRoom>();
        public NetFinder(bool local = false) { _local = local || NetHost.LocalOnly; new Thread(Ask) { IsBackground = true, Name = "net-ask" }.Start(); new Thread(Hear) { IsBackground = true, Name = "net-hear" }.Start(); }
        void Ask()
        {
            var q = Encoding.ASCII.GetBytes("SNQ2");
            while (!_quit) { foreach (var a in _local ? new[] { IPAddress.Loopback } : Broadcasts()) try { _u.Send(q, 4, new IPEndPoint(a, NetLink.FindPort)); } catch (SocketException) { } catch (ObjectDisposedException) { return; } for (int i = 0; i < 10 && !_quit; i++) Thread.Sleep(100); }
        }
        static IEnumerable<IPAddress> Broadcasts()
        {
            var l = new List<IPAddress> { IPAddress.Broadcast, IPAddress.Loopback };
            try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up) foreach (var u in n.GetIPProperties().UnicastAddresses) if (u.Address.AddressFamily == AddressFamily.InterNetwork && u.IPv4Mask != null) { var a = u.Address.GetAddressBytes(); var m = u.IPv4Mask.GetAddressBytes(); for (int i = 0; i < 4; i++) a[i] |= (byte)~m[i]; l.Add(new IPAddress(a)); } } catch (NetworkInformationException) { }
            return l.Distinct();
        }
        void Hear()
        {
            while (!_quit) try
                {
                    var from = new IPEndPoint(IPAddress.Any, 0); var p = Encoding.UTF8.GetString(_u.Receive(ref from)).Split(new[] { '|' }, 4); if (p.Length < 4 || p[0] != "SNA2" || !int.TryParse(p[1], out int port) || !int.TryParse(p[2], out int set) || port < 1 || port > 65535) continue;
                    string name = new string(p[3].Where(c => !char.IsControl(c)).Take(24).ToArray()); lock (_r) { if (_r.Count < 50 || _r.ContainsKey(from.Address + ":" + port)) _r[from.Address + ":" + port] = new NetRoom { Name = name, At = new IPEndPoint(from.Address, port), Set = (SetKind)Math.Max(0, Math.Min(6, set)), Seen = DateTime.UtcNow }; }
                }
                catch (SocketException) { if (_quit) break; Thread.Sleep(20); } catch (ObjectDisposedException) { break; }
        }
        /// <summary>최근 4초 안에 답한 방 (같은 방이 여러 주소로 보이면 하나만)</summary>
        public List<NetRoom> Rooms { get { lock (_r) return _r.Values.Where(r => (DateTime.UtcNow - r.Seen).TotalSeconds < 4).GroupBy(r => r.Name + r.At.Port).Select(g => g.OrderBy(r => IPAddress.IsLoopback(r.At.Address)).First()).OrderBy(r => r.Name).ToList(); } }
        public void Dispose() { _quit = true; _u.Close(); }
    }

    /// <summary>한 판의 대전: 내 판(S.Me)과 되살린 상대 판(S.Foe)을 맞추고 승부를 가림</summary>
    public sealed class NetMatch
    {
        public readonly NetLink Link; public Session S { get; private set; } public bool Lost { get; private set; } public string Why; public bool FoeReady; public bool? Same { get; private set; } public int PingMs { get; private set; } = -1;
        readonly Queue<Key3> _foe = new Queue<Key3>(); int _known, _sent; Config _speed; bool _hashed; ulong _foeHash; bool _gotHash; int _pingAt;
        public NetMatch(NetLink l) { Link = l; }
        /// <summary>방 주인이 새 판을 열 때 부름</summary>
        public void Open(Config c, Config my) { Link.Start(c); Begin(c, my); Link.Flush(); }
        void Begin(Config c, Config my)
        {
            var m = c.Clone(); m.Das100 = my.Das100; m.Move100 = my.Move100; m.Soft100 = my.Soft100; m.Previews = my.Previews; var s = new Session(m) { Remote = true }; var f = c.Clone(); f.Fade = false; if (_speed != null) { f.Das100 = _speed.Das100; f.Move100 = _speed.Move100; f.Soft100 = _speed.Soft100; }
            s.Foe = new Game(f); s.Foe.Begin(); _foe.Clear(); _known = 0; _sent = -1; _hashed = false; _gotHash = false; Same = null; FoeReady = false; s.OnInput = k => Link.Input(k); S = s; Link.Speed(m);
        }
        /// <summary>받은 것을 처리. 새 판이 시작되면 true</summary>
        public bool Pump(Config my)
        {
            bool began = false; int now = Environment.TickCount;
            while (Link.TryGet(out var m))
                switch (m.T)
                {
                    case NetLink.M.Start: if (!Link.Host) { _speed = null; Begin(m.Cfg, my); began = true; } break;
                    case NetLink.M.Speed: _speed = new Config { Das100 = Clamp(m.D), Move100 = Clamp(m.V), Soft100 = Clamp(m.S) }; if (S != null && S.Foe.Tick == 0) { S.Foe.Cfg.Das100 = _speed.Das100; S.Foe.Cfg.Move100 = _speed.Move100; S.Foe.Cfg.Soft100 = _speed.Soft100; } break;
                    case NetLink.M.Input: if (m.A < int.MaxValue) { _foe.Enqueue(new Key3 { Tick = (int)m.A, Code = m.Code, Arg = m.Arg }); _known = Math.Max(_known, (int)m.A); } break;
                    case NetLink.M.Tick: if (m.A < 240 * 3600 * 4) _known = Math.Max(_known, (int)m.A); break;
                    case NetLink.M.Ready: FoeReady = true; break;
                    case NetLink.M.Hash: _foeHash = m.L; _gotHash = true; break;
                    case NetLink.M.Pong: PingMs = Environment.TickCount - (int)m.A; break;
                    case NetLink.M.Bye: Lose("상대가 나갔습니다"); break;
                }
            if (!Link.Alive) Lose("연결이 끊겼습니다"); else if (Link.Silence > 9000) Lose("연결이 끊겼습니다");
            if (S != null) Advance(); if (now - _pingAt > 1000 || now < _pingAt) { _pingAt = now; Link.Simple(NetLink.M.Ping, (uint)now); }
            return began;
        }
        static int Clamp(int v) => Math.Max(0, Math.Min(60000, v));
        void Lose(string why) { if (Lost) return; Lost = true; Why = why; if (S != null && S.Winner == 0) S.Winner = 1; }
        void Advance()
        {
            var g = S.Foe; int guard = 0;
            while (g.Phase < Phase.Over && guard++ < 24000)
            {
                while (_foe.Count > 0 && _foe.Peek().Tick <= g.Tick) Apply(g, _foe.Dequeue());
                if (g.Tick >= _known) break; g.Step(); if (g.OutAttack > 0) { S.Garbage(g.OutAttack); g.OutAttack = 0; }
            }
            Decide(); S.Me.OutAttack = 0; if (S.Me.Tick != _sent) { _sent = S.Me.Tick; Link.Tick(_sent); }
            if (S.Me.Phase >= Phase.Over && !_hashed) { _hashed = true; Link.Hash(S.Me.Hash()); }
            if (_gotHash && Same == null && g.Phase >= Phase.Over) Same = g.Hash() == _foeHash;
        }
        static void Apply(Game g, Key3 k)
        {
            int c = k.Code; if (c == 0x24) g.Incoming.Add(k.Arg); else if (c == 0x25) g.Cfg.Das100 = k.Arg; else if (c == 0x26) g.Cfg.Move100 = k.Arg; else if (c == 0x27) g.Cfg.Soft100 = k.Arg;
            else if (c == 0x28) g.GiveUp(); else if (c == 0x20) g.RubStart(k.Arg); else if (c == 0x21) g.RubTo(k.Arg); else if (c == 0x22) g.RubEnd(); else if (c == 0x23) g.Facing = k.Arg == 0 ? -1 : 1;
            else if ((c & 0x7f) < 14) { if ((c & 0x80) != 0) g.Press((Act)(c & 0x7f)); else g.Release((Act)c); }
        }
        /// <summary>먼저 막힌 쪽이 짐. 신호가 늦게 올 수 있으니 상대의 시계가 내 끝을 지날 때까지 기다렸다가 정함</summary>
        void Decide()
        {
            if (S.Winner != 0) return; bool a = S.Me.Phase >= Phase.Over, b = S.Foe.Phase >= Phase.Over; int ta = S.Me.Tick, tb = S.Foe.Tick;
            if (a && b) S.Winner = ta > tb ? 1 : ta < tb ? 2 : 3; else if (a && tb > ta) S.Winner = 2; else if (b && ta > tb) S.Winner = 1;
        }
        public void Ready() { Link.Simple(NetLink.M.Ready); Link.Flush(); }
    }
}
