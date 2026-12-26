using System.Collections.Generic;
using UnityEngine;

public class mGraphics
{
    // ─────────────────────────────────────────────
    // Constants
    // ─────────────────────────────────────────────
    public static int HCENTER = 1;
    public static int VCENTER  = 2;
    public static int LEFT     = 4;
    public static int RIGHT    = 8;
    public static int TOP      = 16;
    public static int BOTTOM   = 32;

    public const int BASELINE          = 64;
    public const int SOLID             = 0;
    public const int DOTTED            = 1;
    public const int TRANS_MIRROR      = 2;
    public const int TRANS_MIRROR_ROT180 = 1;
    public const int TRANS_MIRROR_ROT270 = 4;
    public const int TRANS_MIRROR_ROT90  = 7;
    public const int TRANS_NONE        = 0;
    public const int TRANS_ROT180      = 3;
    public const int TRANS_ROT270      = 6;
    public const int TRANS_ROT90       = 5;

    private static int _zoomLevel = 1;
    public static int zoomLevel
    {
        get
        {
            if (MultiBoxManager.instance != null)
            {
                return MultiBoxManager.GetTabZoomLevel(MultiBoxManager.CurrentTab);
            }
            return _zoomLevel;
        }
        set
        {
            _zoomLevel = value;
            if (MultiBoxManager.instance != null)
            {
                int currentTab = MultiBoxManager.CurrentTab;
                switch (currentTab)
                {
                    case 0: if (W1.MotherCanvas.instance != null) W1.MotherCanvas.instance.zoomLevel = value; break;
                    case 1: if (W2.MotherCanvas.instance != null) W2.MotherCanvas.instance.zoomLevel = value; break;
                    case 2: if (W3.MotherCanvas.instance != null) W3.MotherCanvas.instance.zoomLevel = value; break;
                    case 3: if (W4.MotherCanvas.instance != null) W4.MotherCanvas.instance.zoomLevel = value; break;
                    case 4: if (W5.MotherCanvas.instance != null) W5.MotherCanvas.instance.zoomLevel = value; break;
                    case 5: if (W6.MotherCanvas.instance != null) W6.MotherCanvas.instance.zoomLevel = value; break;
                }
            }
        }
    }

    // ─────────────────────────────────────────────
    // Color state — lưu dưới dạng Color32 để tránh float string
    // ─────────────────────────────────────────────
    private float r, g, b, a = 1f;

    // ─────────────────────────────────────────────
    // Clip / Translate state
    // ─────────────────────────────────────────────
    public int clipX, clipY, clipW, clipH;
    private bool isClip;
    private bool isTranslate;
    private int translateX, translateY;
    private int clipTX, clipTY;

    // ─────────────────────────────────────────────
    // Texture cache — dùng Dictionary<int,Texture2D> thay Hashtable
    // Key = ARGB int (32-bit) → không tốn GC như string concat
    // ─────────────────────────────────────────────
    private static readonly Dictionary<int, Texture2D> solidTexCache = new Dictionary<int, Texture2D>(64);
    private const int MAX_CACHE = 256;

    // Giữ lại Hashtable cũ để tương thích với code khác dùng cachedTextures
    public static System.Collections.Hashtable cachedTextures = new System.Collections.Hashtable();

    // ─────────────────────────────────────────────
    // Reusable structs — tránh new Rect() mỗi frame
    // ─────────────────────────────────────────────
    private Rect  _drawRect   = new Rect();
    private Rect  _clipRect   = new Rect();
    private Rect  _uvRect     = new Rect();
    private Rect  _intersectResult = new Rect();

    private Vector2 pos             = Vector2.zero;
    private Vector2 size            = new Vector2(128f, 128f);
    private Vector2 relativePosition= Vector2.zero;
    private Vector2 pivot           = Vector2.zero;
    private Matrix4x4 matrixBackup;

    private int currentBGColor = -1;

