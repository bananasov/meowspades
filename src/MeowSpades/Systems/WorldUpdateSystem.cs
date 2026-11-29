using Arch.Core;
using Arch.System;
using MeowSpades.Components;
using MeowSpades.Models;
using MeowSpades.Network;
using MeowSpades.Protocol;
using MeowSpades.Protocol.Server;

namespace MeowSpades.Systems;

public sealed class WorldUpdateSystem(World world) : BaseSystem<World, ServerContext>(world)
{
    private readonly QueryDescription playerQuery = new QueryDescription().WithAll<Player>();

    public override void Update(in ServerContext context)
    {
        ServerContext serverContext = context;

        world.Query(in playerQuery, (Entity entity, ref Player player) =>
        {
            switch (player.State)
            {
                case PlayerState.Disconnected:
                    break;

                case PlayerState.StartingMap:
                    // TODO: Send the real map size once maps are loaded.
                    SendPacket(serverContext, player.ConnectId, new MapStart075Packet(MapSize: 0));
                    player.State = PlayerState.LoadingChunks;

                    break;

                case PlayerState.LoadingChunks:
                    // TODO: Handle chunk loading.
                    break;

                case PlayerState.Joining:
                    // TODO: Handle players joining.
                    break;

                case PlayerState.Spawning:
                    // TODO: Handle player spawning.
                    break;

                case PlayerState.WaitingForRespawn:
                    // TODO: Handle respawning.
                    break;

                case PlayerState.Ready:
                    // TODO: Handle ready players.
                    break;
            }
        });
    }

    private static void SendPacket<TPacket>(ServerContext context, uint connectId, TPacket packet)
        where TPacket : struct, IPacket<TPacket>
    {
        var payload = new byte[packet.GetMaxSize()];
        int written = packet.Serialize(payload);

        context.EnqueueOutbound(connectId, written == payload.Length ? payload : payload[..written]);
    }
}
