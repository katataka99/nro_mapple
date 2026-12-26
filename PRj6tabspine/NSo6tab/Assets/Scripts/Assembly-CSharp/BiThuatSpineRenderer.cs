using System;
using Spine.Unity;
using UnityEngine;

/// <summary>
/// Renders Bí Thuật 10 as a temporary Spine guardian that follows its caster.
/// GameScr in each W namespace supplies the caster position and attack state.
/// </summary>
public static class BiThuatSpineRenderer
{
    private const string ResourceFolder = "res/spine_tex/skillbithuat/10";
    private const string AssetName = "skill_bithuat10";
    // This effect owns its Unity layer. Its camera must never see another Bí Thuật spine.
    private const int RenderLayer = 25;
    private const int AttackAnimationMilliseconds = 1050;

    private static SkeletonAnimation skeleton;
    private static Camera renderCamera;
    private static RenderTexture renderTexture;
    private static bool active;
    private static int casterId = -1;
    private static long effectEndAt;
    private static long attackAnimationEndAt;
    private static bool casterWasAttacking;
    private static int lastCasterSkillFrame = -1;
    private static string currentAnimation;
    private static bool failed;
    public static bool IsActive => active;
    public static int CasterId => casterId;


    public static void Trigger(int ownerId, int level)
    {
        if (!CharSpineRenderer.IsEnabled)
            return;

        casterId = ownerId;
        active = true;
        casterWasAttacking = false;
        lastCasterSkillFrame = -1;
        attackAnimationEndAt = 0L;
        effectEndAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + GetDurationMilliseconds(level);
        if (EnsureLoaded())
        {

            skeleton.Skeleton.SetToSetupPose();
            currentAnimation = null;
            PlayAnimation("idle", true);
        }
    }

    public static void Draw(mGraphics graphics, int ownerX, int ownerY, int direction, bool ownerAttacking, int ownerSkillFrame)
    {
        if (!active || graphics == null)
            return;

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (now >= effectEndAt)
        {
            active = false;
            casterId = -1;
            effectEndAt = 0L;
            attackAnimationEndAt = 0L;
            casterWasAttacking = false;
            lastCasterSkillFrame = -1;
            return;
        }
        if (!EnsureLoaded())
            return;

        try
        {
            UpdateAnimation(ownerAttacking, ownerSkillFrame, now);
            skeleton.Skeleton.ScaleX = direction == 1 ? 1f : -1f;
            renderCamera.Render();

            graphics.drawTexture(renderTexture, ownerX, ownerY + 75, 343, 277,
                mGraphics.HCENTER | mGraphics.BOTTOM);
        }
        catch (Exception exception)
        {
            Debug.LogError("[BiThuat10] Cannot draw Spine effect: " + exception);
        }
    }

    public static void DrawPreview(mGraphics graphics, int x, int y)
    {
        if (graphics == null || !EnsureLoaded())
            return;
        try
        {
            if (!active)
                PlayAnimation("idle", true);
            renderCamera.Render();

            graphics.drawTexture(renderTexture, x, y, 72, 54,
                mGraphics.HCENTER | mGraphics.VCENTER);
        }
        catch (Exception exception)
        {
            Debug.LogError("[BiThuat10] Cannot draw Spine preview: " + exception);
        }
    }

    private static int GetDurationMilliseconds(int level)
    {
        int safeLevel = Mathf.Clamp(level, 1, 5);
        return 10000 + safeLevel * 5000; // Lv1..Lv5 = 15/20/25/30/35 seconds.
    }

    private static void UpdateAnimation(bool ownerAttacking, int ownerSkillFrame, long now)
    {
        // Looping skills can reset their frame before the guardian's attack finishes.
        // Only accept that reset after the current Spine animation has completed.
        bool attackFinished = currentAnimation != "attack" || now >= attackAnimationEndAt;
        bool startedNewAttack = ownerAttacking &&
            (!casterWasAttacking || (ownerSkillFrame < lastCasterSkillFrame && attackFinished));
        if (startedNewAttack)
        {
            currentAnimation = null;
            PlayAnimation("attack", false);
            attackAnimationEndAt = now + AttackAnimationMilliseconds;
        }
        else if (currentAnimation == "attack" && now >= attackAnimationEndAt)
        {
            PlayAnimation("idle", true);
        }
        casterWasAttacking = ownerAttacking;
        lastCasterSkillFrame = ownerAttacking ? ownerSkillFrame : -1;
    }

    private static void PlayAnimation(string animation, bool loop)
    {
        if (skeleton == null || currentAnimation == animation)
            return;
        skeleton.AnimationState.SetAnimation(0, animation, loop);
        currentAnimation = animation;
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
                throw new InvalidOperationException("Missing skill_bithuat10 atlas, skeleton JSON, or texture.");

            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 1;
            Shader shader = Shader.Find("Spine/Skeleton");
            if (shader == null)
                throw new InvalidOperationException("Shader Spine/Skeleton was not found.");

            Material material = new Material(shader);
            material.name = "BiThuat10 Runtime Material";
            material.mainTexture = texture;
            SpineAtlasAsset atlas = SpineAtlasAsset.CreateRuntimeInstance(atlasText, new[] { material }, true);
            SkeletonDataAsset data = SkeletonDataAsset.CreateRuntimeInstance(skeletonJson, atlas, false, 0.01f);
            data.GetSkeletonData(true);

            skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            skeleton.name = "Bi Thuat 10 Renderer";
            skeleton.gameObject.layer = RenderLayer;
            skeleton.loop = true;
            skeleton.transform.position = Vector3.zero;
            currentAnimation = null;
            PlayAnimation("idle", true);

            renderTexture = new RenderTexture(652, 562, 16, RenderTextureFormat.ARGB32); // Add 60 px width and 50 px height to the camera frame.
            renderTexture.name = "Bi Thuat 10";
            renderTexture.filterMode = FilterMode.Bilinear;
            renderTexture.Create();

            GameObject cameraObject = new GameObject("Bi Thuat 10 Camera");
            renderCamera = cameraObject.AddComponent<Camera>();
            renderCamera.enabled = false;
            renderCamera.orthographic = true;
            // Force 40 px extra field of view on both horizontal sides.
            renderCamera.aspect = 652f / 562f;
            renderCamera.orthographicSize = 8.0f; // Symmetric extra margin for both attack directions.
            // Raise the viewport to keep the upper sword and head inside the frame.
            renderCamera.transform.position = new Vector3(0f, 3.25f, -10f); // Keep upper attack art inside the frame.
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
            Debug.LogError("[BiThuat10] Cannot load Spine effect: " + exception);
            return false;
        }
    }
}
