#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public class iOSGraphicsCustomizer
{
    [MenuItem("Tools/Optimize Textures for iOS")]
    public static void OptimizeTexturesForIOS()
    {
        string resourcesPath = "Assets/Resources";
        if (!Directory.Exists(resourcesPath))
        {
            Debug.LogError("Thư mục Assets/Resources không tồn tại!");
            return;
        }

        string[] files = Directory.GetFiles(resourcesPath, "*.png", SearchOption.AllDirectories);
        int count = 0;

        foreach (string file in files)
        {
            string relativePath = file.Replace(System.IO.Path.DirectorySeparatorChar, '/');
            // Cắt phần đường dẫn tuyệt đối trước Assets/ nếu có
            int assetsIdx = relativePath.IndexOf("Assets/");
            if (assetsIdx >= 0)
            {
                relativePath = relativePath.Substring(assetsIdx);
            }

            TextureImporter importer = AssetImporter.GetAtPath(relativePath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;

                // Tối ưu hóa cài đặt chung cho Game 2D Pixel Art nếu chưa được thiết lập
                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    changed = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false; // Tắt Mipmaps tránh mờ ảnh
                    changed = true;
                }

                // Cấu hình ghi đè cho iOS (iPhone)
                TextureImporterPlatformSettings iosSettings = importer.GetPlatformTextureSettings("iPhone");
                if (!iosSettings.overridden || iosSettings.format != TextureImporterFormat.RGBA32)
                {
                    iosSettings.overridden = true;
                    iosSettings.format = TextureImporterFormat.RGBA32; // Không nén để giữ độ sắc nét tối đa
                    iosSettings.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SetPlatformTextureSettings(iosSettings);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    count++;
                }
            }
        }
        Debug.Log($"Đã kiểm tra và tối ưu hóa {count} textures cho iOS!");
    }
}
#endif
