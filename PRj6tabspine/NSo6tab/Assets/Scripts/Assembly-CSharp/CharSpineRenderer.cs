using System;
using Spine.Unity;
using UnityEngine;

/// <summary>
/// Renders full-character Spine costumes into the legacy mGraphics pipeline.
/// Costume transport codes are kept separate from mount ID_HORSE codes.
/// </summary>
public static class CharSpineRenderer
{
    public const int CostumeCodeBase = 31000;
    private const int CharAnimCode = 31001;
    private const string ResourceFolder = "res/spine_tex/costume/char_anim";
    private const string AssetName = "Char-anim";
    private const int RenderLayer = 30;

    // Imported Kaito Kid artwork is stored in this asset under its legacy skin name.
    private const int KaitoKidItemId = 1131;
    private const string KaitoKidSkin = "Muzan Kibutsuji";

    private static SkeletonAnimation skeleton;
    private static Camera renderCamera;
    private static RenderTexture renderTexture;
    private static string currentAnimation;
    private static bool failed;
    private static int requestedCostumeItemId = 1098;
    private static int currentCostumeItemId = -1;
    private static string requestedClassName;
    private static string currentClassName;
    private static bool requestedHasWeapon;
    private static bool currentHasWeapon;
    private static int lastPreviewRenderFrame = -1;
    private static int nextLoadRetryFrame;

    // Controlled by the Cài đặt checkbox. Defaults to visible on a fresh build.
    public static bool IsEnabled = true;

    public static void SuspendForExternalRender()
    {
        if (skeleton != null)
            skeleton.gameObject.SetActive(false);
    }

    public static bool IsSpineCostume(int transformId)
    {
        int spineId = transformId - CostumeCodeBase;
        return (spineId >= 1 && spineId <= 13) || (spineId >= 25 && spineId <= 35);
    }

    public static int GetItemIdFromTransformCode(int transformId)
    {
        if (!IsSpineCostume(transformId))
            return -1;

        int spineId = transformId - CostumeCodeBase;
        if ((spineId >= 29 && spineId <= 33) || spineId == 35)
            return Char1SpineRenderer.FirstItemId + spineId - 29;
        return 1097 + spineId;
    }

    public static bool IsSpineCostumeItem(int itemId)
    {
        return itemId == 1098 || itemId == 1099 || itemId == 1100 || itemId == 1101 || itemId == 1102 || itemId == 1103 || itemId == 1104 || itemId == 1105 || itemId == 1106 || itemId == 1107 || itemId == 1108 || itemId == 1109 || itemId == 1110 || itemId == 1123 || itemId == 1124 || itemId == 1125 || itemId == KaitoKidItemId || Char1SpineRenderer.IsChar1CostumeItem(itemId) || itemId == NarutoSpineRenderer.ItemId;
    }

    public static bool Draw(
        mGraphics graphics, int x, int y, int direction, int status,
        bool riding, int costumeItemId, bool usingSkill, bool transformOnly,
        string className, bool hasWeapon, bool renderCostume)
    {
        if (!IsEnabled)
            return false;

        requestedCostumeItemId = costumeItemId;
        requestedClassName = className;
        requestedHasWeapon = hasWeapon;
        if (costumeItemId == NarutoSpineRenderer.ItemId)
            return NarutoSpineRenderer.Draw(
                graphics, x, y, direction, status, riding, usingSkill,
                transformOnly, className, hasWeapon, renderCostume);
        if (Char1SpineRenderer.IsChar1CostumeItem(costumeItemId))
            return Char1SpineRenderer.DrawForItem(
                costumeItemId, graphics, x, y, direction, status, riding, usingSkill,
                transformOnly, className, hasWeapon, renderCostume);
        Char1SpineRenderer.SuspendForExternalRender();
        if (graphics == null || !EnsureLoaded())
            return false;

        try
        {
            skeleton.gameObject.SetActive(true);
            if (currentCostumeItemId != requestedCostumeItemId || currentClassName != requestedClassName || currentHasWeapon != requestedHasWeapon)
                ApplyCostumeSkin();
            string animation = GetAnimation(status, riding, usingSkill);
            if (animation != currentAnimation)
            {
                // Skill animations must play once; normal animations keep looping.
                skeleton.AnimationState.SetAnimation(0, animation, !usingSkill);
                currentAnimation = animation;
            }

            skeleton.Skeleton.ScaleX = direction == 1 ? 1f : -1f;
            if (!renderCostume)
                return true;
            renderCamera.Render();
            graphics.drawTexture(renderTexture, x, y + 11, 86, 58,
                mGraphics.HCENTER | mGraphics.BOTTOM);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("[Char-anim] Cannot draw Spine costume: " + exception);
            return false;
        }
    }

