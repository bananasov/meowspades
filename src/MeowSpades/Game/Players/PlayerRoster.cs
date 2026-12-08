using System.Numerics;
using Arch.Core;
using MeowSpades.Game.Components;
using MeowSpades.Game.Models;
using MeowSpades.Game.Network;
using MeowSpades.Protocol.Client;
using MeowSpades.Protocol.Enums;
using MeowSpades.Protocol.Server;
using MeowSpades.Protocol.State;
using Serilog;

namespace MeowSpades.Game.Players;

/// <summary>Sends player roster and lifecycle packets to connected clients.</summary>
public sealed class PlayerRoster(World world)
{
    private readonly QueryDescription playerQuery = new QueryDescription().WithAll<Player>();
    private readonly QueryDescription readyPlayerQuery = new QueryDescription().WithAll<Player, Identity, Loadout, Score>();
    private readonly QueryDescription transformQuery = new QueryDescription().WithAll<Player, Transform>();

    private bool _reportedWorldUpdateOverflow;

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

    /// <summary>Relays a chat message to ready players, optionally limited to one team.</summary>
    /// <param name="context">The server context that owns the outbound queues.</param>
    /// <param name="packet">The chat message to relay.</param>
    /// <param name="audienceTeam">The only team that receives the message, or <see langword="null"/> for everyone.</param>
    public void BroadcastChat(ServerContext context, ChatMessagePacket packet, TeamId? audienceTeam)
    {
        world.Query(in readyPlayerQuery, (Entity entity, ref Player player, ref Identity identity) =>
        {
            if (player.State != PlayerState.Ready)
            {
                return;
            }

            if (audienceTeam is TeamId team && identity.Team != team)
            {
                return;
            }

            PacketSender.Send(context, player.ConnectId, packet);
        });
    }

    /// <summary>Replicates every ready player's position and orientation.</summary>
    /// <param name="context">The server context that owns the outbound queues.</param>
    /// <remarks>
    /// The world update is a state snapshot, so it is sent unreliably: a lost snapshot is
    /// superseded by the next tick's snapshot, and reliable delivery would cause head-of-line
    /// blocking behind retransmissions.
    /// </remarks>
    public void BroadcastWorldUpdate(ServerContext context)
    {
        var transforms = new PlayerTransform[WorldUpdate075Packet.PlayerCount];
        var hasReadyPlayer = false;

        world.Query(in transformQuery, (Entity entity, ref Player player, ref Transform transform) =>
        {
            if (player.State != PlayerState.Ready)
            {
                return;
            }

            hasReadyPlayer = true;

            if (player.PlayerID >= WorldUpdate075Packet.PlayerCount)
            {
                if (!_reportedWorldUpdateOverflow)
                {
                    _reportedWorldUpdateOverflow = true;
                    Log.Warning(
                        "Player {PlayerId} does not fit in the {PlayerCount}-slot protocol 0.75 world update",
                        player.PlayerID,
                        WorldUpdate075Packet.PlayerCount);
                }

                return;
            }

            transforms[player.PlayerID] = new PlayerTransform(transform.Position, transform.Orientation);
        });

        if (!hasReadyPlayer)
        {
            return;
        }

        byte[] payload = PacketSender.Serialize(new WorldUpdate075Packet(transforms));

        world.Query(in playerQuery, (Entity entity, ref Player player) =>
        {
            if (player.State == PlayerState.Ready)
            {
                context.EnqueueOutbound(player.ConnectId, payload, reliable: false);
            }
        });
    }
}
