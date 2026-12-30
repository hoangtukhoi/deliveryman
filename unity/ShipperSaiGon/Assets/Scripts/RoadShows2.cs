// Ba cảnh đường phố bản 1.2, nhại trend mạng (nhân vật hư cấu). Khung chung (mở, dọn, đoạn đường) ở RoadShows.cs:
//  - Đàn anh Sáu Ký: cả đoàn áo đen tập dưỡng sinh giữa đường. Bấm còi một cái nhẹ là họ cúi chào rồi dạt ra; đứng tập chung thì được khen;
//  - Loa kẹo kéo: dừng lại hát một bài, mua kẹo, hoặc xin vặn nhỏ loa;
//  - Người chạy quảng cáo: vừa chạy vừa rao hàng. Chạy xe chậm song song để quay giùm thì có quà.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public partial class Incidents
    {
        class Actor { public float x, y, hx, hy, t; public int i, face = 1; public bool side; public PedLook look; public SpriteRenderer sr; }
        readonly List<Actor> actors = new List<Actor>();
        bool s2Done, s2Told;      // đã nhận kết quả; đã rao một câu
        float s2T, s2Beat, s2Cd;  // đếm thời gian tham gia; nhịp nhạc; nghỉ giữa hai lần đụng
        int s2Honk;

        Actor AddActor(string kind, float x, float y)
        {
            var a = new Actor { x = x, y = y, hx = x, hy = y, i = actors.Count, t = actors.Count * .17f, look = PedLook.Load(kind) };
            a.sr = Prop("Actor", a.look.down[0], x, y);
            actors.Add(a);
            return a;
        }

        bool StartShow2(int kind)
        {
            if (kind == CONVOY && !Art.Has("anim/ped-boss-walk/sheet") || kind == KEOLOA && !Art.Has("props/loa-keo")) return false;
            if (!OpenShow(kind)) return false;
            s2Done = s2Told = false; s2T = s2Beat = s2Cd = 0; s2Honk = 0;
            if (kind == CONVOY)
                for (int i = 0; i < 8; i++) AddActor("boss", cx - 27 + i % 4 * 18, ry + 14 + i / 4 * 30 + i % 2 * 5);
            else if (kind == KEOLOA)
            {
                Prop("Speaker", Art.Spr("props/loa-keo", Art.Bottom), cx - 14, ry + 2);
                AddActor("vendor", cx + 4, ry + 3); AddActor("girl", cx + 26, ry + 6); AddActor("uncle", cx - 36, ry + 5);
            }
            else AddActor("man", cx - 100, ry + 18);
            return true;
        }

        void EndShow2() => actors.Clear();

        void UpdateShow2(float dt)
        {
            var P = G.P;
            s2Cd -= dt;
            float dist = Vector2.Distance(new Vector2(P.x, P.y), ShowPos);
            if (show != RUNNER && (s2Beat -= dt) <= 0 && !(show == CONVOY && s2Honk > 0))
            {
                s2Beat = Sfx.BEAT_LEN;
                float vol = Mathf.Clamp01(1 - dist / 380);
                if (vol > .03f) Sfx.Play("beat", vol * .6f, show == CONVOY ? .8f : 1.1f);
            }
            foreach (var a in actors)
            {
                a.t += dt;
                if (show == RUNNER)
                {
                    a.side = true;
                    a.x += a.face * 46 * dt;
                    if (Mathf.Abs(a.x - cx) > 118) a.face = a.x > cx ? -1 : 1;
                }
                else { float oy = a.y; a.y = Mathf.MoveTowards(a.y, a.hy, 30 * dt); a.side = false; if (Mathf.Abs(a.y - oy) > .01f) a.t += dt; }
                float f = Push(a.x, a.y - 3, 4, 4);
                if (f < 30 || s2Cd > 0) continue;
                s2Cd = 2.5f;
                Sfx.Play("crash", .4f);
                Rep(-2);
                var aa = a;
                G.ui.Say(() => new Vector2(aa.x, aa.y - 32), show == CONVOY ? Lang.T("Không sao, tụi anh tập dưỡng sinh nên dai sức lắm.") : show == KEOLOA ? Lang.T("Chạy xe kiểu gì vậy trời?") : Lang.T("Á! Đang quay clip mà!"));
                G.ui.Toast(Lang.T("Đụng trúng người ta rồi, danh tiếng -2"));
            }
            if (s2Done) return;
            bool slow = Mathf.Abs(P.sp) < 12 && !P.Crashing;
            if (show == CONVOY)
            {
                if (dist < 170 && !s2Told) { s2Told = true; G.ui.Say(cx, ry - 18, Lang.T("Một hai, một hai! Giữ sức nha anh em!")); }
                if (s2Honk > 0 || !slow || dist > 85) { s2T = 0; return; }
                if ((s2T += dt) < 4) return; // đứng tập chung
                s2Done = true; s2Honk = 1; Aside();
                Rep(4); Needs.Heal(3);
                Sfx.Play("win");
                G.ui.Float(P.x, P.y - 24, Lang.T("Danh tiếng +4"), Pal.TealLight);
                G.ui.Say(cx, ry - 18, Lang.T("Chú em được đó! Né đường cho chú em đi!"));
                G.ui.Toast(Lang.T("Tập dưỡng sinh với đoàn anh Sáu Ký: danh tiếng +4, +3 sức khỏe"));
            }
            else if (show == KEOLOA)
            {
                if (dist < 190 && !s2Told) { s2Told = true; G.ui.Say(cx + 4, ry - 28, Lang.T("Kẹo kéo đây! Hát hay thì ăn, hát dở cũng ăn cho vui!")); }
                if (!slow || Mathf.Abs(P.x - cx) > 46 || P.y > ry + 44 || !InRow(26)) { s2T = 0; return; }
                if ((s2T += dt) < .7f || G.ui.modal != null || G.ui.minigame != null) return;
                s2Done = true;
                Sing();
            }
            else
            {
                var a = actors[0];
                if (dist < 190 && !s2Told) { s2Told = true; G.ui.Say(() => new Vector2(a.x, a.y - 32), Lang.T("Mua đi bà con! Em vừa chạy vừa bán, không mua thì em chạy tiếp!")); }
                bool along = Vector2.Distance(new Vector2(a.x, a.y), new Vector2(P.x, P.y)) < 52 && Mathf.Abs(P.sp) < 75 && s2Cd <= 0;
                s2T = along ? s2T + dt : Mathf.Max(0, s2T - dt * 1.5f);
                if (s2T < 4) return;
                s2Done = true;
                int bi = Bag.Find("poncho");
                bool gift = Bag.Put(G, bi, 1) == null;
                G.money += 40000; G.dayS.bonus += 40000; Rep(3);
                Sfx.Play("win");
                G.ui.Float(P.x, P.y - 24, "+40k", Pal.WallY);
                G.ui.Say(() => new Vector2(a.x, a.y - 32), Lang.T("Góc quay đẹp quá anh ơi! Đăng cái này lên là nổ đơn liền!"));
                G.ui.Toast(Lang.T("Quay giùm clip chạy quảng cáo: +40k, danh tiếng +3") + (gift ? Lang.T(", tặng 1 áo mưa giấy") : ""));
            }
        }

        void Aside() { foreach (var a in actors) a.hy = a.i < 4 ? ry - 4 - a.i % 2 * 3 : ry + RW + 10 + a.i % 2 * 3; }

        void HonkShow2(float gap)
        {
            if (show == KEOLOA) { G.ui.Say(cx + 4, ry - 28, Lang.T("Còi hay đó, mà lạc tông rồi!")); return; }
            if (show != CONVOY || s2Honk > 0) return;
            if (gap < HONK_GAP) { G.ui.Say(cx, ry - 18, Lang.T("Từ từ chú em, đang hít vô chưa có thở ra!")); return; }
            s2Honk = 1; s2Done = true;
            Aside();
            Rep(1);
            G.ui.Say(cx, ry - 18, Lang.T("Anh em dạt vô lề, nhường đường cho người ta đi làm!"));
            G.ui.Toast(Lang.T("Cả đoàn dạt ra hai bên nhường đường. Danh tiếng +1"));
        }

        void Sing()
        {
            string t = Lang.T("Loa kẹo kéo"), who = Lang.T("Cô kẹo kéo");
            Life.Ask(G, t, "khach-nu", new[] { (who, Lang.T("Tới luôn anh ơi! Hát một bài cho xóm vui, mic còn pin, kẹo còn đầy!")) },
                (Lang.T("Hát hết mình"), () =>
                {
                    G.Skip(10);
                    if (Rnd < .6f)
                    {
                        Life.Pay(G, 30000); Rep(3); Needs.Buff("vui");
                        Life.Say(G, t, "khach-nu", who, Lang.T("Trời, giọng này mà đi giao hàng uổng quá! Bà con bo ba chục nè. (Danh tiếng +3)"));
                    }
                    else
                    {
                        Rep(-1); Needs.Buff("vui");
                        Life.Say(G, t, "khach-nu-sad", who, Lang.T("Dạ... giọng anh hơi đặc biệt. Chó trong hẻm tru theo rồi kìa. Thôi ăn kẹo đi, đừng hát nữa. (Danh tiếng -1, mà vui)"));
                    }
                }),
                (Lang.T("Mua cây kẹo kéo (10k)"), () =>
                {
                    if (!Life.Spend(G, 10000)) return;
                    G.dayS.food += 10000;
                    Needs.full = Mathf.Min(100, Needs.full + 5); Needs.Buff("vui"); Life.Soul(G, 1);
                    Life.Say(G, t, "khach-nu", who, Lang.T("Kẹo dẻo, đậu phộng giòn. Cẩn thận dính răng nha anh, khách gọi còn trả lời nữa."));
                }),
                (Lang.T("Xin vặn nhỏ loa giùm xóm"), () =>
                {
                    s2Beat = 999; Rep(2);
                    Life.Say(G, t, "khach-nu", who, Lang.T("Dạ em xin lỗi, để em vặn nhỏ liền cho bà con nghỉ. (Hàng xóm vỗ tay, danh tiếng +2)"));
                }));
        }

        void SyncShow2()
        {
            foreach (var a in actors)
            {
                bool walk = Mathf.Abs(a.y - a.hy) > 1 || show == RUNNER;
                int b = (int)(a.t * (walk ? 8 : 4));
                Sprite[] set = a.side ? a.look.side : show == CONVOY && !walk && b % 8 >= 6 ? a.look.side : a.look.down;
                a.sr.sprite = set[b % set.Length];
                a.sr.flipX = a.side ? a.face < 0 : show == CONVOY && b % 16 >= 8;
                a.sr.transform.localPosition = Art.W(a.x, a.y - (!walk && b % 2 == 0 ? 2 : 0));
                a.sr.sortingOrder = Art.Sort(a.y);
            }
        }

        void Labels2(Ui u, bool close)
        {
            var P = G.P;
            if (show == CONVOY)
            {
                u.Mark(cx, ry - 36, Lang.T("Đoàn anh Sáu Ký"), Pal.WallYLight);
                if (close && s2Honk == 0) u.Mark(cx, ry + RW + 20, G.P.NoBike ? Lang.T("Đứng sát bên: tập chung") : Lang.T("H: bấm còi nhẹ một cái · dừng sát bên: tập chung"), Pal.White);
                if (s2T > 0 && !s2Done) u.RingAt(P.x, P.y - 28, s2T / 4);
            }
            else if (show == KEOLOA)
            {
                u.Mark(cx, ry - 42, Lang.T("Loa kẹo kéo"), Pal.WallYLight);
                if (close && !s2Done) u.Mark(cx, ry + 40, Lang.T("Dừng lại đây"), Pal.White);
            }
            else if (actors.Count > 0)
            {
                u.Mark(actors[0].x, actors[0].y - 40, Lang.T("Chạy quảng cáo"), Pal.WallYLight);
                if (close && !s2Done && s2T <= 0) u.Mark(cx, ry + RW + 20, Lang.T("Chạy chậm song song để quay giùm clip"), Pal.White);
                if (s2T > 0 && !s2Done) u.RingAt(P.x, P.y - 28, s2T / 4);
            }
        }
    }
}
