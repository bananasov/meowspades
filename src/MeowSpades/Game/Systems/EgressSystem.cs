using Arch.Core;
using Arch.System;
using Enet;
using MeowSpades.Game.Models;
using Serilog;

namespace MeowSpades.Game.Systems;

/// <summary>Sends queued outbound packets to their connected peers after world updates.</summary>
public sealed class EgressSystem(World world, ManagedEnetHost host) : BaseSystem<World, ServerContext>(world)
{
    /// <inheritdoc />
    public override void AfterUpdate(in ServerContext context)
    {
        var queuedAnyPacket = false;

        foreach (var queue in context.OutboundQueues)
        {
            if (!context.TryGetByConnectId(queue.ConnectId, out _, out var slot))
            {
                queue.Clear();
                continue;
            }

            while (queue.TryPeek(out var outbound))
            {
                if (outbound.ChannelId >= slot.Peer.ChannelCount)
                {
                    Log.Warning("Dropped outbound packet for connection {ConnectId}: channel {ChannelId} is unavailable", outbound.ConnectId, outbound.ChannelId);
                    queue.TryDequeue(out _);
                    continue;
                }

                var flags = outbound.Reliable ? EnetPacketFlag.Reliable : 0;
                var packet = EnetPacket.Create(outbound.Payload, flags);
                if (!packet.IsCreated)
                {
                    Log.Error("Failed to allocate outbound ENet packet for connection {ConnectId}; retrying next tick", outbound.ConnectId);
                    break;
                }

                try
                {
                    if (slot.Peer.TrySend(outbound.ChannelId, ref packet))
                    {
                        queuedAnyPacket = true;
                        queue.TryDequeue(out _);
                    }
                    else
                    {
                        Log.Warning("Failed to queue outbound packet for connection {ConnectId}; retrying next tick", outbound.ConnectId);
                        break;
                    }
                }
                finally
                {
                    packet.Dispose();
                }
            }
        }

        if (queuedAnyPacket)
        {
            host.Flush();
        }
    }
}
