#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Chụp trọn một chuyện lễ trong một lần mở game:  -shot chuyen-<số lễ>-<bot 1 khéo, 2 dở>-<nút chọn 0/1>[-<mấy khung một tấm lúc đang chơi>] <file.png>
// Mỗi hộp thoại một tấm, lúc đang chơi trò nhỏ thì cách mấy khung chụp một tấm. Ra <file>-00.png, <file>-01.png ...
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    static class ShotChuyen
    {
        static string file; static int so, cho, nut, moi, dem, het; static Modal da; static readonly Dictionary<string, int> hoi = new Dictionary<string, int>(); /* câu này hỏi mấy lần rồi: hỏi lại thì chọn câu kế */ static FestScene cu; static string[] p;
        public static void Begin(Game g, string scene, string f)
        {
            file = f; p = scene.Split('-'); so = 0; cho = 40; dem = 0; het = 0; da = null; cu = null; Shot.Gia = new HashSet<K>();
            FestScene.bot = p.Length > 2 ? int.Parse(p[2]) : 1; nut = p.Length > 3 ? int.Parse(p[3]) : 0; moi = p.Length > 4 ? int.Parse(p[4]) : 150;
        }
        static void Chup(int nghi = 4) { ScreenCapture.CaptureScreenshot(file.Replace(".png", "-" + so.ToString("00") + ".png")); so++; cho = nghi; }
        public static void Tick(Game g)
        {
            if (het > 0) { if (--het == 0) { Debug.Log("CHUYEN xong " + so + " tam"); Application.Quit(); } return; }
            if (--cho > 0) return;
            if (cu == null) { g.ui.modal = null; g.fade = 0; FestScene.Play(g, int.Parse(p[1])); cu = g.ui.minigame as FestScene; cho = 3; return; }
            if (g.ui.modal is Modal m && m == da) { g.ui.modal = null; int n = Mathf.Max(1, m.buttons.Count), lan = 0; string k = string.Join("|", m.buttons); hoi.TryGetValue(k, out lan); hoi[k] = lan + 1; m.cb?.Invoke(lan == 0 ? Mathf.Min(nut, n - 1) : (nut + lan) % n); da = null; } // chụp rồi thì bấm qua
            for (int i = 0; i < 4000; i++)
            {
                if (g.ui.minigame != cu) { Chup(); het = 60; return; }
                if (g.ui.modal != null)
                {
                    da = g.ui.modal; for (int k = 0; k < 24; k++) { g.ui.c.Clear(); cu.Draw(g.ui, 1 / 60f); } if (da.talk == null) da.talk = new Talk(g.ui, da); for (int k = 0; k < 90; k++) da.talk.Draw(.1f); Chup(5); return;
                }
                g.ui.c.Clear(); cu.Draw(g.ui, 1 / 60f); if (cu.DangChoi && ++dem % moi == 0) { Chup(); return; }
            }
            Debug.Log("CHUYEN ket"); Application.Quit(); het = 9999;
        }
    }
}
#endif
