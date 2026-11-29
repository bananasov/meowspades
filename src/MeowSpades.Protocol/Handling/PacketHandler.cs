namespace MeowSpades.Protocol.Handling;

/// <summary>Handles a deserialized packet.</summary>
/// <typeparam name="TPacket">The type of packet being handled.</typeparam>
/// <typeparam name="TContext">The context supplied to the registry when dispatching.</typeparam>
/// <param name="packet">The deserialized packet.</param>
/// <param name="context">The context supplied to <see cref="PacketRegistry{TContext}.Dispatch"/>.</param>
public delegate void PacketHandler<TPacket, TContext>(in TPacket packet, in TContext context)
    where TPacket : struct, IPacket<TPacket>;
