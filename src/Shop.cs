// 상점 · 도전과제: 고른 것 적용 · 두 화면 · 달성 알림. 코인은 게임에서만 벌고 돈으로 살 수 없음
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NowKit;
using StackNow.Core;
using C4 = SharpDX.Mathematics.Interop.RawColor4;

namespace StackNow
{
    public static class Shop
    {
        static readonly Dictionary<string, Bgm> _songs = new Dictionary<string, Bgm>(); static readonly Dictionary<string, SfxPack> _packs = new Dictionary<string, SfxPack>();
        public static void Init() { if (Catalog.Items.Count > 0) return; using (var r = new StreamReader(typeof(Shop).Assembly.GetManifestResourceStream("shop.tsv"), System.Text.Encoding.UTF8)) Catalog.Load(r.ReadToEnd()); }
        /// <summary>지금 쓰는 것. 가지지 않은 것이 적혀 있으면 처음 것</summary>
        public static Item Use(string kind) { var i = Catalog.Get(Kit.Get("use." + kind)); return i != null && i.Kind == kind && Store.Owned(i) ? i : First(kind); } static Item First(string kind) => Catalog.Items.Find(i => i.Kind == kind);
        public static void Equip(Item i) { if (!Store.Owned(i)) return; Kit.Set("use." + i.Kind, i.Id); if (i.Kind == "bgm" || i.Kind == "sfx") App.I.ApplySound(); else App.I.ApplySkin(); }
        public static Bgm Song(Item i) => _songs.TryGetValue(i.Id, out var b) ? b : _songs[i.Id] = new Bgm(i); public static SfxPack Pack(Item i) => _packs.TryGetValue(i.Id, out var p) ? p : _packs[i.Id] = new SfxPack(i);

        /// <summary>바탕 무늬: 0 나이테 1 잔물결 2 꽃잎 3 격자 · 10 부터는 상점의 배경. t = 초</summary>
        public static void Back(Gfx g, Skin k, float t, float x, float y, float w, float h)
        {
            if (k.Back >= 10) { Deco.Back(g, k, k.Back, t, x, y, w, h); return; } t *= 0.12f; if (k.Back == 0) { float q = w > 700 ? 46 : 34; int n = w > 700 ? 17 : 9; for (int i = 1; i < n; i++) g.Ring(x + w * (w > 700 ? 0.93f : 1), y + h * (w > 700 ? 1.02f : 1), i * q + (w > 700 ? (float)Math.Sin(t * 3 + i * 0.9f) * 5 : 0), Gfx.A(k.Edge, k.Dark ? 0.34f : 0.5f), i % 4 == 0 ? 2.2f : 1.1f); return; }
            var c = Gfx.A(k.Edge, k.Dark ? 0.34f : 0.5f);
            if (k.Back == 1) for (float yy = y + h * 0.62f, n = 0; yy < y + h; yy += 26, n++) { float px = x, py = yy; for (float xx = x; xx <= x + w + 1; xx += 24) { float ny = yy + (float)Math.Sin(xx * 0.022f + n * 1.3f + t * 6) * 6; if (xx > x) g.Line(px, py, xx, ny, c, n % 3 == 0 ? 2 : 1.1f); px = xx; py = ny; } }
            else if (k.Back == 2) for (int i = 0; i < 26; i++) { float fx = x + (i * 137 % 100) / 100f * w + (float)Math.Sin(t * 5 + i) * 10, fy = y + ((i * 61 % 100) / 100f * h + t * (18 + i % 5 * 6)) % h, r = 3 + i % 4; g.Dot(fx, fy, r, c); g.Dot(fx + r * 0.8f, fy + r * 0.5f, r * 0.75f, c); }
            else for (int i = 0; i < 2; i++) { float gap = 44; if (i == 0) for (float xx = x + w % gap / 2; xx < x + w; xx += gap) g.Line(xx, y, xx, y + h, Gfx.A(c, c.A * 0.5f)); else for (float yy = y + (t * 20) % gap; yy < y + h; yy += gap) g.Line(x, yy, x + w, yy, Gfx.A(c, c.A * 0.5f)); }
        }
        public static void CoinIcon(Gfx g, Skin k, float x, float y, float r) { var c = Gfx.Hex(k.Dark ? 0xE8BF55 : 0xB07C12); g.Dot(x, y, r, c); g.Ring(x, y, r * 0.62f, Gfx.A(k.Bg, 0.55f), Math.Max(1, r * 0.14f)); g.Ring(x, y, r * 0.28f, Gfx.A(k.Bg, 0.55f), Math.Max(1, r * 0.14f)); }
        /// <summary>오른쪽 위: 가진 코인</summary>
        public static void Purse(Screen s) { string t = Store.Coins.ToString("#,0"); float w = s.G.Measure(t, 18, 800) + 52, x = s.W - 56 - w; s.G.Round(x, 28, w, 38, 19, s.K.Panel); s.G.Frame(x, 28, w, 38, 19, s.K.Edge); CoinIcon(s.G, s.K, x + 20, 47, 10); s.G.Text(t, x + 38, 47, 18, s.K.Text, Al.Left, 800); }
    }

