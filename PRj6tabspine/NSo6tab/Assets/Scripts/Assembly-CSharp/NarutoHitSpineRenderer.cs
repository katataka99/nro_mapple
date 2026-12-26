using System;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

/// <summary>
/// NarutoFX impact drawn at targets damaged while the local item 1122 skill is active.
/// </summary>
public static class NarutoHitSpineRenderer
{
    private const string ResourceFolder = "res/spine_tex/costume/naruto_fx";
    private const string AssetName = "NarutoFX";
    private const string HitAnimation = "Skill101";
    private const int RenderLayer = 28;
    private const float HitDuration = 1.20f;
    private const int MaxConcurrentEffects = 10;

    private sealed class HitEffect
    {
        public int x;
        public int y;
        public int targetType;
        public int targetId;
        public float startsAt;
        public float expiresAt;
    }

    private static readonly List<HitEffect> activeEffects = new List<HitEffect>();
    private static readonly HashSet<long> expectedTargets = new HashSet<long>();
    private static SkeletonAnimation skeleton;
    private static Camera renderCamera;
    private static RenderTexture renderTexture;
    private static float armedUntil;
    private static int armedTargetType = -1;
    private static int armedTargetId = -1;
    private static bool failed;
    private static float[] boundsVertexBuffer;

    public static void ArmSkillWindow(int targetType, int targetId)
    {
        expectedTargets.Clear();
        RegisterExpectedTarget(targetType, targetId);
        armedTargetType = targetType;
        armedTargetId = targetId;
        armedUntil = Time.time + 4.00f;
    }

    public static void RegisterExpectedTarget(int targetType, int targetId)
    {
        expectedTargets.Add(((long)targetType << 32) | (uint)targetId);
    }

    public static void TriggerIfArmed(int targetType, int targetId, int x, int y)
    {
        if (Time.time > armedUntil ||
            !expectedTargets.Contains(((long)targetType << 32) | (uint)targetId) ||
            !CharSpineRenderer.IsEnabled || !EnsureLoaded())
            return;

        float now = Time.time;
        activeEffects.RemoveAll(effect => effect.targetType == targetType && effect.targetId == targetId);
        activeEffects.RemoveAll(effect => effect.expiresAt <= now);
        while (activeEffects.Count >= MaxConcurrentEffects)
            activeEffects.RemoveAt(0);
        float startsAt = Mathf.Max(now, NarutoOrbProjectileRenderer.ArrivalTime);
        activeEffects.Add(new HitEffect { x = x, y = y, targetType = targetType, targetId = targetId, startsAt = startsAt,
            expiresAt = startsAt + HitDuration });


    }

    public static void Draw(mGraphics graphics)
    {
        if (graphics == null || activeEffects.Count == 0)
            return;

        float now = Time.time;
        activeEffects.RemoveAll(effect => effect.expiresAt <= now);
        if (activeEffects.Count == 0 || !EnsureLoaded())
            return;

        try
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                HitEffect effect = activeEffects[i];
                if (now < effect.startsAt) continue;

                skeleton.Skeleton.SetToSetupPose();
                Spine.TrackEntry entry = skeleton.AnimationState.SetAnimation(0, HitAnimation, false);
                entry.TrackTime = Mathf.Clamp(now - effect.startsAt, 0f, HitDuration);
                skeleton.Update(0f);

                // Skill101 also contains the purple projectile slot. At the target,
                // render only FX/13: the orange damage explosion.
                foreach (Spine.Slot slot in skeleton.Skeleton.Slots)
                {
                    if (!slot.Data.Name.Equals("FX/13/1", StringComparison.OrdinalIgnoreCase))
                        slot.Attachment = null;
                }

                CenterCameraOnSkeleton();
                renderCamera.Render();
                graphics.drawTexture(renderTexture, effect.x, effect.y - 42, 180, 180,
                    mGraphics.HCENTER | mGraphics.VCENTER);
            }
        }
        catch (Exception exception)
        {
            Debug.LogError("[NarutoFX] Cannot draw target impact: " + exception);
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

        const float padding = 0.45f;
        float halfHeight = Mathf.Max((height + padding * 2f) * 0.5f,
            (width + padding * 2f) * 0.5f / renderCamera.aspect);
        renderCamera.orthographicSize = Mathf.Max(halfHeight, 1f);
        renderCamera.transform.position = new Vector3(
            minX + width * 0.5f, minY + height * 0.5f, -10f);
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
                if (value.StartsWith("{") && value.Contains("\"skeleton\"") && value.Contains("\"animations\""))
                    skeletonJson = texts[i];
                else if (value.Contains(AssetName + ".png") && value.Contains("format: RGBA8888"))
                    atlasText = texts[i];
            }

            Texture2D texture = Resources.Load<Texture2D>(ResourceFolder + "/" + AssetName);
            if (atlasText == null || skeletonJson == null || texture == null)
                throw new InvalidOperationException("Missing NarutoFX resource(s): atlas=" + (atlasText != null) + ", json=" + (skeletonJson != null) + ", texture=" + (texture != null) + ".");

            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 1;
            Shader shader = Shader.Find("Spine/Skeleton");
            if (shader == null)
                throw new InvalidOperationException("Shader Spine/Skeleton was not found.");

            Material material = new Material(shader);
            material.name = "NarutoFX Runtime Material";
            material.mainTexture = texture;
            SpineAtlasAsset atlas = SpineAtlasAsset.CreateRuntimeInstance(
                atlasText, new[] { material }, true);
            SkeletonDataAsset data = SkeletonDataAsset.CreateRuntimeInstance(
                skeletonJson, atlas, false, 0.01f);
            data.GetSkeletonData(true);

            skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            skeleton.name = "Naruto Target Hit Renderer";
            skeleton.gameObject.layer = RenderLayer;
            skeleton.loop = false;
            skeleton.transform.position = Vector3.zero;

            renderTexture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            renderTexture.name = "Naruto Target Hit";
            renderTexture.filterMode = FilterMode.Bilinear;
            renderTexture.Create();

            GameObject cameraObject = new GameObject("Naruto Target Hit Camera");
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
            Debug.LogError("[NarutoFX] Cannot load target impact: " + exception);
            return false;
        }
    }
}
