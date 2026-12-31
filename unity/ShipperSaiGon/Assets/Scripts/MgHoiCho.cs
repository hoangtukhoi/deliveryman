// Đồ dùng chung của ba trò hội chợ ở hình mới (MgLon.cs, MgPhiTieu.cs...): dây đèn chớp, khách đứng coi, bảng kết quả.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public abstract partial class FairGame
    {
        protected float veT, xongT; // giờ chạy hình, giờ từ lúc xong trò
        protected string ketQua;     // trò không phát vé (nướng kẹo dẻo): dòng to trên bảng kết quả
        protected int toiDa = 5;     // chơi hay nhất được mấy vé (trò riêng của lễ, LeKhu.cs: 3)

        protected int Nhun(int k) => Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(veT * 9 + k * 1.3f)) * 4) * 2;

        /// <summary>khách đứng coi: dải 6 khung props/mg/(ten), k để mỗi người nhún một nhịp</summary>
        protected void Nguoi(Canvas32 c, string ten, int k, int x, int y, int nhay)
        {
            TopView.Shadow(c, x, y, 11); TopView.Blit(c, Mg.Khung("props/mg/" + ten, 16, (int)(veT * 6 + k * 2) % 6), x, y - nhay, 2);
        }

        // dây đèn hội chợ võng giữa hai đầu, bóng chớp luân phiên
        protected void DayDen(Canvas32 c, int x0, int x1, int y0)
        {
            int nhip = (int)(veT * 3), n = Mathf.Max(1, (x1 - x0) / 72); float dai = (x1 - x0) / (float)n; var mau = new[] { Pal.WallYLight, Pal.RedLight, Pal.TealLight, Pal.LeafLight };
            for (int x = x0; x < x1; x += 2)
            {
                float f = (x - x0) % dai / dai; int y = y0 + Mathf.RoundToInt(Mathf.Sin(f * Mathf.PI) * 5) * 2; c.Fill(x, y, 2, 2, Pal.Outline);
                if ((x - x0) % 18 != 8) continue; int k = (x - x0) / 18; bool sang = (k + nhip) % 3 != 0; var m = mau[k % 4];
                if (sang) c.Fill(x - 4, y, 10, 10, Pal.A(m, 50)); c.Fill(x - 2, y + 2, 6, 6, Pal.Outline); c.Fill(x, y + 2, 2, 4, sang ? m : Color32.Lerp(m, Pal.Outline, .6f)); c.Fill(x - 2, y + 4, 6, 2, sang ? m : Color32.Lerp(m, Pal.Outline, .6f));
            }
        }

        // bảng kết quả treo ngang mái quầy, chừa cảnh trong quầy ở dưới
        protected bool KetThuc(Ui u)
        {
            float k = Mathf.Clamp01(xongT * 3); int y = Mathf.RoundToInt(Mathf.Lerp(-90, 50, 1 - (1 - k) * (1 - k))); GridShop.Wood(u.c, 200, y, 240, 84);
            u.c.TextOutlined(u.F12, ketQua ?? (tickets >= toiDa ? Lang.T("Hay quá ta!") : tickets * 2 > toiDa ? Lang.T("Khá quá ta!") : Lang.T("Có còn hơn không!")), 320, y + (ketQua != null ? 20 : 10), Pal.White);
            if (ketQua == null) u.c.TextOutlined(u.F10, ArcadeScreen.Playing ? string.Format(Lang.T("{0}/5 điểm"), tickets) : Lang.T("Được ") + tickets + Lang.T(" vé hội chợ"), 320, y + 31, Pal.WallYLight);
            return Mg.TiepTuc(u, y + 54) && k >= 1;
        }
    }
}
