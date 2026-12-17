using Godot;
using HarmonyLib;

using Haruka.Scripts.Cards;
using Haruka.Scripts.Pools;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes.Cards;

[HarmonyPatch(typeof(NCard), "Reload")]
public static class NCardFramePatch
{
    private const string OriginalScaleKey = "haruka_original_frame_scale";
    private const string AppliedScaleKey = "haruka_applied_frame_scale";
    private const string AppliedPositionKey = "haruka_applied_frame_position";
    private const string AppliedOffsetKey = "haruka_applied_frame_offset";
    private const string OriginalMaterialKey = "haruka_original_frame_material";
    private const string MaterialClearedKey = "haruka_frame_material_cleared";

    public static float HarukaScale = 440f / 320f;
    public static float MioScale = 480f / 320f;
    public static float HarukaOffsetY = -10f;
    public static float MioOffsetY = 10f;

    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(NCard __instance, TextureRect? ____frame)
    {
        if (____frame is null ||
            __instance.Model is null ||
            !__instance.IsNodeReady())
        {
            return;
        }

        TextureRect frame = ____frame;

        if (__instance.Model is HarukaCard card &&
            (card.Pool is HarukaCardPool || card.Pool is TokenCardPool))
        {
            float scale = card.IsMioCard ? MioScale : HarukaScale;
            float offsetY = card.IsMioCard ? MioOffsetY : HarukaOffsetY;

            ApplyFrame(frame, scale, offsetY, false);
            return;
        }

        RestoreIfModified(frame);
    }

    private static void ApplyFrame(
        TextureRect frame,
        float scale,
        float offsetY,
        bool clearMaterial)
    {
        if (!frame.HasMeta(OriginalScaleKey))
            frame.SetMeta(OriginalScaleKey, frame.Scale);

        Vector2 appliedScale = Vector2.One * scale;
        frame.Scale = appliedScale;
        frame.SetMeta(AppliedScaleKey, appliedScale);

        ApplyOffset(frame, offsetY);

        if (clearMaterial)
            ClearMaterial(frame);
    }

    private static void ApplyOffset(TextureRect frame, float offsetY)
    {
        Vector2 currentPosition = frame.Position;
        Vector2 basePosition = currentPosition;
        Vector2 newOffset = new Vector2(0f, offsetY);

        if (frame.HasMeta(AppliedPositionKey) &&
            frame.HasMeta(AppliedOffsetKey))
        {
            Vector2 lastPosition =
                frame.GetMeta(AppliedPositionKey).AsVector2();

            if (NearlyEqual(currentPosition, lastPosition))
            {
                Vector2 lastOffset =
                    frame.GetMeta(AppliedOffsetKey).AsVector2();

                basePosition = currentPosition - lastOffset;
            }
        }

        Vector2 newPosition = basePosition + newOffset;
        frame.Position = newPosition;
        frame.SetMeta(AppliedPositionKey, newPosition);
        frame.SetMeta(AppliedOffsetKey, newOffset);
    }

    private static void ClearMaterial(TextureRect frame)
    {
        if (!frame.HasMeta(MaterialClearedKey))
        {
            if (frame.Material is not null)
                frame.SetMeta(OriginalMaterialKey, frame.Material);

            frame.SetMeta(MaterialClearedKey, true);
        }

        frame.Material = null;
    }

    private static void RestoreIfModified(TextureRect frame)
    {
        RestoreScale(frame);
        RestorePosition(frame);
        RestoreMaterial(frame);
    }

    private static void RestoreScale(TextureRect frame)
    {
        if (frame.HasMeta(OriginalScaleKey))
        {
            bool scaleIsStillOurs =
                !frame.HasMeta(AppliedScaleKey) ||
                NearlyEqual(
                    frame.Scale,
                    frame.GetMeta(AppliedScaleKey).AsVector2());

            if (scaleIsStillOurs)
            {
                frame.Scale =
                    frame.GetMeta(OriginalScaleKey).AsVector2();
            }

            frame.RemoveMeta(OriginalScaleKey);
        }

        if (frame.HasMeta(AppliedScaleKey))
            frame.RemoveMeta(AppliedScaleKey);
    }

    private static void RestorePosition(TextureRect frame)
    {
        if (frame.HasMeta(AppliedPositionKey) &&
            frame.HasMeta(AppliedOffsetKey))
        {
            Vector2 lastPosition =
                frame.GetMeta(AppliedPositionKey).AsVector2();

            if (NearlyEqual(frame.Position, lastPosition))
            {
                Vector2 lastOffset =
                    frame.GetMeta(AppliedOffsetKey).AsVector2();

                frame.Position -= lastOffset;
            }
        }

        if (frame.HasMeta(AppliedPositionKey))
            frame.RemoveMeta(AppliedPositionKey);

        if (frame.HasMeta(AppliedOffsetKey))
            frame.RemoveMeta(AppliedOffsetKey);
    }

    private static void RestoreMaterial(TextureRect frame)
    {
        if (!frame.HasMeta(MaterialClearedKey))
            return;

        if (frame.Material is null && frame.HasMeta(OriginalMaterialKey))
        {
            frame.Material = frame.GetMeta(OriginalMaterialKey)
                .AsGodotObject() as Material;
        }

        if (frame.HasMeta(OriginalMaterialKey))
            frame.RemoveMeta(OriginalMaterialKey);

        frame.RemoveMeta(MaterialClearedKey);
    }

    private static bool NearlyEqual(Vector2 a, Vector2 b)
    {
        return (a - b).LengthSquared() <= 0.01f;
    }
}