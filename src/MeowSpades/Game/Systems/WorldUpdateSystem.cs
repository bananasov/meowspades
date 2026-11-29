using Arch.Core;
using Arch.System;
using MeowSpades.Game.Components;
using MeowSpades.Game.Models;
using MeowSpades.Game.Network;

namespace MeowSpades.Game.Systems;

public sealed class WorldUpdateSystem(World world) : BaseSystem<World, ServerContext>(world)
{
    private readonly QueryDescription playerQuery = new QueryDescription().WithAll<Player>();

    public override void Update(in ServerContext context)
    {
        world.Query(in playerQuery, (Entity entity, ref Player player) =>
        {
            switch (player.State)
            {
                case PlayerState.Disconnected:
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
}
