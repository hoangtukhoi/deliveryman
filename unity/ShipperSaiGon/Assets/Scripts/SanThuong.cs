// Sân thượng khu trọ (bản 2.1 đợt 4): từ phòng leo lên, khỏi ra đường. Không có việc nào bắt buộc, để đó bao lâu cũng không hư.
//   Tám chậu đất: gieo rau (nấu ăn, cho bà con) và bông (lần đầu trổ thì đem chậu về phòng trưng). Cây lớn theo giờ thật, tưới hay mưa thì lớn lẹ hơn, không tưới cũng không chết, chín rồi thì chờ mình hái.
//   Dây phơi đồ, mưa thì rút giùm Dì Nga. Bà con lên hóng mát theo giờ. Mèo nhà đi theo. Chiếu để nằm ngó mây, tối thì ngắm sao (SaoTroi.cs). Bữa cúp điện thì cả xóm lên ngồi (CupDien.cs).
// Lưu trong Life: "st" đã có chìa khóa, "st_n" mấy lần lên, "vp" mua thêm mấy chậu; chậu i: "vc<i>" cây gì (hàng trong st-cay + 1), "vg<i>" lớn tới đâu (phần mười phút), "vu<i>" tính tới phút nào,
//   "vw<i>" đất còn ẩm tới phút nào, "vr<i>" đã ra lại mấy lứa; "vh_n" tổng số lần hái, "vh:<hàng>" từng cây; "gd" đang phơi đồ, "gd_at" phơi từ phút nào, "gd_k" bộ đồ; "sn:<người>" đã nghe mấy câu.
// Hình: LimeZu Modern Exteriors ghép bằng art/src/make_santhuong_v21.py. Code chỉ vẽ màu trời, sao, trăng và lớp tối.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Crop { public string id, name, say; public int row, seed, min, need, again, get = 1; public bool Flower => row >= 7; }

    public static class Roof
    {
        public const int POTS = 8, FREE = 3, WET = 340, DRY = 40; static readonly int[] PotPrice = { 0, 0, 0, 30000, 40000, 50000, 60000, 70000 };
        public static bool On(Game g) => RealTime.On && g != null && !g.challenge && !g.trial && Art.Has("props/st-nen");
        public static bool Open => Life.N("st") > 0;

        public static Crop[] All => _All.V;
        static readonly Tr<Crop[]> _All = new Tr<Crop[]>(() => new[]
        {
            new Crop { row = 3, id = "rau-muong", name = Lang.T("Rau muống"), seed = 3000, min = 240, need = 0, again = 2, get = 2, say = Lang.T("Cắt chừa gốc thì nó ra thêm hai lứa nữa.") },
            new Crop { row = 0, id = "cai", name = Lang.T("Cải"), seed = 4000, min = 360, need = 0, get = 2, say = Lang.T("Dễ trồng, lên đều. Mới tập thì cứ trồng cải trước.") },
            new Crop { row = 7, id = "st-vantho", name = Lang.T("Vạn thọ"), seed = 6000, min = 500, need = 0, say = Lang.T("Vàng rực, để đâu cũng sáng góc đó.") },
            new Crop { row = 5, id = "ca-chua", name = Lang.T("Cà chua"), seed = 6000, min = 600, need = 2, again = 2, get = 3, say = Lang.T("Ra trái từng chùm, hái xong còn ra nữa.") },
            new Crop { row = 9, id = "st-maoga", name = Lang.T("Mào gà"), seed = 6000, min = 600, need = 3, say = Lang.T("Đỏ y như cái mồng con Đại Ca nhà Chú Năm.") },
            new Crop { row = 4, id = "kho-qua", name = Lang.T("Khổ qua"), seed = 6000, min = 640, need = 4, again = 2, get = 3, say = Lang.T("Đắng mà ăn quen rồi thì nhớ.") },
            new Crop { row = 1, id = "toi", name = Lang.T("Tỏi"), seed = 5000, min = 800, need = 6, get = 5, say = Lang.T("Một chậu xài được cả chục bữa xào.") },
            new Crop { row = 11, id = "st-daubiec", name = Lang.T("Đậu biếc"), seed = 8000, min = 700, need = 7, say = Lang.T("Bông pha nước ra màu xanh, vắt chanh vô thì thành tím.") },
            new Crop { row = 6, id = "gung", name = Lang.T("Gừng"), seed = 5000, min = 900, need = 8, get = 5, say = Lang.T("Củ nằm dưới đất, trên chỉ thấy lá. Phải ráng chờ.") },
            new Crop { row = 8, id = "st-lai", name = Lang.T("Lài"), seed = 8000, min = 800, need = 10, say = Lang.T("Tối mới thơm. Đi ngang là biết liền.") },
            new Crop { row = 2, id = "bi-do", name = Lang.T("Bí đỏ"), seed = 10000, min = 1360, need = 12, get = 2, say = Lang.T("Lâu nhất đám, mà nấu được nguyên nồi súp.") },
            new Crop { row = 10, id = "st-layon", name = Lang.T("Lay ơn"), seed = 10000, min = 900, need = 14, say = Lang.T("Nở từ dưới lên trên, mỗi bữa một nấc.") },
            new Crop { row = 12, id = "st-huongduong", name = Lang.T("Hướng dương"), seed = 12000, min = 1200, need = 18, say = Lang.T("Cao nghều, ngó đâu cũng thấy nó trước.") },
        });
        public static Crop ByRow(int row) => Array.Find(All, c => c.row == row);
        /// <summary>sáu chậu bông đem về phòng trưng được (set "st": không bán ở chợ, không tính vào kỷ vật)</summary>
        public static FurnDef[] Goods()
        {
            FurnDef B(string id, string name, string desc) => new FurnDef { id = id, set = "st", gift = true, name = name, desc = desc };
            return new[]
            {
                B("st-vantho", Lang.T("Chậu vạn thọ"), Lang.T("Chậu bông đầu tiên tự tay trồng trên sân thượng.")), B("st-lai", Lang.T("Chậu lài"), Lang.T("Khuya mở cửa phòng ra là nghe mùi.")),
                B("st-maoga", Lang.T("Chậu mào gà"), Lang.T("Chú Năm coi xong nói giống y cái mồng của Đại Ca.")), B("st-layon", Lang.T("Chậu lay ơn"), Lang.T("Nở tới nấc trên cùng rồi mới chịu đem xuống phòng.")),
                B("st-daubiec", Lang.T("Chậu đậu biếc"), Lang.T("Hái vài bông pha được bình nước xanh biếc.")), B("st-huongduong", Lang.T("Chậu hướng dương"), Lang.T("Để gần cửa sổ, sáng nào nó cũng quay mặt ra ngoài.")),
            };
        }

        // ---------- chậu ----------
        public static int Pots => Mathf.Clamp(FREE + Life.N("vp"), FREE, POTS);
        public static int NextPrice => Pots < POTS ? PotPrice[Pots] : 0;
        public static Crop At(int i) { int k = Life.N("vc" + i); return k == 0 ? null : ByRow(k - 1); }
        public static bool Wet(int i) => Life.N("vw" + i) > RealTime.Min;
        public static float Frac(int i) { var c = At(i); return c == null ? 0 : Mathf.Clamp01(Life.N("vg" + i) / (c.min * 10f)); }
        public static bool Ripe(int i) => At(i) != null && Frac(i) >= 1;
        /// <summary>còn mấy phút thật nữa thì hái được (tính cả lúc đất ẩm)</summary>
        public static int LeftMin(int i)
        {
            var c = At(i); if (c == null) return 0; int rem = Mathf.Max(0, c.min * 10 - Life.N("vg" + i)), wet = Mathf.Max(0, Life.N("vw" + i) - RealTime.Min); return rem <= wet * 16 ? Mathf.CeilToInt(rem / 16f) : wet + Mathf.CeilToInt((rem - wet * 16) / 10f);
        }
        /// <summary>cột hình: 0 đất, 1 nhỏ, 2 vừa, 3 hái được</summary>
        public static int Stage(int i) { float f = Frac(i); return At(i) == null || f < .08f ? 0 : f < .42f ? 1 : f < 1 ? 2 : 3; }
        public static void Sync()
        {
            int now = RealTime.Min;
            for (int i = 0; i < Pots; i++)
            {
                if (At(i) == null) continue; int u = Life.N("vu" + i), m = now - u; if (m == 0) continue; Life.Set("vu" + i, now); if (m < 0) continue; // máy chỉnh lùi giờ: tính lại từ bây giờ
                int wet = Mathf.Clamp(Mathf.Min(now, Life.N("vw" + i)) - u, 0, m); Life.Set("vg" + i, Mathf.Min(99999, Life.N("vg" + i) + (m - wet) * 10 + wet * 16));
            }
        }
        public static bool CanSeed(Crop c) => Life.N("vh_n") >= c.need;
        public static int Empty { get { for (int i = 0; i < Pots; i++) if (At(i) == null) return i; return -1; } }
        public static int EmptyN { get { int n = 0; for (int i = 0; i < Pots; i++) if (At(i) == null) n++; return n; } }
        public static int RipeN { get { int n = 0; for (int i = 0; i < Pots; i++) if (Ripe(i)) n++; return n; } }
        public static int DryN { get { int n = 0; for (int i = 0; i < Pots; i++) if (At(i) != null && !Ripe(i) && !Wet(i)) n++; return n; } }
        /// <summary>gieo rồi tưới luôn</summary>
        public static bool Plant(Game g, int i, Crop c)
        {
            if (i < 0 || i >= Pots || At(i) != null || !CanSeed(c) || !Life.Spend(g, c.seed)) return false;
            Life.Set("vc" + i, c.row + 1); Life.Set("vg" + i, 0); Life.Set("vu" + i, RealTime.Min); Life.Set("vw" + i, RealTime.Min + WET); Life.Del("vr" + i); Life.Add("vg_n"); return true;
        }
        public static int Water() { int n = 0; Sync(); for (int i = 0; i < Pots; i++) if (At(i) != null && !Ripe(i) && !Wet(i)) { Life.Set("vw" + i, RealTime.Min + WET); n++; } return n; }
        static void Rain() { Sync(); for (int i = 0; i < Pots; i++) if (At(i) != null && Life.N("vw" + i) < RealTime.Min + WET - 20) Life.Set("vw" + i, RealTime.Min + WET); }
        /// <summary>hái một chậu: câu báo, null nếu không hái được (túi đầy)</summary>
        public static string Pick(Game g, int i)
        {
            var c = At(i); if (c == null || !Ripe(i)) return null; string s; int n0 = Life.N("vh_n");
            if (c.Flower)
            {
                if (!Town.Has(c.id)) { Town.furn.Add(c.id); Room.AutoPlace(c.id); s = string.Format(Lang.T("{0} trổ rồi, đem nguyên chậu xuống phòng trưng."), c.name) + Room.GiftNote(c.id); }
                else { int v = c.seed * 3; Life.Pay(g, v); s = string.Format(Lang.T("Sạp hoa đầu hẻm lấy bó {0}, trả {1}."), c.name.ToLower(), Data.K(v)); }
            }
            else { int b = Bag.Find(c.id); if (Bag.Put(g, b, c.get) != null) return null; s = Bag.Defs[b].per > 1 ? string.Format(Lang.T("Nhổ được một túi {0}."), c.name.ToLower()) : string.Format(Lang.T("Hái được {0} {1}."), c.get, c.name.ToLower()); }
            Life.Add("vh:" + c.row); int n = Life.Add("vh_n");
            if (Life.N("vr" + i) < c.again) { Life.Add("vr" + i); Life.Set("vg" + i, c.min * 4); Life.Set("vu" + i, RealTime.Min); } else { Life.Del("vc" + i); Life.Del("vg" + i); Life.Del("vr" + i); Life.Del("vw" + i); }
            foreach (var k in All) if (k.need > n0 && k.need <= n) g.ui.Toast(Lang.T("Có thêm hạt giống: ") + k.name);
            return s;
        }
        public static bool BuyPot(Game g) { if (Pots >= POTS || !Life.Spend(g, NextPrice)) return false; Life.Add("vp"); return true; }

        // ---------- dây phơi ----------
        public static bool Hung => Life.N("gd") > 0;
        public static bool DryNow => Hung && RealTime.Min - Life.N("gd_at") >= DRY;
        public static int DryLeft => Mathf.Clamp(DRY - (RealTime.Min - Life.N("gd_at")), 0, DRY);
        public static bool CanHang(Game g) => !Hung && !Life.Today("gd") && g.Hour >= 5.5f && g.Hour < 17 && !g.weather.Raining;
        public static bool NgaLine(Game g) => g.Hour >= 6.5f && g.Hour < 17.5f && !Life.Today("gdnga");

        /// <summary>gọi theo nhịp của Chợ Đồ Cũ (Market.Step), ở phòng hay ngoài đường đều chạy</summary>
        public static void Tick(Game g)
        {
            if (!On(g)) return;
            if (!Open && g.day >= 2 && g.Hour >= 6 && g.Hour < 23) { Life.Set("st", 1); g.ui.Notify(Lang.T("Dì treo chìa khóa sân thượng ở cửa phòng con đó. Trên đó mát, có mấy chậu đất dì bỏ không, con thích thì trồng rau trồng bông gì cũng được."), Lang.T("Dì Nga")); }
            if (!Open) return; Sync();
            if (g.weather.Raining) { Rain(); if (Hung) Life.Set("gd_at", RealTime.Min); }
        }
        /// <summary>mở lại game: trên sân thượng có gì mới</summary>
        public static Guests.Row AwayRow(Game g)
        {
            if (!On(g) || !Open) return null; Sync(); int n = RipeN; if (n == 0) return null; var l = new List<string>(); for (int i = 0; i < Pots; i++) if (Ripe(i) && !l.Contains(At(i).name.ToLower())) l.Add(At(i).name.ToLower());
            return new Guests.Row { icon = "props/room2-kv-binhtuoi", title = Lang.T("Sân thượng"), text = string.Format(Lang.T("Hái được rồi: {0}."), string.Join(", ", l)) };
        }

        // ---------- ai lên hóng mát lúc mấy giờ ----------
        public class Nb { public string key, dark, gift; public (float a, float b)[] at; public string[] say, gifts; public Func<Game, bool> can; public Guest G => Array.Find(Guests.All, t => t.key == key); }
        static (float, float)[] H(params float[] h) { var l = new (float, float)[h.Length / 2]; for (int i = 0; i < l.Length; i++) l[i] = (h[i * 2], h[i * 2 + 1]); return l; }
        public static Nb[] Folk => _Folk.V;
        static readonly Tr<Nb[]> _Folk = new Tr<Nb[]>(() => new[]
        {
            new Nb { key = "nga", at = H(5.5f, 8, 16.5f, 18.5f), say = new[] { Lang.T("Sáng sớm lên đây mát rượi. Dì phơi đồ xong là đứng ngó xóm một chút rồi mới xuống."), Lang.T("Nước trong mấy cái thùng xanh dì hứng sẵn đó. Con múc tưới cây cứ tưới, khỏi hỏi."), Lang.T("Bữa nào mưa mà thấy đồ dì còn trên dây thì rút giùm dì nghen. Dì hay quên lắm.") },
                dark = Lang.T("Cúp điện vầy mà vui. Hồi chưa có điện, tối nào xóm mình cũng ra ngồi vầy nè."), gift = Lang.T("Con trồng đó hả? Xanh mướt luôn. Chiều dì nấu canh, con xuống lấy một tô.") },
            new Nb { key = "nam", at = H(5, 7), say = new[] { Lang.T("Con gà nhà chú gáy sớm quá, chú lên đây cho tỉnh ngủ. Nó cũng đòi theo mà chú không cho."), Lang.T("Chú tập tay chân mười phút là khỏe cả ngày. Con làm thử không?"), Lang.T("Ngó kìa, mấy con bồ câu ngày nào cũng đúng giờ đó là đáp xuống."), Lang.T("Hôm bữa thằng Long ngồi đây chỉ cách luộc gà. Chú phải ẵm Đại Ca xuống nhà liền.") },
                dark = Lang.T("Chú mới coi lại chuồng gà rồi. Tối hù vầy mà Đại Ca tưởng gần sáng, gáy um sùm."), gift = Lang.T("Cái này chú ăn một nửa, nửa kia để dành cho Đại Ca. Nó kén ăn lắm đó.") },
            new Nb { key = "long", at = H(13, 15, 21, 23), say = new[] { Lang.T("Trưa nắng quá tui xin Dì Nga lên đây ngồi ké. Núp dưới mái cầu thang mà còn mát hơn phòng tui."), Lang.T("Tắt app lên đây ngồi nửa tiếng, khỏe ghê ông."), Lang.T("Đứng trên này ngó xuống xe chạy như đồ chơi ha ông."), Lang.T("Ông cứ luộc thử một con gà đi, khỏi cần chặt, để nguội rồi ngồi xé từ từ coi nó ngon cỡ nào. Nói nhỏ thôi, Chú Năm nghe được là chú la đó."), Lang.T("Bữa nào rảnh qua phòng tui. Cứ tới tự nhiên, tui tiếp. Phòng có một cái ghế thôi, ai tới trước ngồi trước.") },
                dark = Lang.T("Cúp điện mà điện thoại tui còn chín phần trăm pin. Thôi tắt luôn, ngồi nói chuyện chơi."), gift = Lang.T("Cho tui thiệt hả? Tối tui bỏ vô mì gói, bữa nay ăn sang."),
                gifts = new[] { Lang.T("Đó, mình ăn cơm thì cũng phải cho thằng em mình tí rau tí bún chớ. Sống vậy là được đó ông."), Lang.T("Ông ăn chén cơm mà nhớ chia thằng em ông chén cháo, vậy là quý rồi. Bữa sau tới phiên tui.") } },
            new Nb { key = "ut", at = H(16, 18), say = new[] { Lang.T("Đất trong chậu khô quá là cây nó còi. Tưới lúc chiều mát vầy là đúng bài đó con."), Lang.T("Cô mà có cái sân thượng vầy là cô trồng kín luôn, khỏi ra chợ."), Lang.T("Rau muống cắt chừa gốc, vài bữa nó ra nữa. Đừng có nhổ hết nghen.") },
                dark = Lang.T("Nồi cá cô kho nửa chừng thì cúp điện. May mà bếp ga, chớ không là bỏ nguyên nồi."), gift = Lang.T("Rau nhà trồng, khỏi lo thuốc men. Con mát tay hơn thằng con cô nhiều.") },
            new Nb { key = "tit", at = H(16, 18.5f), say = new[] { Lang.T("Em thả diều trên này nè anh, mà dây diều mắc cái ăng ten hoài. Anh đừng méc Dì Nga nha."), Lang.T("Em đếm được ba con bồ câu. Có một con đi cà nhắc, em đặt tên nó là Đại Úy."), Lang.T("Anh ơi, đứng đây la lớn mẹ em ở nhà có nghe hông?") },
                dark = Lang.T("Cúp điện là khỏi làm bài tập, đã ghê!"), gift = Lang.T("Rau hả anh? Em hổng thích ăn rau. Mà thôi em đem về cho mẹ, mẹ khen em ngoan.") },
            new Nb { key = "sau", at = H(16.5f, 18), say = new[] { Lang.T("Leo lên tới đây ông nghỉ ba bận. Mà có gió vầy cũng đáng."), Lang.T("Hồi ông mới về xóm, đứng đây còn thấy tới mé sông. Giờ toàn nhà với nhà."), Lang.T("Con ngó hướng mặt trời lặn kìa. Chiều nào ông cũng lên coi.") },
                dark = Lang.T("Khỏi rọi đèn làm chi con. Ngồi một chút quen mắt là thấy hết à."), gift = Lang.T("Răng ông yếu rồi, rau non vầy ông mới nhai được. Cảm ơn con nghen.") },
            new Nb { key = "coba", at = H(17.2f, 18.6f), say = new[] { Lang.T("Cô leo lên ngồi cho ráo mồ hôi. Dì Nga nói cứ lên, khỏi xin."), Lang.T("Đứng đây cô chỉ được hết mấy con đường cô đi trong ngày. Ngó vậy chớ dài lắm con."), Lang.T("Có gió là cô phải dằn xấp vé lại. Bay tờ nào là cô chạy theo tờ đó.") },
                dark = Lang.T("Cô tính về mà tối quá không thấy đường. Ngồi đây chút, cô còn bảy tờ nè con."), gift = Lang.T("Cho cô hả? Vậy chiều nay khỏi ghé chợ rồi. Cô cảm ơn con nghen.") },
            new Nb { key = "phuc", at = H(17, 18.5f), say = new[] { Lang.T("Chờ thêm năm phút nữa thôi, trời chuyển qua màu cam là anh bấm máy."), Lang.T("Chiều nắng xiên vô dây phơi đồ, coi vậy mà lên hình đẹp lắm em."), Lang.T("Em đứng ngay mép nắng đó, khoan nhúc nhích. Rồi, xong, đẹp.") },
                dark = Lang.T("Cả khu tối om vầy mấy năm mới có một bữa. Anh mở máy phơi sáng ba chục giây, coi ra cái gì."), gift = Lang.T("Khoan cất, để anh chụp bó rau này cái đã. Tươi quá.") },
            new Nb { key = "bena", at = H(17, 19), say = new[] { Lang.T("Chú ơi, con ngó thấy nhà con nè! Trên nóc có con mèo nằm đó."), Lang.T("Con tưới cây phụ chú nha. Tưới cái lá hay tưới cái đất hả chú?"), Lang.T("Mấy cái bông này tối có ngủ hông chú?") },
                dark = Lang.T("Con hổng sợ tối đâu. Chú có sợ hông?"), gift = Lang.T("Con đem về khoe mẹ. Con nói con trồng chung với chú được hông?") },
            new Nb { key = "my", at = H(18, 21), say = new[] { Lang.T("Ký túc xá em có sân thượng mà khóa hoài. Ở đây sướng ghê, có gió có mèo."), Lang.T("Em gọi về nhà, má nghe tiếng gió cứ hỏi em đang ở đâu. Em nói ở trên nóc, má la quá trời."), Lang.T("Quê em giờ này tối thui, nghe toàn tiếng ếch. Ở đây nghe tiếng xe, riết cũng quen.") },
                dark = Lang.T("Cúp điện nhìn giống quê em ghê. Thêm tiếng ếch nữa là đủ."), gift = Lang.T("Em đem về phòng nấu mì cho bốn đứa ăn chung. Cảm ơn anh nha!") },
            new Nb { key = "duy", at = H(19, 22.5f), say = new[] { Lang.T("Em lên đây tập cho khỏi ồn hàng xóm. Ai dè hàng xóm mở cửa sổ ra nghe."), Lang.T("Ngồi trên này tự nhiên ra được câu đầu bài mới. Để em ghi lại, lát là quên liền."), Lang.T("Gió lớn quá, thùng đàn kêu ù ù luôn.") },
                dark = Lang.T("Cúp điện thì khỏi cần loa. Ai muốn nghe gì em đàn, trật thì ráng chịu nha."), gift = Lang.T("Em đang hết tiền cuối tháng nè anh. Có rau là em sống được tới thứ Sáu.") },
            new Nb { key = "rau", at = H(19, 21), say = new[] { Lang.T("Gió này là gió ngoài sông thổi vô. Ngửi là biết liền, có mùi bùn."), Lang.T("Đứng cao vầy thấy trời rộng ghê. Leo mệt mà đáng."), Lang.T("Sao ít nháy là trên cao ít gió, mai trời êm. Đi câu được đó con.") },
                dark = Lang.T("Trên ghe chú tối nào cũng tối hù vầy, quen rồi."), gift = Lang.T("Cái này mà nấu với cá lóc là hết sẩy. Bữa nào con câu được cá thì qua chú.") },
            new Nb { key = "leu", at = H(19, 22), can = g => RealTime.FullMoon(g.day), say = new[] { Lang.T("Trăng bữa nay tròn ghê. Trên hồ giờ chắc sáng trưng."), Lang.T("Con trải chiếu nằm ngửa ra mà ngó. Ngồi ngước lên mỏi cổ lắm."), Lang.T("Ở đây mà dựng được cái lều là chú ở luôn.") },
                dark = Lang.T("Tắt hết đèn là thấy nhiều sao vậy đó. Con thấy dải mờ mờ kia không, sông Ngân đó."), gift = Lang.T("Đem lên hồ nấu nồi canh là ấm bụng cả đêm. Chú cảm ơn nghen.") },
            new Nb { key = "thao", at = H(20, 22.5f), say = new[] { Lang.T("Ngồi văn phòng cả ngày, lên đây mới biết bữa nay có trăng."), Lang.T("Trên này điện thoại có một vạch sóng à. Sếp gọi không được, chị mừng."), Lang.T("Em trồng mấy chậu này hả? Chị nuôi cây xương rồng mà nó còn chết.") },
                dark = Lang.T("Đang họp online thì cúp điện. Chị mừng gần chết."), gift = Lang.T("Tối nay chị khỏi đặt đồ ăn rồi. Để chị luộc, luộc thì chị biết.") },
            new Nb { key = "mai", at = H(21, 23), say = new[] { Lang.T("Chị lên đây cho mắt nghỉ. Ngó màn hình riết, thấy cái gì cũng muốn canh cho thẳng hàng."), Lang.T("Khách đòi màu xanh giống bầu trời ban đêm. Chị lên chụp gửi ổng luôn cho lẹ."), Lang.T("Ngồi chỗ này không ai kêu chị sửa bài. Đã ghê.") },
                dark = Lang.T("Chị vừa bấm lưu xong là cúp. Hên vậy chắc mai phải mua tờ vé số."), gift = Lang.T("Rau tươi quá trời. Tối chị nấu liền, cảm ơn em nha.") },
            new Nb { key = "lan", at = H(22, 24.5f), say = new[] { Lang.T("Xóm ngủ hết rồi, còn có hai ô cửa sổ sáng. Tui đang đoán trong đó người ta làm gì."), Lang.T("Tui lên đây kiếm câu kết cho bài thơ. Ngồi nãy giờ kiếm được ba con muỗi."), Lang.T("Anh ngó cái dây phơi đi, đồ bay bay y như có người đứng đó. Vậy là tui có bài mới rồi.") },
                dark = Lang.T("Tối vầy không viết được thì tui đọc thuộc lòng. Anh nghe thử hai câu hông?"), gift = Lang.T("Rau nhà trồng hả? Cảm ơn anh nha, tối tui nấu canh.") },
            new Nb { key = "tu", at = H(24, 27), say = new[] { Lang.T("Suỵt. Anh lên hóng gió chút thôi. Gió thổi xuyên qua anh luôn nè."), Lang.T("Hồi anh còn chạy đơn, đứng đây thấy có mấy chục ngọn đèn. Giờ sáng quá, nhìn muốn chói mắt."), Lang.T("Em chưa ngủ hả? Anh thì khỏi, anh ngủ đủ rồi.") },
                dark = Lang.T("Tối vầy mới đúng cái phố hồi đó của anh. Để anh đi dạo một vòng, có điện lại là anh về."), gift = Lang.T("Thơm quá. Anh ngửi thôi, chớ ăn vô là nó rớt xuống đất.") },
        });
        /// <summary>mấy người này ở ngay xóm trọ, chưa từng ghé phòng thì cũng gặp được trên sân thượng</summary>
        static bool Known(Nb n) => n.key == "nga" || n.key == "ut" || n.key == "tit" || n.key == "long" || n.key == "sau" || n.key == "duy" || (n.G?.N ?? 0) > 0;
        public static List<Nb> Around(Game g, bool dark)
        {
            float h = g.Hour; var l = new List<Nb>(); foreach (var n in Folk) { if (n.G == null || !Known(n) || Guests.Now?.key == n.key) continue; if (dark) { if (n.key != "tu" || n.G.N > 0) l.Add(n); continue; } if (n.can != null && !n.can(g)) continue; foreach (var (a, b) in n.at) if (h >= a && h < b) { l.Add(n); break; } } return l;
        }
        public static float Until(Nb n, float h) { foreach (var (a, b) in n.at) if (h >= a && h < b) return b; return 0; }
        public static readonly string[] GiveIds = { "rau-muong", "cai", "ca-chua", "kho-qua", "bi-do" };
    }

    // ---------- cảnh sân thượng ----------
    public class RoofScene
    {
        class Thing { public string name; public Func<string> verb, more; public RectInt rect; public Vector2 stand; public Action act; public Func<bool> on; public float r = 26; }
        class P { public Roof.Nb n; public Guest t; public Vector2 pos, spot; public int dir, seat = -1; public bool sit, leaving, talked; public List<Vector2> way; public int wi; public float anim, ask; }
        class Cat { public string id; public Vector2 p, to; public List<Vector2> way; public int wi, row = Cats.SIT; public float t, left, hop = -1; public bool flip, wall; public Vector2 from; }
        class Bird { public int k; public Vector2 p, from; public float t, hop = -1, away; public bool flip; }
        readonly Game g; readonly HomeScene home; readonly List<Thing> things = new List<Thing>(); readonly List<P> folk = new List<P>(); readonly List<Cat> cats = new List<Cat>(); readonly List<Bird> birds = new List<Bird>();
        float x = 111, y = 210, animT, T, doT, door = .9f, stuck, comeT, npcT = 2; int dir = TopView.DOWN; Vector2? goal; List<Vector2> way; int wayI; Vector2 wayTo; Thing pending, near; HomeScene.Doing doing; Vector2 back; RectInt labelR;
        public bool snap; static int keepMin = -999; static readonly List<string> keep = new List<string>();
        static readonly Vector2 DoorAt = new Vector2(111, 208);
        // chỗ đứng, chỗ ngồi của bà con (toạ độ màn); seat: 0, 1 = hai cái ghế xếp
        static readonly (float x, float y, int dir, int seat)[] Spots = { (172, 281, TopView.DOWN, 0), (272, 281, TopView.DOWN, 1), (330, 200, TopView.UP, -1), (358, 306, TopView.LEFT, -1), (126, 306, TopView.RIGHT, -1), (596, 262, TopView.LEFT, -1), (520, 226, TopView.UP, -1), (330, 268, TopView.DOWN, -1) };
        static readonly int[] PX = { 408, 456, 504, 552, 408, 456, 504, 552 }, PY = { 272, 272, 272, 272, 320, 320, 320, 320 };
        static readonly RectInt DownBtn = new RectInt(548, 6, 84, 20), PhoneBtn = new RectInt(548, 34, 84, 20);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { nen = xa = cua = null; tum = null; cay = dos = null; bird = null; baseBuf = null; shade = null; baseSig = shadeSig = -1; keepMin = -999; keep.Clear(); }

        public RoofScene(Game g, HomeScene home)
        {
            this.g = g; this.home = home; Load(); Sky.Load(); Roof.Sync(); Toys.Leave(); int first = Life.Add("st_n");
            Build(); Crowd();
            foreach (var c in Cats.All) if (cats.Count < 3 && Cats.Home(c)) cats.Add(new Cat { id = c.id, p = Any(DoorAt, 60), left = 1 + UnityEngine.Random.value * 4 });
            for (int i = 0; i < 3; i++) birds.Add(new Bird { k = i % 2, p = new Vector2(300 + i * 34 + UnityEngine.Random.Range(-10, 10), 210 + UnityEngine.Random.Range(-14, 20)), t = UnityEngine.Random.value * 9, flip = i == 1 });
            if (first == 1) Life.Say(g, Lang.T("Sân thượng khu trọ"), "di-nga", Lang.T("Dì Nga"), Lang.T("Sân thượng của dãy trọ mình đây con. Ba chậu này của con đó, trồng gì thì trồng, nước thì múc trong thùng xanh. Tối trải chiếu nằm ngó sao mát lắm."));
        }

        // ---------- mấy chỗ xài được ----------
        void Build()
        {
            things.Clear();
            things.Add(new Thing { name = "cua", verb = () => Lang.T("Xuống phòng"), rect = new RectInt(88, 130, 46, 66), stand = DoorAt, act = () => home.LeaveRoof() });
            things.Add(new Thing { name = "thung", verb = () => Roof.DryN > 0 ? Lang.T("Múc nước tưới cây") : Lang.T("Rửa tay"), rect = new RectInt(150, 144, 60, 62), stand = new Vector2(180, 224), act = Water });
            things.Add(new Thing { name = "chieu", verb = () => Sky.Night(g.Hour % 24) ? Lang.T("Nằm ngắm sao") : Lang.T("Nằm ngó mây"), rect = new RectInt(40, 236, 64, 64), stand = new Vector2(112, 276), r = 34, act = Lie });
            for (int k = 0; k < 2; k++) { int s = k; float cx = Spots[k].x; things.Add(new Thing { name = "ghe" + k, verb = () => Lang.T("Ngồi"), rect = new RectInt((int)cx - 14, 242, 28, 38), stand = new Vector2(cx, 298), on = () => !folk.Exists(p => p.seat == s), act = () => SitChair(s) }); }
            things.Add(new Thing { name = "den", verb = () => LampOn ? Lang.T("Tắt đèn") : Lang.T("Thắp đèn"), rect = new RectInt(208, 240, 28, 54), stand = new Vector2(222, 308), act = () => { Life.Set("st_den", LampOn ? 2 : 1); Sfx.Play("click", .8f, LampOn ? 1.3f : .8f); } });
            things.Add(new Thing { name = "day", verb = LineVerb, more = LineMore, rect = new RectInt(352, 164, 128, 76), stand = new Vector2(370, 248), r = 30, on = () => Roof.Hung || Roof.CanHang(g), act = Line });
            things.Add(new Thing { name = "daynga", verb = () => Lang.T("Rút đồ giùm Dì Nga"), rect = new RectInt(216, 164, 128, 76), stand = new Vector2(290, 250), r = 34, on = () => g.weather.Raining && Roof.NgaLine(g), act = NgaLine });
            for (int i = 0; i < Mathf.Min(Roof.POTS, Roof.Pots + 1); i++) { int k = i; things.Add(new Thing { name = "chau" + i, verb = () => PotVerb(k), more = () => PotMore(k), rect = new RectInt(PX[i] - 16, PY[i] - (i < 4 ? 62 : 46), 32, i < 4 ? 62 : 46), stand = new Vector2(PX[i], PY[i] - 21), act = () => Pot(k) }); }
        }
        bool LampOn => Life.N("st_den") != 2 && (g.Dark() > .12f || CupDien.On || Life.N("st_den") == 1 && g.Dark() > .02f);
        string PotVerb(int i) => i >= Roof.Pots ? string.Format(Lang.T("Mua thêm chậu ({0})"), Data.K(Roof.NextPrice)) : Roof.Ripe(i) ? Roof.RipeN > 1 ? string.Format(Lang.T("Hái hết ({0})"), Roof.RipeN) : Lang.T("Hái") : Roof.At(i) == null ? Lang.T("Gieo hạt") : Roof.Wet(i) ? Lang.T("Coi cây") : Lang.T("Tưới cây");
        string PotMore(int i) { var c = i < Roof.Pots ? Roof.At(i) : null; return c == null ? null : Roof.Ripe(i) ? c.name : c.name + " · " + string.Format(Lang.T("còn {0}"), Soon.Span(Roof.LeftMin(i))); }
        void Pot(int i)
        {
            if (i >= Roof.Pots) { if (Roof.BuyPot(g)) { Sfx.Play("cash"); g.ui.Toast(Lang.T("Thêm một chậu đất nữa.")); Build(); } return; }
            Roof.Sync();
            if (Roof.Ripe(i)) { PickAll(); return; }
            if (Roof.At(i) == null) { SeedScreen.Open(g); return; }
            if (!Roof.Wet(i)) { Water(); return; }
            var c = Roof.At(i); home.Say(c.name, c.say, 6); Sfx.Play("click", .6f);
        }
        void PickAll()
        {
            var said = new List<string>(); int k = 0, bo = 0, tien = 0; bool full = false; var rau = new Dictionary<Crop, int>(); var tro = new List<string>(); string cho = "";
            for (int i = 0; i < Roof.Pots; i++)
            {
                if (!Roof.Ripe(i)) continue; var cr = Roof.At(i); bool dau = cr.Flower && !Town.Has(cr.id); string s = Roof.Pick(g, i); if (s == null) { full = true; continue; }
                if (!cr.Flower) rau[cr] = (rau.TryGetValue(cr, out int co) ? co : 0) + 1; else if (dau) { tro.Add(cr.name); string gn = Room.GiftNote(cr.id); if (gn != "") cho = gn; } else { bo++; tien += cr.seed * 3; }
                if (!said.Contains(s)) said.Add(s); var at = new Vector2(PX[i], PY[i] - 52); float d = k++ * .16f; Toys.Emo(Toys.SHINE, () => at, 1.2f, d); Toys.After(d, () => Sfx.Play("pick", .7f, 1 + d * .4f));
            }
            if (said.Count > 2)
            {
                // hái một lượt nhiều thứ: gom lại một câu, kể từng chậu thì dài quá mẩu giấy
                var mon = new List<string>(); foreach (var r in rau) mon.Add(Bag.Defs[Bag.Find(r.Key.id)].per > 1 ? r.Value > 1 ? string.Format(Lang.T("{0} túi {1}"), r.Value, r.Key.name.ToLower()) : string.Format(Lang.T("một túi {0}"), r.Key.name.ToLower()) : r.Key.get * r.Value + " " + r.Key.name.ToLower());
                said.Clear(); if (mon.Count > 0) said.Add(string.Format(Lang.T("Hái được {0}."), string.Join(", ", mon))); if (bo > 0) said.Add(string.Format(Lang.T("Sạp hoa đầu hẻm lấy {0} bó, trả {1}."), bo, Data.K(tien))); if (tro.Count > 0) said.Add(string.Format(Lang.T("{0} trổ rồi, đem nguyên chậu xuống phòng trưng."), string.Join(", ", tro)) + cho);
            }
            if (said.Count > 0) home.Say(Lang.T("Thu hoạch"), string.Join(" ", said), 7); if (full) { g.ui.Toast(Lang.T("Túi đầy rồi, cất bớt đồ rồi hái tiếp.")); Sfx.Play("lose", .5f); }
        }
        void Water()
        {
            int n = 0; var l = new List<int>(); for (int i = 0; i < Roof.Pots; i++) if (Roof.At(i) != null && !Roof.Ripe(i) && !Roof.Wet(i)) l.Add(i);
            if (l.Count == 0) { Sfx.Play("splash", .4f, 1.5f); home.Say(Lang.T("Thùng nước"), Lang.T("Nước mát lạnh. Rửa mặt một cái tỉnh hẳn."), 4); return; }
            Roof.Water(); Life.Mark("sttuoi"); foreach (int i in l) { var at = new Vector2(PX[i], PY[i] - 44); float d = n++ * .14f; Toys.Emo(Toys.DROP, () => at, 1.1f, d); Toys.After(d, () => Sfx.Play("splash", .45f, 1.4f + d * .3f)); }
            g.ui.Toast(string.Format(Lang.T("Tưới xong {0} chậu. Đất ẩm thì cây lớn lẹ hơn."), l.Count));
        }

        string LineVerb() => !Roof.Hung ? Lang.T("Phơi đồ") : Roof.DryNow ? Lang.T("Rút đồ") : Lang.T("Rờ thử");
        string LineMore() => !Roof.Hung ? null : Roof.DryNow ? Lang.T("Đồ khô rồi") : g.weather.Raining ? Lang.T("Đang mưa") : string.Format(Lang.T("còn {0}"), Soon.Span(Roof.DryLeft));
        static readonly Tr<string[]> Pocket = new Tr<string[]>(() => new[]
        {
            Lang.T("Áo còn ấm nắng. Đưa lên ngửi một cái rồi mới chịu gấp."), Lang.T("Túi quần có tờ {0} nhăn nhúm, giặt xong thơm phức."), Lang.T("Chiếc vớ mất tích hai tuần nay, ra là nằm trong ống quần."), Lang.T("Lưng áo dính nguyên cọng lông mèo. Giặt rồi mà vẫn còn."),
            Lang.T("Trong túi áo khoác có cái hóa đơn trà sữa tháng trước. Ba ly, quên mất là giao cho ai."), Lang.T("Nút áo sắp rớt. Để tối may lại, mà chắc cũng quên."), Lang.T("Trên dây có con chuồn chuồn đậu. Chờ nó bay rồi mới rút đồ."), Lang.T("Túi quần còn {0} tiền thối của ai đó. Giờ biết trả ai."),
        });
        void Line()
        {
            if (!Roof.Hung) { Life.Mark("gd"); Life.Set("gd", 1); Life.Set("gd_at", RealTime.Min); Life.Set("gd_k", 1 + Life.Add("gd_n") % 3); Sfx.Play("pick", .6f, .8f); home.Say(Lang.T("Dây phơi"), Lang.T("Vắt lên dây, kẹp lại cho chắc. Nắng vầy chừng bốn chục phút là khô."), 6); return; }
            if (!Roof.DryNow) { Sfx.Play("click", .5f); home.Say(Lang.T("Dây phơi"), g.weather.Raining ? Lang.T("Mưa ướt lại hết rồi. Thôi để đó, tạnh rồi nó khô.") : Lang.T("Lưng áo còn ẩm ẩm. Chờ chút nữa."), 5); return; }
            Life.Set("gd", 0); int k = Life.Add("gd_r") - 1; string s = Pocket.V[k % Pocket.V.Length]; if (s.Contains("{0}")) { int v = new[] { 5000, 10000, 20000 }[k % 3]; Life.Pay(g, v); s = string.Format(s, Data.K(v)); } Needs.Buff("vui"); Sfx.Play("pick", .7f); home.Say(Lang.T("Rút đồ"), s, 7);
        }
        void NgaLine()
        {
            Life.Mark("gdnga"); int n = Life.Add("gdnga_n"); Life.Add("gp:nga"); Sfx.Play("pick"); int b = Bag.Find("xoai"); bool give = b >= 0 && Bag.Put(g, b, 1) == null; Life.Soul(g, 1);
            Life.Say(g, Lang.T("Dây phơi"), "di-nga", Lang.T("Dì Nga"), (n == 1 ? Lang.T("Dì nghe mưa chạy lên tới nơi thì con rút xong hết rồi. Cảm ơn con nghen.") : Lang.T("Lại con rút giùm dì nữa hả? Dì mà có cái đầu nhớ dai như con thì đỡ biết mấy.")) + (give ? Lang.T(" Dì có trái xoài chín, con cầm ăn đi.") : ""));
        }
        static readonly Tr<string[]> Clouds = new Tr<string[]>(() => new[]
        {
            Lang.T("Đám mây kia giống con gà. Ngó lại lần nữa thì nó thành cái nồi."), Lang.T("Mây trôi từ nóc nhà bên này qua nóc nhà bên kia hết chừng ba phút."), Lang.T("Có chiếc máy bay kéo theo vệt trắng dài. Không biết người trên đó có ngó xuống không."), Lang.T("Nằm một hồi thấy như mình trôi chớ không phải mây."), Lang.T("Nắng xéo vô mặt rồi. Lấy cái nón che, nằm thêm chút nữa."),
        });
        void Lie()
        {
            if (g.weather.Raining) { home.Say(Lang.T("Chiếu"), Lang.T("Mưa ướt chiếu hết rồi, bữa khác nằm."), 4); Sfx.Play("click", .5f); return; }
            if (Sky.Night(g.Hour % 24)) { SkyScreen.Open(g); return; }
            Begin(new HomeScene.Doing { at = new Vector2(72, 286), layer = 301, dir = TopView.DOWN, lie = true, len = 1e9f, stop = Lang.T("Ngồi dậy") }); if (!Life.Today("stmay")) { Life.Mark("stmay"); Needs.Buff("vui"); } home.Say(Lang.T("Ngó mây"), Clouds.V[(Life.Add("st_may") - 1) % Clouds.V.Length], 8); Sfx.Play("click", .5f);
        }
        void SitChair(int s) { Begin(new HomeScene.Doing { at = new Vector2(Spots[s].x, 278), layer = 283, dir = TopView.DOWN, sit = true, len = 1e9f, stop = Lang.T("Đứng dậy") }); Sfx.Play("click", .5f); }
        void Begin(HomeScene.Doing d) { doing = d; doT = 0; back = new Vector2(x, y); x = d.at.x; y = d.at.y; dir = d.dir; goal = null; pending = null; animT = 0; }
        void Stand() { if (doing == null) return; doing = null; x = back.x; y = back.y; animT = 0; }

        // ---------- bà con ----------
        void Crowd()
        {
            bool dark = CupDien.On; var l = Roof.Around(g, dark); if (dark && Life.N("cd_seen") != Life.N("cd_n")) { Life.Set("cd_seen", Life.N("cd_n")); Life.Add("cd_roof"); }
            var pick = new List<Roof.Nb>(); if (RealTime.Min - keepMin < 25 && !dark) foreach (var k in keep) { var n = l.Find(z => z.key == k); if (n != null) pick.Add(n); } else if (g.weather.Raining) { } else { float r = UnityEngine.Random.value; int want = dark ? 3 : r < .2f ? 0 : r < .7f ? 1 : 2; while (pick.Count < want && l.Count > 0) { int i = UnityEngine.Random.Range(0, l.Count); pick.Add(l[i]); l.RemoveAt(i); } }
            foreach (var n in pick) Put(n, false); Remember();
        }
        void Remember() { keepMin = RealTime.Min; keep.Clear(); foreach (var p in folk) if (!p.leaving) keep.Add(p.n.key); }
        P Put(Roof.Nb n, bool walkIn)
        {
            var free = new List<int>(); for (int i = 0; i < Spots.Length; i++) { int k = i; if (!folk.Exists(p => (p.spot - new Vector2(Spots[k].x, Spots[k].y)).sqrMagnitude < 4) && (i > 1 || doing == null || Mathf.Abs(x - Spots[i].x) > 8)) free.Add(i); }
            if (free.Count == 0) return null; int s = free[UnityEngine.Random.value < .55f ? 0 : UnityEngine.Random.Range(0, free.Count)]; var q = Spots[s];
            var o = new P { n = n, t = n.G, spot = new Vector2(q.x, q.y), dir = q.dir, seat = q.seat, sit = q.seat >= 0, ask = UnityEngine.Random.Range(1f, 4f), anim = UnityEngine.Random.value * 5 }; o.pos = o.spot; folk.Add(o);
            if (walkIn) { door = 1.4f; o.pos = DoorAt; Go(o, q.seat >= 0 ? new Vector2(q.x, q.y + 17) : o.spot); }
            return o;
        }
        void Go(P o, Vector2 to) { o.way = RoomWalk.Path(o.pos, to, (a, b) => Solid(a, b), true) ?? new List<Vector2> { to }; o.wi = 0; }
        void FolkTick(float dt)
        {
            for (int i = folk.Count - 1; i >= 0; i--)
            {
                var o = folk[i]; o.anim += dt; o.ask -= dt;
                if (o.way != null)
                {
                    var d = o.way[o.wi] - o.pos; if (d.magnitude < 2) { if (++o.wi >= o.way.Count) { o.way = null; if (o.leaving) { folk.RemoveAt(i); door = 1; } else { o.pos = o.spot; o.dir = Array.Find(Spots, s => s.x == o.spot.x && s.y == o.spot.y).dir; } } continue; }
                    o.pos = Vector2.MoveTowards(o.pos, o.way[o.wi], 62 * dt); o.dir = TopView.Dir(d.x, d.y);
                }
                else if (!o.leaving && !CupDien.On && (g.weather.Raining || Roof.Until(o.n, g.Hour) == 0 && g.ui.modal == null)) { o.leaving = true; o.seat = -1; if (o.sit) { o.sit = false; o.pos.y += 17; } Go(o, DoorAt + new Vector2(0, 2)); Remember(); }
            }
            if ((npcT -= dt) > 0 || g.ui.modal != null) return; npcT = CupDien.On ? UnityEngine.Random.Range(9f, 18f) : UnityEngine.Random.Range(70f, 150f);
            int max = CupDien.On ? 5 : 2; if (g.weather.Raining || folk.Count >= max) return; var l = Roof.Around(g, CupDien.On); l.RemoveAll(n => folk.Exists(p => p.n.key == n.key)); if (l.Count == 0) return; Put(l[UnityEngine.Random.Range(0, l.Count)], true); Sfx.Play("click", .3f, .8f); Remember();
        }
        void Talk(P o)
        {
            o.talked = true; dir = Mathf.Abs(o.pos.x - x) > 14 ? o.pos.x > x ? TopView.RIGHT : TopView.LEFT : o.pos.y < y ? TopView.UP : TopView.DOWN; var t = o.t; string s; bool dark = CupDien.On && Life.N("cdsay:" + t.key) != Life.N("cd_n");
            if (dark) { Life.Set("cdsay:" + t.key, Life.N("cd_n")); s = o.n.dark; } else s = o.n.say[(Life.Add("sn:" + t.key) - 1) % o.n.say.Length];
            if (!Life.Today("stnoi:" + t.key)) { Life.Mark("stnoi:" + t.key); Life.Soul(g, 1); }
            var ch = new List<(string, Action)>(); if (!Life.Today("stcho:" + t.key)) foreach (var id in Roof.GiveIds) { int b = Bag.Find(id); if (ch.Count >= 2 || b < 0 || Bag.n[b] <= 0) continue; ch.Add((string.Format(Lang.T("Cho {0}"), Bag.Defs[b].name.ToLower()), () => { Bag.n[b]--; Life.Mark("stcho:" + t.key); Life.Add("stcho_n"); Life.Add("gp:" + t.key); Sfx.Play("pick"); Toys.Emo(Toys.HEART, () => Head(o), 2); int gk = (Life.Add("stc:" + t.key) - 1) % ((o.n.gifts?.Length ?? 0) + 1); Life.Say(g, t.name, t.face, t.name, gk == 0 ? o.n.gift : o.n.gifts[gk - 1]); })); }
            ch.Add((Lang.T("Để mình đi vòng vòng chút"), null)); Life.Ask(g, t.name, t.face, new[] { (t.name, s) }, ch.ToArray());
        }
        static Vector2 Head(P o) => new Vector2(o.pos.x, o.pos.y - 66);

        // ---------- mèo, bồ câu ----------
        Vector2 Any(Vector2 near, float r) { for (int k = 0; k < 60; k++) { var q = r > 0 ? near + new Vector2(UnityEngine.Random.Range(-r, r), UnityEngine.Random.Range(0, r)) : new Vector2(UnityEngine.Random.Range(40f, 600f), UnityEngine.Random.Range(196f, 318f)); if (Free(q.x, q.y)) return q; } return new Vector2(320, 300); }
        void CatTick(float dt)
        {
            foreach (var c in cats)
            {
                c.t += dt; c.left -= dt;
                if (c.hop >= 0) { c.hop += dt / .36f; float u = Mathf.Min(1, c.hop); c.p = Vector2.Lerp(c.from, c.to, u) + new Vector2(0, -Mathf.Sin(u * Mathf.PI) * 26); if (c.hop >= 1) { c.hop = -1; c.p = c.to; c.row = Cats.SIT; c.t = 0; c.left = c.wall ? UnityEngine.Random.Range(14f, 40f) : 2; } continue; }
                if (c.way != null)
                {
                    var d = c.way[c.wi] - c.p; c.row = Mathf.Abs(d.x) >= Mathf.Abs(d.y) ? Cats.SIDE : d.y > 0 ? Cats.DOWN : Cats.UP; c.flip = d.x > 0; c.p = Vector2.MoveTowards(c.p, c.way[c.wi], 44 * dt);
                    if (d.magnitude < 2 && ++c.wi >= c.way.Count) { c.way = null; c.row = Cats.SIT; c.t = 0; c.left = UnityEngine.Random.Range(3f, 9f); if (c.p.y < 190 && UnityEngine.Random.value < .8f) { c.from = c.p; c.to = new Vector2(c.p.x, 138); c.wall = true; c.hop = 0; c.row = Cats.UP; } }
                    continue;
                }
                if (c.left > 0) continue;
                if (c.wall) { c.from = c.p; c.to = new Vector2(c.p.x, 184); c.wall = false; c.hop = 0; c.row = Cats.DOWN; continue; }
                float r = UnityEngine.Random.value; if (r < .3f) { c.row = r < .12f ? Cats.LICK : Cats.SLEEP; c.t = 0; c.left = UnityEngine.Random.Range(5f, 16f); continue; }
                var bd = birds.Find(b => b.away <= 0 && b.hop < 0); var to = r < .5f && bd != null ? bd.p + new Vector2(0, 8) : r < .7f ? new Vector2(UnityEngine.Random.Range(330f, 440f), 184) : Any(default, 0); // rình bồ câu, leo lan can, hay đi vòng vòng
                if (Free(to.x, to.y)) { c.way = RoomWalk.Path(c.p, to, Free, false); c.wi = 0; } if (c.way == null) c.left = 1;
            }
        }
        bool BirdTime => g.Hour >= 6 && g.Hour < 17.6f && !g.weather.Raining;
        void BirdTick(float dt)
        {
            foreach (var b in birds)
            {
                b.t += dt; if (b.away > 0) { b.away -= dt; if (b.away <= 0 && BirdTime) { var q = Any(new Vector2(330, 206), 46); b.from = new Vector2(q.x, 116); b.p = q; b.hop = 1; } continue; }
                if (b.hop >= 1) { b.hop += dt / .5f; if (b.hop >= 2) b.hop = -1; continue; } // đáp xuống
                if (b.hop >= 0) { b.hop += dt / .45f; if (b.hop >= 1) { b.hop = -1; b.away = UnityEngine.Random.Range(25f, 60f); } continue; }
                bool scare = Vector2.Distance(b.p, new Vector2(x, y)) < 46 || !BirdTime; foreach (var c in cats) if (Vector2.Distance(c.p, b.p) < 26) scare = true;
                if (scare) { b.hop = 0; b.from = b.p; if (BirdTime) Sfx.Play("skid", .12f, 1.9f); }
            }
        }

        // ---------- đi lại ----------
        bool Solid(float px, float py) // chỗ đi được, chưa tính người
        {
            if (py < 182 || py > 322 || px < 28 || px > 612) return false;
            if (px < 160 && py < 203) return false; if (px < 216 && px > 146 && py < 214) return false; if (px > 448 && py < 210) return false; // tum, thùng nước, máy lạnh với ăng ten
            foreach (int q in PostX) if (Mathf.Abs(px - q) < 8 && Mathf.Abs(py - 235) < 5) return false;
            if (Mathf.Abs(px - 222) < 20 && Mathf.Abs(py - 289) < 9 || Mathf.Abs(px - 172) < 17 && Mathf.Abs(py - 277) < 9 || Mathf.Abs(px - 272) < 17 && Mathf.Abs(py - 277) < 9) return false;
            for (int i = 0; i < Mathf.Min(Roof.POTS, Roof.Pots + 1); i++) if (Mathf.Abs(px - PX[i]) < 18 && py > PY[i] - 12 && py < PY[i] + 8) return false;
            return true;
        }
        static readonly int[] PostX = { 220, 340, 356, 476 };
        bool Free(float px, float py) { if (!Solid(px, py)) return false; foreach (var o in folk) if (o.way == null && Mathf.Abs(px - o.pos.x) < 20 && Mathf.Abs(py - o.pos.y) < 10) return false; return true; }

        Thing Near()
        {
            var me = new Vector2(x, y); Thing best = null; float bd = 999;
            foreach (var o in folk) { if (o.way != null) continue; float d = Vector2.Distance(me, o.pos + new Vector2(0, o.sit ? 14 : 4)); if (d < 48 && d < bd) { bd = d; var q = o; best = new Thing { name = "nguoi", verb = () => q.t.name, rect = new RectInt((int)o.pos.x - 16, (int)o.pos.y - 64, 32, 64), act = () => Talk(q) }; } }
            if (best != null) return best;
            foreach (var t in things) { if (t.on != null && !t.on()) continue; float d = Vector2.Distance(me, t.stand); if (d < t.r && d < bd) { bd = d; best = t; } }
            if (best != null) return best;
            foreach (var c in cats) { float d = Vector2.Distance(me, c.p); if (d < 32 && d < bd && c.hop < 0) { bd = d; var q = c; best = new Thing { name = "meo", verb = () => Cats.Of(q.id)?.name, rect = new RectInt((int)c.p.x - 22, (int)c.p.y - 44, 44, 46), act = () => CatPet.Menu(g, q.id) }; } }
            return best;
        }
        public string Verb => doing != null ? doing.stop : near?.verb();
        public void Update(float dt)
        {
            T += dt; doT += dt; door = Mathf.Max(0, door - dt); Roof.Sync(); Toys.Emos(dt); FolkTick(dt); CatTick(dt); BirdTick(dt); g.AdvanceClock(dt); Needs.Update(g, dt, false);
            if (CupDien.On && Life.N("cd_seen") != Life.N("cd_n")) { Life.Set("cd_seen", Life.N("cd_n")); Life.Add("cd_roof"); npcT = Mathf.Min(npcT, 3); } // đang ngồi trên này thì cúp điện: bà con kéo lên
            bool ph = g.ui.phoneOpen, click = Inp.Click && !PhoneUI.Over(Inp.Mouse2); if (click && ph && Pad.On) { g.ui.phoneOpen = false; Sfx.Play("select"); click = false; }
            if (Inp.Down(K.H) || !Pad.On && click && Inp.Hit(DownBtn, Inp.Mouse2)) { home.LeaveRoof(); return; }
            if (!Pad.On && click && Inp.Hit(PhoneBtn, Inp.Mouse2)) { g.ui.phoneOpen = !ph; Sfx.Play("select"); return; }
            var v = new Vector2((Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), (Inp.Held(K.Down) ? 1 : 0) - (Inp.Held(K.Up) ? 1 : 0)); bool use = Inp.Down(K.E) || Inp.Down(K.Enter);
            if (doing != null) { near = null; if (doT > .3f && (v.sqrMagnitude > 0 || click || use || Inp.Down(K.Brake) || Inp.Down(K.Esc))) Stand(); return; }
            if (goal == null) way = null;
            if (v.sqrMagnitude > 0) { goal = null; pending = null; }
            else if (goal != null)
            {
                if (way == null || wayTo != goal.Value) { wayTo = goal.Value; wayI = 0; way = RoomWalk.Path(new Vector2(x, y), wayTo, Free, true) ?? new List<Vector2> { wayTo }; }
                var d = way[wayI] - new Vector2(x, y); if (d.magnitude < 3 && wayI + 1 < way.Count) d = way[++wayI] - new Vector2(x, y);
                if (d.magnitude < 3 && wayI + 1 >= way.Count) { goal = null; way = null; var p = pending; pending = null; if (p != null && (p.on == null || p.on())) { Face(p); p.act(); } } else v = d;
            }
            if (v.sqrMagnitude > 0)
            {
                float sp = 108 * dt; v = v.normalized * (goal != null ? Mathf.Min(v.magnitude, sp) : sp); dir = TopView.Dir(v.x, v.y); bool moved = false; if (Free(x + v.x, y)) { x += v.x; moved |= v.x != 0; } if (Free(x, y + v.y)) { y += v.y; moved |= v.y != 0; } animT += dt;
                if (!moved && goal != null && (stuck += dt) > .6f) { goal = null; pending = null; } else if (moved) stuck = 0;
            }
            else animT = 0;
            near = Near(); if (use && near != null) { Face(near); near.act(); return; }
            if (!click) return; var ms = Inp.Mouse2; if (near != null && Inp.Hit(labelR, ms)) { Face(near); near.act(); return; }
            foreach (var o in folk) if (o.way == null && new RectInt((int)o.pos.x - 16, (int)o.pos.y - 64, 32, 66).Contains(ms)) { var q = o; float fd = Vector2.Distance(new Vector2(x, y), o.pos); if (fd < 48) { Talk(q); return; } goal = SpotBy(o.pos); pending = new Thing { rect = new RectInt((int)o.pos.x, (int)o.pos.y, 1, 1), act = () => { if (folk.Contains(q) && !q.leaving) Talk(q); } }; return; }
            foreach (var c in cats) if (new RectInt((int)c.p.x - 20, (int)c.p.y - 42, 40, 44).Contains(ms)) { CatPet.Menu(g, c.id); return; }
            for (int i = things.Count - 1; i >= 0; i--) { var t = things[i]; if (!t.rect.Contains(ms) || t.on != null && !t.on()) continue; if (Vector2.Distance(new Vector2(x, y), t.stand) < t.r) { Face(t); t.act(); } else { goal = t.stand; pending = t; } return; }
            if (ms.y > 176 && ms.y < 330) { goal = new Vector2(Mathf.Clamp(ms.x, 30, 610), Mathf.Clamp(ms.y, 184, 320)); pending = null; }
        }
        void Face(Thing t) { float cx = t.rect.x + t.rect.width / 2f, cy = t.rect.yMax; dir = Mathf.Abs(cx - x) > 22 ? cx > x ? TopView.RIGHT : TopView.LEFT : cy > y + 4 ? TopView.DOWN : TopView.UP; }
        Vector2 SpotBy(Vector2 p) { foreach (var q in new[] { new Vector2(p.x + 30, p.y + 2), new Vector2(p.x - 30, p.y + 2), new Vector2(p.x, p.y + 18), new Vector2(p.x, p.y - 18), new Vector2(p.x + 30, p.y + 20), new Vector2(p.x - 30, p.y + 20) }) if (Free(q.x, q.y)) return q; return p; }
        public void Idle(float dt) { T += dt; door = Mathf.Max(0, door - dt); Toys.Emos(dt); FolkTick(dt); CatTick(dt); BirdTick(dt); }

        // ---------- vẽ ----------
        static Img nen, xa, cua; static Img[] tum, bird; static Img[,] cay, dos; static Color32[] baseBuf; static long baseSig = -1, shadeSig = -1; struct Px { public ushort r, g, b; public byte nr, ng, nb; } static Px[] shade;
        static void Load()
        {
            if (nen != null) return; nen = Art.Img("props/st-nen"); xa = Art.Img("props/st-xa"); cua = Art.Img("props/st-cua"); var t = Art.Img("props/st-tum"); tum = new Img[t.w / 52]; for (int i = 0; i < tum.Length; i++) tum[i] = t.Sub(i * 52, 0, 52, t.h);
            var k = Art.Img("props/st-cay"); cay = new Img[k.h / 32, 4]; for (int j = 0; j < k.h / 32; j++) for (int i = 0; i < 4; i++) cay[j, i] = k.Sub(i * 16, j * 32, 16, 32); var d = Art.Img("props/st-do"); dos = new Img[d.h / 48, 6]; for (int j = 0; j < d.h / 48; j++) for (int i = 0; i < 6; i++) dos[j, i] = d.Sub(i * 64, j * 48, 64, 48);
            var b = Art.Img("props/st-bocau"); bird = new Img[12]; for (int j = 0; j < 2; j++) for (int i = 0; i < 6; i++) bird[j * 6 + i] = b.Sub(i * 16, j * 16, 16, 16);
        }
        public static Img Plant(int row, int stage) { Load(); return cay[Mathf.Clamp(row, 0, cay.GetLength(0) - 1), Mathf.Clamp(stage, 0, 3)]; }
        // màu trời theo giờ: (giờ, đỉnh trời, chân trời)
        static readonly (float h, Color32 a, Color32 b)[] SkyKeys =
        {
            (0, new Color32(12, 14, 42, 255), new Color32(42, 36, 82, 255)), (4.4f, new Color32(14, 16, 48, 255), new Color32(52, 42, 90, 255)), (5.3f, new Color32(62, 66, 128, 255), new Color32(236, 146, 124, 255)), (6.3f, new Color32(116, 172, 222, 255), new Color32(252, 218, 178, 255)), (8, new Color32(96, 176, 232, 255), new Color32(190, 228, 242, 255)),
            (16, new Color32(100, 176, 230, 255), new Color32(196, 228, 238, 255)), (17.3f, new Color32(112, 152, 214, 255), new Color32(255, 212, 146, 255)), (18.2f, new Color32(92, 84, 160, 255), new Color32(255, 150, 104, 255)), (18.9f, new Color32(40, 38, 98, 255), new Color32(150, 84, 124, 255)), (20, new Color32(12, 14, 44, 255), new Color32(46, 38, 84, 255)), (24, new Color32(12, 14, 42, 255), new Color32(42, 36, 82, 255)),
        };
        public static void SkyAt(float h, out Color32 top, out Color32 low) { h = Mathf.Repeat(h, 24); for (int i = 1; i < SkyKeys.Length; i++) if (h <= SkyKeys[i].h) { float k = Mathf.InverseLerp(SkyKeys[i - 1].h, SkyKeys[i].h, h); top = Color32.Lerp(SkyKeys[i - 1].a, SkyKeys[i].a, k); low = Color32.Lerp(SkyKeys[i - 1].b, SkyKeys[i].b, k); return; } top = SkyKeys[0].a; low = SkyKeys[0].b; }

        void PaintBase(Canvas32 c)
        {
            float h = g.Hour % 24, rain = Mathf.Round(g.weather.rain * 8) / 8; long sig = Mathf.RoundToInt(h * 20) * 16L + Mathf.RoundToInt(rain * 8); if (baseBuf == null) { baseBuf = new Color32[c.buf.Length]; baseSig = -1; }
            if (sig != baseSig)
            {
                baseSig = sig; SkyAt(h, out var top, out var low); float day = 1 - Mathf.Clamp01(g.Dark() / .5f); var gray = Color32.Lerp(new Color32(40, 44, 66, 255), new Color32(138, 150, 166, 255), day); top = Color32.Lerp(top, gray, rain * .8f); low = Color32.Lerp(low, gray, rain * .7f);
                for (int j = 0; j < 180; j++)
                {
                    var sky = Color32.Lerp(top, low, Mathf.Round(Mathf.Clamp01(j / 62f) * 12) / 12);
                    for (int i = 0; i < 320; i++)
                    {
                        var p = nen.px[j * 320 + i]; if (p.a == 0) { p = j < xa.h ? xa.px[j * 320 + i] : default; p = p.a == 0 ? sky : rain > 0 ? Color32.Lerp(p, gray, rain * .35f) : p; }
                        int o = j * 2 * Ui.SW + i * 2; baseBuf[o] = baseBuf[o + 1] = baseBuf[o + Ui.SW] = baseBuf[o + Ui.SW + 1] = p;
                    }
                }
            }
            Array.Copy(baseBuf, c.buf, baseBuf.Length);
        }
        // lớp tối 320x180: nhân bớt rồi cộng màu đêm, quanh đèn bão thì sáng ấm
        void Shade(Canvas32 c, float dark)
        {
            bool lamp = LampOn, cut = CupDien.On; int q = Mathf.RoundToInt(dark * 100); if (q <= 0) return; long sig = q * 8 + (lamp ? 1 : 0) + (cut ? 2 : 0);
            if (sig != shadeSig || shade == null)
            {
                shadeSig = sig; if (shade == null) shade = new Px[320 * 180]; var n = Pal.Night; float R = cut ? 62 : 54;
                for (int j = 0; j < 180; j++) for (int i = 0; i < 320; i++)
                {
                    float v = 0; if (lamp && j > 62 && j < 164) { float d = ((i - 111) * (i - 111) + (j - 134) * (j - 134) * 1.3f) / (R * R); if (((i + j) & 1) == 0) d += .06f; if (d < 1) v = Mathf.Ceil((1 - d) * 6) / 6; }
                    float a = dark * (1 - v * .9f), m = (1 - a) * 256, w = v * .5f * Mathf.Min(1, dark * 2); shade[j * 320 + i] = new Px { r = (ushort)m, g = (ushort)(m * (1 - w * .22f)), b = (ushort)(m * (1 - w * .6f)), nr = (byte)(n.r * a), ng = (byte)(n.g * a), nb = (byte)(n.b * a) };
                }
            }
            var b = c.buf; for (int j = 0; j < 360; j++) { int o = j * Ui.SW, i = (j >> 1) * 320, end = i + 320; for (; i < end; i++) { var t = shade[i]; for (int k = 0; k < 2; k++) { var p = b[o]; b[o++] = new Color32((byte)((p.r * t.r >> 8) + t.nr), (byte)((p.g * t.g >> 8) + t.ng), (byte)((p.b * t.b >> 8) + t.nb), 255); } } }
        }
        bool SkyFree(int i, int j) => i >= 0 && i < 320 && j >= 0 && j < 62 && nen.px[j * 320 + i].a == 0 && xa.px[j * 320 + i].a == 0 && !(i >= 24 && i < 76 && j >= 49);
        void Night(Canvas32 c, float dark)
        {
            if (dark < .05f) return; float k = Mathf.Clamp01(dark / .4f); bool cut = CupDien.On; var r = new System.Random(5); int n = cut ? 150 : g.Hour >= 23 || g.Hour < 5 ? 60 : 38;
            for (int s = 0; s < n; s++) { int i = r.Next(320), j = r.Next(60); float a = (.35f + (float)r.NextDouble() * .65f) * k * (.75f + .25f * Mathf.Sin(T * (1.5f + s % 5 * .4f) + s)); if (g.weather.rain > .1f || !SkyFree(i, j)) continue; c.Fill(i * 2, j * 2, 2, 2, Pal.A(new Color32(255, 246, 226, 255), (byte)(255 * a))); }
            // mặt trăng đi từ đông (trái) qua tây (phải), đúng tuổi trăng và giờ mọc ngoài đời
            var now = Sky.When(g, g.Hour); Sky.Planets(now); var m = Sky.Hor(Sky.Moon.e, Sky.Lst(now)); if (m.z > .02f && g.weather.rain < .1f) { float mx = 160 + Mathf.DeltaAngle(180, Sky.Az(m)) / 90 * 140, my = 46 - Mathf.Clamp(Sky.Alt(m), 0, 90) * .4f; mx = Mathf.Clamp(mx, 128, 204); if (SkyFree((int)mx, (int)my)) SkyScreen.MoonAt(c, new Vector2(mx, my)); }
            // cửa sổ hàng xóm sáng đèn: tối còn nhiều, khuya còn lác đác, cúp điện thì tắt hết
            if (cut) return; float h = g.Hour % 24; int keepW = h >= 23 || h < 5 ? 2 : h >= 21.5f ? 5 : 8; if (h > 5 && h < 17.8f) return;
            for (int j = 0; j < 62; j++) for (int i = 0; i < 320; i++) { int w = cua.px[j * 320 + i].r; if (w == 0 || (w * 7 + g.day) % 13 >= keepW || nen.px[j * 320 + i].a > 0 || i >= 24 && i < 76 && j >= 49) continue; c.Fill(i * 2, j * 2, 2, 2, new Color32(255, 206, 120, (byte)(230 * k))); }
        }

        float Dark => Mathf.Clamp01(g.Dark() / .55f) * (CupDien.On ? .74f : .52f);
        void Objects(Canvas32 c, bool ghost)
        {
            var l = new List<(float y, Action draw)>(); void At(string art, int cx, int feet, float ly) { var im = Art.Img("props/" + art); l.Add((ly, () => TopView.Blit(c, im, cx, feet, 2))); }
            int df = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(1, door * 2.2f) * (tum.Length - 1)), 0, tum.Length - 1); l.Add((194, () => c_Blit(c, tum[df], 48, 98)));
            l.Add((0, () => { TopView.Blit(c, Art.Img("props/chieu-ngang"), 72, 300, 2); }));
            // dây phơi: bên trái của Dì Nga, bên phải của mình
            bool rain = g.weather.Raining; int f = (int)(T * 6) % 6; int nga = Roof.NgaLine(g) ? new[] { 4, 1, 5, 2, 6 }[g.day % 5] : 0, my = Roof.Hung ? 1 + Life.N("gd_k") % 3 : 0;
            l.Add((236, () => { c_Blit(c, dos[nga, rain ? 0 : f], 216, 144); c_Blit(c, dos[my, rain ? 0 : f], 352, 144); }));
            At("st-ghe-xanh", 172, 280, 276); At("st-ghe-vang", 272, 280, 276); At("st-ban-nho", 222, 292, 288); At(LampOn ? "st-den" : "st-den-tat", 222, 274, 288.5f);
            for (int i = 0; i < Mathf.Min(Roof.POTS, Roof.Pots + 1); i++)
            {
                int px = PX[i], py = PY[i], k = i; bool mine = i < Roof.Pots; if (!mine && !ghost) continue; var cr = mine ? Roof.At(i) : null; var im = cay[cr?.row ?? 0, mine ? Roof.Stage(i) : 0]; bool ripe = mine && Roof.Ripe(i); int hop = ripe ? Mathf.RoundToInt(Mathf.Max(0, Mathf.Sin(T * 3 + i)) * 1) : 0;
                l.Add((py, () => { if (!mine) { Faded(c, im, px, py); return; } TopView.Blit(c, im, px, py - hop * 2, 2); if (cr != null && Roof.Wet(k) && !ripe) { c.Fill(px - 6, py - 26, 2, 2, new Color32(110, 176, 226, 200)); c.Fill(px + 4, py - 24, 2, 2, new Color32(110, 176, 226, 200)); } }));
            }
            foreach (var o in folk)
            {
                var q = o; l.Add((o.pos.y + (o.sit && o.way == null ? .5f : 0), () =>
                {
                    int ox = Mathf.RoundToInt(q.pos.x), oy = Mathf.RoundToInt(q.pos.y);
                    if (q.way != null) TopView.Person(c, q.t.kind, q.dir, (int)(q.anim * 8) % 4, ox, oy); else if (q.sit) TopView.Sit(c, q.t.kind, TopView.DOWN, ox, oy - 3); else { var fr = q.dir == TopView.DOWN ? Guests.Hold(q.t) : null; if (fr != null) { TopView.Shadow(c, ox, oy, 11); TopView.Blit(c, fr[(int)(q.anim * 5) % 6], ox, oy, 2); } else TopView.Person(c, q.t.kind, q.dir, 1, ox, oy); }
                }));
            }
            foreach (var k in cats) { var q = k; var fr = RoomCats.FramesOf(k.id); if (fr == null) continue; l.Add((k.wall || k.hop >= 0 && k.p.y < 184 ? 150 : k.p.y, () => { if (q.hop < 0 && !q.wall) TopView.Shadow(c, (int)q.p.x, (int)q.p.y, 9); TopView.Blit(c, fr[q.row * Cats.NF + (int)(q.t * (q.row == Cats.SLEEP ? 2.4f : 7)) % Cats.NF], Mathf.RoundToInt(q.p.x), Mathf.RoundToInt(q.p.y), 2, q.row == Cats.SIDE && q.flip); })); }
            foreach (var b in birds) { if (b.away > 0) continue; var q = b; float u = b.hop < 0 ? 0 : b.hop < 1 ? b.hop : 2 - b.hop; var at = b.hop < 0 ? b.p : Vector2.Lerp(b.p, new Vector2(b.p.x + (b.flip ? 40 : -40), 104), u) + new Vector2(0, -Mathf.Sin(u * Mathf.PI) * 22); l.Add((b.hop >= 0 ? 400 : b.p.y, () => { if (q.hop < 0) TopView.Shadow(c, (int)at.x, (int)at.y, 6); TopView.Blit(c, bird[q.k * 6 + (int)(q.t * (q.hop >= 0 ? 16 : 5)) % 6], (int)at.x, (int)at.y, 2, q.flip); })); }
            int wf = animT > 0 ? (int)(animT * 8) % 4 : 1; l.Add((doing != null ? doing.layer : y, () => { if (doing != null && doing.lie) TopView.Lie(c, (int)x, (int)y); else if (doing != null && doing.sit) TopView.Sit(c, "shipper", dir, (int)x, (int)y); else TopView.Person(c, "shipper", dir, wf, Mathf.RoundToInt(x), Mathf.RoundToInt(y)); }));
            l.Sort((a, b) => a.y.CompareTo(b.y)); foreach (var e in l) e.draw();
        }
        static void c_Blit(Canvas32 c, Img im, int x0, int y0) { for (int j = 0; j < im.h; j++) for (int i = 0; i < im.w; i++) { var p = im.px[j * im.w + i]; if (p.a != 0) c.Fill(x0 + i * 2, y0 + j * 2, 2, 2, p); } }
        static void Faded(Canvas32 c, Img im, int x, int feet) { int x0 = x - im.w, y0 = feet - im.h * 2; for (int j = 0; j < im.h; j++) for (int i = 0; i < im.w; i++) { var p = im.px[j * im.w + i]; if (p.a != 0) c.Fill(x0 + i * 2, y0 + j * 2, 2, 2, Pal.A(p, 96)); } }

        void Paint(Canvas32 c, bool ghost) { PaintBase(c); Objects(c, ghost); float d = Dark; Shade(c, d); Night(c, d); g.weather.Draw(c, T, 0, 0); }
        public void Draw(Ui u)
        {
            var c = u.c; if (snap) { snap = false; Shoot(u, c); } var ms = Inp.Mouse2; Paint(c, true);
            Toys.DrawTop(u, c, v => Mathf.RoundToInt(v), v => Mathf.RoundToInt(v)); bool calm = u.modal == null && u.minigame == null;
            if (calm) foreach (var o in folk) if (o.way == null && !o.talked && o.ask <= 0 && (int)(o.anim * 2) % 6 < 4) { int bx = (int)o.pos.x, by = (int)o.pos.y - (o.sit ? 76 : 80); c.Fill(bx - 4, by - 3, 9, 13, Pal.Outline); c.Fill(bx - 3, by - 2, 7, 11, Pal.White); c.Text(u.F10, "!", bx + 1, by - 3, Pal.Outline, 1); }
            for (int i = 0; i < Roof.Pots; i++) if (Roof.Ripe(i)) for (int s = 0; s < 2; s++) { float k = T * .6f + i * .37f + s * .5f; int z = ((int)k * 7919 + i * 104729 + s * 15485) & 0xffff; Glint(c, PX[i] - 12 + z % 25, PY[i] - 26 - z / 25 % 24, k - (int)k); } // cây chín: lóe sáng nhỏ xíu trên lá, khỏi che cây phía sau
            if (!Pad.On)
            {
                GridShop.WoodBtn(c, DownBtn, DownBtn.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Xuống phòng") + " (H)", DownBtn.x + 42, DownBtn.y + 4, Pal.White, 1); GridShop.WoodBtn(c, PhoneBtn, PhoneBtn.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Máy") + " (Tab)", PhoneBtn.x + 42, PhoneBtn.y + 4, Pal.White, 1);
                if (PhoneUI.unread > 0) { c.Fill(PhoneBtn.x - 8, PhoneBtn.y - 4, 15, 15, Pal.Outline); c.Fill(PhoneBtn.x - 7, PhoneBtn.y - 3, 13, 13, Pal.RedLight); c.Text(u.F10, Mathf.Min(99, PhoneUI.unread).ToString(), PhoneBtn.x, PhoneBtn.y - 4, Pal.White, 1); }
            }
            labelR = new RectInt(-99, -99, 0, 0);
            if (near != null && doing == null && calm)
            {
                int cx = Mathf.Clamp(near.rect.x + near.rect.width / 2, 60, 580), ty = Mathf.Max(42, near.rect.y - 16), ab = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(Film.Now * 4)) * -3); if (near.name == "chieu") ty = 226; labelR = new RectInt(cx - 8, ty + ab - 2, 16, 16); Ui.Arrow(c, cx, ty + ab, labelR.Contains(ms));
                c.TextOutlined(u.F10, near.verb(), cx, ty + ab - 14, Pal.White, 1); var more = near.more?.Invoke(); if (more != null) c.TextOutlined(u.F10, more, cx, ty + ab - 27, Pal.WallYLight, 1);
            }
            c.TextOutlined(u.F12, Lang.T("Sân thượng khu trọ"), Ui.SW / 2, 8, Pal.White, 1); if (CupDien.On) c.TextOutlined(u.F10, Lang.T("Đang cúp điện"), Ui.SW / 2, 26, Pal.WallYLight, 1);
            if (u.modal == null || !u.modal.IsTalk) u.StatsPanel(g, 6, 6);
        }
        static void Glint(Canvas32 c, int x, int y, float k)
        {
            if (k > .55f) return; float a = Mathf.Sin(k / .55f * Mathf.PI); x &= ~1; y &= ~1; c.Fill(x, y, 2, 2, Pal.A(new Color32(255, 252, 226, 255), (byte)(255 * a))); int r = a > .7f ? 2 : 1;
            for (int i = 1; i <= r; i++) { var p = Pal.A(new Color32(255, 236, 150, 255), (byte)(230 * a / i)); c.Fill(x + i * 2, y, 2, 2, p); c.Fill(x - i * 2, y, 2, 2, p); c.Fill(x, y + i * 2, 2, 2, p); c.Fill(x, y - i * 2, 2, 2, p); }
        }
        void Shoot(Ui u, Canvas32 c)
        {
            Paint(c, false); var paper = new Color32(255, 238, 212, 255); c.Fill(0, 0, Ui.SW, 8, paper); c.Fill(0, 340, Ui.SW, 20, paper); c.Fill(0, 0, 8, Ui.SH, paper); c.Fill(Ui.SW - 8, 0, 8, Ui.SH, paper); c.Fill(6, 6, Ui.SW - 12, 2, Pal.Outline); c.Fill(6, 340, Ui.SW - 12, 2, Pal.Outline); c.Fill(6, 6, 2, 336, Pal.Outline); c.Fill(Ui.SW - 8, 6, 2, 336, Pal.Outline);
            Photo.Keep(g, c, Lang.T("Sân thượng") + " · " + Photo.Bucket(g.Hour % 24)); Life.Add("roofshot");
        }

        // ---------- bài tự thử ----------
        public bool TestDo(string name) { var t = things.Find(z => z.name == name && (z.on == null || z.on())); if (t == null) return false; x = t.stand.x; y = t.stand.y; near = Near(); t.act(); return true; }
        public void TestAt(float a, float b) { x = a; y = b; } public string TestVerb(string name) { var t = things.Find(z => z.name == name && (z.on == null || z.on())); return t?.verb(); } public int TestFolk => folk.Count; public string TestStand() { string s = ""; foreach (var t in things) if (!Solid(t.stand.x, t.stand.y)) s += t.name + " "; foreach (var q in Spots) if (q.seat < 0 && !Solid(q.x, q.y)) s += "cho" + q.x + "," + q.y + " "; return s; }
        public string TestWay() { string s = ""; foreach (var t in things) if (RoomWalk.Path(DoorAt, t.stand, Solid, true) == null) s += t.name + " "; foreach (var q in Spots) if (RoomWalk.Path(DoorAt, q.seat >= 0 ? new Vector2(q.x, q.y + 17) : new Vector2(q.x, q.y), Solid, true) == null) s += "cho" + q.x + " "; return s; }
        public void TestCrowd(bool fresh) { if (fresh) { keepMin = -999; keep.Clear(); } folk.Clear(); Crowd(); } public bool TestTalked(int i) => folk[i].talked; public int TestCats => cats.Count;
        public void TestFolks(params string[] keys) { folk.Clear(); int k = 0; foreach (var id in keys) { var n = Array.Find(Roof.Folk, z => z.key == id); var q = Spots[k]; folk.Add(new P { n = n, t = n.G, spot = new Vector2(q.x, q.y), pos = new Vector2(q.x, q.y), dir = q.dir, seat = q.seat, sit = q.seat >= 0, ask = 0 }); k++; } npcT = 9999; } public void TestTalk(int i) => Talk(folk[i]); public void TestCome(string key) => Put(Array.Find(Roof.Folk, z => z.key == key), true); public void TestCat(int i, float a, float b, int row, bool wall) { if (i >= cats.Count) return; var c = cats[i]; c.p = new Vector2(a, b); c.row = row; c.left = 99; c.wall = wall; c.way = null; }
    }

    // ---------- chọn hạt giống ----------
    public class SeedScreen : IMinigame, IPadBook
    {
        readonly Game g; int frames, sel; SeedScreen(Game g) { this.g = g; }
        public static void Open(Game g) { Sfx.Play("select"); g.ui.phoneOpen = false; g.ui.minigame = new SeedScreen(g); }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; }
        static RectInt Cell(int i) => i < 7 ? new RectInt(36 + i * 82, 44, 78, 100) : new RectInt(77 + (i - 7) * 82, 150, 78, 100);
        public void Key(int n) { if (frames < 3) return; if (n == -1 || n == -2) Sow(sel); }
        // hàng trên: rau; hàng dưới: bông. Trong mỗi hàng xếp theo thứ tự mở
        static readonly Tr<Crop[]> Order = new Tr<Crop[]>(() => { var l = new List<Crop>(); foreach (var c in Roof.All) if (!c.Flower) l.Add(c); foreach (var c in Roof.All) if (c.Flower) l.Add(c); return l.ToArray(); });
        void Sow(int k)
        {
            var c = Order.V[k]; if (!Roof.CanSeed(c)) { Sfx.Play("lose", .4f); return; } int i = Roof.Empty; if (i < 0) { Close(); return; }
            if (!Roof.Plant(g, i, c)) return; Sfx.Play("pick", .7f, .8f); if (Roof.EmptyN == 0) { g.ui.minigame = null; g.ui.Toast(Lang.T("Gieo kín hết chậu rồi.")); }
        }
        public void Draw(Ui u, float dt)
        {
            frames++; g.home?.Idle(dt); var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click; if (frames > 1 && Inp.Down(K.Esc)) { Close(); return; } var l = Order.V;
            if (Inp.Down(K.Right)) sel = (sel + 1) % l.Length; if (Inp.Down(K.Left)) sel = (sel + l.Length - 1) % l.Length; if (Inp.Down(K.Down) && sel < 7) sel = Mathf.Min(l.Length - 1, sel + 7); if (Inp.Down(K.Up) && sel >= 7) sel -= 7;
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 120)); GridShop.Wood(c, 20, 10, 600, 334); c.TextOutlined(u.F12, Lang.T("Gieo gì đây?"), 34, 18, Pal.White, 0); c.TextOutlined(u.F10, string.Format(Lang.T("Còn {0} chậu trống"), Roof.EmptyN) + " · " + Data.K(g.money), 606, 20, Pal.WallYLight, 2);
            for (int i = 0; i < l.Length; i++)
            {
                var r = Cell(i); var k = l[i]; bool open = Roof.CanSeed(k), hv = r.Contains(ms); if (hv && ms.x > -900) { if (!Pad.On) sel = i; } GridShop.Slot(c, r, i == sel); var im = RoofScene.Plant(k.row, 3); if (open) TopView.Blit(c, im, r.x + r.width / 2, r.y + 72, 2); else Shadowed(c, im, r.x + r.width / 2, r.y + 72);
                c.TextOutlined(u.F10, open ? u.Fit(u.F10, k.name, 74) : string.Format(Lang.T("Hái {0} lần"), k.need), r.x + r.width / 2, r.y + 72, open ? Pal.White : new Color32(214, 178, 160, 255), 1); if (open) c.TextOutlined(u.F10, Data.K(k.seed), r.x + r.width / 2, r.y + 84, Pal.WallYLight, 1);
                if (Life.N("vh:" + k.row) > 0) c.TextOutlined(u.F10, "★", r.xMax - 9, r.y + 3, Pal.WallYLight, 1);
                if (click && hv) { if (Pad.On && sel != i) { sel = i; Sfx.Play("click", .6f); } else { sel = i; Sow(i); return; } }
            }
            var s = l[sel]; bool ok = Roof.CanSeed(s); var box = new RectInt(36, 258, 420, 76); c.Fill(box.x, box.y, box.width, box.height, Pal.Outline); c.Fill(box.x + 1, box.y + 1, box.width - 2, box.height - 2, MarketUi.Paper); int ty = box.y + 7;
            c.Text(u.F12, ok ? s.name : Lang.T("Chưa có hạt này"), box.x + 10, ty, Pal.Outline, 0); ty += 18; foreach (var t in u.F10.Wrap(ok ? s.say : string.Format(Lang.T("Hái trên sân thượng đủ {0} lần thì có người đem hạt cho. Mới hái {1} lần."), s.need, Life.N("vh_n")), box.width - 20)) { c.Text(u.F10, t, box.x + 10, ty, Pal.Outline, 0); ty += 13; }
            if (ok) { var ls = u.F10.Wrap(string.Format(Lang.T("Chừng {0} là hái được, có tưới thì còn {1}."), Soon.Span(s.min), Soon.Span(s.min / 1.6f)) + (s.Flower && !Town.Has(s.id) ? " " + Lang.T("Trổ lần đầu thì được đem chậu về phòng.") : ""), box.width - 20); for (int i = 0; i < ls.Count; i++) c.Text(u.F10, ls[i], box.x + 10, box.yMax - 18 - 13 * (ls.Count - 1 - i), Pal.TealDark, 0); }
            var b = new RectInt(466, 270, 110, 28); if (ok) { GridShop.WoodBtn(c, b, b.Contains(ms)); c.TextOutlined(u.F12, Lang.T("Gieo") + " · " + Data.K(s.seed), b.x + 55, b.y + 7, Pal.White, 1); if (click && b.Contains(ms)) Sow(sel); }
            if (!Pad.On) c.TextOutlined(u.F10, Lang.T("Esc: thôi"), 606, 322, Pal.White, 2);
        }
        static void Shadowed(Canvas32 c, Img im, int x, int feet) { int x0 = x - im.w, y0 = feet - im.h * 2; for (int j = 0; j < im.h; j++) for (int i = 0; i < im.w; i++) if (im.px[j * im.w + i].a != 0) c.Fill(x0 + i * 2, y0 + j * 2, 2, 2, new Color32(104, 44, 58, 255)); }
        public void TestSel(int k) => sel = k; public void TestSow(int k) => Sow(k);
    }
}