    /// <summary>나만의 색 테마: 색조 · 진하기로 만들거나 NOWP1 코드로 받은 팔레트 둘 (어두운 것 · 밝은 것)</summary>
    public static class MyColors
    {
        static readonly Palette[] _cur = new Palette[2]; public static double Hue => Math.Max(0, Math.Min(360, Kit.GetNum("pal.hue", 190))); public static double Sat => Math.Max(0, Math.Min(1, Kit.GetNum("pal.sat", 0.5)));
        public static Palette Of(bool dark) { int i = dark ? 0 : 1; return _cur[i] ?? (_cur[i] = Palette.Parse(Kit.Get("pal." + i)) ?? Palette.Make(Hue, Sat, dark)); }
        /// <summary>색조 하나로 어두운 것 · 밝은 것을 함께 만듦</summary>
        public static void Tune(double h, double s) { Kit.Set("pal.hue", h); Kit.Set("pal.sat", s); for (int i = 0; i < 2; i++) { _cur[i] = Palette.Make(h, s, i == 0); Kit.Set("pal." + i, _cur[i].Write()); } }
        /// <summary>붙여 넣은 코드: 어두운 팔레트면 어두운 쪽만, 밝은 것이면 밝은 쪽만 바뀜. 읽지 못하면 null</summary>
        public static Palette Paste(string t) { var p = Palette.Parse(t); if (p == null) return null; int i = p.Dark ? 0 : 1; _cur[i] = p; Kit.Set("pal." + i, p.Write()); return p; }
        static int Rgb(C4 c) => (int)Math.Round(c.R * 255) << 16 | (int)Math.Round(c.G * 255) << 8 | (int)Math.Round(c.B * 255);
        public static string Share(Skin k) => new Palette { Name = "JustStack", Dark = k.Dark, C = new[] { k.Bg, k.Panel, k.Panel2, k.Edge, k.Text, k.Sub, k.Accent, k.OnAccent, k.Grain[1], k.Good, k.Grain[2], k.Bad }.Select(Rgb).ToArray() }.Write();
    }

    public sealed class ShopScreen : Screen
    {
        public static readonly string[] Tabs = { "블록", "색 테마", "배경", "테두리", "음악", "효과음", "고스트", "지우기 효과", "자취", "숫자", "칭호", "묶음" }; static readonly string[] Only = { "모두", "가진 것", "살 수 있는 것", "보상" }, Order = { "진열 차례", "싼 것부터", "가진 것부터" }; static int _only, _order;
        static readonly Dictionary<string, Tiles> _tiles = new Dictionary<string, Tiles>(); readonly Tiles _big = new Tiles();
        int _tab; Item _sel; ItemSet _set; float _t, _clock, _noteT = 9; string _note = ""; int _step = 99; float _ask = -1;   // 사기 전 확인을 띄운 때 (-1 = 안 띄움)
        public ShopScreen(int tab = 0) { _tab = tab; } public ShopScreen(string kind) : this(TabOf(kind)) { } public static int TabOf(string kind) => kind == "set" ? Catalog.Kinds.Length : Array.IndexOf(Catalog.Kinds, kind);
        bool Sets => _tab == Catalog.Kinds.Length; string Kind => Catalog.Kinds[_tab];
        public override void Enter() { _set = Catalog.Sets[0]; Open(); }
        public override void Leave() { A.Audio.MusicOn = false; A.Audio.Tension = 0; A.ApplySound(); _big.Dispose(); foreach (var t in _tiles.Values) t.Dispose(); _tiles.Clear(); }
        void Open() { _ask = -1; if (Sets) Quiet(); else Pick(Shop.Use(Kind), false); }
        public void Select(int n) { if (Sets) _set = Catalog.Sets[n]; else Pick(Catalog.Of(Kind)[n], false); }
        public void Select(string id) { _tab = TabOf(Catalog.Get(id).Kind); Pick(Catalog.Get(id), false); }
        public void Ask() => _ask = _clock; public void Skip(float t) { _t += t; _clock += t; }
        void Quiet() { A.ApplySound(); A.Audio.MusicOn = false; _step = 99; }
        /// <summary>고르면 바로 미리 보기 · 미리 듣기 (사지 않아도)</summary>
        void Pick(Item i, bool hear) { _sel = i; _ask = -1; Quiet(); if (!hear) return; if (i.Kind == "bgm") { A.Audio.Song = Shop.Song(i); A.Audio.Tension = 0.25f; A.Audio.MusicOn = true; } if (i.Kind == "sfx") { A.Audio.Pack = Shop.Pack(i); _step = 0; _t = 0; } }
        static readonly float[] At = { 0.05f, 0.2f, 0.35f, 0.6f, 0.95f, 1.6f, 2.3f }; static readonly Snd[] What = { Snd.Move, Snd.Move, Snd.Rotate, Snd.Drop, Snd.Clear, Snd.Hold, Snd.Echo };
        List<Item> List()
        {
            var l = Catalog.Of(Kind); var use = Shop.Use(Kind); if (_only == 1) l = l.FindAll(Store.Owned); else if (_only == 2) l = l.FindAll(i => !Store.Owned(i) && i.Price > 0 && i.Price <= Store.Coins); else if (_only == 3) l = l.FindAll(i => i.Price < 0);
            return _order == 1 ? l.OrderBy(i => Store.Owned(i) ? 2 : i.Price < 0 ? 1 : 0).ThenBy(i => i.Price).ToList() : _order == 2 ? l.OrderBy(i => i == use ? 0 : Store.Owned(i) ? 1 : 2).ToList() : l;
        }

