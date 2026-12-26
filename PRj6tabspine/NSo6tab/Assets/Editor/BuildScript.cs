using UnityEditor;
using UnityEngine;
using System.IO;

public class BuildScript
{
    private static string[] GetScenePaths()
    {
        string[] scenes = new string[EditorBuildSettings.scenes.Length];
        for (int i = 0; i < scenes.Length; i++)
        {
            scenes[i] = EditorBuildSettings.scenes[i].path;
        }
        return scenes;
    }

    [MenuItem("Build/Build All (PC, Android, iOS)")]
    public static void BuildAll()
    {
        BuildWindows();
        BuildAndroid();
        BuildIOS();
        Debug.Log("Build All Complete!");
    }

    [MenuItem("Build/Build Windows PC")]
    public static void BuildWindows()
    {
        string buildPath = "Builds/Windows/NinjaSchoolBlue.exe";
        Directory.CreateDirectory("Builds/Windows");
        
        BuildPipeline.BuildPlayer(GetScenePaths(), buildPath, BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("Windows Build Complete: " + buildPath);
    }

    [MenuItem("Build/Build Android APK")]
    public static void BuildAndroid()
    {
        string buildPath = "Builds/Android/NinjaSchoolBlue.apk";
        Directory.CreateDirectory("Builds/Android");

        PlayerSettings.Android.keystoreName = "";
        PlayerSettings.Android.keyaliasName = "";
        PlayerSettings.Android.keystorePass = "";
        PlayerSettings.Android.keyaliasPass = "";

        BuildPipeline.BuildPlayer(GetScenePaths(), buildPath, BuildTarget.Android, BuildOptions.None);
        Debug.Log("Android Build Complete: " + buildPath);
    }

    [MenuItem("Build/Build iOS Xcode Project")]
    public static void BuildIOS()
    {
        string buildPath = "Builds/iOS";
        Directory.CreateDirectory(buildPath);

        BuildPipeline.BuildPlayer(GetScenePaths(), buildPath, BuildTarget.iOS, BuildOptions.None);
        Debug.Log("iOS Build Complete: " + buildPath);
    }
}
