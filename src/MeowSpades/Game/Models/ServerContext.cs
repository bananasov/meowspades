using Arch.Core;
using Enet;

namespace MeowSpades.Game.Models;

public sealed class ServerContext
{
    private readonly PlayerSlot[] _slots;
    private readonly Dictionary<uint, byte> _connectIdToSlot;
    private readonly Dictionary<uint, OutboundQueue> _outboundQueues = [];
    private readonly List<OutboundQueue> _outboundQueueList = [];

    public float DeltaTime { get; set; }

    public ServerContext(int maxPlayers = 32)
    {
        if (maxPlayers is < 1 or > 255)
            throw new ArgumentOutOfRangeException(nameof(maxPlayers));

        _slots = new PlayerSlot[maxPlayers];
        _connectIdToSlot = [with(maxPlayers)];
    }

    public int FindNextSlot() => Array.FindIndex(_slots, s => !s.IsOccupied);

    public bool TryAllocate(EnetPeer peer, Entity entity, byte slot)
    {
        // Manually pass in the slot so we can use the slot in other places as well
        if (slot >= _slots.Length || _slots[slot].IsOccupied || _connectIdToSlot.ContainsKey(peer.ConnectId))
        {
            return false;
        }

        _slots[slot] = new PlayerSlot
        {
            IsOccupied = true,
            Entity = entity,
            Peer = peer,
            ConnectId = peer.ConnectId,
        };
        _connectIdToSlot[peer.ConnectId] = slot;
        return true;
    }

    /// <summary>Releases the slot owned by a disconnected peer.</summary>
    /// <param name="incomingPeerId">The local peer identifier, which survives the disconnect unlike the connection identifier.</param>
    /// <param name="id">When this method returns, contains the released slot identifier.</param>
    /// <param name="entity">When this method returns, contains the entity that occupied the slot.</param>
    /// <returns><see langword="true" /> if a slot was released, otherwise, <see langword="false" />.</returns>
    public bool TryRelease(ushort incomingPeerId, out byte id, out Entity entity)
    {
        for (int index = 0; index < _slots.Length; index++)
        {
            if (!_slots[index].IsOccupied || _slots[index].Peer.IncomingPeerId != incomingPeerId)
            {
                continue;
            }

            id = (byte)index;
            entity = _slots[index].Entity;

            _connectIdToSlot.Remove(_slots[index].ConnectId);
            RemoveOutbound(_slots[index].ConnectId);
            _slots[index] = default;

            return true;
        }

        id = default;
        entity = default;
        return false;
    }

    public bool TryGet(byte id, out PlayerSlot slot)
    {
        if (id < _slots.Length && _slots[id].IsOccupied)
        {
            slot = _slots[id];
            return true;
        }

        slot = default;
        return false;
    }

    /// <summary>Queues a packet for delivery to a connected peer.</summary>
    /// <param name="connectId">The unique ENet connection identifier of the recipient.</param>
    /// <param name="payload">The packet payload; ownership transfers to the queue and the array must not be modified afterward.</param>
    /// <param name="channelId">The ENet channel on which to send the packet.</param>
    /// <param name="reliable">A value indicating whether ENet should deliver the packet reliably.</param>
    public void EnqueueOutbound(uint connectId, byte[] payload, byte channelId = 0, bool reliable = true)
    {
        ArgumentNullException.ThrowIfNull(payload);

        if (!_outboundQueues.TryGetValue(connectId, out var queue))
        {
            queue = new OutboundQueue(connectId);
            _outboundQueues.Add(connectId, queue);
            _outboundQueueList.Add(queue);
        }

        queue.Enqueue(new OutboundPacket(connectId, channelId, reliable, payload));
    }

    /// <summary>Gets the per-peer outbound queues in creation order.</summary>
    internal IReadOnlyList<OutboundQueue> OutboundQueues => _outboundQueueList;

    /// <summary>Looks up the player slot associated with an ENet connection.</summary>
    /// <param name="connectId">The unique ENet connection identifier.</param>
    /// <param name="id">When this method returns, contains the player's slot identifier.</param>
    /// <param name="slot">When this method returns, contains the occupied player slot.</param>
    /// <returns><see langword="true" /> if the connection is still allocated; otherwise, <see langword="false" />.</returns>
    public bool TryGetByConnectId(uint connectId, out byte id, out PlayerSlot slot)
    {
        if (_connectIdToSlot.TryGetValue(connectId, out id) && TryGet(id, out slot))
        {
            return true;
        }

        id = default;
        slot = default;
        return false;
    }

    public bool TryGetByPeer(EnetPeer peer, out byte id, out PlayerSlot slot) =>
        TryGetByConnectId(peer.ConnectId, out id, out slot);

    private void RemoveOutbound(uint connectId)
    {
        if (_outboundQueues.Remove(connectId, out var queue))
        {
            _outboundQueueList.Remove(queue);
        }
    }

    internal readonly record struct OutboundPacket(
        uint ConnectId,
        byte ChannelId,
        bool Reliable,
        byte[] Payload
    );

    internal sealed class OutboundQueue(uint connectId)
    {
        private readonly Queue<OutboundPacket> _packets = new();

        internal uint ConnectId { get; } = connectId;

        internal void Enqueue(OutboundPacket packet) => _packets.Enqueue(packet);

        internal bool TryPeek(out OutboundPacket packet) => _packets.TryPeek(out packet);

        internal bool TryDequeue(out OutboundPacket packet) => _packets.TryDequeue(out packet);

        internal void Clear() => _packets.Clear();
    }
}