        public override void Draw(float dt)
        {
            Title("상점", "코인은 게임을 하고 도전과제를 달성하면 모입니다"); Shop.Purse(this); _t += dt; _clock += dt; _noteT += dt; while (_step < At.Length && _t >= At[_step]) { A.Audio.Play(What[_step], 2); _step++; }
            int was = _tab; if (U.Tabs("shop", 56, 88, W - 112, Tabs, ref _tab)) { U.ScrollTop("shop"); Open(); }
            float rw = 372, lw = W - 112 - rw - 28, y0 = 140, h = H - y0 - 24; if (Sets) { SetList(56, y0, lw, h); SetSide(W - 56 - rw, y0, rw, h); return; }
            float cx = Math.Min(400, lw * 0.6f); if (U.Choice("only", 50, y0 - 6, cx, null, Only, ref _only, (cx - 12) / 4)) U.ScrollTop("shop"); float ox = Math.Min(300, lw - cx - 10); if (U.Choice("order", 56 + lw - ox + 6, y0 - 6, ox, null, Order, ref _order, (ox - 12) / 3)) U.ScrollTop("shop");
            float ly = y0 + 42; var l = List(); int cols = lw > 780 ? 3 : 2; float cw = (lw - (cols - 1) * 12) / cols, ch = 96; float y = U.ScrollBegin("shop", 56, ly, lw + 8, H - 24 - ly, (l.Count + cols - 1) / cols * (ch + 12) + 8) + 4; var use = Shop.Use(Kind); if (l.Count == 0) G.Para(T("여기에 맞는 물건이 없습니다. 위에서 다른 것을 골라 보세요."), 60, ly + 16, lw - 20, 14, K.Sub);
            for (int i = 0; i < l.Count; i++)
            {
                var it = l[i]; float x = 56 + i % cols * (cw + 12), cy = y + i / cols * (ch + 12); bool hit = U.Card("i" + it.Id, x, cy, cw, ch, out _, it == _sel); if (cy > H || cy + ch < ly) { if (hit) Pick(it, true); continue; }
                Icon(it, x + 14, cy + 14, 68); G.TextFit(T(it.Name), x + 96, cy + 32, 17, cw - 108, K.Text, Al.Left, 700); Status(it, use, x + 96, cy + 62, cw - 108); if (hit) Pick(it, true);
            }
            U.ScrollEnd(); Side(W - 56 - rw, y0, rw, h);
        }
        void Status(Item it, Item use, float x, float y, float w)
        {
            if (it == use) { G.Dot(x + 7, y, 7.5f, K.Accent); G.Text("✓", x + 7, y, 9.5f, K.OnAccent, Al.Center, 800); G.TextFit(T("사용 중"), x + 20, y, 13, w - 20, K.Accent, Al.Left, 700); } else if (Store.Owned(it)) G.TextFit(T("가지고 있음"), x, y, 13, w, K.Sub);
            else if (it.Price < 0) { G.Ring(x + 5, y - 3, 3, K.Sub, 1.5f); G.Round(x, y - 1.5f, 10, 7.5f, 2, K.Sub); G.TextFit(it.Need != null ? T("도전과제 보상") : I18n.F("레벨 {0} 보상", it.Level), x + 16, y, 13, w - 16, K.Sub); } else { Shop.CoinIcon(G, K, x + 7, y, 7); G.Text(it.Price.ToString("#,0"), x + 20, y, 14, Store.Coins >= it.Price ? K.Text : K.Sub, Al.Left, 700); }
        }
        /// <summary>어울리는 물건 묶음</summary>
        void SetList(float x, float y0, float w, float h)
        {
            float ch = 88; float y = U.ScrollBegin("shop", x, y0, w + 8, h, Catalog.Sets.Count * (ch + 10) + 8) + 4;
            for (int i = 0; i < Catalog.Sets.Count; i++)
            {
                var b = Catalog.Sets[i]; float cy = y + i * (ch + 10); bool hit = U.Card("s" + i, x, cy, w, ch, out _, b == _set); if (hit) { _set = b; _ask = -1; } if (cy > H || cy + ch < y0) continue; int n = 0; foreach (var q in b.Items) { if (q.Kind == "bgm" || q.Kind == "sfx" || n == 4) continue; Icon(q, x + 14 + n++ * 58, cy + 18, 52); }
                float tx = x + 258, tw = w - 272; G.TextFit(T(b.Name), tx, cy + 24, 17, tw, K.Text, Al.Left, 700); G.TextFit(T(b.Desc), tx, cy + 45, 12.5f, tw, K.Sub); int left = b.Items.Count(q => !Store.Owned(q)), p = b.Price(Store.Owned);
                if (left == 0) G.TextFit(T(b.Items.All(q => Shop.Use(q.Kind) == q) ? "사용 중" : "모두 가지고 있음"), tx, cy + 67, 13, tw, K.Accent, Al.Left, 600); else { Shop.CoinIcon(G, K, tx + 7, cy + 67, 7); string pt = p.ToString("#,0"); G.Text(pt, tx + 20, cy + 67, 14, Store.Coins >= p ? K.Text : K.Sub, Al.Left, 700); float pw = G.Measure(pt, 14, 700) + 32; G.TextFit(I18n.F("{0}개", left) + " · " + T("25% 싸게"), tx + pw, cy + 67, 12.5f, tw - pw, K.Accent, Al.Left, 600); }
            }
            U.ScrollEnd();
        }
        void SetSide(float x, float y, float w, float h)
        {
            var b = _set; var its = b.Items; G.Round(x, y, w, h, 16, K.Panel); G.Frame(x + 0.5f, y + 0.5f, w - 1, h - 1, 16, K.Edge); float ph = Math.Min(270, h - 230); G.Clip(x + 14, y + 14, w - 28, ph); Scene(Skin.Use(K.Dark, its.Where(i => i.Kind != "bgm" && i.Kind != "sfx" && i.Kind != "title").ToArray()), "set", x + 14, y + 14, w - 28, ph); G.Unclip();
            float ty = y + ph + 38, by = y + h - 62; G.TextFit(T(b.Name), x + 20, ty, 21, w - 40, K.Text, Al.Left, 800); G.Para(string.Join(" · ", its.Select(i => T(i.Name))), x + 20, ty + 18, w - 40, 13, K.Sub); int p = b.Price(Store.Owned);
            if (its.All(Store.Owned)) { if (its.All(i => Shop.Use(i.Kind) == i)) U.Button("act", x + 16, by, w - 32, 46, "사용 중", 2, 16); else if (U.Button("act", x + 16, by, w - 32, 46, "한꺼번에 사용하기", 1, 16)) foreach (var i in its) Shop.Equip(i); } else Buy(p, x, by, w, 0, () => { if (!Store.Buy(b)) return false; foreach (var i in its) Shop.Equip(i); return true; });
        }
        /// <summary>사기 단추. 두 번 누르기로 잘못 사지 않게 한 번 더 묻고 잠깐 뒤부터 받음</summary>
        void Buy(int price, float x, float by, float w, float up, Func<bool> buy)
        {
            if (_ask >= 0)
            {
                G.TextFit(I18n.F("{0} 코인을 쓸까요?", price.ToString("#,0")), x + w / 2, by - 18 - up, 14.5f, w - 40, K.Text, Al.Center, 700); float bw = (w - 42) / 2;
                if (U.Button("no", x + 16, by, bw, 46, "취소", 0, 15)) { _ask = -1; U.Focus = "act"; } else if (U.Button("yes", x + 26 + bw, by, bw, 46, "사기", 1, 16) && _clock - _ask > 0.3f) { _ask = -1; U.Focus = "act"; A.Audio.Play(buy() ? Snd.Win : Snd.Deny); } return;
            }
            int lack = price - Store.Coins; if (U.Button("act", x + 16, by, w - 32, 46, lack > 0 ? I18n.F("{0} 코인이 모자랍니다", lack.ToString("#,0")) : I18n.F("{0} 코인으로 사기", price.ToString("#,0")), lack > 0 ? 0 : 1, 16)) { if (lack > 0) A.Audio.Play(Snd.Deny); else { _ask = _clock; U.Focus = "no"; } }
        }
        /// <summary>오른쪽: 크게 보기 · 사기 · 사용하기</summary>
        void Side(float x, float y, float w, float h)
        {
            var it = _sel; bool snd = it.Kind == "bgm" || it.Kind == "sfx", own = Store.Owned(it), mine = it.Id == Palette.Id && own; G.Round(x, y, w, h, 16, K.Panel); G.Frame(x + 0.5f, y + 0.5f, w - 1, h - 1, 16, K.Edge); float ph = Math.Min(270, h - (mine ? 250 : 210)); G.Clip(x + 14, y + 14, w - 28, ph); Preview(it, x + 14, y + 14, w - 28, ph); G.Unclip();
            float ty = y + ph + 38, by = y + h - 62; G.TextFit(T(it.Name), x + 20, ty, 21, w - 40, K.Text, Al.Left, 800); if (!mine) G.Para(T(it.Desc), x + 20, ty + 18, w - 40, 13.5f, K.Sub); else MySide(x, ty + 16, w, by);
            if (snd) { bool mute = it.Kind == "bgm" ? Opt.Music <= 0.001f : Opt.Sfx <= 0.001f; if (mute) G.TextFit(T("설정에서 소리 크기가 0%라 들리지 않습니다"), x + 20, by - 62, 12, w - 40, K.Bad); bool on = it.Kind == "bgm" && A.Audio.MusicOn; if (U.Button("hear", x + 16, by - 50, w - 32, 40, on ? "그만 듣기" : "들어 보기", 0, 14)) Pick(it, !on); }
            if (it == Shop.Use(it.Kind)) U.Button("act", x + 16, by, w - 32, 46, "사용 중", 2, 16);
            else if (own) { if (U.Button("act", x + 16, by, w - 32, 46, "사용하기", 1, 16)) Shop.Equip(it); }
            else if (it.Price < 0 && it.Need == null) { G.TextFit(I18n.F("레벨 {0}이 되면 열립니다", it.Level), x + 20, by + 12, 13.5f, w - 40, K.Text, Al.Left, 600); G.TextFit(AchScreen.LevelText(), x + 20, by + 34, 12.5f, w - 40, K.Sub); }
            else if (it.Price < 0) { var a = Catalog.GetAch(it.Need); G.TextFit(I18n.F("도전과제 '{0}'을 달성하면 열립니다", T(a.Name)), x + 20, by + 12, 13.5f, w - 40, K.Text, Al.Left, 600); G.TextFit(T(a.Desc) + "  " + AchScreen.Prog(a), x + 20, by + 34, 12.5f, w - 40, K.Sub); }
            else Buy(it.Price, x, by, w, snd ? 48 : 0, () => { if (!Store.Buy(it)) return false; Shop.Equip(it); return true; });
        }
        /// <summary>나만의 색: 색조 · 진하기 두 막대 · 코드 주고받기</summary>
        void MySide(float x, float y, float w, float by)
        {
            float hu = (float)MyColors.Hue, sa = (float)MyColors.Sat * 100; bool c = U.Slider("phue", x + 8, y, w - 16, "색조", hu.ToString("0") + "°", ref hu, 0, 355, 5); y += 38; c |= U.Slider("psat", x + 8, y, w - 16, "진하기", sa.ToString("0") + "%", ref sa, 0, 100, 5); if (c) { MyColors.Tune(hu, sa / 100); A.ApplySkin(); }
            y = by - 46; float q = (w - 42) / 2; if (_noteT < 3) G.TextFit(_note, x + w / 2, y + 19, 13, w - 36, K.Accent, Al.Center, 700); else { if (U.Button("ppaste", x + 16, y, q, 38, "코드 붙여넣기", 0, 13)) Say(PasteCode()); if (U.Button("pcopy", x + 26 + q, y, q, 38, "코드 복사", 0, 13)) try { System.Windows.Forms.Clipboard.SetText(MyColors.Share(K)); Say("팔레트 코드를 복사했습니다"); } catch (System.Runtime.InteropServices.ExternalException) { Say("다른 프로그램이 클립보드를 쓰고 있습니다"); } }
        }
        void Say(string s) { _note = T(s); _noteT = 0; }
        string PasteCode() { string t; try { t = System.Windows.Forms.Clipboard.GetText(); } catch (System.Runtime.InteropServices.ExternalException) { return "다른 프로그램이 클립보드를 쓰고 있습니다"; } var p = MyColors.Paste(t); if (p == null) { A.Audio.Play(Snd.Deny); return "복사해 둔 글이 NOWP1 팔레트 코드가 아닙니다"; } A.ApplySkin(); return p.Dark ? "어두운 화면의 색을 바꿨습니다" : "밝은 화면의 색을 바꿨습니다"; }

