using System;
using Spine.Unity;
using UnityEngine;

/// <summary>
/// Renders costumes stored in the separate Char1-anim Spine package.
/// Kept apart from Char-anim so both costume collections can be drawn in
/// the same scene without reloading a shared SkeletonAnimation.
/// </summary>
public static class Char1SpineRenderer
{
    public const int ItemId = 1126;
    public const int FirstItemId = 1126;
    public const int LastItemId = 1132;
    // Kept for players who still have the earlier temporary item id.
    private const int LegacyItemId = 1471;

    public static bool IsChar1CostumeItem(int itemId)
    {
        return ((itemId >= FirstItemId && itemId <= LastItemId && itemId != 1131) ||
            itemId == LegacyItemId);
    }

    private const string ResourceFolder = "res/spine_tex/costume/char1_anim";
    private const string AssetName = "Char1-anim";
    // Layer 30 is reserved for the character costume renderers. They suspend
    // each other immediately before their private camera captures a frame.
    private const int RenderLayer = 30;
    // 21% larger than the standard Char-anim costume, while keeping the
    // bottom anchor on the character's feet.
    private const int RenderWidth = 105;
    private const int RenderHeight = 70;

    private static SkeletonAnimation skeleton;
    private static Camera renderCamera;
    private static RenderTexture renderTexture;
    private static string currentAnimation;
    private static string requestedClassName;
    private static string currentClassName;
    private static bool requestedHasWeapon;
    private static bool currentHasWeapon;
    private static int requestedCostumeItemId = ItemId;
    private static int currentCostumeItemId = -1;
    private static int lastPreviewRenderFrame = -1;

    public static void SuspendForExternalRender()
    {
        if (skeleton != null)
            skeleton.gameObject.SetActive(false);
    }

    public static bool DrawForItem(int costumeItemId,
        mGraphics graphics, int x, int y, int direction, int status,
        bool riding, bool usingSkill, bool transformOnly, string className,
        bool hasWeapon, bool renderCostume)
    {
        requestedCostumeItemId = IsChar1CostumeItem(costumeItemId) ? costumeItemId : ItemId;
        return Draw(graphics, x, y, direction, status, riding, usingSkill,
            transformOnly, className, hasWeapon, renderCostume);
    }
    public static bool Draw(
        mGraphics graphics, int x, int y, int direction, int status,
        bool riding, bool usingSkill, bool transformOnly, string className,
        bool hasWeapon, bool renderCostume)
    {
        requestedCostumeItemId = IsChar1CostumeItem(requestedCostumeItemId) ? requestedCostumeItemId : ItemId;
        requestedClassName = className;
        requestedHasWeapon = hasWeapon;
        CharSpineRenderer.SuspendForExternalRender();
        if (graphics == null || !EnsureLoaded())
            return false;

        try
        {
            skeleton.gameObject.SetActive(true);
            if (currentCostumeItemId != requestedCostumeItemId ||
                currentClassName != requestedClassName ||
                currentHasWeapon != requestedHasWeapon)
                ApplyCostumeSkin();

            string animation = GetAnimation(status, riding, usingSkill);
            if (animation != currentAnimation)
            {
                skeleton.AnimationState.SetAnimation(0, animation, !usingSkill);
                currentAnimation = animation;
            }

            skeleton.Skeleton.ScaleX = direction == 1 ? 1f : -1f;
            if (!renderCostume)
                return true;
            renderCamera.Render();
            graphics.drawTexture(renderTexture, x, y + 11, RenderWidth, RenderHeight,
                mGraphics.HCENTER | mGraphics.BOTTOM);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("[Char1-anim] Cannot draw Spine costume: " + exception);
            return false;
        }
    }

