using System.Numerics;
using Arch.Core;
using MeowSpades.Game.Components;
using MeowSpades.Game.Models;
using MeowSpades.Game.Network;
using MeowSpades.Protocol.Client;
using MeowSpades.Protocol.Server;

namespace MeowSpades.Game.Players;

/// <summary>Sends player roster and lifecycle packets to connected clients.</summary>
public sealed class PlayerRoster(World world)
{
    private readonly QueryDescription playerQuery = new QueryDescription().WithAll<Player>();
    private readonly QueryDescription readyPlayerQuery = new QueryDescription().WithAll<Player, Identity, Loadout, Score>();

    /// <summary>Sends every ready player's identity to a joining client.</summary>
    /// <param name="context">The server context that owns the outbound queues.</param>
    /// <param name="recipient">The joining player entity.</param>
    public void SendExistingPlayers(ServerContext context, Entity recipient)
    {
        uint connectId = world.Get<Player>(recipient).ConnectId;

        world.Query(in readyPlayerQuery, (Entity entity, ref Player player, ref Identity identity, ref Loadout loadout, ref Score score) =>
        {
            if (entity == recipient || player.State != PlayerState.Ready)
            {
                return;
            }

            PacketSender.Send(context, connectId, new ExistingPlayerPacket(
                PlayerId: player.PlayerID,
                Team: identity.Team,
                Weapon: loadout.Weapon,
                HeldItem: loadout.Tool,
                Kills: score.Value,
                BlockColor: identity.BlockColor,
                Name: identity.Name));
        });
    }

    /// <summary>Broadcasts a player spawn to all ready players and the spawned player.</summary>
    /// <param name="context">The server context that owns the outbound queues.</param>
    /// <param name="playerEntity">The player being spawned.</param>
    /// <param name="spawnPosition">The spawn position chosen for the player.</param>
    public void BroadcastCreatePlayer(ServerContext context, Entity playerEntity, Vector3 spawnPosition)
    {
        ref Player player = ref world.Get<Player>(playerEntity);
        ref Identity identity = ref world.Get<Identity>(playerEntity);
        ref Loadout loadout = ref world.Get<Loadout>(playerEntity);

        var packet = new CreatePlayerPacket(
            PlayerId: player.PlayerID,
            Weapon: loadout.Weapon,
            Team: identity.Team,
            Position: spawnPosition,
            Name: identity.Name);

        PacketSender.Send(context, player.ConnectId, packet);

        world.Query(in playerQuery, (Entity entity, ref Player target) =>
        {
            if (entity == playerEntity || target.State != PlayerState.Ready)
            {
                return;
            }

            PacketSender.Send(context, target.ConnectId, packet);
        });
    }

    /// <summary>Notifies all ready players that a player has disconnected.</summary>
    /// <param name="context">The server context that owns the outbound queues.</param>
    /// <param name="playerId">The disconnected player's identifier.</param>
    public void BroadcastPlayerLeft(ServerContext context, byte playerId)
    {
        var packet = new PlayerLeftPacket(playerId);

        world.Query(in playerQuery, (Entity entity, ref Player player) =>
        {
            if (player.State == PlayerState.Ready && player.PlayerID != playerId)
            {
                PacketSender.Send(context, player.ConnectId, packet);
            }
        });
    }
}
