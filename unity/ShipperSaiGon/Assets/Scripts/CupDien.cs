// Cúp điện (bản 2.1 đợt 4): lâu lâu buổi tối cả dãy trọ mất điện mười mấy phút thật. Không mất gì, không phạt gì.
//   Đang ở phòng hay trên sân thượng mới có, cách nhau ít nhất 6 ngày phố. Bà con kéo lên sân thượng ngồi (SanThuong.cs), sao nhiều hơn và thấy được sông Ngân (SaoTroi.cs).
//   Trong phòng: đèn tắt hết, còn cây đèn bão Dì Nga để trước cửa. Món cắm điện thì bấm không lên.
// Lưu trong Life: "cd_end" phút có điện lại (RealTime.Min), "cd_on" đang cúp, "cd_d" ngày phố cúp lần cuối, "cd_n" mấy lần rồi, "d:cd_roll" hôm nay đã bốc thăm.
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class CupDien
    {
        public const int GAP = 6, SHORT = 12, LONG = 16, FROM_DAY = 4; public const float CHANCE = .35f;
        public static int Left { get { int m = Life.N("cd_end") - RealTime.Min; return m > LONG + 1 ? 0 : Mathf.Max(0, m); } } // máy chỉnh lùi giờ thì coi như có điện rồi
        public static bool On => Life.N("cd_on") > 0 && RealTime.On && Left > 0;
        static float wait;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => wait = 0;

        /// <summary>gọi mỗi khung lúc ở nhà</summary>
        public static void Tick(Game g, float dt)
        {
            if (Life.N("cd_on") > 0)
            {
                if (Left > 0) return; bool late = RealTime.Min - Life.N("cd_end") > 4; Life.Del("cd_on"); wait = 0; g.home?.Refresh(); if (late) return; // tắt máy đi mất rồi mới quay lại: khỏi báo
                Sfx.Play("select", .8f, 1.3f); Sfx.Play("cheer", .7f); g.ui.Toast(Lang.T("Có điện rồi! Cả dãy trọ vỗ tay rần rần.")); return;
            }
            if (!Roof.On(g) || !Roof.Open || g.day < FROM_DAY || g.Hour < 19 || g.Hour > 21.7f || g.day - Life.N("cd_d", -99) < GAP || g.weather.Raining || g.ui.modal != null || g.ui.minigame != null || Life.Today("cd_roll")) return;
            if ((wait += dt) < 45) return; wait = 0; Life.Mark("cd_roll");
            if (Life.N("cd_n") > 0 && Random.value > CHANCE) return;
            Start(g);
        }

        public static void Start(Game g)
        {
            Life.Set("cd_end", RealTime.Min + Random.Range(SHORT, LONG + 1)); Life.Set("cd_on", 1); Life.Set("cd_d", g.day); int n = Life.Add("cd_n"); g.ui.phoneOpen = false;
            Sfx.Play("click", 1, .6f); Sfx.Play("drum", .5f, .5f); g.ui.Toast(Lang.T("Phụt! Cúp điện rồi, cả dãy tối thui."));
            g.ui.Notify(n == 1 ? Lang.T("Cúp điện nguyên dãy rồi con. Dì để cây đèn bão trước cửa phòng con đó. Trong phòng nóng thì lên sân thượng, bà con lên ngồi hết rồi.") : Lang.T("Lại cúp điện nữa con ơi. Lên sân thượng ngồi cho mát, chút có lại à."), Lang.T("Dì Nga"));
            g.home?.Refresh();
        }

        // món nào phải cắm điện mới xài được
        static readonly HashSet<string> Plug = new HashSet<string> { "quat", "nhac-organ", "nhac-dien", "nhac-loa", "loa-keo", "game-thung", "game-dua", "game-tv", "ma-tv", "caphe-quay", "caphe-open", "kem-quay", "tap-chay", "kv-denquay" }; // cái đài cũ chạy pin nên vẫn nghe được
        /// <summary>null: xài được. Không thì câu báo</summary>
        public static string Block(string id) => On && (Plug.Contains(id) || Toys.IsLamp(id) && id != "den-bao" && id != "kv-dendong" && id != "be-ca" && id != "kv-hoca") ? Lang.T("Đang cúp điện, bấm không lên.") : null;
    }
}
