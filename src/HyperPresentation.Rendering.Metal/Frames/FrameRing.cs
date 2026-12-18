// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Rendering.Metal;

/// <summary>
/// Keeps at most <see cref="Slots"/> frames in flight, so the CPU never writes a buffer the GPU still reads. Each frame has a number,
/// its serial, and a slot; a frame takes a slot only after the frame that last held it has finished on the GPU. Apple's
/// "Synchronizing CPU and GPU work" sample (https://developer.apple.com/documentation/metal/synchronizing-cpu-and-gpu-work) does
/// the same with a semaphore signalled from a completion handler; this type polls the command buffer's status instead, which needs
/// no Objective-C block and so allocates nothing. Every method must run on one thread.
/// </summary>
[DebuggerDisplay("FrameRing: {Held} held, next serial {NextSerial}")]
public sealed class FrameRing
{
    /// <summary>
    /// The frames in flight at most. Apple's sample uses three because a CAMetalLayer hands out at most three drawables, so more frames could not be shown at once.
    /// </summary>
    /// <remarks>Internal: as a public const it would be copied into callers.</remarks>
    internal const int Slots = 3;

    /// <summary>The handle of the command buffer each slot holds, or 0 for a slot that holds none.</summary>
    private readonly nint[] _commands = new nint[Slots];

    /// <summary>The serial of the frame each slot holds.</summary>
    private readonly long[] _serials = new long[Slots];

    /// <summary>The number of frames submitted so far.</summary>
    private long _submitted;

    /// <summary>Gets the serial the frame being built will have once submitted. Serials start at 1.</summary>
    public long NextSerial => _submitted + 1;

    /// <summary>Gets the slot of the frame being built, which is the one whose buffers the CPU may write.</summary>
    public int Slot => (int)(_submitted % Slots);

    /// <summary>Gets a value indicating whether a frame failed because the GPU is gone.</summary>
    public bool DeviceLost { get; private set; }

    /// <summary>Gets the number of slots that hold a command buffer the ring has not finished with.</summary>
    public int Held
    {
        get
        {
            var held = 0;
            foreach (var commands in _commands)
            {
                if (commands != 0)
                {
                    held++;
                }
            }

            return held;
        }
    }

    /// <summary>Makes the slot of the frame being built safe to write by waiting for the frame that last used it.</summary>
    /// <typeparam name="TFences">The type that asks the GPU.</typeparam>
    /// <param name="fences">Asks the GPU.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Acquire<TFences>(in TFences fences)
        where TFences : struct, ICommandFences => Finish(in fences, Slot);

    /// <summary>Waits until the frame with a serial has finished on the GPU, so a resource it used can be written.</summary>
    /// <typeparam name="TFences">The type that asks the GPU.</typeparam>
    /// <param name="fences">Asks the GPU.</param>
    /// <param name="serial">The serial of the frame, or 0 for a resource no frame used.</param>
    public void WaitFor<TFences>(in TFences fences, long serial)
        where TFences : struct, ICommandFences
    {
        // A serial that was never submitted used nothing on the GPU. A slot that holds another serial was taken over, which
        // happens only after Acquire saw the frame finish.
        if (serial <= 0 || serial > _submitted)
        {
            return;
        }

        var slot = (int)((serial - 1) % Slots);
        var commands = _commands[slot];
        if (commands == 0 || _serials[slot] != serial)
        {
            return;
        }

        if (!fences.IsFinished(commands))
        {
            fences.WaitUntilFinished(commands);
        }
    }

    /// <summary>Records a committed command buffer as the frame of the current slot, holding it until the frame finishes.</summary>
    /// <typeparam name="TFences">The type that asks the GPU.</typeparam>
    /// <param name="fences">Asks the GPU.</param>
    /// <param name="commands">The handle of the committed command buffer.</param>
    public void Submit<TFences>(in TFences fences, nint commands)
        where TFences : struct, ICommandFences
    {
        var slot = Slot;

        // Acquire already did this; doing it again keeps a caller that skipped Acquire from losing a hold.
        Finish(in fences, slot);
        fences.Retain(commands);
        _commands[slot] = commands;
        _serials[slot] = NextSerial;
        _submitted++;
    }

    /// <summary>Waits for every frame still in flight and gives back the holds, so the resources they used can be released.</summary>
    /// <typeparam name="TFences">The type that asks the GPU.</typeparam>
    /// <param name="fences">Asks the GPU.</param>
    public void Drain<TFences>(in TFences fences)
        where TFences : struct, ICommandFences
    {
        for (var slot = 0; slot < Slots; slot++)
        {
            Finish(in fences, slot);
        }
    }

    /// <summary>Looks at the frames the GPU has finished, without waiting for any, for one that found the device gone.</summary>
    /// <typeparam name="TFences">The type that asks the GPU.</typeparam>
    /// <param name="fences">Asks the GPU.</param>
    /// <returns><see cref="DeviceLost"/>.</returns>
    public bool LookForLoss<TFences>(in TFences fences)
        where TFences : struct, ICommandFences
    {
        foreach (var commands in _commands)
        {
            if (commands != 0 && fences.IsFinished(commands))
            {
                DeviceLost |= fences.FoundDeviceLost(commands);
            }
        }

        return DeviceLost;
    }

    /// <summary>Waits for the command buffer a slot holds, then gives back the hold.</summary>
    /// <typeparam name="TFences">The type that asks the GPU.</typeparam>
    /// <param name="fences">Asks the GPU.</param>
    /// <param name="slot">The slot.</param>
    private void Finish<TFences>(in TFences fences, int slot)
        where TFences : struct, ICommandFences
    {
        var commands = _commands[slot];
        if (commands == 0)
        {
            return;
        }

        if (!fences.IsFinished(commands))
        {
            fences.WaitUntilFinished(commands);
        }

        DeviceLost |= fences.FoundDeviceLost(commands);
        fences.Release(commands);
        _commands[slot] = 0;
    }
}
