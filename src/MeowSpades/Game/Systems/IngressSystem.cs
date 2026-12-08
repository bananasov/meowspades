using Arch.Core;
using Arch.System;
using Enet;
using MeowSpades.Game.Components;
using MeowSpades.Game.Models;
using MeowSpades.Game.Network;
using MeowSpades.Game.Players;
using MeowSpades.Protocol.Client;
using MeowSpades.Protocol.Handling;
using Serilog;

namespace MeowSpades.Game.Systems;

public sealed class IngressSystem(World world, ManagedEnetHost host, PlayerRoster roster) : BaseSystem<World, ServerContext>(world)
{
    /// <summary>Bounds the work a single tick spends on a flooding client.</summary>
    private const int MaximumEventsPerTick = 1024;

    private readonly PacketRegistry<InboundPacketContext> _packets = new ClientPacketHandlers(roster).CreateRegistry();

    public override void BeforeUpdate(in ServerContext context)
    {
        for (int processed = 0; processed < MaximumEventsPerTick; processed++)
        {
            if (host.Service(0, out var @event) <= 0)
            {
                return;
            }

            try
            {
                switch (@event.Type)
                {
                    case EnetEventType.Connect:
                        OnClientConnect(@event, context);
                        break;

                    case EnetEventType.Disconnect:
                        OnClientDisconnect(@event, context);
                        break;

                    case EnetEventType.Receive:
                        OnClientReceived(@event, context);
                        break;
                }
            }
            finally
            {
                if (@event.Type == EnetEventType.Receive)
                {
                    @event.Packet.Dispose();
                }
            }
        }
    }

    private void OnClientConnect(EnetEvent @event, ServerContext context)
    {
        var protocolVersion = (ProtocolVersion)@event.Data;
        if (protocolVersion != ProtocolVersion.Version075)
        {
            Log.Information("Disconnected client for wrong packet version");
            @event.Peer.DisconnectNow((uint)DisconnectReason.WrongVersion);
            return;
        }

        var id = context.FindNextSlot();
        if (id == -1)
        {
            Log.Information("Server is full, kicking player");
            @event.Peer.DisconnectNow((uint)DisconnectReason.ServerFull);
            return;
        }

        var entity = World.Create(
            new Player
            {
                EnetPeerId = @event.Peer.IncomingPeerId,
                ConnectId = @event.Peer.ConnectId,
                PlayerID = (byte)id,
                State = PlayerState.StartingMap,
            },
            new MapTransfer(),
            JoinState.CreateDefault(),
            Identity.CreateDefault(),
            new Loadout(),
            new Score(),
            new Health(100, 100),
            new Transform(default, default));

        if (!context.TryAllocate(@event.Peer, entity, (byte)id))
        {
            World.Destroy(entity);
            @event.Peer.DisconnectNow((uint)DisconnectReason.ServerFull);
            return;
        }

        Log.Information("New client created with id {id}", id);
    }

    private void OnClientDisconnect(EnetEvent @event, ServerContext context)
    {
        var peer = @event.Peer;

        // libenet resets the peer before the disconnect event is delivered, which clears its
        // connection identifier.
        if (!context.TryRelease(peer.IncomingPeerId, out var id, out var entity))
        {
            Log.Warning("Ignoring disconnect event for an untracked peer {PeerId}", peer.IncomingPeerId);
            return;
        }

        if (World.Get<Player>(entity).State == PlayerState.Ready)
        {
            roster.BroadcastPlayerLeft(context, id);
        }

        World.Destroy(entity);

        Log.Information("Client {address} disconnected with id {id}", peer.Address, id);
    }

    private void OnClientReceived(EnetEvent @event, ServerContext context)
    {
        ReadOnlySpan<byte> data = @event.Packet.AsSpan();
        if (data.IsEmpty)
        {
            Log.Warning("Ignoring empty packet from {ConnectId}", @event.Peer.ConnectId);
            return;
        }

        if (!context.TryGetByPeer(@event.Peer, out var playerId, out var slot))
        {
            Log.Warning("Ignoring packet from an untracked peer {ConnectId}", @event.Peer.ConnectId);
            return;
        }

        ref Player player = ref World.Get<Player>(slot.Entity);
        ref JoinState joinState = ref World.Get<JoinState>(slot.Entity);

        if (player.State == PlayerState.Joining &&
            !joinState.IdentityReceived &&
            data[0] != ExistingPlayerPacket.Id)
        {
            Log.Warning(
                "Disconnecting player {PlayerId}: expected identity packet before packet {PacketId}",
                playerId,
                data[0]);
            @event.Peer.DisconnectNow((uint)DisconnectReason.KickedInGame);
            return;
        }

        var packetContext = new InboundPacketContext(context, World, playerId, slot);

        try
        {
            var result = _packets.Dispatch(data, in packetContext);
            if (result != PacketDispatchResult.Handled)
            {
                Log.Debug(
                    "Ignored packet {PacketId} from player {PlayerId} with result {DispatchResult}",
                    data[0],
                    playerId,
                    result);
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or EndOfStreamException)
        {
            Log.Warning(
                exception,
                "Rejected malformed packet {PacketId} from player {PlayerId}",
                data[0],
                playerId);
        }
    }
}
