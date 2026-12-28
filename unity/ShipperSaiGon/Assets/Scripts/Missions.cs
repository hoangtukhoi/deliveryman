// Thưởng chuyến (PLAN_DOISONG.md mục 13): mỗi sáng app đưa 3 mục tiêu có hạn giờ, xong là cộng tiền ngay.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public class Mission
    {
        public string id, text;
        public int goal, have, reward;
        public float from = -1, to = 99; // khung giờ (giờ game)
        public bool done;
        public bool Open(float h) => !done && h >= from && h < to;
        public bool Missed(float h) => !done && h >= to;
    }

    public static class Missions
    {
        public static readonly List<Mission> today = new List<Mission>();
        static int streak;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { today.Clear(); streak = 0; plannedFor = -1; kept = null; }

        // mỗi sáng: 3 mục tiêu khác nhau, cùng ngày thì cùng bộ (bản lưu chỉ cần giữ tiến độ)
        static int plannedFor = -1;
        public static void Plan(int day)
        {
            if (RealTime.On && Game.I != null && !Game.I.challenge)
            {
                day = RealTime.RDay; // bản giờ thật: nhiệm vụ theo ngày thật, không ra 4 bộ mỗi ngày
                if (plannedFor == day && today.Count > 0) return;
            }
            plannedFor = day;
            today.Clear();
            streak = 0;
            var r = new System.Random(day * 977 + 31);
            var pool = new List<Mission>
            {
                new Mission { id = "noon", text = Lang.T("11:00–13:00: giao 3 đơn"), goal = 3, reward = 40000, from = 11, to = 13 },
                new Mission { id = "eve", text = Lang.T("17:00–19:30: giao 3 đơn"), goal = 3, reward = 40000, from = 17, to = 19.5f },
                new Mission { id = "early", text = Lang.T("Giao 2 đơn trước 9:00"), goal = 2, reward = 25000, from = 0, to = 9 },
                new Mission { id = "streak", text = Lang.T("5 đơn liên tiếp đúng giờ"), goal = 5, reward = 50000 },
                new Mission { id = "fresh", text = Lang.T("2 đơn trà sữa hoặc phở còn trên 90%"), goal = 2, reward = 30000 },
                new Mission { id = "count", text = Lang.T("Giao 8 đơn trong ngày"), goal = 8, reward = 45000 },
            };
            // luôn có 1 mục khung giờ trưa hoặc tối
            today.Add(pool[r.Next(2)]);
            pool.RemoveAll(m => m.id == "noon" || m.id == "eve");
            while (today.Count < 3)
            {
                var m = pool[r.Next(pool.Count)];
                pool.Remove(m);
                today.Add(m);
            }
            Restore();
        }

        // lưu tiến độ: tắt game mở lại trong ngày thì làm tiếp, không làm lại từ đầu (mà cũng không lãnh thưởng hai lần)
        static SaveData kept;
        public static void Export(SaveData s)
        {
            if (kept != null) { s.misDay = kept.misDay; s.misRun = kept.misRun; s.mis = kept.mis; return; } // vừa nạp, chưa lên danh sách ngày
            s.misDay = plannedFor; s.misRun = streak; s.mis = new List<string>();
            foreach (var m in today) s.mis.Add(m.id + ":" + m.have + ":" + (m.done ? 1 : 0));
        }
        public static void Import(SaveData s) { today.Clear(); streak = 0; plannedFor = -1; kept = s; }
        static void Restore()
        {
            var s = kept; kept = null;
            if (s?.mis == null || s.misDay != plannedFor) return;
            foreach (var m in today)
            {
                var p = s.mis.Find(x => x.StartsWith(m.id + ":"))?.Split(':');
                if (p == null || p.Length < 3 || !int.TryParse(p[1], out int have)) continue;
                m.have = Mathf.Clamp(have, 0, m.goal); m.done = p[2] == "1";
            }
            streak = s.misRun;
        }

        public static void OnCancel() => streak = 0;

        public static void OnDelivered(Game g, Order o, bool onTime)
        {
            float h = g.Hour;
            streak = onTime ? streak + 1 : 0;
            foreach (var m in today)
            {
                if (!m.Open(h)) continue;
                switch (m.id)
                {
                    case "noon": case "eve": case "early": case "count": m.have++; break;
                    case "streak": m.have = Mathf.Max(m.have, streak); break;
                    case "fresh": if ((o.it.id == "tea" || o.it.id == "pho") && o.cond > 90) m.have++; break;
                }
                if (m.have >= m.goal)
                {
                    m.have = m.goal; m.done = true;
                    g.money += m.reward; g.dayS.bonus += m.reward;
                    g.ui.Notify(Lang.T("Thưởng chuyến: ") + m.text + " · +" + Data.K(m.reward), Lang.T("Giao Lẹ"));
                    Sfx.Play("win");
                }
            }
        }

        // dòng ngắn cho HUD: mục đang mở gần xong nhất
        public static string Line(Game g)
        {
            Mission best = null;
            float h = g.Hour;
            foreach (var m in today)
                if (m.Open(h) && (best == null || m.goal - m.have < best.goal - best.have)) best = m;
            if (best == null) return null;
            string left = best.to < 99 ? Lang.T(" · còn ") + Data.MMSS((best.to - h) / Needs.HoursPerSec) : "";
            return Lang.T("Thưởng ") + Data.K(best.reward) + ": " + best.have + "/" + best.goal + left;
        }
    }
}
