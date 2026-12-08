using System.Numerics;
using System.Text;
using Arch.Core;
using MeowSpades.Game.Components;
using MeowSpades.Game.Players;
using MeowSpades.Protocol;
using MeowSpades.Protocol.Client;
using MeowSpades.Protocol.Enums;
using MeowSpades.Protocol.Handling;
using MeowSpades.Vxl.Models;
using Serilog;

namespace MeowSpades.Game.Network;

/// <summary>Builds the registry used to decode packets received from clients.</summary>
/// <param name="roster">The roster used to relay chat messages to other players.</param>
public sealed class ClientPacketHandlers(PlayerRoster roster)
{
    private const int MaximumChatMessageLength = 256;

    /// <summary>How far outside the voxel map a client position may stray before it is rejected.</summary>
    private const float PositionSlack = 1f;

    /// <summary>How far above the sky or below the floor a client position may stray before it is rejected.</summary>
    private const float VerticalSlack = 16f;

    /// <summary>Creates a registry that decodes every known inbound client packet.</summary>
    /// <returns>A configured packet registry.</returns>
    public PacketRegistry<InboundPacketContext> CreateRegistry()
    {
        var registry = new PacketRegistry<InboundPacketContext>();
        registry.Register<PositionDataPacket>(HandlePositionData);
        registry.Register<OrientationDataPacket>(HandleOrientationData);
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
        registry.Register<ExistingPlayerPacket>(HandleExistingPlayer);

        return registry;
    }

    private static void HandlePositionData(in PositionDataPacket packet, in InboundPacketContext context)
    {
        if (!IsReady(in context))
        {
            return;
        }

        if (!IsPlausiblePosition(packet.Position))
        {
            Log.Debug(
                "Ignoring out-of-bounds position {Position} from player {PlayerId}",
                packet.Position,
                context.PlayerId);
            return;
        }

        ref Transform transform = ref context.World.Get<Transform>(context.Slot.Entity);
        transform.Position = packet.Position;
    }

    private static void HandleOrientationData(in OrientationDataPacket packet, in InboundPacketContext context)
    {
        if (!IsReady(in context))
        {
            return;
        }

        Vector3 orientation = packet.Orientation;
        float lengthSquared = orientation.LengthSquared();
        if (!float.IsFinite(lengthSquared) || lengthSquared < 1e-6f)
        {
            Log.Debug(
                "Ignoring invalid orientation {Orientation} from player {PlayerId}",
                orientation,
                context.PlayerId);
            return;
        }

        ref Transform transform = ref context.World.Get<Transform>(context.Slot.Entity);
        transform.Orientation = Vector3.Normalize(orientation);
    }

    private void HandleChatMessage(in ChatMessagePacket packet, in InboundPacketContext context)
    {
        if (!IsReady(in context))
        {
            return;
        }

        if (packet.Type is not (ChatType.All or ChatType.Team))
        {
            Log.Debug(
                "Ignoring chat message of type {ChatType} from player {PlayerId}",
                packet.Type,
                context.PlayerId);
            return;
        }

        string message = SanitizeChatMessage(packet.Message);
        if (message.Length == 0)
        {
            return;
        }

        TeamId? audienceTeam = packet.Type == ChatType.Team
            ? context.World.Get<Identity>(context.Slot.Entity).Team
            : null;

        Log.Information(
            "Chat from player {PlayerId} ({ChatType}): {Message}",
            context.PlayerId,
            packet.Type,
            message);

        roster.BroadcastChat(
            context.Server,
            new ChatMessagePacket(context.PlayerId, packet.Type, message),
            audienceTeam);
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

    private static void HandleExistingPlayer(in ExistingPlayerPacket packet, in InboundPacketContext context)
    {
        if (packet.PlayerId != context.PlayerId)
        {
            Log.Warning(
                "Ignoring identity packet from player {PlayerId} claiming to be {ClaimedPlayerId}",
                context.PlayerId,
                packet.PlayerId);
            return;
        }

        Entity entity = context.Slot.Entity;
        ref var joinState = ref context.World.Get<JoinState>(entity);
        if (joinState.IdentityReceived)
        {
            Log.Warning("Ignoring duplicate identity packet from player {PlayerId}", context.PlayerId);
            return;
        }

        var name = SanitizeName(packet.Name, context.PlayerId);
        var team = NormalizeTeam(packet.Team);
        var weapon = NormalizeEnum(packet.Weapon, WeaponType.Rifle);
        var tool = NormalizeEnum(packet.HeldItem, ToolType.Spade);

        ref var identity = ref context.World.Get<Identity>(entity);
        identity.Name = name;
        identity.Team = team;
        identity.BlockColor = packet.BlockColor;

        ref var loadout = ref context.World.Get<Loadout>(entity);
        loadout.Weapon = weapon;
        loadout.Tool = tool;

        ref var score = ref context.World.Get<Score>(entity);
        score.Value = packet.Kills;

        joinState.IdentityReceived = true;

        Log.Information(
            "Player {PlayerId} identified as {PlayerName} on {Team} with weapon {Weapon}",
            context.PlayerId,
            name,
            team,
            weapon);
    }

    private static bool IsReady(in InboundPacketContext context) =>
        context.World.Get<Player>(context.Slot.Entity).State == PlayerState.Ready;

    private static bool IsPlausiblePosition(Vector3 position) =>
        float.IsFinite(position.X) &&
        float.IsFinite(position.Y) &&
        float.IsFinite(position.Z) &&
        position.X is >= -PositionSlack and <= VoxelMap.SizeX + PositionSlack &&
        position.Y is >= -PositionSlack and <= VoxelMap.SizeY + PositionSlack &&
        position.Z is >= -VerticalSlack and <= VoxelMap.SizeZ + VerticalSlack;

    private static string SanitizeName(string name, byte playerId)
    {
        int terminator = name.IndexOf('\0');
        if (terminator >= 0)
        {
            name = name[..terminator];
        }

        name = name.Trim();
        if (name.Length == 0)
        {
            return $"Player {playerId}";
        }

        const int MaximumNameLength = 128;
        return name.Length > MaximumNameLength ? name[..MaximumNameLength] : name;
    }

    private static string SanitizeChatMessage(string message)
    {
        int terminator = message.IndexOf('\0');
        if (terminator >= 0)
        {
            message = message[..terminator];
        }

        if (message.Length > MaximumChatMessageLength)
        {
            message = message[..MaximumChatMessageLength];
        }

        var builder = new StringBuilder(message.Length);
        foreach (char character in message)
        {
            builder.Append(char.IsControl(character) ? ' ' : character);
        }

        return builder.ToString().Trim();
    }

    private static TeamId NormalizeTeam(TeamId team) =>
        team is TeamId.Blue or TeamId.Green ? team : TeamId.Spectator;

    private static TEnum NormalizeEnum<TEnum>(TEnum value, TEnum fallback)
        where TEnum : struct, Enum => Enum.IsDefined(value) ? value : fallback;

    // TODO: Replace the ignore handlers with packet processing as the corresponding systems are added.
    private static void IgnorePacket<TPacket>(in TPacket packet, in InboundPacketContext context)
        where TPacket : struct, IPacket<TPacket>
    {
        Log.Debug(
            "Ignoring {PacketType} from player {PlayerId}",
            typeof(TPacket).Name,
            context.PlayerId);
    }

    private static bool IsExtendedVersionResponse(ReadOnlySpan<byte> payload) =>
        payload.Length >= 2 && payload[1] == VersionResponseExtendedPacket.Marker;
}
