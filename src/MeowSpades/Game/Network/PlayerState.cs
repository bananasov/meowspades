namespace MeowSpades.Game.Network;

public enum PlayerState
{
    Disconnected,
    StartingMap,
    LoadingChunks,
    Joining,
    Spawning,
    WaitingForRespawn,
    Ready,
}
