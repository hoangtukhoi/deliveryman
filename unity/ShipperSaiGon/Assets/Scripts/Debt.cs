// Hết tiền không bao giờ phải chơi lại từ đầu:
//  - tiền được âm (nợ), nhưng phạt và đền chỉ trừ tới FLOOR; quá mức đó thì mất danh tiếng nhiều hơn chứ không nợ thêm;
//  - cây xăng ghi sổ tới nửa bình, nên lúc nào cũng chạy tiếp được;
//  - cuối ngày còn âm thì được chọn: mượn chị Hai trả góp, bán lại đồ nâng cấp, chơi lại ngày hôm đó, hoặc cứ để nợ.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Debt
    {
        // --- chỉnh ở đây ---
        public const int FLOOR = -500000;      // nợ tối đa vì bị phạt
        public const float CREDIT_FUEL = 50;   // % bình xăng được ghi sổ
        const int POCKET = 100000;             // mượn xong còn dư bấy nhiêu để mai chạy
        const float REPAY = .3f, SELL = .6f;   // trích thu nhập mỗi ngày để trả góp; bán lại đồ được bấy nhiêu giá mua

        // trừ tiền phạt, trả về số thật sự bị trừ
        public static int Charge(Game g, int amount)
        {
            int take = Mathf.Clamp(g.money - FLOOR, 0, amount);
            g.money -= take;
            return take;
        }

        // cuối ngày: trích thu nhập trả chị Hai, không làm tiền âm
        public static int Repay(Game g)
        {
            if (g.loan <= 0 || g.money <= 0 || g.dayS.earn <= 0) return 0;
            int pay = Mathf.Min(g.loan, Mathf.Min(g.money, Mathf.CeilToInt(g.dayS.earn * REPAY / 1000f) * 1000));
            g.loan -= pay; g.money -= pay;
            return pay;
        }

        // món nâng cấp bán được giá nhất (-1 nếu không có)
        static int Priciest(out int value)
        {
            int best = -1; value = 0;
            for (int i = 0; i < Upgrades.lv.Length; i++)
            {
                if (Upgrades.lv[i] <= 0) continue;
                int v = Mathf.RoundToInt(Upgrades.Defs[i].price[Upgrades.lv[i] - 1] * SELL / 1000f) * 1000;
                if (v > value) { value = v; best = i; }
            }
            return best;
        }

        public static Modal Rescue(Game g, Action next)
        {
            var m = new Modal { title = Lang.T("Âm tiền: ") + Data.K(g.money), portrait = "people/portraits/portrait-shipper-sad" };
            m.lines.Add(("", Lang.T("Phạt với đền hết sạch túi rồi. Không sao, mai chạy tiếp được, nhưng tính sao với khoản này đây?")));
            if (g.loan > 0) m.lines.Add(("", Lang.T("Đang nợ chị Hai ") + Data.K(g.loan) + "."));
            var acts = new List<Action>();
            void Opt(string label, Action a) { acts.Add(a); m.buttons.Add(acts.Count + ". " + label); }

            int need = POCKET - g.money;
            Opt(Lang.T("Mượn chị Hai ") + Data.K(need) + Lang.T(" (trả 30% mỗi ngày)"), () =>
            {
                g.money += need; g.loan += need;
                g.ui.Notify(Lang.T("Từ từ trả, chạy xe cẩn thận nghe em."), Lang.T("Chị Hai"));
                next();
            });
            int up = Priciest(out int val);
            if (up >= 0) Opt(Lang.T("Bán lại ") + Upgrades.Defs[up].lvName[Upgrades.lv[up]] + Lang.T(" được ") + Data.K(val), () =>
            {
                Upgrades.lv[up]--; g.money += val;
                Sfx.Play("cash");
                if (g.money < 0) g.ui.Open(Rescue(g, next)); else next();
            });
            if (Save.Exists) Opt(Lang.T("Chơi lại ngày ") + g.day + Lang.T(" từ sáng"), () => g.Restart(Game.Boot2.Continue));
            Opt(Lang.T("Cứ để nợ, mai tính"), next);
            m.cb = c => acts[c]();
            return m;
        }
    }
}