        Skin With(Item it) => Array.IndexOf(Catalog.Look, it.Kind) >= 0 ? Skin.Use(K.Dark, it) : K;
        void Icon(Item it, float x, float y, float s)
        {
            var k = With(it); float z = s / 68, c = 17 * z; bool flat = it.Kind == "theme" || it.Kind == "back" || it.Kind == "num" || it.Kind == "title"; G.Round(x, y, s, s, 12 * z, flat ? k.Bg : k.Tray); G.Clip(x, y, s, s);
            switch (it.Kind)
            {
                case "block": { if (!_tiles.TryGetValue(it.Id, out var t)) _tiles[it.Id] = t = new Tiles(); t.Prepare(G, k, (int)Math.Round(c * G.S), Opt.cPatterns); Draw3(t, x + (s - c * 3) / 2, y + (s - c * 3) / 2, c); break; }
                case "theme": G.Round(x + 10 * z, y + 10 * z, s - 20 * z, 18 * z, 5 * z, k.Panel); G.Round(x + 15 * z, y + 17 * z, 22 * z, 4 * z, 2 * z, k.Text); G.Round(x + 10 * z, y + 34 * z, s - 20 * z, 10 * z, 5 * z, k.Accent); for (int i = 0; i < 3; i++) G.Round(x + (10 + i * 17) * z, y + 49 * z, 13 * z, 9 * z, 3 * z, k.Grain[i + 1]); break;
                case "ghost": { if (!_tiles.TryGetValue("g", out var t)) _tiles["g"] = t = new Tiles(); if (k.Ghost == 2) t.Prepare(G, k, (int)Math.Round(c * G.S), Opt.cPatterns);   // 칸 그림을 쓰는 것은 흐린 블록뿐 (모두 만들면 한 장에 25 ms)
                        float ox = x + (s - c * 3) / 2, oy = y + (s - c * 2) / 2; t.Ghost(G, k, ox + c * 2, oy, c, Grain.Water, 8, 0.16f); t.Ghost(G, k, ox, oy + c, c, Grain.Water, 2, 0.16f); t.Ghost(G, k, ox + c, oy + c, c, Grain.Water, 3, 0.16f); t.Ghost(G, k, ox + c * 2, oy + c, c, Grain.Water, 5, 0.16f); break; }
                case "fx": for (int i = 0; i < 7; i++) Tiles.Spark(G, k, x + (8 + i * 29 % 45) * z, y + (7 + i * 17 % 43) * z, 11 * z, (Grain)(1 + i % 3), i % 4 * 0.15f, i * 5); break;
                case "back": Shop.Back(G, k, 2.5f, x, y, s, s); break;
                case "frame": Deco.Frame(G, k, k.Frame, x + 17 * z, x + s - 17 * z, y + 15 * z, y + s - 17 * z, 6 * z, 11 * z, k.Edge, 0, 0); break;
                case "drop": for (int i = 0; i < 3; i++) Deco.Drop(G, k, k.Drop, x + (12 + i * 15) * z, y + 5 * z, y + 42 * z, 15 * z, 1, 0.28f, i + 3); G.Round(x + 11 * z, y + 50 * z, 46 * z, 10 * z, 3 * z, k.Grain[1]); break;
                case "num": Deco.Num(G, k, "27", x + s / 2, y + s / 2, 34 * z, s - 10 * z, k.Text, Al.Center); break;
                case "title": Deco.Badge(G, k, it, x + s / 2, y + s / 2, s * 0.33f); break;
                default: Glyph(it, x, y, s, k); break;
            }
            G.Unclip(); if (flat) G.Frame(x + 0.5f, y + 0.5f, s - 1, s - 1, 12 * z, k.Edge);
        }
        void Draw3(Tiles t, float x, float y, float c) { int[,] at = { { 0, 0, 1, 2 }, { 1, 0, 1, 9 }, { 2, 0, 3, 8 }, { 0, 1, 2, 8 }, { 1, 1, 1, 4 }, { 2, 1, 3, 4 }, { 0, 2, 2, 6 }, { 1, 2, 2, 1 }, { 2, 2, 4, 0 } }; for (int i = 0; i < 9; i++) t.Draw(G, x + at[i, 0] * c, y + at[i, 1] * c, c, (Grain)at[i, 2], at[i, 3], false); }
        /// <summary>소리는 곡마다 다른 막대 그림으로</summary>
        void Glyph(Item it, float x, float y, float s, Skin k)
        {
            int n = 5; uint seed = 17; foreach (char c in it.Id) seed = seed * 31 + c; bool live = it == _sel && (A.Audio.MusicOn || _step < At.Length); float bw = s * 0.09f, gp = (s * 0.7f - bw * n) / (n - 1);
            for (int i = 0; i < n; i++) { float v = 0.25f + (seed >> i * 4 & 15) / 15f * 0.6f; if (live) v *= 0.7f + 0.3f * (float)Math.Sin(_t * (7 + i) + i * 2); float bh = s * 0.66f * v; G.Round(x + s * 0.15f + i * (bw + gp), y + s / 2 - bh / 2, bw, bh, bw / 2, it.Kind == "bgm" ? k.Grain[1 + i % 3] : k.Accent); }
        }
        void Preview(Item it, float x, float y, float w, float h)
        {
            var k = With(it); if (it.Kind == "bgm" || it.Kind == "sfx") { G.Round(x, y, w, h, 12, k.Tray); float s = Math.Min(w, h) * 0.8f; Glyph(it, x + (w - s) / 2, y + (h - s) / 2, s, k); return; }
            if (it.Kind == "title") { G.Round(x, y, w, h, 12, k.Bg); Shop.Back(G, k, Opt.cCalm ? 2.5f : _t, x, y, w, h); float r = 34, tw = Math.Min(G.Measure(T(it.Name), 23, 800), w - r * 2 - 50), zx = x + (w - r * 2 - 16 - tw) / 2; Deco.Badge(G, k, it, zx + r, y + h / 2, r); G.TextFit(T(it.Name), zx + r * 2 + 16, y + h / 2, 23, tw + 1, k.Text, Al.Left, 800); return; }
            Scene(k, it.Kind, x, y, w, h);
        }
        /// <summary>작은 판 하나로 모습 전체를 보여 줌: 결 셋 · 덩이 · 온결 · 내려오는 조각 · 점수</summary>
        void Scene(Skin k, string kind, float x, float y, float w, float h)
        {
            float t = Opt.cCalm ? 2.5f : _t; G.Round(x, y, w, h, 12, k.Bg); Shop.Back(G, k, t, x, y, w, h); float c = (float)Math.Floor(Math.Min((h - 34) / 9, (w - 130) / 8) * G.S) / G.S, bx = x + 18, by = y + h - 17; G.Rect(bx, by - 9 * c, 8 * c, 9 * c, k.Tray); for (int i = 1; i < 8; i += 2) G.Rect(bx + i * c, by - 9 * c, c, 9 * c, k.Grid);
            Deco.Frame(G, k, k.Frame, bx, bx + 8 * c, by - 9 * c, by, 4.5f, c, k.Edge, 0, t); _big.Prepare(G, k, (int)Math.Round(c * G.S), Opt.cPatterns);
            string[] rows = { "wwwwttso", "wwwtttss", "wwwwwsst", "...w.stt" }; for (int r = 0; r < rows.Length; r++) for (int i = 0; i < 8; i++) { char q = rows[r][i]; if (q == '.') continue; int m = 0; if (i > 0 && rows[r][i - 1] == q) m |= 1; if (i < 7 && rows[r][i + 1] == q) m |= 2; if (r < 3 && rows[r + 1][i] == q) m |= 4; if (r > 0 && rows[r - 1][i] == q) m |= 8; _big.Draw(G, bx + i * c, by - (r + 1) * c, c, (Grain)" wtso".IndexOf(q), m, q == 'w'); }
            float cyc = t % 1.6f; if (kind == "drop" && !Opt.cCalm) { bool on = cyc > 0.5f; _big.Piece(G, new Piece(1, Grain.Water), bx + 1.5f * c, on ? by - 4.5f * c : by - 8.4f * c, c); if (on && cyc < 0.5f + Deco.DropTime) for (int i = 0; i < 3; i++) Deco.Drop(G, k, k.Drop, bx + i * c, by - 9 * c, by - 5 * c, c, 1, (cyc - 0.5f) / Deco.DropTime, i + 2); }
            else if (kind == "fx") for (int i = 0; i < 26; i++) { float q = (t * 0.8f + (i % 5) * 0.04f) % 1.3f; if (Opt.cCalm) q = 0.4f; if (q >= 1) continue; float vx = (i * 53 % 100 - 50) * 1.6f, vy = -(i * 37 % 100) * 1.5f - 20, tt = q * 0.9f; Tiles.Spark(G, k, bx + i % 8 * c + vx * tt, by - 5 * c + vy * tt + Tiles.Fall(k.Fx) * tt * tt / 2, c * 0.34f, (Grain)(1 + i % 3), q, i * 7); }
            else { _big.Piece(G, new Piece(8, Grain.Wood), bx + 4.5f * c, by - 7 * c, c); if (kind == "ghost" || kind == "set") for (int i = 0; i < 3; i++) _big.Ghost(G, k, bx + i * c, by - 5 * c, c, Grain.Wood, i == 0 ? 2 : i == 1 ? 3 : 1, 0.16f); }
            float rx = bx + 8 * c + 22, rs = x + w - rx - 12; G.Round(rx, y + 17, rs, 54, 9, k.Panel); G.Frame(rx, y + 17, rs, 54, 9, k.Edge); G.TextFit(T("점수"), rx + 10, y + 32, 11, rs - 16, k.Sub); Deco.Num(G, k, "24,860", rx + 10, y + 53, 18, rs - 18, k.Text); G.Round(rx, y + 81, rs, 30, 8, k.Accent); G.TextFit(T("시작"), rx + rs / 2, y + 96, 13, rs - 10, k.OnAccent, Al.Center, 700);
        }
        public override void Back() => A.Go(new HomeScreen());
    }

