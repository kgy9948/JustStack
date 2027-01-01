// 오늘의 판 · 도전장: 날짜나 짧은 글만으로 모두가 같은 판을 둠. 아무것도 서버에 보내지 않음
using System;
using System.Linq;
using NowKit;
using StackNow.Core;

namespace StackNow
{
    /// <summary>클립보드. 시험에서는 사용자의 것을 건드리지 않게 바꿔 끼움</summary>
    public static class Clip
    {
        public static Func<string> Read = () => { try { return System.Windows.Forms.Clipboard.GetText(); } catch (System.Runtime.InteropServices.ExternalException) { return null; } };
        public static Func<string, bool> Write = t => { try { System.Windows.Forms.Clipboard.SetText(t); return true; } catch (System.Runtime.InteropServices.ExternalException) { return false; } };
    }

    public sealed class DailyScreen : Screen
    {
        int _day = Daily.Day(DateTime.Now), _seen = Daily.Day(DateTime.Now); Ticket _t; string _msg;
        public override void Enter() { U.ResetFocus("start"); int d = Daily.Day(DateTime.Now); if (d != _seen) _day = _seen = d; }
        public void Paste(string text) { _t = Ticket.Read(text); _msg = _t == null ? "복사해 둔 글에서 도전장(JS1-…)을 찾지 못했습니다" : null; if (_t == null) A.Audio.Play(Snd.Deny); }
        static string Detail(Config c) { string g = c.Mode == Mode.Sprint ? I18n.F("{0}줄", c.Goal) : c.Mode == Mode.Timed ? I18n.F("{0}초", c.Seconds) : "", v = Menu.VariantText(c); return string.Join(" · ", new[] { g, v }.Where(s => s.Length > 0)); }

