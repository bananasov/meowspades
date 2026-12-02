using System.Numerics;
using Arch.Core;
using Arch.System;
using Enet;
using MeowSpades.Game.Components;
using MeowSpades.Game.Maps;
using MeowSpades.Game.Models;
using MeowSpades.Game.Network;
using MeowSpades.Game.Players;
using MeowSpades.Game.State;
using MeowSpades.Protocol.Client;
using MeowSpades.Protocol.Enums;
using MeowSpades.Protocol.Server;
using Serilog;

namespace MeowSpades.Game.Systems;

/// <summary>Completes the join handshake and spawns players after identity and roster synchronization.</summary>
public sealed class PlayerJoinSystem(
    World world,
    PlayerRoster roster,
    MatchState matchState,
    SpawnResolver spawnResolver)
    : BaseSystem<World, ServerContext>(world)
{
    private readonly QueryDescription playerQuery =
        new QueryDescription().WithAll<Player, JoinState, Identity, Loadout>();

    /// <inheritdoc />
    public override void Update(in ServerContext context)
    {
        ServerContext serverContext = context;

        World.Query(in playerQuery, (Entity entity, ref Player player, ref JoinState joinState, ref Identity identity, ref Loadout loadout) =>
        {
            if (player.State != PlayerState.Joining)
            {
                return;
            }

            joinState.TimeoutSeconds -= serverContext.DeltaTime;
            if (joinState.TimeoutSeconds <= 0f)
            {
                Disconnect(serverContext, in player);
                player.State = PlayerState.Disconnected;
                return;
            }

            if (!joinState.IdentityReceived)
            {
                return;
            }

            if (!joinState.RosterSent)
            {
                roster.SendExistingPlayers(serverContext, entity);
                joinState.RosterSent = true;

                Log.Information("Sent existing-player roster to player {PlayerId}", player.PlayerID);
            }

            Spawn(serverContext, entity, ref player, ref identity, ref loadout);
        });
    }

    private void Spawn(ServerContext context, Entity entity, ref Player player, ref Identity identity, ref Loadout loadout)
    {
        Vector3 desiredSpawn = matchState.GetSpawnPosition(identity.Team);
        if (!spawnResolver.TryResolve(desiredSpawn, out Vector3 spawnPosition))
        {
            Log.Warning(
                "No solid ground found near spawn {SpawnPosition}; using the configured position",
                desiredSpawn);
            spawnPosition = desiredSpawn;
        }

        Vector3 orientation = identity.Team switch
        {
            TeamId.Blue => new Vector3(1, 0, 0),
            TeamId.Green => new Vector3(-1, 0, 0),
            _ => Vector3.Zero,
        };

        ref Transform transform = ref World.Get<Transform>(entity);
        transform.Position = spawnPosition;
        transform.Orientation = orientation;

        roster.BroadcastCreatePlayer(context, entity, spawnPosition);

        ref Health health = ref World.Get<Health>(entity);
        PacketSender.Send(context, player.ConnectId, new SetToolPacket(player.PlayerID, loadout.Tool));
        PacketSender.Send(context, player.ConnectId, new SetHealthPacket((byte)health.CurrentHealth, 0, Vector3.Zero));
        PacketSender.Send(context, player.ConnectId, new RestockPacket(player.PlayerID));
        PacketSender.Send(context, player.ConnectId, new SetColorPacket(player.PlayerID, identity.BlockColor));

        player.State = PlayerState.Ready;

        Log.Information(
            "Player {PlayerId} joined as {PlayerName} on {Team}",
            player.PlayerID,
            identity.Name,
            identity.Team);
    }

    private static void Disconnect(ServerContext context, in Player player)
    {
        if (context.TryGetByConnectId(player.ConnectId, out _, out var slot))
        {
            Log.Warning("Player {PlayerId} timed out while joining", player.PlayerID);
            slot.Peer.DisconnectNow((uint)DisconnectReason.KickedInGame);
        }
    }
}
