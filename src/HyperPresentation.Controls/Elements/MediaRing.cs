// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A small ring of reusable slots between the thread that decodes and the one that shows or plays. The decoder rents a free slot, fills
/// it and marks it ready; the player takes ready slots in order and releases them. Decoding stops by itself when no slot is free, so
/// the decoder stays only a few pictures ahead, and no slot is made after the ring is.
/// </summary>
/// <typeparam name="TSlot">The slot type.</typeparam>
[DebuggerDisplay("MediaRing: {Slots.Length} slots")]
public sealed class MediaRing<TSlot>
    where TSlot : class, new()
{
    /// <summary>The slot numbers waiting to be filled.</summary>
    private Channel<int> _free = null!;

    /// <summary>The slot numbers filled and waiting to be played, in order.</summary>
    private Channel<int> _ready = null!;

    /// <summary>Initializes a new instance of the <see cref="MediaRing{TSlot}"/> class with every slot free.</summary>
    /// <param name="capacity">The number of slots.</param>
    public MediaRing(int capacity)
    {
        Slots = new TSlot[capacity];
        for (var index = 0; index < capacity; index++)
        {
            Slots[index] = new();
        }

        Restart();
    }

    /// <summary>Gets the slots, which stay for the life of the ring.</summary>
    public TSlot[] Slots { get; }

    /// <summary>Waits for a free slot.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The slot's number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ValueTask<int> RentAsync(CancellationToken cancellationToken) => _free.Reader.ReadAsync(cancellationToken);

    /// <summary>Marks a rented slot filled, after the slots already ready.</summary>
    /// <param name="slot">The slot's number.</param>
    public void Publish(int slot) => _ = _ready.Writer.TryWrite(slot);

    /// <summary>Waits until a slot is ready, or the ring is complete and empty.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns><see langword="true"/> when a slot is ready; <see langword="false"/> when none ever will be.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ValueTask<bool> WaitReadyAsync(CancellationToken cancellationToken) => _ready.Reader.WaitToReadAsync(cancellationToken);

    /// <summary>Takes the oldest ready slot.</summary>
    /// <param name="slot">Receives the slot's number.</param>
    /// <returns><see langword="true"/> when one was ready.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryTake(out int slot) => _ready.Reader.TryRead(out slot);

    /// <summary>Looks at the oldest ready slot without taking it.</summary>
    /// <param name="slot">Receives the slot's number.</param>
    /// <returns><see langword="true"/> when one is ready.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryPeek(out int slot) => _ready.Reader.TryPeek(out slot);

    /// <summary>Gives a taken slot back to be filled again.</summary>
    /// <param name="slot">The slot's number.</param>
    public void Release(int slot) => _ = _free.Writer.TryWrite(slot);

    /// <summary>Says no more slots will be marked ready, so the player's wait ends once the ready slots are taken.</summary>
    public void Complete() => _ = _ready.Writer.TryComplete();

    /// <summary>Makes every slot free again and forgets what was ready, for a new run of the same media.</summary>
    public void Restart()
    {
        var options = new BoundedChannelOptions(Slots.Length) { SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.Wait };
        _free = Channel.CreateBounded<int>(options);
        _ready = Channel.CreateBounded<int>(options);
        for (var index = 0; index < Slots.Length; index++)
        {
            _ = _free.Writer.TryWrite(index);
        }
    }
}
