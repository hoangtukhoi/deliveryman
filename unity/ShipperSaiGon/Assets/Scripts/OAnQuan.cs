// Bản 2.1 đợt 2: ô ăn quan. Khách đang ngồi chơi trong phòng thì rủ được; có hũ sỏi (kỷ vật) thì chơi với mèo nhà mình.
// Luật: mỗi bên 5 ô, mỗi ô 5 viên sỏi, hai đầu là hai ô quan (quan tính 10 điểm, sỏi tính 1). Bốc một ô bên mình, rải mỗi ô một viên theo một chiều.
//   Rải hết mà ô kế có sỏi thì bốc lên đi tiếp; ô kế trống mà ô sau nó có sỏi thì ăn ô đó, cách một ô trống nữa lại có sỏi thì ăn tiếp; gặp ô quan hay hai ô trống liền là hết lượt.
//   Tới lượt mà bên mình trống trơn thì lấy 5 viên đã ăn rải ra (thiếu thì vay). Hai ô quan hết sạch là xong ván, sỏi còn lại bên nào về bên đó.
// Lưu trong Life: "oq_n" số ván chơi xong, "oq_w" số ván thắng, "oq_hi" điểm cao nhất, "oq:<khách>" số ván thắng người đó, "d:td:oq" hôm nay đã cộng thân.
// Hình: sỏi cắt từ LimeZu (art/src/make_oquan_v21.py); ô phấn, chữ vẽ bằng code.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    /// <summary>bàn cờ: ô 0..4 bên mình (trái qua phải), 5 quan phải, 6..10 bên kia (phải qua trái), 11 quan trái. Đi +1 là đi về bên phải của mình</summary>
    public class OQ
    {
        public const int QUAN = 10;
        public int[] d = new int[12]; public bool[] q = new bool[12]; public int[] pt = new int[2];
        public struct Ev { public int k, i, n; } // k: 0 bốc ô i được n viên, 1 rải một viên vô ô i, 2 ăn ô i được n điểm
        public OQ() { for (int i = 0; i < 12; i++) if (Big(i)) q[i] = true; else d[i] = 5; }
        public OQ Copy() { var o = new OQ(); Array.Copy(d, o.d, 12); Array.Copy(q, o.q, 12); Array.Copy(pt, o.pt, 2); return o; }
        public static bool Big(int i) => i == 5 || i == 11;
        public static int At(int side, int k) => side == 0 ? k : 10 - k; // ô thứ k tính từ trái
        public bool Empty(int i) => d[i] == 0 && !q[i];
        public bool Bare(int side) { for (int k = 0; k < 5; k++) if (d[At(side, k)] > 0) return false; return true; }
        public bool Over => Empty(5) && Empty(11);
        public int Sum { get { int n = pt[0] + pt[1]; for (int i = 0; i < 12; i++) n += d[i] + (q[i] ? QUAN : 0); return n; } }
        public void Fill(int side) { pt[side] -= 5; for (int k = 0; k < 5; k++) d[At(side, k)] = 1; }
        public void Finish() { for (int s = 0; s < 2; s++) for (int k = 0; k < 5; k++) { pt[s] += d[At(s, k)]; d[At(s, k)] = 0; } }
        /// <summary>đi một nước; trả về số điểm ăn được</summary>
        public int Move(int side, int i, int dir, List<Ev> ev = null)
        {
            int p = i, hand = d[i], got = 0, cap = 0; d[i] = 0; ev?.Add(new Ev { k = 0, i = i, n = hand });
            while (cap++ < 60)
            {
                while (hand > 0) { p = (p + dir + 12) % 12; d[p]++; hand--; ev?.Add(new Ev { k = 1, i = p }); }
                int n = (p + dir + 12) % 12; if (Big(n) || d[n] == 0) break;
                hand = d[n]; d[n] = 0; p = n; ev?.Add(new Ev { k = 0, i = n, n = hand });
            }
            while (true)
            {
                int a = (p + dir + 12) % 12, b = (a + dir + 12) % 12; if (!Empty(a) || Empty(b)) break;
                int v = d[b] + (q[b] ? QUAN : 0); d[b] = 0; q[b] = false; got += v; p = b; ev?.Add(new Ev { k = 2, i = b, n = v });
            }
            pt[side] += got; return got;
        }
        int Best(int side) { int m = 0; for (int k = 0; k < 5; k++) { int i = At(side, k); if (d[i] > 0) for (int dir = -1; dir < 2; dir += 2) m = Mathf.Max(m, Copy().Move(side, i, dir)); } return m; }
        /// <summary>máy tính nước: 0 đi theo hứng, 1 thấy ăn là ăn, 2 có ngó chừng nước trả đũa, -1 mèo khều đại</summary>
        public (int i, int dir) Think(int side, int lv, System.Random R)
        {
            var best = (-1, 1); double bv = -1e9;
            for (int k = 0; k < 5; k++) for (int dir = -1; dir < 2; dir += 2)
            {
                int i = At(side, k); if (d[i] == 0) continue; double v = 0;
                if (lv >= 0) { var s = Copy(); v = s.Move(side, i, dir) - s.Best(1 - side) * (lv == 0 ? 0 : lv == 1 ? .3 : .85); if (s.Over) { s.Finish(); v += s.pt[side] > s.pt[1 - side] ? 20 : -20; } }
                v += R.NextDouble() * (lv < 0 ? 1 : lv == 0 ? 7 : lv == 1 ? 2.5 : .8); if (v > bv) { bv = v; best = (i, dir); }
            }
            return best;
        }
    }

    public class OQuanScreen : IMinigame, IPadBook
    {
        const int S = 64, BX = 160, BY = 118; // góc trái trên của mười ô
        readonly Game g; readonly string who, name, face, cat; readonly int voice, lv; readonly System.Random R = new System.Random();
        OQ s = new OQ(), v = new OQ(); int turn, sel = 2, moves, frames, state, winner, first; bool armed, rules, paid; // state 0 mình chọn, 1 đang rải, 2 bên kia tính, 3 xong ván
        readonly List<OQ.Ev> ev = new List<OQ.Ev>(); int ei, hand; float et, T, think, sayT; Vector2 hp; string say, info; readonly List<(string s, Vector2 p, float t)> pop = new List<(string, Vector2, float)>();
        static readonly RectInt RuleBtn = new RectInt(262, 12, 100, 21), Again = new RectInt(424, 299, 126, 34); static readonly RectInt[] Dir = { new RectInt(158, 298, 194, 36), new RectInt(358, 298, 194, 36) };

        OQuanScreen(Game g, string who, string name, string face, string cat, int voice, int lv) { this.g = g; this.who = who; this.name = name; this.face = face; this.cat = cat; this.voice = voice; this.lv = lv; rules = Life.N("oq_n") == 0; Start(0); }
        // giọng: 0 người lớn nói với con, 1 Bé Na (chú, con), 2 bạn trẻ, 3 mèo (kể), 4 tay trái, 5 Tít (anh, em)
        static readonly string[] Old = { "nga", "sau", "ut", "rau", "coba", "leu", "batu", "nam", "noel" }, Sharp = { "sau", "batu", "leu", "thao", "lan" }, Easy = { "tit", "bena", "duy", "my" };
        public static bool Can(string guest) => guest != "tu"; // anh Tư cầm sỏi là sỏi rớt xuyên qua tay
        public static void Open(Game g, Guest t) { Sfx.Play("select"); g.ui.phoneOpen = false; g.ui.minigame = new OQuanScreen(g, t.key, t.name, t.face, null, Array.IndexOf(Old, t.key) >= 0 ? 0 : t.key == "bena" ? 1 : t.key == "tit" ? 5 : 2, Array.IndexOf(Sharp, t.key) >= 0 ? 2 : Array.IndexOf(Easy, t.key) >= 0 ? 0 : 1); }
        /// <summary>chơi với mèo nhà mình (hũ sỏi); không nuôi con nào thì tự chơi hai bên</summary>
        public static void OpenCat(Game g) { CatDef c = CatPet.Cur; if (c == null) c = Array.Find(Cats.All, Cats.Home); Sfx.Play("select"); g.ui.minigame = new OQuanScreen(g, "meo", c?.name ?? Lang.T("Tay trái"), c == null ? "shipper" : null, c?.id, c == null ? 4 : 3, c == null ? 0 : -1); }
        public static OQuanScreen TestNew(Game g, string key) { var t = Array.Find(Guests.All, x => x.key == key); Open(g, t); return (OQuanScreen)g.ui.minigame; }

        void Start(int f) { s = new OQ(); v = new OQ(); ev.Clear(); state = f == 0 ? 0 : 2; turn = first = f; think = 1.4f; armed = false; paid = false; moves = 0; pop.Clear(); Talk(0); info = null; }
        void Close() { Sfx.Play("click"); g.ui.minigame = null; g.home?.Refresh(); }
        static readonly Tr<string[][][]> _Say = new Tr<string[][][]>(() => new[]
        {
            new[] { new[] { Lang.T("Con đi trước đi."), Lang.T("Lâu rồi mới chơi lại, để coi còn nhớ không.") }, new[] { Lang.T("Ăn nè con."), Lang.T("Ô này ngon, cảm ơn con nghen.") }, new[] { Lang.T("Trời, sơ hở cái là hết trơn."), Lang.T("Con tính kỹ dữ ta.") },
                new[] { Lang.T("Thua rồi nghen con. Ván nữa hông?"), Lang.T("Hồi nhỏ thắng kẹo cả xóm nhờ trò này đó con.") }, new[] { Lang.T("Hết quan, tàn dân, thu quân, bán ruộng. Con thắng rồi đó."), Lang.T("Thua con rồi. Chơi khá đó.") }, new[] { Lang.T("Huề rồi con. Làm ván nữa cho biết.") } },
            new[] { new[] { Lang.T("Chú đi trước đi, con nhường."), Lang.T("Ở trường con chơi hoài á, chú coi chừng.") }, new[] { Lang.T("Ăn nè! Ăn nè!"), Lang.T("Ô này nhiều ghê, con hốt hết.") }, new[] { Lang.T("Ủa, sao chú ăn hết của con..."), Lang.T("Khoan, chú cho con đếm lại.") },
                new[] { Lang.T("Con thắng rồi! Chú thua con nít kìa."), Lang.T("Chơi nữa đi chú, con nhường cho.") }, new[] { Lang.T("Con thua có chút xíu à. Chơi lại đi chú."), Lang.T("Tại con buồn ngủ chớ bộ.") }, new[] { Lang.T("Huề hả chú? Vậy chơi lại.") } },
            new[] { new[] { Lang.T("Đi trước đi, nhường đó."), Lang.T("Hồi cấp một ngày nào cũng chơi trò này.") }, new[] { Lang.T("Ăn một ô ngon lành."), Lang.T("Đi vậy là dọn sẵn cho người ta ăn rồi.") }, new[] { Lang.T("Ủa, hồi nãy ô đó đâu có trống."), Lang.T("Khoan, cho tính lại cái.") },
                new[] { Lang.T("Thắng rồi nha. Ván nữa không?"), Lang.T("Lâu lắm mới thắng được ai đó.") }, new[] { Lang.T("Thua luôn. Tưởng dễ ăn."), Lang.T("Được, bữa khác chơi lại.") }, new[] { Lang.T("Huề. Vậy là chưa ai phục ai.") } },
            new[] { new[] { Lang.T("{0} ngồi xuống đối diện, ngó mấy viên sỏi."), Lang.T("{0} đưa chân đụng thử một viên.") }, new[] { Lang.T("{0} ăn được cả ô mà không hay."), Lang.T("{0} khều trúng ô ngon.") }, new[] { Lang.T("{0} ngó bạn hốt sỏi, vẫy đuôi một cái."), Lang.T("{0} giữ lại một viên dưới bụng. Bạn phải xin mới được.") },
                new[] { Lang.T("{0} thắng, mà bỏ đi kiếm chỗ ngủ rồi."), Lang.T("Thua con mèo rồi. Đừng kể với ai.") }, new[] { Lang.T("{0} thua, mà vẫn đòi pate như thường."), Lang.T("Thắng con mèo cũng là thắng.") }, new[] { Lang.T("Huề với con mèo.") } },
            new[] { new[] { Lang.T("Tay phải đấu với tay trái. Không bên nào được nhường."), Lang.T("Ngồi một mình, chia sỏi làm hai bên.") }, new[] { Lang.T("Tay trái ăn một ô ngon lành."), Lang.T("Tay trái bữa nay hên ghê.") }, new[] { Lang.T("Tay trái ngồi im, không cãi được."), Lang.T("Tay phải hốt sỏi, tay trái phụ bưng.") },
                new[] { Lang.T("Tay trái thắng. Tay phải đòi chơi lại."), Lang.T("Thua chính mình thì cũng đỡ quê.") }, new[] { Lang.T("Tay phải thắng. Bình thường cầm đũa nên khéo hơn."), Lang.T("Thắng rồi mà không có ai để khoe.") }, new[] { Lang.T("Huề. Hai tay bắt tay nhau.") } },
            new[] { new[] { Lang.T("Anh đi trước đi, em nhường."), Lang.T("Ở trường em chơi hoài á, anh coi chừng.") }, new[] { Lang.T("Ăn nè! Ăn nè!"), Lang.T("Ô này nhiều ghê, em hốt hết.") }, new[] { Lang.T("Ủa, sao anh ăn hết của em..."), Lang.T("Khoan, anh cho em đếm lại.") },
                new[] { Lang.T("Em thắng rồi! Anh thua em một ly trà sữa nha."), Lang.T("Chơi nữa đi anh, em nhường cho.") }, new[] { Lang.T("Em thua có chút xíu à. Chơi lại đi anh."), Lang.T("Tại em lo ngó cái kệ chớ bộ.") }, new[] { Lang.T("Huề hả anh? Vậy chơi lại.") } },
        });
        void Talk(int k) { var l = _Say.V[voice][k]; say = string.Format(l[R.Next(l.Length)], name); sayT = 6; }

        // ---------- nước đi ----------
        void Go(int i, int dir)
        {
            if (s.d[i] <= 0) return; ev.Clear(); ei = 0; et = 0; hand = 0; hp = Mid(i); s.Move(turn, i, dir, ev); state = 1; armed = false; moves++; info = null;
        }
        void Turn(int side)
        {
            turn = side; if (s.Over || moves > 70) { End(); return; }
            if (s.Bare(side)) { s.Fill(side); v.Fill(side); info = side == 0 ? Lang.T("Bên bạn hết sỏi, lấy 5 viên đã ăn rải ra.") : string.Format(Lang.T("{0} hết sỏi, phải lấy 5 viên rải ra."), name); Sfx.Play("pick", .5f); }
            state = side == 0 ? 0 : 2; think = cat != null ? 1.1f : .9f; if (side == 0 && s.d[OQ.At(0, sel)] == 0) for (int k = 0; k < 5; k++) if (s.d[k] > 0) { sel = k; break; }
        }
        void End()
        {
            s.Finish(); v = s.Copy(); state = 3; winner = s.pt[0] > s.pt[1] ? 0 : s.pt[0] < s.pt[1] ? 1 : 2; Talk(winner == 0 ? 4 : winner == 1 ? 3 : 5); sayT = 999; Sfx.Play(winner == 0 ? "win" : "pick", .7f); if (paid) return; paid = true;
            Life.Add("oq_n"); if (winner == 0) { Life.Add("oq_w"); Life.Add("oq:" + who); Needs.Buff("vui"); } if (s.pt[0] > Life.N("oq_hi")) Life.Set("oq_hi", s.pt[0]);
            if (!Life.Today("td:oq")) { Life.Mark("td:oq"); Life.Soul(g, 1); } var t = Array.Find(Guests.All, x => x.key == who); if (t != null) { Life.Add("gp:" + who); var fr = t.friend == null ? null : Array.Find(Friends.All, x => x.key == t.friend); if (fr != null) Friends.Add(g, fr, 1, true); } Market.Step(g);
        }
        void Step(float dt)
        {
            if (state == 2) { if ((think -= dt) <= 0) { var (i, dir) = s.Think(1, lv, R); if (i < 0) { Turn(0); return; } Go(i, dir); } return; }
            if (state != 1) return;
            if (Inp.MouseHeld || Inp.RawHeld(KeyCode.Space)) dt *= 3; et += dt;
            while (ei < ev.Count)
            {
                var e = ev[ei]; float len = e.k == 0 ? .3f : e.k == 1 ? .17f : .6f; hp = Vector2.Lerp(hp, Mid(e.i) + new Vector2(0, -14), Mathf.Min(1, dt * 16)); if (et < len) return; et -= len; ei++;
                if (e.k == 0) { hand += e.n; v.d[e.i] = 0; Sfx.Play("pick", .35f, 1.1f); }
                else if (e.k == 1) { hand--; v.d[e.i]++; Sfx.Play("click", .45f, 1.2f + R.Next(5) * .08f); }
                else { v.pt[turn] += e.n; v.d[e.i] = 0; v.q[e.i] = false; pop.Add(("+" + e.n, Mid(e.i), 0)); Sfx.Play("coin", .7f); if (e.n >= 7) Talk(turn == 1 ? 1 : 2); else if (turn == 0) info = string.Format(Lang.T("Ăn được {0} viên."), e.n); }
            }
            Turn(1 - turn);
        }

        // ---------- vẽ ----------
        static Img[] soi; static Img Soi(int k) { if (soi == null) { var im = Art.Img("props/soi21"); soi = new Img[5]; for (int i = 0; i < 5; i++) soi[i] = im.Sub(i * 12, 0, 12, 12); } return soi[k]; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => soi = null;
        static RectInt Cell(int i) => i < 5 ? new RectInt(BX + i * S, BY + S, S, S) : new RectInt(BX + (10 - i) * S, BY, S, S);
        static Vector2 Mid(int i) => i == 5 ? new Vector2(BX + 5 * S + 26, BY + S) : i == 11 ? new Vector2(BX - 26, BY + S) : new Vector2(Cell(i).x + S / 2, Cell(i).y + S / 2);
        // chỗ nằm của viên thứ n trong một ô: xoắn từ giữa ra, lệch chút cho tự nhiên
        static Vector2Int Lie(int i, int n) { float a = n * 2.4f + i, r = 6.6f * Mathf.Sqrt(n + .35f); int h = (i * 31 + n * 17) % 5 - 2; return new Vector2Int(Mathf.RoundToInt(Mathf.Cos(a) * r) + h, Mathf.RoundToInt(Mathf.Sin(a) * r * .82f) - h / 2); }
        static readonly Color32 Ground = new Color32(150, 126, 110, 255), Dark = new Color32(136, 113, 99, 255), Chalk = new Color32(250, 234, 208, 255);
        static void Stone(Canvas32 c, int k, int x, int y) { TopView.Blit(c, Soi(k), x, y + 7, 2); }
        void Pile(Canvas32 c, int i, int n) { var m = Mid(i); for (int k = Mathf.Min(n, 22) - 1; k >= 0; k--) { var l = Lie(i, k); int lim = OQ.Big(i) ? 24 : 22; Stone(c, (i * 7 + k * 5) % 4, (int)m.x + Mathf.Clamp(l.x, -lim, lim), (int)m.y + 4 + Mathf.Clamp(l.y, -lim, lim - 4)); } }

        public void Key(int n)
        {
            if (frames < 2) return; if (rules) { rules = false; return; } if (state == 3) { if (n == -1 || n == 0) Start(1 - first); return; }
            if (state != 0) return; if (n >= 0 && n < 5) { if (s.d[n] > 0) { sel = n; armed = true; Sfx.Play("click"); } } else if (n == -1 && s.d[sel] > 0) { armed = true; Sfx.Play("click"); }
        }
        public void Draw(Ui u, float dt)
        {
            frames++; T += dt; sayT -= dt; g.home?.Idle(dt); var c = u.c; var ms = Inp.Mouse2; bool click = frames > 2 && Inp.Click;
            if (frames > 1 && Inp.Down(K.Esc)) { if (rules && Life.N("oq_n") > 0) rules = false; else if (armed) armed = false; else { Close(); return; } }
            if (!rules) Step(Mathf.Min(dt, .1f)); if (rules && click) { rules = false; click = false; }
            int kd = Inp.Down(K.Right) ? 1 : Inp.Down(K.Left) ? -1 : 0; if (kd != 0 && state == 0 && !rules) { if (armed) Go(sel, kd); else { for (int k = 0; k < 5; k++) { sel = (sel + kd + 5) % 5; if (s.d[sel] > 0) break; } Sfx.Play("click"); } }
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 200)); GridShop.Wood(c, 24, 8, 592, 344); c.TextOutlined(u.F12, Lang.T("Ô ăn quan"), 38, 14, Pal.White, 0);
            GridShop.WoodBtn(c, RuleBtn, RuleBtn.Contains(ms)); c.TextOutlined(u.F10, Lang.T("Luật chơi"), RuleBtn.x + 50, RuleBtn.y + 5, Pal.WallYLight, 1); if (click && RuleBtn.Contains(ms)) { rules = true; click = false; Sfx.Play("click"); }
            c.TextOutlined(u.F10, string.Format(Lang.T("Thắng {0}/{1} ván"), Life.N("oq_w"), Life.N("oq_n")), 602, 16, Pal.WallYLight, 2);

            // bên kia: mặt, lời nói, điểm (mèo, tay trái thì là lời kể trên giấy, không phải bong bóng)
            if (face != null) Guests.Avatar(c, face, 38, 40); else { var r = new RectInt(38, 40, 46, 46); GridShop.Slot(c, r, false); if (cat != null) TopView.Blit(c, CatImg(), r.x + 24, r.yMax - 1, 2); }
            bool talk = who != "meo"; string line = rules ? null : say; c.Fill(92, 40, 350, 46, Pal.Outline); c.Fill(93, 41, 348, 44, talk ? Pal.White : MarketUi.Paper); if (talk) c.Text(u.F10, name, 100, 43, Pal.OrangeDark, 0); int ty = talk ? 56 : 48; foreach (var l in u.F10.Wrap(line ?? "", 334)) { c.Text(u.F10, l, 100, ty, Pal.Outline, 0); ty += 13; if (ty > 74) break; }
            Score(u, c, 1, 40); Score(u, c, 0, 258);

            // sân: nền xi măng, ô vẽ phấn
            c.Fill(34, 96, 572, 156, Pal.Outline); c.Fill(35, 97, 570, 154, Ground); for (int k = 0; k < 90; k++) c.Fill(36 + k * 149 % 564, 98 + k * 71 % 150, 4, 2, Dark);
            bool mine = state == 0 && !rules; int hov = -1; if (mine) for (int k = 0; k < 5; k++) if (Cell(k).Contains(ms) && s.d[k] > 0) hov = k;
            for (int k = 0; k < 5; k++) if (mine && (k == sel || k == hov) && s.d[k] > 0) { var r = Cell(k); c.Fill(r.x + 2, r.y + 2, S - 4, S - 4, k == sel && armed ? new Color32(196, 150, 92, 255) : new Color32(172, 142, 116, 255)); }
            for (int k = 0; k <= 5; k++) c.Fill(BX + k * S - 1, BY, 2, S * 2, Chalk); for (int k = 0; k < 3; k++) c.Fill(BX, BY + k * S - 1, 5 * S, 2, Chalk);
            for (int a = 0; a <= 180; a++) { float r = a * Mathf.Deg2Rad; int dx = Mathf.RoundToInt(Mathf.Sin(r) * 31) * 2, dy = Mathf.RoundToInt(Mathf.Cos(r) * 32) * 2; c.Fill(BX - dx - 1, BY + S + dy - 1, 2, 2, Chalk); c.Fill(BX + 5 * S + dx - 1, BY + S + dy - 1, 2, 2, Chalk); }
            for (int i = 0; i < 12; i++)
            {
                var m = Mid(i); Pile(c, i, v.d[i]); if (v.q[i]) TopView.Blit(c, Soi(4), (int)m.x, (int)m.y - 18, 2);
                int nx = i == 5 ? BX + 5 * S + 6 : i == 11 ? BX - 6 : Cell(i).xMax - 5, ny = OQ.Big(i) ? BY + S * 2 - 22 : Cell(i).yMax - 16; int val = v.d[i] + (v.q[i] ? OQ.QUAN : 0); if (val > 0) c.TextOutlined(u.F10, val.ToString(), nx, ny, OQ.Big(i) ? Pal.WallYLight : Pal.White, i == 5 ? 0 : 2);
            }
            if (state == 1 && hand > 0) { for (int k = Mathf.Min(hand, 8) - 1; k >= 0; k--) { var l = Lie(3, k); Stone(c, k % 4, (int)hp.x + l.x, (int)hp.y - 12 + l.y); } c.TextOutlined(u.F10, hand.ToString(), (int)hp.x, (int)hp.y - 42, Pal.WallYLight, 1); }
            for (int i = pop.Count - 1; i >= 0; i--) { var p = pop[i]; p.t += dt; pop[i] = p; if (p.t > 1.2f) { pop.RemoveAt(i); continue; } c.TextOutlined(u.F12, p.s, (int)p.p.x, (int)(p.p.y - 20 - p.t * 22), Pal.WallYLight, 1); }

            if (mine && click && state == 0) for (int k = 0; k < 5; k++) if (Cell(k).Contains(ms)) { if (s.d[k] > 0) { armed = !(armed && sel == k); sel = k; Sfx.Play("click"); } else Sfx.Play("click", .5f, .7f); }

            // khung dưới cùng: chọn hướng, kết quả, dòng nhắc
            c.Fill(150, 292, 410, 48, Pal.Outline); c.Fill(151, 293, 408, 46, MarketUi.Paper);
            if (mine && armed && state == 0)
            {
                for (int k = 0; k < 2; k++) { var r = Dir[k]; bool hv = r.Contains(ms); GridShop.WoodBtn(c, r, hv); c.TextOutlined(u.F12, k == 0 ? Lang.T("← Rải qua trái") : Lang.T("Rải qua phải →"), r.x + r.width / 2, r.y + 10, Pal.WallYLight, 1); if (click && hv) { Go(sel, k == 0 ? -1 : 1); break; } }
            }
            else if (state == 3)
            {
                c.Text(u.F12, winner == 0 ? Lang.T("Bạn thắng!") : winner == 1 ? string.Format(Lang.T("{0} thắng"), name) : Lang.T("Huề"), 162, 298, Pal.OrangeDark, 0); c.Text(u.F10, string.Format(Lang.T("{0} điểm với {1} điểm"), s.pt[0], s.pt[1]), 162, 318, Pal.Outline, 0);
                GridShop.WoodBtn(c, Again, Again.Contains(ms) || (int)(T * 2) % 2 == 0); c.TextOutlined(u.F10, Lang.T("Ván nữa"), Again.x + 63, Again.y + 11, Pal.White, 1); if (click && Again.Contains(ms)) { Sfx.Play("select"); Start(1 - first); }
            }
            else { string tip = info != null && state != 0 ? info : state == 0 ? (info != null ? info + " " : "") + Lang.T("Tới lượt bạn. Bấm một ô bên dưới rồi chọn hướng.") : state == 2 ? string.Format(cat != null ? Lang.T("{0} đang ngó mấy viên sỏi...") : Lang.T("{0} đang tính..."), name) : Lang.T("Nhấn giữ màn hình để rải nhanh hơn."); var ls = u.F10.Wrap(tip, 392); for (int i = 0; i < Mathf.Min(3, ls.Count); i++) c.Text(u.F10, ls[i], 160, 293 + (46 - Mathf.Min(3, ls.Count) * 14) / 2 + i * 14, Pal.Outline, 0); }
            if (cat == null) RoomCats.Row(c, 56, 40, 342, 2, T);
            if (rules) Rules(u, c);
        }
        Img CatImg() => Collar.Frames(cat, Collar.Of(cat))[Cats.SIT * Cats.NF + (int)(T * 4) % Cats.NF];
        void Score(Ui u, Canvas32 c, int side, int y)
        {
            int n = v.pt[side]; bool on = state < 3 && turn == side; c.TextOutlined(u.F10, side == 0 ? Lang.T("Bạn") : u.Fit(u.F10, name, 90), 452, y, on ? Pal.WallYLight : Pal.White, 0); c.TextOutlined(Art.F24, n.ToString(), 600, y - 2, on ? Pal.WallYLight : Pal.White, 2);
            for (int k = 0; k < Mathf.Min(16, Mathf.Max(0, n)); k++) if (side == 1) Stone(c, k * 5 % 4, 460 + k % 8 * 12, y + 22 + k / 8 * 9); else Stone(c, k * 5 % 4, 488 + k % 8 * 10, y + 6 + k / 8 * 9); // sỏi đã ăn, chất thành đống
        }
        void Rules(Ui u, Canvas32 c)
        {
            c.Fill(70, 40, 500, 250, Pal.Outline); c.Fill(71, 41, 498, 248, MarketUi.Paper); c.Text(u.F12, Lang.T("Luật chơi"), 320, 50, Pal.OrangeDark, 1); int y = 74;
            foreach (var t in new[] { Lang.T("Bấm một ô bên mình rồi chọn hướng. Sỏi được rải mỗi ô một viên."), Lang.T("Rải hết mà ô kế còn sỏi thì bốc lên đi tiếp."), Lang.T("Ô kế trống, ô sau nó có sỏi thì ăn hết ô đó. Nếu ô kế tiếp cũng trống mà ô sau nữa có sỏi thì ăn tiếp."), Lang.T("Gặp ô quan hoặc hai ô trống liền nhau thì hết lượt."), Lang.T("Hai ô quan ở hai đầu hết sạch là xong ván. Cục đá lớn tính 10 điểm, sỏi tính 1 điểm.") })
            { Stone(c, (y / 14) % 4, 92, y + 6); foreach (var l in u.F10.Wrap(t, 440)) { c.Text(u.F10, l, 108, y, Pal.Outline, 0); y += 14; } y += 8; }
            c.Text(u.F10, Pad.On ? Lang.T("Chạm để chơi") : Lang.T("Bấm để chơi"), 320, 268, Pal.TealDark, 1);
        }

        // ---------- bài tự thử ----------
        public int TestPop => pop.Count; public int TestState => state; public OQ TestS => s; public void TestRules(bool on) => rules = on; public void TestGo(int k, int dir) { sel = k; Go(k, dir); }
        public void TestStep(float t) { for (float x = 0; x < t; x += .05f) { T += .05f; Step(.05f); } } public void TestSel(int k) { sel = k; armed = true; } public bool TestSame { get { for (int i = 0; i < 12; i++) if (s.d[i] != v.d[i] || s.q[i] != v.q[i]) return false; return s.pt[0] == v.pt[0] && s.pt[1] == v.pt[1]; } }
        public void TestEnd(int a, int b) { s.pt[0] = a; s.pt[1] = b; for (int i = 0; i < 12; i++) { s.d[i] = 0; s.q[i] = false; } End(); }
    }
}
