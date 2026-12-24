// 대전 상대 찾기: 방 만들기 · 같은 네트워크의 방 · 주소로 들어가기 · 한 PC 에서 둘이
using System;
using System.Net;
using System.Threading.Tasks;
using NowKit;
using StackNow.Core;

namespace StackNow
{
    public sealed class LobbyScreen : Screen
    {
        readonly Config _c; readonly Screen _from; NetHost _host; NetFinder _find; string _addr = "", _msg; Task<NetLink> _join; NetMatch _m; float _t; string _nick;
        public LobbyScreen(Config c, Screen from) { _c = c.Clone(); _c.Foe = 0; _from = from; _nick = Kit.Get("nick"); if (_nick.Length == 0) Kit.Set("nick", _nick = "Stacker " + new Random().Next(100, 1000)); _addr = Kit.Get("net.last"); }
        public override void Enter() { if (_find == null) try { _find = new NetFinder(); } catch (System.Net.Sockets.SocketException e) { _msg = e.Message; } }
        public override void Leave() { _find?.Dispose(); _find = null; _host?.Dispose(); _host = null; if (_m == null) _join = null; }
        public override void Back() { if (_host != null) { Close(); return; } A.Go(_from); }
        void Close() { _host?.Link?.Dispose(); _host?.Dispose(); _host = null; _m = null; }
        static Config My() { var c = new Config { Previews = Opt.Previews }; Opt.Speeds(c); return c; }
        void Join(string addr) { if (_join != null) return; string me = _nick; _msg = "들어가는 중…"; _join = Task.Run(() => NetLink.Join(Parse(addr) ?? throw new FormatException("주소를 다시 확인해 주세요"), me)); }

