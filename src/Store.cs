// 기록 · 통계 · 다시 보기 파일 · 게임 설정 값
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NowKit;
using StackNow.Core;

namespace StackNow
{
    public static class Opt
    {
        // 속도는 소수점까지: 반복 시작 = ms, 이동 · 천천히 내리기 = 1초에 몇 칸 (0 = 즉시)
        public const double DefDas = 130, DefMove = 40, DefSoft = 40, MaxSpeed = 150;
        public static double Das => Kit.GetNum("das", DefDas); public static double Move => Kit.GetNum("mv", DefMove); public static double Soft => Kit.GetNum("sdf", DefSoft);
        /// <summary>1.1 까지의 '반복 간격(ms)' 을 속도로 바꿔 이어 씀</summary>
        public static void Migrate() { foreach (var p in new[] { new[] { "arr", "mv" }, new[] { "soft", "sdf" } }) { double ms = Kit.GetNum(p[0], -1); if (ms < 0) continue; if (Kit.GetNum(p[1], -1) < 0) Kit.Set(p[1], ms == 0 ? 0 : Math.Min(MaxSpeed, Math.Round(1000 / ms, 1))); Kit.Set(p[0], null); } }
        public static int Hund(double v) => (int)Math.Round(v * 100);
        public static void Speeds(Config c) { c.Das100 = Hund(Das); c.Move100 = Hund(Move); c.Soft100 = Hund(Soft); }
        public static float Shake => (float)Kit.GetNum("shake", 60) / 100; public static bool Assist => Kit.GetBool("assist", false); public static int AssistCount => (int)Math.Max(0, Math.Min(5, Kit.GetNum("assist.n", 3))); public static bool Calm => Kit.GetBool("calm", false); public static bool Patterns => Kit.GetBool("patterns", false);
        public static bool Ghost => Kit.GetBool("ghost", true); public static bool Smooth => Kit.GetBool("smooth", true); public static bool AutoPause => Kit.GetBool("autopause", true); public static bool Fps => Kit.GetBool("fps", false);
        public static float Sfx => (float)Kit.GetNum("sfx", 80) / 100; public static float Music => (float)Kit.GetNum("music", 45) / 100; public static int Previews => (int)Kit.GetNum("previews", 5);
        /// <summary>자주 읽는 값은 게임 중에 설정 파일을 다시 보지 않게 한 번만 읽어 둠</summary>
        public static bool cGhost = true, cSmooth = true, cCalm, cPatterns; public static float cShake = 0.6f; public static bool cAssist; public static int cAssistN = 3; public static bool cGuard = true, cRival; public static bool Rival => Kit.GetBool("rival", false);
        public static void Cache() { cGhost = Ghost; cSmooth = Smooth; cCalm = Calm; cPatterns = Patterns; cShake = Calm ? 0 : Shake; cAssist = Assist; cAssistN = AssistCount; cGuard = Kit.GetBool("guard", true); cRival = Rival; }
    }

    public sealed class Rec { public double Value; public long Score; public int Lines, Ticks; public DateTime When; public string Replay; }

    public static class Store
    {
        static Dictionary<string, object> _d; static string PathOf => Path.Combine(Kit.DataDir, "records.json"); public static string ReplayDir => Path.Combine(Kit.DataDir, "replays");
        static Dictionary<string, object> D
        {
            get
            {
                if (_d != null) return _d;
                try { _d = File.Exists(PathOf) ? MiniJson.Obj(MiniJson.Parse(File.ReadAllText(PathOf, Encoding.UTF8))) : null; } catch (Exception e) { Kit.Log("기록 읽기 실패: " + e.Message); try { File.Copy(PathOf, PathOf + ".bad", true); } catch { } }
                return _d ?? (_d = new Dictionary<string, object>());
            }
        }
        static Dictionary<string, object> Sub(string k) { if (!D.TryGetValue(k, out var o) || !(o is Dictionary<string, object> m)) D[k] = m = new Dictionary<string, object>(); return m; }
        static void Save() { try { Directory.CreateDirectory(Kit.DataDir); string t = PathOf + ".tmp"; File.WriteAllText(t, MiniJson.Write(D), new UTF8Encoding(false)); if (File.Exists(PathOf)) File.Replace(t, PathOf, null); else File.Move(t, PathOf); } catch (Exception e) { Kit.Log("기록 저장 실패: " + e.Message); } }