    public static bool DrawWeaponOverlayForItem(int costumeItemId,
        mGraphics graphics, int x, int y, int direction)
    {
        requestedCostumeItemId = IsChar1CostumeItem(costumeItemId) ? costumeItemId : ItemId;
        return DrawWeaponOverlay(graphics, x, y, direction);
    }
    public static bool DrawWeaponOverlay(
        mGraphics graphics, int x, int y, int direction)
    {
        CharSpineRenderer.SuspendForExternalRender();
        if (!requestedHasWeapon || graphics == null || !EnsureLoaded())
            return false;

        try
        {
            skeleton.gameObject.SetActive(true);
            skeleton.Skeleton.ScaleX = direction == 1 ? 1f : -1f;
            foreach (Spine.Slot slot in skeleton.Skeleton.Slots)
            {
                string slotName = slot.Data.Name.ToLowerInvariant();
                bool isWeaponSlot = slotName.Contains("weapon") ||
                    slotName.Contains("glow") || slotName.Contains("fx_wp") ||
                    slotName.StartsWith("wp/");
                if (!isWeaponSlot)
                    slot.Attachment = null;
            }

            renderCamera.Render();
            graphics.drawTexture(renderTexture, x, y + 11, RenderWidth, RenderHeight,
                mGraphics.HCENTER | mGraphics.BOTTOM);
            skeleton.Skeleton.SetSlotsToSetupPose();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("[Char1-anim] Cannot draw weapon overlay: " + exception);
            return false;
        }
    }

    public static void DrawCostumePreviewForItem(int costumeItemId,
        mGraphics graphics, int x, int y)
    {
        requestedCostumeItemId = IsChar1CostumeItem(costumeItemId) ? costumeItemId : ItemId;
        DrawCostumePreview(graphics, x, y);
    }
    public static void DrawCostumePreview(mGraphics graphics, int x, int y)
    {
        requestedClassName = null;
        requestedHasWeapon = false;
        CharSpineRenderer.SuspendForExternalRender();
        if (graphics == null || !EnsureLoaded())
            return;

        try
        {
            skeleton.gameObject.SetActive(true);
            if (currentCostumeItemId != requestedCostumeItemId ||
                currentClassName != requestedClassName ||
                currentHasWeapon != requestedHasWeapon)
                ApplyCostumeSkin();
            if (currentAnimation != "stand")
            {
                skeleton.AnimationState.SetAnimation(0, "stand", true);
                currentAnimation = "stand";
            }
            skeleton.Skeleton.ScaleX = 1f;
            if (lastPreviewRenderFrame != Time.frameCount)
            {
                renderCamera.Render();
                lastPreviewRenderFrame = Time.frameCount;
            }
            graphics.drawTexture(renderTexture, x, y, 182, 121,
                mGraphics.HCENTER | mGraphics.BOTTOM);
        }
        catch (Exception exception)
        {
            Debug.LogError("[Char1-anim] Cannot draw costume preview: " + exception);
        }
    }

    private static string GetAnimation(int status, bool riding, bool usingSkill)
    {
        if (usingSkill)
            return GetSkillAnimation();
        if (riding)
            return "ride";
        if (status == 2 || status == 10)
            return "move";
        if (status == 3)
            return "jump";
        if (status == 4 || status == 14)
            return "fall";
        return "stand";
    }

    private static string GetWeaponFamily()
    {
        if (string.IsNullOrEmpty(requestedClassName))
            return null;

        string name = requestedClassName.ToLowerInvariant();
        if (name.Contains("\u0111ao") || name.Contains("dao")) return "BLADE";
        if (name.Contains("ki\u1ebfm") || name.Contains("kiem")) return "SWORD";
        if (name.Contains("qu\u1ea1t") || name.Contains("quat")) return "FAN";
        if (name.Contains("ti\u00eau") || name.Contains("tieu")) return "SURIKEN";
        if (name.Contains("cung")) return "BOW";
        if (name.Contains("kunai")) return "KUNAI";
        if (name.Contains("vu\u1ed1t") || name.Contains("vuot") || name.Contains("katar")) return "KATAR";
        if (name.Contains("shuriken") || name.Contains("suriken")) return "SURIKEN";
        return null;
    }

