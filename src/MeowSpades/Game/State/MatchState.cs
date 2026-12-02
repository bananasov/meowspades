using System.Numerics;
using MeowSpades.Config;
using MeowSpades.Protocol.Enums;
using MeowSpades.Protocol.Models;
using MeowSpades.Protocol.State;

namespace MeowSpades.Game.State;

/// <summary>Stores the shared match configuration and mode-specific state.</summary>
public sealed class MatchState
{
    /// <summary>Gets or sets the fog color.</summary>
    public Color FogColor { get; set; }

    /// <summary>Gets or sets the first team's color.</summary>
    public Color Team1Color { get; set; }

    /// <summary>Gets or sets the second team's color.</summary>
    public Color Team2Color { get; set; }

    /// <summary>Gets or sets the first team's name.</summary>
    public string Team1Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the second team's name.</summary>
    public string Team2Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the game mode.</summary>
    public GameMode Mode { get; set; }

    /// <summary>Gets or sets the Capture the Flag state when <see cref="Mode"/> is CTF.</summary>
    public CaptureTheFlagState? CaptureTheFlag { get; set; }

    /// <summary>Gets or sets the Territory Control territories when <see cref="Mode"/> is TC.</summary>
    public ReadOnlyMemory<TerritoryState> Territories { get; set; } = ReadOnlyMemory<TerritoryState>.Empty;

    /// <summary>Gets or sets the blue team spawn area.</summary>
    public SpawnArea BlueSpawn { get; set; } = ServerConfig.DefaultBlueSpawn;

    /// <summary>Gets or sets the green team spawn area.</summary>
    public SpawnArea GreenSpawn { get; set; } = ServerConfig.DefaultGreenSpawn;

    /// <summary>Gets or sets the blue team tent position.</summary>
    public Vector3 BlueTent { get; set; } = ServerConfig.DefaultBlueSpawn.Center;

    /// <summary>Gets or sets the green team tent position.</summary>
    public Vector3 GreenTent { get; set; } = ServerConfig.DefaultGreenSpawn.Center;

    /// <summary>Creates the default Capture the Flag match state.</summary>
    /// <returns>A new match state with the default teams and bases.</returns>
    public static MatchState CreateDefault()
    {
        var team1Base = new Vector3(128, 128, 32);
        var team2Base = new Vector3(384, 384, 32);

        return new MatchState
        {
            FogColor = new Color(Blue: 128, Green: 128, Red: 128),
            Team1Color = new Color(Blue: 255, Green: 0, Red: 0),
            Team2Color = new Color(Blue: 0, Green: 255, Red: 0),
            Team1Name = "Blue",
            Team2Name = "Green",
            Mode = GameMode.CaptureTheFlag,
            BlueSpawn = new SpawnArea(team1Base, team1Base),
            GreenSpawn = new SpawnArea(team2Base, team2Base),
            BlueTent = team1Base,
            GreenTent = team2Base,
            CaptureTheFlag = new CaptureTheFlagState(
                Team1Score: 0,
                Team2Score: 0,
                CaptureLimit: 10,
                IntelFlags: 0,
                Team1Intel: new IntelLocationData(
                    IsHeld: false,
                    HoldingPlayerId: 0,
                    GroundPosition: team1Base),
                Team2Intel: new IntelLocationData(
                    IsHeld: false,
                    HoldingPlayerId: 0,
                    GroundPosition: team2Base),
                Team1Base: team1Base,
                Team2Base: team2Base),
        };
    }

    /// <summary>Creates the state packet sent after map transfer.</summary>
    /// <param name="playerId">The local player's identifier.</param>
    /// <returns>The state packet for the current match state.</returns>
    public StateDataPacket CreateStatePacket(byte playerId) => new(
        PlayerId: playerId,
        FogColor: FogColor,
        Team1Color: Team1Color,
        Team2Color: Team2Color,
        Team1Name: Team1Name,
        Team2Name: Team2Name,
        Mode: Mode,
        CaptureTheFlag: CaptureTheFlag,
        Territories: Territories);

    /// <summary>Gets a spawn position for a player on the specified team.</summary>
    /// <param name="team">The player's team.</param>
    /// <returns>The spawn position.</returns>
    public Vector3 GetSpawnPosition(TeamId team) => team switch
    {
        TeamId.Blue => BlueSpawn.GetSpawnPosition(),
        TeamId.Green => GreenSpawn.GetSpawnPosition(),
        _ => new Vector3(256, 256, 32),
    };

    /// <summary>Sets the team spawn areas.</summary>
    /// <param name="blueSpawn">The blue team spawn area.</param>
    /// <param name="greenSpawn">The green team spawn area.</param>
    public void SetSpawnAreas(SpawnArea blueSpawn, SpawnArea greenSpawn)
    {
        BlueSpawn = blueSpawn;
        GreenSpawn = greenSpawn;
    }

    /// <summary>Sets the team tent positions and keeps the CTF bases in sync.</summary>
    /// <param name="blueTent">The blue team tent position.</param>
    /// <param name="greenTent">The green team tent position.</param>
    public void SetTentPositions(Vector3 blueTent, Vector3 greenTent)
    {
        BlueTent = blueTent;
        GreenTent = greenTent;

        if (CaptureTheFlag is CaptureTheFlagState captureTheFlag)
        {
            CaptureTheFlag = captureTheFlag with
            {
                Team1Base = blueTent,
                Team2Base = greenTent,
            };
        }
    }
}
