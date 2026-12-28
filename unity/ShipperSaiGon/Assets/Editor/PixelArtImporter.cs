// Nhập ảnh pixel art đúng cách: lọc Point (không nhòe), không nén (giữ đúng màu palette), đọc được pixel.
// Áp dụng cho mọi ảnh trong Assets/Resources/Art. Lần đầu mở project sẽ tự nhập lại cả thư mục.
using UnityEditor;
using UnityEngine;

public class PixelArtImporter : AssetPostprocessor
{
    const string Root = "Assets/Resources/Art";

    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root)) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Default;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.filterMode = FilterMode.Point;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.isReadable = true;
        ti.maxTextureSize = 8192;
    }
}

[InitializeOnLoad]
public static class PixelArtFirstImport
{
    static PixelArtFirstImport()
    {
        EditorApplication.delayCall += () =>
        {
            const string key = "ShipperSaiGon.ArtImported.v2";
            if (EditorPrefs.GetBool(key, false)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Art")) return;
            AssetDatabase.ImportAsset("Assets/Resources/Art",
                ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
            EditorPrefs.SetBool(key, true);
            Debug.Log("Shipper Sài Gòn: đã nhập lại ảnh pixel art (Point, không nén).");
        };
    }

    [MenuItem("Shipper/Nhập lại ảnh pixel art")]
    static void Reimport()
    {
        AssetDatabase.ImportAsset("Assets/Resources/Art",
            ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
    }
}
