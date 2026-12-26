using System;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

/// <summary>Draws NarutoFX Skill100's purple orb after Kurama fires it at the focused target.</summary>
public static class NarutoOrbProjectileRenderer
{
    private const string Folder = "res/spine_tex/costume/naruto_fx";
    private const string AssetName = "NarutoFX";
    private const int Layer = 27;
    private const float Delay = 0.16f;
    private const float Duration = 0.10f;

    private static SkeletonAnimation skeleton;
    private static Camera camera;
    private static RenderTexture texture;
    private static bool failed;
    private static float[] boundsBuffer;
    private static bool active;
    private static int startX, startY, targetX, targetY;
    private static float startsAt;
    public static float ArrivalTime { get; private set; }

    public static void Launch(int fromX, int fromY, int toX, int toY)
    {
        startX = fromX;
        startY = fromY;
        targetX = toX;
        targetY = toY;
        startsAt = Time.time + Delay;
        ArrivalTime = startsAt + Duration;
        active = true;
    }

    public static void Draw(mGraphics g)
    {
        if (!active || g == null || Time.time < startsAt) return;
        if (Time.time >= ArrivalTime) { active = false; return; }
        if (!EnsureLoaded()) return;

        List<Spine.Slot> hidden = new List<Spine.Slot>();
        List<Spine.Attachment> saved = new List<Spine.Attachment>();
        try
        {
            float linearT = Mathf.InverseLerp(startsAt, ArrivalTime, Time.time);
            skeleton.Skeleton.SetToSetupPose();
            Spine.TrackEntry entry = skeleton.AnimationState.SetAnimation(0, "Skill100", false);
            float animationDuration = Mathf.Max(entry.Animation.Duration, 0.0001f);
            entry.TrackTime = Mathf.Min(linearT * animationDuration, animationDuration - 0.0001f);
            skeleton.Update(0f);
            foreach (Spine.Slot slot in skeleton.Skeleton.Slots)
            {
                if (!slot.Data.Name.Equals("FX/14/leiqiu_1", StringComparison.OrdinalIgnoreCase))
                {
                    hidden.Add(slot);
                    saved.Add(slot.Attachment);
                    slot.Attachment = null;
                }
            }
            CenterCamera();
            camera.Render();
            float t = linearT;
            t = t * t * (3f - 2f * t);
            int x = Mathf.RoundToInt(Mathf.Lerp(startX, targetX, t));
            int y = Mathf.RoundToInt(Mathf.Lerp(startY, targetY, t));
            int orbSize = Mathf.RoundToInt(Mathf.Lerp(34f, 101f, t));
            g.drawTexture(texture, x, y, orbSize, orbSize, mGraphics.HCENTER | mGraphics.VCENTER);
        }
        catch (Exception ex)
        {
            Debug.LogError("[Naruto] Cannot draw focused purple orb: " + ex);
            active = false;
        }
        finally
        {
            for (int i = 0; i < hidden.Count; i++) hidden[i].Attachment = saved[i];
        }
    }

    private static void CenterCamera()
    {
        float x, y, w, h;
        skeleton.Skeleton.GetBounds(out x, out y, out w, out h, ref boundsBuffer);
        if (w <= 0f || h <= 0f) return;
        camera.orthographicSize = Mathf.Max(Mathf.Max(h + 0.2f, w + 0.2f) * 0.5f, 0.25f);
        camera.transform.position = new Vector3(x + w * 0.5f, y + h * 0.5f, -10f);
    }

    private static bool EnsureLoaded()
    {
        if (skeleton != null) return true;
        if (failed) return false;
        try
        {
            TextAsset atlasText = null, jsonText = null;
            TextAsset[] texts = Resources.LoadAll<TextAsset>(Folder);
            for (int i = 0; i < texts.Length; i++)
            {
                string value = texts[i].text.TrimStart();
                if (value.StartsWith("{") && value.Contains("\"animations\"")) jsonText = texts[i];
                else if (value.Contains(AssetName + ".png") && value.Contains("format: RGBA8888")) atlasText = texts[i];
            }
            Texture2D source = Resources.Load<Texture2D>(Folder + "/" + AssetName);
            Shader shader = Shader.Find("Spine/Skeleton");
            if (atlasText == null || jsonText == null || source == null || shader == null)
                throw new InvalidOperationException("Missing NarutoFX atlas/json/texture/shader.");
            source.filterMode = FilterMode.Bilinear;
            Material material = new Material(shader);
            material.mainTexture = source;
            SpineAtlasAsset atlas = SpineAtlasAsset.CreateRuntimeInstance(atlasText, new[] { material }, true);
            SkeletonDataAsset data = SkeletonDataAsset.CreateRuntimeInstance(jsonText, atlas, false, 0.01f);
            data.GetSkeletonData(true);
            skeleton = SkeletonAnimation.NewSkeletonAnimationGameObject(data);
            skeleton.name = "NarutoFX Purple Orb Renderer";
            skeleton.gameObject.layer = Layer;
            skeleton.loop = false;
            texture = new RenderTexture(128, 128, 16, RenderTextureFormat.ARGB32);
            texture.filterMode = FilterMode.Bilinear;
            texture.Create();
            GameObject cameraObject = new GameObject("Naruto Purple Orb Camera");
            camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.aspect = 1f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << Layer;
            camera.targetTexture = texture;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            return true;
        }
        catch (Exception ex)
        {
            failed = true;
            Debug.LogError("[NarutoFX] Cannot load focused purple orb: " + ex);
            return false;
        }
    }
}