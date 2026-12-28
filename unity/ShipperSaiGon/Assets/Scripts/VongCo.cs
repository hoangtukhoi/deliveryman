// Bản 2.1 đợt 3: hộp vòng cổ (kỷ vật kv-vongco, My cho). Mỗi con mèo nhà mình đeo một màu, đi trong phòng, đi theo xe, đi lạc đều thấy vòng đó. Chỉ để ngó cho vui.
// Hình: lớp vòng props/vong21.png (tách từ mấy tấm catc của bản 2.0) đổi màu rồi chồng lên catw-<mã>. Chuông vàng giữ nguyên. Con đang nằm ngủ hay cúi ăn thì vòng khuất.
// Lưu trong Life: "vc:<mèo>" màu đang đeo (0 không đeo, 1..8), "vcl:<mèo>" đã thử trúng màu nó ưng.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Collar
    {
        public const int N = 8;
        static readonly Color32 RED = new Color32(226, 50, 56, 255);
        static readonly Color32[] Cols = { RED, new Color32(255, 138, 52, 255), new Color32(255, 200, 40, 255), new Color32(74, 178, 88, 255), new Color32(58, 150, 226, 255), new Color32(148, 98, 214, 255), new Color32(242, 122, 178, 255), new Color32(246, 246, 250, 255) };
        static readonly Tr<string[]> _Names = new Tr<string[]>(() => new[] { Lang.T("đỏ"), Lang.T("cam"), Lang.T("vàng"), Lang.T("xanh lá"), Lang.T("xanh biển"), Lang.T("tím"), Lang.T("hồng"), Lang.T("trắng") });
        public static string Name(int k) => _Names.V[k - 1];
        // màu mỗi con ưng
        static readonly Dictionary<string, int> Like = new Dictionary<string, int> { { "ba-tam", 1 }, { "ca-kho", 2 }, { "mun", 3 }, { "muop", 4 }, { "muoi", 5 }, { "tro", 5 }, { "sushi", 6 }, { "dai-ca", 7 }, { "bong", 8 }, { "boss", 8 } };
        public static bool Loves(string id, int k) => Like.TryGetValue(id, out int v) && v == k;

        public static int Of(string id) => Mathf.Clamp(Life.N("vc:" + id), 0, N);
        /// <summary>màu đang thấy trên cổ. must: đang dắt đi hoặc đi lạc thì lúc nào cũng có vòng, chưa chọn màu thì vòng đỏ như trước giờ</summary>
        public static int Worn(string id, bool must) { int k = Of(id); return k > 0 ? k : must ? 1 : 0; }
        public static int Liked { get { int n = 0; foreach (var c in Cats.All) if (Life.N("vcl:" + c.id) > 0) n++; return n; } }

        static readonly Dictionary<string, Img[][]> frames = new Dictionary<string, Img[][]>(); static readonly Dictionary<string, Sprite[][]> sprites = new Dictionary<string, Sprite[][]>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { frames.Clear(); sprites.Clear(); }

        /// <summary>42 khung của một con đeo vòng màu k (0: không đeo)</summary>
        public static Img[] Frames(string id, int k)
        {
            if (!frames.TryGetValue(id, out var all)) frames[id] = all = new Img[N + 1][];
            if (all[k] != null) return all[k];
            var im = Art.Img("props/catw-" + id); int cw = im.h, n = im.w / cw; var fr = new Img[n]; var v = k > 0 && Art.Has("props/vong21") ? Art.Img("props/vong21") : null;
            for (int f = 0; f < n; f++)
            {
                fr[f] = im.Sub(f * cw, 0, cw, cw); if (v == null || (f + 1) * cw > v.w) continue;
                for (int y = 0; y < cw; y++) for (int x = 0; x < cw; x++) { var p = v.px[y * v.w + f * cw + x]; if (p.a > 0) fr[f].px[y * cw + x] = p.r == RED.r && p.g == RED.g && p.b == RED.b ? Cols[k - 1] : p; }
            }
            return all[k] = fr;
        }
        /// <summary>như trên, dạng sprite cho ngoài phố</summary>
        public static Sprite[] Strip(string id, int k)
        {
            if (!sprites.TryGetValue(id, out var all)) sprites[id] = all = new Sprite[N + 1][];
            if (all[k] == null || all[k][0] == null) { var fr = Frames(id, k); all[k] = Array.ConvertAll(fr, im => Art.FromImg(im, Art.Anchor(im.w / 2, im.h - 1, im.w, im.h))); }
            return all[k];
        }

        // ---------- câu lúc đeo ----------
        static readonly Tr<Dictionary<string, string>> _Love = new Tr<Dictionary<string, string>>(() => new Dictionary<string, string>
        {
            { "muop", Lang.T("Mướp đi một vòng quanh phòng, tới cái gương thì đứng lại hơi lâu.") },
            { "ba-tam", Lang.T("Đeo xong là Bà Tám đi tuần liền, đầu ngẩng cao hơn mọi bữa.") },
            { "mun", Lang.T("Vòng vàng, mắt vàng. Tối tắt đèn vẫn biết Mun đang ngồi ở đâu.") },
            { "tro", Lang.T("Xám Tro ngó xuống cổ, nằm xuống, ngủ luôn. Vậy là ưng.") },
            { "dai-ca", Lang.T("Đại Ca Hẻm đứng im cho cài cái vòng hồng, rồi ngó quanh coi có ai cười không.") },
            { "bong", Lang.T("Cái vòng chìm luôn trong lông. Bông liếm lại chỗ lông xẹp rồi ngồi thẳng lưng.") },
            { "ca-kho", Lang.T("Vòng trùng màu lông, đứng xa tưởng không đeo gì. Cá Khô dụi đầu vô tay mình.") },
            { "muoi", Lang.T("Muối nằm lăn qua lăn lại, chuông kêu hoài. Chắc nó khoái cái vòng này.") },
            { "sushi", Lang.T("Sushi không thèm ngó mình, mà ngồi chỗ nào cũng quay cái cổ ra ngoài.") },
            { "boss", Lang.T("Ngực trắng, vòng trắng. Boss ra ngồi ngay cửa, ngó ra ngoài.") },
        });
        static readonly Tr<string[]> _So = new Tr<string[]>(() => new[]
        {
            Lang.T("{0} lấy chân sau gãi cổ ba cái rồi thôi."), Lang.T("{0} đứng im cho cài, mặt không tỏ ý gì."), Lang.T("{0} lắc đầu, chuông kêu. Nó giật mình ngó quanh coi ai vô."), Lang.T("{0} đi lui ba bước, coi có chui ra khỏi cái vòng được không."),
            Lang.T("{0} ngửi cái vòng một hồi rồi nằm xuống."), Lang.T("{0} chưa ưng màu này lắm, mà cũng không gỡ."), Lang.T("{0} chạy một vòng, nghe chuông kêu theo, chạy thêm vòng nữa."), Lang.T("{0} liếm cái chuông. Chắc tưởng đồ ăn."),
        });
        /// <summary>đeo màu k cho một con, trả về câu kể lại</summary>
        public static string Put(string id, int k, out bool love)
        {
            Life.Set("vc:" + id, k); var c = Cats.Of(id); love = k > 0 && Loves(id, k);
            if (k == 0) return string.Format(id == "sushi" ? Lang.T("{0} đeo lại cái vòng cũ có sẵn từ hồi mới gặp.") : Lang.T("Gỡ vòng ra, {0} gãi cổ một hơi cho đã."), c.name);
            if (love) { if (Life.N("vcl:" + id) == 0) { Life.Set("vcl:" + id, 1); Needs.Buff("vui"); } return _Love.V[id]; }
            return string.Format(_So.V[(Trends.StableHash(id) % 8 + 8 + k * 3) % 8], c.name);
        }
    }

    public class CollarScreen : IMinigame, IPadBook
    {
        readonly Game g; int frames, sel; float T, heart = 9; string say; readonly List<CatDef> own = new List<CatDef>();
        static readonly RectInt Big = new RectInt(384, 36, 220, 150), Say = new RectInt(384, 192, 220, 104), Same = new RectInt(172, 252, 194, 24);
        CollarScreen(Game g) { this.g = g; foreach (var c in Cats.All) if (Cats.Home(c)) own.Add(c); }
        public static void Open(Game g)
        {
            if (Cats.Adopted == 0) { g.home?.Tell("kv-vongco", Lang.T("Hộp có tám màu mà chưa có con nào để đeo."), 4); return; }
            Sfx.Play("select"); g.ui.phoneOpen = false; g.ui.minigame = new CollarScreen(g);
        }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; g.home?.Refresh(); }
        CatDef Cur => own[sel];
        static RectInt CatBox(int i) => new RectInt(36 + i % 2 * 62, 36 + i / 2 * 60, 58, 56);
        static RectInt ColBox(int k) => new RectInt(172 + k % 3 * 66, 36 + k / 3 * 70, 62, 66);
        void Pick(int i) { sel = i; say = null; heart = 9; Sfx.Play("click"); }
        void Wear(int k) { if (k == Collar.Of(Cur.id) && say != null) return; say = Collar.Put(Cur.id, k, out bool love); heart = love ? 0 : 9; if (k > 0) Synth.Bell(love ? 2093 : 1760); Sfx.Play(love ? "meo" : "click", .6f); }
        public void Key(int n) { if (frames < 3) return; if (n == -1 || n == -2) Close(); else if (n >= 0 && n < 9) Wear((n + 1) % 9); }

        public void Draw(Ui u, float dt)
        {
            frames++; T += dt; heart += dt; g.home?.Idle(dt); if (frames > 1 && Inp.Down(K.Esc)) { Close(); return; }
            if (Inp.Down(K.Right) || Inp.Down(K.Down)) Pick((sel + 1) % own.Count); if (Inp.Down(K.Left) || Inp.Down(K.Up)) Pick((sel + own.Count - 1) % own.Count);
            var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click; int now = Collar.Of(Cur.id);
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, 24, 8, 592, 344); c.TextOutlined(u.F12, Lang.T("Hộp vòng cổ"), 38, 14, Pal.White, 0); c.TextOutlined(u.F10, string.Format(Lang.T("Đúng màu mèo thích: {0}/{1} con"), Collar.Liked, Cats.All.Length), 602, 16, Pal.WallYLight, 2);
            for (int i = 0; i < own.Count; i++)
            {
                var r = CatBox(i); bool hv = r.Contains(ms); if (click && hv && i != sel) { Pick(i); click = false; now = Collar.Of(Cur.id); }
                GridShop.Slot(c, r, hv || i == sel); TopView.Blit(c, Collar.Frames(own[i].id, Collar.Of(own[i].id))[Cats.SIT * Cats.NF + (i == sel ? (int)(T * 4) % Cats.NF : 0)], r.x + 29, r.yMax - 2, 2); if (Life.N("vcl:" + own[i].id) > 0) c.TextOutlined(u.F10, "★", r.xMax - 5, r.y + 2, Pal.WallY, 2);
            }
            // tám màu, ô cuối là gỡ ra
            for (int k = 0; k < 9; k++)
            {
                int col = (k + 1) % 9; var r = ColBox(k); bool hv = r.Contains(ms); GridShop.Slot(c, r, hv || col == now); TopView.Blit(c, Collar.Frames(Cur.id, col)[Cats.SIT * Cats.NF], r.x + 31, r.y + 53, 2);
                c.TextOutlined(u.F10, u.Fit(u.F10, col > 0 ? Collar.Name(col) : Cur.id == "sushi" ? Lang.T("vòng cũ") : Lang.T("không đeo"), 58), r.x + 31, r.y + 53, col == now ? Pal.WallY : Pal.White, 1); if (click && hv) { Wear(col); click = false; }
            }
            if (own.Count > 1)
            {
                GridShop.WoodBtn(c, Same, Same.Contains(ms)); c.TextOutlined(u.F10, now > 0 ? string.Format(Lang.T("Cả nhà đeo màu {0}"), Collar.Name(now)) : Lang.T("Cả nhà gỡ vòng"), Same.x + Same.width / 2, Same.y + 6, Pal.WallYLight, 1);
                if (click && Same.Contains(ms)) { foreach (var o in own) { Collar.Put(o.id, now, out _); } say = now > 0 ? string.Format(Lang.T("Cả nhà cùng màu {0}. Đứng thành hàng nhìn như một đội banh."), Collar.Name(now)) : Lang.T("Gỡ hết. Cả nhà ngồi gãi cổ một lượt."); Synth.Bell(1760); Sfx.Play("click"); click = false; }
            }
            GridShop.Slot(c, Big, false); TopView.Blit(c, Collar.Frames(Cur.id, now)[Cats.SIT * Cats.NF + (int)(T * 4) % Cats.NF], Big.x + 110, Big.yMax - 14, 4); if (heart < 2.2f) Toys.EmoAt(c, Toys.HEART, Big.x + 158, Big.y + 44, T);
            c.Fill(Say.x - 1, Say.y - 1, Say.width + 2, Say.height + 2, Pal.Outline); c.Fill(Say.x, Say.y, Say.width, Say.height, MarketUi.Paper); c.Text(u.F12, Cur.name, Say.x + 12, Say.y + 10, Pal.OrangeDark, 0);
            int y = Say.y + 32; foreach (var s in u.F10.Wrap(say ?? (Life.N("vcl:" + Cur.id) > 0 ? Lang.T("Biết nó ưng màu nào rồi. Đổi màu khác nó cũng chịu.") : Lang.T("Thử từng màu coi nó ưng cái nào.")), Say.width - 24)) { c.Text(u.F10, s, Say.x + 12, y, Pal.Outline, 0); y += 14; }
            // con đang chọn đi qua đi lại cho coi vòng lúc đi
            float w = Mathf.Repeat(T * 46, 760); bool back = w > 380; int px = 182 + (int)(back ? 760 - w : w); TopView.Shadow(c, px, 342, 9); TopView.Blit(c, Collar.Frames(Cur.id, now)[Cats.SIDE * Cats.NF + (int)(T * 9) % Cats.NF], px, 342, 2, !back);
        }
        // ---------- bài tự thử ----------
        public void TestSel(int i) => Pick(i); public void TestWear(int k) => Wear(k); public string TestSay => say; public int TestOwn => own.Count;
    }
}
