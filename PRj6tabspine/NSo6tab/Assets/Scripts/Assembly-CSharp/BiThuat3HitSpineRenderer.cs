using System;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

/// <summary>
/// One-shot hit Spine for every monster damaged by Bí Thuật 3.
/// </summary>
public static class BiThuat3HitSpineRenderer
{
    private const string ResourceFolder = "res/spine_tex/skillbithuat/3/bullet";
    private const string AssetName = "bullet_skill3";
    private const int RenderLayer = 27;
    private const int EffectDurationMilliseconds = 1300;
    private const int MaxConcurrentEffects = 3;

    private sealed class HitEffect
    {
        public int x;
        public int y;
        public long expiresAt;
    }

    private static readonly List<HitEffect> activeEffects = new List<HitEffect>();
    private static SkeletonAnimation skeleton;
    private static Camera renderCamera;
    private static RenderTexture renderTexture;
    private static bool failed;
    private static float[] boundsVertexBuffer;

    public static void Trigger(int x, int y)
    {
        if (!CharSpineRenderer.IsEnabled || !EnsureLoaded())
            return;

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        activeEffects.RemoveAll(effect => effect.expiresAt <= now);
        while (activeEffects.Count >= MaxConcurrentEffects)
            activeEffects.RemoveAt(0);
        activeEffects.Add(new HitEffect { x = x, y = y, expiresAt = now + EffectDurationMilliseconds });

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
            activeEffects.Clear();
            Debug.LogError("[BiThuat3Hit] Cannot start Spine effect: " + exception);
        }
    }

    public static void Draw(mGraphics graphics)
    {
        if (graphics == null || activeEffects.Count == 0)
            return;

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        activeEffects.RemoveAll(effect => effect.expiresAt <= now);
        if (activeEffects.Count == 0 || !EnsureLoaded())
            return;

        try
        {
            CenterCameraOnSkeleton();
            renderCamera.Render();
            for (int i = 0; i < activeEffects.Count; i++)
            {
                HitEffect effect = activeEffects[i];
                graphics.drawTexture(renderTexture, effect.x, effect.y + 24, 180, 180,
                    mGraphics.HCENTER | mGraphics.BOTTOM);
            }
        }
        catch (Exception exception)
        {
            Debug.LogError("[BiThuat3Hit] Cannot draw Spine effect: " + exception);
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
                throw new InvalidOperationException("Missing bullet_skill3 atlas, skeleton JSON, or texture.");

            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 1;
            Shader shader = Shader.Find("Spine/Skeleton");
            if (shader == null)
                throw new InvalidOperationException("Shader Spine/Skeleton was not found.");

            Material material = new Material(shader);
            material.name = "BiThuat3 Hit Runtime Material";
            material.mainTexture = texture;
            SpineAtlasAsset atlas = SpineAtlasAsset.CreateRuntimeInstance(atlasText, new[] { material }, true);
            SkeletonDataAsset data = SkeletonDataAsset.CreateRuntimeInstance(skeletonJson, atlas, false, 0.01f);
            data.GetSkeletonData(true);

            skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            skeleton.name = "Bi Thuat 3 Hit Renderer";
            skeleton.gameObject.layer = RenderLayer;
            skeleton.loop = false;
            skeleton.transform.position = Vector3.zero;

            renderTexture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            renderTexture.name = "Bi Thuat 3 Hit";
            renderTexture.filterMode = FilterMode.Bilinear;
            renderTexture.Create();

            GameObject cameraObject = new GameObject("Bi Thuat 3 Hit Camera");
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
            Debug.LogError("[BiThuat3Hit] Cannot load Spine effect: " + exception);
            return false;
        }
    }
}