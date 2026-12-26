using System;
using Spine.Unity;
using UnityEngine;

/// <summary>
/// Runtime bridge between Spine mounts and the legacy IMGUI renderer.
/// Each skeleton is rendered by an isolated camera, then painted by mGraphics.
/// </summary>
public static class BuffalowSpineRenderer
{
    private sealed class MountDefinition
    {
        public readonly int ItemId;
        public readonly int SpineId;
        public readonly string ResourceFolder;
        public readonly string AssetName;
        public readonly float CameraSize;
        public readonly Vector3 CameraPosition;
        public readonly int DrawWidth;
        public readonly int DrawHeight;
        public readonly int PreviewWidth;
        public readonly int PreviewHeight;

        public MountDefinition(int itemId, int spineId, string resourceFolder, string assetName,
            float cameraSize, Vector3 cameraPosition, int drawWidth, int drawHeight,
            int previewWidth, int previewHeight)
        {
            ItemId = itemId;
            SpineId = spineId;
            ResourceFolder = resourceFolder;
            AssetName = assetName;
            CameraSize = cameraSize;
            CameraPosition = cameraPosition;
            DrawWidth = drawWidth;
            DrawHeight = drawHeight;
            PreviewWidth = previewWidth;
            PreviewHeight = previewHeight;
        }
    }

    // The SpineId values must match server-side SpineMount.CLIENT_CODE_BASE + SpineId.
    private static readonly MountDefinition[] mountDefinitions = new MountDefinition[]
    {
        new MountDefinition(1096, 1, "res/spine_tex/pet/pet1036", "Buffalow",
            2.2f, new Vector3(0.07f, 2.163f, -10f), 172, 114, 130, 88),
        new MountDefinition(1097, 2, "res/spine_tex/pet/pet1037", "Racoon",
            2.2f, new Vector3(0.07f, 2.163f, -10f), 172, 114, 130, 88),
        new MountDefinition(1133, 3, "res/spine_tex/pet/pet689", "Fox",
            2.2f, new Vector3(0f, 1.95f, -10f), 172, 114, 130, 88),
        new MountDefinition(1134, 4, "res/spine_tex/pet/pet1121", "ichou",
            3.05f, new Vector3(0f, 2.7f, -10f), 228, 130, 171, 98)
    };

    private const int RenderLayer = 31;
    private static SkeletonAnimation skeleton;
    private static Camera renderCamera;
    private static RenderTexture renderTexture;
    private static string currentAnimation;
    private static bool failed;
    private static int requestedSpineId = 1;
    private static int loadedSpineId = -1;

    public static bool IsSpineMountId(int itemId)
    {
        return GetDefinitionByItemId(itemId) != null;
    }

    public static int GetRiderMountOffsetY(int itemId)
    {
        MountDefinition definition = GetDefinitionByItemId(itemId);
        if (definition == null)
            return 38;
        if (definition.SpineId == 2)
            return 33;
        return definition.SpineId == 3 || definition.SpineId == 4 ? 25 : 38;
    }

    public static int GetRiderDrawOffsetY(int itemId, int horseEffectId)
    {
        MountDefinition definition = GetDefinitionByItemId(itemId);
        if (definition == null)
            definition = GetDefinitionBySpineId(horseEffectId - 30000);
        if (definition == null)
            return 35;
        if (definition.SpineId == 2)
            return 28;
        return definition.SpineId == 3 || definition.SpineId == 4 ? 22 : 35;
    }

    public static bool IsSpineHorseId(int horseEffectId)
    {
        return GetDefinitionBySpineId(horseEffectId - 30000) != null;
    }

    public static bool IsSpineMount(int itemId)
    {
        if (!CharSpineRenderer.IsEnabled)
            return false;

        MountDefinition definition = GetDefinitionByItemId(itemId);
        if (definition == null)
            return false;

        requestedSpineId = definition.SpineId;
        return true;
    }

    public static bool IsSpineHorse(int horseEffectId)
    {
        if (!CharSpineRenderer.IsEnabled)
            return false;

        MountDefinition definition = GetDefinitionBySpineId(horseEffectId - 30000);
        if (definition == null)
            return false;

        requestedSpineId = definition.SpineId;
        return true;
    }

    public static void Draw(mGraphics graphics, int x, int y, int direction, int status)
    {
        if (!CharSpineRenderer.IsEnabled || graphics == null || !EnsureLoaded())
            return;

        MountDefinition definition = GetDefinitionBySpineId(loadedSpineId);
        if (definition == null)
            return;

        string animation = GetAnimation(status);
        if (animation != currentAnimation)
        {
            skeleton.AnimationState.SetAnimation(0, animation, true);
            currentAnimation = animation;
        }

        skeleton.Skeleton.ScaleX = direction == 1 ? 1f : -1f;
        // Rendering per draw keeps nearby riders facing independently.
        renderCamera.Render();

        // The mount's feet stay on (x,y); the rider is painted afterwards.
        graphics.drawTexture(renderTexture, x, y + GetGroundOffsetY(definition), definition.DrawWidth, definition.DrawHeight,
            mGraphics.HCENTER | mGraphics.BOTTOM);
    }