        /// <summary>작을수록 좋은 기록인가 (시간 재기)</summary>
        public static bool LowerBetter(Mode m) => m == Mode.Sprint || m == Mode.Versus;
        public static double ValueOf(Session s) { switch (s.Cfg.Mode) { case Mode.Sprint: case Mode.Survive: case Mode.Versus: return s.Me.Tick; case Mode.Four: return s.Me.BestStreak; default: return s.Me.Score; } }
        /// <summary>기록으로 칠 수 있는 판인가 (끝까지 했을 때만 치는 모드)</summary>
        public static bool Counts(Session s) { var m = s.Cfg.Mode; if (m == Mode.Sprint) return s.Me.Phase == Phase.Done; if (m == Mode.Versus) return s.Winner == 1 && s.Cfg.Foe > 0; if (m == Mode.Four) return s.Cfg.Challenge && s.Me.BestStreak > 0; return ((s.Cfg.Endless || m == Mode.Orders) && s.Me.Score > 0) || m == Mode.Survive || (m == Mode.Timed && s.Me.Score > 0); }
        public static string Show(Mode m, double v) => LowerBetter(m) || m == Mode.Survive ? Time((int)v) : m == Mode.Four ? I18n.F("{0}번", (int)v) : v.ToString("#,0");
        public static string Time(int ticks) { double s = ticks / (double)Spec.TicksPerSec; return (int)(s / 60) + ":" + (s % 60).ToString("00.00", System.Globalization.CultureInfo.InvariantCulture); }

        public static List<Rec> Top(string key)
        {
            var l = new List<Rec>(); if (!(Sub("best").TryGetValue(key, out var o) && o is List<object> a)) return l;
            foreach (var x in a) l.Add(new Rec { Value = MiniJson.Num(x, 0, "v"), Score = (long)MiniJson.Num(x, 0, "s"), Lines = (int)MiniJson.Num(x, 0, "l"), Ticks = (int)MiniJson.Num(x, 0, "t"), When = DateTime.TryParse(MiniJson.Str(x, "w"), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var w) ? w : DateTime.MinValue, Replay = MiniJson.Str(x, "r") });
            return l;
        }
        public static IEnumerable<string> Keys => Sub("best").Keys;
        public static Rec Best(string key) => Top(key).FirstOrDefault();

