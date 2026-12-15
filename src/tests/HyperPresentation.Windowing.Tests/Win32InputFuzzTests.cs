// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Fuzzes how any virtual key and any key state word become keys and held buttons. The reader is plain managed code, so this runs on
/// every system; the class carries the Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32InputFuzzTests
{
    /// <summary>The MK_LBUTTON bit of a key state word.</summary>
    private const ulong LeftHeld = 0x01;

    /// <summary>The MK_RBUTTON bit of a key state word.</summary>
    private const ulong RightHeld = 0x02;

    /// <summary>The MK_MBUTTON bit of a key state word.</summary>
    private const ulong MiddleHeld = 0x10;

    /// <summary>Verifies that any virtual key number reads as a key without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVirtualKey_ReadsAsAKey()
    {
        var checkedCases = 0;
        Gen.UInt.Sample(
            virtualKey =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Enum.IsDefined(Win32Input.ToKey(virtualKey));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any key state word gives exactly the buttons whose bits are set, and no others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKeyState_GivesTheButtonsHeld()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            state =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var held = Win32Input.ToHeldButtons((nuint)state);
                var word = (ulong)(nuint)state;
                return ((held & PointerButtons.Left) != 0) == ((word & LeftHeld) != 0)
                    && ((held & PointerButtons.Right) != 0) == ((word & RightHeld) != 0)
                    && ((held & PointerButtons.Middle) != 0) == ((word & MiddleHeld) != 0)
                    && (held & ~(PointerButtons.Left | PointerButtons.Right | PointerButtons.Middle)) == PointerButtons.None;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
