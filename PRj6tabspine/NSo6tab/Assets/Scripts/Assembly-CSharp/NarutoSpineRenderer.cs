using System;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

/// <summary>
/// Renders the standalone Naruto Spine costume used by item 1122.
/// NarutoFX is a separate hit-effect skeleton and is intentionally not loaded here.
/// </summary>
public static class NarutoSpineRenderer
{
    public const int ItemId = 1122;

    private const string ResourceFolder = "res/spine_tex/costume/naruto";
    private const string AssetName = "Naruto";
    private const float SkillDuration = 0.80f;
    // Separate layer prevents Naruto camera from capturing another costume Spine.
    private const int RenderLayer = 29;

    private static SkeletonAnimation skeleton;
    private static Camera renderCamera;
    private static RenderTexture renderTexture;
    private static RenderTexture skillRenderTexture;
    private static string currentAnimation;
    private static string requestedClassName;
    private static string currentClassName;
    private static bool requestedHasWeapon;
    private static bool currentHasWeapon;
    private static bool requestedSageMode;
    private static bool currentSageMode;
    private static bool wasUsingSkill;

    private static float pendingAttackUntil;
    private static int pendingAttackSkillId;

    private static float skillEndTime;
    private static int lastPreviewRenderFrame = -1;

    public static void ArmPendingAttack(int skillId)
    {
        pendingAttackSkillId = skillId;
        pendingAttackUntil = Time.realtimeSinceStartup + 1.5f;
    }

    public static bool ConsumePendingAttack(out int skillId)
    {
        skillId = 0;
        if (pendingAttackUntil <= 0f || Time.realtimeSinceStartup > pendingAttackUntil)
        {
            pendingAttackUntil = 0f;
            pendingAttackSkillId = 0;
            return false;
        }
        skillId = pendingAttackSkillId;
        pendingAttackUntil = 0f;
        pendingAttackSkillId = 0;
        return true;
    }

    public static void CancelPendingAttack()
    {
        pendingAttackUntil = 0f;
        pendingAttackSkillId = 0;
    }
    public static void TriggerSkill()
    {
        skillEndTime = Time.time + SkillDuration;
        wasUsingSkill = true;
        currentAnimation = null;
    }


    public static void CancelAttackPose()
    {
        skillEndTime = 0f;
        wasUsingSkill = false;
        if (currentAnimation == "Skill100")
            currentAnimation = null;
    }

    public static bool Draw(
        mGraphics graphics, int x, int y, int direction, int status,
        bool riding, bool usingSkill, bool transformOnly,
        string className, bool hasWeapon, bool renderCostume)
    {
        requestedClassName = className;
        requestedHasWeapon = hasWeapon;
        if (usingSkill && !wasUsingSkill)
        {
            skillEndTime = Time.time + SkillDuration;
        }
        wasUsingSkill = usingSkill;
        bool skillActive = usingSkill || Time.time < skillEndTime;
        // transformOnly carries persistent Sage Mode. Skill100 is reserved
        // for skill 86 and must not control the Hiennhan skin.
        requestedSageMode = transformOnly;
        if (graphics == null || !EnsureLoaded())
            return false;

        try
        {
            if (currentClassName != requestedClassName ||
                currentHasWeapon != requestedHasWeapon ||
                currentSageMode != requestedSageMode)
                ApplySkin();

            string animation = GetAnimation(status, riding, skillActive);
            if (animation != currentAnimation)
            {
Spine.TrackEntry entry = skeleton.AnimationState.SetAnimation(0, animation, !skillActive);
                float playbackDuration = SkillDuration;
                if (skillActive && entry.Animation != null && playbackDuration > 0f)
                    entry.TimeScale = Mathf.Max(1f, entry.Animation.Duration / playbackDuration);
                currentAnimation = animation;
            }

            skeleton.Skeleton.ScaleX = direction == 1 ? -1f : 1f;
            if (!renderCostume)
                return true;

            ConfigureCamera(skillActive, direction);
            // Skill100 contains a straight projectile; the target impact is drawn separately.
            RenderCurrentFrame(skillActive);
            if (skillActive)
            {
                // Keep the skeleton origin on the character after shifting the
                // skill camera toward the actual Skill100 travel direction.
                int skillDrawX = direction == 1 ? x + 393 : x - 393;
                graphics.drawTexture(skillRenderTexture, skillDrawX, y + 31, 1124, 198,
                    mGraphics.HCENTER | mGraphics.BOTTOM);
                return true;
            }
            int drawOffsetY = currentAnimation == "Run" ? 15 : 11;
            graphics.drawTexture(renderTexture, x, y + drawOffsetY, 86, 58,
                mGraphics.HCENTER | mGraphics.BOTTOM);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("[Naruto] Cannot draw Spine costume: " + exception);
            return false;
        }
    }

