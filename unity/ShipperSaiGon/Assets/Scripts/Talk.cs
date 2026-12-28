// Khung hội thoại: nhân vật to đứng góc trái, hộp lời sát đáy, mỗi lần một câu, chữ chạy ra dần, nghe xong mới hiện lựa chọn.
// Dùng cho mọi Modal có chân dung và không có bảng số (Modal.IsTalk). Mẫu thiết kế: art/src/mock_dialogue.py.
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Shipper
{
    public class Talk
    {
        // --- chỉnh ở đây ---
        const float CPS = 60;        // số chữ chạy ra mỗi giây
        const float VOICE = .12f;    // âm lượng tiếng lách cách theo chữ, 0 = tắt
        const float GUARD = .25f;    // giây bỏ qua phím lúc vừa hiện (đang bấm phanh thì không lỡ tay chọn)
        const int X = 168, Y = 262, W = 460, H = 84, LINE = 19, MAXL = 3;

        class Page { public string who; public List<string> rows; public int len; }
        class Choice { public string text, hint; }

        static readonly Color32[] Plate = { Pal.Teal, Pal.Orange, Pal.Red, Pal.Leaf };
        static readonly Color32 Cream = Pal.White, Rim = new Color32(0xd9, 0xd3, 0xc6, 255), Drop = new Color32(0x15, 0x11, 0x1a, 255);
        static string lastFace; // cùng một người nói tiếp thì không trượt vào lại
        static float lastT = -9;

        readonly Ui u;
        readonly Modal m;
        readonly List<Page> pages = new List<Page>();
        readonly List<Choice> choices = new List<Choice>();
        int page, sel, beeped;
        float shown, ready, slide;

        public Talk(Ui u, Modal m)
        {
            this.u = u; this.m = m;
            foreach (var (who, text) in m.lines) Split(who, text);
            if (pages.Count == 0) Split("", "...");
            // một nút "Tiếp tục" thì khỏi vẽ nút, bấm tiếp là xong
            if (m.buttons.Count != 1 || m.buttons[0] != Lang.T("Tiếp tục"))
                foreach (var b in m.buttons) choices.Add(Parse(b));
            slide = lastFace == m.portrait && Film.Now - lastT < .5f ? 0 : 1;
        }

        // "2. Mua cây xúc xích dụ nó (15k)" -> chữ + ghi chú "-15k" ở mép phải
        static Choice Parse(string s)
        {
            s = Regex.Replace(s, @"^\d+\. ", "");
            s = s.Replace(" (Enter)", "");
            var k = Regex.Match(s, @"^(.*\S) \(([^()]*)\)$");
            if (!k.Success) return new Choice { text = s };
            var money = Regex.Match(k.Groups[2].Value, @"^(?:bù )?(\d+k)$");
            return new Choice { text = k.Groups[1].Value, hint = money.Success ? "-" + money.Groups[1].Value : k.Groups[2].Value };
        }

        // câu dài quá 3 dòng thì tách trang, ưu tiên ngắt ở cuối câu
        void Split(string who, string text)
        {
            string cur = "";
            foreach (var s in Regex.Split(text, @"(?<=[.!?…]['""]?) +"))
            {
                string t = cur == "" ? s : cur + " " + s;
                if (cur != "" && Art.F13.Wrap(t, W - 38).Count > MAXL) { AddPages(who, cur); cur = s; }
                else cur = t;
            }
            if (cur != "") AddPages(who, cur);
        }

        void AddPages(string who, string t)
        {
            var rows = Art.F13.Wrap(t, W - 38);
            for (int i = 0; i < rows.Count; i += MAXL)
            {
                var p = new Page { who = who, rows = rows.GetRange(i, Mathf.Min(MAXL, rows.Count - i)) };
                foreach (var r in p.rows) p.len += r.Length;
                pages.Add(p);
            }
        }

        bool Typing => shown < pages[page].len;
        bool Last => page == pages.Count - 1;
        bool Choosing => Last && !Typing && choices.Count > 0;

        // n: phím số vừa bấm (-1 = không). Trả về lựa chọn đã chốt, -1 = chưa.
        public int Input(int n)
        {
            if (ready < GUARD) return -1;
            if (Choosing)
            {
                if (Inp.Click)
                    for (int i = 0; i < choiceRects.Count; i++)
                        if (choiceRects[i].Contains(Inp.Mouse2)) n = i;
                if (Inp.Down(K.Up)) { sel = (sel + choices.Count - 1) % choices.Count; Sfx.Play("click"); }
                if (Inp.Down(K.Down)) { sel = (sel + 1) % choices.Count; Sfx.Play("click"); }
                if (n >= 0) { if (n >= choices.Count) return -1; sel = n; }
                else if (!Next()) return -1;
                Sfx.Play("select");
                return sel;
            }
            if (n < 0 && !Next() && !Inp.Click) return -1; // chạm, click đâu cũng sang trang
            if (Typing) { shown = pages[page].len; ready = choices.Count > 0 && Last ? 0 : ready; return -1; }
            if (!Last) { page++; shown = 0; beeped = 0; Sfx.Play("click", .5f); return -1; }
            return 0;
        }

        static bool Next() => Inp.Down(K.Enter) || Inp.Down(K.Brake) || Inp.Down(K.E);

        static void Box(Canvas32 c, int x, int y, int w, int h, Color32 fill, Color32 line, int cut = 2)
        {
            for (int j = 0; j < h; j++)
            {
                int e = Mathf.Min(j, h - 1 - j), inx = Mathf.Max(0, cut - e);
                if (e == 0) { c.Fill(x + inx, y + j, w - inx * 2, 1, line); continue; }
                int b = 1 + (e <= cut ? 1 : 0); // góc khuyết: viền dày thêm cho liền nét
                c.Fill(x + inx, y + j, b, 1, line);
                c.Fill(x + w - inx - b, y + j, b, 1, line);
                c.Fill(x + inx + b, y + j, w - (inx + b) * 2, 1, fill);
            }
        }

        public void Draw(float dt)
        {
            dt = Mathf.Min(dt, .05f);
            var c = u.c;
            bool wasChoosing = Choosing;
            lastFace = m.portrait; lastT = Film.Now;
            slide = Mathf.Max(0, slide - dt * 6);
            ready += dt;
            var p = pages[page];
            if (Typing)
            {
                shown = Mathf.Min(p.len, shown + dt * CPS);
                if (VOICE > 0 && p.who != "" && (int)shown / 4 > beeped) { beeped = (int)shown / 4; Sfx.Play("click", VOICE, Pitch(p.who)); }
            }
            if (Choosing && !wasChoosing) ready = 0;

            // tối dần xuống đáy theo bậc, phố phía trên vẫn thấy rõ
            if (m.dark) c.Fill(0, 0, Ui.SW, Ui.SH, Pal.AsphaltDeep);
            for (int y = 0; y < Ui.SH; y += 12)
                c.Fill(0, y, Ui.SW, 12, Pal.A(Pal.Outline, (byte)(50 + 150 * Mathf.Max(0, (y - 120) / 240f))));

            // tên chuyện, góc trên
            if (!string.IsNullOrEmpty(m.title))
            {
                int tw = u.F12.Width(m.title);
                c.Fill(0, 12, tw + 26, 20, Pal.A(Pal.Outline, 215));
                c.Fill(0, 12, 4, 20, Pal.WallYLight);
                c.Text(u.F12, m.title, 13, 13, Pal.WallYLight);
            }

            if (m.skip != null) c.TextOutlined(u.F10, Pad.On ? Lang.T("Bỏ qua") + " >>" : Lang.T("Esc: bỏ qua"), Ui.SW - 10, 14, Pal.ConcreteLight, 2);

            // nhân vật phóng đôi, chân ảnh sát đáy màn hình, trượt nhẹ lên lúc xuất hiện
            if (Art.Has(m.portrait))
            {
                var im = Art.Img(m.portrait);
                int px = 4, py = Ui.SH - im.h * 2 + 2 + Mathf.RoundToInt(slide * slide * 40);
                for (int pass = 0; pass < 2; pass++)
                    for (int j = 0; j < im.h; j++)
                        for (int i = 0; i < im.w; i++)
                        {
                            var k = im.px[j * im.w + i];
                            if (k.a == 0) continue;
                            if (pass == 0) c.Fill(px + 6 + i * 2, py + 2 + j * 2, 2, 2, Pal.A(Pal.Outline, 130));
                            else c.Fill(px + i * 2, py + j * 2, 2, 2, k);
                        }
            }

            // hộp lời
            Box(c, X + 3, Y + 4, W, H, Drop, Drop, 3);
            Box(c, X, Y, W, H, Cream, Pal.Outline, 3);
            c.Fill(X + 4, Y + H - 4, W - 8, 2, Rim);
            if (p.who != "")
            {
                for (int k = 0; k < 9; k++) // đuôi hộp chỉ về người nói
                {
                    int a = Y + 38 - k / 2, b = Y + 39 + k / 2, x = X - 8 + k;
                    c.Fill(x, a, 1, b - a + 1, Cream);
                    if (k < 8) { c.Fill(x, a - 1, 1, 1, Pal.Outline); c.Fill(x, b + 1, 1, 1, Pal.Outline); }
                }
                c.Fill(X - 9, Y + 38, 1, 2, Pal.Outline);
                var col = Plate[Trends.StableHash(p.who) % Plate.Length];
                int nw = u.F12.Width(p.who) + 20;
                Box(c, X + 12, Y - 12, nw, 21, col, Pal.Outline);
                c.Fill(X + 15, Y - 11, nw - 6, 1, Pal.WallYLight);
                c.Text(u.F12, p.who, X + 22, Y - 10, Pal.White);
                if (m.tag != null) c.TextOutlined(u.F10, m.tag, X + nw + 18, Y - 14, Pal.White, 0);
            }
            int left = Mathf.FloorToInt(shown);
            for (int i = 0; i < p.rows.Count && left > 0; i++)
            {
                string r = p.rows[i];
                c.Text(Art.F13, left >= r.Length ? r : r.Substring(0, left), X + 18, Y + 13 + i * LINE, p.who == "" ? Pal.AsphaltLight : Pal.Outline);
                left -= r.Length;
            }

            if (Choosing) DrawChoices(c);
            else if (!Typing && !Film.On)
            {
                int bob = Mathf.FloorToInt(Film.Now * 2.5f) % 2;
                for (int k = 0; k < 5; k++) c.Fill(X + W - 22 + k, Y + H - 17 + k + bob, 9 - k * 2, 1, Pal.Orange);
                if (!Pad.On) c.Text(u.F10, "Space", X + W - 27, Y + H - 22, Pal.Concrete, 2);
            }
        }

        public static readonly RectInt SkipRect = new RectInt(Ui.SW - 130, 4, 130, 32);
        readonly List<RectInt> choiceRects = new List<RectInt>();

        void DrawChoices(Canvas32 c)
        {
            choiceRects.Clear();
            int cw = 200, n = choices.Count;
            foreach (var ch in choices) cw = Mathf.Max(cw, 40 + u.F10.Width(ch.text) + (ch.hint != null ? u.F10.Width(ch.hint) + 14 : 0));
            cw = Mathf.Min(cw, W - 12);
            for (int i = 0; i < n; i++)
            {
                bool on = i == sel;
                int w = cw + (on ? 12 : 0), x = X + W - w, y = Y - 24 - (n - i) * 29;
                choiceRects.Add(new RectInt(x, y - 2, w, 29));
                Box(c, x + 2, y + 3, w, 25, Drop, Drop);
                Box(c, x, y, w, 25, on ? Pal.Teal : Cream, Pal.Outline);
                Box(c, x + 5, y + 5, 15, 15, on ? Pal.WallYLight : Pal.Outline, Pal.Outline, 1);
                c.Text(u.F12, (i + 1).ToString(), x + 13, y + 4, on ? Pal.Outline : Cream, 1);
                int hw = ch(i).hint != null ? u.F10.Width(ch(i).hint) + 14 : 0;
                c.Text(u.F10, u.Fit(u.F10, ch(i).text, w - 36 - hw), x + 27, y + 5, on ? Pal.White : Pal.Outline);
                if (hw > 0) c.Text(u.F10, ch(i).hint, x + w - 9, y + 5, on ? Pal.WallYLight : Pal.Orange, 2);
            }
        }
        Choice ch(int i) => choices[i];

        // mỗi người một giọng cao thấp khác nhau
        static float Pitch(string who) => .8f + Trends.StableHash(who) % 8 * .1f;
    }
}
