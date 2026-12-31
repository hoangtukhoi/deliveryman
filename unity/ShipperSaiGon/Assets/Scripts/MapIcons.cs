// Biểu tượng chỗ ghé được trên bản đồ điện thoại: hình 9x9 điểm trên nền màu, viền tối (cả ô 11x11).
// Nền theo nhóm: kem = ăn uống, đỏ = nhà thuốc, xanh dương = cửa hàng, cam = cây xăng, xanh lá = nhà, hồng = nhà khách quen, tím = tòa nhà có việc làm, trò chơi.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class MapIcons
    {
        public static string shotHover; // chỉ dùng khi chụp màn hình (Shot.cs): coi như đang rê chuột vào chỗ này
        public const int R = 5; // ô vẽ từ tâm - R tới tâm + R

        static readonly Color32 Food = new Color32(0xf7, 0xee, 0xd6, 255), Med = new Color32(0xd8, 0x2f, 0x3a, 255), Shop = new Color32(0x3f, 0x78, 0xb8, 255),
            Gas = new Color32(0xe8, 0x8a, 0x2c, 255), House = new Color32(0x4f, 0xa0, 0x4c, 255), Heart = new Color32(0xe0, 0x4a, 0x6a, 255), Spot = new Color32(0x6a, 0x54, 0xa8, 255);

        // k đen, w trắng, r đỏ, o cam, y vàng, b nâu, g xanh lá, p hồng, t xanh ngọc, s xám, . nền
        static readonly Dictionary<char, Color32> Ink = new Dictionary<char, Color32>
        {
            ['k'] = new Color32(0x2a, 0x24, 0x38, 255), ['w'] = new Color32(0xff, 0xff, 0xff, 255), ['r'] = new Color32(0xd0, 0x3a, 0x3a, 255),
            ['o'] = new Color32(0xe8, 0x86, 0x2e, 255), ['y'] = new Color32(0xf6, 0xc9, 0x4a, 255), ['b'] = new Color32(0x84, 0x4c, 0x2c, 255),
            ['g'] = new Color32(0x4a, 0x9a, 0x44, 255), ['p'] = new Color32(0xee, 0x86, 0xa8, 255), ['t'] = new Color32(0x2a, 0x9d, 0x8f, 255),
            ['s'] = new Color32(0xb4, 0xb8, 0xc4, 255),
        };

        static readonly Dictionary<string, (Color32 bg, string art)> All = new Dictionary<string, (Color32, string)>
        {
            ["med"] = (Med, ".........|...www...|...www...|.wwwwwww.|.wwwwwww.|.wwwwwww.|...www...|...www...|........."),
            ["tea"] = (Food, ".....rr..|.....r...|.ppppppp.|..ooooo..|..ooooo..|..ooooo..|..okoko..|..kokok..|...ooo..."),
            ["cafe"] = (Food, "..s..s...|...s..s..|..s..s...|.bbbbbb..|.bbbbbbb.|.bbbbbb.b|.bbbbbbb.|..bbbb...|bbbbbbbb."),
            ["com"] = (Food, ".........|...www...|..wwwww..|.wwwwooo.|.wwwooob.|ttttttttt|.ttttttt.|..ttttt..|...ttt..."),
            ["pho"] = (Food, "......b.b|.....b.b.|....b.b..|.yygyryy.|yyyyyyyyy|rrrrrrrrr|.rrrrrrr.|..rrrrr..|...rrr..."),
            ["pizza"] = (Food, "bbbbbbbbb|.ooooooo.|.yyryyyy.|..yyyry..|..ryyyy..|...yyy...|...yry...|....y....|....y...."),
            ["cake"] = (Food, "....r....|....y....|...www...|.wwwwwww.|.pwpwpwp.|.ppppppp.|.wwwwwww.|.ppppppp.|.ppppppp."),
            ["cart-banhmi"] = (Food, ".........|......oo.|....oooob|..oobooob|.oobooob.|ooboooob.|oooooob..|.bbbb....|........."),
            ["cart-mia"] = (Food, ".....g.g.|......g..|..t..g...|..t.gg...|.sssssss.|.sggggss.|.sggggss.|..sggss..|..sssss.."),
            ["parcel"] = (Shop, "..w...w..|.w.....w.|wwwwwwwww|wyyyyyyyw|.yryyyry.|.yyyyyyy.|.yyyyyyy.|.yryyyry.|.yyyyyyy."),
            ["market"] = (Shop, "rrwwrrwwr|rrwwrrwwr|r.w.r.w.r|b.......b|b.gg.oo.b|bgggoooob|bbbbbbbbb|b.......b|b.......b"),
            ["garage"] = (Shop, ".ss...ss.|.s.....s.|.ss...ss.|..sssss..|....s....|....s....|...sss...|..ss.ss..|..s...s.."),
            ["clothes"] = (Shop, "..y...y..|.yyy.yyy.|yyyyyyyyy|yyyyyyyyy|y.yyyyy.y|..yyyyy..|..yyyyy..|..yyyyy..|..yyyyy.."),
            ["household"] = (Shop, "..yyyyy..|..yyyyy..|.yyyyyyy.|.yyyyyyy.|yyyyyyyyy|....w....|....w....|....w....|..wwwww.."),
            ["tools"] = (Shop, ".sssssss.|ssssssss.|.ssssss..|....b....|....b....|....b....|....b....|....b....|....b...."),
            ["buyback"] = (Shop, "...yyy...|.yyyyyyy.|.yywwwyy.|yywyyyyyy|yyywwwyyy|yyyyyywyy|.yywwwyy.|.yyyyyyy.|...yyy..."),
            ["gas"] = (Gas, ".wwwww...|.wkkkw.w.|.wkkkw..w|.wwwww..w|.wwwwww.w|.wwwww.ww|.wwwww...|.wwwww...|wwwwwww.."),
            ["home"] = (House, "....w....|...www...|..wwwww..|.wwwwwww.|wwwwwwwww|.wwwwwww.|.wwbbbww.|.wwbbbww.|.wwbbbww."),
            ["rent"] = (House, "..yyy....|.yy.yy...|.y...y...|.yy.yy...|..yyy....|...y.....|...yyy...|...y.....|...yyy..."),
["tiem_thuoc_bac"] = (Med, "....w....|....w....|.wwwwwww.|w.w...w.w|www...www|.w.....w.|....w....|...www...|..wwwww.."),
            ["cafe_bo_song"] = (Food, "......g..|....r.g..|.....rg..|.ooooooo.|.ooooooo.|.oowoooo.|..ooooo..|...ooo...|..ooooo.."),
            ["kem_oc_que"] = (Food, "...ppp...|..ppppp..|..pwppp..|..ppppp..|.bbbbbbb.|..oboob..|...obo...|...bob...|....b...."),
            ["fest"] = (Heart, "..y...y..|.yyy.yyy.|rrrrrrrrr|ryryryryr|.y.y.y.y.|.b.....b.|.bwrwrwb.|.bbbbbbb.|.b.....b."),
            ["fair"] = (Heart, "....y....|....yy...|...rwr...|..rwrwr..|.rwrwrwr.|rwrwrwrwr|.w.rrr.w.|.w.rkr.w.|.w.rkr.w."),
            ["treo"] = (House, "....k....|...yyy...|..rrrrr..|.rwrrrrr.|.rwrrrrr.|.rrrrrrr.|..rrrrr..|...yyy...|....y...."),
            ["lam"] = (Heart, "..y...r..|.yry.ryr.|..y.y.r..|..gyryg..|...gyg...|..wwwww..|...www...|..wwwww..|...www..."),
            ["khu"] = (Heart, "....y....|....y....|...yyy...|yyyyyyyyy|.yyyyyyy.|..yyyyy..|..yyyyy..|.yyy.yyy.|.y.....y."),
            ["cat"] = (Heart, "w.......w|ww.....ww|wwwwwwwww|wkwwwwwkw|wwwwwwwww|wwwkwkwww|.wwwwwww.|..wwwww..|........."),
            ["metro"] = (Shop, "..wwwww..|.wkkkkkw.|.wkwkwkw.|.wkkkkkw.|.wwwwwww.|.wk...kw.|.wwwwwww.|..w...w..|.ww...ww."),
            ["ga_sao_mai"] = (Shop, "..wwwww..|.wkkkkkw.|.wkwkwkw.|.wkkkkkw.|.wwwwwww.|.wk...kw.|.wwwwwww.|..w...w..|.ww...ww."),
            ["cao_oc_sao_mai"] = (Spot, ".wwwwwww.|.wkwkwkw.|.wwwwwww.|.wkwkwkw.|.wwwwwww.|.wkwkwkw.|.wwwwwww.|.wkw.wkw.|.www.www."),
            ["khach_san_hoang_hon"] = (Spot, ".........|.........|w........|w.wwwwww.|wwkkkkkw.|wwwwwwww.|w......w.|w......w.|........."),
            ["truong_sao_mai"] = (Spot, "....w....|...www...|..wwwww..|.wwwwwww.|..wkwkw..|..wwwww..|..wkwkw..|..ww.ww..|..ww.ww.."),
            ["race"] = (Spot, "s........|swkwkwkw.|skwkwkwk.|swkwkwkw.|skwkwkwk.|s........|s........|s........|s........"),
            ["friend"] = (Heart, ".........|.ww...ww.|wwww.wwww|wwwwwwwww|wwwwwwwww|.wwwwwww.|..wwwww..|...www...|....w...."),
            ["thap_dong_ho"] = (Spot, "..wwwww..|.w.....w.|w...k...w|w...k...w|w...kkk.w|w.......w|w.......w|.w.....w.|..wwwww.."),
            ["nha_tho_nho"] = (Spot, "....y....|...yyy...|....y....|....w....|...www...|..wwwww..|..wwbww..|..wwbww..|..wwbww.."),
            ["chung_cu_cao_tang"] = (Spot, "..wwwww..|..wkwkw..|..wwwww..|..wkwkw..|..wwwww..|..wkwkw..|..wwwww..|..wkwkw..|..wwwww.."),
            ["chung_cu_cu"] = (Shop, "b.......b|b.......b|b.......b|byyyyyyyb|byyyyyyyb|bbbbbbbbb|b.......b|b.......b|........."),
            ["buu_dien_hem_roi"] = (Spot, ".........|wwwwwwwww|wkwwwwwkw|wwkwwwkww|wwwkwkwww|wwwwkwwww|wwwwwwwww|wwwwwwwww|........."),
            ["cong_an_phuong"] = (Spot, "....y....|....y....|yyyyyyyyy|.yyyyyyy.|..yyyyy..|..yyyyy..|.yyy.yyy.|.yy...yy.|........."),
            ["tram_cuu_hoa"] = (Med, "....y....|...yy....|...yyy.y.|.y.yyyyy.|.yyyoyyy.|yyyooyyyy|yyooooyyy|.yoooooy.|..ooooo.."),
            ["tiem_kim_khi"] = (Shop, ".sss.....|s...s....|s..ss....|s...sss..|.sss.sss.|.....sss.|......sss|.......s.|........."),
            ["cong_trinh"] = (Gas, ".........|rrrr.rrrr|rrrr.rrrr|.........|rr.rrrr.r|rr.rrrr.r|.........|rrrr.rrrr|rrrr.rrrr"),
            ["tram_bien_ap"] = (Spot, ".....yy..|....yy...|...yy....|..yyyyy..|....yy...|...yy....|..yy.....|.yy......|........."),
            ["nha_kho_ven_song"] = (Shop, "...yyy...|..y...y..|......y..|.....y...|....y....|....y....|.........|....y....|....y...."),
            ["hai_dang"] = (Spot, "....r....|y..yyy..y|.yyyyyyy.|....w....|...rrr...|...www...|...rrr...|..wwwww..|..rrrrr.."),
            ["biet_thu_bien"] = (Spot, "..p...p..|.ppp.ppp.|..pyppy..|...ppp...|..pyp.p..|...g..g..|....gg...|....g....|....g...."),
            ["nha_tren_cay"] = (House, "...yyy...|..ybbby..|..bbbbb..|.wwwbwww.|wwwwbwwww|.wwwbwww.|....b....|....b....|...bbb..."),
            ["biet_thu_ma"] = (Spot, "....w....|...www...|..wwwww..|.wwkwkww.|.wwwwwww.|.wkwwwkw.|.wwwkwww.|.wwwkwww.|.wwwkwww."),
            ["nha_nguyen_doi"] = (Spot, "....y....|...yoy...|...yoy...|....w....|...www...|...www...|...www...|...www...|..wwwww.."),
            ["tiem_bi_ngo"] = (Shop, "....g....|...gg....|.ooooooo.|oooyoyooo|ooooooooo|ooyyyyyoo|oooyyyooo|.ooooooo.|........."),
            ["m6"] = (Spot, "...www...|..wwwww..|.wwwwwww.|.wkwwwkw.|.wwwwwww.|.wwwkwww.|.wwwwwww.|.wwwwwww.|.w.w.w.w."),
            ["san_khau_bien"] = (Spot, "...wwwww.|...w...w.|...w...w.|...w...w.|...w...w.|.www.www.|wwwwwwww.|.ww..ww..|........."),
        };

        static string Key(Stop s) => s.kind == "food" ? s.place.id : s.kind == "spot" ? s.id : s.kind;

        // vẽ ô biểu tượng, tâm (x, y); false nếu chưa có hình cho loại này
        public static bool Draw(Canvas32 c, Stop s, int x, int y, bool hover)
        {
            if (!All.TryGetValue(Key(s), out var ic)) return false;
            c.Fill(x - R, y - R, 11, 11, hover ? Ink['w'] : Ink['k']);
            c.Fill(x - 4, y - 4, 9, 9, ic.bg);
            for (int j = 0; j < 9; j++)
                for (int i = 0; i < 9; i++)
                    if (Ink.TryGetValue(ic.art[j * 10 + i], out var col)) c.Fill(x - 4 + i, y - 4 + j, 1, 1, col);
            return true;
        }

        // chỗ đặt từng biểu tượng trên bản đồ (1 điểm = 1 ô): nằm trên nhà, gần nhau quá thì đẩy ra cho khỏi đè
        public static Vector2[] Layout(List<Stop> stops, int w, int h)
        {
            var p = new Vector2[stops.Count];
            for (int i = 0; i < p.Length; i++) p[i] = stops[i].pos / World.T - new Vector2(0, Small(stops[i]) ? 0 : 4);
            for (int it = 0; it < 12; it++)
                for (int i = 0; i < p.Length; i++)
                {
                    if (stops[i].kind == "river") continue;
                    for (int j = i + 1; j < p.Length; j++)
                    {
                        if (stops[j].kind == "river") continue;
                        float need = Small(stops[i]) && Small(stops[j]) ? 6 : Small(stops[i]) || Small(stops[j]) ? 9 : 12;
                        var d = p[j] - p[i];
                        float ox = need - Mathf.Abs(d.x), oy = need - Mathf.Abs(d.y);
                        if (ox <= 0 || oy <= 0) continue;
                        var push = ox <= oy ? new Vector2((d.x < 0 ? -ox : ox) / 2, 0) : new Vector2(0, (d.y < 0 ? -oy : oy) / 2);
                        p[i] -= push; p[j] += push;
                    }
                }
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(Mathf.Clamp(Mathf.Round(p[i].x), R, w - R - 1), Mathf.Clamp(Mathf.Round(p[i].y), R, h - R - 1));
            return p;
        }

        public static bool Small(Stop s) => !All.ContainsKey(Key(s)); // toà nhà chờ cập nhật: chấm xám nhỏ
    }
}