        public override void Draw(float dt)
        {
            _t += dt;
            // 상대가 들어옴 → 방 주인이 판을 엶 / 손님은 시작 신호를 기다림
            if (_host?.Link != null && _m == null) { _m = new NetMatch(_host.Link); var c = _c.Clone(); c.Seed = (ulong)Guid.NewGuid().GetHashCode() * 7919UL ^ (ulong)DateTime.Now.Ticks; _m.Open(c, My()); var m = _m; A.Go(new PlayScreen(m, _from)); return; }
            if (_join != null && _join.IsCompleted) { var j = _join; _join = null; if (j.IsFaulted) _msg = j.Exception.GetBaseException().Message; else { _m = new NetMatch(j.Result); _msg = "시작을 기다리는 중…"; } }
            if (_m != null && _host == null) { if (_m.Pump(My())) { var m = _m; A.Go(new PlayScreen(m, _from)); return; } _m.Link.Flush(); if (_m.Lost) { _msg = _m.Why; _m.Link.Dispose(); _m = null; } }

            Title("상대 찾기", Menu.FamName(_c.Set) + " · " + T("대전")); float x = 56, w = Math.Min(560, W * 0.5f), y = 108, rx = x + w + 48, rw = W - rx - 56; bool busy = _join != null || _m != null;
            G.Text(T("같은 네트워크의 방"), x, y, 17, K.Text, Al.Left, 700); y += 22; var rooms = _find?.Rooms; int n = 0;
            if (rooms != null) foreach (var r in rooms)
                {
                    if (_host != null && r.At.Port == _host.Port && r.Name == _nick) continue; if (n >= 6) break; if (U.Card("r" + n, x, y, w, 54, out _) && !busy) Join(r.At.ToString()); G.TextFit(r.Name, x + 18, y + 19, 16, w * 0.6f, K.Text, Al.Left, 700); G.Text(Menu.FamName(r.Set) + "  ·  " + r.At.Address, x + 18, y + 39, 12, K.Sub); G.Text(T("들어가기 ›"), x + w - 18, y + 27, 14, K.Accent, Al.Right, 700); y += 62; n++;
                }
            if (n == 0) { G.Round(x, y, w, 90, 12, Gfx.A(K.Panel, 0.6f)); G.TextFit(T("찾는 중") + new string('.', 1 + (int)(_t * 2) % 3), x + w / 2, y + 34, 16, w - 30, K.Text, Al.Center, 600); G.TextFit(T("상대가 '방 만들기'를 누르면 여기에 나옵니다"), x + w / 2, y + 60, 12.5f, w - 30, K.Sub, Al.Center); y += 98; }
            y += 14; G.Text(T("주소로 들어가기"), x, y, 17, K.Text, Al.Left, 700); y += 20; bool go = U.TextBox("addr", x, y, w - 132, 44, ref _addr, "예: 192.168.0.12", 60); if (U.Button("join", x + w - 122, y, 122, 44, "들어가기", 0, 15)) go = true;
            if (go && !busy) { Kit.Set("net.last", _addr); Join(_addr); }
            y += 60; if (_msg != null) G.TextFit(T(_msg), x, y, 14, w, busy ? K.Accent : K.Bad, Al.Left, 600); y += 26; G.Para(T("다른 집 · 다른 네트워크에 있는 사람과는 Tailscale 같은 VPN 으로 묶거나, 방을 만드는 쪽 공유기에서 TCP 47824 를 열어야 합니다. JustStack 은 중계 서버를 두지 않습니다."), x, y, w, 12.5f, K.Sub);

            // 오른쪽: 방 만들기 · 둘이서
            float cy = 100;
            if (_host == null)
            {
                if (U.Button("host", rx, cy, rw, 62, "방 만들기", 1, 20) && !busy) { _msg = null; _host = new NetHost(_nick, _c.Set); } cy += 74; G.Para(T("처음이면 Windows 가 방화벽 허용을 물을 수 있습니다. 허용해야 상대가 들어올 수 있습니다."), rx, cy, rw, 12.5f, K.Sub); cy += 48;
                if (U.Button("two", rx, cy, rw, 50, "한 PC 에서 둘이", 0, 16) && !busy) { var c = _c.Clone(); c = Store.Ready(c); A.Go(PlayScreen.Two(c, _from)); return; } cy += 60; G.Para(T(Input.PadOn ? "왼쪽은 내 키 설정, 오른쪽은 게임패드 또는 숫자판 (4 6 이동 · 5 천천히 · 0 바로 · 8 회전)." : "왼쪽은 내 키 설정, 오른쪽은 숫자판 (4 6 이동 · 5 천천히 · 0 바로 · 8 회전). 게임패드를 꽂으면 오른쪽이 씁니다."), rx, cy, rw, 12.5f, K.Sub); cy += 56;
            }
            else
            {
                G.Round(rx, cy, rw, 212, 16, K.Panel); G.Frame(rx, cy, rw, 212, 16, K.Accent, 2); G.Arc(rx + rw / 2, cy + 40, 16, 0.25f + 0.2f * (float)Math.Sin(_t * 3), K.Accent, 4); G.TextFit(T("상대를 기다리는 중…"), rx + rw / 2, cy + 78, 17, rw - 30, K.Text, Al.Center, 700); G.Text(T("내 주소"), rx + rw / 2, cy + 106, 12, K.Sub, Al.Center);
                if (_ips == null) _ips = NetHost.Addresses(); float iy = cy + 128; foreach (var ip in _ips) { G.TextFit(ip + (_host.Port == NetLink.Port ? "" : ":" + _host.Port), rx + rw / 2, iy, 17, rw - 30, K.Accent, Al.Center, 700); iy += 22; if (iy > cy + 190) break; }
                if (_host.Error != null) G.TextFit(_host.Error, rx + rw / 2, cy + 226, 12, rw, K.Bad, Al.Center); if (U.Button("stop", rx, cy + 238, rw, 42, "취소", 0, 14)) Close(); cy += 292;
            }
            G.Text(T("내 이름"), rx, cy, 13, K.Sub, Al.Left, 600); cy += 14; string nk = _nick; U.TextBox("nick", rx, cy, rw, 40, ref nk, "이름", 16); if (nk != _nick) { _nick = nk; if (nk.Trim().Length > 0) Kit.Set("nick", nk.Trim()); }
        }
        System.Collections.Generic.List<string> _ips;
        static IPEndPoint Parse(string s)
        {
            s = s.Trim(); int port = NetLink.Port, i = s.LastIndexOf(':'); if (i > 0 && s.IndexOf(':') == i) { if (!int.TryParse(s.Substring(i + 1), out port) || port < 1 || port > 65535) return null; s = s.Substring(0, i); } if (s.Length == 0) return null;
            if (IPAddress.TryParse(s, out var ip)) return new IPEndPoint(ip, port); try { foreach (var a in Dns.GetHostAddresses(s)) if (a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) return new IPEndPoint(a, port); } catch (Exception e) when (e is System.Net.Sockets.SocketException || e is ArgumentException) { } return null;
        }
    }
}
