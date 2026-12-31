// Khách quen (PLAN_1.2 phần A): 5 người, mỗi người một nhà cố định, 5 tim (1 tim = 20 điểm, dùng chung Story.rel).
// Ghé nhà: nói chuyện, tặng món nấu, làm việc nhờ, nghe chuyện riêng (sự kiện "kq_<mã>_1..3" trong data/events.json).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Friend
    {
        public string key, name, face, house, fav, furn, intro; // house: mã nhà (trùng điểm giao trong events.json)
        public int map;
        public string ev;        // tiền tố chuyện riêng
        public string like;      // câu gợi ý món thích
        public string[] chat;    // câu xã giao
        public int Pts => Mathf.Clamp(Game.I.story.rel.TryGetValue(key, out int v) ? v : 0, 0, 100);
        public int Hearts => Pts / 20;
        public bool Known => Life.N("fr:" + key) > 0 || Game.I.story.done.Contains(intro);
    }

    public static class Friends
    {
        public static Friend[] All => _All.V;
        static readonly Tr<Friend[]> _All = new Tr<Friend[]>(() => new Friend[]
        {
            new Friend { key = "ba_tu", name = Lang.T("Bà Tư"), face = "ba-cu", house = "hem_ba_tu", map = 1, fav = "pho-bo-nha", furn = "dong-ho", intro = "ba_tu_pho_1", ev = "kq_ba_tu_",
                like = Lang.T("Răng yếu rồi, bà chỉ thèm tô phở bò nhà nấu."),
                chat = new[] { Lang.T("Chạy từ từ thôi con, trễ đơn chút cũng đâu có sao."), Lang.T("Hồi trẻ bà gánh phở bán khắp mấy con hẻm này đó."), Lang.T("Thằng Hiếu nhà bà cũng trạc tuổi con. Nó hay quên ăn lắm."), Lang.T("Vô ngồi nghỉ chút đi con, trong nhà có quạt mát.") } },
            new Friend { key = "be_na", name = Lang.T("Bé Na"), face = "be-na", house = "khu_tap_the", map = 1, fav = "com-chien-trung", furn = "tranh-be-na", intro = "be_na_banh_sinh_nhat", ev = "kq_be_na_",
                like = Lang.T("Con khoái cơm chiên trứng nhất luôn á!"),
                chat = new[] { Lang.T("Chú ơi, xe chú chạy nhanh nhất là bao nhiêu vậy?"), Lang.T("Con để dành được mười hai ngàn rồi đó, mai mốt đủ mua hộp màu mới."), Lang.T("Cô giáo hỏi lớn lên làm gì, con nói con giao bánh sinh nhật."), Lang.T("Mẹ con dặn đừng mở cửa cho người lạ, mà chú thì quen rồi ha.") } },
            new Friend { key = "lan_nguoi_yeu", name = "Lan", face = "lan", house = "nha_lan", map = 1, fav = "tom-rang-me", furn = "ke-sach", intro = "cupid_doc_tho", ev = "kq_lan_",
                like = Lang.T("Nói thiệt nha, bữa nào có tôm rang me là tui ăn hết nồi cơm luôn á."),
                chat = new[] { Lang.T("Ngồi nãy giờ mà chưa viết ra chữ nào hết."), Lang.T("Anh chạy ngoài đường cả ngày chắc gặp nhiều chuyện hay lắm ha?"), Lang.T("Thơ dở thì cất đi chứ đừng xé. Sau này đọc lại mắc cười lắm."), Lang.T("Có người khen thơ tui hay. Tui hỏi hay chỗ nào, người ta nói chỗ xuống dòng.") } },
            new Friend { key = "chu_nam_ga", name = Lang.T("Chú Năm"), face = "chu-nam", house = "nha_chu_nam", map = 2, fav = "canh-chua-ca", furn = "cup-dai-ca", intro = "con_ga_song", ev = "kq_chu_nam_",
                like = Lang.T("Bữa nào nhớ quê là chú mua cá về nấu nồi canh chua, ăn cho đỡ ghiền."),
                chat = new[] { Lang.T("Con Đại Ca nhà chú gáy đúng bốn giờ sáng, khỏi cần đồng hồ."), Lang.T("Chạy xe vô hẻm nhớ bóp kèn nghen con, gà nhà chú hay chạy ngang lắm."), Lang.T("Uống miếng trà đá đi con, nắng này dễ xỉu lắm."), Lang.T("Gà này là gà cưng, ai hỏi mua chú cũng lắc đầu.") } },
            new Friend { key = "chi_mai_chung_cu", name = Lang.T("Chị Mai"), face = "chi-mai", house = "nha_chi_mai", map = 2, fav = "canh-kho-qua", furn = "cay-sanh", intro = "chung_cu_thang_may_hong", ev = "kq_chi_mai_",
                like = Lang.T("Chị thức khuya hoài nóng trong người quá. Giờ mà có tô canh khổ qua thì đã lắm."),
                chat = new[] { Lang.T("Deadline dí quá em. Chị ngồi từ sáng tới giờ chưa đứng dậy."), Lang.T("Leo thang bộ riết bắp chân chị to bằng cái cột nhà."), Lang.T("Khách kêu sửa lần cuối. Lần cuối thứ bảy rồi đó em."), Lang.T("Em chạy ngoài đường mà mặt mũi tỉnh ghê, chị ngồi nhà mà như đi đánh trận.") } },
        });

        // cùng công thức chọn nhà với Story.MakeOrder, nên điểm giao trong chuyện trùng với nhà
        public static Lot House(Friend f)
        {
            var w = Game.I.world;
            if (f.map != Maps.cur || w.custLots.Count == 0) return null;
            if (w.named.TryGetValue(f.house, out var own)) return own;
            return w.custLots[Trends.StableHash(f.house) % w.custLots.Count];
        }

        public static void Add(Game g, Friend f, int d, bool quiet = false)
        {
            int h0 = f.Hearts;
            g.story.rel[f.key] = Mathf.Clamp(f.Pts + d, 0, 100);
            int h = f.Hearts;
            if (!quiet && g.home == null) g.ui.Float(g.P.x, g.P.y - 38, f.name + (d > 0 ? " +" : " ") + d, d > 0 ? Pal.TealLight : Pal.RedLight);
            if (h <= h0) return;
            g.ui.Toast(f.name + ": " + h + Lang.T(" tim!") + (h == 2 ? Lang.T(" Từ giờ giao đúng giờ có tip 10k, lâu lâu có việc nhờ.") : h == 4 ? Lang.T(" Đói thì cứ ghé ăn cơm, mỗi ngày một bữa.") : Lang.T(" Ghé nhà để nghe chuyện riêng.")));
            if (h >= 3 && Kitchen.known.Add(f.fav)) g.ui.Toast(f.name + Lang.T(" chỉ công thức món ruột, đã ghi vào sổ tay: ") + Kitchen.Get(f.fav)?.name);
        }

        static void Meet(Game g, Friend f)
        {
            Life.Set("fr:" + f.key, 1);
            if (f.Pts == 0) g.story.rel[f.key] = 10;
            Food.Init(g.world); // hiện nhà người này trên bản đồ
            Life.Say(g, Lang.T("Khách quen mới"), f.face, f.name, f.chat[0], () => g.ui.Toast(f.name + Lang.T(" thành khách quen. Dừng trước nhà để ghé thăm.")));
        }

        // Orders.NewOffer: thỉnh thoảng người đặt chính là khách quen (hoặc người sắp thành khách quen)
        public static Friend Roll()
        {
            var g = Game.I;
            if (g.challenge || g.day < 2) return null;
            foreach (var f in All)
            {
                if (f.map != Maps.cur) continue;
                if (g.orders.offers.Exists(o => o.friend == f.key) || g.orders.active.Exists(o => o.friend == f.key)) continue;
                float p = f.Known ? .06f + .012f * f.Hearts : g.day >= 4 ? .1f : 0;
                if (UnityEngine.Random.value < p) return f;
            }
            return null;
        }

        public static void Delivered(Game g, Order o, bool late, int stars)
        {
            var f = o.friend == null ? null : Array.Find(All, x => x.key == o.friend);
            if (f == null) return;
            if (!f.Known) { meet = f; return; }
            Add(g, f, !late && stars >= 5 ? 5 : late || stars <= 3 ? -3 : 2);
            if (f.Hearts >= 2 && !late) { g.money += 10000; g.dayS.earn += 10000; }
        }

        static Friend meet; // chờ màn rảnh mới mở hộp thoại
        static int knownN = -1;
        public static void Tick(Game g)
        {
            int n = 0;
            foreach (var f in All) if (f.Known) n++;
            if (knownN >= 0 && n > knownN) Food.Init(g.world); // vừa quen qua một sự kiện: thêm nhà vào bản đồ
            knownN = n;
            if (meet == null || g.ui.modal != null || g.ui.minigame != null) return;
            var m = meet; meet = null;
            Meet(g, m);
        }

        // ---------- việc nhờ: mỗi ngày nhiều nhất một người ----------
        public class Errand { public Friend f; public bool cook; public string dish; public List<string> items = new List<string>(); public int pay; public float until; }
        static Errand today;
        static int planDay = -1;
        public static void ResetDay() { today = null; planDay = -1; meet = null; knownN = -1; }

        static readonly string[] Easy = { "com-trang", "rau-muong-xao", "trung-chien", "ca-kho", "thit-kho", "canh-ca-chua-trung", "canh-cai-thit", "ga-kho", "dau-hu-chien" };

        public static Errand Today(Game g)
        {
            if (Life.Today("errand")) return null; // làm xong rồi
            if (planDay == g.day) return today;
            planDay = g.day; today = null;
            var r = new System.Random(g.day * 613 + 7);
            var l = new List<Friend>();
            foreach (var f in All) if (f.Known && f.Hearts >= 2) l.Add(f);
            if (l.Count == 0 || r.NextDouble() > .7) return null;
            var e = new Errand { f = l[r.Next(l.Count)], cook = r.Next(2) == 0 };
            if (e.cook)
            {
                e.dish = Easy[r.Next(Easy.Length)]; e.until = 21;
                e.pay = Mathf.RoundToInt(Kitchen.DishValue(new Dish { rid = e.dish, q = 1 }) * 1.5f / 1000f) * 1000 + 30000;
            }
            else
            {
                var pool = new List<string> { "trung", "thit-heo", "ca", "dau-hu", "rau-muong", "cai", "ca-chua", "tom" };
                int k = 2 + r.Next(2);
                for (int i = 0; i < k; i++) { int j = r.Next(pool.Count); e.items.Add(pool[j]); e.pay += Bag.Defs[Bag.Find(pool[j])].price; pool.RemoveAt(j); }
                e.pay += 35000; e.until = 12;
            }
            return today = e;
        }

        public static string ErrandText(Errand e)
        {
            if (e.cook) return Lang.T("nấu giùm (trước 21h): ") + Kitchen.Get(e.dish)?.name;
            var n = new List<string>();
            foreach (var i in e.items) n.Add(Bag.Defs[Bag.Find(i)].name.ToLower());
            return Lang.T("đi chợ giùm (trước 12h): ") + string.Join(", ", n);
        }

        // câu nói lúc mình ghé (ErrandText ở trên là dòng ghi trong sổ)
        static string Nho(Errand e)
        {
            if (e.cook) return string.Format(Lang.T("Ghé đúng lúc quá, đang tính nhờ nè. Nấu giùm món {0}, đem qua trước 21h nha."), Kitchen.Get(e.dish)?.name.ToLower());
            var n = new List<string>(); foreach (var i in e.items) n.Add(Bag.Defs[Bag.Find(i)].name.ToLower());
            return string.Format(Lang.T("Ghé đúng lúc quá, đang tính nhờ nè. Đi chợ mua giùm {0}, đem về trước 12h nha."), string.Join(", ", n));
        }

        static void DoErrand(Game g, Errand e)
        {
            if (g.Hour >= e.until) { Life.Say(g, e.f.name, e.f.face, e.f.name, Lang.T("Trễ mất rồi. Không sao, để bữa khác nhờ nha.")); return; }
            if (e.cook)
            {
                var d = Kitchen.dishes.Find(x => x.rid == e.dish && x.q > 0);
                if (d == null) { g.ui.Toast(Lang.T("Trong túi chưa có món này (khét thì không tính)")); return; }
                if (--d.n <= 0) Kitchen.dishes.Remove(d);
            }
            else
            {
                foreach (var i in e.items) if (Bag.n[Bag.Find(i)] <= 0) { g.ui.Toast(Lang.T("Còn thiếu ") + Bag.Defs[Bag.Find(i)].name.ToLower()); return; }
                foreach (var i in e.items) Bag.n[Bag.Find(i)]--;
            }
            Life.Mark("errand");
            Life.Pay(g, e.pay);
            Add(g, e.f, e.cook ? 10 : 8);
            Life.Say(g, e.f.name, e.f.face, e.f.name, e.cook ? Lang.T("Thơm quá trời! Gửi tiền nè, đừng có cãi, cầm đi.") : Lang.T("Đủ hết trơn, lựa khéo ghê. Tiền chợ với tiền công đây nha."));
        }

        // ---------- tặng món ----------
        static void Gifts(Game g, Friend f)
        {
            if (Life.Today("gift:" + f.key)) { g.ui.Toast(Lang.T("Hôm nay tặng rồi, mai tặng tiếp")); return; }
            int xo = Bag.Find("xoai");
            if (Kitchen.dishes.Count == 0 && Bag.n[xo] <= 0 && Lam.Goi.Count == 0) { Life.Say(g, f.name, f.face, f.name, f.like, () => g.ui.Toast(Lang.T("Trong túi chưa có món nấu hay trái cây nào để tặng"))); return; }
            g.ui.minigame = new GridShop(g, Lang.T("Tặng ") + f.name, Lang.T("Tặng"), () =>
            {
                var l = new List<GridItem>(); var goi = Lam.Goi;
                for (int i = 0; i < goi.Count; i++) { var m = goi[i]; l.Add(new GridItem { icon = "#lam:" + i, name = Lam.Cua(m.le).ten, desc = Lam.TaGoi(m), act = () => { Lam.Tang(m, f.key); Give(g, f, 6, Lam.Nhan(f.key, m.le)); return null; } }); }
                foreach (var d in Kitchen.dishes)
                {
                    var dd = d;
                    l.Add(new GridItem { icon = Kitchen.DishIcon(d), name = Kitchen.DishName(d), count = d.n, desc = Kitchen.DishDesc(d), act = () =>
                    {
                        if (--dd.n <= 0) Kitchen.dishes.Remove(dd);
                        bool bad = dd.rid == "fail" || dd.q == 0, fav = dd.rid == f.fav || Season.IsDish(dd.rid);
                        Give(g, f, bad ? -4 : fav ? 6 : dd.q == 2 ? 4 : 3, bad ? Lang.T("Ờ... cảm ơn nha. Món này... đậm vị khói ghê.") : Season.IsDish(dd.rid) ? Lang.T("Đúng dịp lễ ăn món này mới ra không khí chớ. Cảm ơn nha!") : fav ? Lang.T("Trời ơi đúng món khoái khẩu! Ai chỉ vậy?") : Lang.T("Nhà nấu hả? Quý quá, cảm ơn nha!"));
                        return null;
                    } });
                }
                if (Bag.n[xo] > 0) l.Add(new GridItem { icon = "xoai", name = Bag.Defs[xo].name, count = Bag.n[xo], desc = Lang.T("Trái cây hái ở Bãi Sông Lau."), act = () => { Bag.n[xo]--; Give(g, f, 3, Lang.T("Xoài thơm nức mũi luôn. Cảm ơn nha!")); return null; } });
                return l;
            });
        }

        internal static void TestGifts(Game g, Friend f) => Gifts(g, f);
        static void Give(Game g, Friend f, int pts, string say)
        {
            Life.Mark("gift:" + f.key);
            g.ui.minigame = null;
            Add(g, f, pts);
            if (pts > 0) Le.Earn(g, Le.TANG);
            Sfx.Play(pts > 0 ? "pick" : "lose");
            bool sad = pts < 0 && Art.Has("people/portraits/portrait-" + f.face + "-sad");
            Life.Say(g, f.name, sad ? f.face + "-sad" : f.face, f.name, say);
        }

        // chuyện riêng kế tiếp: chương 1, 2, 3 cần 1, 3, 5 tim; mỗi ngày một chương
        public static int NextChapter(Friend f)
        {
            for (int i = 1; i <= 3; i++) if (!Game.I.story.done.Contains(f.ev + i)) return i;
            return 0;
        }
        public static bool Ready(Friend f) { int n = NextChapter(f); return n > 0 && f.Hearts >= n * 2 - 1 && !Life.Today("ch:" + f.key); }

        // ---------- ghé nhà ----------
        public static void Visit(Game g, string key)
        {
            var f = Array.Find(All, x => x.key == key);
            if (g.Hour < 7 || g.Hour >= 22) { g.ui.Toast(Lang.T("Giờ này người ta ngủ rồi, ghé lúc 7h–22h thôi")); return; }
            var opts = new List<(string, Action)>();
            int ch = NextChapter(f);
            if (Ready(f)) opts.Add(("★ " + g.story.TitleOf(f.ev + ch), () => { Life.Mark("ch:" + f.key); g.story.Play(f.ev + ch); Add(g, f, 5, true); if (ch == 3) Reward(g, f); }));
            Season.VisitOptions(g, f, opts);
            var er = Today(g);
            bool mine = er != null && er.f == f;
            if (mine) opts.Add((Lang.T("Đưa đồ đã nhờ") + " (" + Data.K(er.pay) + ")", () => DoErrand(g, er)));
            if (RealTime.On && NhaScene.Has(f.key)) opts.Add((Lang.T("Vô nhà chơi"), () => { if (f.Hearts >= 2) NhaScene.Open(g, f.key); else Life.Say(g, f.name, f.face, f.name, Loi.Of(f.key).refuse, () => g.ui.Toast(Lang.T("Thân hơn chút nữa (2 tim) là được mời vô nhà"))); }));
            opts.Add((Lang.T("Tặng món"), () => Gifts(g, f)));
            if (f.Hearts >= 4 && !Life.Today("meal:" + f.key)) opts.Add((Lang.T("Ăn cơm ké"), () =>
            {
                string e = Needs.Eat(40, 4, "vui");
                if (e != null) { g.ui.Toast(e); return; }
                Life.Mark("meal:" + f.key); g.Skip(30);
                Life.Pay(g, 20000);
                Life.Say(g, f.name, f.face, f.name, Lang.T("Ăn thêm chén nữa đi! Nè, cầm hai chục đổ xăng, đừng có từ chối."));
            }));
            opts.Add((Lang.T("Nói chuyện chút"), () =>
            {
                bool first = !Life.Today("chat:" + f.key);
                Life.Mark("chat:" + f.key);
                if (first) Add(g, f, 2);
                Life.Say(g, f.name, f.face, f.name, UnityEngine.Random.value < .25f ? f.like : f.chat[UnityEngine.Random.Range(0, f.chat.Length)]);
            }));
            opts.Add((Lang.T("Chào rồi đi"), null));
            string hi = mine ? Nho(er) : f.Hearts >= 4 ? Lang.T("Tới rồi hả? Vô nhà, vô nhà!") : f.Hearts >= 2 ? Lang.T("Ủa, ghé chơi hả? Mừng ghê.") : Lang.T("A, shipper hôm bữa đây mà. Có chuyện gì không?");
            Life.Ask(g, f.name + " · " + f.Hearts + Lang.T("/5 tim"), f.face, new[] { (f.name, hi) }, opts.ToArray());
        }

        static void Reward(Game g, Friend f)
        {
            if (!Town.furn.Add(f.furn)) return;
            g.ui.Toast(Lang.T("Được tặng: ") + Array.Find(Town.Furn, x => x.id == f.furn)?.name + Lang.T(", đã chở về phòng trọ"));
            Sfx.Play("win");
        }
    }

    // Trang "Hàng xóm": mở bằng nút trái tim trên điện thoại hoặc trong menu tạm dừng
    public class FriendsScreen : IMinigame
    {
        readonly Game g;
        readonly Action back;
        int frames;
        static readonly Color32 Cream = new Color32(255, 238, 212, 255), Plum = new Color32(0x6c, 0x28, 0x34, 255);
        public FriendsScreen(Game g, Action back = null) { this.g = g; this.back = back; }
        public void Key(int n) { if (frames > 1 && (n == -1 || n == -2)) Close(); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; back?.Invoke(); }

        public static void Heart(Canvas32 c, int x, int y, bool full)
        {
            var o = Pal.Outline;
            var a = full ? Pal.RedLight : Plum;
            c.Fill(x + 1, y, 3, 1, o); c.Fill(x + 6, y, 3, 1, o); c.Fill(x, y + 1, 10, 4, o); c.Fill(x + 1, y + 5, 8, 1, o); c.Fill(x + 2, y + 6, 6, 1, o); c.Fill(x + 3, y + 7, 4, 1, o); c.Fill(x + 4, y + 8, 2, 1, o);
            c.Fill(x + 1, y + 1, 3, 3, a); c.Fill(x + 6, y + 1, 3, 3, a); c.Fill(x + 1, y + 2, 8, 2, a); c.Fill(x + 2, y + 4, 6, 1, a); c.Fill(x + 3, y + 5, 4, 1, a); c.Fill(x + 4, y + 6, 2, 1, a);
            if (full) c.Fill(x + 2, y + 1, 1, 1, Pal.White);
        }

        public void Draw(Ui u, float dt)
        {
            frames++;
            if (frames > 1 && (Inp.Down(K.Esc) || Inp.Down(K.Tab))) { Close(); return; }
            var c = u.c;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200));
            GridShop.Wood(c, 40, 8, 560, 344);
            c.TextOutlined(u.F12, Lang.T("Hàng xóm"), 56, 14, Pal.White, 0);
            c.TextOutlined(u.F10, Lang.T("Tiền trọ: ") + Rent.Status(g), 584, 16, Pal.WallYLight, 2);
            var er = Friends.Today(g);
            for (int i = 0; i < Friends.All.Length; i++)
            {
                var f = Friends.All[i];
                int y = 36 + i * 57;
                GridShop.Slot(c, new RectInt(52, y, 52, 52), false);
                bool k = f.Known;
                var im = Art.Img("people/portraits/portrait-" + f.face);
                for (int yy = 0; yy < 44; yy++)
                    for (int xx = 0; xx < 44; xx++)
                    {
                        var p = im.px[(yy + 8) * im.w + xx + 18]; // khuôn mặt, giữ 1x
                        if (p.a > 0) c.Put(56 + xx, y + 4 + yy, k ? p : new Color32(0x4a, 0x1c, 0x24, 255));
                    }
                if (!k)
                {
                    c.TextOutlined(u.F12, "???", 114, y + 4, Pal.ConcreteLight, 0);
                    c.TextOutlined(u.F10, Lang.T("Chưa quen. Chạy đơn vài bữa là gặp: ") + Maps.All[f.map].name, 114, y + 24, Cream, 0);
                    continue;
                }
                c.TextOutlined(u.F12, f.name, 114, y + 1, Pal.White, 0);
                for (int h = 0; h < 5; h++) Heart(c, 214 + h * 13, y + 5, h < f.Hearts);
                c.TextOutlined(u.F10, f.Pts + "/100", 284, y + 2, Pal.ConcreteLight, 0);
                c.TextOutlined(u.F10, f.map == Maps.cur ? Friends.House(f)?.addr ?? "" : Maps.All[f.map].name, 584, y + 2, Cream, 2);
                bool mine = er != null && er.f == f;
                string a = mine ? Lang.T("Nhờ hôm nay: ") + Friends.ErrandText(er) + " · " + Data.K(er.pay)
                    : Season.SceneHint(f) is string sh ? sh : Friends.Ready(f) ? Lang.T("★ Có chuyện muốn kể, ghé nhà nha") : f.Hearts >= 2 ? Lang.T("Thích món: ") + Kitchen.Get(f.fav)?.name : Lang.T("Thích món gì ta? Thân hơn mới biết.");
                c.TextOutlined(u.F10, u.Fit(u.F10, a, 468), 114, y + 19, mine ? Pal.WallYLight : Cream, 0);
                int nx = Friends.NextChapter(f);
                c.TextOutlined(u.F10, nx == 0 ? Lang.T("Đã nghe hết chuyện 3/3") : Lang.T("Đã nghe chuyện ") + (nx - 1) + "/3 · " + Lang.T("chuyện kế cần số tim: ") + (nx * 2 - 1), 114, y + 35, Pal.ConcreteLight, 0);
            }
            var br = new RectInt(Ui.SW / 2 - 70, 325, 140, 20);
            GridShop.WoodBtn(c, br, Inp.Over(br));
            c.TextOutlined(u.F10, Lang.T("Đóng (Enter)"), Ui.SW / 2, 327, Pal.White);
            if (frames > 1 && Inp.ClickIn(br)) Close();
        }
    }
}