    public static bool DrawWeaponOverlay(
        mGraphics graphics, int x, int y, int direction)
    {
        if (!requestedHasWeapon || graphics == null || !EnsureLoaded())
            return false;

        try
        {
            skeleton.Skeleton.ScaleX = direction == 1 ? -1f : 1f;
            foreach (Spine.Slot slot in skeleton.Skeleton.Slots)
            {
                string name = slot.Data.Name.ToLowerInvariant();
                bool isWeapon = name.Contains("weapon") ||
                    name.Contains("glow") || name.StartsWith("wp/") ||
                    name.Contains("fx_wp") || name.Contains("bladelv") ||
                    name.Contains("swordlv") || name.Contains("kunailv") ||
                    name.Contains("surikenlv") || name.Contains("bowlv") ||
                    name.Contains("fanlv") || name.Contains("flutelv") ||
                    name.Contains("katarlv") || name.Contains("kunaihand");
                if (!isWeapon)
                    slot.Attachment = null;
            }

            renderCamera.Render();
            int drawOffsetY = currentAnimation == "Run" ? 15 : 11;
            graphics.drawTexture(renderTexture, x, y + drawOffsetY, 86, 58,
                mGraphics.HCENTER | mGraphics.BOTTOM);
            skeleton.Skeleton.SetSlotsToSetupPose();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("[Naruto] Cannot draw weapon overlay: " + exception);
            return false;
        }
    }

    public static void DrawCostumePreview(
        mGraphics graphics, int x, int y)
    {
        requestedClassName = null;
        requestedHasWeapon = false;
        requestedSageMode = false;
        if (graphics == null || !EnsureLoaded())
            return;

        try
        {
            if (currentClassName != requestedClassName ||
                currentHasWeapon ||
                currentSageMode != requestedSageMode)
                ApplySkin();
            if (currentAnimation != "Idle")
            {
                skeleton.AnimationState.SetAnimation(0, "Idle", true);
                currentAnimation = "Idle";
            }
            skeleton.Skeleton.ScaleX = 1f;
            if (lastPreviewRenderFrame != Time.frameCount)
            {
                renderCamera.Render();
                lastPreviewRenderFrame = Time.frameCount;
            }
            graphics.drawTexture(renderTexture, x, y, 150, 100,
                mGraphics.HCENTER | mGraphics.BOTTOM);
        }
        catch (Exception exception)
        {
            Debug.LogError("[Naruto] Cannot draw costume preview: " + exception);
        }
    }