        /// <summary>판이 끝남: 통계를 더하고, 다시 보기를 남기고, 다섯 손가락 안이면 기록에. 돌려주는 값 = 순위 (0 = 순위 밖)</summary>
        public static int Finish(Session s, out string file, int day = 0, bool own = true)
        {
            file = null; var g = s.Me; var t = Sub("total"); void Add(string k, double v) { t[k] = (t.TryGetValue(k, out var o) && o is double d ? d : 0) + v; } void Max(string k, double v) { t[k] = Math.Max(t.TryGetValue(k, out var o) && o is double d ? d : 0, v); }
            Add("plays", 1); Add("plays." + s.Cfg.Mode, 1); Add("ticks", g.Tick); Add("pieces", g.Pieces); Add("lines", g.HalfLines / 2.0); Add("melted", g.Dissolved); Add("echoes", g.Echoes); Add("skills", g.Skills); Add("tucks", g.Tucks); Add("cleans", g.Cleans); if (g.Orders != null) Add("orders", g.Orders.Done); Max("streak", g.BestStreak); Max("echo", g.BestEcho); if (s.Winner == 1 && s.Cfg.Foe > 0) Max("foe", s.Cfg.Foe); if (s.Cfg.Mode == Mode.Versus) { if (s.Cfg.Foe == 0) Add(s.Winner == 1 ? "uwins" : s.Winner == 2 ? "uloss" : "udraw", 1); else if (s.Winner == 1) Add("wins", 1); }
            int rank = 0;
            try
            {
                Directory.CreateDirectory(ReplayDir); file = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".snr"; Replay.From(s).Save(Path.Combine(ReplayDir, file));
            }
            catch (Exception e) { Kit.Log("다시 보기 저장 실패: " + e.Message); file = null; }
            if (day > 0) rank = FinishDay(s, day, file, Add);
            else if (own && Counts(s))
            {
                string key = s.Cfg.Key(); var l = Top(key); double v = ValueOf(s); bool low = LowerBetter(s.Cfg.Mode); int at = l.FindIndex(r => low ? v < r.Value : v > r.Value); if (at < 0) at = l.Count;
                if (at < 5)
                {
                    l.Insert(at, new Rec { Value = v, Score = g.Score, Lines = g.Lines, Ticks = g.Tick, When = DateTime.Now, Replay = file }); rank = at + 1;
                    Sub("best")[key] = l.Take(5).Select(r => (object)MiniJson.O("v", r.Value, "s", (double)r.Score, "l", (double)r.Lines, "t", (double)r.Ticks, "w", r.When.ToString("s"), "r", r.Replay)).ToList();
                }
            }
            LastCoins = Catalog.Coins(g, s.Winner == 1); Coins += LastCoins; CheckAch(); Prune(); Save(); return rank;
        }
        // ═══════════ 오늘의 판: 날마다 처음 한 값 · 가장 좋은 값 · 몇 번 했는지 ═══════════
        public sealed class DayRec { public double First; public Rec Best; public int Tries; }
        public static DayRec Day(int day, bool assist) { if (!Sub("daily").TryGetValue(day + (assist ? "a" : ""), out var o)) return null; var r = new DayRec { First = MiniJson.Num(o, -1, "f"), Tries = (int)Math.Max(1, Math.Min(99999, MiniJson.Num(o, 1, "n"))) }; double v = MiniJson.Num(o, -1, "v"); if (v >= 0) r.Best = new Rec { Value = v, Replay = MiniJson.Str(o, "r") }; return r; }
        public static Rec DayBest(int day, bool assist) => Day(day, assist)?.Best;
        static int FinishDay(Session s, int day, string file, Action<string, double> add)
        {
            var d = Sub("daily"); string k = day + (s.Cfg.Assist ? "a" : ""); var was = Day(day, s.Cfg.Assist); bool counts = Counts(s), low = LowerBetter(s.Cfg.Mode); double v = ValueOf(s); bool best = counts && (was?.Best == null || (low ? v < was.Best.Value : v > was.Best.Value));
            if (counts && Day(day, false)?.Best == null && Day(day, true)?.Best == null) add("daily", 1);
            d[k] = MiniJson.O("f", was != null ? was.First : counts ? v : -1, "n", (double)((was?.Tries ?? 0) + 1), "v", best ? v : was?.Best?.Value ?? -1, "r", best ? file : was?.Best?.Replay); return best ? 1 : 0;
        }
        /// <summary>다시 보기: 기록에 걸린 것은 남기고, 나머지는 최근 40개만</summary>
        static void Prune()
        {
            try { var keep = new HashSet<string>(Keys.SelectMany(Top).Select(r => r.Replay).Concat(Sub("daily").Values.Select(v => MiniJson.Str(v, "r"))).Where(r => r != null)); foreach (var f in Directory.GetFiles(ReplayDir, "*.snr").Where(f => !keep.Contains(Path.GetFileName(f))).OrderByDescending(f => f).Skip(40)) File.Delete(f); } catch (Exception e) { Kit.Log("다시 보기 정리 실패: " + e.Message); }
        }
        public static double Total(string k) => Sub("total").TryGetValue(k, out var o) && o is double d ? d : 0;
        public static bool Done(string kind, int i) => Sub(kind).ContainsKey(i.ToString()); public static int DoneCount(string kind) => Sub(kind).Count; public static int PuzzlesDone(SetKind f) => Enumerable.Range(0, PuzzleList.All.Length).Count(i => PuzzleList.All[i].Set == f && Done("puzzle", i));
        public static void MarkDone(string kind, int i) { Sub(kind)[i.ToString()] = true; var paid = Sub("paid"); if (!paid.ContainsKey(kind + i)) { paid[kind + i] = true; Coins += kind == "puzzle" ? Catalog.PuzzleCoins : Catalog.LessonCoins; } CheckAch(); Save(); }
        /// <summary>기록만 지움: 코인 · 산 물건 · 달성한 도전과제는 남김</summary>
        public static void Wipe() { foreach (var kind in new[] { "puzzle", "lesson" }) foreach (var k in Ever(kind).ToList()) Sub("paid")[k] = true; Sub("shop")["xp"] = Catalog.Xp(k => k == "puzzle" || k == "lesson" ? 0 : Stat(k)) + Math.Max(0, MiniJson.Num(Sub("shop"), 0, "xp")); var n = new Dictionary<string, object>(); foreach (var k in new[] { "shop", "owned", "ach", "paid" }) n[k] = Sub(k); _d = n; Save(); try { foreach (var f in Directory.GetFiles(ReplayDir, "*.snr")) File.Delete(f); } catch { } }

