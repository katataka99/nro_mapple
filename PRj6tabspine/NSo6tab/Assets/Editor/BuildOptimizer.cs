#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class BuildOptimizer
{
    [MenuItem("Tools/Optimize Build Settings (Mobile & PC)")]
    public static void OptimizeProjectSettings()
    {
        // 1. Scripting Backend to IL2CPP for iOS and Android
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);

        // 2. Managed Stripping Level to High to reduce APK/IPA size
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.iOS, ManagedStrippingLevel.High);
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.High);
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Standalone, ManagedStrippingLevel.High);

        // 3. Enable Incremental GC to prevent GC stuttering
        PlayerSettings.gcIncremental = true;

        // 4. Target Architecture to ARM64 for iOS
        PlayerSettings.SetArchitecture(BuildTargetGroup.iOS, 1); // 1 = ARM64

        // 5. Target Architecture for Android (ARMv7 and ARM64)
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;

        // 6. Multithreaded Rendering
        PlayerSettings.MTRendering = true;

        Debug.Log("Đã cấu hình tự động tối ưu hóa dung lượng và hiệu năng cho Mobile/PC thành công!\n" +
                  "- Bật IL2CPP & Stripping High\n" +
                  "- Bật dọn rác Incremental GC\n" +
                  "- Bật Multithreaded Rendering");
    }
}
#endif
