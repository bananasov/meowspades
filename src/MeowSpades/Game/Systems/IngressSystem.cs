using Arch.Core;
using Arch.System;
using Enet;
using MeowSpades.Game.Components;
using MeowSpades.Game.Models;
using MeowSpades.Game.Network;
using MeowSpades.Protocol.Client;
using MeowSpades.Protocol.Handling;
using Serilog;

namespace MeowSpades.Game.Systems;

public sealed class IngressSystem(World world, ManagedEnetHost host) : BaseSystem<World, ServerContext>(world)
{
    private readonly PacketRegistry<InboundPacketContext> _packets = ClientPacketHandlers.CreateRegistry();

    public override void BeforeUpdate(in ServerContext context)
    {
        if (host.Service(5, out var @event) > 0)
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
        context.TryAllocate(@event.Peer, entity, (byte)id);


        Log.Information("New client created with id {id}", id);
    }

    private void OnClientDisconnect(EnetEvent @event, ServerContext context)
    {
        var peer = @event.Peer;
        context.TryRelease(peer, out var id, out var entity);
        world.Destroy(entity);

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

        var packetContext = new InboundPacketContext(context, world, playerId, slot);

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
