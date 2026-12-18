// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>How the Metal frame ring keeps the CPU from writing what the GPU still reads. It needs no Mac, so it runs everywhere.</summary>
public sealed class FrameRingTests
{
    /// <summary>The serial of the second frame, which is also the number of frames some tests submit.</summary>
    private const int SecondSerial = 2;

    /// <summary>The code Metal gives a command buffer whose GPU was removed.</summary>
    private const nint Removed = 11;

    /// <summary>The code Metal gives a command buffer the system stopped from using the GPU.</summary>
    private const nint Revoked = 4;

    /// <summary>A handle for a command buffer that no test submitted before.</summary>
    private const nint LateHandle = 99;

    /// <summary>Verifies only a removed or revoked device counts as lost.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DeviceLoss_IsOnlyRemovalOrRevocation()
    {
        var checkedCases = 0;
        Gen.OneOf(Gen.Const((int)Removed), Gen.Const((int)Revoked), Gen.Int).Sample(
            code =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return MetalDeviceLoss.Means(code) == (code == Removed || code == Revoked);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a frame that found the GPU gone is seen once finished, without waiting, and stays remembered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LookForLoss_SeesAFinishedFrameThatLostTheDevice()
    {
        var gpu = new FakeGpu();
        var fences = new FakeFences(gpu);
        var ring = new FrameRing();
        ring.Submit(fences, LateHandle);
        gpu.Lose(LateHandle);

        var beforeItFinished = ring.LookForLoss(fences);
        gpu.Finish(LateHandle);
        var finished = ring.LookForLoss(fences);
        ring.Drain(fences);

        await Assert.That(beforeItFinished).IsFalse();
        await Assert.That(finished).IsTrue();
        await Assert.That(ring.DeviceLost).IsTrue();
        await Assert.That(gpu.Waits).IsEqualTo(0);
    }

    /// <summary>Verifies a loss is noticed when the ring gives a frame back, and a healthy frame is no loss.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drain_NotesALostFrame()
    {
        var gpu = new FakeGpu();
        var fences = new FakeFences(gpu);
        var ring = new FrameRing();
        ring.Submit(fences, LateHandle);
        ring.Drain(fences);
        var healthy = ring.DeviceLost;

        ring.Submit(fences, LateHandle + 1);
        gpu.Lose(LateHandle + 1);
        ring.Drain(fences);

        await Assert.That(healthy).IsFalse();
        await Assert.That(ring.DeviceLost).IsTrue();
    }

    /// <summary>Verifies that a ring with nothing submitted waits for nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Acquire_NothingSubmitted_DoesNotWait()
    {
        var gpu = new FakeGpu();
        var ring = new FrameRing();

        ring.Acquire(new FakeFences(gpu));

        using (Assert.Multiple())
        {
            await Assert.That(gpu.Waits).IsEqualTo(0);
            await Assert.That(ring.Held).IsEqualTo(0);
            await Assert.That(ring.Slot).IsEqualTo(0);
            await Assert.That(ring.NextSerial).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that submitting takes one hold and moves to the next slot and serial.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Submit_TakesOneHoldAndAdvances()
    {
        var gpu = new FakeGpu();
        var ring = new FrameRing();

        ring.Submit(new FakeFences(gpu), LateHandle);

        using (Assert.Multiple())
        {
            await Assert.That(gpu.Retains).IsEqualTo(1);
            await Assert.That(ring.Held).IsEqualTo(1);
            await Assert.That(ring.Slot).IsEqualTo(1);
            await Assert.That(ring.NextSerial).IsEqualTo(SecondSerial);
        }
    }

    /// <summary>Verifies that the slot comes round to the first after one frame per slot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Slot_AfterOneFramePerSlot_ReturnsToTheFirst()
    {
        var gpu = new FakeGpu();
        var ring = new FrameRing();
        var fences = new FakeFences(gpu);

        for (nint frame = 1; frame <= FrameRing.Slots; frame++)
        {
            ring.Acquire(fences);
            gpu.Finish(frame);
            ring.Submit(fences, frame);
        }

        await Assert.That(ring.Slot).IsEqualTo(0);
    }

    /// <summary>Verifies that a frame that reuses a slot waits for the GPU to finish the frame that held it, then gives its hold back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Acquire_SlotStillOnTheGpu_WaitsThenReleases()
    {
        var gpu = new FakeGpu();
        var ring = new FrameRing();
        var fences = new FakeFences(gpu);
        for (nint frame = 1; frame <= FrameRing.Slots; frame++)
        {
            ring.Acquire(fences);
            ring.Submit(fences, frame);
        }

        ring.Acquire(fences);

        using (Assert.Multiple())
        {
            await Assert.That(gpu.Waits).IsEqualTo(1);
            await Assert.That(gpu.Releases).IsEqualTo(1);
            await Assert.That(gpu.Violations).IsEqualTo(0);
            await Assert.That(ring.Held).IsEqualTo(FrameRing.Slots - 1);
        }
    }

    /// <summary>Verifies that a frame whose slot already finished does not wait.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Acquire_SlotAlreadyFinished_DoesNotWait()
    {
        var gpu = new FakeGpu();
        var ring = new FrameRing();
        var fences = new FakeFences(gpu);
        for (nint frame = 1; frame <= FrameRing.Slots; frame++)
        {
            ring.Acquire(fences);
            ring.Submit(fences, frame);
        }

        gpu.Finish(1);
        ring.Acquire(fences);

        using (Assert.Multiple())
        {
            await Assert.That(gpu.Waits).IsEqualTo(0);
            await Assert.That(gpu.Releases).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that a submit with no acquire before it still finishes the frame that held the slot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Submit_WithoutAcquire_FinishesThePreviousHolder()
    {
        var gpu = new FakeGpu();
        var ring = new FrameRing();
        var fences = new FakeFences(gpu);
        for (nint frame = 1; frame <= FrameRing.Slots; frame++)
        {
            ring.Submit(fences, frame);
        }

        ring.Submit(fences, LateHandle);

        using (Assert.Multiple())
        {
            await Assert.That(gpu.Violations).IsEqualTo(0);
            await Assert.That(gpu.Waits).IsEqualTo(1);
            await Assert.That(gpu.HoldsOut).IsEqualTo(FrameRing.Slots);
        }
    }

    /// <summary>Verifies the waits a resource's last serial asks for.</summary>
    /// <param name="serial">The serial the resource was last used by.</param>
    /// <param name="finished">Whether the frame with serial 2 has finished.</param>
    /// <param name="waits">The waits expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0L, false, 0)]
    [Arguments(-4L, false, 0)]
    [Arguments(4L, false, 0)]
    [Arguments(2L, false, 1)]
    [Arguments(2L, true, 0)]
    public async Task WaitFor_Serial_WaitsOnlyForAnUnfinishedFrame(long serial, bool finished, int waits)
    {
        var gpu = new FakeGpu();
        var ring = new FrameRing();
        var fences = new FakeFences(gpu);
        for (nint frame = 1; frame <= FrameRing.Slots; frame++)
        {
            ring.Submit(fences, frame);
        }

        if (finished)
        {
            gpu.Finish(SecondSerial);
        }

        ring.WaitFor(fences, serial);

        await Assert.That(gpu.Waits).IsEqualTo(waits);
    }

    /// <summary>Verifies that a serial whose slot was taken over by a later frame is not waited for, because taking the slot waited already.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaitFor_SerialOfAReusedSlot_DoesNotWait()
    {
        var gpu = new FakeGpu();
        var ring = new FrameRing();
        var fences = new FakeFences(gpu);
        for (nint frame = 1; frame <= FrameRing.Slots + 1; frame++)
        {
            ring.Acquire(fences);
            ring.Submit(fences, frame);
        }

        var waitsBefore = gpu.Waits;
        ring.WaitFor(fences, 1);

        await Assert.That(gpu.Waits).IsEqualTo(waitsBefore);
    }

    /// <summary>Verifies that a serial whose hold was already given back is not waited for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaitFor_SerialAlreadyReleased_DoesNotWait()
    {
        var gpu = new FakeGpu();
        var ring = new FrameRing();
        var fences = new FakeFences(gpu);
        ring.Submit(fences, LateHandle);
        ring.Drain(fences);
        var waitsBefore = gpu.Waits;

        ring.WaitFor(fences, 1);

        await Assert.That(gpu.Waits).IsEqualTo(waitsBefore);
    }

    /// <summary>Verifies that draining waits for every frame in flight and gives back every hold once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drain_FramesInFlight_WaitsAndReleasesAll()
    {
        var gpu = new FakeGpu();
        var ring = new FrameRing();
        var fences = new FakeFences(gpu);
        for (nint frame = 1; frame <= SecondSerial; frame++)
        {
            ring.Submit(fences, frame);
        }

        ring.Drain(fences);
        ring.Drain(fences);

        using (Assert.Multiple())
        {
            await Assert.That(gpu.Waits).IsEqualTo(SecondSerial);
            await Assert.That(gpu.Releases).IsEqualTo(SecondSerial);
            await Assert.That(gpu.Violations).IsEqualTo(0);
            await Assert.That(ring.Held).IsEqualTo(0);
        }
    }
}