        // ═══════════ 상점 · 도전과제 ═══════════
        public static int LastCoins;
        public static int Coins { get { double v = MiniJson.Num(Sub("shop"), Catalog.StartCoins, "coins"); return v >= 0 && v <= 9999999 ? (int)v : v > 0 ? 9999999 : 0; } private set => Sub("shop")["coins"] = (double)value; }
        public static bool Owned(Item i) => i.Price == 0 || (i.Price > 0 ? Sub("owned").ContainsKey(i.Id) : i.Need != null ? AchDone(i.Need) : PaidLevel >= i.Level);
        public static bool Buy(Item i) { if (i.Price <= 0 || Owned(i) || Coins < i.Price) return false; Coins -= i.Price; Sub("owned")[i.Id] = DateTime.Now.ToString("s"); CheckAch(); Save(); return true; }
        /// <summary>묶음 사기: 가지지 않은 것만 깎은 값으로</summary>
        public static bool Buy(ItemSet b) { var l = b.Items.FindAll(i => !Owned(i)); int p = b.Price(Owned); if (l.Count == 0 || l.Exists(i => i.Price <= 0) || Coins < p) return false; Coins -= p; foreach (var i in l) Sub("owned")[i.Id] = DateTime.Now.ToString("s"); CheckAch(); Save(); return true; }
        public static bool AchDone(string id) => Sub("ach").ContainsKey(id); public static int AchCount => Catalog.Achs.Count(a => AchDone(a.Id));
        public static double Stat(string k)
        {
            switch (k)
            {
                case "puzzle": case "lesson": return DoneCount(k); case "owned": return Catalog.Items.Count(i => i.Price > 0 && Owned(i)); case "gifts": return Catalog.Items.Count(i => i.Price < 0 && Owned(i)); case "achs": return AchCount; case "level": return PaidLevel; case "hours": return Total("ticks") / 240 / 3600;
                case "modes": return Menu.Modes.Count(m => Total("plays." + m) > 0); case "score": return Keys.SelectMany(Top).Select(r => (double)r.Score).DefaultIfEmpty(0).Max(); case "survive": return Keys.Where(q => q.StartsWith("Survive")).SelectMany(Top).Select(r => r.Value / 240).DefaultIfEmpty(0).Max(); default: return Total(k);
            }
        }
        /// <summary>경험치: 지금 통계 + 기록을 지우기 전에 모은 것</summary>
        public static double Xp => Catalog.Xp(k => k == "puzzle" || k == "lesson" ? Ever(k).Count() : Stat(k)) + Math.Max(0, MiniJson.Num(Sub("shop"), 0, "xp"));
        /// <summary>기록을 지운 것까지 쳐서 한 번이라도 해낸 퍼즐 · 배우기 (다시 풀어도 경험치를 또 주지 않음)</summary>
        static IEnumerable<string> Ever(string kind) => Sub("paid").Keys.Where(k => k.StartsWith(kind)).Union(Sub(kind).Keys.Select(k => kind + k));
        /// <summary>보상까지 받은 레벨 (내려가지 않음)</summary>
        public static int PaidLevel => (int)Math.Max(1, Math.Min(999, MiniJson.Num(Sub("shop"), 1, "level")));
        /// <summary>새로 달성한 도전과제: 코인을 주고 알림에 올림 (예전 기록으로 이미 채운 것도)</summary>
        public static readonly Queue<Ach> News = new Queue<Ach>();
        static bool CheckAch() { bool all = false; for (int i = 0; i < 8 && CheckOnce(); i++) all = true; return all; }   // 보상으로 다른 것이 또 채워질 수 있어 되풀이
        static bool CheckOnce() { bool any = false; int lv = Catalog.LevelOf(Xp), was = PaidLevel; if (lv > was) { int sum = 0; for (int l = was + 1; l <= lv; l++) sum += Catalog.LevelCoins(l); Coins += sum; Sub("shop")["level"] = (double)lv; News.Enqueue(new Ach { Name = I18n.F("레벨 {0}", lv), Reward = sum }); any = true; } foreach (var a in Catalog.Achs) if (!AchDone(a.Id) && Stat(a.Stat) >= a.Goal) { Sub("ach")[a.Id] = DateTime.Now.ToString("s"); Coins += a.Reward; News.Enqueue(a); any = true; } return any; }
        public static void CheckNow() { if (CheckAch()) Save(); }