        public override void Draw(float dt)
        {
            Title("오늘의 판", "날짜마다 하나. 어느 기기에서나 같은 규칙, 같은 조각 차례입니다"); float x = 56, w = Math.Min(620, W * 0.54f), y = 104; var c = Daily.For(_day); var date = Daily.Date(_day); int today = Daily.Day(DateTime.Now);
            G.Round(x, y, w, 226, 16, K.Panel); G.Frame(x, y, w, 226, 16, _day == today ? K.Accent : K.Edge, _day == today ? 2 : 1); G.Text((_day == today ? T("오늘") + " · " : "") + Nice(date, true), x + 24, y + 28, 14, K.Accent, Al.Left, 700); G.TextFit(Menu.Title(c), x + 24, y + 60, 25, w - 48, K.Text, Al.Left, 800);
            string d = Detail(c); G.TextFit(d.Length > 0 ? d : T("기본 규칙"), x + 24, y + 90, 14, w - 48, K.Sub); if (U.Button("start", x + 24, y + 112, 200, 54, _day == today ? "시작" : "이 날의 판 시작", 1, 18)) { A.Go(PlayScreen.Day(_day, this)); return; }
            bool rv = Opt.Rival; if (U.Toggle("rival", x + 240, y + 120, w - 262, "내 최고 기록과 나란히", null, ref rv)) { Kit.Set("rival", rv); Opt.Cache(); }
            var r = Store.Day(_day, false); var a = Store.Day(_day, true); string s = r == null && a == null ? T("아직 하지 않았습니다") : ""; if (r != null) s = Line(c, r); if (a != null) s += (s.Length > 0 ? "   |   " : "") + T("어시스트") + "  " + Line(c, a); G.TextFit(s, x + 24, y + 196, 14, w - 48, r == null && a == null ? K.Sub : K.Text, Al.Left, 600);
            // 지난 날
            y += 252; G.Text(T("지난 날"), x, y, 16, K.Text, Al.Left, 700); G.Text(T("지난 날의 판도 언제든 할 수 있습니다"), x + w, y, 12, K.Sub, Al.Right); y += 18; float y1 = U.ScrollBegin("days", x, y, w + 8, H - y - 20, 14 * 50 + 8) + 4; var t0 = Daily.Date(today);
            for (int i = 0; i < 14; i++)
            {
                int day = Daily.Day(t0.AddDays(-i)); var q = Daily.For(day); var b = Store.DayBest(day, false); var ab = Store.DayBest(day, true); var u = b ?? ab; if (U.Card("d" + i, x, y1, w, 44, out _, day == _day)) _day = day; G.Text(Nice(t0.AddDays(-i), false), x + 18, y1 + 22, 14.5f, K.Text, Al.Left, 700); string dt2 = Detail(q); G.TextFit(Menu.Title(q) + (dt2.Length > 0 ? " · " + dt2 : ""), x + 96, y1 + 22, 13.5f, w - 262, K.Sub);
                if (u != null) { G.Text(Store.Show(q.Mode, u.Value), x + w - 44, y1 + 22, 15, K.Accent, Al.Right, 700); G.Text("✓", x + w - 22, y1 + 22, 15, K.Good, Al.Center, 800); } else G.Text("–", x + w - 22, y1 + 22, 14, K.Sub, Al.Center); y1 += 50;
            }
            U.ScrollEnd();
            // 도전장
            float rx = x + w + 48, rw = W - rx - 56, ry = 104; G.Text(T("도전장"), rx, ry + 10, 19, K.Text, Al.Left, 800); ry += 30; ry += G.Para(T("한 판을 마치고 결과 화면에서 '도전장'을 누르면 그 판의 규칙 · 조각 차례 · 내 기록이 짧은 글로 복사됩니다. 친구에게 보내면 똑같은 판으로 겨룹니다."), rx, ry, rw, 13.5f, K.Sub) + 14;
            if (U.Button("paste", rx, ry, rw, 48, "복사해 둔 도전장 열기", 0, 15)) Paste(Clip.Read()); ry += 60;
            if (_msg != null) ry += G.Para(T(_msg), rx, ry, rw, 13.5f, K.Bad, Al.Left, 600) + 10;
            if (_t != null)
            {
                var q = _t.Cfg; G.Round(rx, ry, rw, 190, 16, K.Panel); G.Frame(rx, ry, rw, 190, 16, K.Accent, 2); G.TextFit(Menu.Title(q), rx + 20, ry + 30, 19, rw - 40, K.Text, Al.Left, 800); string e = Detail(q); G.TextFit(e.Length > 0 ? e : T("기본 규칙"), rx + 20, ry + 56, 13, rw - 40, K.Sub);
                G.TextFit(I18n.F("이길 기록 {0}", Store.Show(q.Mode, _t.Value)), rx + 20, ry + 88, 18, rw - 40, K.Accent, Al.Left, 800); if (U.Button("dare", rx + 20, ry + 116, rw - 40, 54, "도전 시작", 1, 17)) { A.Go(PlayScreen.Dare(_t, this)); return; } ry += 202; if (q.Touch) G.Para(T("폰에서 손끝을 쓸 수 있게 둔 판입니다. PC 에는 손끝이 없습니다."), rx, ry, rw, 12.5f, K.Sub);
            }
        }
        public static string Nice(DateTime d, bool year) => I18n.En ? d.ToString(year ? "MMM d, yyyy" : "MMM d", System.Globalization.CultureInfo.InvariantCulture) : d.ToString(year ? "yyyy년 M월 d일" : "M월 d일", System.Globalization.CultureInfo.InvariantCulture);
        static string Line(Config c, Store.DayRec r) => (r.Best != null ? T("최고") + " " + Store.Show(c.Mode, r.Best.Value) + "  ·  " : "") + (r.First >= 0 ? T("첫 판") + " " + Store.Show(c.Mode, r.First) + "  ·  " : "") + I18n.F("{0}번 했음", r.Tries);
        public override void Back() => A.Go(new HomeScreen());
    }
}