    public sealed class AchScreen : Screen
    {
        public static string LevelText() { int l = Store.PaidLevel; double a = Catalog.XpAt(l), b = Catalog.XpAt(l + 1); return I18n.F("레벨 {0}", l) + "  ·  " + I18n.F("다음 레벨까지 {0}", Math.Max(0, Math.Ceiling(b - Store.Xp)).ToString("#,0")); }
        public static float LevelPart() { int l = Store.PaidLevel; double a = Catalog.XpAt(l); return (float)Math.Max(0, Math.Min(1, (Store.Xp - a) / (Catalog.XpAt(l + 1) - a))); }
        static int _g; static readonly string[] Groups = { "플레이", "실력", "모드", "수집" };
        public static string Prog(Ach a) => Math.Min(a.Goal, Math.Floor(Store.Stat(a.Stat))).ToString("#,0") + " / " + a.Goal.ToString("#,0");
        public override void Draw(float dt)
        {
            Title("도전과제", I18n.F("{0}개 가운데 {1}개 달성", Catalog.Achs.Count, Store.AchCount)); Shop.Purse(this); G.TextFit(LevelText(), 330, 38, 13.5f, W - 660, K.Text, Al.Left, 700); float lw = Math.Min(380, W - 660); G.Round(330, 54, lw, 7, 3.5f, K.Edge); G.Round(330, 54, Math.Max(7, lw * LevelPart()), 7, 3.5f, K.Accent);
            var names = Groups.Select(g => T(g) + "  " + Catalog.Achs.Count(a => a.Group == g && Store.AchDone(a.Id)) + "/" + Catalog.Achs.Count(a => a.Group == g)).ToArray(); if (U.Tabs("ag", 56, 88, Math.Min(W - 112, 640), names, ref _g)) U.ScrollTop("ach"); var l = Catalog.Achs.Where(a => a.Group == Groups[_g]).OrderBy(a => Store.AchDone(a.Id) ? 1 : 0).ToList(); int cols = W > 1500 ? 3 : 2; float w = W - 112, cw = (w - (cols - 1) * 12) / cols, ch = 84; float y = U.ScrollBegin("ach", 56, 136, w + 8, H - 156, (l.Count + cols - 1) / cols * (ch + 10) + 8) + 4;
            for (int i = 0; i < l.Count; i++)
            {
                var a = l[i]; bool d = Store.AchDone(a.Id); float x = 56 + i % cols * (cw + 12), cy = y + i / cols * (ch + 10); U.Card("a" + i, x, cy, cw, ch, out _, d); Medal(G, K, x + 40, cy + ch / 2, 22, d, d ? 1 : (float)Math.Min(1, Store.Stat(a.Stat) / a.Goal));
                G.TextFit(T(a.Name), x + 78, cy + 24, 16, cw - 170, K.Text, Al.Left, 700); G.TextFit(T(a.Desc), x + 78, cy + 45, 12.5f, cw - 92, K.Sub); Shop.CoinIcon(G, K, x + cw - 66, cy + 24, 7); G.Text("+" + a.Reward, x + cw - 14, cy + 24, 14, d ? K.Sub : K.Text, Al.Right, 700);
                if (!d) { G.Round(x + cw - 130, cy + 62, 116, 5, 2.5f, K.Edge); G.Round(x + cw - 130, cy + 62, Math.Max(5, 116 * (float)Math.Min(1, Store.Stat(a.Stat) / a.Goal)), 5, 2.5f, K.Accent); } var gift = Catalog.Items.Find(z => z.Need == a.Id); string g2 = gift == null ? "" : "  ·  " + I18n.F("보상: {0}", T(gift.Name)); G.TextFit((d ? T("달성") : Prog(a)) + g2, x + 78, cy + 65, 12, cw - (d ? 92 : 216), d || gift != null ? K.Accent : K.Text, Al.Left, 600);
            }
            U.ScrollEnd();
        }
        public static void Medal(Gfx g, Skin k, float x, float y, float r, bool done, float part) { if (done) { g.Dot(x, y, r, k.Accent); g.Text("✓", x, y, r * 1.1f, k.OnAccent, Al.Center, 800); } else { g.Ring(x, y, r - 2, k.Edge, 5); g.Arc(x, y, r - 2, part, k.Accent, 5); g.Text((int)(part * 100) + "%", x, y, r * 0.46f, k.Sub, Al.Center, 700); } }
        public override void Back() => A.Go(new HomeScreen());
    }

