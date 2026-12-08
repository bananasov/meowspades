using Arch.Core;
using Enet;

namespace MeowSpades.Game.Models;

public struct PlayerSlot
{
    public bool IsOccupied;
    public Entity Entity;
    public EnetPeer Peer;

    /// <summary>The connection's identifier, captured because ENet clears it from the peer when it disconnects.</summary>
    public uint ConnectId;
}
