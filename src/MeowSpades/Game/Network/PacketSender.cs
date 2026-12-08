using MeowSpades.Game.Models;
using MeowSpades.Protocol;

namespace MeowSpades.Game.Network;

/// <summary>Serializes packets and queues them for outbound delivery.</summary>
internal static class PacketSender
{
    /// <summary>Serializes a packet and queues it for a connected peer.</summary>
    /// <typeparam name="TPacket">The packet type.</typeparam>
    /// <param name="context">The server context that owns the outbound queue.</param>
    /// <param name="connectId">The recipient's ENet connection identifier.</param>
    /// <param name="packet">The packet to serialize.</param>
    internal static void Send<TPacket>(ServerContext context, uint connectId, TPacket packet)
        where TPacket : struct, IPacket<TPacket> =>
        context.EnqueueOutbound(connectId, Serialize(packet));

    /// <summary>Serializes a packet into a payload buffer.</summary>
    /// <typeparam name="TPacket">The packet type.</typeparam>
    /// <param name="packet">The packet to serialize.</param>
    /// <returns>The serialized packet, including its identifier byte.</returns>
    internal static byte[] Serialize<TPacket>(TPacket packet)
        where TPacket : struct, IPacket<TPacket>
    {
        int maxSize = packet.GetMaxSize();
        var payload = new byte[maxSize];
        int written = packet.Serialize(payload);

        return written == maxSize ? payload : payload[..written];
    }
}
