namespace MeowSpades.Protocol.Handling;

/// <summary>Describes the outcome of dispatching a serialized packet.</summary>
public enum PacketDispatchResult
{
    /// <summary>The payload was empty and contained no packet identifier.</summary>
    EmptyPayload,

    /// <summary>No handler is registered for the packet identifier.</summary>
    UnknownPacket,

    /// <summary>Handlers are registered for the packet identifier, but no predicate accepted the payload.</summary>
    UnmatchedPacket,

    /// <summary>A handler processed the packet.</summary>
    Handled,
}