    public static void DrawPreview(mGraphics graphics, int x, int y)
    {
        if (!CharSpineRenderer.IsEnabled || graphics == null || !EnsureLoaded())
            return;

        MountDefinition definition = GetDefinitionBySpineId(loadedSpineId);
        if (definition == null)
            return;

        if (currentAnimation != "idle")
        {
            skeleton.AnimationState.SetAnimation(0, "idle", true);
            currentAnimation = "idle";
        }

        skeleton.Skeleton.ScaleX = 1f;
        renderCamera.Render();
        graphics.drawTexture(renderTexture, x, y, definition.PreviewWidth, definition.PreviewHeight,
            mGraphics.HCENTER | mGraphics.BOTTOM);
    }

    private static MountDefinition GetDefinitionByItemId(int itemId)
    {
        for (int i = 0; i < mountDefinitions.Length; i++)
        {
            if (mountDefinitions[i].ItemId == itemId)
                return mountDefinitions[i];
        }
        return null;
    }

    private static MountDefinition GetDefinitionBySpineId(int spineId)
    {
        for (int i = 0; i < mountDefinitions.Length; i++)
        {
            if (mountDefinitions[i].SpineId == spineId)
                return mountDefinitions[i];
        }
        return null;
    }

    private static int GetGroundOffsetY(MountDefinition definition)
    {
        // Ichou is one pixel lower than Fox so its feet rest exactly on the ground.
        if (definition.SpineId == 4)
            return 6;
        return definition.SpineId == 3 ? 5 : 0;
    }

    private static readonly string[] ichouEffectSlots = new string[]
    {
        // These numbered slots are part of Ichou's lv4 visual effect, not body layers.
        "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "15", "32",
        "fx_body", "fx_body2", "fx_body3", "fx_body4",
        "fx_gold", "fx_gold2", "fx_gold3", "fx_gold4",
        "fx_pearl", "fx_pearl4", "fx_pearl5"
    };

    private static void ApplyMountSkin(SkeletonAnimation target, MountDefinition definition)
    {
        if (definition.SpineId != 4)
        {
            target.Skeleton.SetSkin("lv4");
            return;
        }

        // Ichou's lv4 skin also carries numbered character layers. Those layers are what
        // drew duplicate sprites. Keep the base skin, then copy only the real fx_* slots.
        Spine.Skin baseSkin = target.Skeleton.Data.FindSkin("default");
        Spine.Skin fullEffectSkin = target.Skeleton.Data.FindSkin("lv4");
        if (baseSkin == null || fullEffectSkin == null)
            throw new InvalidOperationException("Ichou is missing its base or effect skin.");

        Spine.Skin cleanSkin = new Spine.Skin("ichou-clean-effects");
        cleanSkin.AddSkin(baseSkin);
        foreach (Spine.Skin.SkinEntry entry in fullEffectSkin.GetAttachments())
        {
            for (int i = 0; i < ichouEffectSlots.Length; i++)
            {
                if (entry.SlotIndex != target.Skeleton.Data.FindSlotIndex(ichouEffectSlots[i]))
                    continue;
                cleanSkin.SetAttachment(entry.SlotIndex, entry.Name, entry.Attachment);
                break;
            }
        }
        target.Skeleton.SetSkin(cleanSkin);
    }

    private static int GetRenderTextureWidth(MountDefinition definition)
    {
        // Ichou needs a wider and higher-resolution buffer for its large lv4 effects.
        return definition.SpineId == 4 ? 780 : 420;
    }

    private static int GetRenderTextureHeight(MountDefinition definition)
    {
        return definition.SpineId == 4 ? 420 : 280;
    }

    private static string GetAnimation(int status)
    {
        if (status == 2 || status == 10)
            return "run";
        if (status == 3 || status == 4 || status == 14)
            return "jump";
        return "idle";
    }

