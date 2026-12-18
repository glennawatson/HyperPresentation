// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Rendering.Direct3D.Interop;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the handle that owns a Direct3D COM object. The handles here own nothing, so no GPU is touched and they run on every operating system.</summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DObjectHandleTests
{
    /// <summary>A pointer value that is no real object.</summary>
    private const nint SomePointer = 0x1000;

    /// <summary>Verifies that a handle gives back the pointer it was made with and is valid, and that disposing a handle that owns nothing releases nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToPointer_HandleThatOwnsNothing_GivesBackThePointer()
    {
        var handle = new Direct3DObjectHandle(SomePointer, ownsHandle: false);

        var pointer = handle.ToPointer();
        var invalid = handle.IsInvalid;
        handle.Dispose();

        using (Assert.Multiple())
        {
            await Assert.That(pointer).IsEqualTo(SomePointer);
            await Assert.That(invalid).IsFalse();
            await Assert.That(handle.IsClosed).IsTrue();
        }
    }

    /// <summary>Verifies that the handle with no object is invalid and holds a null pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task None_HoldsNoObject()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Direct3DObjectHandle.None.IsInvalid).IsTrue();
            await Assert.That(Direct3DObjectHandle.None.ToPointer()).IsEqualTo((nint)0);
        }
    }
}