    /// <summary>도전과제 달성 알림: 화면 위에 3초씩. 한꺼번에 많으면 하나로 묶음</summary>
    public static class Toast
    {
        static string _a, _b; static float _t = 9; public static void Clear() { Store.News.Clear(); _t = 9; }
        public static void Draw(App app, float dt)
        {
            if (_t > 3.2f)
            {
                if (Store.News.Count == 0) return; if (app.Cur is PlayScreen p && !p.Ended && Store.News.Count > 0 && p.Live) return;
                if (Store.News.Count > 3) { int n = Store.News.Count, c = Store.News.Sum(q => q.Reward); Store.News.Clear(); _a = I18n.F("보상 {0}개를 받았습니다", n); _b = I18n.F("+{0} 코인", c); } else { var a = Store.News.Dequeue(); _a = a.Id == null ? a.Name : I18n.F("도전과제 달성: {0}", I18n.T(a.Name)); var gift = Catalog.Items.Find(i => a.Id != null && i.Need == a.Id); _b = I18n.F("+{0} 코인", a.Reward) + (gift != null ? " · " + I18n.F("보상: {0}", I18n.T(gift.Name)) : ""); }
                _t = 0; app.Audio.Play(Snd.Ripe);
            }
            _t += dt; float al = Math.Min(1, _t * 6) * Math.Min(1, Math.Max(0, 3.2f - _t) * 4); if (al <= 0) return; var g = app.G; var k = app.Skin; float w = Math.Max(g.Measure(_a, 15, 700), g.Measure(_b, 12.5f, 600)) + 90, x = g.W / 2 - w / 2, y = 14 - (Opt.cCalm ? 0 : (1 - Math.Min(1, _t * 6)) * 20);
            g.Round(x, y, w, 58, 16, Gfx.A(k.Panel2, al * 0.98f)); g.Frame(x, y, w, 58, 16, Gfx.A(k.Accent, al), 1.5f); g.Dot(x + 32, y + 29, 16, Gfx.A(k.Accent, al)); g.Text("✓", x + 32, y + 29, 17, Gfx.A(k.OnAccent, al), Al.Center, 800); g.Text(_a, x + 60, y + 20, 15, Gfx.A(k.Text, al), Al.Left, 700); g.Text(_b, x + 60, y + 40, 12.5f, Gfx.A(k.Accent, al), Al.Left, 600);
        }
    }
}
