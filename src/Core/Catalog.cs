// 상점 물건 · 도전과제 표(src/shop.tsv)와 코인 계산. 화면 · 저장과 무관 (Android 판 core/Catalog.kt 와 같음)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace StackNow.Core
{
    public sealed class Item
    {
        public string Id, Kind, Name, Desc; public int Price; public Dictionary<string, string> P = new Dictionary<string, string>();
        /// <summary>도전과제로만 열리는 물건이면 그 도전과제</summary>
        public string Need => Str("need"); public int Level => (int)Num("level", 0);
        public string Str(string k) => P.TryGetValue(k, out var v) ? v : null;
        public double Num(string k, double def) => P.TryGetValue(k, out var v) ? double.Parse(v, CultureInfo.InvariantCulture) : def;
        public double[] Nums(string k, params double[] def) => P.TryGetValue(k, out var v) ? v.Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray() : def;
        public int[] Hex(string k) => P.TryGetValue(k, out var v) ? v.Split(',').Select(x => int.Parse(x, NumberStyles.HexNumber)).ToArray() : null;
        /// <summary>박자 자리(0~15) 목록을 비트로</summary>
        public int Mask(string k, int def) { if (!P.TryGetValue(k, out var v)) return def; int m = 0; foreach (var x in v.Split(',')) m |= 1 << int.Parse(x); return m; }
    }
    public sealed class Ach { public string Id, Stat, Name, Desc, Group; public double Goal; public int Reward; }

    /// <summary>어울리는 물건 묶음: 가지지 않은 것의 값을 더해 4분의 1 깎음 (5 코인 단위)</summary>
    public sealed class ItemSet { public string Id, Name, Desc; public string[] Ids; public List<Item> Items => Ids.Select(Catalog.Get).Where(i => i != null).ToList(); public int Price(Func<Item, bool> owned) => Items.Where(i => !owned(i)).Sum(i => i.Price) * 3 / 20 * 5; }

    public static class Catalog
    {
        public const int StartCoins = 300, PuzzleCoins = 15, LessonCoins = 10; public static readonly string[] Kinds = { "block", "theme", "back", "frame", "bgm", "sfx", "ghost", "fx", "drop", "num", "title" };
        /// <summary>화면 모습을 정하는 종류 (Skin 이 하나로 합침)</summary>
        public static readonly string[] Look = { "theme", "block", "ghost", "fx", "frame", "drop", "num", "back" };
        public static readonly List<Item> Items = new List<Item>(); public static readonly List<Ach> Achs = new List<Ach>(); public static readonly List<ItemSet> Sets = new List<ItemSet>();
        public static void Load(string text)
        {
            Items.Clear(); Achs.Clear(); Sets.Clear();
            foreach (var raw in text.Split('\n'))
            {
                var l = raw.TrimEnd('\r'); if (l.Length == 0 || l[0] == '#') continue; var f = l.Split('\t');
                if (f[0] == "ach") { Achs.Add(new Ach { Id = f[1], Stat = f[2], Goal = double.Parse(f[3], CultureInfo.InvariantCulture), Reward = int.Parse(f[4]), Name = f[5], Desc = f[6], Group = f[7] }); continue; }
                if (f[0] == "set") { Sets.Add(new ItemSet { Id = f[1], Name = f[2], Desc = f[3], Ids = f[4].Split(',') }); continue; }
                if (f[0] != "item" || f[2] == "pad") continue;   // pad = 화면 단추 (Android 에만). 모르는 줄은 건너뜀
                var it = new Item { Id = f[1], Kind = f[2], Price = int.Parse(f[3]), Name = f[4], Desc = f[5] }; if (f.Length > 6) foreach (var p in f[6].Split(';')) { int e = p.IndexOf('='); if (e > 0) it.P[p.Substring(0, e)] = p.Substring(e + 1); }
                Items.Add(it);
            }
        }
        public static Item Get(string id) => Items.Find(i => i.Id == id); public static Ach GetAch(string id) => Achs.Find(a => a.Id == id);
        public static List<Item> Of(string kind) => Items.FindAll(i => i.Kind == kind);
        // 레벨: 통계에서 바로 계산해서 예전 기록도 그대로 쳐 줌
        public static double Xp(Func<string, double> stat) => stat("plays") * 20 + stat("lines") * 5 + stat("melted") + stat("echoes") * 10 + stat("wins") * 30 + stat("uwins") * 50 + stat("puzzle") * 40 + stat("lesson") * 30;
        /// <summary>레벨 n 이 되는 데 드는 경험치 (한 단계마다 150, 210, 270 …)</summary>
        public static double XpAt(int level) => (level - 1) * 150.0 + (level - 1) * (level - 2) / 2.0 * 60;
        public static int LevelOf(double xp) { int l = 1; while (l < 999 && XpAt(l + 1) <= xp) l++; return l; }
        /// <summary>레벨이 될 때 받는 코인. 다섯 단계마다 큰 보상</summary>
        public static int LevelCoins(int level) => level % 5 == 0 ? 150 : 40;
        /// <summary>한 판으로 버는 코인: 지운 줄 + 녹인 칸 12개마다 1 + 울림 2 + 말끔히 15 + 이기면 20 (최대 400)</summary>
        public static int Coins(Game g, bool win) => Math.Min(400, g.HalfLines / 2 + g.Dissolved / 12 + g.Echoes * 2 + g.Cleans * 15 + (win ? 20 : 0));
    }
}
