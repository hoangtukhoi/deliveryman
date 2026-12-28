// Ngắm sao trên sân thượng (bản 2.1 đợt 4). Trời trong game là trời thiệt: vị trí sao tính theo ngày ngoài đời và giờ phố, đứng ở Sài Gòn (10,8 độ Bắc).
//   Tháng nào, giờ nào thấy chòm nào là theo trời thiệt, không bốc số. Bấm từng ngôi cho đủ hình là nhớ được chòm đó, ghi vô Sổ sao (16 chòm).
//   Tên gọi theo dân mình: Sao Cày, Tua Rua, Gàu Sòng, Bánh Lái, Thần Nông, Con Vịt, Ngưu Lang, Chức Nữ... Hai chòm do con nít trong xóm đặt, một chòm lấy tên mèo của mình.
//   Sông Ngân chỉ thấy lúc cúp điện (CupDien.cs). Sao sa thì chờ, trúng mấy đêm mưa sao băng ngoài đời là thấy nhiều.
// Lưu trong Life: "sao:<chòm>" = ngày phố nhận ra, "sao_meo" = con mèo được đặt tên (thứ tự + 1), "sao_uoc" = điều ước. Quà (ống nhòm, tranh sao) đi theo đường kỷ vật ở Market.cs.
// Công thức vị trí mặt trời, mặt trăng, sao Kim: phương pháp của Paul Schlyter, sai chừng một độ. Toạ độ sao: J2000.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Sky
    {
        public const double LAT = 10.78, LON = 106.70;
        public class Star { public string id; public float mag; public Vector3 e; }
        public class Shape
        {
            public string id, name, face, who, hint, story; public string[] keys = { }; public (string a, string b)[] lines = { };
            public bool Found => Life.N("sao:" + id) > 0;
            public string Name => id == "meo" && Life.N("sao_meo") > 0 && Life.N("sao_meo") <= Cats.All.Length ? Lang.T("Chòm ") + Cats.All[Life.N("sao_meo") - 1].name : name;
        }

        static readonly (string id, float ra, float dec, float mag)[] Raw =
        {
            // Lạp Hộ (Sao Cày)
            ("Bet", 5.919f, 7.407f, .5f), ("Bel", 5.419f, 6.350f, 1.6f), ("Rig", 5.242f, -8.202f, .1f), ("Sai", 5.796f, -9.670f, 2.1f), ("Alk", 5.679f, -1.943f, 1.8f), ("Aln", 5.604f, -1.202f, 1.7f), ("Min", 5.533f, -.299f, 2.2f), ("Hat", 5.591f, -5.910f, 2.8f),
            // Tua Rua: kéo giãn ra bốn lần cho thấy được từng ngôi
            ("Ru1", 3.791f, 24.105f, 2.6f), ("Ru2", 3.903f, 23.90f, 3.2f), ("Ru3", 3.616f, 24.13f, 3.3f), ("Ru4", 3.681f, 25.16f, 3.4f), ("Ru5", 3.714f, 23.47f, 3.6f), ("Ru6", 3.638f, 25.55f, 3.8f),
            ("Ald", 4.599f, 16.509f, .9f), ("Eln", 5.438f, 28.608f, 1.7f), ("Hy1", 4.478f, 15.871f, 3.4f), ("Hy2", 4.330f, 15.628f, 3.6f), ("Hy3", 4.477f, 19.180f, 3.5f), ("ZTa", 5.627f, 21.143f, 3f),
            ("Sir", 6.752f, -16.716f, -1.46f), ("Adh", 6.977f, -28.972f, 1.5f), ("Wez", 7.140f, -26.393f, 1.8f), ("Mir", 6.378f, -17.956f, 2f), ("Alu", 7.402f, -29.303f, 2.4f),
            ("Pro", 7.655f, 5.225f, .4f), ("Gom", 7.452f, 8.289f, 2.9f), ("Cas", 7.577f, 31.888f, 1.6f), ("Pol", 7.755f, 28.026f, 1.1f), ("Alh", 6.629f, 16.399f, 1.9f), ("Tej", 6.383f, 22.514f, 2.9f), ("Meb", 6.732f, 25.131f, 3f),
            ("Cap", 5.278f, 45.998f, .1f), ("Men", 5.992f, 44.947f, 1.9f), ("ThA", 5.995f, 37.213f, 2.6f), ("IoA", 4.950f, 33.166f, 2.7f),
            // Đại Hùng (Gàu Sòng)
            ("Dub", 11.062f, 61.751f, 1.8f), ("Mer", 11.031f, 56.383f, 2.4f), ("Phe", 11.897f, 53.695f, 2.4f), ("Meg", 12.257f, 57.033f, 3.2f), ("Ali", 12.900f, 55.960f, 1.8f), ("Miz", 13.399f, 54.925f, 2.2f), ("Alo", 13.792f, 49.313f, 1.9f),
            // Tiểu Hùng (Bánh Lái Nhỏ)
            ("Pls", 2.530f, 89.264f, 2f), ("Koc", 14.845f, 74.156f, 2.1f), ("Phd", 15.345f, 71.834f, 3f), ("Yil", 17.537f, 86.586f, 4.2f), ("EpU", 16.766f, 82.037f, 4.2f), ("ZeU", 15.734f, 77.795f, 4.2f), ("EtU", 16.292f, 75.755f, 4.6f),
            // Tiên Hậu (chữ M)
            ("Cph", .153f, 59.150f, 2.3f), ("Sch", .675f, 56.537f, 2.2f), ("Nav", .945f, 60.717f, 2.2f), ("Ruc", 1.430f, 60.235f, 2.7f), ("Seg", 1.907f, 63.670f, 3.4f),
            ("Mrf", 3.405f, 49.861f, 1.8f), ("Alg", 3.136f, 40.956f, 2.1f), ("Mch", 1.162f, 35.621f, 2.1f), ("Amc", 2.065f, 42.330f, 2.1f),
            // Phi Mã (cửa sổ)
            ("Alp", .140f, 29.090f, 2.1f), ("Mar", 23.079f, 15.205f, 2.5f), ("Sce", 23.063f, 28.083f, 2.4f), ("Agb", .221f, 15.184f, 2.8f), ("Eni", 21.736f, 9.875f, 2.4f),
            ("Ham", 2.120f, 23.462f, 2f), ("She", 1.911f, 20.808f, 2.6f), ("Dip", .726f, -17.987f, 2f), ("Mek", 3.038f, 4.090f, 2.5f), ("Fom", 22.961f, -29.622f, 1.2f), ("Ach", 1.629f, -57.237f, .5f),
            ("Can", 6.399f, -52.696f, -.7f), ("Mia", 9.220f, -69.717f, 1.7f), ("Avi", 8.375f, -59.510f, 1.9f), ("Asp", 9.285f, -59.275f, 2.2f), ("Reg", 8.158f, -47.337f, 1.8f), ("Als", 8.745f, -54.709f, 2f), ("Suh", 9.133f, -43.433f, 2.2f), ("Mkb", 9.369f, -55.011f, 2.5f), ("Nao", 8.060f, -40.003f, 2.2f), ("Aph", 9.460f, -8.659f, 2f),
            // Sư Tử (con mèo)
            ("Rgl", 10.140f, 11.967f, 1.4f), ("Den", 11.818f, 14.572f, 2.1f), ("Alb", 10.333f, 19.842f, 2f), ("Zos", 11.235f, 20.524f, 2.6f), ("Che", 11.237f, 15.430f, 3.2f), ("Adf", 10.278f, 23.417f, 3.4f), ("EpL", 9.764f, 23.774f, 3f), ("EtL", 10.122f, 16.763f, 3.4f),
            ("Spi", 13.420f, -11.161f, 1f), ("Por", 12.694f, -1.449f, 2.7f), ("Vin", 13.036f, 10.959f, 2.8f), ("Arc", 14.261f, 19.182f, -.05f), ("Iza", 14.750f, 27.074f, 2.4f), ("Muf", 13.911f, 18.398f, 2.7f), ("Apc", 15.578f, 26.715f, 2.2f),
            ("Gie", 12.263f, -17.542f, 2.6f), ("Kra", 12.573f, -23.397f, 2.6f), ("Agr", 12.498f, -16.515f, 2.9f), ("Mnk", 12.169f, -22.620f, 3f),
            // Nam Thập Tự (Chữ Thập)
            ("Acx", 12.443f, -63.099f, .8f), ("Mim", 12.795f, -59.689f, 1.2f), ("Gac", 12.519f, -57.113f, 1.6f), ("DeC", 12.252f, -58.749f, 2.8f),
            ("RiK", 14.660f, -60.834f, -.3f), ("Had", 14.064f, -60.373f, .6f), ("Mnt", 14.111f, -36.370f, 2.1f), ("Muh", 12.692f, -48.960f, 2.2f), ("EpC", 13.665f, -53.466f, 2.3f), ("Atr", 16.811f, -69.028f, 1.9f),
            // Thiên Hạt: nửa trên là Thần Nông, cái đuôi là Con Vịt
            ("Ant", 16.490f, -26.432f, 1f), ("Acr", 16.091f, -19.805f, 2.6f), ("Dsc", 16.005f, -22.622f, 2.3f), ("PiS", 15.981f, -26.114f, 2.9f), ("SiS", 16.353f, -25.593f, 2.9f), ("TaS", 16.598f, -28.216f, 2.8f),
            ("EpS", 16.836f, -34.293f, 2.3f), ("MuS", 16.864f, -38.047f, 3f), ("ZeS", 16.910f, -42.361f, 3.5f), ("EtS", 17.203f, -43.239f, 3.3f), ("Sar", 17.622f, -42.998f, 1.9f), ("IoS", 17.793f, -40.127f, 3f), ("KaS", 17.708f, -39.030f, 2.4f), ("Sha", 17.560f, -37.104f, 1.6f), ("Les", 17.513f, -37.296f, 2.7f),
            ("KaA", 18.403f, -34.385f, 1.8f), ("Nun", 18.921f, -26.297f, 2.1f), ("Asc", 19.044f, -29.880f, 2.6f), ("KaM", 18.350f, -29.828f, 2.7f), ("KaB", 18.466f, -25.422f, 2.8f), ("PhS", 18.761f, -26.991f, 3.2f), ("GaS", 18.097f, -30.424f, 3f),
            ("Ras", 17.582f, 12.560f, 2.1f), ("Sab", 17.173f, -15.725f, 2.4f),
            // Thiên Cầm (Chức Nữ), Thiên Ưng (Ngưu Lang), Thiên Nga
            ("Veg", 18.616f, 38.784f, 0f), ("ZeL", 18.746f, 37.605f, 3.8f), ("DeL", 18.908f, 36.899f, 3.9f), ("Sul", 18.982f, 32.690f, 3.2f), ("Shl", 18.835f, 33.363f, 3.4f),
            ("Alt", 19.846f, 8.868f, .8f), ("Tar", 19.771f, 10.613f, 2.7f), ("Asn", 19.922f, 6.407f, 3.5f),
            ("Deb", 20.690f, 45.280f, 1.25f), ("Sad", 20.370f, 40.257f, 2.2f), ("Abr", 19.512f, 27.960f, 3.1f), ("GiC", 20.770f, 33.970f, 2.5f), ("Faw", 19.750f, 45.131f, 2.9f),
            ("Alr", 22.137f, -46.961f, 1.7f), ("Tia", 22.711f, -46.885f, 2.1f), ("Pea", 20.427f, -56.735f, 1.9f), ("Elt", 17.943f, 51.489f, 2.2f), ("Rst", 17.507f, 52.301f, 2.8f), ("Ade", 21.310f, 62.586f, 2.5f), ("Kor", 16.504f, 21.490f, 2.8f),
            ("Zbs", 15.283f, -9.383f, 2.6f), ("Zbg", 14.848f, -16.042f, 2.75f), ("ALu", 14.699f, -47.388f, 2.3f), ("AAr", 17.531f, -49.876f, 2.8f), ("Ank", .438f, -42.306f, 2.4f), ("BHy", .429f, -77.254f, 2.8f), ("DAl", 21.784f, -16.127f, 2.9f), ("Sds", 21.526f, -5.571f, 2.9f), ("Sdm", 22.096f, -.320f, 2.9f), ("Pha", 5.661f, -34.074f, 2.6f), ("Arn", 5.545f, -17.822f, 2.6f), ("Nih", 5.471f, -20.759f, 2.8f),
        };

        public static Shape[] All => _All.V;
        static readonly Tr<Shape[]> _All = new Tr<Shape[]>(() => new Shape[]
        {
            new Shape { id = "cay", name = Lang.T("Sao Cày"), face = "ong-sau", who = Lang.T("Ông Sáu"), keys = new[] { "Bet", "Bel", "Rig", "Sai", "Alk", "Aln", "Min" }, lines = new[] { ("Bet", "Bel"), ("Bel", "Rig"), ("Rig", "Sai"), ("Sai", "Bet"), ("Alk", "Aln"), ("Aln", "Min") },
                hint = Lang.T("Kiếm bốn ngôi như bốn góc thửa ruộng, chính giữa có ba ngôi nằm sát nhau thành hàng."), story = Lang.T("Sao Cày đó con. Bốn ngôi ngoài là bốn góc ruộng, ba ngôi giữa là lưỡi cày. Hồi nhỏ ông đi ruộng về khuya, ngó nó lên tới đâu là biết còn bao lâu nữa sáng.") },
            new Shape { id = "rua", name = Lang.T("Tua Rua"), face = "co-ut", who = Lang.T("Cô Út"), keys = new[] { "Ru1" }, lines = new[] { ("Ru2", "Ru1"), ("Ru1", "Ru5"), ("Ru5", "Ru3"), ("Ru3", "Ru4"), ("Ru4", "Ru1"), ("Ru4", "Ru6") },
                hint = Lang.T("Kiếm một chùm nhỏ xíu, năm sáu ngôi bu lại một chỗ như cái tua nón."), story = Lang.T("Tua Rua đó con. Má cô hay nói, sáng sớm mà thấy nó mọc là biết tới mùa cấy. Cô ở phố ba chục năm rồi mà ngó lên là nhớ liền.") },
            new Shape { id = "gau", name = Lang.T("Gàu Sòng"), face = "tu-rau", who = Lang.T("Chú Tư Râu"), keys = new[] { "Dub", "Mer", "Phe", "Meg", "Ali", "Miz", "Alo" }, lines = new[] { ("Dub", "Mer"), ("Mer", "Phe"), ("Phe", "Meg"), ("Meg", "Dub"), ("Meg", "Ali"), ("Ali", "Miz"), ("Miz", "Alo") },
                hint = Lang.T("Bảy ngôi lớn. Bốn ngôi làm cái gàu, ba ngôi làm cái cán cong cong."), story = Lang.T("Người trên bờ kêu là Gàu Sòng, dân ghe tụi chú kêu Bánh Lái Lớn. Đi biển đêm về, ngó nó là biết hướng bắc ở đâu.") },
            new Shape { id = "bac", name = Lang.T("Bánh Lái Nhỏ"), face = "tu-rau", who = Lang.T("Chú Tư Râu"), keys = new[] { "Pls", "Koc", "Phd" }, lines = new[] { ("Pls", "Yil"), ("Yil", "EpU"), ("EpU", "ZeU"), ("ZeU", "Koc"), ("Koc", "Phd"), ("Phd", "EtU"), ("EtU", "ZeU") },
                hint = Lang.T("Ngó thẳng hướng bắc, thấp sát nóc nhà. Có một ngôi đứng yên, mấy ngôi kia quay quanh nó."), story = Lang.T("Ngôi đứng yên đó là sao Bắc Cực, nằm ngay đuôi Bánh Lái Nhỏ. Xứ mình thấy nó thấp tè hà, nhà ai xây cao chút là che mất.") },
            new Shape { id = "nong", name = Lang.T("Thần Nông"), face = "ong-sau", who = Lang.T("Ông Sáu"), keys = new[] { "Ant", "Acr", "Dsc", "PiS" }, lines = new[] { ("Acr", "Dsc"), ("Dsc", "PiS"), ("Dsc", "SiS"), ("SiS", "Ant"), ("Ant", "TaS"), ("TaS", "EpS") },
                hint = Lang.T("Hướng nam. Một ngôi đỏ đỏ, kế bên có ba ngôi xòe ra như cái nón."), story = Lang.T("Ông Thần Nông đó con. Người ta nói lúc cấy thì ổng khom lưng, gặt xong ổng mới ngồi thẳng dậy. Hồi nhỏ ông tin thiệt, đêm nào cũng ra ngó.") },
            new Shape { id = "vit", name = Lang.T("Con Vịt"), face = "tu-rau", who = Lang.T("Chú Tư Râu"), keys = new[] { "Sha", "KaS", "Sar", "EpS" }, lines = new[] { ("EpS", "MuS"), ("MuS", "ZeS"), ("ZeS", "EtS"), ("EtS", "Sar"), ("Sar", "IoS"), ("IoS", "KaS"), ("KaS", "Sha"), ("Sha", "Les") },
                hint = Lang.T("Sau lưng ông Thần Nông có một hàng sao cong cong như mình con vịt, ngôi sáng ở đầu là con mắt."), story = Lang.T("Con Vịt của ông Thần Nông đó. Hồi xưa bà con coi nó còn lội giữa sông Ngân hay lên bờ rồi mà đoán năm đó nước lớn hay hạn.") },
            new Shape { id = "nguu", name = Lang.T("Ngưu Lang"), face = "lan", who = Lang.T("Lan"), keys = new[] { "Alt", "Tar", "Asn" }, lines = new[] { ("Tar", "Alt"), ("Alt", "Asn") },
                hint = Lang.T("Một ngôi sáng đứng giữa, hai bên hai ngôi nhỏ, y như người gánh hai đứa con."), story = Lang.T("Ngưu Lang đó. Hai ngôi nhỏ là hai đứa con, ổng gánh đi kiếm vợ. Tui viết chuyện gì cũng thua chuyện này.") },
            new Shape { id = "chuc", name = Lang.T("Chức Nữ"), face = "lan", who = Lang.T("Lan"), keys = new[] { "Veg", "Sul", "Shl" }, lines = new[] { ("Veg", "ZeL"), ("ZeL", "DeL"), ("DeL", "Sul"), ("Sul", "Shl"), ("Shl", "ZeL") },
                hint = Lang.T("Ngôi sáng nhất ở hướng bắc. Sát bên có bốn ngôi nhỏ như cái khung cửi."), story = Lang.T("Chức Nữ đó, kế bên là cái khung cửi. Hai người ở hai bên sông Ngân, một năm gặp có một bữa. Bữa đó hay mưa lắm.") },
            new Shape { id = "thap", name = Lang.T("Chữ Thập"), face = "tu-rau", who = Lang.T("Chú Tư Râu"), keys = new[] { "Acx", "Mim", "Gac", "DeC" }, lines = new[] { ("Gac", "Acx"), ("DeC", "Mim") },
                hint = Lang.T("Hướng nam, thấp thôi. Bốn ngôi thành hình chữ thập, nhỏ mà rõ."), story = Lang.T("Chữ Thập phương Nam. Gàu Sòng chỉ hướng bắc, nó chỉ hướng nam. Còn thấy một trong hai là ghe chú khỏi lạc.") },
            new Shape { id = "lang", name = Lang.T("Thiên Lang"), face = "duy", who = Lang.T("Duy"), keys = new[] { "Sir" },
                hint = Lang.T("Kiếm ngôi nào sáng nhất trời, nháy đủ màu."), story = Lang.T("Sao Thiên Lang đó anh, sáng nhất trời đêm luôn. Bữa em vừa đàn vừa ngó nó nháy, đàn trật nhịp hết trơn.") },
            new Shape { id = "mai", name = Lang.T("Sao Hôm, sao Mai"), face = "co-ba", who = Lang.T("Cô Ba"), keys = new[] { "Kim" },
                hint = Lang.T("Chạng vạng thì ngó hướng tây, gần sáng thì ngó hướng đông. Ngôi nào sáng trưng mà không nháy là nó."), story = Lang.T("Sáng sớm thấy nó thì kêu sao Mai, chiều tối thấy thì kêu sao Hôm. Mà có một ngôi thôi đó con. Bữa nào đi lấy vé sớm cô cũng thấy nó trước mặt.") },
            new Shape { id = "m", name = Lang.T("Chữ M của bé Na"), face = "be-na", who = Lang.T("Bé Na"), keys = new[] { "Cph", "Sch", "Nav", "Ruc", "Seg" }, lines = new[] { ("Cph", "Sch"), ("Sch", "Nav"), ("Nav", "Ruc"), ("Ruc", "Seg") },
                hint = Lang.T("Ngó hướng bắc nha chú. Năm ngôi gấp khúc y như chữ M."), story = Lang.T("Con đặt tên nó là chữ M á. Mà có bữa nó lộn ngược lại thành chữ W. Chú cứ kêu là chữ M giùm con nha.") },
            new Shape { id = "cuaso", name = Lang.T("Cửa sổ của Tít"), face = "tit", who = Lang.T("Tít"), keys = new[] { "Alp", "Mar", "Sce", "Agb" }, lines = new[] { ("Alp", "Sce"), ("Sce", "Mar"), ("Mar", "Agb"), ("Agb", "Alp") },
                hint = Lang.T("Bốn ngôi vuông vức, to chà bá, chính giữa trống trơn."), story = Lang.T("Cửa sổ trên trời đó anh. Em canh hoài mà hổng thấy ai thò đầu ra hết.") },
            new Shape { id = "meo", name = Lang.T("Con mèo"), face = "my", who = Lang.T("My"), keys = new[] { "Rgl", "Alb", "Zos", "Den" }, lines = new[] { ("EpL", "Adf"), ("Adf", "Alb"), ("Alb", "EtL"), ("EtL", "Rgl"), ("Rgl", "Che"), ("Che", "Den"), ("Den", "Zos"), ("Zos", "Alb") },
                hint = Lang.T("Cái đầu cong như dấu hỏi, cái lưng dài, cuối lưng là cái đuôi."), story = Lang.T("Sách kêu là Sư Tử mà em thấy y chang con mèo đang nằm. Anh lấy tên bé nào nhà anh đặt cho nó đi!") },
            new Shape { id = "ngan", name = Lang.T("Sông Ngân"), face = "di-nga", who = Lang.T("Dì Nga"),
                hint = Lang.T("Bữa nào cả xóm cúp điện thì ngó lên. Có một dải mờ mờ vắt ngang trời."), story = Lang.T("Sông Ngân đó con. Hồi chưa có đèn đường đêm nào dì cũng thấy. Giờ phải cúp điện mới thấy.") },
            new Shape { id = "sa", name = Lang.T("Sao sa"), face = "long", who = Lang.T("Long"),
                hint = Lang.T("Cứ nằm ngó trời. Lâu lâu có một vệt sáng chạy ngang, lẹ lắm."), story = Lang.T("Sao sa kìa! Ước lẹ đi ông, để nó tắt là hết linh đó.") },
        });
        public static Shape Of(string id) => Array.Find(All, s => s.id == id);
        public static int Count { get { int n = 0; foreach (var s in All) if (s.Found) n++; return n; } }

        // ---------- danh sách sao + sao mờ rải khắp trời + dải Ngân Hà ----------
        public static readonly List<Star> Stars = new List<Star>();
        static readonly Dictionary<string, Star> by = new Dictionary<string, Star>();
        public static readonly List<(Vector3 e, float k)> Milk = new List<(Vector3, float)>();
        public static Star Named(string id) { Load(); return by[id]; }
        public static readonly Star Kim = new Star { id = "Kim", mag = -4 }, Moon = new Star { id = "Moon", mag = -12 };
        static Vector3 Eq(double raH, double dec) { double a = raH * Math.PI / 12, d = dec * Math.PI / 180; return new Vector3((float)(Math.Cos(d) * Math.Cos(a)), (float)(Math.Cos(d) * Math.Sin(a)), (float)Math.Sin(d)); }
        public static void Load()
        {
            if (Stars.Count > 0) return;
            foreach (var r in Raw) { var s = new Star { id = r.id, mag = r.mag, e = Eq(r.ra, r.dec) }; Stars.Add(s); by[r.id] = s; }
            by["Kim"] = Kim;
            var q = new System.Random(77);
            for (int i = 0; i < 900; i++) Stars.Add(new Star { mag = 3.5f + (float)Math.Sqrt(q.NextDouble()) * 2.1f, e = Eq(q.NextDouble() * 24, Math.Asin(q.NextDouble() * 2 - 1) * 180 / Math.PI) });
            for (int i = 0; i < 6000; i++)
            {
                double l = q.NextDouble() * 2 * Math.PI, w = .45 + .55 * Math.Pow(Math.Cos(l / 2), 2); if (q.NextDouble() > w) continue; // phía Nhân Mã (l = 0) dày hơn
                double b = (q.NextDouble() + q.NextDouble() + q.NextDouble() - 1.5) * 11 * Math.PI / 180, gx = Math.Cos(b) * Math.Cos(l), gy = Math.Cos(b) * Math.Sin(l), gz = Math.Sin(b);
                Milk.Add((Gal(gx, gy, gz), (float)(.35 + q.NextDouble() * .65)));
            }
        }
        // toạ độ thiên hà -> xích đạo J2000
        static Vector3 Gal(double x, double y, double z) => new Vector3((float)(-.0548755604 * x + .4941094279 * y - .8676661490 * z), (float)(-.8734370902 * x - .4448296300 * y - .1980763734 * z), (float)(-.4838350155 * x + .7469822445 * y + .4559837762 * z));
        static readonly Vector3 Pole = Gal(0, 0, 1);
        /// <summary>cách mặt phẳng dải Ngân Hà bao nhiêu độ</summary>
        public static float OffMilk(Vector3 e) => Mathf.Abs(Mathf.Asin(Mathf.Clamp(Vector3.Dot(e, Pole), -1, 1)) * Mathf.Rad2Deg);

        // ---------- thời gian ----------
        /// <summary>giờ phố h của đêm nay (4..29) là lúc nào ngoài đời, giờ Việt Nam</summary>
        public static DateTime When(Game g, float h) => (RealTime.On ? RealTime.DateOf(g.day) : new DateTime(2026, 1, 1).AddDays(g.day)).AddHours(h);
        static double Day(DateTime vn) => (vn.AddHours(-7) - new DateTime(1999, 12, 31)).TotalDays; // số ngày kể từ 0h UT 31/12/1999 (mốc của Schlyter)
        /// <summary>giờ sao tại chỗ, tính bằng radian</summary>
        public static double Lst(DateTime vn) { double d = Day(vn), gm = 98.9818 + .985647352 * d + (d - Math.Floor(d)) * 360; return (gm + LON) * Math.PI / 180; }
        /// <summary>hướng trên trời: x = đông, y = bắc, z = lên đỉnh đầu</summary>
        public static Vector3 Hor(Vector3 e, double lst)
        {
            double s = Math.Sin(lst), c = Math.Cos(lst), sf = Math.Sin(LAT * Math.PI / 180), cf = Math.Cos(LAT * Math.PI / 180), k = c * e.x + s * e.y;
            return new Vector3((float)(-s * e.x + c * e.y), (float)(e.z * cf - k * sf), (float)(e.z * sf + k * cf));
        }
        public static float Alt(Vector3 h) => Mathf.Asin(Mathf.Clamp(h.z, -1, 1)) * Mathf.Rad2Deg;
        public static float Az(Vector3 h) => Mathf.Repeat(Mathf.Atan2(h.x, h.y) * Mathf.Rad2Deg, 360);

        static double Rev(double x) => (x % 360 + 360) % 360;
        const double R = Math.PI / 180;
        static (double lon, double r) Sun(double d)
        {
            double w = 282.9404 + 4.70935E-5 * d, e = .016709 - 1.151E-9 * d, M = Rev(356.0470 + .9856002585 * d), E = M + e / R * Math.Sin(M * R) * (1 + e * Math.Cos(M * R)), x = Math.Cos(E * R) - e, y = Math.Sin(E * R) * Math.Sqrt(1 - e * e);
            return (Rev(Math.Atan2(y, x) / R + w), Math.Sqrt(x * x + y * y));
        }
        static Vector3 Ecl(double x, double y, double z) { double o = 23.4393 * R; var v = new Vector3((float)x, (float)(y * Math.Cos(o) - z * Math.Sin(o)), (float)(y * Math.Sin(o) + z * Math.Cos(o))); return v.normalized; }
        static (double x, double y, double z) Orbit(double N, double i, double w, double a, double e, double M)
        {
            double E = M + e / R * Math.Sin(M * R) * (1 + e * Math.Cos(M * R)); for (int k = 0; k < 4; k++) E -= (E - e / R * Math.Sin(E * R) - M) / (1 - e * Math.Cos(E * R));
            double xv = a * (Math.Cos(E * R) - e), yv = a * Math.Sqrt(1 - e * e) * Math.Sin(E * R), v = Math.Atan2(yv, xv), r = Math.Sqrt(xv * xv + yv * yv), u = v + w * R;
            return (r * (Math.Cos(N * R) * Math.Cos(u) - Math.Sin(N * R) * Math.Sin(u) * Math.Cos(i * R)), r * (Math.Sin(N * R) * Math.Cos(u) + Math.Cos(N * R) * Math.Sin(u) * Math.Cos(i * R)), r * Math.Sin(u) * Math.Sin(i * R));
        }
        public static float moonPhase; // 0 trăng non, .5 rằm, 1 lại non
        /// <summary>đặt mặt trăng và sao Kim đúng chỗ của lúc này</summary>
        public static void Planets(DateTime vn)
        {
            double d = Day(vn); var s = Sun(d); double sx = s.r * Math.Cos(s.lon * R), sy = s.r * Math.Sin(s.lon * R);
            var v = Orbit(76.6799 + 2.46590E-5 * d, 3.3946, 54.8910 + 1.38374E-5 * d, .723330, .006773, Rev(48.0052 + 1.6021302244 * d)); Kim.e = Ecl(v.x + sx, v.y + sy, v.z);
            double Mm = Rev(115.3654 + 13.0649929509 * d), Nm = 125.1228 - .0529538083 * d, wm = 318.0634 + .1643573223 * d, Ms = Rev(356.0470 + .9856002585 * d); var m = Orbit(Nm, 5.1454, wm, 60.2666, .0549, Mm);
            double lon = Math.Atan2(m.y, m.x) / R, lat = Math.Atan2(m.z, Math.Sqrt(m.x * m.x + m.y * m.y)) / R, D = Rev(Mm + wm + Nm - s.lon);
            lon += -1.274 * Math.Sin((Mm - 2 * D) * R) + .658 * Math.Sin(2 * D * R) - .186 * Math.Sin(Ms * R); Moon.e = Ecl(Math.Cos(lon * R) * Math.Cos(lat * R), Math.Sin(lon * R) * Math.Cos(lat * R), Math.Sin(lat * R)); moonPhase = (float)(Rev(lon - s.lon) / 360);
        }
        public static Vector3 SunE(DateTime vn) { var s = Sun(Day(vn)); return Ecl(Math.Cos(s.lon * R), Math.Sin(s.lon * R), 0); }
        public static float SunAlt(DateTime vn) => Alt(Hor(SunE(vn), Lst(vn)));

        // ---------- lúc nào thấy chòm nào ----------
        public static bool Night(float h) => h >= 18.6f || h < 5.4f;
        /// <summary>cả hình đã lên khỏi nóc nhà</summary>
        public static bool Up(Shape s, DateTime vn)
        {
            Load(); if (s.id == "ngan") return CupDien.On; if (s.id == "sa") return true; if (s.id == "mai") Planets(vn);
            double l = Lst(vn); foreach (var k in s.keys) if (Alt(Hor(by[k].e, l)) < (k == "Pls" || k == "Kim" ? 7 : 10)) return false; return true;
        }
        /// <summary>đêm nay thấy từ mấy giờ tới mấy giờ (giờ phố 18,75..29); a &lt; 0: đêm nay không thấy</summary>
        public static (float a, float b) Tonight(Shape s, DateTime day)
        {
            float a = -1, b = -1; for (float h = 18.75f; h <= 29.2f; h += .25f) { if (Up(s, day.AddHours(h))) { if (a < 0) a = h; b = h; } else if (a >= 0) break; } return (a, b);
        }
        /// <summary>mấy ngày nữa mới có đêm thấy được nó</summary>
        public static int DaysTo(Shape s, DateTime day) { for (int k = 0; k <= 400; k += 5) if (Tonight(s, day.AddDays(k)).a >= 0) return k; return -1; }
        // mấy đêm mưa sao băng đều đặn hằng năm (ngày cao điểm ngoài đời)
        static readonly (int m, int d)[] Rains = { (1, 3), (1, 4), (4, 22), (4, 23), (5, 5), (5, 6), (8, 12), (8, 13), (10, 21), (10, 22), (11, 17), (11, 18), (12, 13), (12, 14) };
        public static bool StarRain(DateTime t) { foreach (var r in Rains) if (r.m == t.Month && r.d == t.Day) return true; return false; }

        // ---------- quà ----------
        /// <summary>có ống nhòm (kỷ vật) thì thấy thêm sao mờ</summary>
        public static bool Bino => Town.Has("kv-ongnhom");
        public static void Got(Game g, Shape s) { if (s.Found) return; Life.Set("sao:" + s.id, Mathf.Max(1, g.day)); Life.Soul(g, 1); }
    }

    public class SkyScreen : IMinigame, IPadBook
    {
        const float F = 1280 / (2 * Mathf.PI); // điểm ảnh 1x mỗi radian: đủ một vòng là 1280 điểm, bằng bốn tấm nóc nhà
        const int CX = 160, CY = 76;
        readonly Game g; int frames, st; float T, az, alt, idle, fa, ta; double lst; DateTime now; // st: 0 ngắm, 1 đang nối hình, 2 nghe kể, 3 đặt tên / ước, 4 sổ sao
        Vector3 f, r, u; Sky.Shape tar, cur; bool replay; readonly HashSet<string> got = new HashSet<string>(); bool down, drag; Vector2Int at0, last; string pop; Vector2 popAt; float popT;
        float metT = 9, metLife = -1, planeT = 22; Vector3 metA, metB; float planeAz, planeK = -1; int notes;
        static readonly RectInt Card = new RectInt(6, 262, 344, 92), BookBtn = new RectInt(358, 300, 118, 24), NextBtn = new RectInt(358, 328, 118, 24), Talk = new RectInt(60, 256, 500, 92);

        SkyScreen(Game g) { this.g = g; Sky.Load(); Clock(); alt = 34; Aim(); az = tar != null && tar.keys.Length > 0 ? Mathf.Repeat(Mid(tar).az + UnityEngine.Random.Range(60f, 100f) * (UnityEngine.Random.value < .5f ? 1 : -1), 360) : 120; Cam(); }
        public static void Open(Game g) { Sfx.Play("select"); g.ui.phoneOpen = false; g.ui.minigame = new SkyScreen(g); }
        void Close() { Sfx.Play("click"); Synth.StopAll(); g.ui.minigame = null; g.home?.Refresh(); }

        public static DateTime? TestNow; // bài tự thử đặt ngày giờ khác
        void Clock() { now = TestNow ?? Sky.When(g, g.Hour); lst = Sky.Lst(now); Sky.Planets(now); }
        void Cam() { float a = az * Mathf.Deg2Rad, h = alt * Mathf.Deg2Rad; f = new Vector3(Mathf.Cos(h) * Mathf.Sin(a), Mathf.Cos(h) * Mathf.Cos(a), Mathf.Sin(h)); r = new Vector3(Mathf.Cos(a), -Mathf.Sin(a), 0); u = new Vector3(-Mathf.Sin(h) * Mathf.Sin(a), -Mathf.Sin(h) * Mathf.Cos(a), Mathf.Cos(h)); }
        // chiếu nổi: hình dạng chòm sao không bị kéo méo dù nằm sát đỉnh đầu
        bool Proj(Vector3 h, out Vector2 p) { float z = Vector3.Dot(h, f), k = 2 * F / (1 + z); p = new Vector2(CX + k * Vector3.Dot(h, r), CY - k * Vector3.Dot(h, u)); return z > .2f && p.x > -20 && p.x < 340 && p.y > -20 && p.y < 200; }
        (float az, float alt) Mid(Sky.Shape s) { var m = Vector3.zero; foreach (var k in s.keys) m += Sky.Hor(Sky.Named(k).e, lst); m.Normalize(); return (Sky.Az(m), Sky.Alt(m)); }

        // ---------- chỉ chòm nào ----------
        List<Sky.Shape> Can() { var l = new List<Sky.Shape>(); foreach (var s in Sky.All) if (!s.Found && s.id != "sa" && Sky.Up(s, now)) l.Add(s); return l; }
        void Aim(bool next = false) { var l = Can(); int i = tar == null ? -1 : l.IndexOf(tar); tar = l.Count == 0 ? null : next ? l[(i + 1) % l.Count] : i >= 0 ? tar : l[0]; idle = 0; }
        static string Way(float a) { var n = new[] { Lang.T("bắc"), Lang.T("đông bắc"), Lang.T("đông"), Lang.T("đông nam"), Lang.T("nam"), Lang.T("tây nam"), Lang.T("tây"), Lang.T("tây bắc") }; return n[Mathf.RoundToInt(Mathf.Repeat(a, 360) / 45) % 8]; }
        static string High(float h) => h < 25 ? Lang.T("thấp") : h < 55 ? Lang.T("lưng chừng trời") : Lang.T("gần đỉnh đầu");

        public void Key(int n)
        {
            if (frames < 3) return;
            if (st == 3) { var l = Choices(); if (n >= 0 && n < l.Count) Choose(n); return; }
            if (n == -1 || n == -2) { if (st == 2) EndTalk(); else if (st == 4) st = 0; return; }
            if (n == 0) { st = st == 4 ? 0 : st == 0 ? 4 : st; Sfx.Play("select", .6f); }
            if (n == 1 && st == 0) { Aim(true); Sfx.Play("click", .6f); }
        }

        void Found(Sky.Shape s) { cur = s; replay = false; fa = 0; st = s.lines.Length > 0 ? 1 : 2; ta = 0; got.Clear(); int k = 0; foreach (int m in new[] { 72, 76, 79, 84 }) { int n = m; Toys.After(.1f + k++ * .13f, () => Synth.Note(Synth.HARP, n, .5f)); } if (st == 2) Sky.Got(g, s); }
        void EndTalk() { if (ta * 46 < cur.story.Length) { ta = 99; return; } Sfx.Play("click", .6f); if (!replay && Choices().Count > 0) { st = 3; return; } Over(); }
        void Over() { st = replay ? 4 : 0; cur = null; if (!replay) Aim(); replay = false; }
        List<string> Choices()
        {
            var l = new List<string>(); if (cur == null) return l;
            if (cur.id == "sa") { l.Add(Lang.T("Ước bớt kẹt xe")); l.Add(Lang.T("Ước cả xóm khỏe")); l.Add(Lang.T("Không nói đâu")); }
            if (cur.id == "meo") { foreach (var c in Mine()) l.Add(c.name); if (l.Count > 0) l.Add(Lang.T("Cứ kêu Con mèo")); }
            return l;
        }
        static List<CatDef> Mine() { var l = new List<CatDef>(); foreach (var c in Cats.All) if (l.Count < 4 && Cats.Home(c)) l.Add(c); return l; }
        void Choose(int k)
        {
            if (cur.id == "sa") { Life.Set("sao_uoc", k + 1); g.ui.Toast(k < 2 ? Lang.T("Long: Ước mà nói ra là mất linh đó ông.") : Lang.T("Long: Ờ, giấu vậy mới linh.")); }
            else { var m = Mine(); if (k < m.Count) { Life.Set("sao_meo", Array.IndexOf(Cats.All, m[k]) + 1); g.ui.Toast(string.Format(Lang.T("My: Dễ thương quá! Từ nay trên trời có {0}."), m[k].name)); } }
            Sfx.Play("win", .5f); Over();
        }

        void Say(string s, Vector2 at) { pop = s; popAt = at; popT = 2.4f; }

        // chạm một ngôi: đúng ngôi của hình nào thì sáng lên, đủ thì xong. Trật không sao hết
        void Tap(Vector2 m)
        {
            float reach = Pad.On ? 13 : 10, bd = reach; Sky.Star hit = null; Vector2 hp = default;
            foreach (var s in Sky.Stars) { if (s.mag > Lim + (s.id != null ? 1.2f : 0)) continue; var h = Sky.Hor(s.e, lst); if (h.z < .02f || !Proj(h, out var p)) continue; float d = Vector2.Distance(p, m) + Mathf.Max(0, s.mag) * .5f + (s.id != null && Member(s.id) ? -3 : 0); if (d < bd) { bd = d; hit = s; hp = p; } }
            var kh = Sky.Hor(Sky.Kim.e, lst); if (kh.z > .02f && Proj(kh, out var kp) && Vector2.Distance(kp, m) < reach + 2) { hit = Sky.Kim; hp = kp; }
            var mh = Sky.Hor(Sky.Moon.e, lst); if (mh.z > 0 && Proj(mh, out var mp) && Vector2.Distance(mp, m) < reach + 4) { var l = RealTime.Lunar(now.AddHours(-6).Date); Say(string.Format(Lang.T("Trăng {0} tháng {1}"), l.d <= 10 ? Lang.T("mùng ") + l.d : l.d.ToString(), l.m).Replace("  ", " "), mp); Sfx.Play("click", .4f); return; }
            if (planeK >= 0 && Vector2.Distance(Plane(), m) < reach + 6) { Say(Lang.T("Máy bay mà, sao đâu ra"), Plane()); Sfx.Play("click", .4f); return; }
            if (hit?.id != null && hit.id.StartsWith("Ru") && !Sky.Of("rua").Found) hit = Sky.Named("Ru1"); // chùm Tua Rua nhỏ xíu: trúng ngôi nào cũng được
            if (hit == null || hit.id == null || !Member(hit.id))
            {
                var ng = Sky.Of("ngan"); if (CupDien.On && !ng.Found && Sky.OffMilk(Back(m)) < 7 && Sky.Alt(Sky.Hor(Back(m), lst)) > 8) { Found(ng); return; }
                Sfx.Play("click", .25f, 1.3f); return;
            }
            if (!got.Add(hit.id)) return;
            var scale = new[] { 72, 74, 76, 79, 81, 84, 86, 88 }; Synth.Note(Synth.BELL, scale[notes++ % scale.Length], .35f); idle = 0;
            foreach (var s in Sky.All) { if (s.Found || s.keys.Length == 0 || Array.IndexOf(s.keys, hit.id) < 0) continue; bool all = true; foreach (var k in s.keys) if (!got.Contains(k)) all = false; if (all) { notes = 0; Found(s); return; } }
        }
        static bool Member(string id) { foreach (var s in Sky.All) if (!s.Found && Array.IndexOf(s.keys, id) >= 0) return true; return false; }
        // điểm trên màn -> hướng xích đạo
        Vector3 Back(Vector2 m)
        {
            float x = (m.x - CX) / (2 * F), y = (CY - m.y) / (2 * F), q = x * x + y * y, z = (1 - q) / (1 + q), k = 2 / (1 + q); var h = f * z + r * (x * k) + u * (y * k);
            double s = Math.Sin(lst), c = Math.Cos(lst), sf = Math.Sin(Sky.LAT * Math.PI / 180), cf = Math.Cos(Sky.LAT * Math.PI / 180), e2 = h.z * cf - h.y * sf, ez = h.y * cf + h.z * sf;
            return new Vector3((float)(-s * h.x + c * e2), (float)(c * h.x + s * e2), (float)ez);
        }
        float Lim { get { float h = g.Hour, l = CupDien.On ? 5.6f : h >= 23.5f || h < 5 ? 4.9f : 4.5f; if (Sky.Bino) l += .5f; float mp = Mathf.Abs(Sky.moonPhase - .5f); if (mp < .15f && Sky.Hor(Sky.Moon.e, lst).z > 0) l -= .5f; return l; } }
        Vector2 Plane() { var h = new Vector3(Mathf.Sin((planeAz + planeK * 70) * Mathf.Deg2Rad), Mathf.Cos((planeAz + planeK * 70) * Mathf.Deg2Rad), .55f + Mathf.Sin(planeK * Mathf.PI) * .2f).normalized; return Proj(h, out var p) ? p : new Vector2(-99, -99); }

        public void Draw(Ui ui, float dt)
        {
            frames++; T += dt; g.home?.Idle(dt); Toys.Timers(dt); var c = ui.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            if (frames > 1 && Inp.Down(K.Esc)) { if (st == 4) { st = 0; Sfx.Play("click"); } else if (st == 2) EndTalk(); else if (st != 3) { Close(); return; } }
            if (frames % 30 == 1) { Clock(); if (st == 0 && (tar == null || !Sky.Up(tar, now))) Aim(); }
            if (!Sky.Night(g.Hour % 24) && st == 0 && !Shot.On) { g.ui.Toast(Lang.T("Trời sáng rồi, sao lặn hết.")); Close(); return; }
            if (g.weather.Raining && st == 0) { g.ui.Toast(Lang.T("Mưa rồi, chạy vô thôi!")); Close(); return; }

            // ngó quanh: phím hướng hoặc kéo
            if (st == 0)
            {
                idle += dt; float kx = (Inp.Held(K.Right) ? 1 : 0) - (Inp.Held(K.Left) ? 1 : 0), ky = (Inp.Held(K.Up) ? 1 : 0) - (Inp.Held(K.Down) ? 1 : 0); az += kx * 46 * dt; alt += ky * 34 * dt;
                bool ui0 = Card.Contains(ms) || BookBtn.Contains(ms) || NextBtn.Contains(ms);
                if (click && !ui0) { down = true; drag = false; at0 = last = ms; }
                if (down && Inp.MouseHeld && ms.x > -900) { if ((ms - at0).sqrMagnitude > 36) drag = true; if (drag) { az -= (ms.x - last.x) / 7.11f / Mathf.Max(.35f, Mathf.Cos(alt * Mathf.Deg2Rad)); alt += (ms.y - last.y) / 7.11f; } last = ms; }
                if (down && !Inp.MouseHeld) { down = false; if (!drag) Tap(new Vector2(at0.x / 2f, at0.y / 2f)); }
            }
            az = Mathf.Repeat(az, 360); alt = Mathf.Clamp(alt, 14, 82); Cam();
            Paint(ui, c, dt);
            if (st == 1) { fa += dt; if (fa > cur.lines.Length * .16f + .9f) { st = 2; ta = 0; Sky.Got(g, cur); } }

            if (st == 4) { Book(ui, c, ms, click); return; }
            c.TextOutlined(ui.F12, Lang.T("Hướng ") + Way(az), Ui.SW / 2, 6, Pal.White, 1);
            if (popT > 0) { popT -= dt; c.TextOutlined(ui.F10, pop, Mathf.Clamp((int)popAt.x * 2, 80, 560), Mathf.Clamp((int)popAt.y * 2 - 24, 24, 330), Pal.WallYLight, 1); }
            if (st == 0) DrawCard(ui, c, ms, click);
            if (st == 2 || st == 3) DrawTalk(ui, c, ms, click, dt);
        }

        // ---------- vẽ trời ----------
        static void Dot(Canvas32 c, float x, float y, Color32 k) => c.Fill(Mathf.FloorToInt(x) * 2, Mathf.FloorToInt(y) * 2, 2, 2, k);
        static Color32 Mix(Color32 a, Color32 b, float k) => Color32.Lerp(a, b, k);
        void Paint(Ui ui, Canvas32 c, float dt)
        {
            float h = g.Hour % 24, ev = h >= 18 && h < 20 ? 1 - Mathf.Clamp01((h - 18.6f) / 1.2f) : h < 6 && h > 4.3f ? Mathf.Clamp01((h - 4.4f) / .9f) : 0; bool dim = CupDien.On;
            var top = Mix(new Color32(11, 13, 40, 255), new Color32(38, 36, 88, 255), ev); var low = dim ? new Color32(16, 18, 46, 255) : Mix(new Color32(46, 38, 82, 255), new Color32(150, 82, 104, 255), ev);
            for (int y = 0; y < 180; y++) { float a = alt + (CY - y) / 3.5556f, k = Mathf.Clamp01(1 - a / 74); c.Fill(0, y * 2, Ui.SW, 2, Mix(top, low, Mathf.Round(Mathf.Pow(k, 1.6f) * 16) / 16)); }
            float lim = Lim;
            if (dim) { Glow(c); foreach (var (e, k) in Sky.Milk) { var v = Sky.Hor(e, lst); if (v.z < .02f || !Proj(v, out var p)) continue; Dot(c, p.x, p.y, Pal.A(new Color32(196, 202, 240, 255), (byte)(96 * k))); } }
            for (int i = 0; i < Sky.Stars.Count; i++)
            {
                var s = Sky.Stars[i]; if (s.mag > lim + (s.id != null ? 1.2f : 0)) continue; var v = Sky.Hor(s.e, lst); if (v.z < 0 || !Proj(v, out var p)) continue;
                Star(c, p, s.mag, i, v.z, s.id == "Ant" || s.id == "Bet" || s.id == "Ald" ? new Color32(255, 176, 140, 255) : s.id == "Rig" || s.id == "Veg" || s.id == "Sir" ? new Color32(206, 224, 255, 255) : new Color32(255, 246, 226, 255));
            }
            var kv = Sky.Hor(Sky.Kim.e, lst); if (kv.z > 0 && Proj(kv, out var kp)) { for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) Dot(c, kp.x + i, kp.y + j, new Color32(255, 250, 224, 255)); foreach (var d in Cross) { Dot(c, kp.x + d.x * 2, kp.y + d.y * 2, new Color32(255, 238, 190, 220)); Dot(c, kp.x + d.x * 3, kp.y + d.y * 3, new Color32(255, 238, 190, 110)); } }
            var mv = Sky.Hor(Sky.Moon.e, lst); if (mv.z > -.05f && Proj(mv, out var mp)) MoonAt(c, mp);
            // chòm đã nhớ: nét mờ, đưa chuột lại gần thì hiện tên. Đang nối thì nét chạy dần
            foreach (var s in Sky.All)
            {
                if (s.lines.Length == 0 || !(s.Found || s == cur)) continue; bool on = s == cur && !replay && st < 4; int n = 0; bool any = false; var mid = Vector2.zero; int mc = 0; float up = 999;
                foreach (var (a, b) in s.lines)
                {
                    float k = on && st == 1 ? Mathf.Clamp01(fa / .16f - n++) : 1; var ha = Sky.Hor(Sky.Named(a).e, lst); var hb = Sky.Hor(Sky.Named(b).e, lst); if (k <= 0 || ha.z < -.05f || hb.z < -.05f) continue;
                    if (!Proj(ha, out var pa) | !Proj(hb, out var pb)) continue; Line(c, pa, Vector2.Lerp(pa, pb, k), on ? Pal.A(Pal.WallYLight, 235) : new Color32(150, 170, 226, 105)); any = true; mid += pa + pb; mc += 2; up = Mathf.Min(up, pa.y, pb.y);
                }
                if (!any) continue; mid /= mc; var mo = new Vector2(Inp.Mouse2.x / 2f, Inp.Mouse2.y / 2f);
                if (st < 4 && (on || Pad.On && mid.x > 60 && mid.x < 260 && mid.y < 120 || Vector2.Distance(mo, mid) < 26)) c.TextOutlined(ui.F10, s.Name, (int)mid.x * 2, Mathf.Clamp((int)up * 2 - 20, 38, 240), on ? Pal.WallYLight : new Color32(190, 204, 240, 255), 1);
            }
            foreach (var id in new[] { "lang", "mai", "rua" }) { var s = Sky.Of(id); if (!s.Found || st >= 4) continue; if (Proj(Sky.Hor(Sky.Named(s.keys[0]).e, lst), out var p) && Sky.Hor(Sky.Named(s.keys[0]).e, lst).z > 0 && (s == cur || Vector2.Distance(new Vector2(Inp.Mouse2.x / 2f, Inp.Mouse2.y / 2f), p) < 14 || Pad.On && p.x > 40 && p.x < 280 && p.y > 20 && p.y < 120)) c.TextOutlined(ui.F10, s.Name, (int)p.x * 2, Mathf.Clamp((int)p.y * 2 - 26, 26, 240), new Color32(190, 204, 240, 255), 1); }
            foreach (var id in got) if (Proj(Sky.Hor(Sky.Named(id).e, lst), out var p)) Ring(c, p, 5 + Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(T * 3)) * 1), Pal.WallYLight);
            Meteor(c, dt); Jet(c, dt); Roofs(c);
        }
        // dải sáng mờ của sông Ngân: tính lại khi ngó qua hướng khác
        static byte[] glow; static float[] node; Vector3 glowKey;
        void Glow(Canvas32 c)
        {
            var key = new Vector3(az, alt, (float)(lst % 6.2832)); if (glow == null) glow = new byte[160 * 90];
            if ((key - glowKey).sqrMagnitude > 1e-5f) { glowKey = key; 
                if (node == null) node = new float[55 * 31]; // cứ 6 điểm tính một nút, giữa hai nút thì nội suy
                for (int j = 0; j < 31; j++) for (int i = 0; i < 55; i++) { var e = Back(new Vector2(i * 6 + 1, j * 6 + 1)); float d = Sky.OffMilk(e) / 13; node[j * 55 + i] = Mathf.Exp(-d * d) * (.72f + .28f * Mathf.Sin(e.x * 21 + e.y * 13) * Mathf.Sin(e.y * 17 - e.z * 19)) * 5; }
                for (int j = 0; j < 90; j++) { int b = j / 3; float fy = j % 3 / 3f; for (int i = 0; i < 160; i++) { int a = i / 3, o = b * 55 + a; float fx = i % 3 / 3f, v0 = node[o] + (node[o + 1] - node[o]) * fx, v1 = node[o + 55] + (node[o + 56] - node[o + 55]) * fx, v = v0 + (v1 - v0) * fy + ((i + j) % 2 == 0 ? .75f : .25f); glow[j * 160 + i] = (byte)(v < 0 ? 0 : v > 5 ? 5 : (int)v); } }
            }
            for (int j = 0; j < 90; j++) for (int i = 0; i < 160; i++) { int v = glow[j * 160 + i]; if (v > 0) c.Fill(i * 4, j * 4, 4, 4, new Color32(116, 122, 186, (byte)(v * 13))); }
        }
        static readonly Vector2Int[] Cross = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
        void Star(Canvas32 c, Vector2 p, float mag, int i, float z, Color32 col)
        {
            float tw = .82f + .18f * Mathf.Sin(T * (2.2f + i % 7 * .5f) + i * 1.7f) - Mathf.Clamp01(.3f - z) * .5f; // sao thấp thì mờ và nháy nhiều hơn
            byte A(float a) => (byte)Mathf.Clamp(a * tw * 255, 26, 255);
            Dot(c, p.x, p.y, Pal.A(col, A(mag < 2.4f ? 1 : mag < 3.3f ? .88f : mag < 4.2f ? .62f : .4f)));
            if (mag < 1.9f) foreach (var d in Cross) Dot(c, p.x + d.x, p.y + d.y, Pal.A(col, A(mag < .6f ? .78f : .42f)));
            if (mag < .6f) foreach (var d in Cross) Dot(c, p.x + d.x * 2, p.y + d.y * 2, Pal.A(col, A(mag < -.5f ? .55f : .26f)));
        }
        static void Line(Canvas32 c, Vector2 a, Vector2 b, Color32 col) { int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)))); for (int i = 0; i <= n; i++) if (i % 3 != 2) { var p = Vector2.Lerp(a, b, i / (float)n); Dot(c, p.x, p.y, col); } }
        static void Ring(Canvas32 c, Vector2 p, int r, Color32 col) { for (int i = 0; i < 16; i++) Dot(c, p.x + Mathf.Cos(i * Mathf.PI / 8) * r, p.y + Mathf.Sin(i * Mathf.PI / 8) * r, col); }
        public static void MoonAt(Canvas32 c, Vector2 p)
        {
            const int R = 8; float ph = Sky.moonPhase, k = Mathf.Cos(ph * 2 * Mathf.PI); bool wax = ph < .5f; // k: 1 non, -1 rằm. Phần sáng quay về phía mặt trời
            for (int j = -R - 3; j <= R + 3; j++) for (int i = -R - 3; i <= R + 3; i++)
            {
                float d = Mathf.Sqrt(i * i + j * j); if (d > R + 3) continue; if (d > R + .3f) { if (Mathf.Abs(ph - .5f) < .3f) Dot(c, p.x + i, p.y + j, new Color32(255, 240, 200, 26)); continue; }
                float w = Mathf.Sqrt(Mathf.Max(0, R * R - j * j)), x = wax ? i : -i; bool lit = x > k * w - .01f; bool spot = (i * 7 + j * 13 & 15) == 3 || (i + 2) * (i + 2) + (j + 2) * (j + 2) < 6 || (i - 3) * (i - 3) + (j - 3) * (j - 3) < 4;
                Dot(c, p.x + i, p.y + j, lit ? spot ? new Color32(226, 208, 172, 255) : new Color32(255, 242, 210, 255) : new Color32(44, 44, 78, 255));
            }
        }
        void Meteor(Canvas32 c, float dt)
        {
            if (metLife < 0)
            {
                if (st == 0) metT -= dt; if (metT > 0) return; bool rain = Sky.StarRain(now.AddHours(-6).Date); metT = rain ? UnityEngine.Random.Range(4f, 11f) : UnityEngine.Random.Range(35f, 80f); metLife = 0;
                float a0 = az + UnityEngine.Random.Range(-28f, 28f), h0 = Mathf.Min(80, alt + UnityEngine.Random.Range(0f, 16f)), a1 = a0 + UnityEngine.Random.Range(12f, 24f) * (UnityEngine.Random.value < .5f ? 1 : -1), h1 = h0 - UnityEngine.Random.Range(6f, 16f); metA = Dir(a0, h0); metB = Dir(a1, h1);
            }
            metLife += dt / .8f; for (int i = 0; i < 26; i++) { float k = metLife * 1.25f - i * .012f; if (k < 0 || k > 1) continue; if (Proj(Vector3.Slerp(metA, metB, k), out var p)) Dot(c, p.x, p.y, Pal.A(Pal.White, (byte)(250 - i * 9))); }
            if (metLife < 1.05f) return; metLife = -1; var sa = Sky.Of("sa"); if (st == 0 && !sa.Found) Found(sa);
        }
        static Vector3 Dir(float a, float h) { a *= Mathf.Deg2Rad; h *= Mathf.Deg2Rad; return new Vector3(Mathf.Cos(h) * Mathf.Sin(a), Mathf.Cos(h) * Mathf.Cos(a), Mathf.Sin(h)); }
        void Jet(Canvas32 c, float dt) { if (planeK < 0) { if ((planeT -= dt) > 0) return; planeT = UnityEngine.Random.Range(50f, 110f); planeK = 0; planeAz = az - 48; } planeK += dt / 26; if (planeK > 1.4f) { planeK = -1; return; } var p = Plane(); if (p.x < -50) return; Dot(c, p.x, p.y, new Color32(230, 230, 240, 255)); if ((int)(T * 1.6f) % 2 == 0) Dot(c, p.x - 1, p.y, new Color32(255, 92, 84, 255)); else Dot(c, p.x + 2, p.y, new Color32(120, 240, 150, 255)); }
        // nóc nhà hàng xóm dưới chân trời: đúng tấm hình đứng sau lan can sân thượng, tối thui, vài ô cửa còn sáng
        void Roofs(Canvas32 c)
        {
            float y0 = CY + 2 * F * Mathf.Tan(alt * Mathf.Deg2Rad / 2) - 58; if (y0 > 180 || !Art.Has("props/st-xa")) return; var im = Art.Img("props/st-xa"); var wi = Art.Img("props/st-cua"); int off = Mathf.RoundToInt(az * 3.5556f) - CX, top = Mathf.RoundToInt(y0); var dark = new Color32(12, 13, 34, 255);
            for (int x = 0; x < 320; x++)
            {
                int q = ((x + off) % 1280 + 1280) % 1280, tile = q / 320, i = tile % 2 == 0 ? q % 320 : 319 - q % 320;
                for (int j = 0; j < im.h && top + j < 180; j++) { if (top + j < 0) continue; var p = im.px[j * im.w + i]; if (p.a == 0) continue; int w = wi.px[j * im.w + i].r; c.Fill(x * 2, (top + j) * 2, 2, 2, w > 0 && !CupDien.On && (w * 7 + tile * 5) % 9 < (g.Hour >= 23 || g.Hour < 5 ? 1 : 4) ? new Color32(255, 206, 120, 255) : Mix(p, dark, .8f)); }
                for (int y = Mathf.Max(0, top + im.h); y < 180; y++) c.Fill(x * 2, y * 2, 2, 2, dark);
            }
        }

        // ---------- thẻ chỉ đường ----------
        void Mini(Canvas32 c, Sky.Shape s, RectInt b, bool lines, Color32 col)
        {
            if (s.id == "ngan") { var q = new System.Random(5); for (int i = 0; i < 90; i++) { float k = (float)q.NextDouble(), d = (float)(q.NextDouble() + q.NextDouble() - 1) * 7; Dot(c, b.x / 2f + 3 + k * (b.width / 2f - 6), b.y / 2f + b.height / 2f - 4 - k * (b.height / 2f - 9) + d * .6f, Pal.A(col, (byte)(90 + q.Next(120)))); } return; }
            if (s.id == "sa") { for (int i = 0; i < 18; i++) Dot(c, b.x / 2f + b.width / 4f + 9 - i, b.y / 2f + b.height / 4f + 6 - i * .6f, Pal.A(col, (byte)(250 - i * 12))); return; }
            var l = new List<string>(s.keys); foreach (var (p, q) in s.lines) { if (!l.Contains(p)) l.Add(p); if (!l.Contains(q)) l.Add(q); }
            // vẽ y như đang nằm trên trời lúc này; chưa mọc thì vẽ theo lúc nó lên cao nhất
            var mid = Vector3.zero; foreach (var id in l) mid += Sky.Named(id).e; mid.Normalize(); bool up = Sky.Hor(mid, lst).z > .1f; double t = up ? lst : Math.Atan2(mid.y, mid.x); var fh = Sky.Hor(mid, t).normalized; var rh = Vector3.Cross(fh, Vector3.forward).normalized; var uh = Vector3.Cross(rh, fh);
            float big = 1e-5f; foreach (var id in l) { var h = Sky.Hor(Sky.Named(id).e, t); big = Mathf.Max(big, Mathf.Abs(Vector3.Dot(h, rh)) / (b.width - 16), Mathf.Abs(Vector3.Dot(h, uh)) / (b.height - 16)); }
            float z = Mathf.Min(.25f / big, 560); Vector2 P(string id) { var h = Sky.Hor(Sky.Named(id).e, t); return new Vector2(b.x / 2f + b.width / 4f + Vector3.Dot(h, rh) * z, b.y / 2f + b.height / 4f - Vector3.Dot(h, uh) * z); }
            if (lines) foreach (var (p, q) in s.lines) Line(c, P(p), P(q), Pal.A(col, 110));
            foreach (var id in l) { var p = P(id); float m = Sky.Named(id).mag; Dot(c, p.x, p.y, col); if (m < 2.5f || Array.IndexOf(s.keys, id) >= 0) foreach (var d in Cross) Dot(c, p.x + d.x, p.y + d.y, Pal.A(col, m < 1.9f ? (byte)200 : (byte)90)); if (got.Contains(id)) Ring(c, p, 4, Pal.WallYLight); }
        }
        void DrawCard(Ui ui, Canvas32 c, Vector2Int ms, bool click)
        {
            GridShop.Wood(c, Card.x, Card.y, Card.width, Card.height); var box = new RectInt(Card.x + 8, Card.y + 8, 84, 76); c.Fill(box.x - 1, box.y - 1, box.width + 2, box.height + 2, Pal.Outline); c.Fill(box.x, box.y, box.width, box.height, new Color32(20, 22, 54, 255)); int x = box.xMax + 10, w = Card.xMax - 10 - x, y = Card.y + 8;
            if (tar != null)
            {
                Mini(c, tar, box, true, new Color32(255, 244, 214, 255)); c.TextOutlined(ui.F10, tar.who + Lang.T(" chỉ:"), x, y, Pal.WallYLight, 0); y += 15; foreach (var s in ui.F10.Wrap(tar.hint, w)) { c.TextOutlined(ui.F10, s, x, y, Pal.White, 0); y += 14; }
                if (tar.keys.Length > 0) { var (a, h) = Mid(tar); c.TextOutlined(ui.F10, string.Format(Lang.T("Giờ này ở hướng {0}, {1}."), Way(a), High(h)), x, Card.yMax - 20, Pal.WallYLight, 0); if (idle > 12) Point(c, a, h); }
            }
            else
            {
                Toys.EmoAt(c, Toys.NOTE, box.x + 42, box.y + 60, T); bool all = Sky.Count >= Sky.All.Length; c.TextOutlined(ui.F10, all ? Lang.T("Nhớ hết mười sáu chòm rồi.") : Lang.T("Giờ này chỉ còn chờ sao sa thôi."), x, y, Pal.WallYLight, 0); y += 16;
                foreach (var s in ui.F10.Wrap(all ? Lang.T("Nằm ngó thôi, khỏi kiếm gì nữa.") : Lang.T("Mấy chòm còn lại chưa mọc. Mở Sổ sao coi chừng nào thấy được."), w)) { c.TextOutlined(ui.F10, s, x, y, Pal.White, 0); y += 14; }
            }
            GridShop.WoodBtn(c, BookBtn, BookBtn.Contains(ms)); c.TextOutlined(ui.F10, "1. " + Lang.T("Sổ sao ") + Sky.Count + "/" + Sky.All.Length, BookBtn.x + 59, BookBtn.y + 6, Pal.White, 1); bool more = Can().Count > 1;
            if (more) { GridShop.WoodBtn(c, NextBtn, NextBtn.Contains(ms)); c.TextOutlined(ui.F10, "2. " + Lang.T("Chỉ chòm khác"), NextBtn.x + 59, NextBtn.y + 6, Pal.White, 1); }
            c.TextOutlined(ui.F10, Pad.On ? Lang.T("Kéo để ngó quanh, chạm từng ngôi sao để nối hình") : Lang.T("Kéo để ngó quanh, bấm từng ngôi sao để nối hình"), Ui.SW / 2, 24, new Color32(190, 204, 240, 255), 1);
            if (!Pad.On) c.TextOutlined(ui.F10, Lang.T("Esc: ngồi dậy"), 632, 8, Pal.White, 2);
            if (click && BookBtn.Contains(ms)) Key(0); else if (click && more && NextBtn.Contains(ms)) Key(1);
        }
        void Point(Canvas32 c, float a, float h) { float d = Mathf.DeltaAngle(az, a); if (Mathf.Abs(d) < 34) return; int s = d > 0 ? 1 : -1, x = d > 0 ? 618 : 22, k = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(T * 3)) * 6) * s; for (int i = 0; i < 7; i++) { c.Fill(x + k - s * i * 2 - 2, 150 - i * 2 - 2, 6, i * 4 + 6, Pal.Outline); } for (int i = 0; i < 7; i++) c.Fill(x + k - s * i * 2, 150 - i * 2, 2, i * 4 + 2, Pal.WallYLight); }

        void DrawTalk(Ui ui, Canvas32 c, Vector2Int ms, bool click, float dt)
        {
            ta += dt; var b = Talk; c.TextOutlined(ui.F12, cur.Name, b.x + 96, b.y - 20, Pal.WallYLight, 0); c.Fill(b.x - 2, b.y - 2, b.width + 4, b.height + 4, Pal.Outline); c.Fill(b.x, b.y, b.width, b.height, Pal.White); Guests.Avatar(c, cur.face, b.x + 6, b.y + 6, 80); int x = b.x + 96, y = b.y + 8, w = b.width - 108;
            c.Text(ui.F10, cur.who, x, y, Pal.OrangeDark, 0); y += 17;
            if (st == 2) { int left = (int)(ta * 46); foreach (var s in ui.F12.Wrap(cur.story, w)) { if (left <= 0) break; c.Text(ui.F12, s.Length <= left ? s : s.Substring(0, left), x, y, Pal.Outline, 0); left -= s.Length + 1; y += 17; } if (click) EndTalk(); return; }
            var l = Choices(); int bw = Mathf.Min(150, (w - 8 * (l.Count - 1)) / l.Count); c.Text(ui.F12, cur.id == "sa" ? Lang.T("Ước gì đây?") : Lang.T("Lấy tên bé nào đây?"), x, y, Pal.Outline, 0); y += 24;
            for (int i = 0; i < l.Count; i++) { var q = new RectInt(x + i * (bw + 8), y, bw, 28); bool hv = q.Contains(ms); GridShop.WoodBtn(c, q, hv); c.TextOutlined(ui.F10, ui.Fit(ui.F10, (i + 1) + ". " + l[i], bw - 6), q.x + bw / 2, q.y + 8, Pal.White, 1); if (click && hv) { Choose(i); return; } }
        }

        // ---------- sổ sao ----------
        static RectInt Cell(int i) => new RectInt(30 + i % 4 * 146, 40 + i / 4 * 76, 142, 72);
        void Book(Ui ui, Canvas32 c, Vector2Int ms, bool click)
        {
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 170)); GridShop.Wood(c, 20, 6, 600, 348); c.TextOutlined(ui.F12, Lang.T("Sổ sao"), 34, 14, Pal.White, 0); c.TextOutlined(ui.F10, string.Format(Lang.T("Đã nhớ {0}/{1} chòm"), Sky.Count, Sky.All.Length), 606, 16, Pal.WallYLight, 2);
            if (whenDay != g.day || whenVer != Lang.ver) { whenDay = g.day; whenVer = Lang.ver; when = new string[Sky.All.Length]; for (int i = 0; i < when.Length; i++) if (!Sky.All[i].Found) when[i] = When(Sky.All[i]); Clock(); } // tính xong thì trả trăng với sao Kim về chỗ của lúc này
            for (int i = 0; i < Sky.All.Length; i++)
            {
                var s = Sky.All[i]; var q = Cell(i); bool hv = q.Contains(ms), on = s.Found; c.Fill(q.x, q.y, q.width, q.height, Pal.Outline); c.Fill(q.x + 1, q.y + 1, q.width - 2, q.height - 2, on && hv ? Pal.WallYLight : MarketUi.Paper); var box = new RectInt(q.x + 4, q.y + 4, 52, 64); c.Fill(box.x, box.y, box.width, box.height, new Color32(20, 22, 54, 255));
                if (on) Mini(c, s, box, true, new Color32(255, 244, 214, 255)); else c.TextOutlined(ui.F12, "?", box.x + 26, box.y + 24, new Color32(120, 128, 180, 255), 1);
                int x = box.xMax + 6, y = q.y + 6; foreach (var t in ui.F10.Wrap(on ? s.Name : Lang.T("Chưa nhận ra"), 78)) { c.Text(ui.F10, t, x, y, on ? Pal.Outline : MarketUi.Dim, 0); y += 13; }
                if (!on) { foreach (var t in ui.F10.Wrap(when[i] ?? "", 78)) { c.Text(ui.F10, t, x, y + 2, Pal.TealDark, 0); y += 13; } }
                if (click && hv && on) { cur = s; replay = true; st = 2; ta = 0; Sfx.Play("click", .6f); return; }
            }
            if (click && !new RectInt(20, 6, 600, 348).Contains(ms)) st = 0;
        }
        static int whenDay = -1, whenVer = -1; static string[] when;
        static readonly string[] Months = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        string When(Sky.Shape s)
        {
            if (s.id == "ngan") return Lang.T("Chờ bữa cúp điện"); if (s.id == "sa") return Lang.T("Nằm chờ là thấy"); var day = Sky.When(g, 0).Date; var (a, b) = Sky.Tonight(s, day);
            if (a >= 0) return string.Format(Lang.T("Đêm nay từ {0}h tới {1}h"), H(a), H(b)); int k = Sky.DaysTo(s, day); return k < 0 ? "" : string.Format(Lang.T("Chừng tháng {0} mới thấy"), Lang.En ? Months[day.AddDays(k).Month - 1] : day.AddDays(k).Month + ""); // tiếng Anh gọi tháng bằng tên
        }
        static int H(float h) => Mathf.RoundToInt(h) % 24;

        // ---------- bài tự thử ----------
        public int TestSt => st; public string TestCur => cur?.id; public string TestTar => tar?.id;
        public void TestLook(float a, float h) { az = a; alt = h; Cam(); }
        public void TestLookAt(string id) { var s = Sky.Of(id); Clock(); var (a, h) = Mid(s); az = a; alt = Mathf.Clamp(h, 14, 82); Cam(); tar = s; }
        public static void TestForget() => whenDay = -1; public string TestWhen(string id) => When(Sky.Of(id)); public bool TestSeen(string id) { TestLookAt(id); foreach (var k in Sky.Of(id).keys) if (!Proj(Sky.Hor(Sky.Named(k).e, lst), out var p) || p.x < 8 || p.x > 312 || p.y < 14 || p.y > 176 || p.x < 176 && p.y > 130) return false; return true; } public void TestSpin(float d) { az = Mathf.Repeat(az + d, 360); Cam(); }
        /// <summary>chạm đủ mọi ngôi của một chòm, đúng chỗ nó đang hiện trên màn</summary>
        public bool TestSolve(string id) { TestLookAt(id); foreach (var k in Sky.Of(id).keys) { if (st != 0) break; if (!Proj(Sky.Hor(Sky.Named(k).e, lst), out var p)) return false; Tap(p); } return cur != null && cur.id == id; }
        public void TestNext() { ta = 99; if (st == 1) { st = 2; Sky.Got(g, cur); } if (st == 2) EndTalk(); } public void TestPick(int k) => Choose(k); public void TestBook() => st = 4; public void TestStory(string id) { cur = Sky.Of(id); st = 2; ta = 99; replay = true; } public void TestMeteor() { metT = 0; metLife = -1; } public void TestTapSky(Vector2 p) => Tap(p); public void TestLines(string id) { cur = Sky.Of(id); st = 1; fa = 9; replay = false; }
        public static string TestFit(Ui u) { string bad = ""; foreach (var s in Sky.All) { if (u.F12.Wrap(s.story, Talk.width - 108).Count > 4) bad += s.id + ":chuyen "; if (u.F10.Wrap(s.hint, Card.width - 112).Count > 3) bad += s.id + ":chi "; } return bad; }
    }
}
