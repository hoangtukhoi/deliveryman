// Đóng gói bản web cho Poki: menu "Shipper > Build bản web (Poki)".
// Ra <thư mục game>/build/web-poki (đem nén zip để nộp) và <thư mục game>/build/web-local (chơi thử trên máy: chạy choi-thu.bat).
// Chạy không mở Editor: Unity.exe -batchmode -quit -projectPath <project> -buildTarget WebGL -executeMethod BuildWeb.Build
// Cần phần "Web Build Support" của Unity. Không đụng gì tới bản Windows.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildWeb
{
    const string Scene = "Assets/Scenes/Main.unity";
    const string Fonts = "Assets/Resources/Art/fonts";
    static string Hold => Path.GetFullPath(Path.Combine(Application.dataPath, "../web-hold")); // font không dùng ở bản web, cất tạm ra ngoài lúc build

    [MenuItem("Shipper/Build bản web (Poki)")]
    public static void Build()
    {
        BuildWindows.ClearRealtimeFlag(); // không mang cờ bản thời gian thực
        BuildWindows.ClearTestKeysFlag(); // không mang menu test
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../build")), dir = Path.Combine(root, "web-poki");
        string name = PlayerSettings.productName; bool bg = PlayerSettings.runInBackground;
        bool ok = false;
        try
        {
            HoldFonts();
            var T = NamedBuildTarget.WebGL;
            PlayerSettings.productName = "Delivery Man";
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SetScriptingBackend(T, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(T, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(T, Il2CppCodeGeneration.OptimizeSpeed);
            PlayerSettings.SetIl2CppCompilerConfiguration(T, Il2CppCompilerConfiguration.Master);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // Poki tự nén lúc phát
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.template = "PROJECT:poki";
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.defaultWebScreenWidth = 1280; PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = false;
            // gọi qua phản chiếu: lớp này chỉ có khi đã cài phần Web
            var ubs = Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions");
            var co = ubs?.GetProperty("codeOptimization");
            string want = Environment.GetEnvironmentVariable("SHIPPER_WEB_OPT"); if (string.IsNullOrEmpty(want)) want = "RuntimeSpeedLTO";
            if (co != null) co.SetValue(null, Enum.Parse(co.PropertyType, want));
            Debug.Log("[web] tối ưu: " + (co != null ? co.GetValue(null).ToString() : "không đổi được"));

            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = dir, target = BuildTarget.WebGL, options = BuildOptions.None });
            ok = rep.summary.result == BuildResult.Succeeded;
            if (ok) Debug.Log("Build web xong: " + dir + " (" + (rep.summary.totalSize / 1048576f).ToString("0.0") + " MB)");
            else Debug.LogError("Build web lỗi: " + rep.summary.result + ", " + rep.summary.totalErrors + " lỗi");
        }
        finally
        {
            PlayerSettings.productName = name; PlayerSettings.runInBackground = bg; // tên này quyết định chỗ lưu game của bản Windows
            RestoreFonts();
            AssetDatabase.SaveAssets();
        }
        if (!ok && Application.isBatchMode) EditorApplication.Exit(1);
    }

    static void HoldFonts()
    {
        RestoreFonts();
        Directory.CreateDirectory(Hold);
        foreach (var f in Directory.GetFiles(Fonts))
        {
            string n = Path.GetFileName(f);
            if (n.Contains("x3.bytes") || n.Contains("x4.bytes")) File.Move(f, Path.Combine(Hold, n));
        }
        AssetDatabase.Refresh();
    }

    // BuildWindows cũng gọi: lỡ lần build web trước bị tắt ngang thì trả font về chỗ cũ
    public static void RestoreFonts()
    {
        if (!Directory.Exists(Hold)) return;
        foreach (var f in Directory.GetFiles(Hold))
        {
            string to = Path.Combine(Fonts, Path.GetFileName(f));
            if (File.Exists(to)) File.Delete(f); else File.Move(f, to);
        }
        Directory.Delete(Hold, true);
        AssetDatabase.Refresh();
    }
}