        // 모드마다 마지막에 고른 규칙
        public static Config LoadCfg(Mode m, SetKind fam)
        {
            var c = Config.For(m); c.Set = fam; string s = Kit.Get(CfgKey(m, fam)); if (s.Length == 0) return c;
            foreach (var p in s.Split(';')) { var kv = p.Split('='); if (kv.Length != 2 || !int.TryParse(kv[1], out int v)) continue; switch (kv[0]) { case "w": if (m != Mode.Four && (v == 8 || v == 12 || v == 16)) c.Width = v; break; case "g": c.GrainOn = v == 1; break; case "r": c.Rift = v == 1; break; case "m": c.Mirror = v == 1; break; case "f": c.Fade = v == 1; break; case "o": c.Flow = v == 1; break; case "h": c.NoHold = v == 1; break; case "v": if (v >= 0 && v <= 4) c.Gravity = (GravityKind)v; break; case "s": if (fam == SetKind.Four && v == (int)SetKind.Zig) c.Set = SetKind.Zig; break; case "n": c.Goal = Math.Max(1, v); break; case "t": c.Seconds = Math.Max(10, v); break; case "e": c.Foe = Math.Max(0, Math.Min(5, v)); break; case "c": c.Challenge = v == 1; break; } }
            return c;
        }
        static string CfgKey(Mode m, SetKind s) { s = Menu.FamOf(s); return "mode." + m + (s == SetKind.Full ? "" : "." + s); }
        public static void SaveCfg(Config c) { int B(bool b) => b ? 1 : 0; Kit.Set(CfgKey(c.Mode, c.Set), $"w={c.Width};g={B(c.GrainOn)};r={B(c.Rift)};m={B(c.Mirror)};f={B(c.Fade)};o={B(c.Flow)};h={B(c.NoHold)};v={(int)c.Gravity};s={(int)c.Set};n={c.Goal};t={c.Seconds};e={c.Foe};c={B(c.Challenge)}"); }
        /// <summary>조작 느낌 · 미리 보기 · 씨앗을 넣어 시작할 준비</summary>
        public static Config Ready(Config c) { c = c.Clone(); c.Assist = false; Opt.Speeds(c); c.Previews = Opt.Previews; c.Seed = (ulong)DateTime.Now.Ticks ^ (ulong)Guid.NewGuid().GetHashCode() << 20; return c; }
    }
}
