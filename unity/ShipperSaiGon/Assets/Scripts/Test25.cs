#if !(UNITY_WEBGL || UNITY_ANDROID) || UNITY_EDITOR
// Tự thử và chụp hình bản 2.1.1: nhà hàng xóm (Nha.cs). -shot selftest7, -shot nha-<mã nhà>[-<cảnh>]
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shipper
{
    public static class Test25
    {
        static void Ok(string n, bool b, string more = "") => Test24.Ok(n, b, more);
        static readonly string[] Keys = { "ba_tu", "be_na", "lan_nguoi_yeu", "chu_nam_ga", "chi_mai_chung_cu", "tu_rau" };
        static void Ready(Game g) { foreach (var f in Friends.All) { Life.Set("fr:" + f.key, 1); g.story.rel[f.key] = 60; } g.day = 12; g.orders.active.Clear(); }

        /// <summary>một bức tranh vẽ sẵn, tặng cho người này</summary>
        static void Gift(string who)
        {
            Gallery.given.RemoveAll(z => z.who == who); var p = new Gallery.Pic(); if (p.px == null || p.px.Length == 0) return;
            for (int i = 0; i < p.px.Length; i++) p.px[i] = (byte)(i / 24 < 5 ? 5 : i / 24 < 10 ? 3 : 4); Gallery.given.Add(new Gallery.Gift { who = who, day = 3, pic = p });
        }

        public static void Scene(Game g, string sc)
        {
            Shot.At(g, g.Hour); Ready(g); var p = sc.Split('-'); string key = p[1], k = p.Length > 2 ? p[2] : "";
            if (k == "sau" || k == "ho") foreach (var e in new[] { "kq_ba_tu_3", "kq_be_na_3", "kq_lan_3", "kq_lan_1", "kq_chu_nam_3", "kq_chi_mai_3" }) g.story.done.Add(e);
            if (k == "viec2") for (int i = 0; i < 3; i++) Life.Set("lantho:" + i, i + 1); var l = Loi.Of(key); if (k == "tranh" || k == "sau") Gift(l.gift); if (k == "menu") { Friends.Visit(g, key); return; }
            Life.Set("nha:" + key, k == "" ? 0 : 3); var s = NhaScene.Test(g, key); if (s == null) { Debug.Log("[shot] khong vo nha duoc " + key); return; }
            s.TestShot(k);
        }

        public static void Go(Game g, string part = "")
        {
            Shot.At(g, 10f); g.LeaveHome(); Ready(g); int n = 0;
            foreach (var key in Keys)
            {
                if (part != "" && part != key) continue; if (!NhaScene.Has(key)) { Debug.Log("TEST bo qua " + key + " (chua dung nha)"); continue; } n++;
                try { One(g, key); } catch (Exception e) { Ok(key + ": loi " + e, false); }
            }
            Ok("co nha de vo choi", n > 0); Debug.Log("TEST xong 2.1.1 " + part);
        }

        static void One(Game g, string key)
        {
            var l = Loi.Of(key); Ok(key + " co loi thoai", l != null); if (l == null) return;
            foreach (float hr in new[] { 8f, 12.5f, 16f, 20f })
            {
                Test24.Hour(hr); foreach (bool sau in new[] { false, true })
                {
                    foreach (var e in new[] { "kq_ba_tu_3", "kq_be_na_3", "kq_lan_3", "kq_lan_1", "kq_chu_nam_3", "kq_chi_mai_3" }) { if (sau) g.story.done.Add(e); else g.story.done.Remove(e); }
                    if (sau) Gift(l.gift); else Gallery.given.RemoveAll(z => z.who == l.gift); var s = NhaScene.Test(g, key); string at = key + " " + hr + "h" + (sau ? " sau" : ""); if (s == null) { Ok(at + " vo nha duoc", false); continue; }
                    string w = s.TestWay(); Ok(at + " di toi duoc het", w == "", w); string miss = ""; foreach (var id in s.TestIds()) { if (id == "host" || id.StartsWith("ngoi") || id == "tranh") continue; if (l.Act(g, id) != null) continue; var q = l.Look(g, id); if (q == null) miss += id + " "; else foreach (var z in q) if (z.Length > 110) miss += id + ":dai "; }
                    Ok(at + " mon nao cung co cau", miss == "", miss); bool pic = false; foreach (var id in s.TestIds()) if (id == "tranh") pic = true; Ok(at + (sau ? " thay tranh minh tang" : " chua tang thi khong co tranh"), pic == sau);
                    string chat = ""; for (int i = 0; i < 6; i++) { string z = l.Chat(g, s); if (string.IsNullOrEmpty(z) || z.Length > 120) chat += "[" + z + "] "; } Ok(at + " noi chuyen duoc", chat == "", chat); g.ui.minigame = null;
                }
            }
            Test24.Hour(16); var v = NhaScene.Test(g, key); v.TestQuiet(); Ok(key + " ngoi xuong, dung len", v.TestSitStand()); g.ui.minigame = null;
            string job = l.TestJob(g); Ok(key + " viec nho lam duoc", job == "", job); g.ui.minigame = null; g.ui.modal = null;
        }
    }
}
#endif
