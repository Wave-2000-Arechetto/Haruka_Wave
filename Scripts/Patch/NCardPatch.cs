using Godot;
using HarmonyLib;

using Haruka.Scripts.Cards;
using Haruka.Scripts.Pools;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes.Cards;

[HarmonyPatch(typeof(NCard), "Reload")]
public static class NCardFramePatch
{
    private const string OriginalPositionKey =
        "haruka_original_frame_position";

    private const string OriginalScaleKey =
        "haruka_original_frame_scale";

    public static float HarukaScale = 440f / 320f;
    public static float MioScale = 480f / 320f;
    public static float HarukaOffsetY = -10f;
    public static float MioOffsetY = 10f;

    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(
        NCard __instance,
        TextureRect? ____frame)
    {
        if (____frame is null || !__instance.IsNodeReady())
            return;

        TextureRect frame = ____frame;

        if (__instance.Model is HarukaCard card &&
            (card.Pool is HarukaCardPool || card.Pool is TokenCardPool))
        {
            SaveOriginalState(frame);

            Vector2 originalPosition =
                frame.GetMeta(OriginalPositionKey).AsVector2();

            float scale = card.IsMioCard ? MioScale : HarukaScale;
            float offsetY = card.IsMioCard ? MioOffsetY : HarukaOffsetY;

            frame.Scale = Vector2.One * scale;
            frame.Position =
                originalPosition + new Vector2(0f, offsetY);

            return;
        }

        // 只恢复本补丁修改过的框，绝不重置其他 MOD 的缩放。
        RestoreIfModified(frame);
    }

    private static void SaveOriginalState(TextureRect frame)
    {
        if (!frame.HasMeta(OriginalPositionKey))
        {
            frame.SetMeta(OriginalPositionKey, frame.Position);
        }

        if (!frame.HasMeta(OriginalScaleKey))
        {
            frame.SetMeta(OriginalScaleKey, frame.Scale);
        }
    }

    private static void RestoreIfModified(TextureRect frame)
    {
        if (!frame.HasMeta(OriginalScaleKey))
            return;

        frame.Scale =
            frame.GetMeta(OriginalScaleKey).AsVector2();

        frame.RemoveMeta(OriginalScaleKey);

        if (frame.HasMeta(OriginalPositionKey))
        {
            frame.Position =
                frame.GetMeta(OriginalPositionKey).AsVector2();

            frame.RemoveMeta(OriginalPositionKey);
        }
    }
}