    // Draw weapon attachments only.  This pass is called after the mount so
    // weapons and their authored FX remain visible in front of the mount.
    public static bool DrawWeaponOverlay(mGraphics graphics, int x, int y, int direction)
    {
        if (requestedCostumeItemId == NarutoSpineRenderer.ItemId)
            return NarutoSpineRenderer.DrawWeaponOverlay(
                graphics, x, y, direction);
        if (Char1SpineRenderer.IsChar1CostumeItem(requestedCostumeItemId))
            return Char1SpineRenderer.DrawWeaponOverlayForItem(requestedCostumeItemId,
                graphics, x, y, direction);
        Char1SpineRenderer.SuspendForExternalRender();
        if (!IsEnabled || !requestedHasWeapon || graphics == null || !EnsureLoaded())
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
            graphics.drawTexture(renderTexture, x, y + 11, 86, 58,
                mGraphics.HCENTER | mGraphics.BOTTOM);
            skeleton.Skeleton.SetSlotsToSetupPose();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("[Char-anim] Cannot draw weapon overlay: " + exception);
            return false;
        }
    }
    private static string GetAnimation(int status, bool riding, bool usingSkill)
    {
        // During a skill, temporarily leave the ride pose; Draw returns to ride when skillPaint ends.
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

    // Each costume uses the weapon family authored in Char-anim.  Extend this
    // method if a later costume needs another family (bow, fan, flute, etc.).
    // Weapon type is taken from the actual localized class name sent to the client.
    // This avoids relying on the numeric class order, which differs between data sets.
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
        if (name.Contains("kunai")) return "KUNAI";
        if (name.Contains("vuốt") || name.Contains("vuot") || name.Contains("katar")) return "KATAR";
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
                    "Missing Char-anim atlas, skeleton JSON, or texture.");

            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 1;

            Shader shader = Shader.Find("Spine/Skeleton");
            if (shader == null)
                throw new InvalidOperationException(
                    "Shader Spine/Skeleton was not found.");

            Material material = new Material(shader);
            material.name = "Char-anim Runtime Material";
            material.mainTexture = texture;

            SpineAtlasAsset atlas = SpineAtlasAsset.CreateRuntimeInstance(
                atlasText, new[] { material }, true);
            SkeletonDataAsset data = SkeletonDataAsset.CreateRuntimeInstance(
                skeletonJson, atlas, false, 0.01f);
            ConfigureBlendModeMaterials(data, texture);
            Spine.SkeletonData skeletonData = data.GetSkeletonData(true);

            skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            skeleton.name = "Char-anim Costume Renderer";
            skeleton.gameObject.layer = RenderLayer;
            skeleton.loop = true;
            skeleton.AnimationName = "stand";
            skeleton.transform.position = Vector3.zero;
            ApplyCostumeSkin();

            // Weapon skins (especially sword and kunai) extend far sideways.
            // Keep the same vertical framing, but give the camera 50% more width.
            renderTexture = new RenderTexture(
                504, 336, 16, RenderTextureFormat.ARGB32);
            renderTexture.name = "Char-anim Costume";
            renderTexture.filterMode = FilterMode.Bilinear;
            renderTexture.Create();

            GameObject cameraObject = new GameObject("Char-anim Costume Camera");
            renderCamera = cameraObject.AddComponent<Camera>();
            renderCamera.enabled = false;
            renderCamera.orthographic = true;
            // Char-anim's setup bounds start around y=0.22. Keeping the
            // viewport bottom there places the feet exactly on the legacy
            // ground anchor and leaves enough room above the head/hair.
            renderCamera.orthographicSize = 0.95f;
            renderCamera.transform.position = new Vector3(0f, 0.65f, -10f);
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
            failed = false;
            Debug.LogError("[Char-anim] Cannot load Spine costume: " + exception);
            return false;
        }
    }

    private static void ApplyCostumeSkin()
    {
        Spine.SkeletonData data = skeleton.Skeleton.Data;
        string character = requestedCostumeItemId == 1099
            ? "INOSUKE"
            : requestedCostumeItemId == 1100 ? "Nakroth" : requestedCostumeItemId == 1101 ? "ZENITSU" : requestedCostumeItemId == 1102 ? "Violet" : requestedCostumeItemId == 1103 ? "Valhein" : requestedCostumeItemId == 1104 ? "Rengoku Kyoujurou" : requestedCostumeItemId == 1105 ? "Muzan Kibutsuji - final form" : requestedCostumeItemId == 1106 ? "KOKUSHIBO" : requestedCostumeItemId == 1107 ? "TANJIRO" : requestedCostumeItemId == 1108 ? "AKAZA" : requestedCostumeItemId == 1109 ? "YOUNG_RIN" : requestedCostumeItemId == 1110 ? "NEZUKO" : requestedCostumeItemId == 1123 ? "Kanroji Mitsuri" : requestedCostumeItemId == 1124 ? "Shinazugawa Sanemi" : requestedCostumeItemId == 1125 ? "Tokitou Muichirou" : requestedCostumeItemId == KaitoKidItemId ? KaitoKidSkin : "NARUTO3";
        Spine.Skin costumeSkin = new Spine.Skin(character + "_COSTUME");
        AddSkin(costumeSkin, data, "default");
        // Some skins (including Kanroji Mitsuri) have no separate *_COSTUME
        // layer; their body attachments are in the common default skin.
        AddSkinIfPresent(costumeSkin, data, character + "_COSTUME");
        AddSkin(costumeSkin, data, "HEAD_" + character);
        AddSkin(costumeSkin, data, "ARMOR_" + character);
        AddSkin(costumeSkin, data, "LEG_" + character);
        string weaponSkin = GetWeaponSkin();
        if (weaponSkin != null)
            AddSkin(costumeSkin, data, weaponSkin);
        skeleton.Skeleton.SetSkin(costumeSkin);
        skeleton.Skeleton.SetSlotsToSetupPose();
        currentCostumeItemId = requestedCostumeItemId;
        currentClassName = requestedClassName;
        currentHasWeapon = requestedHasWeapon;
    }

    private static void AddSkin(
        Spine.Skin target, Spine.SkeletonData data, string skinName)
    {
        Spine.Skin source = data.FindSkin(skinName);
        if (source == null)
            throw new InvalidOperationException(
                "Missing Char-anim skin: " + skinName);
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
        additive.name = "Char-anim Additive FX";
        additive.mainTexture = texture;
        data.blendModeMaterials.applyAdditiveMaterial = true;
        data.blendModeMaterials.RequiresBlendModeMaterials = true;
        data.blendModeMaterials.additiveMaterials.Add(
            new BlendModeMaterials.ReplacementMaterial {
                pageName = AssetName + ".png",
                material = additive
            });
    }
    // Draw the costume Spine in the equipment preview pane.
    public static void DrawCostumePreview(mGraphics graphics, int x, int y, int costumeItemId)
    {
        if (costumeItemId == NarutoSpineRenderer.ItemId)
        {
            NarutoSpineRenderer.DrawCostumePreview(graphics, x, y);
            return;
        }
        if (Char1SpineRenderer.IsChar1CostumeItem(costumeItemId))
        {
            Char1SpineRenderer.DrawCostumePreviewForItem(costumeItemId, graphics, x, y);
            return;
        }
        Char1SpineRenderer.SuspendForExternalRender();
        requestedCostumeItemId = costumeItemId;
        requestedClassName = null;
        requestedHasWeapon = false;
        if (graphics == null || !EnsureLoaded())
            return;
        try
        {
            skeleton.gameObject.SetActive(true);
            if (currentCostumeItemId != requestedCostumeItemId || currentClassName != requestedClassName || currentHasWeapon != requestedHasWeapon)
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
            graphics.drawTexture(renderTexture, x, y, 150, 100,
                mGraphics.HCENTER | mGraphics.BOTTOM);
        }
        catch (Exception exception)
        {
            Debug.LogError("[Char-anim] Cannot draw costume preview: " + exception);
        }
    }
}
