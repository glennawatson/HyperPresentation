// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Checks what the window hook does when the handle a subclass call carries no longer leads to a hook. Real hooks are covered by
/// UiaAccessibilityBridgeTests and WindowsAccessibilityServerTests; these cases touch no window, so they run on every operating system.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UiaWindowHookTests
{
    /// <summary>The message a window gets when something asks for its accessible object.</summary>
    private const uint GetObjectMessage = 0x003D;

    /// <summary>The object identifier UI Automation sends to ask for the root provider.</summary>
    private const nint UiaRootObjectId = -25;

    /// <summary>What a handle that leads to something other than a hook holds.</summary>
    private const string NotAHook = "not a hook";

    /// <summary>Verifies that with no hook behind the handle the logger writes nothing and the message is left to the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoHookBehindTheHandle_LeavesTheMessage()
    {
        var other = GCHandle.Alloc(NotAHook);
        try
        {
            var handle = (nuint)GCHandle.ToIntPtr(other);

            using (Assert.Multiple())
            {
                await Assert.That(UiaWindowProcedure.LoggerOf(0)).IsSameReferenceAs(NullLogger.Instance);
                await Assert.That(UiaWindowProcedure.LoggerOf(handle)).IsSameReferenceAs(NullLogger.Instance);
                await Assert.That(UiaWindowProcedure.Handle(GetObjectMessage, 0, UiaRootObjectId, handle)).IsEqualTo(0);
            }
        }
        finally
        {
            other.Free();
        }
    }
}