    private static void RenderCurrentFrame(bool hideAttackEffects)
    {
        if (!hideAttackEffects)
        {
            renderCamera.Render();
            return;
        }

        // Keep Kurama's casting pose but suppress the straight projectile and embedded impact.
        // NarutoHitSpineRenderer places Skill101 directly on the focused target.
        List<Spine.Slot> hiddenSlots = new List<Spine.Slot>();
        List<Spine.Attachment> hiddenAttachments = new List<Spine.Attachment>();
        foreach (Spine.Slot slot in skeleton.Skeleton.Slots)
        {
            string name = slot.Data.Name;
            if (name.StartsWith("FX/13/", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("FX/14/", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("FX/15/", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("Eff_kill", StringComparison.OrdinalIgnoreCase))
            {
                hiddenSlots.Add(slot);
                hiddenAttachments.Add(slot.Attachment);
                slot.Attachment = null;
            }
        }
        renderCamera.Render();
        for (int i = 0; i < hiddenSlots.Count; i++)
            hiddenSlots[i].Attachment = hiddenAttachments[i];
    }
    private static string GetAnimation(int status, bool riding, bool usingSkill)
    {
        if (usingSkill)
            return "Skill100";
        if (riding)
            return "ride";
        if (status == 2 || status == 10)
            return "Run";
        if (status == 3)
            return "Jump_Down";
        if (status == 4 || status == 14)
            return "Jump_Falling";
        return "Idle";
    }

    private static void ConfigureCamera(bool skillActive, int direction)
    {
        // Skill100 uses a 1124x198 viewport: 100 extra pixels behind for the tails
        // and another 30 pixels above, while retaining the previous lower edge.
        // Shift half of the added world width toward the facing direction so the
        // actor anchor stays stable while the extra width remains in front.
        renderCamera.orthographicSize = skillActive ? 8.61667f : 2.65625f;
        renderCamera.aspect = skillActive ? 1124f / 198f : 86f / 58f;
        // Skill100 projectiles travel toward negative local X and are
        // mirrored by ScaleX when direction == 1.
        float frontX = direction == 1 ? 34.218f : -34.218f;
        renderCamera.transform.position = skillActive
            ? new Vector3(frontX, 5.92593f, -10f)
            : new Vector3(0f, 1.70625f, -10f);
        renderCamera.targetTexture = skillActive ? skillRenderTexture : renderTexture;
    }

    private static string GetWeaponFamily()
    {
        if (string.IsNullOrEmpty(requestedClassName))
            return null;

        string name = requestedClassName.ToLowerInvariant();
        if (name.Contains("đao") || name.Contains("dao")) return "BLADE";
        if (name.Contains("kiếm") || name.Contains("kiem")) return "SWORD";
        if (name.Contains("quạt") || name.Contains("quat")) return "FAN";
        if (name.Contains("tiêu") || name.Contains("tieu")) return "SURIKEN";
        if (name.Contains("cung")) return "BOW";
        if (name.Contains("sáo") || name.Contains("sao") ||
            name.Contains("flute")) return "FLUTE";
        if (name.Contains("kunai")) return "KUNAI";
        if (name.Contains("vuốt") || name.Contains("vuot") ||
            name.Contains("katar")) return "KATAR";
        if (name.Contains("shuriken") || name.Contains("suriken"))
            return "SURIKEN";
        return null;
    }

    private static string GetWeaponSkin()
    {
        string family = GetWeaponFamily();
        return !requestedHasWeapon || family == null
            ? null
            : "WEAPON_" + family + "_11_lv3";
    }

    private static bool EnsureLoaded()
    {
        if (skeleton != null)
            return true;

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
                else if (value.Contains(AssetName + ".png") &&
                         value.Contains("format: RGBA8888"))
                    atlasText = texts[i];
            }

            Texture2D texture = Resources.Load<Texture2D>(
                ResourceFolder + "/" + AssetName);
            if (atlasText == null || skeletonJson == null || texture == null)
                throw new InvalidOperationException(
                    "Missing Naruto atlas, skeleton JSON, or texture.");

            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 1;

            Shader shader = Shader.Find("Spine/Skeleton");
            if (shader == null)
                throw new InvalidOperationException(
                    "Shader Spine/Skeleton was not found.");

            Material material = new Material(shader);
            material.name = "Naruto Runtime Material";
            material.mainTexture = texture;

            SpineAtlasAsset atlas = SpineAtlasAsset.CreateRuntimeInstance(
                atlasText, new[] { material }, true);
            SkeletonDataAsset data = SkeletonDataAsset.CreateRuntimeInstance(
                skeletonJson, atlas, false, 0.01f);
            ConfigureBlendModeMaterials(data, texture);
            data.GetSkeletonData(true);

            skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            skeleton.name = "Naruto Costume Renderer";
            skeleton.gameObject.layer = RenderLayer;
            skeleton.loop = true;
            skeleton.AnimationName = "Idle";
            skeleton.transform.position = Vector3.zero;
            ApplySkin();

            renderTexture = new RenderTexture(
                504, 336, 16, RenderTextureFormat.ARGB32);
            renderTexture.name = "Naruto Costume";
            renderTexture.filterMode = FilterMode.Bilinear;
            renderTexture.Create();

            // Dedicated wide target prevents Skill100 from being stretched and blurred.
            skillRenderTexture = new RenderTexture(
                2248, 396, 16, RenderTextureFormat.ARGB32);
            skillRenderTexture.name = "Naruto Skill100 Wide";
            skillRenderTexture.filterMode = FilterMode.Bilinear;
            skillRenderTexture.useMipMap = false;
            skillRenderTexture.autoGenerateMips = false;
            skillRenderTexture.Create();

            GameObject cameraObject = new GameObject("Naruto Costume Camera");
            renderCamera = cameraObject.AddComponent<Camera>();
            renderCamera.enabled = false;
            renderCamera.orthographic = true;
            // Shift the viewport downward to retain long weapon attachments below the character.
            renderCamera.orthographicSize = 2.65625f;
            renderCamera.transform.position = new Vector3(0f, 1.70625f, -10f);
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
            Debug.LogError("[Naruto] Cannot load Spine costume: " + exception);
            return false;
        }
    }

    private static void ApplySkin()
    {
        Spine.SkeletonData data = skeleton.Skeleton.Data;
        Spine.Skin skin = new Spine.Skin("NARUTO_COSTUME");
        AddSkin(skin, data, "default");
        AddSkin(skin, data, requestedSageMode ? "Hiennhan" : "Normal");
        string weaponSkin = GetWeaponSkin();
        if (weaponSkin != null)
            AddSkin(skin, data, weaponSkin);
        skeleton.Skeleton.SetSkin(skin);
        skeleton.Skeleton.SetSlotsToSetupPose();
        currentClassName = requestedClassName;
        currentHasWeapon = requestedHasWeapon;
        currentSageMode = requestedSageMode;
    }

    private static void AddSkin(
        Spine.Skin target, Spine.SkeletonData data, string skinName)
    {
        Spine.Skin source = data.FindSkin(skinName);
        if (source == null)
            throw new InvalidOperationException(
                "Missing Naruto skin: " + skinName);
        target.AddSkin(source);
    }

    private static void ConfigureBlendModeMaterials(
        SkeletonDataAsset data, Texture2D texture)
    {
        Shader additiveShader =
            Shader.Find("Spine/Blend Modes/Skeleton PMA Additive");
        if (additiveShader == null)
            return;

        Material additive = new Material(additiveShader);
        additive.name = "Naruto Additive FX";
        additive.mainTexture = texture;
        data.blendModeMaterials.applyAdditiveMaterial = true;
        data.blendModeMaterials.RequiresBlendModeMaterials = true;
        data.blendModeMaterials.additiveMaterials.Add(
            new BlendModeMaterials.ReplacementMaterial {
                pageName = AssetName + ".png",
                material = additive
            });
    }
}
