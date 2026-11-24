#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class AudioTrimmerEditor
{
    [MenuItem("Tools/Audio/Cắt Chuẩn Toàn Bộ Jingles (Trim Jingles)")]
    public static void TrimAllJingles()
    {
        TrimClip("Audio/ME_Victory", 5.5f, 0.4f);
        TrimClip("Audio/ME_Defeat", 4.5f, 0.4f);
        TrimClip("Audio/ME_NewDay", 3.5f, 0.3f);
        TrimClip("Audio/SFX_Chest_Reward", 2.5f, 0.2f);

        AssetDatabase.Refresh();
        Debug.Log("[AudioTrimmer] Hoàn tất cắt gọn toàn bộ Jingles thành công!");
    }

    private static void TrimClip(string resourcePath, float targetDuration, float fadeDuration)
    {
        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        if (clip == null)
        {
            Debug.LogWarning($"[AudioTrimmer] Không tìm thấy AudioClip tại {resourcePath}");
            return;
        }

        string assetPath = AssetDatabase.GetAssetPath(clip);
        AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
        if (importer != null)
        {
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.loadType != AudioClipLoadType.DecompressOnLoad)
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
                clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            }
        }
        if (clip == null) return;

        int channels = clip.channels;
        int sampleRate = clip.frequency;
        int maxSamples = Mathf.Min(clip.samples, Mathf.RoundToInt(targetDuration * sampleRate));
        int totalElements = maxSamples * channels;

        float[] rawData = new float[totalElements];
        if (!clip.GetData(rawData, 0))
        {
            Debug.LogWarning($"[AudioTrimmer] Không thể đọc raw data từ clip {clip.name}");
            return;
        }

        // Apply smooth cosine fade out to the last fadeDuration seconds
        int fadeSamples = Mathf.RoundToInt(fadeDuration * sampleRate) * channels;
        if (fadeSamples > 0)
        {
            int fadeStart = Mathf.Max(0, totalElements - fadeSamples);

            for (int i = fadeStart; i < totalElements; i++)
            {
                float t = (float)(i - fadeStart) / fadeSamples;
                float fadeFactor = Mathf.Cos(t * Mathf.PI * 0.5f);
                rawData[i] *= fadeFactor;
            }
        }

        // Save as pristine 16-bit PCM WAV
        string outPath1 = $"Assets/_Assets/Audio/{clip.name}_Trimmed.wav";
        string outPath2 = $"Assets/Resources/Audio/{clip.name}_Trimmed.wav";

        string dir1 = Path.GetDirectoryName(outPath1);
        if (!string.IsNullOrEmpty(dir1) && !Directory.Exists(dir1)) Directory.CreateDirectory(dir1);
        string dir2 = Path.GetDirectoryName(outPath2);
        if (!string.IsNullOrEmpty(dir2) && !Directory.Exists(dir2)) Directory.CreateDirectory(dir2);

        byte[] wavBytes = EncodeToWav(rawData, channels, sampleRate);
        File.WriteAllBytes(outPath1, wavBytes);
        File.WriteAllBytes(outPath2, wavBytes);

        Debug.Log($"[AudioTrimmer] Đã cắt {clip.name} -> {targetDuration}s (Lưu: {outPath1})");
    }

    private static byte[] EncodeToWav(float[] samples, int channels, int sampleRate)
    {
        using (MemoryStream ms = new MemoryStream())
        using (BinaryWriter bw = new BinaryWriter(ms))
        {
            int byteRate = sampleRate * channels * 2;
            int blockAlign = channels * 2;
            int subChunk2Size = samples.Length * 2;
            int chunkSize = 36 + subChunk2Size;

            // RIFF chunk
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(chunkSize);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

            // fmt subchunk
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16); // Subchunk1Size for PCM
            bw.Write((short)1); // AudioFormat PCM = 1
            bw.Write((short)channels);
            bw.Write(sampleRate);
            bw.Write(byteRate);
            bw.Write((short)blockAlign);
            bw.Write((short)16); // BitsPerSample

            // data subchunk
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(subChunk2Size);

            // Write 16-bit PCM samples
            for (int i = 0; i < samples.Length; i++)
            {
                short val = (short)Mathf.Clamp(samples[i] * 32767f, -32768f, 32767f);
                bw.Write(val);
            }

            return ms.ToArray();
        }
    }
}
#endif
