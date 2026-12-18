// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal;

namespace HyperPresentation.Windowing.Tests;

/// <summary>How the Metal vertex buffers grow: the new buffer is made before the old one is let go. It needs no Mac, so it runs everywhere.</summary>
public sealed class GrowableBufferTests
{
    /// <summary>The capacity a first-sized buffer doubles to.</summary>
    private const int Doubled = GrowableBuffer.FirstCapacity + GrowableBuffer.FirstCapacity;

    /// <summary>Verifies the capacity a buffer grows to.</summary>
    /// <param name="current">The capacity in use.</param>
    /// <param name="needed">The vertices the frame has.</param>
    /// <param name="expected">The capacity expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0, GrowableBuffer.FirstCapacity)]
    [Arguments(0, 10, GrowableBuffer.FirstCapacity)]
    [Arguments(GrowableBuffer.FirstCapacity, GrowableBuffer.FirstCapacity + 1, GrowableBuffer.FirstCapacity * 2)]
    [Arguments(GrowableBuffer.FirstCapacity, GrowableBuffer.FirstCapacity * 5, GrowableBuffer.FirstCapacity * 5)]
    [Arguments(-4, 7, GrowableBuffer.FirstCapacity)]
    [Arguments(GrowableBuffer.MaxCapacity, GrowableBuffer.MaxCapacity + 1, GrowableBuffer.MaxCapacity + 1)]
    [Arguments(int.MaxValue, 1, GrowableBuffer.MaxCapacity)]
    public async Task NextCapacity_GrowsByDoublingOrToWhatIsNeeded(int current, int needed, int expected) =>
        await Assert.That(GrowableBuffer.NextCapacity(current, needed)).IsEqualTo(expected);

    /// <summary>Verifies that the first call makes a buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ensure_NoBuffer_MakesOne()
    {
        var log = new BufferLog();
        FakeBuffer? buffer = null;
        var capacity = 0;

        var made = GrowableBuffer.Ensure(ref buffer, ref capacity, 1, new FakeBufferFactory(log));

        using (Assert.Multiple())
        {
            await Assert.That(made).IsTrue();
            await Assert.That(buffer).IsNotNull();
            await Assert.That(capacity).IsEqualTo(GrowableBuffer.FirstCapacity);
            await Assert.That(log.Events).IsEquivalentTo(["create 4096"]);
        }
    }

    /// <summary>Verifies that a buffer that is big enough is kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ensure_BufferBigEnough_KeepsIt()
    {
        var log = new BufferLog();
        var kept = new FakeBuffer(log, GrowableBuffer.FirstCapacity);
        var buffer = (FakeBuffer?)kept;
        var capacity = GrowableBuffer.FirstCapacity;

        var made = GrowableBuffer.Ensure(ref buffer, ref capacity, GrowableBuffer.FirstCapacity, new FakeBufferFactory(log));

        using (Assert.Multiple())
        {
            await Assert.That(made).IsFalse();
            await Assert.That(buffer).IsSameReferenceAs(kept);
            await Assert.That(log.Events).IsEmpty();
        }
    }

    /// <summary>Verifies that the larger buffer is made before the smaller one is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ensure_TooSmall_MakesTheNewBufferBeforeDisposingTheOld()
    {
        var log = new BufferLog();
        var buffer = (FakeBuffer?)new FakeBuffer(log, GrowableBuffer.FirstCapacity);
        var capacity = GrowableBuffer.FirstCapacity;

        _ = GrowableBuffer.Ensure(ref buffer, ref capacity, GrowableBuffer.FirstCapacity + 1, new FakeBufferFactory(log));

        using (Assert.Multiple())
        {
            await Assert.That(log.Events).IsEquivalentTo(["create 8192", "dispose 4096"]);
            await Assert.That(capacity).IsEqualTo(Doubled);
            await Assert.That(buffer?.Capacity).IsEqualTo(Doubled);
        }
    }

    /// <summary>Verifies that a buffer the GPU would not make leaves the old buffer and its capacity as they were.</summary>
    /// <param name="throws">Whether the factory throws instead of answering nothing.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Ensure_FactoryFails_KeepsTheOldBuffer(bool throws)
    {
        var log = new BufferLog();
        var old = new FakeBuffer(log, GrowableBuffer.FirstCapacity);
        var buffer = (FakeBuffer?)old;
        var capacity = GrowableBuffer.FirstCapacity;
        var failing = new FakeBufferFactory(log) { Throws = throws, Fails = !throws };

        await Assert.That(() => GrowableBuffer.Ensure(ref buffer, ref capacity, GrowableBuffer.FirstCapacity + 1, failing)).Throws<InvalidOperationException>();

        using (Assert.Multiple())
        {
            await Assert.That(buffer).IsSameReferenceAs(old);
            await Assert.That(capacity).IsEqualTo(GrowableBuffer.FirstCapacity);
            await Assert.That(log.Events).IsEmpty();
        }
    }
}