    private static string GetSkillAnimation()
    {
        string family = GetWeaponFamily();
        return family == null ? "stand" : "skill_" + family.ToLowerInvariant() + "1";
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
                    "Missing Char1-anim atlas, skeleton JSON, or texture.");

            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 1;
            Shader shader = Shader.Find("Spine/Skeleton");
            if (shader == null)
                throw new InvalidOperationException("Shader Spine/Skeleton was not found.");

            Material material = new Material(shader);
            material.name = "Char1-anim Runtime Material";
            material.mainTexture = texture;
            SpineAtlasAsset atlas = SpineAtlasAsset.CreateRuntimeInstance(
                atlasText, new[] { material }, true);
            SkeletonDataAsset data = SkeletonDataAsset.CreateRuntimeInstance(
                skeletonJson, atlas, false, 0.01f);
            ConfigureBlendModeMaterials(data, texture);

            skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            skeleton.name = "Char1-anim Costume Renderer";
            skeleton.gameObject.layer = RenderLayer;
            skeleton.loop = true;
            skeleton.AnimationName = "stand";
            skeleton.transform.position = Vector3.zero;
            ApplyCostumeSkin();

            renderTexture = new RenderTexture(
                504, 336, 16, RenderTextureFormat.ARGB32);
            renderTexture.name = "Char1-anim Costume";
            renderTexture.filterMode = FilterMode.Bilinear;
            renderTexture.Create();

            GameObject cameraObject = new GameObject("Char1-anim Costume Camera");
            renderCamera = cameraObject.AddComponent<Camera>();
            renderCamera.enabled = false;
            renderCamera.orthographic = true;
            renderCamera.orthographicSize = 1.25f;
            renderCamera.transform.position = new Vector3(0f, 0.85f, -10f);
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
            Debug.LogError("[Char1-anim] Cannot load Spine costume: " + exception);
            return false;
        }
    }

    private static void ApplyCostumeSkin()
    {
        Spine.SkeletonData data = skeleton.Skeleton.Data;
        string skinKey = GetSkinKey(requestedCostumeItemId);
        Spine.Skin costumeSkin = new Spine.Skin(skinKey + "_COSTUME");
        AddSkin(costumeSkin, data, "default");
        AddSkinIfPresent(costumeSkin, data, skinKey + "_COSTUME");
        AddSkin(costumeSkin, data, "HEAD_" + skinKey);
        AddSkin(costumeSkin, data, "ARMOR_" + skinKey);
        AddSkin(costumeSkin, data, "LEG_" + skinKey);
        string weaponSkin = GetWeaponSkin();
        if (weaponSkin != null)
            AddSkin(costumeSkin, data, weaponSkin);
        skeleton.Skeleton.SetSkin(costumeSkin);
        skeleton.Skeleton.SetSlotsToSetupPose();
        currentCostumeItemId = requestedCostumeItemId;
        currentClassName = requestedClassName;
        currentHasWeapon = requestedHasWeapon;
    }

    private static string GetSkinKey(int itemId)
    {
        switch (itemId)
        {
            case 1126:
            case 1471:
                return "B8";
            case 1127:
                return "G_MIDAUTUMN";
            case 1128:
                return "B_RONIN";
            case 1129:
                return "B_QUOCKHANH";
            case 1130:
                return "G_QUOCKHANH";
            case 1132:
                return "G8";
            default:
                return "B8";
        }
    }
    private static void AddSkin(
        Spine.Skin target, Spine.SkeletonData data, string skinName)
    {
        Spine.Skin source = data.FindSkin(skinName);
        if (source == null)
            throw new InvalidOperationException(
                "Missing Char1-anim skin: " + skinName);
        target.AddSkin(source);
    }

    private static void AddSkinIfPresent(
        Spine.Skin target, Spine.SkeletonData data, string skinName)
    {
        Spine.Skin source = data.FindSkin(skinName);
        if (source != null)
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
        additive.name = "Char1-anim Additive FX";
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
