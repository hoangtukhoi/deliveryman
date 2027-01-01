// Đóng gói bản Windows: menu "Shipper > Build bản Windows (exe)".
// Game tự dựng mọi thứ bằng code, nhưng Unity cần ít nhất 1 scene để build: script tự tạo Assets/Scenes/Main.unity (trống).
// Kết quả: <thư mục game>/build/AnhShipper-v<phiên bản>/AnhShipper.exe (gửi cả thư mục đó, không chỉ file exe).
// Chạy không mở Editor: Unity.exe -batchmode -quit -projectPath <project> -executeMethod BuildWindows.Build
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildWindows
{
    const string Version = "1.3.2";   // bản thường
    const string RtVersion = "2.1.2"; // bản giờ thật (bản chính)
    const string ScenePath = "Assets/Scenes/Main.unity";
    // ---------- bản thời gian thực (PLAN_REALTIME.md): build riêng ra build/_realtime, save riêng ----------
    const string RtFlag = "Assets/Resources/realtime.txt";
    static bool rtBuilding;
    const string TkFlag = "Assets/Resources/testkeys.txt";
    public static void ClearTestKeysFlag()
    {
        if (File.Exists(TkFlag)) { AssetDatabase.DeleteAsset(TkFlag); AssetDatabase.Refresh(); }
    }
    public static void ClearRealtimeFlag()
    {
        if (File.Exists(RtFlag)) { AssetDatabase.DeleteAsset(RtFlag); AssetDatabase.Refresh(); }
    }

    [MenuItem("Shipper/Build bản thời gian thực (exe)")]
    public static void BuildRealtime()
    {
        File.WriteAllText(RtFlag, "on");
        AssetDatabase.ImportAsset(RtFlag);
        var old = System.Environment.GetEnvironmentVariable("SHIPPER_BUILD_DIR");
        if (release) System.Environment.SetEnvironmentVariable("SHIPPER_BUILD_DIR", Path.GetFullPath(Path.Combine(Application.dataPath, "../../../build/AnhShipper-v" + RtVersion)));
        else if (string.IsNullOrEmpty(old) || !old.Contains("realtime"))
            System.Environment.SetEnvironmentVariable("SHIPPER_BUILD_DIR", Path.GetFullPath(Path.Combine(Application.dataPath, "../../../build/_realtime")));
        rtBuilding = true;
        try { Build(); }
        finally
        {
            rtBuilding = false;
            ClearRealtimeFlag();
            System.Environment.SetEnvironmentVariable("SHIPPER_BUILD_DIR", old);
        }
    }

    // bản phát hành giờ thật: build/AnhShipper-v2.0.0, không có menu test phím T
    static bool release;
    [MenuItem("Shipper/Build bản phát hành giờ thật (exe)")]
    public static void BuildRelease()
    {
        release = true;
        try { BuildRealtime(); } finally { release = false; }
    }
    // chạy lệnh: ra cả bản thử (_realtime, có phím T) lẫn bản phát hành
    public static void BuildBoth() { BuildRealtime(); BuildRelease(); }

    const string IconPath = "Assets/Resources/Art/people/portraits/portrait-shipper.png";

    [MenuItem("Shipper/Build bản Windows (exe)")]
    public static void Build()
    {
        if (!rtBuilding) ClearRealtimeFlag();
        ClearTestKeysFlag(); // bản thường không bao giờ mang cờ thời gian thực (lỡ lần build trước dừng giữa chừng)
        BuildWeb.RestoreFonts();
        EnsureScene();

        PlayerSettings.productName = "Anh Shipper"; // tên tiếng Anh: Delivery Man, đổi trên tiêu đề cửa sổ lúc chạy (Lang.cs). Đổi tên này là đổi chỗ lưu game
        PlayerSettings.companyName = "ShipperSaiGon";
        PlayerSettings.bundleVersion = rtBuilding ? RtVersion : Version;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SplashScreen.showUnityLogo = false; // chỉ có tác dụng với bản Unity trả phí
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../build"));
        string dir = Path.Combine(root, "AnhShipper-v" + Version);
        var alt = System.Environment.GetEnvironmentVariable("SHIPPER_BUILD_DIR"); // build thử ra chỗ khác khi bản chính đang mở
        if (!string.IsNullOrEmpty(alt)) dir = Path.GetFullPath(alt);
        if (Directory.Exists(dir)) Directory.Delete(dir, true);

        var opt = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Path.Combine(dir, "AnhShipper.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        // bản build thử (thư mục bắt đầu bằng "_", như _test, _realtime) thì bật menu test phím T; bản phát hành thì không
        bool testKeys = Path.GetFileName(dir.TrimEnd('\\', '/')).StartsWith("_");
        if (testKeys) { File.WriteAllText(TkFlag, "on"); AssetDatabase.ImportAsset(TkFlag); }
        BuildReport rep;
        try { rep = BuildPipeline.BuildPlayer(opt); }
        finally { ClearTestKeysFlag(); }
        var sum = rep.summary;
        if (sum.result == BuildResult.Succeeded)
        {
            // thư mục debug của Burst không cần gửi kèm
            foreach (var d in Directory.GetDirectories(dir, "*DoNotShip*")) Directory.Delete(d, true);
            Debug.Log("Build xong: " + dir + " (" + (sum.totalSize / 1048576f).ToString("0.0") + " MB, " + sum.totalTime.TotalSeconds.ToString("0") + " giây)");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(Path.Combine(dir, "AnhShipper.exe"));
        }
        else
        {
            Debug.LogError("Build lỗi: " + sum.result + ", " + sum.totalErrors + " lỗi. Xem Console.");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    static void EnsureScene()
    {
        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory("Assets/Scenes");
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(sc, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }
}