    // ─────────────────────────────────────────────
    // Solid texture helper — pack RGBA thành int key
    // ─────────────────────────────────────────────
    private static int MakeColorKey(float r, float g, float b, float a)
    {
        int ri = (int)(r * 255f) & 0xFF;
        int gi = (int)(g * 255f) & 0xFF;
        int bi = (int)(b * 255f) & 0xFF;
        int ai = (int)(a * 255f) & 0xFF;
        return (ai << 24) | (ri << 16) | (gi << 8) | bi;
    }

    private Texture2D GetSolidTex(float r, float g, float b, float a)
    {
        int key = MakeColorKey(r, g, b, a);
        if (solidTexCache.TryGetValue(key, out Texture2D tex) && tex != null)
            return tex;

        if (solidTexCache.Count >= MAX_CACHE)
            solidTexCache.Clear();

        tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, new Color(r, g, b, a));
        tex.Apply(false, true); // makeNoLongerReadable=true → GPU-only, tiết kiệm RAM
        solidTexCache[key] = tex;
        return tex;
    }

    // ─────────────────────────────────────────────
    // Translate / Clip
    // ─────────────────────────────────────────────
    public void translate(int tx, int ty)
    {
        translateX += tx * zoomLevel;
        translateY += ty * zoomLevel;
        isTranslate = (translateX != 0 || translateY != 0);
    }

    public int getTranslateX() => translateX / zoomLevel;
    public int getTranslateY() => translateY / zoomLevel;

    public void setClip(int x, int y, int w, int h)
    {
        clipTX = translateX;
        clipTY = translateY;
        clipX  = x * zoomLevel;
        clipY  = y * zoomLevel;
        clipW  = w * zoomLevel;
        clipH  = h * zoomLevel;
        isClip = true;
    }

    public void reset()
    {
        isClip      = false;
        isTranslate = false;
        translateX  = 0;
        translateY  = 0;
    }

    // ─────────────────────────────────────────────
    // Color setters
    // ─────────────────────────────────────────────
    public void setColor(int rgb)
    {
        r = ((rgb >> 16) & 0xFF) / 255f;
        g = ((rgb >>  8) & 0xFF) / 255f;
        b = ( rgb        & 0xFF) / 255f;
        a = 1f;
    }

    public void setColor(int rgb, float alpha)
    {
        r = ((rgb >> 16) & 0xFF) / 255f;
        g = ((rgb >>  8) & 0xFF) / 255f;
        b = ( rgb        & 0xFF) / 255f;
        a = alpha;
    }

    public void setColor(Color color)
    {
        r = color.r;
        g = color.g;
        b = color.b;
        a = color.a;
    }

    public void setBgColor(int rgb)
    {
        if (rgb == currentBGColor) return;
        currentBGColor = rgb;
        float cr = ((rgb >> 16) & 0xFF) / 255f;
        float cg = ((rgb >>  8) & 0xFF) / 255f;
        float cb = ( rgb        & 0xFF) / 255f;
        if (Camera.current != null)
        {
            Camera.current.backgroundColor = new Color(cr, cg, cb);
        }
        else if (Main.main != null && Main.main.GetComponent<Camera>() != null)
        {
            Main.main.GetComponent<Camera>().backgroundColor = new Color(cr, cg, cb);
        }
    }


    public Color setColorMiniMap(int rgb)
    {
        return new Color(
            ((rgb >> 16) & 0xFF) / 255f,
            ((rgb >>  8) & 0xFF) / 255f,
            ( rgb        & 0xFF) / 255f);
    }

    public float[] getRGB(Color cl)
    {
        return new float[3] { cl.r * 256f, cl.g * 256f, cl.b * 256f };
    }

    // ─────────────────────────────────────────────
    // Begin/End clip group helper — tránh lặp code
    // ─────────────────────────────────────────────
    private void BeginClipIfNeeded(out int cx, out int cy)
    {
        if (isClip)
        {
            cx = clipX + (isTranslate ? clipTX : 0);
            cy = clipY + (isTranslate ? clipTY : 0);
            _clipRect.Set(cx, cy, clipW, clipH);
            GUI.BeginGroup(_clipRect);
        }
        else
        {
            cx = 0;
            cy = 0;
        }
    }

    private void EndClipIfNeeded()
    {
        if (isClip) GUI.EndGroup();
    }

    // ─────────────────────────────────────────────
    // fillRect
    // ─────────────────────────────────────────────
    public void fillRect(int x, int y, int w, int h)
    {
        w *= zoomLevel; h *= zoomLevel;
        if (w <= 0 || h <= 0) return;

        x = x * zoomLevel + (isTranslate ? translateX : 0);
        y = y * zoomLevel + (isTranslate ? translateY : 0);

        Texture2D tex = GetSolidTex(r, g, b, a);

        BeginClipIfNeeded(out int cx, out int cy);
        _drawRect.Set(x - cx, y - cy, w, h);
        GUI.DrawTexture(_drawRect, tex);
        EndClipIfNeeded();
    }

    /// <summary>
    /// Vẽ texture Unity trực tiếp trong hệ toạ độ mGraphics. Dùng cho các
    /// texture được render động (ví dụ Spine) để chúng vẫn tuân theo zoom,
    /// translate và clip của canvas game.
    /// </summary>
    public void drawTexture(Texture texture, int x, int y, int w, int h, int anchor)
    {
        if (texture == null || w <= 0 || h <= 0)
            return;

        int drawW = w * zoomLevel;
        int drawH = h * zoomLevel;
        int drawX = x * zoomLevel + (isTranslate ? translateX : 0);
        int drawY = y * zoomLevel + (isTranslate ? translateY : 0);

        if ((anchor & HCENTER) != 0) drawX -= drawW / 2;
        else if ((anchor & RIGHT) != 0) drawX -= drawW;

        if ((anchor & VCENTER) != 0) drawY -= drawH / 2;
        else if ((anchor & BOTTOM) != 0) drawY -= drawH;

        BeginClipIfNeeded(out int clipOffsetX, out int clipOffsetY);
        try
        {
            _drawRect.Set(drawX - clipOffsetX, drawY - clipOffsetY, drawW, drawH);
            GUI.DrawTexture(_drawRect, texture, ScaleMode.StretchToFill, true);
        }
        finally
        {
            EndClipIfNeeded();
        }
    }

    // fillRect1px — giống fillRect nhưng có offset X
    public void fillRect1px(int x, int y, int w, int h, int offset)
    {
        h *= zoomLevel;
        if (w <= 0 || h <= 0) return;

        x = x * zoomLevel + offset + (isTranslate ? translateX : 0);
        y = y * zoomLevel           + (isTranslate ? translateY : 0);

        Texture2D tex = GetSolidTex(r, g, b, a);

        BeginClipIfNeeded(out int cx, out int cy);
        _drawRect.Set(x - cx, y - cy, w, h);
        GUI.DrawTexture(_drawRect, tex);
        EndClipIfNeeded();
    }

    // ─────────────────────────────────────────────
    // drawRect — 4 fillRect
    // ─────────────────────────────────────────────
    public void drawRect(int x, int y, int w, int h)
    {
        fillRect(x,     y,     w,     1);
        fillRect(x,     y,     1,     h);
        fillRect(x + w, y,     1,     h + 1);
        fillRect(x,     y + h, w + 1, 1);
    }

    public void drawRoundRect(int x, int y, int w, int h, int arcW, int arcH) => drawRect(x, y, w, h);
    public void fillRoundRect(int x, int y, int w, int h, int arcW, int arcH) => fillRect(x, y, w, h);
    // ─────────────────────────────────────────────
    // drawLine
    // ─────────────────────────────────────────────
    public void drawLine(int x1, int y1, int x2, int y2)
    {
        // Đường ngang/dọc: dùng fillRect, không cần rotate
        if (y1 == y2)
        {
            if (x1 > x2) { int t = x1; x1 = x2; x2 = t; }
            fillRect(x1, y1, (x2 - x1) * zoomLevel, zoomLevel);
            return;
        }
        if (x1 == x2)
        {
            if (y1 > y2) { int t = y1; y1 = y2; y2 = t; }
            fillRect(x1, y1, zoomLevel, (y2 - y1) * zoomLevel);
            return;
        }

        // Đường chéo: vẫn cần rotate
        x1 = x1 * zoomLevel + (isTranslate ? translateX : 0);
        y1 = y1 * zoomLevel + (isTranslate ? translateY : 0);
        x2 = x2 * zoomLevel + (isTranslate ? translateX : 0);
        y2 = y2 * zoomLevel + (isTranslate ? translateY : 0);

        Texture2D tex = GetSolidTex(r, g, b, a);

        Vector2 p1  = new Vector2(x1, y1);
        Vector2 p2  = new Vector2(x2, y2);
        Vector2 dir = p2 - p1;
        float   ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        GUIUtility.RotateAroundPivot(ang, p1);

        BeginClipIfNeeded(out int cx, out int cy);
        _drawRect.Set(p1.x - cx, p1.y - cy, dir.magnitude, 1f);
        GUI.DrawTexture(_drawRect, tex);
        EndClipIfNeeded();

        GUIUtility.RotateAroundPivot(-ang, p1);
    }

    // ─────────────────────────────────────────────
    // drawString
    // ─────────────────────────────────────────────
    public void drawString(string s, int x, int y, GUIStyle style)
    {
        x = x * zoomLevel + (isTranslate ? translateX : 0);
        y = y * zoomLevel + (isTranslate ? translateY : 0);

        BeginClipIfNeeded(out int cx, out int cy);
        _drawRect.Set(x - cx, y - cy, ScaleGUI.WIDTH, 100f);
        GUI.Label(_drawRect, s, style);
        EndClipIfNeeded();
    }

    public void drawString(string s, int x, int y, GUIStyle style, int w)
    {
        x = x * zoomLevel + (isTranslate ? translateX : 0);
        y = y * zoomLevel + (isTranslate ? translateY : 0);

        BeginClipIfNeeded(out int cx, out int cy);
        _drawRect.Set(x - cx, y - cy - 4, w, 100f);
        GUI.Label(_drawRect, s, style);
        EndClipIfNeeded();
    }

    // ─────────────────────────────────────────────
    // Image drawing
    // ─────────────────────────────────────────────
    public static int getImageWidth(Image image)  => image.getWidth();
    public static int getImageHeight(Image image) => image.getHeight();

    public void drawImage(Image image, int x, int y, int anchor)
    {
        if (image != null)
            drawRegion(image, 0, 0, getImageWidth(image), getImageHeight(image), 0, x, y, anchor);
    }

    public void drawImage(Image image, int x, int y)
    {
        if (image != null)
            drawRegion(image, 0, 0, getImageWidth(image), getImageHeight(image), 0, x, y, TOP | LEFT);
    }

    public void drawRegion(Image arg0, int x0, int y0, int w0, int h0, int arg5, int x, int y, int arg8)
    {
        x  *= zoomLevel; y  *= zoomLevel;
        x0 *= zoomLevel; y0 *= zoomLevel;
        w0 *= zoomLevel; h0 *= zoomLevel;
        _drawRegion(arg0, x0, y0, w0, h0, arg5, x, y, arg8, w0, h0);
    }

    public void drawRegion(Image image, int xSrc, int ySrc, int wSrc, int hSrc, int transform, int xDest, int yDest, int anchor, int wDest, int hDest)
    {
        xDest *= zoomLevel; yDest *= zoomLevel;
        xSrc  *= zoomLevel; ySrc  *= zoomLevel;
        wSrc  *= zoomLevel; hSrc  *= zoomLevel;
        wDest *= zoomLevel; hDest *= zoomLevel;
        _drawRegion(image, xSrc, ySrc, wSrc, hSrc, transform, xDest, yDest, anchor, wDest, hDest);
    }

    public void _drawRegion(Image image, float x0, float y0, int w, int h, int transform, int x, int y, int anchor)
    {
        _drawRegion(image, x0, y0, w, h, transform, x, y, anchor, w, h);
    }

    public void _drawRegion(Image image, float x0, float y0, int w, int h,
                             int transform, int x, int y, int anchor,
                             float wDest, float hDest)
    {
        if (image == null) return;

        if (isTranslate) { x += translateX; y += translateY; }

        float dw = wDest, dh = hDest;
        float offX = 0f, offY = 0f;

        // Anchor offsets
        if ((anchor & HCENTER) == HCENTER) offX -= dw * 0.5f;
        if ((anchor & VCENTER) == VCENTER) offY -= dh * 0.5f;
        if ((anchor & RIGHT)   == RIGHT)   offX -= dw;
        if ((anchor & BOTTOM)  == BOTTOM)  offY -= dh;

        x += (int)offX;
        y += (int)offY;

        float srcOffX = 0f, srcOffY = 0f;

        // Clip — cắt source region theo tỉ lệ, tránh GUI.BeginGroup overhead
        if (isClip)
        {
            int cx = clipX + (isTranslate ? clipTX : 0);
            int cy = clipY + (isTranslate ? clipTY : 0);

            float ix  = Mathf.Max(x,  cx);
            float iy  = Mathf.Max(y,  cy);
            float ix2 = Mathf.Min(x + dw, cx + clipW);
            float iy2 = Mathf.Min(y + dh, cy + clipH);

            if (ix2 <= ix || iy2 <= iy) return; // Hoàn toàn ngoài clip → bỏ qua

            float ratioX = w / dw;
            float ratioY = h / dh;

            srcOffX = (ix - x) * ratioX;
            srcOffY = (iy - y) * ratioY;
            w  = (int)((ix2 - ix) * ratioX);
            h  = (int)((iy2 - iy) * ratioY);
            x  = (int)ix;
            y  = (int)iy;
            dw = ix2 - ix;
            dh = iy2 - iy;
        }

        float flipX = 1f, flipY = 1f;
        float fOffX = 0f, fOffY = 0f;

        switch (transform)
        {
            case TRANS_MIRROR:      fOffX = dw; flipX = -1f; break;
            case TRANS_MIRROR_ROT180: fOffY = dh; flipY = -1f; break; // actually rot180 = flip both? keep original logic
            case TRANS_ROT180:      fOffX = dw; flipX = -1f; fOffY = dh; flipY = -1f; break;
        }

        bool needRotate = transform == TRANS_ROT90 || transform == TRANS_ROT270
                       || transform == TRANS_MIRROR_ROT270 || transform == TRANS_MIRROR_ROT90;
        if (needRotate)
        {
            matrixBackup      = GUI.matrix;
            size              = new Vector2(dw, dh);
            relativePosition  = new Vector2(x, y);
            UpdatePos(3);

            switch (transform)
            {
                case TRANS_ROT90:            GUIUtility.RotateAroundPivot( 90f, pivot); break;
                case TRANS_ROT270:           GUIUtility.RotateAroundPivot(270f, pivot); break;
                case TRANS_MIRROR_ROT270:    GUIUtility.RotateAroundPivot(270f, pivot); fOffX = dw; flipX = -1f; break;
                case TRANS_MIRROR_ROT90:     GUIUtility.RotateAroundPivot(270f, pivot); fOffY = dh; flipY = -1f; break;
            }
        }

        float texW = image.texture.width;
        float texH = image.texture.height;

        _uvRect.Set(
            (x0 + srcOffX) / texW,
            (texH - h - y0 - srcOffY) / texH,
            (float)w / texW,
            (float)h / texH);

        _drawRect.Set(x + fOffX, y + fOffY, dw * flipX, dh * flipY);

        GUI.DrawTextureWithTexCoords(_drawRect, image.texture, _uvRect);

        if (needRotate)
            GUI.matrix = matrixBackup;
    }

    // ─────────────────────────────────────────────
    // drawImageScale / drawImageSimple
    // ─────────────────────────────────────────────
    public void drawImageScale(Image image, int x, int y, int w, int h, int transform)
    {
        if (image == null) return;
        x *= zoomLevel; y *= zoomLevel;
        w *= zoomLevel; h *= zoomLevel;
        int tx = isTranslate ? translateX : 0;
        int ty = isTranslate ? translateY : 0;
        float fw = (transform != 0) ? -w : w;

        if (isClip)
        {
            int cx = clipX + (isTranslate ? clipTX : 0);
            int cy = clipY + (isTranslate ? clipTY : 0);
            _clipRect.Set(cx, cy, clipW, clipH);
            GUI.BeginGroup(_clipRect);
            _drawRect.Set(x + tx - cx, y + ty - cy, fw, h);
            GUI.DrawTexture(_drawRect, image.texture);
            GUI.EndGroup();
        }
        else
        {
            _drawRect.Set(x + tx, y + ty, fw, h);
            GUI.DrawTexture(_drawRect, image.texture);
        }
    }

    public void drawImageSimple(Image image, int x, int y)
    {
        if (image == null) return;
        _drawRect.Set(x * zoomLevel, y * zoomLevel, image.w, image.h);
        GUI.DrawTexture(_drawRect, image.texture);
    }

    // ─────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────
    private void UpdatePos(int anchor)
    {
        Vector2 v;
        switch (anchor)
        {
            case 3:  v = new Vector2(size.x * 0.5f, size.y * 0.5f); break;
            case 20: v = Vector2.zero; break;
            case 17: v = new Vector2(Screen.width * 0.5f, 0f); break;
            case 24: v = new Vector2(Screen.width, 0f); break;
            case 6:  v = new Vector2(0f, Screen.height * 0.5f); break;
            case 10: v = new Vector2(Screen.width, Screen.height * 0.5f); break;
            case 36: v = new Vector2(0f, Screen.height); break;
            case 33: v = new Vector2(Screen.width * 0.5f, Screen.height); break;
            case 40: v = new Vector2(Screen.width, Screen.height); break;
            default: v = Vector2.zero; break;
        }
        pos  = v + relativePosition;
        float rx = pos.x - size.x * 0.5f;
        float ry = pos.y - size.y * 0.5f;
        pivot.Set(rx + size.x * 0.5f, ry + size.y * 0.5f);
    }



    public static float contrastOverride = 1.00f;

    private static Material _brightnessMat;
    private static Material brightnessMat
    {
        get
        {
            if (_brightnessMat == null)
            {
                Shader shader = Shader.Find("Custom/BrightnessShader");
                if (shader != null)
                {
                    _brightnessMat = new Material(shader);
                }
            }
            if (_brightnessMat != null)
            {
                _brightnessMat.SetColor("_Color", GUI.color);
                _brightnessMat.SetFloat("_Contrast", contrastOverride);
            }
            return _brightnessMat;
        }
    }

    // intersectRect — vẫn giữ lại để tương thích nếu class khác gọi
    public Rect intersectRect(Rect r1, Rect r2)
    {
        float x  = Mathf.Max(r1.x, r2.x);
        float y  = Mathf.Max(r1.y, r2.y);
        float x2 = Mathf.Min(r1.xMax, r2.xMax);
        float y2 = Mathf.Min(r1.yMax, r2.yMax);
        _intersectResult.Set(x, y, Mathf.Max(x2 - x, -30000f), Mathf.Max(y2 - y, -30000f));
        return _intersectResult;
    }
}
