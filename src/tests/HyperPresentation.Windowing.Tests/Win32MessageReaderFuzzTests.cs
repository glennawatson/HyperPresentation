// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Fuzzes how any Win32 window message becomes a window event. The reader is plain managed code, so this runs on every system; the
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
    /// Verifies that any message with any parameters reads into an event without failing: pointer positions are the signed halves of
    /// the position word, a size is its unsigned halves, and typed text is never half of a character.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMessage_ReadsIntoAnEvent()
    {
        var checkedCases = 0;
        Gen.Select(Gen.UInt[0, MessageLimit], Gen.ULong, Gen.Long, Gen.UInt).Sample(
            (message, primary, secondary, modifiers) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var read = Win32MessageReader.Read(message, (nuint)primary, (nint)secondary, modifiers);
                return read.Kind switch
                {
                    WindowEventKind.PointerMoved or WindowEventKind.PointerDown or WindowEventKind.PointerUp =>
                        read.X == (short)(secondary & HalfMask) && read.Y == (short)((secondary >> HalfWord) & HalfMask),
                    WindowEventKind.Resized => read.X == (int)(secondary & HalfMask) && read.Y == (int)((secondary >> HalfWord) & HalfMask),
                    WindowEventKind.TextInput => read.Code == (uint)primary && !char.IsSurrogate((char)primary),
                    _ => true,
                };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
