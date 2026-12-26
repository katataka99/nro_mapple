using System;
using Spine.Unity;
using UnityEngine;

/// <summary>
/// One-shot Spine renderer for Bí Thuật 2. The effect is fixed at the struck target
/// and disappears as soon as its own Spine animation has finished.
/// </summary>
public static class BiThuat2SpineRenderer
{
    private const string ResourceFolder = "res/spine_tex/skillbithuat/2";
    private const string AssetName = "skill_bithuat2";
    // This effect owns its Unity layer. Its camera must never see another Bí Thuật spine.
    private const int RenderLayer = 24;
    private const int EffectDurationMilliseconds = 2900;

    private static SkeletonAnimation skeleton;
    private static Camera renderCamera;
    private static RenderTexture renderTexture;
    private static bool active;
    private static int targetX;
    private static int targetY;
    private static long effectEndAt;
    private static bool failed;
    private static float[] boundsVertexBuffer;

    public static bool IsActive => active;


    public static void Trigger(int x, int y)
    {
        if (!CharSpineRenderer.IsEnabled)
            return;

        targetX = x;
        targetY = y;
        active = true;
        effectEndAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + EffectDurationMilliseconds;
        if (!EnsureLoaded())
            return;

        try
        {

            skeleton.Skeleton.SetToSetupPose();
            string animation = skeleton.Skeleton.Data.Animations.Count > 0
                ? skeleton.Skeleton.Data.Animations.Items[0].Name
                : null;
            if (!string.IsNullOrEmpty(animation))
                skeleton.AnimationState.SetAnimation(0, animation, false);
            skeleton.Update(0f);
            CenterCameraOnSkeleton();
        }
        catch (Exception exception)
        {
            active = false;
            Debug.LogError("[BiThuat2] Cannot start Spine effect: " + exception);
        }
    }

    public static void Draw(mGraphics graphics)
    {
        if (!active || graphics == null)
            return;


        if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() >= effectEndAt)
        {
            active = false;
            effectEndAt = 0L;
            return;
        }
        if (!EnsureLoaded())
            return;

        try
        {
            CenterCameraOnSkeleton();
            renderCamera.Render();
            graphics.drawTexture(renderTexture, targetX, targetY + 55, 288, 288,
                mGraphics.HCENTER | mGraphics.BOTTOM);
        }
        catch (Exception exception)
        {
            Debug.LogError("[BiThuat2] Cannot draw Spine effect: " + exception);
        }
    }

    private static void CenterCameraOnSkeleton()
    {
        float minX;
        float minY;
        float width;
        float height;
        skeleton.Skeleton.GetBounds(out minX, out minY, out width, out height, ref boundsVertexBuffer);
        if (width <= 0f || height <= 0f)
            return;

        const float padding = 1.2f;
        float halfHeight = Mathf.Max((height + padding * 2f) * 0.5f,
            (width + padding * 2f) * 0.5f / renderCamera.aspect);
        renderCamera.orthographicSize = Mathf.Max(halfHeight, 1f);
        renderCamera.transform.position = new Vector3(minX + width * 0.5f, minY + height * 0.5f, -10f);
    }
    private static bool EnsureLoaded()
    {
        if (skeleton != null)
            return true;
        if (failed)
            return false;

        try
        {
            TextAsset atlasText = null;
            TextAsset skeletonJson = null;
            TextAsset[] texts = Resources.LoadAll<TextAsset>(ResourceFolder);
            for (int i = 0; i < texts.Length; i++)
            {
                string value = texts[i].text.TrimStart();
                if (value.StartsWith("{\"skeleton\""))
                    skeletonJson = texts[i];
                else if (value.Contains(AssetName + ".png") && value.Contains("format: RGBA8888"))
                    atlasText = texts[i];
            }

            Texture2D texture = Resources.Load<Texture2D>(ResourceFolder + "/" + AssetName);
            if (atlasText == null || skeletonJson == null || texture == null)
                throw new InvalidOperationException("Missing skill_bithuat2 atlas, skeleton JSON, or texture.");

            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 1;
            Shader shader = Shader.Find("Spine/Skeleton");
            if (shader == null)
                throw new InvalidOperationException("Shader Spine/Skeleton was not found.");

            Material material = new Material(shader);
            material.name = "BiThuat2 Runtime Material";
            material.mainTexture = texture;
            SpineAtlasAsset atlas = SpineAtlasAsset.CreateRuntimeInstance(atlasText, new[] { material }, true);
            SkeletonDataAsset data = SkeletonDataAsset.CreateRuntimeInstance(skeletonJson, atlas, false, 0.01f);
            data.GetSkeletonData(true);

            skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            skeleton.name = "Bi Thuat 2 Renderer";
            skeleton.gameObject.layer = RenderLayer;
            skeleton.loop = false;
            skeleton.transform.position = Vector3.zero;

            renderTexture = new RenderTexture(768, 768, 16, RenderTextureFormat.ARGB32);
            renderTexture.name = "Bi Thuat 2";
            renderTexture.filterMode = FilterMode.Bilinear;
            renderTexture.Create();

            GameObject cameraObject = new GameObject("Bi Thuat 2 Camera");
            renderCamera = cameraObject.AddComponent<Camera>();
            renderCamera.enabled = false;
            renderCamera.orthographic = true;
            renderCamera.aspect = 1f;
            renderCamera.orthographicSize = 1f;
            renderCamera.transform.position = new Vector3(0f, 0f, -10f);
            renderCamera.clearFlags = CameraClearFlags.SolidColor;
            renderCamera.backgroundColor = Color.clear;
            renderCamera.cullingMask = 1 << RenderLayer;
            renderCamera.targetTexture = renderTexture;
            renderCamera.allowHDR = false;
            renderCamera.allowMSAA = false;
            return true;
        }
        catch (Exception exception)
        {
            failed = true;
            Debug.LogError("[BiThuat2] Cannot load Spine effect: " + exception);
            return false;
        }
    }
}