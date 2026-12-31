// Sự cố mùa lễ (PLAN_1.3.md phần D), chỉ xuất hiện đúng mùa. Khung chung ở RoadShows.cs, người đóng cảnh (Actor) ở RoadShows2.cs:
//  - Trung Thu: đoàn múa lân chắn đường. Dừng coi một lát thì vui; bấm còi trúng nhịp trống 3 lần liền thì được lì xì;
//  - Halloween: đám nhóc hóa trang chặn xe đòi kẹo. Có kẹo thì cho, không thì bị dán sticker đầy thùng;
//  - Giáng Sinh: hội ông già Noel chạy xe ship, lâu lâu giành mất một đơn. Giao đủ đơn trước khi họ giành đủ thì có thưởng;
//  - Tết: gặp họ hàng ngoài đường, trả lời nhanh 3 câu hỏi kinh điển.
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shipper
{
    public partial class Incidents
    {
        // --- chỉnh ở đây ---
        public const int LION = 12, KIDS = 13, SANTA = 14, RELATIVE = 15; // LION + số mùa lễ
        public const float DRUM = .8f;             // nhịp trống
        const float ON_BEAT = .2f;                 // còi lệch nhịp trống dưới bấy nhiêu giây là trúng
        const int LION_HITS = 3, LION_GIFT = 60000;
        const int SANTA_STEAL = 5, SANTA_NEED = 2, SANTA_GIFT = 80000;
        const float SANTA_GAP = 19;

        class Lion { public SpriteRenderer sr; public Sprite[] f; public float x, y, hy, ph; public bool left; } // f: đứng, ngóc đầu, bước, rạp (art/src/make_lan_v22.py)
        readonly List<Lion> lions = new List<Lion>();
        class SantaBike { public float x, v = 88; public SpriteRenderer sr; }
        readonly List<SantaBike> santas = new List<SantaBike>();
        Sprite[] santaSpr;
        SpriteRenderer drumSr, diaSr; readonly Sprite[] diaF = new Sprite[4]; float diaX, diaY; // Ông Địa cầm quạt đi trước con lân
        float drumT; int drumN, hits3;
        int stolen, del0;
        bool done3;

        // mùa lễ: sự cố đầu ngày gần như luôn là trò của lễ; mùng Một chỉ gặp họ hàng
        void PlanSeason()
        {
            int f = Season.Now;
            if (f < 0 || f > Season.TET) return; // bảy lễ thêm ở bản giờ thật (Le.cs) không có sự cố riêng
            if (Season.NewYear) plan.Clear();
            if (plan.Count == 0) plan.Add((Random.Range(45f, 120f), RELATIVE));
            else if (Rnd < (Season.Main ? .9f : .35f)) plan[0] = (plan[0].at, LION + f);
            if (f == Season.XM && plan.Count == 1 && Rnd < .5f) plan.Add((Random.Range(215f, 300f), SANTA));
        }
        public void PlanFest(float at) { plan.Clear(); if (Season.Now >= 0 && Season.Now <= Season.TET) plan.Add((at, LION + Season.Now)); }

        bool StartShow3(int kind)
        {
            if (kind == LION && !Art.Has("fest/lion0") || !OpenShow(kind)) return false;
            s2Told = done3 = false; s2T = s2Cd = 0; hits3 = 0; drumT = 0; drumN = 0;
            if (kind == LION)
            {
                for (int i = 0; i < 2; i++)
                {
                    var l = new Lion { f = new Sprite[4], x = cx - 34 + i * 68, y = ry + 30 + i * 22, ph = i * 1.7f };
                    for (int k = 0; k < 4; k++) l.f[k] = Art.Spr("fest/lion" + (i == 0 ? "" : "-b") + k, Art.Bottom);
                    l.hy = l.y;
                    l.sr = Prop("Lion", l.f[0], l.x, l.y);
                    lions.Add(l);
                }
                drumSr = Prop("Drum", Art.Spr("fest/drum", Art.Bottom), cx + 6, ry - 4);
                AddActor("drum", cx + 6, ry - 9); AddActor("drum", cx - 22, ry - 5); AddActor("drum", cx + 34, ry - 5);
                AddActor("girl", cx - 76, ry - 4); AddActor("man", cx + 72, ry - 4);
                if (Art.Has("fest/ong-dia0"))
                {
                    for (int k = 0; k < 4; k++) diaF[k] = Art.Spr("fest/ong-dia" + k, Art.Bottom);
                    diaX = cx + 102; diaY = ry + 22; diaSr = Prop("OngDia", diaF[0], diaX, diaY);
                }
            }
            else if (kind == KIDS)
            {
                string[] k = { "masheet", "masheet2", "bena", "masheet" };
                for (int i = 0; i < 4; i++) AddActor(k[i], cx - 12 + i % 2 * 16, ry + 12 + i * 15);
            }
            else if (kind == SANTA)
            {
                stolen = 0; del0 = G.dayS.del; s2T = SANTA_GAP * .5f;
                santaSpr = Moto.Load("vehicles/moto/santa") ?? rivalSpr;
                for (int i = 0; i < 3; i++) santas.Add(new SantaBike { x = cx - 200 - i * 52, sr = Prop("Santa", santaSpr[0], cx, ry) });
            }
            else { AddActor("vendor", cx, ry + 2); AddActor("uncle", cx - 24, ry - 3); }
            return true;
        }

        void EndShow3() { lions.Clear(); santas.Clear(); drumSr = diaSr = null; }

        void UpdateShow3(float dt)
        {
            var P = G.P;
            s2Cd -= dt;
            float dist = Vector2.Distance(new Vector2(P.x, P.y), ShowPos);
            bool slow = Mathf.Abs(P.sp) < 12 && !P.Crashing;
            foreach (var a in actors) { a.t += dt; a.side = false; a.y = Mathf.MoveTowards(a.y, a.hy, 34 * dt); a.x = Mathf.MoveTowards(a.x, a.hx, 34 * dt); }
            if (show == LION) UpdateLion(dt, dist, slow);
            else if (show == KIDS) UpdateKids(dt, dist, slow);
            else if (show == SANTA) UpdateSanta(dt);
            else UpdateRelative(dt, dist, slow);
        }

        void Hit3(float x, float y, float hx, float hy, int rep, string say)
        {
            if (Push(x, y, hx, hy) < 30 || s2Cd > 0) return;
            s2Cd = 2.5f;
            Sfx.Play("crash", .4f); Rep(-rep);
            G.ui.Say(x, y - 34, say);
            G.ui.Toast(Lang.T("Đụng trúng người ta rồi, danh tiếng -") + rep);
        }

        // ---------- múa lân ----------
        void UpdateLion(float dt, float dist, bool slow)
        {
            var P = G.P;
            if ((drumT += dt) >= DRUM)
            {
                drumT -= DRUM; drumN++;
                float vol = Mathf.Clamp01(1 - dist / 420);
                if (vol > .03f) Sfx.Play("drum", vol * .9f, drumN % 4 == 0 ? 1.25f : 1);
            }
            foreach (var l in lions)
            {
                l.y = Mathf.MoveTowards(l.y, l.hy, 40 * dt);
                if (!done3) l.x = cx + (l == lions[0] ? -34 : 34) + Mathf.Sin(sT * .9f + l.ph) * 14;
                Hit3(l.x, l.y - 8, 26, 10, 2, Lang.T("Ê ê, trong này có người nha!"));
            }
            if (diaSr != null)
            {
                diaX = done3 ? diaX : cx + 102 + Mathf.Sin(sT * .7f) * 7; diaY = Mathf.MoveTowards(diaY, done3 ? ry - 2 : ry + 22, 40 * dt);
                Hit3(diaX, diaY - 5, 8, 6, 2, Lang.T("Ê ê, từ từ, bể cái bụng tui giờ!"));
            }
            if (dist < 190 && !s2Told) { s2Told = true; G.ui.Say(cx, ry - 34, Lang.T("Tùng tùng cắc tùng! Coi lân đi bà con!")); }
            if (done3) return;
            if (!slow || dist > 100) { s2T = Mathf.Max(0, s2T - dt); return; }
            if ((s2T += dt) < 5) return;
            Needs.Buff("vui"); Rep(2); Sfx.Play("win");
            G.ui.Float(P.x, P.y - 24, Lang.T("Vui quá!"), Pal.TealLight);
            G.ui.Toast(Lang.T("Coi múa lân một lát, thấy vui hẳn: vui vẻ, danh tiếng +2. Đoàn lân né đường cho đi."));
            LionOff();
        }

        void LionOff()
        {
            done3 = true;
            lions[0].hy = ry - 2; lions[1].hy = ry + RW + 22;
        }

        void HonkLion()
        {
            if (done3) return;
            float off = Mathf.Min(drumT, DRUM - drumT);
            if (off > ON_BEAT) { hits3 = 0; G.ui.Say(cx, ry - 34, Lang.T("Lạc nhịp rồi anh ơi, nghe trống nè: tùng... tùng...")); return; }
            hits3++;
            G.ui.Float(cx, ry - 20, hits3 + "/" + LION_HITS, Pal.WallYLight);
            if (hits3 < LION_HITS) { G.ui.Say(cx, ry - 34, hits3 == 1 ? Lang.T("Ủa, trúng nhịp kìa!") : Lang.T("Thêm một cái nữa!")); return; }
            Life.Pay(G, LION_GIFT); Season.AddTickets(1); Needs.Buff("vui"); Rep(3); Sfx.Play("win");
            G.ui.Say(cx, ry - 34, Lang.T("Bấm còi trúng nhịp quá! Lì xì cho anh shipper!"));
            G.ui.Toast(Lang.T("Bấm còi trúng nhịp trống 3 lần: lì xì ") + Data.K(LION_GIFT) + Lang.T(", 1 vé hội chợ, danh tiếng +3"));
            LionOff();
        }

        // ---------- đám nhóc đòi kẹo ----------
        void UpdateKids(float dt, float dist, bool slow)
        {
            foreach (var a in actors) Hit3(a.x, a.y - 3, 4, 4, 5, Lang.T("Á! Chú ơi, chú đụng ma kìa!"));
            if (dist < 200 && !s2Told) { s2Told = true; G.ui.Say(cx, ry - 8, Lang.T("Cho kẹo hay bị ghẹo! Đứng lại, đứng lại!")); Sfx.Play("toast"); }
            if (done3) return;
            if (!slow || dist > 62) { s2T = 0; return; }
            if ((s2T += dt) < .5f || G.ui.modal != null || G.ui.minigame != null) return;
            done3 = true;
            int k = Bag.Find("keo");
            string t = Lang.T("Cho kẹo hay bị ghẹo"), who = Lang.T("Đám nhóc"), face = "be-na";
            void Off() { foreach (var a in actors) a.hy = a.i % 2 == 0 ? ry - 4 : ry + RW + 10; }
            var opts = new List<(string, Action)>();
            if (Bag.n[k] > 0) opts.Add((Lang.T("Cho kẹo"), () =>
            {
                Bag.n[k]--; Life.Soul(G, 3); Season.AddTickets(2); Needs.Buff("vui"); Sfx.Play("win"); Off();
                Life.Say(G, t, face, who, Lang.T("Kẹo thiệt kìa! Chú tốt bụng quá! Tụi con cho chú hai vé hội chợ, mẹ phát dư."));
            }));
            opts.Add((Lang.T("Đưa tiền mua kẹo") + " (20k)", () =>
            {
                if (!Life.Spend(G, 20000)) { Sticker(); Off(); return; }
                Life.Soul(G, 2); Season.AddTickets(1); Off();
                Life.Say(G, t, face, who, Lang.T("Hai chục lận! Chia bốn là... là... thôi, ra hỏi chú Bảy. Cho chú một vé nè."));
            }));
            opts.Add((Lang.T("Chú hết kẹo rồi, cho chú qua"), () =>
            {
                Sticker(); Off();
                Life.Say(G, t, face, who, Lang.T("Hết kẹo hả? Vậy là bị ghẹo! Dán, dán, dán! Xong, thùng hàng chú giờ có mười bảy con ma."));
            }));
            Life.Ask(G, t, face, new[] { (who, Lang.T("Không kẹo là không qua! Tụi con có ma, có phù thủy, có... Tí, con là con gì vậy Tí?")) }, opts.ToArray());
        }
        static void Sticker() { Life.Mark("sticker"); Sfx.Play("cluck", .5f, 1.5f); G.ui.Toast(Lang.T("Thùng hàng bị dán đầy sticker con ma. Khách sau thấy chắc mắc cười lắm.")); }

        // ---------- hội Noel giành đơn ----------
        void UpdateSanta(float dt)
        {
            for (int i = 0; i < santas.Count; i++)
            {
                var s = santas[i];
                if (Clear(s.x, SantaY(i), i)) s.v = Mathf.MoveTowards(s.v, done3 ? 130 : 88, 160 * dt); else s.v = Mathf.MoveTowards(s.v, 0, 320 * dt);
                s.x += s.v * dt;
                if (!done3 && s.x > World.WPX + 60) s.x = -60 - (s.x - World.WPX - 60);
            }
            if (done3) { if ((s2T += dt) > 7) sT = Mathf.Max(sT, SHOW_LIFE + 1); return; }
            if (!s2Told)
            {
                s2Told = true; Sfx.Play("horn", .8f, 1.3f);
                G.ui.Toast(Lang.T("Hội shipper mặc đồ ông già Noel đang giành đơn! Giao xong ") + SANTA_NEED + Lang.T(" đơn trước khi họ giành đủ ") + SANTA_STEAL + Lang.T(" đơn."));
            }
            int mine = G.dayS.del - del0;
            if (mine >= SANTA_NEED)
            {
                done3 = true; s2T = 0;
                Life.Pay(G, SANTA_GIFT); Season.AddTickets(3); Rep(3); Sfx.Play("win");
                G.ui.Say(() => santas.Count > 0 ? new Vector2(santas[0].x, SantaY(0) - 36) : ShowPos, Lang.T("Thua rồi anh em ơi! Tuần lộc còn chạy không lại tụi nó!"));
                G.ui.Toast(Lang.T("Thắng hội Noel: +") + Data.K(SANTA_GIFT) + Lang.T(", 3 vé hội chợ, danh tiếng +3"));
                return;
            }
            if (G.orders.offers.Count == 0 || (s2T += dt) < SANTA_GAP) return;
            var o = G.orders.offers.Find(x => x.story == null);
            if (o == null) return;
            s2T = 0; stolen++;
            G.orders.offers.Remove(o);
            Sfx.Play("lose", .5f, 1.3f);
            G.ui.Toast(Lang.T("Hô hô hô! Hội Noel giành mất đơn ") + o.Label + " (" + stolen + "/" + SANTA_STEAL + ")");
            if (stolen < SANTA_STEAL) return;
            done3 = true; s2T = 0;
            G.ui.Toast(Lang.T("Hội Noel giành đủ đơn rồi, hú còi đi mất. Thua keo này bày keo khác."));
        }
        float SantaY(int i) => ry + 48 + (i % 2) * 8 - 4; // làn bên phải, chiều chạy sang đông (Traffic.cs)
        // phía trước có xe, có người chơi hay có bạn cùng hội thì giảm ga, khỏi chạy xuyên qua nhau
        bool Clear(float x, float y, int me)
        {
            bool In(float ox, float oy, float hx, float hy) => ox + hx > x + 8 && ox - hx < x + 34 && Mathf.Abs(oy - y) < hy + 7;
            foreach (var o in G.traffic.list) { bool hz = o.dir % 2 == 0; var p = o.Pos; if (In(p.x, p.y, (hz ? o.L : o.Wd) / 2, (hz ? o.Wd : o.L) / 2)) return false; }
            if (G.P != null && !G.P.Crashing && In(G.P.x, G.P.y, 12, 6)) return false;
            for (int i = 0; i < me; i++) if (In(santas[i].x, SantaY(i), 14, 12)) return false;
            return true;
        }
        public string SantaLine => show == SANTA && !done3 ? Lang.T("Hội Noel giành ") + stolen + "/" + SANTA_STEAL + Lang.T(" · mình giao ") + (G.dayS.del - del0) + "/" + SANTA_NEED : null;

        // ---------- họ hàng ngày Tết ----------
        void UpdateRelative(float dt, float dist, bool slow)
        {
            foreach (var a in actors) Hit3(a.x, a.y - 3, 4, 4, 3, Lang.T("Trời đất, Tết nhứt mà chạy xe kiểu đó!"));
            if (dist < 200 && !s2Told) { s2Told = true; G.ui.Say(cx, ry - 28, Lang.T("Ê, phải thằng nhỏ nhà mình không? Lại đây cô hỏi coi!")); }
            if (done3) return;
            if (!slow || Mathf.Abs(G.P.x - cx) > 54 || !InRow(26)) { s2T = 0; return; }
            if ((s2T += dt) < .6f || G.ui.modal != null || G.ui.minigame != null) return;
            done3 = true;
            G.ui.minigame = new Interrogate(n =>
            {
                G.ui.minigame = null;
                int v = 20000 + 30000 * n;
                Life.Pay(G, v);
                if (n == 3) { Needs.Buff("vui"); Season.AddTickets(2); }
                Life.Say(G, Lang.T("Họ hàng ngày Tết"), "khach-nu", Lang.T("Cô Út họ"), n == 3 ? Lang.T("Trả lời hay quá, cô hết biết hỏi gì luôn. Lì xì nè, sang năm cô nghĩ câu khác khó hơn.") : n >= 1 ? Lang.T("Thôi cũng được. Lì xì lấy hên. Lo kiếm vợ kiếm chồng đi, cô hỏi vậy chứ cô thương.") : Lang.T("Ấp a ấp úng. Thôi cầm bao lì xì đi, về nghĩ kỹ đi, mùng Hai cô hỏi lại."));
            });
        }

        void HonkShow3()
        {
            if (show == LION) HonkLion();
            else if (show == KIDS && !done3) G.ui.Say(cx, ry - 8, Lang.T("Bóp còi không thay cho kẹo được đâu!"));
            else if (show == RELATIVE && !done3) G.ui.Say(cx, ry - 28, Lang.T("Bóp còi với cô hả? Xuống xe!"));
        }

        void SyncShow3()
        {
            foreach (var a in actors)
            {
                bool walk = Mathf.Abs(a.y - a.hy) > 1;
                float beat = show == LION ? Mathf.Abs(Mathf.Sin(drumT / DRUM * Mathf.PI)) : 0;
                int b = (int)(a.t * (walk ? 8 : 4));
                a.sr.sprite = a.look.down[walk || show == KIDS ? b % a.look.down.Length : a.i == 0 && show == LION ? (drumT < .14f ? 0 : 1) : b % 6 == 0 ? 0 : 1];
                a.sr.transform.localPosition = Art.W(a.x, a.y - (show == KIDS && !walk ? (b + a.i) % 2 * 2 : beat > .8f ? 1 : 0));
                a.sr.sortingOrder = Art.Sort(a.y);
            }
            foreach (var l in lions)
            {
                // múa theo trống: hai nhịp đi, một nhịp rạp xuống, một nhịp ngóc đầu nhảy lên; con kia trễ hai nhịp
                int n = (drumN + (l == lions[0] ? 0 : 2)) % 4; float u = drumT / DRUM;
                bool mv = done3 ? Mathf.Abs(l.y - l.hy) > 1 : n < 2;
                l.sr.sprite = l.f[mv ? (int)(done3 ? sT * 5 : u * 4) % 2 * 2 : done3 ? 0 : n == 2 ? 3 : 1];
                if (mv && !done3) l.left = Mathf.Cos(sT * .9f + l.ph) < 0;
                l.sr.flipX = l.left;
                float hop = done3 || n == 2 ? 0 : n == 3 ? Mathf.Sin(u * Mathf.PI) * 8 : Mathf.Abs(Mathf.Sin(u * 2 * Mathf.PI)) * 2;
                l.sr.transform.localPosition = Art.W(l.x, l.y - hop);
                l.sr.sortingOrder = Art.Sort(l.y);
            }
            if (drumSr != null) drumSr.sortingOrder = Art.Sort(ry - 4) + 1;
            if (diaSr != null)
            {
                diaSr.sprite = diaF[(int)(sT / DRUM * 2) % 4]; diaSr.sortingOrder = Art.Sort(diaY);
                diaSr.transform.localPosition = Art.W(diaX, diaY - (done3 ? 0 : Mathf.Abs(Mathf.Sin(drumT / DRUM * Mathf.PI * 2)) * 2));
            }
            for (int i = 0; i < santas.Count; i++)
            {
                var s = santas[i];
                float y = SantaY(i);
                Moto.Show(s.sr, santaSpr, 0);
                s.sr.transform.localPosition = Art.W(s.x, y - ((int)(sT * 9 + i) % 2));
                s.sr.sortingOrder = Art.Sort(y);
            }
        }

        void Labels3(Ui u, bool close)
        {
            var P = G.P;
            if (show == LION)
            {
                u.Mark(cx, ry - 52, Lang.T("Đoàn múa lân"), Pal.WallYLight);
                if (drumT < .16f) u.Mark(cx + 6, ry - 38, Lang.T("TÙNG!"), Pal.OrangeLight);
                if (close && !done3) u.Mark(cx, ry + RW + 24, G.P.NoBike ? Lang.T("Đứng coi một lát") : Lang.T("Dừng coi một lát · hoặc bấm H đúng nhịp trống 3 lần"), Pal.White);
                if (s2T > 0 && !done3) u.RingAt(P.x, P.y - 28, s2T / 5);
            }
            else if (show == KIDS)
            {
                if (close && !done3) u.Mark(cx, ry + RW + 24, Lang.T("Dừng lại nói chuyện với tụi nhỏ"), Pal.White);
            }
            else if (show == SANTA) { if (santas.Count > 0) u.Mark(santas[0].x, SantaY(0) - 42, Lang.T("Hội Noel"), Pal.RedLight); }
            else
            {
                u.Mark(cx, ry - 42, Lang.T("Họ hàng"), Pal.WallYLight);
                if (close && !done3) u.Mark(cx, ry + 40, Lang.T("Dừng lại chào một tiếng"), Pal.White);
            }
        }
    }

    // Họ hàng hỏi dồn: 3 câu, mỗi câu 3 cách trả lời, có giờ. Trả lời khéo thì được lì xì nhiều.
    public class Interrogate : IMinigame
    {
        const float TIME = 7;
        class Q { public string ask; public string[] a; public string[] back; } // câu đầu tiên trong a là câu khéo
        static Q[] Pool => _Pool.V;
        static readonly Tr<Q[]> _Pool = new Tr<Q[]>(() => new Q[]
        {
            new Q { ask = Lang.T("Lương tháng nhiêu rồi con?"), a = new[] { Lang.T("Dạ, đủ tiền lì xì cho con cô"), Lang.T("Dạ... cỡ đó đó cô"), Lang.T("Dạ hai trăm triệu") }, back = new[] { Lang.T("Trời, biết điều dữ! Tí, ra khoanh tay coi con!"), Lang.T("Cỡ đó là cỡ nào? Cô lấy máy tính ra nè."), Lang.T("Hai trăm triệu? Vậy cho cô mượn một trăm.") } },
            new Q { ask = Lang.T("Chừng nào cưới?"), a = new[] { Lang.T("Dạ chừng nào cô lì xì bằng vàng"), Lang.T("Dạ... mùa thu"), Lang.T("Dạ con cưới công việc trước rồi") }, back = new[] { Lang.T("Vàng hả? Thôi, cưới trễ trễ cũng được con."), Lang.T("Mùa thu năm nào? Sài Gòn làm gì có mùa thu!"), Lang.T("Công việc biết gọi cô là cô không?") } },
            new Q { ask = Lang.T("Sao dạo này đen dữ vậy?"), a = new[] { Lang.T("Dạ nắng Sài Gòn mê con quá mà"), Lang.T("Dạ tại cô đeo kiếng mát"), Lang.T("Dạ đâu có đen") }, back = new[] { Lang.T("Nói chuyện dễ thương ghê, đen mà có duyên."), Lang.T("Cô đeo kiếng lão nghe con!"), Lang.T("Đứng kế cái nồi thử coi ai đen hơn.") } },
            new Q { ask = Lang.T("Thằng Tèo nhà cô Ba mua nhà rồi đó, con thì sao?"), a = new[] { Lang.T("Dạ con giao cơm tới nhà đó hoài, đẹp lắm cô"), Lang.T("Dạ nó mua hay ba má nó mua?"), Lang.T("Dạ con mua... xăng") }, back = new[] { Lang.T("Ờ ha! Vậy ngày nào con cũng có cớ ghé nhà đẹp rồi."), Lang.T("Suỵt! Má nó đứng sau lưng con kìa."), Lang.T("Xăng giờ cũng mắc gần bằng tiền nhà, thôi cũng được.") } },
            new Q { ask = Lang.T("Chạy ship hoài vậy, tính khi nào kiếm việc đàng hoàng?"), a = new[] { Lang.T("Dạ không có con thì ai đem trà sữa cho cô"), Lang.T("Dạ việc này không đàng hoàng hả cô?"), Lang.T("Dạ mai con nghỉ") }, back = new[] { Lang.T("Ờ, nói mới nhớ, ly hôm bữa ngon đó. Thôi chạy tiếp đi con."), Lang.T("Ủa, cô lỡ miệng. Thôi ăn miếng mứt đi."), Lang.T("Nghỉ thiệt hả? Vậy ai giao bánh cho cô?") } },
            new Q { ask = Lang.T("Ăn thêm khoanh bánh tét nữa đi con, có một khoanh à!"), a = new[] { Lang.T("Dạ con xin gói về, để dành ăn rồi nhớ cô"), Lang.T("Dạ con ăn khoanh thứ chín rồi"), Lang.T("Dạ con đang giảm cân") }, back = new[] { Lang.T("Đó, biết quý đồ ăn. Cô gói cho hai đòn luôn."), Lang.T("Chín là số đẹp, mười cho tròn!"), Lang.T("Tết mà giảm cân? Ai dạy vậy?") } },
        });

        readonly Action<int> done;
        readonly List<Q> qs = new List<Q>();
        readonly List<int[]> order = new List<int[]>();
        readonly List<RectInt> rects = new List<RectInt>();
        int i, good, sel, answered = -1;
        float t = TIME, frames;

        public Interrogate(Action<int> done)
        {
            this.done = done;
            var l = new List<Q>(Pool);
            for (int k = 0; k < 3; k++) { int j = Random.Range(0, l.Count); qs.Add(l[j]); l.RemoveAt(j); var o = new[] { 0, 1, 2 }; for (int x = 2; x > 0; x--) { int y = Random.Range(0, x + 1); (o[x], o[y]) = (o[y], o[x]); } order.Add(o); }
        }

        public void Key(int n)
        {
            if (frames < .3f) return;
            if (answered >= 0) { if (n == -1 || n == -2 || n >= 0) Next(); return; }
            if (n == -1 || n == -2) n = sel;
            if (n >= 0 && n < 3) Answer(order[i][n]);
        }
        void Answer(int a)
        {
            answered = a; frames = 0;
            if (a == 0) { good++; Sfx.Play("coin"); } else Sfx.Play("lose", .5f, 1.2f);
        }
        void Next() { i++; answered = -1; t = TIME; sel = 0; frames = 0; if (i >= 3) { i = 2; done(good); } }

        public void Draw(Ui u, float dt)
        {
            var c = u.c;
            frames += dt;
            if (answered < 0 && frames > .3f)
            {
                if (Inp.Down(K.Up)) { sel = (sel + 2) % 3; Sfx.Play("click"); }
                if (Inp.Down(K.Down)) { sel = (sel + 1) % 3; Sfx.Play("click"); }
                if ((t -= dt) <= 0) { answered = 3; frames = 0; Sfx.Play("lose", .5f); }
            }
            c.Fill(0, 0, Ui.SW, Ui.SH, Pal.A(Pal.Outline, 170));
            GridShop.Wood(c, 90, 44, 460, 272);
            c.TextOutlined(u.F12, Lang.T("Họ hàng hỏi thăm") + " · " + (i + 1) + "/3", 108, 52, Pal.White, 0);
            for (int k = 0; k < 3; k++) { c.Fill(508 + k * 10 - 12, 57, 8, 8, Pal.Outline); c.Fill(508 + k * 10 - 11, 58, 6, 6, k < good ? Pal.WallYLight : Pal.Asphalt); }
            Ui.Pill(c, 108, 72, 424, 10, answered >= 0 ? 0 : t / TIME, t < 2.5f ? Pal.RedLight : Pal.Teal);
            GridShop.Slot(c, new RectInt(106, 90, 92, 92), false);
            var im = Art.Img("people/portraits/portrait-co-ut" + (answered > 0 ? "-sad" : ""));
            c.Blit(im, 152 - im.w / 2, 178 - im.h);
            // lời cô: khung trắng của NPC
            var q = qs[i];
            string say = answered < 0 ? q.ask : answered == 3 ? Lang.T("Im re vậy? Cô coi như con chưa có gì hết nghen.") : q.back[answered];
            var lines = Art.F13.Wrap(say, 292);
            c.Fill(212, 96, 320, 70, Pal.Outline); c.Fill(214, 98, 316, 66, Pal.White); c.Fill(206, 128, 8, 6, Pal.Outline); c.Fill(208, 129, 6, 4, Pal.White);
            for (int k = 0; k < lines.Count; k++) c.Text(Art.F13, lines[k], 226, 106 + k * 19, Pal.Outline);
            rects.Clear();
            if (answered < 0)
                for (int k = 0; k < 3; k++)
                {
                    var r = new RectInt(106, 196 + k * 32, 428, 26);
                    rects.Add(r);
                    if (Inp.Over(r) && Inp.Click) { Answer(order[i][k]); return; }
                    GridShop.WoodBtn(c, r, k == sel || Inp.Over(r));
                    c.TextOutlined(u.F10, (k + 1) + ". " + q.a[order[i][k]], r.x + 14, r.y + 6, k == sel ? Pal.WallYLight : Pal.White, 0);
                }
            else
            {
                c.TextOutlined(u.F12, answered == 0 ? Lang.T("Trả lời khéo!") : Lang.T("Trời, hớ rồi!"), 320, 212, answered == 0 ? Pal.WallYLight : Pal.RedLight);
                var r = new RectInt(250, 260, 140, 24);
                GridShop.WoodBtn(c, r, Inp.Over(r));
                c.TextOutlined(u.F10, Lang.T("Tiếp tục (Enter)"), 320, 265, Pal.White);
                if (frames > .3f && Inp.ClickIn(r)) Next();
            }
        }
    }
}
