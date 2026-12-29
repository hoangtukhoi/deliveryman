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

        // ---------- nằm giường đủ 6 giờ phố là hết buồn ngủ (-shot selftest8, -shot ngu-<0|1|2>[-hoi|-du]), món mới mua có mũi tên chỉ (-shot moi-<mã đồ>) ----------
        static void Pass(Game g, float gameH) { RealTime.offsetH += gameH * RealTime.RealMinPerGameHour / 60; g.SkipGap(); Needs.Update(g, .02f, g.home == null); }
        static void Bed(Game g, int lv) { Town.furn.Remove("nem"); Town.furn.Remove("giuong"); if (lv > 0) Town.furn.Add(lv == 1 ? "nem" : "giuong"); g.ui.modal = null; g.ui.minigame = null; g.EnterHome(); g.ui.modal = null; }
        static void Lie(Game g) { g.Sleep(false); var m = g.ui.modal; g.ui.modal = null; m?.cb(1); }
        public static void SleepScene(Game g, string sc)
        {
            var p = sc.Split('-'); g.day = 12; Life.Set("v20", 1); Life.Set("v21", 1); Life.Set("rent_city", 1); Rent.Due = 99;
            if (p[0] == "moi") { string id = sc.Substring(4); Bed(g, 2); Town.furn.Add(id); g.EnterHome(); g.ui.modal = null; g.home.Shine(id); return; }
            Bed(g, int.Parse(p[1])); Needs.tiredNight = true; g.Sleep(false); if (p.Length > 2 && p[2] == "hoi") return; Lie(g); Pass(g, p.Length > 2 ? 6.3f : 3.2f);
        }
        public static void Rest(Game g)
        {
            g.day = 12; Life.Set("v20", 1); Life.Set("v21", 1); Life.Set("rent_city", 1); Rent.Due = 99; g.orders.active.Clear();
            for (int lv = 0; lv < 3; lv++)
            {
                string at = "giuong " + lv; Life.Del("du_giac"); Life.Del("d:rtsleep"); Life.Del("nam_tu"); Needs.Reset(); Bed(g, lv); Test24.Hour(25); Pass(g, 0); Ok(at + ": 1 gio sang thi buon ngu", Needs.Sleepy);
                g.Sleep(false); Ok(at + ": bam ngu la nam xuong", g.home.Lying && Needs.InBed && g.ui.modal != null); Ok(at + ": hop thoai noi ro 6 tieng", g.ui.modal.lines[0].text.Contains(Lang.En ? "Six" : "6")); var m = g.ui.modal; g.ui.modal = null; m.cb(1); Ok(at + ": nam nuong thi con nam", g.home.Lying);
                Pass(g, 4); Ok(at + ": nam 4 tieng van con buon ngu", Needs.Sleepy && g.home.Lying, Needs.LieH.ToString("0.0")); Pass(g, 2.2f); Ok(at + ": nam hon 6 tieng la het", !Needs.Sleepy && !Needs.tiredNight && g.home.Lying, Needs.LieH.ToString("0.0") + " gio " + g.Hour.ToString("0.0"));
                g.home.EndDoing(); Pass(g, .1f); Ok(at + ": ngoi day roi", !g.home.Lying && !Needs.InBed && !Needs.Sleepy); Ok(at + ": dung canh giuong, khong ket", g.home.TestFree(g.home.Feet.x, g.home.Feet.y)); Test24.Hour(15); Pass(g, 0); Ok(at + ": trua hom do tinh", !Needs.Sleepy, g.Hour.ToString("0.0"));
                Test24.Hour(23.3f); Pass(g, 0); Ok(at + ": khuya hom sau lai buon ngu", Needs.Sleepy);
            }
            // ngồi dậy sớm: sáng ra vẫn buồn ngủ, nằm bù ban ngày đủ 6 tiếng thì hết
            Life.Del("du_giac"); Life.Del("d:rtsleep"); Bed(g, 2); Test24.Hour(25); Pass(g, 0); Lie(g); Pass(g, 2); g.home.EndDoing(); Pass(g, .1f); Test24.Hour(9); Pass(g, 0); Ok("nam 2 tieng roi day: sang van buon ngu", Needs.Sleepy && !Needs.InBed);
            Lie(g); Ok("9 gio sang cung nam duoc, khong hoi bo ngay", g.home.Lying); Pass(g, 5.8f); Ok("nam bu 5,8 tieng: chua het", Needs.Sleepy); Pass(g, .4f); Ok("nam bu 6,2 tieng: het", !Needs.Sleepy); g.home.EndDoing(); Pass(g, .1f);
            Test24.Hour(24.5f); Pass(g, 0); Ok("ngu tu 9 gio toi 15 gio: nua dem con tinh", !Needs.Sleepy, g.Hour.ToString("0.0"));
            // tắt game giữa chừng rồi mở lại
            Life.Del("du_giac"); Life.Del("d:rtsleep"); Needs.Reset(); Bed(g, 2); Test24.Hour(25); Pass(g, 0); Lie(g); double h2 = 2 * RealTime.RealMinPerGameHour / 60.0;
            Test21.Reopen(g, h2); g.ui.modal = null; g.ui.minigame = null; Pass(g, 0); Ok("tat game 2 gio pho: mo lai van nam, van buon ngu", g.home.Lying && Needs.Sleepy, Needs.LieH.ToString("0.0")); Test21.Reopen(g, h2 * 2.2); g.ui.modal = null; g.ui.minigame = null; Pass(g, 0); Ok("tat them 4,4 gio pho: het buon ngu", !Needs.Sleepy && !Needs.tiredNight, Needs.LieH.ToString("0.0"));
            g.LeaveHome(); Pass(g, .1f); Ok("ra duong la het nam", !Needs.InBed);
            Life.Del("du_giac"); Life.Del("d:rtsleep"); Needs.Reset(); Needs.tiredNight = true; g.EnterHome(); g.LeaveHome(); Test21.Reopen(g, 3.1); g.ui.modal = null; g.ui.minigame = null; Pass(g, 0); Ok("di vang 3 tieng that: khoe re, khong con uong nguoi", !Needs.tiredNight && !Needs.InBed);
            Debug.Log("TEST xong ngu");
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
                    string w = s.TestWay(); Ok(at + " di toi duoc het", w == "", w); w = s.TestChe(); Ok(at + " dung xem khong bi do che", w == "", w); string miss = ""; foreach (var id in s.TestIds()) { if (id == "host" || id.StartsWith("ngoi") || id == "tranh") continue; if (l.Act(g, id) != null) continue; var q = l.Look(g, id); if (q == null) miss += id + " "; else foreach (var z in q) if (z.Length > 110) miss += id + ":dai "; }
                    Ok(at + " mon nao cung co cau", miss == "", miss); bool pic = false; foreach (var id in s.TestIds()) if (id == "tranh") pic = true; Ok(at + (sau ? " thay tranh minh tang" : " chua tang thi khong co tranh"), pic == sau);
                    string chat = ""; for (int i = 0; i < 6; i++) { string z = l.Chat(g, s); if (string.IsNullOrEmpty(z) || z.Length > 120) chat += "[" + z + "] "; } Ok(at + " noi chuyen duoc", chat == "", chat); g.ui.minigame = null;
                }
            }
            if (key == "tu_rau") { Test24.Hour(12); g.EnterRiver(); string w = g.river.TestTuDoor(); Ok("tu_rau duong vo nha tu bai song", w == "", w); g.river = null; g.weather.rain = 0; }
            Test24.Hour(16); var v = NhaScene.Test(g, key); v.TestQuiet(); Ok(key + " ngoi xuong, dung len", v.TestSitStand()); g.ui.minigame = null;
            string ngoi = ""; foreach (float hr in new[] { 9f, 12.5f, 16f, 20f }) { Test24.Hour(hr); v = NhaScene.Test(g, key); string e = v.TestNgoiLam(g.ui); if (e != "") ngoi += hr + "h " + e; g.ui.minigame = null; g.ui.modal = null; } Ok(key + " dang ngoi ma nhan viec van chay", ngoi == "", ngoi);
            string job = l.TestJob(g); Ok(key + " viec nho lam duoc", job == "", job); g.ui.minigame = null; g.ui.modal = null;
        }
    }
}
#endif
