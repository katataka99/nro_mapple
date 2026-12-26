using System;
using System.Threading;
using UnityEngine;

public class Main : MonoBehaviour
{
    public static Main main;
    public static mGraphics g;
    public static string res = "res";
    public static string mainThreadName;
    public static bool started;
    public static bool isIpod;
    public static bool isPC = 
#if UNITY_EDITOR
        true;
#elif UNITY_ANDROID || UNITY_IOS
        false;
#else
        true;
#endif
    public static string IMEI;
    public static int level;
    public bool isWorldver;
    public static int a = 1;
    public static bool isCompactDevice = true;
    public static bool isMayTinh = true;

    private static int LoadSavedZoomLevel()
    {
        try
        {
            int val = PlayerPrefs.GetInt("W1_lastZoomlevel_val", -99);
            if (val != -99)
            {
                return val;
            }
            string hex = PlayerPrefs.GetString("W1_lastZoomlevel", "");
            if (!string.IsNullOrEmpty(hex) && hex.Length >= 2)
            {
                byte byteVal = Convert.ToByte(hex.Substring(0, 2), 16);
                if (byteVal == 255)
                {
                    return -1;
                }
                return (int)byteVal;
            }
        }
        catch (Exception)
        {
        }
        return 1;
    }

    private void Start()
    {
        if (started) return;

        if (Thread.CurrentThread.Name != "Main")
            Thread.CurrentThread.Name = "Main";

        mainThreadName = Thread.CurrentThread.Name;

        if (isPC)
        {
            int w = 1280;
            int h = 720;
            int savedW = PlayerPrefs.GetInt("W1_screenW_val", -1);
            int savedH = PlayerPrefs.GetInt("W1_screenH_val", -1);
            if (savedW > 0 && savedH > 0)
            {
                w = savedW;
                h = savedH;
            }
            Screen.SetResolution(w, h, false);
            Screen.fullScreen = false;
        }

        Screen.orientation = ScreenOrientation.AutoRotation;
        Application.runInBackground = true;

        // Giữ cùng nhịp 30 FPS với bản nso sss để mỗi frame skill đủ rõ.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 30;

        base.useGUILayout = false;

        if (main == null)
            main = this;

        started = true;

        ScaleGUI.initScaleGUI();
        IMEI = SystemInfo.deviceUniqueIdentifier;

        g = new mGraphics();
        Sound.init();

        // Hook MultiBoxManager
        gameObject.AddComponent<MultiBoxManager>();

        Time.fixedDeltaTime = 0.033f;
    }

    private void Update()
    {
    }

    private void FixedUpdate()
    {
    }

    private void OnGUI()
    {
    }

    public void doClearRMS()
    {
        PlayerPrefs.DeleteAll();
    }

    public static void exit()
    {
    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #else
        Application.Quit();
    #endif
    }

    private void OnApplicationQuit()
    {
        W1.Functions.Auto.AutoLatHinh.Stop();
        W1.Functions.Auto.Handle.Shutdown();
        W1.Session_ME.Shutdown();
        W2.Functions.Auto.AutoLatHinh.Stop();
        W2.Functions.Auto.Handle.Shutdown();
        W2.Session_ME.Shutdown();
        W3.Functions.Auto.AutoLatHinh.Stop();
        W3.Functions.Auto.Handle.Shutdown();
        W3.Session_ME.Shutdown();
        W4.Functions.Auto.AutoLatHinh.Stop();
        W4.Functions.Auto.Handle.Shutdown();
        W4.Session_ME.Shutdown();
        W5.Functions.Auto.AutoLatHinh.Stop();
        W5.Functions.Auto.Handle.Shutdown();
        W5.Session_ME.Shutdown();
        W6.Functions.Auto.AutoLatHinh.Stop();
        W6.Functions.Auto.Handle.Shutdown();
        W6.Session_ME.Shutdown();
        PlayerPrefs.Save();
    }
}
