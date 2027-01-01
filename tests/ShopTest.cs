// 상점 표 시험: 값이 모두 읽히는지 · 색이 잘 보이는지 · 코인 계산
using System;
using System.IO;
using System.Linq;
using StackNow.Core;

namespace StackNow.Tests
{
    static partial class Program
    {
        static double Lum(int c) { double F(int v) { double s = v / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); } return 0.2126 * F(c >> 16 & 255) + 0.7152 * F(c >> 8 & 255) + 0.0722 * F(c & 255); }
        static double Con(int a, int b) { double x = Lum(a), y = Lum(b); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }
        /// <summary>블록이 판에서 보이는 정도: 실제로 그려지는 모습으로 (네온 · 또렷한 세 색은 테두리가, 밤하늘은 어둡게 섞은 바탕과 밝은 테두리가 보임)</summary>
        static double Seen(Item b, string d, int v, int board)
        {
            int st = (int)b.Num("style", 0); int Mix(int x, int y, double t) { int F(int s) { int p = x >> s & 255, q = y >> s & 255; return (int)(p + (q - p) * t) << s; } return F(16) | F(8) | F(0); }
            if (st == 16) return Math.Max(Con(v, board), d == "light" ? Con(0x1A1A1A, board) : 0); if (st == 13) return Math.Max(Con(Mix(0x10142A, v, 0.36), board), Con(Mix(v, 0xFFFFFF, 0.25), board)); return Con(v, board);
        }
        static void ShopTest()
        {
            Eq(Catalog.Items.Count, File.ReadAllLines("src/shop.tsv").Count(l => l.StartsWith("item\t") && l.Split('\t')[2] != "pad"), "표의 모든 물건"); foreach (var s in Catalog.Sets) { var l = s.Items; Check(l.Count >= 4 && l.All(i => i.Price > 0) && l.Select(i => i.Kind).Distinct().Count() == l.Count, s.Id + " 묶음"); Eq(s.Price(i => true), 0, s.Id + " 다 가졌으면 0"); int full = l.Sum(i => i.Price); Check(s.Price(i => false) <= full * 3 / 4 && s.Price(i => false) > full * 0.7, s.Id + " 값"); }
            Check(Catalog.Items.Select(i => i.Id).Concat(Catalog.Achs.Select(a => a.Id)).GroupBy(x => x).All(g => g.Count() == 1), "이름표가 겹치지 않음");
            var stats = "plays lines melted echoes echo streak skills tucks cleans foe uwins orders daily lesson puzzle owned gifts achs level hours modes score survive pieces wins plays.Sprint plays.Timed plays.Four plays.Survive".Split(' ');
            foreach (var k in Catalog.Kinds) { var l = Catalog.Of(k); Check(l.Count >= 6, k + " 개수"); Eq(l[0].Price, 0, k + " 첫 물건은 무료"); }
            foreach (var a in Catalog.Achs) { Check(stats.Contains(a.Stat), a.Id + " 통계 " + a.Stat); Check(a.Goal > 0 && a.Reward > 0, a.Id + " 값"); }
            Check(Catalog.Achs.Where(a => a.Stat == "puzzle").All(a => a.Goal <= PuzzleList.All.Length) && Catalog.Achs.Where(a => a.Stat == "lesson").All(a => a.Goal <= Lesson.All.Length), "퍼즐 · 배우기 목표가 있는 만큼");
            var gr = new[] { "플레이", "실력", "모드", "수집" }; Check(Catalog.Achs.All(a => gr.Contains(a.Group)) && gr.All(g => Catalog.Achs.Count(a => a.Group == g) >= 5), "도전과제 묶음"); Check(Catalog.Achs.Where(a => a.Stat == "owned").All(a => a.Goal <= Catalog.Items.Count(i => i.Price > 0)) && Catalog.Achs.Where(a => a.Stat == "gifts").All(a => a.Goal <= Catalog.Items.Count(i => i.Price < 0)) && Catalog.Achs.Where(a => a.Stat == "achs").All(a => a.Goal < Catalog.Achs.Count), "수집 목표가 있는 만큼");
            for (int l = 1; l < 60; l++) { Eq(Catalog.LevelOf(Catalog.XpAt(l)), l, "레벨 " + l); if (l > 1) Eq(Catalog.LevelOf(Catalog.XpAt(l) - 1), l - 1, "레벨 직전 " + l); }
            foreach (var i in Catalog.Items)
            {
                Check(i.Price >= 0 ? i.Need == null && i.Level == 0 : i.Level > 0 || Catalog.GetAch(i.Need) != null, i.Id + " 여는 방법");
                if (i.Kind == "bgm") { Check(i.Nums("scale", 1, 2, 3, 4, 5).Length is int sn && (sn == 5 || sn == 7), i.Id + " 음계"); foreach (var m in new[] { "kick", "snare", "hat", "arpmask", "lowmask" }) Check(i.Mask(m, 0) >> 16 == 0, i.Id + " " + m); }
                foreach (var d in new[] { "dark", "light" })
                {
                    var c = i.Hex(d); if (c == null) continue; Eq(c.Length, i.Kind == "theme" ? 10 : 3, i.Id + " 색 수"); if (i.Kind != "theme") continue; string n = i.Id + " " + d;
                    foreach (int bg in new[] { 0, 1, 2 }) { Check(Con(c[4], c[bg]) >= 7, n + " 글 " + bg); Check(Con(c[5], c[bg]) >= 4.4, $"{n} 흐린 글 {bg} {Con(c[5], c[bg]):0.0}"); }
                    Check(Con(c[7], c[6]) >= 4.5, $"{n} 단추 글 {Con(c[7], c[6]):0.0}"); Check(Con(c[6], c[1]) >= 4, $"{n} 강조 {Con(c[6], c[1]):0.0}");
                    foreach (var b in Catalog.Of("block")) { var q = b.Hex(d); if (q != null) foreach (int v in q) Check(Seen(b, d, v, c[8]) >= 2, $"{b.Id} 이 {n} 판에서 {Seen(b, d, v, c[8]):0.0}"); }
                }
            }
            var g = new Game(new Config()); g.HalfLines = 20; g.Dissolved = 25; g.Echoes = 3; g.Cleans = 1; Eq(Catalog.Coins(g, true), 10 + 2 + 6 + 15 + 20, "코인"); g.HalfLines = 9999; Eq(Catalog.Coins(g, false), 400, "코인 최대");
            foreach (int lv in new[] { 2, 4 }) { var c = Config.For(Mode.Endless); c.Seed = 9; var s = new Session(c) { Recording = false }; var b = new Bot(lv, 1); while (!s.Ended && s.Me.Tick < 240 * 180) { b.Step(s.Me); s.Step(); s.Me.Events.Clear(); } Console.WriteLine($"  봇 {lv}단계 {s.Me.Tick / 240}초: {s.Me.Score}점, {s.Me.HalfLines / 2}줄, 코인 {Catalog.Coins(s.Me, false)}, 최고 울림 {s.Me.BestEcho}, 이어 지우기 {s.Me.BestStreak}, 녹인 칸 {s.Me.Dissolved}"); }
        }
    }
}
