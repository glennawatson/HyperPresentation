// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Fuzzes what is read from any Win32 window message. The reader is plain managed code, so this runs on every system; the
/// class carries the Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32MessageReaderFuzzTests
{
    /// <summary>The largest message number tried, past every one the reader knows.</summary>
    private const uint MessageLimit = 0x0400;

    /// <summary>The mask of a 16 bit half word.</summary>
    private const long HalfMask = 0xFFFF;

    /// <summary>The bits in a half word.</summary>
    private const int HalfWord = 16;

    /// <summary>
    /// Verifies that any message with any parameters reads without failing: pointer positions are the signed halves of
    /// the position word, a size is its unsigned halves, and typed text is never half of a character.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMessage_IsRead()
    {
        var checkedCases = 0;
        Gen.Select(Gen.UInt[0, MessageLimit], Gen.ULong, Gen.Long, Gen.Int[0, (int)(KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt)]).Sample(
            (message, primary, secondary, keys) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var held = (KeyModifiers)keys;
                var button = Win32MessageReader.Pressed(message) | Win32MessageReader.Released(message);
                PointerInput at = new((short)(secondary & HalfMask), (short)((secondary >> HalfWord) & HalfMask), button, held);
                var moved = Win32MessageReader.ReadMove((nuint)primary, (nint)secondary, held);
                var wheel = Win32MessageReader.ReadWheel(message, (nuint)primary, held);
                var isText = Win32MessageReader.TryReadText((nuint)primary, held, out var typed);
                return Win32MessageReader.ReadPointer((nint)secondary, button, held) == at
                    && moved == at with { Buttons = moved.Buttons }
                    && Win32MessageReader.ReadSize((nint)secondary) == new SurfaceSize((int)(secondary & HalfMask), (int)((secondary >> HalfWord) & HalfMask))
                    && (wheel.Left == 0 || wheel.Up == 0)
                    && (!isText || (typed.Character.Value == (char)primary && !char.IsSurrogate((char)primary)));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
