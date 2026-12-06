using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Haruka.Scripts.Patch;

[HarmonyPatch(typeof(OrbCmd), nameof(OrbCmd.Channel),
    new[] { typeof(PlayerChoiceContext), typeof(OrbModel), typeof(Player) })]
internal static class OrbChannelPatch
{
    private sealed class ChannelQueue
    {
        public readonly Queue<Func<Task>> Pending = new();
    }

    private static readonly Dictionary<Player, ChannelQueue> ActiveChannels = new();

    internal static Task AfterCurrentChannel(Player player, Func<Task> channel)
    {
        if (!ActiveChannels.TryGetValue(player, out var queue))
            return channel();

        // 激发效果可能再次充能。先让外层充能完成入队，避免抢占同一个球槽。
        queue.Pending.Enqueue(channel);
        return Task.CompletedTask;
    }

    [HarmonyPrefix]
    private static void Prefix(Player player, out ChannelQueue? __state)
    {
        __state = null;
        if (ActiveChannels.ContainsKey(player))
            return;

        __state = new ChannelQueue();
        ActiveChannels.Add(player, __state);
    }

    [HarmonyPostfix]
    private static void Postfix(Player player, ChannelQueue? __state, ref Task __result)
    {
        if (__state != null)
            __result = FinishChannels(__result, player, __state);
    }

    private static async Task FinishChannels(Task initialChannel, Player player, ChannelQueue queue)
    {
        try
        {
            await initialChannel;
            while (queue.Pending.TryDequeue(out var pending))
                await pending();
        }
        finally
        {
            ActiveChannels.Remove(player);
        }
    }
}