    private static bool EnsureLoaded()
    {
        if (skeleton != null && loadedSpineId == requestedSpineId)
            return true;

        MountDefinition definition = GetDefinitionBySpineId(requestedSpineId);
        if (definition == null)
            return false;

        if (skeleton != null)
        {
            UnityEngine.Object.Destroy(skeleton.gameObject);
            if (renderCamera != null)
                UnityEngine.Object.Destroy(renderCamera.gameObject);
            if (renderTexture != null)
            {
                renderTexture.Release();
                UnityEngine.Object.Destroy(renderTexture);
            }
            skeleton = null;
            renderCamera = null;
            renderTexture = null;
        }
        failed = false;

        try
        {
            TextAsset atlasText = null;
            TextAsset skeletonJson = null;
            TextAsset[] texts = Resources.LoadAll<TextAsset>(definition.ResourceFolder);
            for (int i = 0; i < texts.Length; i++)
            {
                string value = texts[i].text.TrimStart();
                if (value.StartsWith("{")
                    && value.IndexOf("\"skeleton\"", StringComparison.Ordinal) >= 0
                    && value.IndexOf("\"bones\"", StringComparison.Ordinal) >= 0
                    && value.IndexOf("\"animations\"", StringComparison.Ordinal) >= 0)
                    skeletonJson = texts[i];
                else if (value.Contains(definition.AssetName + ".png") && value.Contains("format: RGBA8888"))
                    atlasText = texts[i];
            }

            Texture2D texture = Resources.Load<Texture2D>(definition.ResourceFolder + "/" + definition.AssetName);
            if (atlasText == null || skeletonJson == null || texture == null)
                throw new InvalidOperationException("Missing " + definition.AssetName + " atlas, skeleton JSON, or texture.");
            // Force the resource name to match the first page declared by the atlas.
            // Imported external PNGs may otherwise retain a different Unity object name.
            texture.name = definition.AssetName;
            // Ichou's tightly packed FX regions bleed into their neighbours with Linear filtering.
            texture.filterMode = definition.SpineId == 4 ? FilterMode.Point : FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.anisoLevel = 1;

            Shader shader = Shader.Find("Spine/Skeleton");
            if (shader == null)
                throw new InvalidOperationException("Shader Spine/Skeleton was not found.");

            Material material = new Material(shader);
            material.name = definition.AssetName + " Runtime Material";
            material.mainTexture = texture;
            SpineAtlasAsset atlas = SpineAtlasAsset.CreateRuntimeInstance(
                atlasText, new[] { material }, true);
            if (atlas.GetAtlas() == null)
                throw new InvalidOperationException("Cannot initialize " + definition.AssetName + " atlas.");

            SkeletonDataAsset data = SkeletonDataAsset.CreateRuntimeInstance(
                skeletonJson, atlas, false, 0.01f);
            ConfigureBlendModeMaterials(data, texture, definition.AssetName);
            Spine.SkeletonData skeletonData = data.GetSkeletonData(false);
            if (skeletonData == null)
                throw new InvalidOperationException("Cannot read " + definition.AssetName + " skeleton data.");

            Spine.Animation idleAnimation = skeletonData.FindAnimation("idle");
            if (idleAnimation == null)
                throw new InvalidOperationException("The " + definition.AssetName + " Spine data has no idle animation.");

            skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            if (skeleton == null || !skeleton.valid || skeleton.Skeleton == null || skeleton.AnimationState == null)
                throw new InvalidOperationException("Cannot initialize " + definition.AssetName + " SkeletonAnimation.");

            skeleton.name = definition.AssetName + " Mount Renderer";
            skeleton.gameObject.layer = RenderLayer;
            skeleton.loop = true;
            skeleton.transform.position = Vector3.zero;
            ApplyMountSkin(skeleton, definition);
            skeleton.Skeleton.SetSlotsToSetupPose();
            skeleton.AnimationState.SetAnimation(0, idleAnimation, true);
            currentAnimation = "idle";

            renderTexture = new RenderTexture(GetRenderTextureWidth(definition), GetRenderTextureHeight(definition), 16, RenderTextureFormat.ARGB32);
            renderTexture.name = definition.AssetName + " Mount";
            renderTexture.filterMode = FilterMode.Bilinear;
            renderTexture.Create();

            GameObject cameraObject = new GameObject(definition.AssetName + " Mount Camera");
            renderCamera = cameraObject.AddComponent<Camera>();
            renderCamera.enabled = false;
            renderCamera.orthographic = true;
            renderCamera.orthographicSize = definition.CameraSize;
            renderCamera.transform.position = definition.CameraPosition;
            renderCamera.clearFlags = CameraClearFlags.SolidColor;
            renderCamera.backgroundColor = Color.clear;
            renderCamera.cullingMask = 1 << RenderLayer;
            renderCamera.targetTexture = renderTexture;
            renderCamera.allowHDR = false;
            renderCamera.allowMSAA = false;
            loadedSpineId = requestedSpineId;
            return true;
        }
        catch (Exception exception)
        {
            failed = true;
            Debug.LogError("[Spine Mount] Cannot load " + definition.AssetName + ": " + exception);
            return false;
        }
    }

    private static void ConfigureBlendModeMaterials(SkeletonDataAsset data, Texture2D texture, string assetName)
    {
        Shader additiveShader = Shader.Find("Spine/Blend Modes/Skeleton PMA Additive");
        if (additiveShader == null)
            return;

        Material additive = new Material(additiveShader);
        additive.name = assetName + " Additive FX";
        additive.mainTexture = texture;
        data.blendModeMaterials.applyAdditiveMaterial = true;
        data.blendModeMaterials.RequiresBlendModeMaterials = true;
        data.blendModeMaterials.additiveMaterials.Add(new BlendModeMaterials.ReplacementMaterial {
            pageName = assetName + ".png", material = additive
        });
    }
}