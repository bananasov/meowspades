using System.Numerics;
using Arch.Core;
using Arch.System;
using MeowSpades.Game.Components;
using MeowSpades.Game.Maps;
using MeowSpades.Game.Models;
using MeowSpades.Game.Network;
using MeowSpades.Protocol.Enums;
using MeowSpades.Protocol.Models;
using MeowSpades.Protocol.Server;
using MeowSpades.Protocol.State;
using Serilog;

namespace MeowSpades.Game.Systems;

/// <summary>Sends map start data, compressed map chunks, and state data to loading players.</summary>
public sealed class MapTransferSystem(World world, MapAsset map) : BaseSystem<World, ServerContext>(world)
{
    private const int ChunksPerTick = 4;

    private readonly QueryDescription playerQuery = new QueryDescription().WithAll<Player, MapTransfer>();

    /// <inheritdoc />
    public override void Update(in ServerContext context)
    {
        ServerContext serverContext = context;

        World.Query(in playerQuery, (Entity entity, ref Player player, ref MapTransfer transfer) =>
        {
            switch (player.State)
            {
                case PlayerState.StartingMap:
                    Log.Information(
                        "Starting map transfer of {MapName} to player {PlayerId} ({ChunkCount} chunks)",
                        map.Name,
                        player.PlayerID,
                        map.Chunks.Count);

                    PacketSender.Send(serverContext, player.ConnectId, new MapStart075Packet(map.UncompressedSize));
                    player.State = PlayerState.LoadingChunks;
                    break;

                case PlayerState.LoadingChunks:
                    SendMapChunks(serverContext, ref player, ref transfer);
                    break;
            }
        });
    }

    private void SendMapChunks(ServerContext context, ref Player player, ref MapTransfer transfer)
    {
        int chunkCount = map.Chunks.Count;
        int chunksToSend = Math.Min(ChunksPerTick, chunkCount - transfer.NextChunkIndex);

        for (int i = 0; i < chunksToSend; i++)
        {
            PacketSender.Send(context, player.ConnectId, new MapChunkPacket(map.Chunks[transfer.NextChunkIndex]));
            transfer.NextChunkIndex++;
        }

        if (transfer.NextChunkIndex >= chunkCount)
        {
            PacketSender.Send(context, player.ConnectId, CreateStatePacket(player.PlayerID));
            player.State = PlayerState.Joining;

            Log.Information(
                "Finished map transfer of {MapName} to player {PlayerId}",
                map.Name,
                player.PlayerID);
        }
    }

    private static StateDataPacket CreateStatePacket(byte playerId)
    {
        // TODO: Configurable data for this using TOML or KDL config language.
        return new StateDataPacket(
            PlayerId: playerId,
            FogColor: new Color(Blue: 128, Green: 128, Red: 128),
            Team1Color: new Color(Blue: 255, Green: 0, Red: 0),
            Team2Color: new Color(Blue: 0, Green: 255, Red: 0),
            Team1Name: "Blue",
            Team2Name: "Green",
            Mode: GameMode.CaptureTheFlag,
            CaptureTheFlag: new CaptureTheFlagState(
                Team1Score: 0,
                Team2Score: 0,
                CaptureLimit: 10,
                IntelFlags: 0,
                Team1Intel: new IntelLocationData(
                    IsHeld: false,
                    HoldingPlayerId: 0,
                    GroundPosition: new Vector3(128, 128, 32)),
                Team2Intel: new IntelLocationData(
                    IsHeld: false,
                    HoldingPlayerId: 0,
                    GroundPosition: new Vector3(384, 384, 32)),
                Team1Base: new Vector3(128, 128, 32),
                Team2Base: new Vector3(384, 384, 32)),
            Territories: ReadOnlyMemory<TerritoryState>.Empty);
    }
}
