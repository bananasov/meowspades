namespace MeowSpades.Protocol.Handling;

/// <summary>Dispatches serialized packets to typed handlers by packet identifier.</summary>
/// <typeparam name="TContext">The context supplied to handlers when dispatching.</typeparam>
/// <remarks>
/// <para>
/// Handlers are grouped by packet identifier and evaluated in registration order. When multiple
/// packet types share an identifier, register the predicate-based handlers before a predicate-free
/// fallback handler.
/// </para>
/// <para>
/// A registry is intended to be configured during startup and then read concurrently. Registering
/// handlers while packets are being dispatched is not supported.
/// </para>
/// <para>
/// Packet identifiers are bytes, so dispatch uses a fixed 256-entry table instead of a hash table.
/// Registrations are stored in contiguous arrays, and a payload without predicates skips the
/// predicate delegate entirely.
/// </para>
/// </remarks>
public sealed class PacketRegistry<TContext>
{
    private const int PacketIdCount = byte.MaxValue + 1;

    private readonly Entry[]?[] _entries = new Entry[]?[PacketIdCount];

    /// <summary>Registers a handler for every payload with the packet type's identifier.</summary>
    /// <typeparam name="TPacket">The packet type to deserialize.</typeparam>
    /// <param name="handler">The handler that receives the deserialized packet.</param>
    /// <returns>The current registry, to allow fluent registration.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="handler"/> is <see langword="null"/>.</exception>
    public PacketRegistry<TContext> Register<TPacket>(PacketHandler<TPacket, TContext> handler)
        where TPacket : struct, IPacket<TPacket>
    {
        ArgumentNullException.ThrowIfNull(handler);

        return Add(TPacket.Id, predicate: null, CreateInvoker(handler));
    }

    /// <summary>Registers a handler for payloads accepted by a predicate.</summary>
    /// <typeparam name="TPacket">The packet type to deserialize.</typeparam>
    /// <param name="predicate">The predicate that selects the payloads handled by this registration.</param>
    /// <param name="handler">The handler that receives the deserialized packet.</param>
    /// <returns>The current registry, to allow fluent registration.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="predicate"/> or <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    public PacketRegistry<TContext> Register<TPacket>(
        PacketPredicate predicate,
        PacketHandler<TPacket, TContext> handler)
        where TPacket : struct, IPacket<TPacket>
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(handler);

        return Add(TPacket.Id, predicate, CreateInvoker(handler));
    }

    /// <summary>Dispatches a serialized packet to the first matching handler.</summary>
    /// <param name="payload">The complete serialized packet, including its identifier byte.</param>
    /// <param name="context">The context passed to the selected handler.</param>
    /// <returns>The outcome of the dispatch.</returns>
    /// <remarks>
    /// Deserialization failures raised by a matching packet are not caught; callers can validate and
    /// translate the protocol exceptions reported by the packet types.
    /// </remarks>
    public PacketDispatchResult Dispatch(ReadOnlySpan<byte> payload, in TContext context)
    {
        if (payload.IsEmpty)
        {
            return PacketDispatchResult.EmptyPayload;
        }

        Entry[]? entries = _entries[payload[0]];
        if (entries is null)
        {
            return PacketDispatchResult.UnknownPacket;
        }

        for (int i = 0; i < entries.Length; i++)
        {
            Entry entry = entries[i];
            PacketPredicate? predicate = entry.Predicate;

            if (predicate is null || predicate(payload))
            {
                return entry.Invoker(payload, in context);
            }
        }

        return PacketDispatchResult.UnmatchedPacket;
    }

    private static PacketInvoker CreateInvoker<TPacket>(PacketHandler<TPacket, TContext> handler)
        where TPacket : struct, IPacket<TPacket>
    {
        return (payload, in context) =>
        {
            TPacket packet = TPacket.Deserialize(payload);
            handler(in packet, in context);

            return PacketDispatchResult.Handled;
        };
    }

    private PacketRegistry<TContext> Add(byte packetId, PacketPredicate? predicate, PacketInvoker invoker)
    {
        Entry[] current = _entries[packetId] ?? [];
        _entries[packetId] = [.. current, new Entry(predicate, invoker)];

        return this;
    }

    private delegate PacketDispatchResult PacketInvoker(ReadOnlySpan<byte> payload, in TContext context);

    private readonly record struct Entry(PacketPredicate? Predicate, PacketInvoker Invoker);
}
