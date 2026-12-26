using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MultiBoxManager : MonoBehaviour
{
    public static MultiBoxManager instance;

    public enum State
    {
        Setup,
        Playing
    }

    public State state = State.Setup;
    public ITabInstance[] tabs;
    public RenderTexture[] rts;
    public Camera[] cams;

    public string[] unames = new string[6];
    public string[] passes = new string[6];

    public int focusedTab = 0;
    public static int FocusedTabIndex { get; private set; } = 0;
    public bool showFloatingPanel = true;
    private bool isCollapsed = false;
    private Rect floatingRect = new Rect(Screen.width - 115f, 40f, 100f, 147f);

    // GUI Styles
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle inputStyle;
    private GUIStyle buttonStyle;
    private GUIStyle panelStyle;
    private GUIStyle activePanelStyle;
    private GUIStyle statusStyle;
    private GUIStyle activeStatusStyle;

    private Texture2D bgTexture;
    private Texture2D panelTex;
    private Texture2D activePanelTex;
    private Texture2D buttonTex;
    private Texture2D buttonHoverTex;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Load saved accounts
        for (int i = 0; i < 6; i++)
        {
            unames[i] = PlayerPrefs.GetString("multibox_uname_" + i, "");
            passes[i] = PlayerPrefs.GetString("multibox_pass_" + i, "");
        }

        // Initialize tabs
        tabs = new ITabInstance[6];
        tabs[0] = new W1.TabInstance();
        tabs[1] = new W2.TabInstance();
        tabs[2] = new W3.TabInstance();
        tabs[3] = new W4.TabInstance();
        tabs[4] = new W5.TabInstance();
        tabs[5] = new W6.TabInstance();

        // Initialize RenderTextures
        rts = new RenderTexture[6];
        cams = new Camera[6];
        for (int i = 0; i < 6; i++)
        {
            rts[i] = new RenderTexture(1024, 600, 24);
            rts[i].Create();

            // Create tab camera
            GameObject camObj = new GameObject("TabCam_" + (i + 1));
            camObj.transform.SetParent(transform);
            cams[i] = camObj.AddComponent<Camera>();
            cams[i].targetTexture = rts[i];
            cams[i].depth = -10 + i;
            cams[i].cullingMask = 0;
            cams[i].clearFlags = CameraClearFlags.SolidColor;
            cams[i].backgroundColor = Color.black;
            cams[i].enabled = false; // Disable secondary cameras since we draw directly to screen
        }

        // Make sure main camera doesn't clear our GUI
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.depth = 10;
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = Color.black;
            mainCam.cullingMask = 0;
        }

        // Start all tabs and auto-login if account is saved
        for (int i = 0; i < 6; i++)
        {
            CurrentTab = i;
            tabs[i].Start();

            if (!string.IsNullOrEmpty(unames[i]))
            {
                SetLocalLoginData(i, unames[i], passes[i]);
                ConnectTab(i);
            }
        }

        // Start directly in Playing state
        state = State.Playing;

        // Run reflection checker to report any shared statics (Requirement 12)
        CheckRemainingStatics();
    }

    private void Update()
    {
        HandleInputs();
        FocusedTabIndex = focusedTab;

        // Update all tabs in background
        for (int i = 0; i < 6; i++)
        {
            CurrentTab = i;
            tabs[i].Update();
        }
    }

    private void FixedUpdate()
    {
        // Update static images and audio
        Image.update();
        Sound.update();

        // Fixed update for tabs in background
        for (int i = 0; i < 6; i++)
        {
            CurrentTab = i;
            tabs[i].FixedUpdate();
        }
    }

    private void HandleInputs()
    {
        if(state==State.Playing){
            int slot=Input.GetKeyDown(KeyCode.F8)?0:Input.GetKeyDown(KeyCode.F9)?1:Input.GetKeyDown(KeyCode.F10)?2:Input.GetKeyDown(KeyCode.F6)?3:-1;
            if(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)){
                for(int i=0;i<5;i++) if(Input.GetKeyDown(KeyCode.F1+i))slot=4+i;
            }
            if(slot>=0){
                CurrentTab=focusedTab;
                switch(focusedTab){
case 0: if(W1.GameCanvas.currentScreen is W1.GameScr game1)game1.CastToneSpell(slot); break;
case 1: if(W2.GameCanvas.currentScreen is W2.GameScr game2)game2.CastToneSpell(slot); break;
case 2: if(W3.GameCanvas.currentScreen is W3.GameScr game3)game3.CastToneSpell(slot); break;
case 3: if(W4.GameCanvas.currentScreen is W4.GameScr game4)game4.CastToneSpell(slot); break;
case 4: if(W5.GameCanvas.currentScreen is W5.GameScr game5)game5.CastToneSpell(slot); break;
case 5: if(W6.GameCanvas.currentScreen is W6.GameScr game6)game6.CastToneSpell(slot); break;
                }
                return;
            }
        }
        // Toggle floating panel with F11 or BackQuote / ~
        if (Input.GetKeyDown(KeyCode.F11) || Input.GetKeyDown(KeyCode.BackQuote))
        {
            showFloatingPanel = !showFloatingPanel;
            Debug.Log("Toggle floating panel: " + showFloatingPanel);
        }

        // F1 - F6 shortcuts
        for (int i = 0; i < 6; i++)
        {
            if (Input.GetKeyDown(KeyCode.F1 + i))
            {
                focusedTab = i;
                Debug.Log("Focused Tab " + (i + 1));
            }
        }

        // Mouse inputs remapping
        Vector3 mp = Input.mousePosition;
        float mouseX = mp.x;
        float mouseY = Screen.height - mp.y;

        bool isDown = Input.GetMouseButtonDown(0);
        bool isHeld = Input.GetMouseButton(0);
        bool isUp = Input.GetMouseButtonUp(0);

        if (isDown || isHeld || isUp)
        {
            // Intercept clicks on floating panel window to block click-through
            if (showFloatingPanel && floatingRect.Contains(new Vector2(mouseX, mouseY)))
            {
                return;
            }

            if (state == State.Playing)
            {
                CurrentTab = focusedTab;

                float gameW = Screen.width;
                float gameH = Screen.height;

                GetTabVirtualSize(focusedTab, out int vW, out int vH);
                float totalRenderW = vW * GetTabZoomLevel(focusedTab);
                float totalRenderH = vH * GetTabZoomLevel(focusedTab);

                float mappedX = mouseX * (totalRenderW / gameW);
                float mappedY = mouseY * (totalRenderH / gameH);

                if (isDown)
                {
                    tabs[focusedTab].PointerPressed((int)mappedX, (int)mappedY);
                }
                else if (isHeld)
                {
                    tabs[focusedTab].PointerDragged((int)mappedX, (int)mappedY);
                }
                else if (isUp)
                {
                    tabs[focusedTab].PointerReleased((int)mappedX, (int)mappedY);
                }
            }
        }
    }

    private void OnGUI()
    {
        // Initialize Styles once
        InitStyles();

        // Screen rendering
        if (state == State.Setup)
        {
            DrawSetupGUI();
        }
        else if (state == State.Playing)
        {
            DrawGridGUI();
        }
    }

    private void DrawSetupGUI()
    {
        float configW = Screen.width;
        float configH = Screen.height;

        // Background for config area
        GUI.Box(new Rect(0, 0, configW, configH), "", GetBackgroundStyle());

        // Draw Configuration for the selected tab on the right side
        float panelW = 450f;
        float panelH = 300f;
        float panelX = (configW - panelW) / 2f;
        float panelY = (configH - panelH) / 2f;

        Rect panelRect = new Rect(panelX, panelY, panelW, panelH);
        GUI.Box(panelRect, "", panelStyle);

        // Header for selected tab configuration
        GUIStyle detailTitleStyle = new GUIStyle(titleStyle);
        detailTitleStyle.fontSize = 18;
        GUI.Label(new Rect(panelX, panelY + 15, panelW, 30), "CẤU HÌNH TÀI KHOẢN W" + (focusedTab + 1), detailTitleStyle);

        // Input fields inside the panel
        float fieldX = panelX + 30f;
        float fieldW = panelW - 60f;

        // Account field
        GUI.Label(new Rect(fieldX, panelY + 65, 100, 25), "Tài khoản:", labelStyle);
        unames[focusedTab] = GUI.TextField(new Rect(fieldX + 110, panelY + 65, fieldW - 110, 25), unames[focusedTab], inputStyle);

        // Password field
        GUI.Label(new Rect(fieldX, panelY + 105, 100, 25), "Mật khẩu:", labelStyle);
        passes[focusedTab] = GUI.PasswordField(new Rect(fieldX + 110, panelY + 105, fieldW - 110, 25), passes[focusedTab], '*', inputStyle);

        // Connection Status
        GUI.Label(new Rect(fieldX, panelY + 145, 100, 25), "Trạng thái:", labelStyle);
        GUI.Label(new Rect(fieldX + 110, panelY + 145, fieldW - 110, 25), tabs[focusedTab].GetStatus(), statusStyle);

        // Actions: Login Tab, Login All
        float actionBtnW = 180f;
        float actionBtnH = 35f;
        
        // Button 1: Đăng nhập tab này
        Rect loginTabRect = new Rect(panelX + 30, panelY + 200, actionBtnW, actionBtnH);
        if (GUI.Button(loginTabRect, "ĐĂNG NHẬP TAB NÀY", buttonStyle))
        {
            LoginSingle(focusedTab);
        }

        // Button 2: Đăng nhập tất cả
        Rect loginAllRect = new Rect(panelX + panelW - 30 - actionBtnW, panelY + 200, actionBtnW, actionBtnH);
        if (GUI.Button(loginAllRect, "ĐĂNG NHẬP TẤT CẢ", buttonStyle))
        {
            LoginAll();
        }

        // Save current configurations automatically
        for (int i = 0; i < 6; i++)
        {
            PlayerPrefs.SetString("multibox_uname_" + i, unames[i]);
            PlayerPrefs.SetString("multibox_pass_" + i, passes[i]);
        }
        PlayerPrefs.Save();
    }

    private void DrawGridGUI()
    {
        float gameW = Screen.width;
        float gameH = Screen.height;

        EventType type = Event.current.type;

        // 1. Draw focused tab game screen directly (full screen)
        if (type == EventType.Repaint && focusedTab >= 0 && focusedTab < 6)
        {
            CurrentTab = focusedTab;

            Rect gameRect = new Rect(0, 0, gameW, gameH);
            GUI.BeginGroup(gameRect);

            mGraphics g = new mGraphics();
            
            // Scale matrix to fit the virtual screen space onto the remaining display area
            Matrix4x4 backupMatrix = GUI.matrix;
            GetTabVirtualSize(focusedTab, out int vW, out int vH);
            float totalRenderW = vW * GetTabZoomLevel(focusedTab);
            float totalRenderH = vH * GetTabZoomLevel(focusedTab);
            Matrix4x4 scaleMatrix = Matrix4x4.Scale(new Vector3(gameW / totalRenderW, gameH / totalRenderH, 1f));
            GUI.matrix *= scaleMatrix;

            // Paint the game tab
            tabs[focusedTab].Paint(g);

            // Restore matrix and end group
            GUI.matrix = backupMatrix;
            GUI.EndGroup();
        }

        // 2. Draw floating mini tab selector window if enabled
        if (showFloatingPanel)
        {
            floatingRect.height = isCollapsed ? 24f : 147f;
            floatingRect = GUI.Window(99, floatingRect, DrawFloatingWindow, "", GUIStyle.none);
        }

        // 5. Forward keyboard events
        if (type == EventType.KeyDown && focusedTab != -1)
        {
            KeyCode kc = Event.current.keyCode;
            int num = MyKeyMap.map(kc);
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                if (kc == KeyCode.Alpha2) num = 64;
                else if (kc == KeyCode.Minus) num = 95;
            }
            if (num != 0)
            {
                CurrentTab = focusedTab;
                tabs[focusedTab].KeyPressed(num);
            }
        }
        else if (type == EventType.KeyUp && focusedTab != -1)
        {
            int num = MyKeyMap.map(Event.current.keyCode);
            if (num != 0)
            {
                CurrentTab = focusedTab;
                tabs[focusedTab].KeyReleased(num);
            }
        }
    }

    private void DrawSelectionBorder(Rect rect)
    {
        // Draw 3px cyan glowing border around the rect
        int thickness = 3;
        Color borderCol = Color.cyan;
        Texture2D pixel = GetPixelTexture(borderCol);

        // Top border
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), pixel);
        // Bottom border
        GUI.DrawTexture(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), pixel);
        // Left border
        GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), pixel);
        // Right border
        GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), pixel);
    }

    private void LoginAll()
    {
        // Save accounts
        for (int i = 0; i < 6; i++)
        {
            PlayerPrefs.SetString("multibox_uname_" + i, unames[i]);
            PlayerPrefs.SetString("multibox_pass_" + i, passes[i]);
        }
        PlayerPrefs.Save();

        // Connect and login all tabs
        for (int i = 0; i < 6; i++)
        {
            if (string.IsNullOrEmpty(unames[i]))
                continue;

            CurrentTab = i;

            // Set login values on local SelectServerScr
            SetLocalLoginData(i, unames[i], passes[i]);

            // Call local connect
            ConnectTab(i);
        }

        state = State.Playing;
    }

    private void LoginSingle(int tabIdx)
    {
        if (string.IsNullOrEmpty(unames[tabIdx]))
            return;

        // Save accounts
        for (int i = 0; i < 6; i++)
        {
            PlayerPrefs.SetString("multibox_uname_" + i, unames[i]);
            PlayerPrefs.SetString("multibox_pass_" + i, passes[i]);
        }
        PlayerPrefs.Save();

        CurrentTab = tabIdx;

        // Set login values on local SelectServerScr
        SetLocalLoginData(tabIdx, unames[tabIdx], passes[tabIdx]);

        // Call local connect
        ConnectTab(tabIdx);

        state = State.Playing;
    }

    private void SetLocalLoginData(int tabIdx, string uname, string pass)
    {
        switch (tabIdx)
        {
            case 0: W1.SelectServerScr.uname = uname; W1.SelectServerScr.pass = pass; break;
            case 1: W2.SelectServerScr.uname = uname; W2.SelectServerScr.pass = pass; break;
            case 2: W3.SelectServerScr.uname = uname; W3.SelectServerScr.pass = pass; break;
            case 3: W4.SelectServerScr.uname = uname; W4.SelectServerScr.pass = pass; break;
            case 4: W5.SelectServerScr.uname = uname; W5.SelectServerScr.pass = pass; break;
            case 5: W6.SelectServerScr.uname = uname; W6.SelectServerScr.pass = pass; break;
        }
    }

    private void ConnectTab(int tabIdx)
    {
        switch (tabIdx)
        {
            case 0: W1.GameCanvas.connect(0); break;
            case 1: W2.GameCanvas.connect(0); break;
            case 2: W3.GameCanvas.connect(0); break;
            case 3: W4.GameCanvas.connect(0); break;
            case 4: W5.GameCanvas.connect(0); break;
            case 5: W6.GameCanvas.connect(0); break;
        }
    }

    private static int _currentTab = 0;
    public static int CurrentTab
    {
        get { return _currentTab; }
        set { _currentTab = value; }
    }

    public static int GetTabZoomLevel(int tabIdx)
    {
        switch (tabIdx)
        {
            case 0: return W1.MotherCanvas.instance != null ? W1.MotherCanvas.instance.zoomLevel : 1;
            case 1: return W2.MotherCanvas.instance != null ? W2.MotherCanvas.instance.zoomLevel : 1;
            case 2: return W3.MotherCanvas.instance != null ? W3.MotherCanvas.instance.zoomLevel : 1;
            case 3: return W4.MotherCanvas.instance != null ? W4.MotherCanvas.instance.zoomLevel : 1;
            case 4: return W5.MotherCanvas.instance != null ? W5.MotherCanvas.instance.zoomLevel : 1;
            case 5: return W6.MotherCanvas.instance != null ? W6.MotherCanvas.instance.zoomLevel : 1;
            default: return 1;
        }
    }

    public static void GetTabVirtualSize(int tabIdx, out int width, out int height)
    {
        width = 1024;
        height = 600;
        switch (tabIdx)
        {
            case 0:
                if (W1.GameCanvas.w > 0) { width = W1.GameCanvas.w; height = W1.GameCanvas.h; }
                break;
            case 1:
                if (W2.GameCanvas.w > 0) { width = W2.GameCanvas.w; height = W2.GameCanvas.h; }
                break;
            case 2:
                if (W3.GameCanvas.w > 0) { width = W3.GameCanvas.w; height = W3.GameCanvas.h; }
                break;
            case 3:
                if (W4.GameCanvas.w > 0) { width = W4.GameCanvas.w; height = W4.GameCanvas.h; }
                break;
            case 4:
                if (W5.GameCanvas.w > 0) { width = W5.GameCanvas.w; height = W5.GameCanvas.h; }
                break;
            case 5:
                if (W6.GameCanvas.w > 0) { width = W6.GameCanvas.w; height = W6.GameCanvas.h; }
                break;
        }
    }


    // Styles Initialization
    private void InitStyles()
    {
        if (titleStyle != null) return;

        // Custom textures for UI
        bgTexture = MakeSolidTexture(128, 128, new Color(0.08f, 0.08f, 0.12f, 1f));
        panelTex = MakeBorderTexture(128, 128, new Color(0.18f, 0.18f, 0.25f, 0.85f), new Color(0.3f, 0.3f, 0.4f, 1f));
        activePanelTex = MakeBorderTexture(128, 128, new Color(0.22f, 0.22f, 0.32f, 0.9f), Color.cyan);
        buttonTex = MakeSolidTexture(64, 64, new Color(0.12f, 0.58f, 0.95f, 1f));
        buttonHoverTex = MakeSolidTexture(64, 64, new Color(0.25f, 0.65f, 0.96f, 1f));

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.fontSize = 22;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = Color.white;

        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 13;
        labelStyle.normal.textColor = new Color(0.85f, 0.85f, 0.9f);

        inputStyle = new GUIStyle(GUI.skin.textField);
        inputStyle.fontSize = 12;
        inputStyle.padding = new RectOffset(6, 6, 4, 4);

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.fontSize = 14;
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.normal.background = buttonTex;
        buttonStyle.hover.background = buttonHoverTex;
        buttonStyle.active.background = buttonTex;

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = panelTex;
        panelStyle.border = new RectOffset(4, 4, 4, 4);

        activePanelStyle = new GUIStyle(GUI.skin.box);
        activePanelStyle.normal.background = activePanelTex;
        activePanelStyle.border = new RectOffset(4, 4, 4, 4);

        statusStyle = new GUIStyle(GUI.skin.box);
        statusStyle.normal.background = MakeSolidTexture(16, 16, new Color(0f, 0f, 0f, 0.6f));
        statusStyle.normal.textColor = new Color(0.7f, 0.7f, 0.8f);
        statusStyle.fontSize = 11;
        statusStyle.alignment = TextAnchor.MiddleLeft;

        activeStatusStyle = new GUIStyle(statusStyle);
        activeStatusStyle.normal.background = MakeSolidTexture(16, 16, new Color(0f, 0.6f, 0.6f, 0.8f));
        activeStatusStyle.normal.textColor = Color.white;
    }

    private Texture2D MakeSolidTexture(int width, int height, Color col)
    {
        Color[] pix = new Color[width * height];
        for (int i = 0; i < pix.Length; ++i)
        {
            pix[i] = col;
        }
        Texture2D result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }

    private Texture2D MakeBorderTexture(int width, int height, Color fillCol, Color borderCol)
    {
        Color[] pix = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (x < 2 || x >= width - 2 || y < 2 || y >= height - 2)
                {
                    pix[y * width + x] = borderCol;
                }
                else
                {
                    pix[y * width + x] = fillCol;
                }
            }
        }
        Texture2D result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }

    private Dictionary<Color, Texture2D> pixelCache = new Dictionary<Color, Texture2D>();
    private Texture2D GetPixelTexture(Color col)
    {
        if (pixelCache.TryGetValue(col, out Texture2D tex) && tex != null)
            return tex;

        tex = MakeSolidTexture(2, 2, col);
        pixelCache[col] = tex;
        return tex;
    }

    private GUIStyle GetBackgroundStyle()
    {
        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.normal.background = bgTexture;
        return style;
    }

    private void DrawFloatingWindow(int windowID)
    {
        float panelW = floatingRect.width;
        float panelH = floatingRect.height;
        float btnH = 18f;
        float pad = 3f;
        float headerH = 18f;

        // 1. Draw outer panel container
        GUI.Box(new Rect(0, 0, panelW, panelH), "", panelStyle);

        // 2. Draw Header
        Rect headerRect = new Rect(pad, pad, panelW - 2 * pad, headerH - pad);
        GUI.Box(headerRect, "", activePanelStyle);

        float toggleBtnW = 15f;
        Rect titleRect = new Rect(headerRect.x, headerRect.y, headerRect.width - toggleBtnW - 2f, headerRect.height);
        Rect toggleBtnRect = new Rect(headerRect.xMax - toggleBtnW, headerRect.y, toggleBtnW, headerRect.height);

        GUIStyle headerStyle = new GUIStyle(GUI.skin.label);
        headerStyle.alignment = TextAnchor.MiddleCenter;
        headerStyle.normal.textColor = Color.yellow;
        headerStyle.fontStyle = FontStyle.Bold;
        headerStyle.fontSize = 9;
        GUI.Label(titleRect, "x6 TAB" + (focusedTab + 1), headerStyle);

        GUIStyle toggleBtnStyle = new GUIStyle(GUI.skin.button);
        toggleBtnStyle.fontSize = 9;
        toggleBtnStyle.fontStyle = FontStyle.Bold;
        toggleBtnStyle.alignment = TextAnchor.MiddleCenter;
        toggleBtnStyle.padding = new RectOffset(0, 0, 0, 0);
        toggleBtnStyle.normal.textColor = Color.white;

        string toggleText = isCollapsed ? "+" : "-";
        if (GUI.Button(toggleBtnRect, toggleText, toggleBtnStyle))
        {
            isCollapsed = !isCollapsed;
            floatingRect.height = isCollapsed ? 24f : 147f;
        }

        if (isCollapsed)
        {
            GUI.DragWindow(new Rect(0, 0, panelW, headerH));
            return;
        }

        // 3. Draw Tab Buttons
        float startY = headerH + pad;
        for (int i = 0; i < 6; i++)
        {
            Rect btnRect = new Rect(pad, startY + i * (btnH + pad), panelW - 2 * pad, btnH);

            string statusStr = tabs[i].GetStatus();
            string displayStr = "TAB" + (i + 1);
            Color btnColor = Color.red;

            if (statusStr.StartsWith("Online"))
            {
                btnColor = new Color(0f, 0.5f, 0f, 0.8f);
                string name = statusStr.Replace("Online: ", "");
                displayStr += " OL " + name;
            }
            else if (!string.IsNullOrEmpty(unames[i]))
            {
                btnColor = new Color(0.8f, 0.5f, 0f, 0.8f);
                displayStr += " OFF " + unames[i];
            }
            else
            {
                btnColor = new Color(0.6f, 0f, 0f, 0.8f);
                displayStr += " NEW trống";
            }

            Texture2D btnTex = GetPixelTexture(btnColor);
            GUIStyle btnStyle = new GUIStyle(GUI.skin.box);
            btnStyle.normal.background = btnTex;
            btnStyle.alignment = TextAnchor.MiddleLeft;
            btnStyle.padding = new RectOffset(3, 3, 1, 1);
            btnStyle.fontSize = 8;
            btnStyle.normal.textColor = Color.white;

            GUI.Box(btnRect, displayStr, btnStyle);

            if (i == focusedTab)
            {
                DrawSelectionBorder(btnRect);
            }

            // Click detection inside the window:
            // Since events inside GUI.Window are local to the window, we check Event.current
            if (Event.current.type == EventType.MouseDown && btnRect.Contains(Event.current.mousePosition))
            {
                focusedTab = i;
                Debug.Log("Focused Tab " + (i + 1));
                Event.current.Use();
            }
        }

        // Make window draggable by dragging the header
        GUI.DragWindow(new Rect(0, 0, panelW, headerH));
    }

    // Static analysis checker (Requirement 12)
    public void CheckRemainingStatics()
    {
        var targetTypes = new HashSet<string> {
            "Char", "Session_ME", "Mob", "Npc", "ItemMap", "Camera", "GameScr", "Controller", "TileMap"
        };

        var assembly = typeof(MultiBoxManager).Assembly;
        var types = assembly.GetTypes();

        List<string> issues = new List<string>();

        foreach (var type in types)
        {
            // Skip W1..W6 namespaces and their sub-namespaces
            if (type.Namespace != null)
            {
                string ns = type.Namespace;
                if (ns.Length >= 2 && ns[0] == 'W' && ns[1] >= '1' && ns[1] <= '6' && (ns.Length == 2 || ns[2] == '.'))
                    continue;
            }

            // Check static fields
            var fields = type.GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            foreach (var field in fields)
            {
                string fieldTypeName = field.FieldType.Name;
                if (targetTypes.Contains(fieldTypeName) || targetTypes.Any(t => field.FieldType.FullName != null && field.FieldType.FullName.Contains(t)))
                {
                    issues.Add(string.Format("Lớp '{0}' có biến static '{1}' (kiểu '{2}') dùng chung toàn cục.", type.FullName, field.Name, field.FieldType.Name));
                }
            }
        }

        Debug.LogWarning("=== BÁO CÁO KIỂM TRA BIẾN STATIC CÒN SÓT LẠI (MultiBox) ===");
        if (issues.Count == 0)
        {
            Debug.Log("Không phát hiện biến static dùng chung nào liên quan đến Char/Session/Map/Camera/Mob/Npc!");
        }
        else
        {
            foreach (var issue in issues)
            {
                Debug.LogWarning(issue);
            }
        }
    }
}
