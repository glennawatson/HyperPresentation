// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>
/// Asks Metal about a committed command buffer through Objective-C messages, so a frame allocates nothing. A frame's command buffer is
/// autoreleased and the frame's autorelease pool pops before the GPU finishes, so <see cref="Retain"/> takes a hold on it with
/// <c>objc_retain</c>, which follows the Objective-C ownership rule that whoever keeps an object past its pool must retain it, and
/// <see cref="Release"/> gives the hold back once with <c>objc_release</c>.
/// </summary>
public readonly record struct ObjectiveCFences : ICommandFences
{
    /// <summary>
    /// The status from which the GPU is done with the buffer. The statuses run in the order of Apple's table
    /// (https://developer.apple.com/documentation/metal/mtlcommandbuffer/status), which ends at completed and error, and both are
    /// final, so a failed buffer also frees its resources.
    /// </summary>
    private const MetalCommandBufferStatus FinishedFrom = MetalCommandBufferStatus.Completed;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsFinished(nint commands) => NativeMethods.SendUnsigned(commands, Selectors.Status.ToPointer()) >= (nuint)FinishedFrom;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WaitUntilFinished(nint commands) => NativeMethods.SendVoid(commands, Selectors.WaitUntilCompleted.ToPointer());

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Retain(nint commands) => _ = NativeMethods.Retain(commands);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Release(nint commands) => NativeMethods.Release(commands);

    /// <inheritdoc/>
    public bool FoundDeviceLost(nint commands)
    {
        if (NativeMethods.SendUnsigned(commands, Selectors.Status.ToPointer()) != (nuint)MetalCommandBufferStatus.Error)
        {
            return false;
        }

        var error = NativeMethods.Send(commands, Selectors.Error.ToPointer());
        return error != 0 && MetalDeviceLoss.Means((nint)NativeMethods.SendUnsigned(error, Selectors.Code.ToPointer()));
    }
}
