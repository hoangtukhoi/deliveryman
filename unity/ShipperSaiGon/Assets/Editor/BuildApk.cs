// Đóng gói bản Android: menu "Shipper > Build bản Android (apk)". Ra <thư mục game>/build/AnhShipper-v<phiên bản>.apk
// Chạy không mở Editor: bash tools/android/build.sh
// Chìa khoá ký nằm ở tools/android/ (mất chìa là không cập nhật đè lên bản cũ được, người chơi phải gỡ ra cài lại).
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

public static class BuildApk
{
    const string Version = "2.1.2";
    const int Code = 20102;

#if UNITY_ANDROID
    // Bản chính từ 1.8: giờ thật (1 ngày = 5h40). Bật cờ realtime.txt trong lúc build rồi xoá đi.
    [MenuItem("Shipper/Build bản Android giờ thật (apk)")]
    public static void BuildRealtime()
    {
        const string flag = "Assets/Resources/realtime.txt";
        File.WriteAllText(flag, "on"); AssetDatabase.ImportAsset(flag);
        try { Build(true); }
        finally { BuildWindows.ClearRealtimeFlag(); }
    }

    // Bản 32-bit CHỈ để thử trên máy ảo Android 11 (bộ dịch ARM64 của nó thiếu lệnh fcvtzs mà libunity.so cần). Không phát hành.
    static bool thu32;
    public static void BuildThu32() { thu32 = true; try { BuildRealtime(); } finally { PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; AssetDatabase.SaveAssets(); } }

    [MenuItem("Shipper/Build bản Android (apk)")]
    public static void Build() => Build(false);

    static void Build(bool rt)
    {
        BuildWeb.RestoreFonts();
        if (!rt) BuildWindows.ClearRealtimeFlag(); // bản thường không mang cờ bản thời gian thực
        BuildWindows.ClearTestKeysFlag(); // không mang menu test

        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
        var T = NamedBuildTarget.Android;
        string apk = Path.Combine(root, "build", "AnhShipper-v" + Version + (rt ? "" : "-thuong") + ".apk");
        if (thu32) apk = Path.Combine(root, "art/work/v20/emu/thu-32bit.apk");
        PlayerSettings.productName = "Anh Shipper";
        PlayerSettings.companyName = "ShipperSaiGon";
        PlayerSettings.SetApplicationIdentifier(T, "com.shippersaigon.anhshipper");
        string winVersion = PlayerSettings.bundleVersion; // trả lại sau khi build
        PlayerSettings.bundleVersion = Version;
        PlayerSettings.Android.bundleVersionCode = Code;
        PlayerSettings.SetScriptingBackend(T, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetManagedStrippingLevel(T, ManagedStrippingLevel.Medium);
        PlayerSettings.Android.targetArchitectures = thu32 ? AndroidArchitecture.ARMv7 : AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        Icons(T);
        string key = Path.Combine(root, "tools/android/shipper.keystore"), pass = File.ReadAllText(Path.Combine(root, "tools/android/matkhau.txt")).Trim();
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = key; PlayerSettings.Android.keystorePass = pass;
        PlayerSettings.Android.keyaliasName = "shipper"; PlayerSettings.Android.keyaliasPass = pass;
        EditorUserBuildSettings.buildAppBundle = false;
        AndroidExternalToolsSettings.maxJvmHeapSize = 1536; // máy 8 GB RAM: mặc định 4 GB làm Gradle sập

        var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Main.unity" }, locationPathName = apk, target = BuildTarget.Android, options = BuildOptions.None });
        PlayerSettings.bundleVersion = winVersion;
        PlayerSettings.Android.useCustomKeystore = false;
        AssetDatabase.SaveAssets();
        bool ok = rep.summary.result == BuildResult.Succeeded;
        if (ok) Debug.Log("Build apk xong: " + apk + " (" + (new FileInfo(apk).Length / 1048576f).ToString("0.0") + " MB)");
        else { Debug.LogError("Build apk lỗi: " + rep.summary.result + ", " + rep.summary.totalErrors + " lỗi"); if (Application.isBatchMode) EditorApplication.Exit(1); }
    }

    static void Icons(NamedBuildTarget T)
    {
        Texture2D Tex(string n)
        {
            string p = "Assets/Editor/Icon/" + n + ".png";
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            if (ti.filterMode != FilterMode.Point || ti.textureCompression != TextureImporterCompression.Uncompressed)
            { ti.filterMode = FilterMode.Point; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.mipmapEnabled = false; ti.npotScale = TextureImporterNPOTScale.None; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        // Android 8 trở lên (minSdk 26) chỉ dùng icon hai lớp
        var ad = PlayerSettings.GetPlatformIcons(T, AndroidPlatformIconKind.Adaptive);
        foreach (var i in ad) i.SetTextures(Tex("bg"), Tex("fg"), Tex("mono")); // nền, hình, hình đơn sắc (icon theo chủ đề)
        PlayerSettings.SetPlatformIcons(T, AndroidPlatformIconKind.Adaptive, ad);
    }
#endif
}
