// Bản 1.6 "Dạo phố" (PLAN_1.6.md): chuyện bên đường. Chạy lòng vòng thì thỉnh thoảng gặp một cảnh nhỏ ở vỉa hè phía trước:
// vài người đi đường (sprite LimeZu có sẵn) + bong bóng thoại. Ghé vào (E) là có lựa chọn, kết quả vui. Không ép, bỏ qua cũng không sao.
// Mỗi chuyện là một dòng dữ liệu trong Defs: thêm chuyện mới chỉ cần thêm một HapDef. Mỗi chuyện gặp tối đa 1 lần/ngày.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public class HapDef
    {
        public string id, title, face, who, intro, bubble;
        public string[] actors;          // "ped-man"… (đứng thở), "dog" (chó vẫy đuôi), "prop:<ảnh>" (đồ vật tĩnh)
        public int h0 = 7, h1 = 21;      // giờ có thể gặp
        public string map;               // null: map nào cũng gặp
        public Func<Game, (string, Action)[]> choices;
        public Func<Game, bool> can; public int w = 1; // điều kiện riêng, độ hay gặp
        public Func<Game, string> shout; public Action<Game> open; // câu gọi lúc lại gần, cách nói chuyện riêng (ChinChan.cs)
    }

    public static class Happenings
    {
        const float GAP0 = 35, GAP1 = 75, LIFE = 150; // giây thật giữa hai chuyện; chuyện tồn tại bao lâu nếu không ghé
        static float wait = 20, age; static string call;
        static HapDef cur;
        static Vector2 at; public static Vector2 At => at;
        static readonly List<(SpriteRenderer sr, Sprite[] fr, float ph)> actors = new List<(SpriteRenderer, Sprite[], float)>();
        static float bubbleT;
        static bool done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cur = null; actors.Clear(); wait = 20; }

        static (string, Action) Bye => (Lang.T("Thôi, đi tiếp"), null);
        static void Say(Game g, string text, Action then = null) => Life.Say(g, cur?.title ?? "", cur?.face ?? "shipper", cur?.who ?? "", text, then);
        static void Me(Game g, string text) => Life.Say(g, cur?.title ?? "", "shipper", "", text);

        public static HapDef[] Defs => _Defs.V;
        static readonly Tr<HapDef[]> _Defs = new Tr<HapDef[]>(() => new[]
        {
            new HapDef { id = "ve_so", title = Lang.T("Vé số"), face = "ba-cu", who = Lang.T("Bà bán vé số"), actors = new[] { "ped-batu" },
                bubble = Lang.T("Vé cào đây! Mua giùm bà tờ con ơi"), intro = Lang.T("Vé cào đây con, bà còn có ba tờ. Mua giùm bà một tờ cho bà về sớm nghen. Mười ngàn thôi."),
                choices = g => new[] { (Lang.T("Mua một tờ, cào liền (10k)"), (Action)(() =>
                {
                    if (!Life.Spend(g, 10000)) return;
                    float r = Random.value;
                    if (r < .03f) { Life.Pay(g, 1000000); Sfx.Play("win"); Say(g, Lang.T("TRÚNG GIẢI! Một triệu! Bà nói rồi, bà bán tờ nào là tờ đó có lộc. Nhớ mua của bà hoài nghen!")); }
                    else if (r < .18f) { Life.Pay(g, 50000); Sfx.Play("coin"); Say(g, Lang.T("Trúng được năm chục ngàn! Đủ tiền xăng ba ngày.")); }
                    else Say(g, Lang.T("Trật rồi con ơi. Thôi coi như con giúp bà, mai bà bán tờ khác hên hơn."));
                })), Bye } },

            new HapDef { id = "co_tuong", title = Lang.T("Cờ tướng vỉa hè"), face = "ong-cu", who = Lang.T("Ông chú áo ba lỗ"), actors = new[] { "ped-uncle", "ped-chunam" },
                bubble = Lang.T("Đi đi! Đi nước đó là chết!"), intro = Lang.T("Hai ông ngồi đánh cờ từ sáng, xung quanh năm người đứng coi, ai cũng chỉ. Một ông kéo tay bạn: \"Shipper nè, đi xe hay pháo? Nói đại đi!\""),
                choices = g => new[] { (Lang.T("Đi xe!"), (Action)(() => Chess(g, 0))), (Lang.T("Đi pháo!"), (Action)(() => Chess(g, 1))), (Lang.T("Nhảy mã!"), (Action)(() => Chess(g, 2))), Bye } },

            new HapDef { id = "ong_nuoc", title = Lang.T("Ống nước bể"), face = "tit", who = Lang.T("Đám con nít"), actors = new[] { "ped-girl", "ped-bena", "ped-batu" }, h0 = 10, h1 = 17,
                bubble = Lang.T("Tắm mưa đi! Ê, vô đây!"), intro = Lang.T("Ống nước dưới vỉa hè bị bể, nước phun lên cao cả mét. Đám con nít trong xóm cởi áo nhảy vô tắm, la um sùm."),
                choices = g => new[] {
                    (Lang.T("Lao vô tắm luôn"), (Action)(() => { Needs.Buff("vui"); if (g.Hour >= 11 && g.Hour < 15) Needs.Heal(5); g.Skip(10); Me(g, Lang.T("Bạn chạy xe xuyên qua cột nước một vòng, ướt từ đầu tới chân. Đám nhỏ vỗ tay rần rần. Mát rượi! (Vui vẻ)")); })),
                    (Lang.T("Gọi báo công ty cấp nước"), (Action)(() => { Life.Rep(g, 2); Life.Soul(g, 1); Me(g, Lang.T("Mười phút sau, xe công ty cấp nước tới. Đám nhỏ thấy bạn thì xị mặt. Ít ra cả xóm có nước xài lại. (Danh tiếng +2)")); })), Bye } },

            new HapDef { id = "cho", title = Lang.T("Con chó xồm"), face = "cho-vui", who = Lang.T("Chó xồm"), actors = new[] { "dog" },
                bubble = Lang.T("Gâu! Gâu gâu!"), intro = Lang.T("Một con chó xồm đứng giữa vỉa hè, đuôi ngoắc liên tục mà miệng cứ sủa. Không biết nó mừng hay dữ."),
                choices = g => {
                    var l = new List<(string, Action)>();
                    int bm = Bag.Find("banhmi");
                    if (bm >= 0 && Bag.n[bm] > 0) l.Add((Lang.T("Chia nó nửa ổ bánh mì"), () => { Bag.n[bm]--; Needs.Buff("vui"); Life.Soul(g, 2); Say(g, Lang.T("Nó đớp một cái hết nửa ổ, rồi nằm ngửa ra đòi gãi bụng. Chủ nó chạy ra cười xòa, cảm ơn bạn.")); }));
                    l.Add((Lang.T("Ngồi xuống vuốt"), () => { if (Random.value < .5f) { Needs.Buff("vui"); Say(g, Lang.T("Nó liếm mặt bạn một cái, ướt nhẹp. Cũng dễ thương.")); } else { Needs.Hurt(1); Say(g, Lang.T("Nó tưởng bạn giành đồ ăn, ngoạm lai quần một phát. Rách một lỗ nhỏ.")); } }));
                    l.Add((Lang.T("Bóp kèn dọa"), () => { Needs.Hurt(2); Sfx.Play("lose", .5f); Me(g, Lang.T("Nó rượt bạn chạy té khói hết nửa khúc đường.")); }));
                    l.Add(Bye);
                    return l.ToArray(); } },

            new HapDef { id = "xoai", title = Lang.T("Hái xoài"), face = "chu-nam", who = Lang.T("Chú hàng xóm"), actors = new[] { "ped-chunam" },
                bubble = Lang.T("Ai đỡ giùm cái thang với!"), intro = Lang.T("Chú đang hái xoài trước nhà, cái thang lung lay muốn sập. Một tay ôm rổ xoài, một tay vịn nhánh cây."),
                choices = g => new[] { (Lang.T("Chạy lại đỡ thang"), (Action)(() =>
                {
                    g.Skip(10); Life.Soul(g, 2);
                    int xo = Bag.Find("xoai");
                    bool got = xo >= 0 && Bag.Put(g, xo, 3) == null;
                    Say(g, got ? Lang.T("May quá có con đỡ giùm! Nè, ba trái xoài chín cây, ngọt lắm. Cầm đi con.") : Lang.T("May quá có con đỡ giùm! Chú tính cho con xoài mà túi con đầy rồi. Thôi, chú cảm ơn con vậy."));
                })), Bye } },

            new HapDef { id = "qua_duong", title = Lang.T("Bà cụ qua đường"), face = "ba-cu", who = Lang.T("Bà cụ"), actors = new[] { "ped-batu" },
                bubble = Lang.T("Xe đông quá, bà sợ..."), intro = Lang.T("Bà cụ đứng ở mép đường nãy giờ, tay cầm bịch rau, nhìn dòng xe mà không dám bước."),
                choices = g => new[] { (Lang.T("Dắt bà qua đường"), (Action)(() =>
                {
                    g.Skip(5); Life.Soul(g, 3);
                    int k = Bag.Find("keo");
                    bool got = k >= 0 && Bag.Put(g, k, 1) == null;
                    Say(g, Lang.T("Qua được rồi! Cảm ơn con nghen. ") + (got ? Lang.T("Bà cho con gói kẹo, lấy ăn nghen.") : Lang.T("Bà cảm ơn con nhiều nghen.")) + Lang.T(" (Lương tâm +3)"));
                })), Bye } },

            new HapDef { id = "thay_boi", title = Lang.T("Thầy bói vỉa hè"), face = "ong-cu", who = Lang.T("Thầy Tư Mù"), actors = new[] { "ped-uncle" },
                bubble = Lang.T("Coi chỉ tay, biết vận hạn!"), intro = Lang.T("Ông thầy đeo kiếng đen, ngồi trên ghế nhựa, trước mặt là tờ giấy vẽ bàn tay. \"Ê con, ngồi xuống thầy coi cho một quẻ. Hai chục.\""),
                choices = g => new[] { (Lang.T("Coi một quẻ (20k)"), (Action)(() =>
                {
                    if (!Life.Spend(g, 20000)) return;
                    g.Skip(10);
                    string[] f = {
                        Lang.T("Đường tình duyên của con đang trục trặc, chắc phải chờ thêm chút."),
                        Lang.T("Năm nay con có quý nhân phù trợ, né được mấy người hay bom hàng."),
                        Lang.T("Đi hướng đông thì gặp lộc, hướng tây coi chừng gặp chốt. Còn hướng nam thì hên xui nghen con."),
                        Lang.T("Trong ba ngày tới con sẽ gặp một con mèo. Nhớ để ý nó."),
                        Lang.T("Mạng con là mạng Thủy, hèn chi chạy giao hàng hay dính mưa."),
                        Lang.T("Thầy thấy tiền trong túi con sắp hết rồi. Hai chục đưa thầy."),
                    };
                    bool lucky = Random.value < .4f;
                    if (lucky) Needs.Buff("vui");
                    Say(g, f[Random.Range(0, f.Length)] + (lucky ? Lang.T(" Mà hôm nay quẻ tốt, cười lên! (Vui vẻ)") : ""));
                })), Bye } },

            new HapDef { id = "kem", title = Lang.T("Xe kem dạo"), face = "khach-nam", who = Lang.T("Chú bán kem"), actors = new[] { "ped-vendor", "prop:props/cart-mia" }, h0 = 11, h1 = 20,
                bubble = Lang.T("Kem đây! Kem dừa, kem sầu riêng!"), intro = Lang.T("Loa xe kem phát nhạc tinh tinh, chú bán kem đứng dưới bóng cây quạt phành phạch."),
                choices = g => new[] {
                    (Lang.T("Một cây kem dừa (15k)"), (Action)(() => { if (!Life.Spend(g, 15000)) return; Needs.full = Mathf.Min(100, Needs.full + 6); Needs.Heal(2); Needs.Buff("vui"); Me(g, Lang.T("Kem dừa rắc đậu phộng, ăn chưa hết cây đã chảy xuống tay. Cũng đáng tiền. (Vui vẻ)")); })),
                    (Lang.T("Kem sầu riêng (20k)"), (Action)(() => { if (!Life.Spend(g, 20000)) return; Needs.full = Mathf.Min(100, Needs.full + 8); Needs.Buff("vui"); Say(g, Lang.T("Ăn kem sầu riêng xong chạy xe, khách đứng gần là nghe mùi liền cho coi.")); })), Bye } },

            new HapDef { id = "xin_tien", title = Lang.T("Người xin tiền"), face = "khach-nam", who = Lang.T("Anh thanh niên"), actors = new[] { "ped-man" },
                bubble = Lang.T("Cho em xin hai chục về quê..."), intro = Lang.T("Anh thanh niên mặt buồn hiu, nói bị móc bóp, xin hai chục đón xe buýt về quê. Mà cái áo anh mặc coi bộ mắc tiền lắm."),
                choices = g => new[] {
                    (Lang.T("Cho năm ngàn"), (Action)(() => { if (!Life.Spend(g, 5000)) return; Life.Soul(g, 1); Me(g, Lang.T("Anh cúi đầu cảm ơn, đi bộ tới góc đường... rồi leo lên một chiếc xe tay ga đời mới, rồ ga đi mất. Ờ. Thôi, coi như làm phước.")); })),
                    (Lang.T("Hỏi sao về quê bằng xe buýt"), (Action)(() => Say(g, Lang.T("À... quê em... gần đây thôi anh. Thôi khỏi, em đi trước nha.")))), Bye } },

            new HapDef { id = "phe_lieu", title = Lang.T("Đống đồ bỏ"), face = "shipper", actors = new[] { "prop:props/mini/box", "prop:props/mini/bag", "prop:props/mini/bicycle" },
                bubble = Lang.T("(Đồ bỏ, ai lấy thì lấy)"), intro = Lang.T("Nhà ai mới dọn kho, đem đồ cũ chất thành đống trước cửa. Trên đống đồ có tấm bìa ghi \"Đồ bỏ, ai lấy thì lấy\"."),
                choices = g => new[] { (Lang.T("Lụm hết (mất 20 phút)"), (Action)(() =>
                {
                    g.Skip(20);
                    int vc = Bag.Find("ve-chai"), dd = Bag.Find("day-dong"), lk = Bag.Find("linh-kien");
                    int a = Random.Range(3, 7), b = Random.value < .6f ? Random.Range(1, 3) : 0;
                    bool c = Random.value < .2f;
                    bool full = Bag.Put(g, vc, a) != null;
                    if (!full && b > 0) full = Bag.Put(g, dd, b) != null;
                    if (!full && c) full = Bag.Put(g, lk, 1) != null;
                    Me(g, Lang.T("Lụm được ") + a + Lang.T(" ve chai") + (b > 0 ? ", " + b + Lang.T(" cuộn dây đồng") : "") + (c ? Lang.T(", còn có một món linh kiện cũ!") : ".") + (full ? Lang.T(" Túi đầy rồi, phần còn lại đành bỏ.") : Lang.T(" Đem ra vựa Ba Đồng bán.")));
                })), Bye } },

            new HapDef { id = "vi_roi", title = Lang.T("Cái ví rơi"), face = "shipper", actors = new[] { "prop:props/mini/bag" },
                bubble = Lang.T("(Có cái ví nằm dưới đất)"), intro = Lang.T("Một cái ví da nằm chỏng chơ dưới vỉa hè. Trong ví có giấy tờ, tấm hình đứa con nít, với bốn trăm ngàn."),
                choices = g => new[] {
                    (Lang.T("Đem nộp công an phường"), (Action)(() => { g.Skip(15); Life.Soul(g, 5); bool tip = Random.value < .5f; if (tip) Life.Pay(g, 100000); Me(g, Lang.T("Chiều đó chủ ví gọi điện cảm ơn, giọng run run. ") + (tip ? Lang.T("Chú nhất quyết chuyển cho bạn 100 ngàn để uống cà phê.") : Lang.T("Chú nói tấm hình đứa nhỏ trong ví là thứ quý nhất của chú.")) + Lang.T(" (Lương tâm +5)")); })),
                    (Lang.T("Giữ luôn bốn trăm"), (Action)(() => { Life.Pay(g, 400000); Life.Soul(g, -6); Me(g, Lang.T("Bạn bỏ bốn trăm ngàn vô túi rồi quăng cái ví vô bụi. Tối đó cứ nhớ tới tấm hình đứa nhỏ trong ví, nằm trằn trọc mãi. (Lương tâm -6)")); })), Bye } },

            new HapDef { id = "karaoke", title = Lang.T("Karaoke vỉa hè"), face = "khach-nam", who = Lang.T("Anh chủ loa"), actors = new[] { "ped-man", "prop:props/loa-keo" }, h0 = 15, h1 = 22,
                bubble = Lang.T("Ai ca một bài không nè? Micro không dây luôn!"), intro = Lang.T("Anh chủ loa kéo dựng loa ngoài lề đường, đèn LED chớp xanh đỏ. \"Shipper hát một bài đi, hát hay anh tặng chai nước!\""),
                choices = g => new[] { (Lang.T("Hát một bài bolero"), (Action)(() =>
                {
                    g.Skip(10); Needs.Buff("vui");
                    bool good = Random.value < .5f;
                    Life.Rep(g, good ? 2 : 1);
                    Say(g, good ? Lang.T("Trời ơi, giọng ngọt quá! Bà con xung quanh vỗ tay rần rần. (Danh tiếng +2)") : Lang.T("Hát trật nhịp mấy chỗ mà bà con vẫn vỗ tay, còn kêu hát thêm bài nữa. (Danh tiếng +1)"));
                })), Bye } },

            new HapDef { id = "anh_cuoi", title = Lang.T("Chụp hình cưới"), face = "khach-nu", who = Lang.T("Cô dâu"), actors = new[] { "ped-lan", "ped-boss" }, h0 = 8, h1 = 17,
                bubble = Lang.T("Anh ơi đứng yên giùm một chút!"), intro = Lang.T("Cặp đôi đang chụp hình cưới ngay góc đường. Anh thợ chụp hình gọi với theo: \"Anh shipper đứng đó được quá, đứng làm nền giùm tụi em một tấm!\""),
                choices = g => new[] {
                    (Lang.T("Tạo dáng làm nền"), (Action)(() => { g.Skip(10); Life.Rep(g, 2); Needs.Buff("vui"); Say(g, Lang.T("Đẹp quá! Có anh đứng phía sau nhìn tự nhiên hẳn. Mai mốt tụi em có hình anh trong album cưới luôn! (Danh tiếng +2)")); })),
                    (Lang.T("Lặng lẽ chạy đi cho khỏi lọt khung"), (Action)(() => Me(g, Lang.T("Bạn lặng lẽ dắt xe đi. Phía sau, anh thợ chụp hình tiếc rẻ: \"Đang đẹp vậy mà...\"")))), Bye } },

            new HapDef { id = "tiktok", title = Lang.T("Quay TikTok"), face = "co-gai", who = Lang.T("Cô gái quay clip"), actors = new[] { "ped-girl", "ped-chimai", "prop:props/ringlight" }, h0 = 9, h1 = 21,
                bubble = Lang.T("Anh shipper ơi, nhảy chung với tụi em một đoạn đi!"), intro = Lang.T("Hai bạn trẻ dựng đèn quay clip giữa vỉa hè, đang thiếu người nhảy trend \"giao hàng thần tốc\". \"Anh nhảy thử với tụi em đi, clip lên xu hướng là anh nổi tiếng luôn!\""),
                choices = g => new[] { (Lang.T("Nhảy luôn!"), (Action)(() =>
                {
                    g.ui.minigame = new DanceTrend(w =>
                    {
                        g.ui.minigame = null; g.Skip(15);
                        Life.Rep(g, w ? 4 : 1); Needs.Buff("vui");
                        Say(g, w ? Lang.T("Clip lên xu hướng liền trong tối! Giờ ai cũng kêu anh là \"Shipper Biết Nhảy\". (Danh tiếng +4)") : Lang.T("Nhảy trật nhịp hết trơn, vậy mà clip vẫn lên. Bình luận toàn là \"anh này tự tin ghê\". (Danh tiếng +1)"));
                    });
                })), Bye } },

            new HapDef { id = "ca_tre", title = Lang.T("Xe cá lật"), face = "khach-nam", who = Lang.T("Chú chở cá"), actors = new[] { "ped-vendor" },
                bubble = Lang.T("Cá! Cá nhảy ra hết rồi!"), intro = Lang.T("Thùng cá sau xe chú bị bung, mấy con cá nhảy tưng tưng trên mặt đường. Chú một mình chụp không xuể."),
                choices = g => new[] { (Lang.T("Phụ chụp cá"), (Action)(() =>
                {
                    g.Skip(10); Life.Soul(g, 1);
                    int ca = Bag.Find("ca");
                    bool got = ca >= 0 && Bag.Put(g, ca, 2) == null;
                    Say(g, Lang.T("Chụp được hết rồi! Tay nghề bắt cá của con cũng ghê ta. ") + (got ? Lang.T("Nè, lấy hai con cá về kho tộ.") : Lang.T("Tính cho con cá mà túi con đầy rồi.")));
                })), Bye } },

            new HapDef { id = "chim", title = Lang.T("Chim phóng sinh"), face = "ong-cu", who = Lang.T("Ông bán chim"), actors = new[] { "ped-uncle" }, h0 = 6, h1 = 12,
                bubble = Lang.T("Mua chim phóng sinh lấy phước!"), intro = Lang.T("Ông cụ ngồi bên lồng chim sẻ. \"Mua một con thả đi, lấy phước đầu ngày. Hai chục.\""),
                choices = g => new[] {
                    (Lang.T("Mua thả một con (20k)"), (Action)(() => { if (!Life.Spend(g, 20000)) return; Life.Soul(g, 1); Needs.Buff("vui"); Me(g, Lang.T("Chim bay lên, vòng một vòng rồi đáp xuống mái nhà ông cụ, chui lại vô lồng. Ông cụ quay mặt đi.")); })),
                    (Lang.T("Hỏi chim có quay về không"), (Action)(() => Say(g, Lang.T("Quay về chi! Chim trời mà. ...Ờ thì, thỉnh thoảng nó nhớ nhà.")))), Bye } },

            // bản giờ thật (PLAN_CAU_CA.md mục 5, chốt với Gemini): thêm chuyện nhỏ bên đường, toàn hình LimeZu có sẵn
            new HapDef { id = "thung_xoai", title = Lang.T("Thùng xoài rơi"), face = "khach-nu", who = Lang.T("Chị bán xoài"), actors = new[] { "ped-lan", "prop:props/mini/box" }, h0 = 6, h1 = 18,
                bubble = Lang.T("Trời ơi, rớt hết rồi!"), intro = Lang.T("Dây ràng bung, thùng xoài sau xe chị bán trái cây đổ tràn ra vỉa hè, trái lăn tứ tung. \"Trời ơi, rớt hết rồi! Em lượm phụ chị với.\""),
                choices = g => new[] {
                    (Lang.T("Dựng xe lượm phụ"), (Action)(() => { g.Skip(5); Life.Rep(g, 1); Life.Soul(g, 1); SongLau.Give(g, "xoai", 2); Say(g, Lang.T("Cảm ơn em nha, cầm hai trái về ăn lấy thảo. (+2 xoài chín)")); })),
                    (Lang.T("Ràng lại dây giùm"), (Action)(() => { Life.Rep(g, 1); Say(g, Lang.T("Chà, em ràng chặt dữ, kiểu này chạy qua ổ gà cũng không rớt. Cảm ơn em nghen!")); })), Bye } },

            new HapDef { id = "tien_boa", title = Lang.T("Khách chạy theo"), face = "khach-nam", who = Lang.T("Khách hồi nãy"), actors = new[] { "ped-man" },
                bubble = Lang.T("Anh ơi! Anh ơi!"), intro = Lang.T("Một người chạy theo vẫy rối rít, thở không ra hơi: \"Anh ơi! Anh ơi! Quên lấy tiền cà phê nè! Hồi nãy giao lẹ quá chưa kịp đưa.\""),
                choices = g => new[] {
                    (Lang.T("Nhận, cảm ơn anh"), (Action)(() => { Life.Pay(g, 20000); Sfx.Play("coin"); Say(g, Lang.T("Cầm đi, cầm đi. Lần sau đặt nữa nhớ nhận đơn anh nha. (+20k)")); })),
                    (Lang.T("Thôi khỏi anh ơi"), (Action)(() => { Life.Rep(g, 2); Say(g, Lang.T("Trời, dễ thương dữ. Anh đánh giá năm sao cho. (Danh tiếng +2)")); })) } },

            new HapDef { id = "banh_mi", title = Lang.T("Xe bánh mì"), face = "khach-nu", who = Lang.T("Cô bán bánh mì"), actors = new[] { "ped-chimai", "prop:props/cart-banhmi" }, h0 = 5, h1 = 11,
                bubble = Lang.T("Bánh mì nóng giòn đây!"), intro = Lang.T("\"Bánh mì nóng giòn đây! Bánh mì thịt, bánh mì chả, mười lăm ngàn một ổ!\" Lò than còn đỏ, bánh mới nướng còn nóng."),
                choices = g => new[] {
                    (Lang.T("Ăn liền một ổ (15k)"), (Action)(() => { if (!Life.Spend(g, 15000)) return; Needs.full = Mathf.Min(100, Needs.full + 30); Needs.Buff("vui"); Me(g, Lang.T("Ổ bánh mì nóng hổi, pate béo, đồ chua giòn. Ăn tại chỗ ngon thiệt. (+30 no)")); })),
                    (Lang.T("Mua mang theo (15k)"), (Action)(() => { if (!Life.Spend(g, 15000)) return; if (SongLau.Give(g, "banhmi", 1) == 0) Life.Pay(g, 15000); Me(g, Lang.T("Cô gói giấy báo, cột thun. Bỏ vô túi để dành.")); })), Bye } },

            new HapDef { id = "bong_bong", title = Lang.T("Bong bóng bay mất"), face = "be-na", who = Lang.T("Bé gái"), actors = new[] { "ped-girl", "ped-bena" }, h0 = 8, h1 = 20,
                bubble = Lang.T("Bong bóng con bay mất rồi!"), intro = Lang.T("Bé gái ngước lên, mếu máo. Trái bong bóng đỏ vướng ngay mái hiên. \"Bong bóng con bay mất rồi!\""),
                choices = g => new[] {
                    (Lang.T("Đứng lên yên xe với lấy"), (Action)(() => { if (Random.value < .75f) { Life.Soul(g, 2); Needs.Buff("vui"); Say(g, Lang.T("Chú shipper hay quá! Con cho chú cục kẹo nè.")); } else { Needs.Hurt(1); Say(g, Lang.T("Bong bóng vừa với tới thì bụp, bể mất. Mẹ bé chạy ra, cười: \"Thôi, để chị mua trái khác.\"")); } })),
                    (Lang.T("Mua trái mới ở góc đường (10k)"), (Action)(() => { if (!Life.Spend(g, 10000)) return; Life.Soul(g, 2); Life.Rep(g, 1); Say(g, Lang.T("Trái màu xanh nè! Con cột vô cổ tay luôn cho khỏi bay.")); })), Bye } },

            new HapDef { id = "hoi_duong", title = Lang.T("Hỏi đường"), face = "ong-cu", who = Lang.T("Ông khách lạ"), actors = new[] { "ped-uncle" }, h0 = 7, h1 = 21,
                bubble = Lang.T("Chú em ơi, cho hỏi đường chút!"), intro = Lang.T("Ông khách cầm tờ giấy ghi địa chỉ, xoay qua xoay lại. \"Chú em ơi, nhà số này đi đường nào? Tui hỏi ba người, ba người chỉ ba hướng.\""),
                choices = g => new[] {
                    (Lang.T("Chỉ đường kỹ lưỡng"), (Action)(() => { Life.Rep(g, 1); Say(g, Lang.T("Quẹo phải, hai ngã tư, nhà có giàn bông giấy. Rồi rồi, nhớ rồi! Cảm ơn chú em.")); })),
                    (Lang.T("Chở ông tới luôn"), (Action)(() => { g.Skip(10); Life.Pay(g, 30000); Life.Rep(g, 2); Sfx.Play("coin"); Say(g, Lang.T("Đúng nhà rồi! Cầm chút tiền xăng nghen, không là tui ngại. (+30k)")); })), Bye } },

            new HapDef { id = "meo_duong", title = Lang.T("Mèo nằm giữa đường"), face = "shipper", who = "", actors = new[] { "cat:muop" }, h0 = 6, h1 = 22,
                bubble = Lang.T("Meo~"), intro = Lang.T("Một con mèo cam nằm ngửa giữa lối đi, phơi bụng ra nắng. Xe nào chạy tới nó cũng chỉ hé một mắt."),
                choices = g => new[] {
                    (Lang.T("Ẵm nó lên lề"), (Action)(() => { Needs.Buff("vui"); Life.Soul(g, 1); Me(g, Lang.T("Nó để yên cho ẵm, kêu rừ rừ. Đặt xuống lề xong nó lăn ra nằm tiếp. (Vui vẻ)")); })),
                    (Lang.T("Gãi bụng nó"), (Action)(() => { if (Random.value < .5f) { Needs.Buff("vui"); Me(g, Lang.T("Gãi được ba cái, nó ôm chặt tay bạn bằng bốn chân rồi mới chịu buông.")); } else { Needs.Hurt(1); Me(g, Lang.T("Nó ôm chặt tay bạn bằng bốn chân rồi cắn nhẹ một cái.")); } })), Bye } },

            // anh Chín Chắn (ChinChan.cs): không phải chuyện chọn một lần mà nói mấy câu, hợp giờ hợp trời. Đang live trên điện thoại thì không đứng đây
            new HapDef { id = ChinChan.ID, title = ChinChan.Name, face = "chin", who = ChinChan.Name, actors = new[] { "ped-chin" }, h0 = 7, h1 = 24, w = 2,
                bubble = Lang.T("Em ơi, lại đây anh bảo!"), intro = "", can = ChinChan.Outside, shout = ChinChan.Shout, open = ChinChan.Meet, choices = g => new[] { Bye } },
        });



        // ---------- bản 1.7c: chuyện ở Phố Noel (map 8 chỉ mở mùa Giáng Sinh) ----------
        public static HapDef[] Noel => _Noel.V;
        static readonly Tr<HapDef[]> _Noel = new Tr<HapDef[]>(() => new[]
        {
            new HapDef { id = "noel_gia", title = Lang.T("Ông già Noel bán tuyết"), face = "khach-nam", who = Lang.T("Ông Noel lạ"), actors = new[] { "ped-santa", "prop:props/m8/sack" }, map = PhoNoel.MAP, h0 = 16, h1 = 23,
                bubble = Lang.T("Tuyết thật đây! Tuyết nhập khẩu!"), intro = Lang.T("Một ông già Noel râu dán lệch, kéo cái bao đỏ: \"Tuyết thật từ Bắc Cực nè! Một bịch 50k, về bỏ tủ lạnh xài cả năm!\" Bịch tuyết đang chảy nước tong tong."),
                choices = g => new[] {
                    (Lang.T("Mua một bịch cho vui (50k)"), (Action)(() => { if (!Life.Spend(g, 50000)) return; Needs.Buff("vui"); Say(g, Lang.T("Vừa cầm tới tay thì bịch tuyết thành bịch nước. Ông ta tỉnh bơ: \"Tuyết Bắc Cực nó vậy đó, nhớ nhà nên khóc!\" Bị lừa mà bạn cười muốn xỉu. (Vui vẻ)")); })),
                    (Lang.T("Hỏi: \"Bắc Cực ở quận mấy vậy ông?\""), (Action)(() => { Life.Rep(g, 1); Say(g, Lang.T("Ông ta ấp úng: \"Quận... Bắc Cực.\" Mấy người xung quanh cười ồ. Ông ta kéo bao chạy mất, để lại bộ râu dán trên cột điện. (Danh tiếng +1)")); })), Bye } },

            new HapDef { id = "thanh_ca", title = Lang.T("Đội hát thánh ca"), face = "co-gai", who = Lang.T("Đội hát dạo"), actors = new[] { "ped-girl", "ped-lan", "ped-man" }, map = PhoNoel.MAP, h0 = 17, h1 = 23,
                bubble = Lang.T("Jingle bell, jingle bell..."), intro = Lang.T("Ba người đội nón đỏ đứng dưới cột đèn hát thánh ca, một người cầm cái lon làm trống. \"Anh shipper hát chung một bài không? Thiếu giọng nam!\""),
                choices = g => new[] {
                    (Lang.T("Hát chung một bài"), (Action)(() => { g.Skip(10); Needs.Buff("vui"); Life.Soul(g, 1); Say(g, Lang.T("Bạn hát theo \"Jingle bell\", lời thì tự chế bằng tiếng Việt. Người đi đường dừng lại vỗ tay, có người bỏ tiền vô lon. Cả đội chia cho bạn 20k. (Vui vẻ, +20k)")); Life.Pay(g, 20000); })),
                    (Lang.T("Bỏ tiền vô lon (10k)"), (Action)(() => { if (!Life.Spend(g, 10000)) return; Life.Rep(g, 1); Say(g, Lang.T("Cả đội hát tặng riêng bạn câu \"Chúc anh shipper Giáng Sinh an lành\". Nghe mát ruột ghê. (Danh tiếng +1)")); })), Bye } },

            new HapDef { id = "thu_mat", title = Lang.T("Lá thư gửi ông Noel"), face = "be-na", who = Lang.T("Bé gái"), actors = new[] { "ped-bena" }, map = PhoNoel.MAP, h0 = 16, h1 = 22,
                bubble = Lang.T("Thư của con bay mất rồi..."), intro = Lang.T("Bé gái đứng mếu máo: \"Con viết thư cho ông Noel mà gió thổi bay lên mái nhà rồi. Không có thư ông không biết con muốn gì.\""),
                choices = g => new[] {
                    (Lang.T("Leo lên lấy giùm"), (Action)(() => { g.Skip(10); Needs.Hurt(1); Life.Soul(g, 2); Say(g, Lang.T("Bạn leo lên mái tôn lấy lá thư. Vô tình đọc trúng một dòng: \"Con xin ông cho ba con chạy xe đỡ nắng.\" Ba bé cũng làm shipper. Bạn đưa lại lá thư, xoa đầu bé, không nói gì.")); })),
                    (Lang.T("Hứa sẽ chuyển lời cho ông Noel"), (Action)(() => { Life.Soul(g, 1); Say(g, Lang.T("Bạn chạy ra quảng trường kể cho Ông Noel Bảy Râu nghe. Ông gật đầu, móc trong bao ra con gấu bông: \"Đưa bé giùm ông. Nói ông nhận được thư rồi, gió đem tới đó.\"")); })), Bye } },

            new HapDef { id = "may_tuyet", title = Lang.T("Máy phun tuyết hư"), face = "khach-nam", who = Lang.T("Chủ shop"), actors = new[] { "ped-boss", "prop:props/m8/globe" }, map = PhoNoel.MAP, h0 = 16, h1 = 23,
                bubble = Lang.T("Tuyết ơi! Ra đi tuyết ơi!"), intro = Lang.T("Ông chủ shop đứng đập cái máy phun tuyết bọt xà bông. Máy ho sặc sụa, phun ra một cục bọt to bằng cái nón, rồi tắt ngóm. \"Có ai biết sửa không? Khách đang đợi chụp hình!\""),
                choices = g => new[] {
                    (Lang.T("Lắc lắc, gõ gõ thử"), (Action)(() =>
                    {
                        if (Random.value < .6f) { Life.Pay(g, 40000); Needs.Buff("vui"); Say(g, Lang.T("Bạn gõ một cái vô hông máy, nó phun tuyết bọt trắng xóa cả khúc đường. Con nít la hét, ai cũng chụp hình. Ông chủ dúi 40k: \"Thợ sửa xịn!\" (+40k)")); }
                        else { Needs.Hurt(1); Say(g, Lang.T("Máy phun nguyên cục bọt vô mặt bạn, phủ trắng cả người. Bạn thành ông già tuyết. Mấy đứa nhỏ bu lại đòi chụp hình chung. (-1 sức khỏe)")); }
                    })),
                    (Lang.T("Khuyên ông mua cục nước đá"), (Action)(() => { Life.Rep(g, 1); Say(g, Lang.T("Ông chủ nghĩ một hồi rồi mua một thùng đá bào rải trước cửa. Con nít ngồi bốc đá chơi \"tuyết Sài Gòn\". Ông chủ cảm ơn, khen bạn lanh trí. (Danh tiếng +1)")); })), Bye } },

            new HapDef { id = "tuan_loc", title = Lang.T("Tuần lộc chạy lạc"), face = "chi-mai", who = Lang.T("Chị dắt chó"), actors = new[] { "dog", "ped-chimai" }, map = PhoNoel.MAP, h0 = 16, h1 = 23,
                bubble = Lang.T("Ai thấy con tuần lộc nhà tui không?"), intro = Lang.T("Chó vàng đeo sừng nhựa chạy vòng vòng, chuông cổ leng keng. Chị chủ thở hổn hển: \"Tuần lộc! Lại đây coi! Ông Bảy mượn nó kéo xe quà, giờ chạy mất tiêu rồi!\""),
                choices = g => new[] {
                    (Lang.T("Dụ nó bằng bánh"), (Action)(() => { g.Skip(5); Life.Soul(g, 1); Needs.Buff("vui"); Say(g, Lang.T("Nó ngoắc đuôi chạy lại, liếm tay bạn. Chị chủ mừng húm: \"May quá có em!\" Ông Noel Bảy Râu đứng đằng xa la lớn: \"Tuần lộc về rồi!\" (Vui vẻ)")); })),
                    (Lang.T("Rượt theo bằng xe"), (Action)(() => { g.Skip(10); Needs.Hurt(1); Life.Rep(g, 1); Say(g, Lang.T("Bạn rượt nó ba vòng quanh quảng trường, nó tưởng giỡn nên chạy càng hăng. Cuối cùng nó tự dừng lại trước quán cacao, ngồi thở. Khách trong quán cười quá trời. (Danh tiếng +1)")); })), Bye } },
        });

        // ---------- bản 1.7b: chuyện ở bãi trại Hồ Trăng Rằm (map 7 chỉ mở đêm rằm, mùa Trung Thu) ----------
        public static HapDef[] Camp => _Camp.V;
        static readonly Tr<HapDef[]> _Camp = new Tr<HapDef[]>(() => new[]
        {
            new HapDef { id = "leu_bay", title = Lang.T("Cái lều biết bay"), face = "be-na", who = Lang.T("Bé cắm trại"), actors = new[] { "ped-bena", "prop:props/m7/sleeping_bag_2" }, map = HoTrang.MAP, h0 = 17, h1 = 30,
                bubble = Lang.T("Lều con bay rồi! Ai giữ giùm với!"), intro = Lang.T("Gió từ mặt hồ thổi tới, cái lều của bé gái lăn lông lốc, sắp rớt xuống hồ. Ba mẹ bé đang lo nướng bắp nên không để ý."),
                choices = g => new[] {
                    (Lang.T("Rượt theo, chụp lại cái lều"), (Action)(() => { g.Skip(10); Needs.Hurt(1); Life.Soul(g, 2); Needs.Buff("vui"); Say(g, Lang.T("Bạn chạy theo, chụp lấy cái lều ngay mép nước, ướt một chiếc giày. Bé đóng cọc lại, cột thêm cục đá cho chắc rồi tặng bạn trái bắp nướng cháy một nửa. (Vui vẻ)")); })),
                    (Lang.T("La lớn: \"Lều của ai bay kìa!\""), (Action)(() => { Life.Rep(g, 1); Say(g, Lang.T("Cả trại quay lại, mấy ông cha nhào ra chụp. Cứu được cái lều mà một ông lọt xuống hồ, cả trại cười rần. (Danh tiếng +1)")); })), Bye } },

            new HapDef { id = "ca_chep", title = Lang.T("Cá chép râu dài"), face = "ong-cu", who = Lang.T("Ông câu đêm"), actors = new[] { "ped-uncle", "prop:props/m7/basket_1" }, map = HoTrang.MAP, h0 = 18, h1 = 30,
                bubble = Lang.T("Suỵt! Nó sắp lên rồi..."), intro = Lang.T("Một ông già ngồi câu ven hồ, cần câu không có lưỡi. \"Tui đâu có câu cá. Tui chờ con chép râu dài. Rằm nào nó cũng ngoi lên ngó trăng. Ai thấy được nó thì năm đó làm ăn khấm khá. Ngồi chờ chung không?\""),
                choices = g => new[] {
                    (Lang.T("Ngồi chờ chung (20 phút)"), (Action)(() =>
                    {
                        g.Skip(20);
                        if (Random.value < (DoiMa.FullMoon(g) ? .45f : .3f)) { Life.Pay(g, 80000); Life.Rep(g, 2); Life.Add("ca_chep_seen"); Say(g, Lang.T("Mặt hồ gợn lên. Một con cá chép to như cái mâm, râu dài thườn thượt, ngoi đầu lên ngó trăng, ngó qua bạn, rồi lặn mất. Ông già run run dúi vô tay bạn 80k: \"Lộc của con đó. Ba chục năm rồi tui mới thấy nó lần nữa.\" (+80k, Danh tiếng +2)")); }
                        else { Needs.Buff("vui"); Say(g, Lang.T("Hai ông cháu ngồi im ru. Cá không lên, mà trăng lên đẹp quá. Ông già nói: \"Không thấy cá thì ngắm trăng vậy. Cũng đẹp mà.\" (Vui vẻ)")); }
                    })),
                    (Lang.T("Hỏi ông sao cần câu không có lưỡi"), (Action)(() => { Life.Soul(g, 1); Say(g, Lang.T("\"Có lưỡi, lỡ nó cắn câu thì sao? Tui chỉ muốn ngó nó thôi, đâu có muốn bắt.\"")); })), Bye } },

            new HapDef { id = "cau_hon", title = Lang.T("Cầu hôn bên hồ"), face = "khach-nam", who = Lang.T("Anh chàng run tay"), actors = new[] { "ped-man", "ped-girl" }, map = HoTrang.MAP, h0 = 18, h1 = 24,
                bubble = Lang.T("Anh ơi, giúp em một chuyện thôi!"), intro = Lang.T("Một anh chàng kéo bạn ra sau gốc thông, nói nhỏ: \"Em tính cầu hôn bạn gái trên cầu ván. Anh quay clip giùm em nha, lúc em quỳ xuống thì mở nhạc lên. Em run quá!\""),
                choices = g => new[] {
                    (Lang.T("Quay clip thật đẹp"), (Action)(() => { g.Skip(10); Life.Rep(g, 2); Life.Soul(g, 1); Say(g, Lang.T("Anh chàng quỳ xuống, cô gái che miệng rồi gật đầu lia lịa. Bạn quay được trọn cảnh đó dưới ánh trăng. Hai người coi lại clip mà cười hoài. (Danh tiếng +2)")); })),
                    (Lang.T("Mở nhạc \"Ánh trăng nói hộ lòng tôi\""), (Action)(() => { Needs.Buff("vui"); Life.Soul(g, 1); Say(g, Lang.T("Nhạc vừa lên, cả trại ngưng nói chuyện. Cô gái gật đầu, cả trại vỗ tay rần rần. Anh chàng mừng muốn rớt nước mắt. (Vui vẻ)")); })),
                    (Lang.T("Mở nhầm nhạc xe kem"), (Action)(() => { Life.Rep(g, -1); Say(g, Lang.T("Tiếng nhạc xe kem vang lên đúng lúc anh chàng quỳ xuống. Cô gái cười quá trời rồi gật đầu, còn anh chàng liếc bạn muốn cháy mặt.")); })), Bye } },

            new HapDef { id = "den_mac", title = Lang.T("Đèn trời mắc cây"), face = "con-trai", who = Lang.T("Thằng nhỏ"), actors = new[] { "ped-batu", "prop:props/m7-tree-3" }, map = HoTrang.MAP, h0 = 18, h1 = 30,
                bubble = Lang.T("Đèn của con mắc trên cây rồi..."), intro = Lang.T("Cái đèn trời của thằng nhỏ vừa thả lên đã mắc vô ngọn thông, cháy đỏ, sát mấy lá cây. Thằng nhỏ mếu máo: \"Con ước cho ba hết đau lưng mà đèn mắc cây rồi...\""),
                choices = g => new[] {
                    (Lang.T("Leo lên gỡ xuống"), (Action)(() =>
                    {
                        g.Skip(10);
                        if (Random.value < .7f) { Life.Soul(g, 3); Say(g, Lang.T("Bạn leo lên gỡ cái đèn khỏi nhánh thông rồi thả lại. Đèn bay thẳng lên trời, thằng nhỏ nhảy cẫng lên.")); }
                        else { Needs.Hurt(3); Life.Soul(g, 2); Say(g, Lang.T("Gỡ được cái đèn thì cành gãy, bạn té cái bịch xuống đống lá thông. Đèn vẫn bay lên được. Thằng nhỏ đỡ bạn dậy: \"Giờ tới anh đau lưng rồi.\" (-3 sức khỏe)")); }
                    })),
                    (Lang.T("Gọi Chú Năm đem sào ra"), (Action)(() => { g.Skip(5); Life.Soul(g, 1); Say(g, Lang.T("Chú Năm vác cây sào tre dài thòng ra, khều một cái là đèn bay lên. \"Năm nào cũng có đèn mắc trên cây này. Coi bộ cây này có duyên với đèn trời ghê.\"")); })), Bye } },

            new HapDef { id = "bap_luoc", title = Lang.T("Nồi bắp chung"), face = "chi-mai", who = Lang.T("Chị trại bên"), actors = new[] { "ped-chimai", "prop:props/m7/barbecue_1" }, map = HoTrang.MAP, h0 = 17, h1 = 24,
                bubble = Lang.T("Bắp nướng mỡ hành đây! Lại ăn chung nè!"), intro = Lang.T("Trại bên cạnh nướng cả bao bắp, thơm lừng mỡ hành. \"Nhà chị mua dư, ăn không hết. Qua ăn chung đi, kể chị nghe mấy chuyện giao hàng với!\""),
                choices = g => new[] {
                    (Lang.T("Ăn chung, kể chuyện bom hàng"), (Action)(() => { g.Skip(15); string e = Needs.Eat(20, 2, "am"); Life.Soul(g, 1); Say(g, e ?? Lang.T("Bạn kể vụ khách đặt mười ly trà sữa rồi tắt máy. Cả trại vừa nghe vừa la \"trời ơi\". Bắp nóng hổi, mỡ hành béo ngậy, mọi người ngồi ăn tới khuya. (Ấm bụng)")); })),
                    (Lang.T("Góp 20k mua thêm nước"), (Action)(() => { if (!Life.Spend(g, 20000)) return; Life.Rep(g, 1); Needs.Buff("vui"); Say(g, Lang.T("Bạn chạy ra sạp mua mấy chai nước ướp lạnh. Trại bên đem nguyên rổ bắp qua, còn dặn rằm sau nhớ ghé nữa. (Vui vẻ, Danh tiếng +1)")); })), Bye } },

            new HapDef { id = "ma_cam_trai", title = Lang.T("Ma đi cắm trại"), face = "ma-xanh", who = Lang.T("Ma xanh"), actors = new[] { "ped-ghostg", "ped-ghost", "prop:props/m7/sleeping_bag_5" }, map = HoTrang.MAP, h0 = 20, h1 = 30,
                bubble = Lang.T("Ê! Người quen trên đồi nè!"), intro = Lang.T("Hai cái bóng trắng trải túi ngủ cạnh bờ hồ, có cả nồi lẩu không có lửa. Ma xanh vẫy bạn: \"Rằm nào tụi tui cũng xuống đây cắm trại. Người ta tưởng tụi tui hóa trang, còn khen đẹp! Mà đừng nói ai nghen.\""),
                choices = g => new[] {
                    (Lang.T("Ngồi chơi với hai con ma"), (Action)(() => { g.Skip(15); Needs.Buff("vui"); Life.Soul(g, 2); Say(g, Life.N("haunt_done") > 0 ? Lang.T("Tụi nó kể Bà Bảy rằm này cũng muốn xuống mà ngại đông người. Ma xanh nhờ bạn thả giùm một cái đèn cho Bà Bảy. Ngồi một hồi bạn quên luôn là đang ngồi với ma. (Vui vẻ)") : Lang.T("Tụi nó kể chuyện trên Đồi Sương Mù, về một bà cụ trong căn biệt thự chờ đơn hàng mấy chục năm. Nghe vừa sợ vừa tò mò. (Vui vẻ)")); })),
                    (Lang.T("Giới thiệu với trại bên là \"bạn cosplay\""), (Action)(() => { Life.Rep(g, 1); Say(g, Lang.T("Trại bên xin chụp hình chung, khen \"hóa trang xịn quá, như thiệt\". Ma xanh tạo dáng ba chục kiểu. Hình nào cũng chỉ có trại bên với một đám sương. (Danh tiếng +1)")); })), Bye } },
        });

        // ---------- bản 1.7: chuyện lạ trên Đồi Sương Mù (chỉ gặp ở map này, ban đêm; giờ > 24 là sau nửa đêm) ----------
        public static HapDef[] Night => _Night.V;
        static readonly Tr<HapDef[]> _Night = new Tr<HapDef[]>(() => new[]
        {
            new HapDef { id = "ao_trang", title = Lang.T("Cô gái áo trắng"), face = "co-gai", who = Lang.T("Cô gái áo trắng"), actors = new[] { "ped-girl" }, map = DoiMa.MAP, h0 = 18, h1 = 30,
                bubble = Lang.T("Anh shipper ơi... cho em quá giang..."), intro = Lang.T("Một cô gái tóc dài đứng một mình bên vệ đường trong sương, vẫy tay. Cô nói nhỏ: \"Anh chở em xuống chân đồi được không? Em bị lạc lâu rồi.\""),
                choices = g => new[] {
                    (Lang.T("Chở cô gái xuống chân đồi"), (Action)(() =>
                    {
                        g.Skip(10); Life.Soul(g, 2); Life.Add("ao_trang_rides");
                        if (Random.value < .5f) { Life.Pay(g, 100000); Me(g, Lang.T("Chạy được một đoạn, bạn thấy phía sau nhẹ hẳn. Nhìn lại, yên sau trống trơn, chỉ còn tờ 100k gấp làm tư, vẫn còn ấm. Bạn chạy một mạch, không dám ngoái lại. (+100k)")); }
                        else Me(g, Lang.T("Tới chân đồi, cô gái bước xuống, cảm ơn rồi đi thẳng vô... bức tường. Bạn đứng hình mười giây. Trên yên sau còn một bông hoa huệ trắng."));
                    })),
                    (Lang.T("Hỏi cô gái nhà ở đâu"), (Action)(() => Say(g, Lang.T("Nhà em... ngay dưới chân anh đó. Em giỡn thôi, nhà em ở xóm dưới mà đi lạc nãy giờ.")))), Bye } },

            new HapDef { id = "san_ma", title = Lang.T("Livestream săn ma"), face = "khach-nam", who = Lang.T("Kênh \"Săn Ma Không Sợ\""), actors = new[] { "ped-boss", "ped-lan", "prop:props/ringlight" }, map = DoiMa.MAP, h0 = 18, h1 = 30,
                bubble = Lang.T("Cả nhà ơi, tối nay mình sẽ GẶP MA THẬT!"), intro = Lang.T("Hai bạn trẻ dựng đèn livestream giữa đường. \"Hai ngàn người đang xem nè! Anh shipper ơi, anh chạy đây hoài có thấy ma hông? Vô live với tụi em một chút đi!\""),
                choices = g => new[] {
                    (Lang.T("Lên live kể chuyện ma (được trả 80k)"), (Action)(() => { g.Skip(15); Life.Pay(g, 80000); Life.Rep(g, 1); Say(g, Lang.T("Bạn kể chuyện đơn hàng giao trễ ba mươi năm. Người xem tăng lên năm ngàn, bình luận toàn \"rùng mình\". Tụi nhỏ chuyển khoản cảm ơn 80k. (Danh tiếng +1)")); })),
                    (Lang.T("Nhờ Ma Mỡ hù tụi nó"), (Action)(() =>
                    {
                        if (Life.N("mamo_met") == 0) { Me(g, Lang.T("Bạn gọi: \"Ma Mỡ ơi!\" Không ai trả lời. Hai bạn trẻ nhìn bạn khó hiểu. Chắc phải gặp Ma Mỡ ở ga trước đã.")); return; }
                        Life.Rep(g, 2); Needs.Buff("vui"); Life.Add("san_ma_scared");
                        Me(g, Lang.T("Ma Mỡ chui ngay vô khung hình: \"HÙ!\". Hai đứa hét lên rồi bỏ chạy, bỏ lại cái đèn. Clip nổi rần rần: \"Ma thật xuất hiện trên live\". Ma Mỡ đem chuyện đi khoe khắp đồi. (Danh tiếng +2, vui vẻ)"));
                    })), Bye } },

            new HapDef { id = "qua_no", title = Lang.T("Con quạ đòi nợ"), face = "qua", who = Lang.T("Con quạ"), actors = new[] { "prop:props/m6g/crow_front" }, map = DoiMa.MAP, h0 = 18, h1 = 30,
                bubble = Lang.T("CÒN NỢ! CÒN NỢ!"), intro = Lang.T("Một con quạ đen đậu trên cột rào, nghiêng đầu nhìn bạn, kêu rõ từng chữ: \"CÒN NỢ! CÒN NỢ!\". Bạn không nhớ mình nợ ai trên đồi này."),
                choices = g => new[] {
                    (Lang.T("Đưa nó 10k cho yên chuyện"), (Action)(() =>
                    {
                        if (!Life.Spend(g, 10000)) return;
                        string[] pool = { "ve-chai", "day-dong", "linh-kien" };
                        int gi = Bag.Find(pool[Random.Range(0, pool.Length)]);
                        bool got = gi >= 0 && Bag.Put(g, gi, 1) == null;
                        Me(g, Lang.T("Con quạ ngậm tờ 10k bay đi, một lát quay lại thả xuống trước mặt bạn ") + (got ? Bag.Defs[gi].name.ToLower() : Lang.T("một cái nắp chai")) + Lang.T(". \"HẾT NỢ!\". Làm ăn sòng phẳng ghê."));
                    })),
                    (Lang.T("Cãi lại: \"Tao có nợ ai đâu!\""), (Action)(() => { Needs.Hurt(1); Me(g, Lang.T("Nó mổ một phát vô nón bảo hiểm, cốc! Rồi bay vòng vòng trên đầu bạn kêu \"CÒN NỢ!\" suốt hai khúc đường.")); })), Bye } },

            new HapDef { id = "xin_keo", title = Lang.T("Cho kẹo hay bị ghẹo"), face = "bi-ngo", who = Lang.T("Ba đứa nhỏ"), actors = new[] { "ped-pumpkin", "ped-ghostg", "ped-pumpkin" }, map = DoiMa.MAP, h0 = 18, h1 = 23,
                bubble = Lang.T("Cho kẹo hay bị ghẹo nè!"), intro = Lang.T("Ba đứa nhỏ, hai đứa đội nón bí đỏ, đứa còn lại trùm khăn xanh lè, chặn đầu xe. \"Cho kẹo hay bị ghẹo! Hông có kẹo là tụi em dán giấy đầy xe anh đó!\""),
                choices = g => new[] {
                    (Lang.T("Mua kẹo cho tụi nhỏ (15k)"), (Action)(() => { if (!Life.Spend(g, 15000)) return; Life.Soul(g, 2); Needs.Buff("vui"); Say(g, Lang.T("Yeeee! Cảm ơn anh shipper! Đứa trùm khăn xanh mừng quá bay vọt lên... ủa, bay thiệt hả?! Nó cười hì hì rồi biến mất trong sương.")); })),
                    (Lang.T("Không có kẹo"), (Action)(() => { g.Skip(5); Me(g, Lang.T("Ba đứa dán đầy giấy lên xe bạn, mỗi tờ vẽ một con ma cười. Gỡ mất năm phút. Mà vẽ cũng dễ thương.")); })), Bye } },

            new HapDef { id = "cuoi_ma", title = Lang.T("Đám cưới trong sương"), face = "ba-bay", who = Lang.T("Chú rể ma"), actors = new[] { "ped-ghost", "ped-ghostg", "prop:props/m6g/medium_yellow_lights_pumpkin_2" }, map = DoiMa.MAP, h0 = 19, h1 = 30,
                bubble = Lang.T("Hôm nay tụi tui cưới! Vô chung vui đi!"), intro = Lang.T("Hai con ma, một trắng một xanh, đứng giữa đường cạnh mấy trái bí đỏ thắp đèn. \"Tụi tui quen nhau từ năm 1960, giờ mới dám cưới. Không có ai làm chứng, anh làm chứng giùm được hông?\""),
                choices = g => new[] {
                    (Lang.T("Làm chứng, nhảy một bài mừng"), (Action)(() => { g.Skip(20); Needs.Buff("vui"); Life.Soul(g, 2); Life.Add("cuoi_ma"); Say(g, Lang.T("Bạn nhảy một bài, ma cả đồi kéo ra vỗ tay. Cô dâu ma tung bó hoa, bạn chụp được. Hoa làm bằng sương, tan ngay trong tay. (Vui vẻ)")); })),
                    (Lang.T("Mừng bao thư 20k"), (Action)(() => { if (!Life.Spend(g, 20000)) return; Life.Soul(g, 3); Life.Rep(g, 1); Say(g, Lang.T("Trời ơi người sống mừng cưới tụi tui! Từ giờ anh chạy trên đồi này, ma nào cũng nhường đường. (Danh tiếng +1)")); })), Bye } },

            new HapDef { id = "ship_lac", title = Lang.T("Shipper lạc trong sương"), face = "khach-nam", who = Lang.T("Shipper mới"), actors = new[] { "ped-man" }, map = DoiMa.MAP, h0 = 18, h1 = 30,
                bubble = Lang.T("Anh ơi! Đây là đâu vậy anh?!"), intro = Lang.T("Một shipper trẻ đứng cạnh xe, mặt tái mét, điện thoại mất sóng. \"Em đi giao đơn, bản đồ dẫn lên đây rồi tắt luôn. Em chạy vòng vòng qua cái nghĩa trang này ba lần rồi anh ơi!\""),
                choices = g => new[] {
                    (Lang.T("Chỉ đường ra ga tàu đêm"), (Action)(() => { Life.Rep(g, 2); Life.Soul(g, 1); Say(g, Lang.T("Dạ, em cảm ơn anh! Anh là người thật hả? ...Dạ, em hỏi vậy thôi. (Danh tiếng +2)")); })),
                    (Lang.T("Dẫn tận nơi, kể chuyện anh Tư Đèn cho nghe"), (Action)(() => { g.Skip(10); Life.Pay(g, 50000); Life.Rep(g, 1); Say(g, Lang.T("Ba mươi năm?! Thôi, em về kiếm việc văn phòng đây. ...Mà thôi, chắc em sạc pin dự phòng là được. Em gửi anh 50k tiền xăng.")); })), Bye } },

            new HapDef { id = "bo_xuong", title = Lang.T("Bộ xương mất xương"), face = "bo-xuong", who = Lang.T("Bộ xương"), actors = new[] { "prop:props/m6g/skeleton", "dog" }, map = DoiMa.MAP, h0 = 18, h1 = 30,
                bubble = Lang.T("Trả xương đây! Trả xương đây!"), intro = Lang.T("Một bộ xương ngồi bệt bên đường, thiếu mất một khúc ống quyển. Con chó xồm ngồi kế bên, ngậm khúc xương, đuôi ngoắc lia lịa. \"Nó tưởng tui là đồ ăn. Tui đi cà nhắc ba ngày nay rồi.\""),
                choices = g =>
                {
                    var l = new List<(string, Action)>();
                    int bm = Bag.Find("banhmi");
                    if (bm >= 0 && Bag.n[bm] > 0) l.Add((Lang.T("Đổi ổ bánh mì lấy khúc xương"), () => { Bag.n[bm]--; Life.Soul(g, 3); Life.Pay(g, 40000); Say(g, Lang.T("Con chó nhả xương ra đớp bánh mì. Bộ xương gắn khúc xương vô cái cạch, nhảy cẫng lên: \"Đi được rồi! Nè, 40k tui lượm dưới mộ, hông biết ai làm rớt.\"")); }));
                    l.Add((Lang.T("Rượt con chó"), () => { Needs.Hurt(2); g.Skip(5); bool ok = Random.value < .5f; if (ok) Life.Soul(g, 2); Say(g, ok ? Lang.T("Rượt hai vòng nghĩa trang, con chó mệt quá nhả khúc xương ra. Bộ xương cúi đầu cảm ơn thì rớt luôn cái đầu, phải lượm gắn lại.") : Lang.T("Con chó chạy nhanh hơn bạn, mất hút trong sương. Bộ xương thở dài: \"Thôi, mai tui đi chân giả.\"")); }));
                    l.Add(Bye);
                    return l.ToArray();
                } },

            new HapDef { id = "bi_ngo_lan", title = Lang.T("Bí đỏ lăn dốc"), face = "khach-nu", who = Lang.T("Cô Tư Bí Đỏ"), actors = new[] { "ped-pumpkin", "prop:props/m6g/long_pumpkin_1" }, map = DoiMa.MAP, h0 = 18, h1 = 23,
                bubble = Lang.T("Bí ơi! Đứng lại! Bí ơi!"), intro = Lang.T("Cô Tư ở tiệm Bí Đỏ rượt theo trái bí đỏ bự đang lăn lông lốc xuống dốc, trên mặt còn khắc nụ cười. \"Nó tự lăn đó! Cứ trái nào khắc mặt cười là lại bỏ trốn!\""),
                choices = g => new[] {
                    (Lang.T("Chạy xe chặn đầu trái bí"), (Action)(() => { g.Skip(5); bool ok = Random.value < .65f; if (ok) Life.Pay(g, 50000); else Needs.Hurt(2); Say(g, ok ? Lang.T("Bắt được rồi! Trái bí còn cười cười. Cảm ơn con, 50k nè, mai ghé tiệm cô bán rẻ cho.") : Lang.T("Trái bí nảy qua đầu xe, lăn mất vô sương. Bạn té nhẹ. Cô Tư thở dài: \"Thôi, chắc nó muốn đi đâu thì đi.\"")); })), Bye } },

            // shipper ma Tư Đèn: trước khi xong nhiệm vụ nhà ma thì hỏi đường, xong rồi thì đi giao cho ma cả đồi
            new HapDef { id = "tu_den", title = Lang.T("Chiếc Cub đỏ trong sương"), face = "anh-tu", who = Lang.T("Shipper áo mờ"), actors = new[] { "ped-ghostship" }, map = DoiMa.MAP, h0 = 19, h1 = 30,
                bubble = Lang.T("Em ơi... nhà Bà Bảy hướng nào?"), intro = Lang.T("Tiếng xe Cub nổ bành bạch trong sương rồi tắt máy. Một anh đội nón vải, người mờ như khói, ôm bịch đồ ăn nguội ngắt. \"Em ơi... anh chạy vòng vòng nãy giờ, kiếm hoài không ra cái nhà khách.\""),
                choices = g =>
                {
                    if (Life.N("haunt_done") > 0) return new[] {
                        (Lang.T("Chào anh Tư, nay giao gì đó?"), (Action)(() => { Needs.Buff("am"); Life.Soul(g, 1); Say(g, Lang.T("Ủa, em đó hả! Giờ anh giao hủ tiếu cho ma cả đồi, đơn nào cũng đúng giờ. Ba mươi năm rồi anh mới chạy giao hàng lại. Húp miếng nước lèo cho ấm bụng. (Ấm bụng)")); })),
                        (Lang.T("Đua một vòng nghĩa trang"), (Action)(() => { g.Skip(5); bool win = Random.value < .45f; if (win) Life.Pay(g, 50000); Say(g, win ? Lang.T("Em thắng! Anh đề máy lâu quá, xe đời 95 mà. Anh thua thì chịu, 50k nè. Tiền thiệt đó, anh mới lãnh lương.") : Lang.T("Anh Tư chạy xuyên qua bia mộ, đi đường tắt! Ăn gian quá trời. Anh cười khà khà: \"Ma mà em!\"")); })), Bye };
                    return new[] {
                        (Lang.T("Chỉ đường lên Biệt thự Bà Bảy"), (Action)(() => { Life.Soul(g, 1); Say(g, Lang.T("Cái nhà nhọn trên đỉnh đó hả? Anh tới rồi, mà lần nào cũng thấy mình ở dưới hầm. Em vô trước coi giùm anh, chắc Bà Bảy chờ lâu rồi.")); })),
                        (Lang.T("Hỏi anh giao đơn gì"), (Action)(() => Say(g, Lang.T("Một tô hủ tiếu, khách kêu từ năm 1995. Hồi đó làm gì có app, khách gọi điện ra quán, chủ sai anh chạy Cub đem lên, cho thêm năm trăm đồng tiền xăng. Mà đũa muỗng anh làm rớt đâu mất tiêu rồi, đem lên lấy gì khách ăn.")))), Bye };
                } },

            new HapDef { id = "ma_sac", title = Lang.T("Ma xin sạc pin"), face = "ma-xanh", who = Lang.T("Ma xanh"), actors = new[] { "ped-ghostg" }, map = DoiMa.MAP, h0 = 18, h1 = 30,
                bubble = Lang.T("Ai có sạc dự phòng hông? Năn nỉ!"), intro = Lang.T("Một con ma xanh lè ngồi bó gối bên đường, ôm cái điện thoại. \"Tui mất năm 2003, giờ mới được cháu đốt cho cái điện thoại cảm ứng. Mà trên này hông có sóng, pin cũng hết trơn. Tui muốn coi TikTok!\""),
                choices = g => new[] {
                    (Lang.T("Cho mượn sạc dự phòng"), (Action)(() => { g.Skip(10); Life.Soul(g, 2); Needs.Buff("vui"); Life.Add("ma_sac"); Say(g, Lang.T("Lên một vạch pin, nó mở camera trước ra chụp liền ba chục tấm. Tấm nào cũng trống trơn, chỉ có cái nền nghĩa trang. \"Trời ơi, ma mà cũng có filter làm đẹp hông anh?\" (Vui vẻ)")); })),
                    (Lang.T("Chỉ nó chạy xuống ga bắt sóng"), (Action)(() => { Life.Rep(g, 1); Say(g, Lang.T("Nó bay một mạch xuống ga. Năm phút sau nghe tiếng hét vọng lên: \"Có wifi! Có wifi! Mật khẩu là gì vậy trời?!\" (Danh tiếng +1)")); })), Bye } },

            new HapDef { id = "hoan_hang", title = Lang.T("Đơn hoàn năm 1988"), face = "ba-bay", who = Lang.T("Ma ông bà"), actors = new[] { "ped-ghost", "prop:props/m6g/squared_open_coffin" }, map = DoiMa.MAP, h0 = 18, h1 = 30,
                bubble = Lang.T("Shipper! Tui muốn hoàn hàng!"), intro = Lang.T("Một con ma ngồi trên cái hòm gỗ đang mở nắp, tay cầm hộp giấy vàng khè. \"Năm 1988 tui dặn mua bánh bao, vậy mà đem về bánh bò! Ba mươi mấy năm rồi tui vẫn còn tức. Anh nhận hoàn giùm tui đi!\""),
                choices = g => new[] {
                    (Lang.T("Nhận hàng hoàn, mở ra coi"), (Action)(() =>
                    {
                        float r = Random.value;
                        if (r < .35f) { Life.Pay(g, 88000); Say(g, Lang.T("Trong hộp có cái bao thư ghi \"tiền hoàn đơn\": 88k tiền thiệt. Ma gật gù: \"Đó, làm ăn phải có tâm. Cảm ơn nghen.\" (+88k)")); }
                        else if (r < .7f) { int gi = Bag.Find("ve-chai"); bool got = gi >= 0 && Bag.Put(g, gi, 2) == null; Say(g, got ? Lang.T("Trong hộp có hai cái lon bia đời cũ, giờ là đồ sưu tầm. Ma dặn: \"Bán ve chai cũng được, tui hông tiếc.\" (+2 ve chai)") : Lang.T("Trong hộp có hai cái lon bia đời cũ. Túi bạn đầy rồi, ma đành nói: \"Thôi, để lần sau vậy.\"")); }
                        else { Needs.Buff("vui"); Say(g, Lang.T("Trong hộp là... cái bánh bò năm 1988, vẫn còn mềm. Bạn không dám ăn. Ma cười rớt cả cằm, phải lượm lên gắn lại. (Vui vẻ)")); }
                    })),
                    (Lang.T("Nói khéo: \"Quá hạn hoàn hàng rồi ông ơi\""), (Action)(() => { Life.Soul(g, -1); Say(g, Lang.T("\"Quá hạn hả? Ba mươi lăm năm mà quá hạn?! Tui đánh giá một sao!\" Ma chui lại vô hòm, đóng nắp cái rầm.")); })), Bye } },

            new HapDef { id = "karaoke_ma", title = Lang.T("Karaoke dưới trăng"), face = "ma-xanh", who = Lang.T("Ban nhạc ma"), actors = new[] { "ped-ghostg", "ped-ghost", "prop:props/m6g/big_red_candle" }, map = DoiMa.MAP, h0 = 20, h1 = 30,
                bubble = Lang.T("Một bài thôi! Một bài thôi!"), intro = Lang.T("Hai con ma đứng cạnh cây đèn cầy, cầm micro vô hình, chấm điểm nhau bằng tiếng hú. \"Anh shipper vô hát một bài đi! Ai được trên chín điểm thì tụi tui cho tiền!\""),
                choices = g => new[] {
                    (Lang.T("Hát \"Đêm lạnh chùa hoang\""), (Action)(() => Sing(g, 0))),
                    (Lang.T("Hát nhạc TikTok đang nổi"), (Action)(() => Sing(g, 1))),
                    (Lang.T("Hát bài ru em"), (Action)(() => Sing(g, 2))), Bye } },

            new HapDef { id = "nha_ma_bay", title = Lang.T("Sương che đường"), face = "ma-mo", who = Lang.T("Ma Mỡ"), actors = new[] { "prop:props/m6g/medium_gate" }, map = DoiMa.MAP, h0 = 22, h1 = 30,
                bubble = Lang.T("Anh ơi! Đi lối này nè!"), intro = Lang.T("Sương dày tới mức không thấy đầu xe. Tiếng Ma Mỡ vọng ra từ sau cái cổng sắt tự nhiên mọc giữa đường: \"Anh ơi, đi lối này nè, em biết đường tắt!\" ...Ủa, Ma Mỡ đang ở ga mà?"),
                choices = g => new[] {
                    (Lang.T("Đi theo tiếng gọi"), (Action)(() =>
                    {
                        g.Skip(20);
                        bool good = Random.value < .5f;
                        if (good) { Life.Pay(g, 60000); Life.Soul(g, 1); Me(g, Lang.T("Đi một hồi lại ra đúng chỗ cũ. Dưới chân cổng có cái túi vải, trong có 60k và tờ giấy: \"Hù! Tui là cây cười đó, giả giọng giống hông? Khà khà.\" (+60k)")); }
                        else { Needs.Hurt(2); Me(g, Lang.T("Đi hai mươi phút, bạn lại về đúng chỗ cũ. Cái cổng biến mất, đâu đó vang lên tiếng cây cười khà khà. Bị cái cây chơi khăm rồi.")); }
                    })),
                    (Lang.T("Bấm còi ba cái, chạy thẳng"), (Action)(() => { Life.Soul(g, 1); Me(g, Lang.T("Bíp bíp bíp! Cái cổng giật mình tan thành sương. Từ trong sương có tiếng càu nhàu: \"Ai dạy mấy người bấm còi vậy, chán ghê.\"")); })), Bye } },
        });

        // ---------- karaoke ma: hát bài gì cũng được, điểm là do ma ----------
        static void Sing(Game g, int song)
        {
            g.Skip(10);
            int score = song == 0 ? Random.Range(7, 11) : song == 1 ? Random.Range(3, 10) : Random.Range(5, 11);
            if (score >= 9) { Life.Pay(g, 70000); Needs.Buff("vui"); Sfx.Play("win"); }
            string[] react = {
                Lang.T("Hai con ma hú lên một tràng dài, nghe y như còi xe cứu thương."),
                Lang.T("Mấy ngôi mộ xung quanh rung rinh theo nhịp. Có ông dưới mộ gõ nắp hòm đòi hát thêm."),
                Lang.T("Ma xanh khóc quá trời, sương từ người nó cũng chảy ra. \"Bài này hồi xưa tui hát đám cưới...\"") };
            Say(g, react[song] + string.Format(Lang.T(" Điểm: {0}/10."), score) + (score >= 9 ? Lang.T(" Tụi nó thưởng 70k, tiền thiệt! (Vui vẻ)") : Lang.T(" \"Chưa tới, mai hát lại nghen!\"")));
        }

        // ---------- cờ tướng: chọn đại, ai thắng là do trời ----------
        static void Chess(Game g, int pick)
        {
            g.Skip(10);
            int right = Random.Range(0, 3);
            if (pick == right) { Life.Pay(g, 20000); Sfx.Play("coin"); Say(g, Lang.T("Chiếu bí! Thắng rồi! Ông kia móc bóp trả tiền nước, dúi cho shipper hai chục.")); }
            else Say(g, Lang.T("Ông kia đi xong nước đó là chiếu tướng liền. Ông chú quay qua liếc bạn. Mấy người đứng coi cười rần."));
        }

        // ---------- sinh / dọn ----------
        public static void Clear()
        {
            foreach (var a in actors) if (a.sr != null) UnityEngine.Object.Destroy(a.sr.gameObject);
            actors.Clear();
            if (cur != null) Food.stops.RemoveAll(s => s.kind == "hap");
            cur = null; done = false;
        }

        // ---------- dàn cảnh, chỉ bản giờ thật: lời kể có món gì thì ngoài phố thấy món đó ----------
        // hình: "ped-…" đứng nhìn thẳng, "side:" đứng nhìn ngang (hướng phải), "back:" quay lưng, "run:" chạy nhảy, "sit:" ngồi nhìn thẳng, "seat:" ngồi nhìn ngang, "prop:" đồ vật, "strip:<ảnh>*<bề ngang khung>"
        // x, y: lệch so với chỗ đứng; so: xếp lớp cộng thêm; flip: lật ngang. Đồ: art/src/make_chuyen_v22.py, dáng ngồi: make_dang_v22.py
        struct Item { public string a; public float x, y, so; public bool flip; }
        static Item S(string a, float x, float y, float so = 0, bool flip = false) => new Item { a = a, x = x, y = y, so = so, flip = flip };
        static readonly Dictionary<string, Item[]> Stage = new Dictionary<string, Item[]>
        {
            ["co_tuong"] = new[] { S("ped-man", -12, -6), S("ped-boss", 3, -7), S("ped-nhoc", 15, -5), S("prop:props/ghe-dau", -19, 4), S("prop:props/ghe-dau", 19, 4), S("prop:props/co-tuong", 0, 6), S("seat:ped-uncle", -19, 4, 1), S("seat:ped-chunam", 19, 4, 1, true), S("side:ped-nonla", -38, 3), S("side:ped-girl", 37, 2, 0, true) },
            ["ong_nuoc"] = new[] { S("strip:props/hap/tia-nuoc*47", 0, 2), S("run:ped-girl", -21, 4), S("run:ped-be", 20, 3), S("run:ped-nhoc", 7, 9), S("side:ped-batu", -40, 2) },
            ["xoai"] = new[] { S("prop:props/hap/cay-xoai", 16, -2), S("prop:props/hap/thang", 3, 3, 1), S("back:ped-chunam", 5, -8, 13), S("prop:props/hap/ro-xoai", -14, 6) },
            ["thay_boi"] = new[] { S("prop:props/ghe-dau", 0, 2), S("sit:ped-uncle", 0, 2, 1), S("prop:props/hap/ban-boi", 19, 5), S("prop:props/ghe-dau", 35, 5) },
            ["anh_cuoi"] = new[] { S("ped-lan", 10, 0), S("ped-boss", 26, 1), S("prop:props/hap/may-anh", -18, 5), S("side:ped-man", -34, 4) },
            ["ca_tre"] = new[] { S("ped-vendor", -6, 0), S("prop:props/hap/thung-ca", 22, 4), S("prop:props/hap/xo-ca", -26, 7) },
            ["chim"] = new[] { S("prop:props/ghe-dau", -10, 2), S("sit:ped-uncle", -10, 2, 1), S("prop:props/hap/thung-go", 15, 4), S("strip:props/hap/chim*13", 20, -10, 20), S("strip:props/hap/chim*13", 37, 7) },
            ["thung_xoai"] = new[] { S("ped-lan", -4, 0), S("prop:props/hap/thung-go", 18, 3), S("prop:props/hap/xoai-roi", 32, 9), S("prop:props/hap/xoai-roi", -20, 7), S("prop:props/hap/xoai-roi", 7, 10, 0, true) },
            ["phe_lieu"] = new[] { S("prop:props/hap/thung-giay", -8, 0), S("prop:props/hap/thung-do", 17, 1), S("prop:props/hap/tui-rac", -30, 5), S("prop:props/hap/thung-sach", 4, 7), S("prop:props/hap/vo-xe", 34, 5), S("prop:props/hap/tui-rac-2", 24, 9) },
            ["vi_roi"] = new[] { S("prop:props/hap/vi", 0, 4) },
            ["bong_bong"] = new[] { S("ped-girl", -9, 2), S("ped-bena", 11, 3), S("prop:props/hap/bong-bong", 24, -36, 60) },
            ["ca_chep"] = new[] { S("prop:props/hap/ghe-xep", 0, 2), S("seat:ped-uncle", 1, 0, 3), S("prop:props/hap/can-cau", 17, -3, 8), S("prop:props/m7/basket_1", -18, 4) },
            ["ship_lac"] = new[] { S("prop:props/hap/xe-dung", 17, 3), S("ped-man", -8, 1) },
        };

        static Sprite[] Frames(string a)
        {
            int c = a.IndexOf(':'); string k = c > 0 ? a.Substring(c + 1) : null;
            if (a.StartsWith("strip:")) { var q = k.Split('*'); return Art.Has(q[0]) ? Art.Strip(q[0], int.Parse(q[1]), Art.Bottom) : null; }
            string pose = a.StartsWith("side:") ? "-idle-side/f" : a.StartsWith("back:") ? "-idle/f" : a.StartsWith("run:") ? "-walk-down/f" : a.StartsWith("sit:") ? "-sit-down/f" : a.StartsWith("seat:") ? "-sit-side/f" : null;
            if (pose != null) return Load("anim/" + k + pose, 6);
            if (a == "dog" && RealTime.On && Art.Has("anim/cho/f7")) return Array.ConvertAll(new[] { 6, 6, 6, 6, 7, 7, 6, 7, 7, 6, 6, 6 }, i => Art.Spr("anim/cho/f" + i, Art.Bottom)); // đứng, lâu lâu sủa hai tiếng
            if (a == "dog") return Art.Has("anim/dog-anim/f0") ? Load("anim/dog-anim/f", 4) : null;
            if (a.StartsWith("cat:")) // mèo phố (Cats.cs), hàng khung đang ngủ, thở chậm
            {
                string p = "props/catw-" + a.Substring(4);
                if (!Art.Has(p)) return null;
                var all = Cats.Strip(p); var fr = new Sprite[Cats.NF * 3];
                for (int i = 0; i < fr.Length; i++) fr[i] = all[Cats.SLEEP * Cats.NF + i / 3];
                return fr;
            }
            if (a.StartsWith("prop:")) { string p = a.Substring(5); return Art.Has(p) ? new[] { Art.Spr(p, Art.Bottom) } : null; }
            string set = "anim/" + a + "-idle-down/f";
            return Art.Has(set + "0") ? Load(set, 6) : Art.Has("people/" + a) ? new[] { Art.Spr("people/" + a, Art.Bottom) } : null;
        }
        static Sprite[] Load(string set, int n)
        {
            var l = new List<Sprite>();
            for (int i = 0; i < n && Art.Has(set + i); i++) l.Add(Art.Spr(set + i, Art.Bottom));
            return l.ToArray();
        }

        // tìm cửa nhà ở vỉa hè cách người chơi 200–520 px, ưu tiên chỗ ngoài màn hình
        static bool Pick(Game g, out Vector2 p)
        {
            p = default;
            var me = new Vector2(g.P.x, g.P.y);
            Lot best = null; float bs = float.MaxValue;
            foreach (var l in g.world.lots)
            {
                if (l.place != null || l.north) continue;
                float d = Vector2.Distance(l.door, me);
                if (d < 200 || d > 520) continue;
                bool seen = g.View.Contains(l.door);
                float s = Mathf.Abs(d - 330) + (seen ? 200 : 0) + Random.value * 120;
                foreach (var st in Food.stops) if (Vector2.Distance(st.pos, l.door) < 40) s += 500;
                if (RealTime.On) { var q = l.door + new Vector2(30, 4); if (g.world.canh != null) s += 170 * g.world.canh.Posts(q.x - 40, q.y - 12, 80, 30); foreach (var t in g.world.treeSrs) if (t.enabled && Mathf.Abs(t.transform.localPosition.x - q.x) < 40 && Mathf.Abs(-t.transform.localPosition.y - q.y) < 16) s += 170; } // né cột đèn, gốc cây
                if (s < bs) { bs = s; best = l; }
            }
            if (best == null) return false;
            p = best.door + new Vector2(30, 4);
            return true;
        }

        public static bool Spawn(Game g, HapDef d, Vector2? where = null)
        {
            Clear();
            Vector2 p;
            if (where.HasValue) p = where.Value; else if (!Pick(g, out p)) return false;
            cur = d; at = p; age = 0; bubbleT = 0; done = false; call = d.shout?.Invoke(g) ?? d.bubble;
            Item[] st = null; if (RealTime.On) Stage.TryGetValue(d.id, out st);
            for (int i = 0; i < (st ?? (Array)d.actors).Length; i++)
            {
                var fr = Frames(st != null ? st[i].a : d.actors[i]);
                if (fr == null || fr.Length == 0) continue;
                float x = p.x + (st != null ? st[i].x : (i - (d.actors.Length - 1) / 2f) * 20), y = p.y + (st != null ? st[i].y : (i % 2) * 3);
                var sr = Art.SR("Hap-" + d.id, fr[0], x, y, Art.Sort(y + (st != null ? st[i].so : 0)), g.world.root);
                sr.flipX = st != null ? st[i].flip : i % 2 == 1;
                actors.Add((sr, fr, Random.value * 6));
            }
            Food.stops.Add(new Stop { kind = "hap", id = d.id, name = d.title, pos = p + new Vector2(0, 6), labelY = p.y - 40 });
            return true;
        }

        public static void Update(Game g, float dt)
        {
            if (g.challenge || g.atTitle || Race.On || g.world == null) return;
            if (cur != null)
            {
                age += dt;
                foreach (var a in actors) if (a.sr != null && a.fr.Length > 1) a.sr.sprite = a.fr[(int)(Time.time * 6 + a.ph) % a.fr.Length];
                // bong bóng thoại khi người chơi lại gần
                if (!done && (bubbleT -= dt) <= 0 && Vector2.Distance(new Vector2(g.P.x, g.P.y), at) < 300) { g.ui.Say(at.x, at.y - 34, call); bubbleT = 6; }
                bool far = !g.View.Contains(at);
                if (done && age > 4 && far || age > LIFE && far || far && cur.can != null && !cur.can(g)) { Clear(); wait = Random.Range(GAP0, GAP1) * (DoiMa.FullMoon(g) ? .5f : 1); }
                return;
            }
            if (g.ui.modal != null || g.ui.minigame != null || g.home != null) return;
            if ((wait -= dt) > 0) return;
            wait = 8; // chưa gặp được thì thử lại sau ít giây
            var pool = new List<HapDef>();
            foreach (var d in Maps.Cur.haunt ? Night : Maps.Cur.camp ? Camp : Maps.Cur.noel ? Noel : Defs) // đồi ma chỉ có chuyện lạ của đồi
                if ((d.map == null || d.map == Maps.Cur.id) && g.Hour >= d.h0 && g.Hour < d.h1 && !Life.Today("hap:" + d.id) && (d.can == null || d.can(g))) for (int i = 0; i < d.w; i++) pool.Add(d);
            if (pool.Count == 0) return;
            Spawn(g, pool[Random.Range(0, pool.Count)]);
        }

        public static void Enter(Game g, string id)
        {
            if (cur == null || cur.id != id || done) return;
            done = true;
            Life.Mark("hap:" + id);
            Food.stops.RemoveAll(s => s.kind == "hap");
            if (cur.open != null) { cur.open(g); return; }
            var ch = cur.choices(g);
            if (Dai.On(g)) // nhớ mình đã chọn câu nào: người gặp ngoài đường sau này gửi thư lên đài (Dai.cs). Mua bong bóng mà không đủ tiền thì không tính
                for (int i = 0; i < ch.Length; i++) { int k = i + 1; var act = ch[i].Item2; if (act != null) ch[i].Item2 = () => { var m0 = g.money; act(); if (id == "bong_bong" && k == 2 && g.money == m0) return; Dai.Chose(g, id, k); }; }
            string alb = cur.map == DoiMa.MAP ? GhostAlbum.OfHap(cur.id) : null;
            if (alb != null) // chuyện lạ trên đồi: chụp một tấm cho album, chụp xong vẫn chọn tiếp được
            {
                var hd = cur;
                var l = new List<(string, Action)>(ch);
                l.Insert(Mathf.Max(0, l.Count - 1), (Lang.T("Chụp một tấm (album ảnh ma)"), () => { GhostAlbum.Shoot(g, alb); Life.Ask(g, hd.title, hd.face, new[] { (hd.who ?? "", Lang.T("Tách! Trong ảnh nhòe nhòe một bóng trắng. Vậy là đủ rồi.")) }, hd.choices(g)); }));
                ch = l.ToArray();
            }
            Life.Ask(g, cur.title, cur.face, new[] { (cur.who ?? "", cur.intro) }, ch);
        }

        public static HapDef Of(string id) => Array.Find(Defs, d => d.id == id) ?? Array.Find(Night, d => d.id == id) ?? Array.Find(Camp, d => d.id == id) ?? Array.Find(Noel, d => d.id == id);
    }
}
