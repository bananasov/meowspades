using MeowSpades.Protocol;
using MeowSpades.Protocol.Client;
using MeowSpades.Protocol.Handling;
using Serilog;

namespace MeowSpades.Game.Network;

/// <summary>Builds the registry used to decode packets received from clients.</summary>
public static class ClientPacketHandlers
{
    /// <summary>Creates a registry that decodes every known inbound client packet.</summary>
    /// <returns>A configured packet registry.</returns>
    public static PacketRegistry<InboundPacketContext> CreateRegistry()
    {
        var registry = new PacketRegistry<InboundPacketContext>();
        registry.Register<PositionDataPacket>(IgnorePacket);
        registry.Register<OrientationDataPacket>(IgnorePacket);
        registry.Register<InputDataPacket>(IgnorePacket);
        registry.Register<WeaponInputPacket>(IgnorePacket);
        registry.Register<HitPacket>(IgnorePacket);
        registry.Register<GrenadePacket>(IgnorePacket);
        registry.Register<SetColorPacket>(IgnorePacket);
        registry.Register<BlockActionPacket>(IgnorePacket);
        registry.Register<BlockLinePacket>(IgnorePacket);
        registry.Register<ChatMessagePacket>(HandleChatMessage);
        registry.Register<ChangeTeamPacket>(IgnorePacket);
        registry.Register<ChangeWeaponPacket>(IgnorePacket);
        registry.Register<MapCachedPacket>(IgnorePacket);
        registry.Register<VersionHandshakeResponsePacket>(IgnorePacket);
        registry.Register<VersionResponsePacket>(HandleVersionResponse);
        registry.Register<VersionResponseExtendedPacket>(IsExtendedVersionResponse, IgnorePacket);

        return registry;
    }

    private static void HandleChatMessage(in ChatMessagePacket packet, in InboundPacketContext context)
    {
        Log.Information(
            "Chat from player {PlayerId} ({ChatType}): {Message}",
            context.PlayerId,
            packet.Type,
            packet.Message);
    }

    private static void HandleVersionResponse(in VersionResponsePacket packet, in InboundPacketContext context)
    {
        Log.Information(
            "Player {PlayerId} reported client {ClientIdentifier} version {Major}.{Minor}.{Revision} on {OperatingSystem}",
            context.PlayerId,
            packet.ClientIdentifier,
            packet.VersionMajor,
            packet.VersionMinor,
            packet.VersionRevision,
            packet.OperatingSystem);
    }

    // TODO: Replace the ignore handlers with packet processing as the corresponding systems are added.
    private static void IgnorePacket<TPacket>(in TPacket packet, in InboundPacketContext context)
        where TPacket : struct, IPacket<TPacket>
    {
    }

    private static bool IsExtendedVersionResponse(ReadOnlySpan<byte> payload) =>
        payload.Length >= 2 && payload[1] == VersionResponseExtendedPacket.Marker;
}
