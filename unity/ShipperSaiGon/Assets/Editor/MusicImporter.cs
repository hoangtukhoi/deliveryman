// Nhạc nền (Assets/Resources/Music): đọc dần từ đĩa để đỡ tốn RAM, nén Vorbis vừa phải cho APK nhẹ.
using UnityEditor;
using UnityEngine;

public class MusicImporter : AssetPostprocessor
{
    public override uint GetVersion() => 1;

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Music/")) return;
        var ai = (AudioImporter)assetImporter;
        ai.forceToMono = false;
        ai.loadInBackground = false;
        var s = ai.defaultSampleSettings;
        s.loadType = AudioClipLoadType.Streaming;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = .35f;
        s.preloadAudioData = false;
        ai.defaultSampleSettings = s;
    }
}
