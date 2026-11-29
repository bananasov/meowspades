namespace MeowSpades.Protocol.Handling;

/// <summary>Determines whether a serialized packet belongs to a specific registration.</summary>
/// <param name="payload">The complete serialized packet, including its identifier byte.</param>
/// <returns><see langword="true"/> when the registration should handle the packet.</returns>
public delegate bool PacketPredicate(ReadOnlySpan<byte> payload);
