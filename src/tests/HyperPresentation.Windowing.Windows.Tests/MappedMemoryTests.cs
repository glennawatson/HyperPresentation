// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Direct3D.Interop;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks the span made over mapped Direct3D memory, including the case where a translation layer maps the memory but gives no address.
/// These touch no GPU, so they run on every operating system.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class MappedMemoryTests
{
    /// <summary>The bytes of the memory the tests map.</summary>
    private const int Length = 8;

    /// <summary>The index of the byte the memory starts with a value in.</summary>
    private const int ReadIndex = 3;

    /// <summary>The index of the byte the span writes.</summary>
    private const int WriteIndex = 5;

    /// <summary>The value the memory starts with.</summary>
    private const byte StartValue = 7;

    /// <summary>The value the span writes.</summary>
    private const byte WrittenValue = 9;

    /// <summary>Verifies that a mapped address of 0 is refused with a message that names what was being done.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AsSpan_NoAddress_ThrowsWithTheAction()
    {
        var message = string.Empty;
        try
        {
            _ = MappedMemory.AsSpan(0, Length, "write the frame's vertices");
        }
        catch (InvalidOperationException exception)
        {
            message = exception.Message;
        }

        await Assert.That(message).Contains("write the frame's vertices");
    }

    /// <summary>Verifies that a span over an address reads and writes the memory at that address.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AsSpan_Address_SharesTheMemory()
    {
        var memory = GC.AllocateArray<byte>(Length, pinned: true);
        memory[ReadIndex] = StartValue;

        var span = MappedMemory.AsSpan((ulong)Marshal.UnsafeAddrOfPinnedArrayElement(memory, 0), Length, "read the frame");
        var seen = span[ReadIndex];
        span[WriteIndex] = WrittenValue;

        using (Assert.Multiple())
        {
            await Assert.That(span.Length).IsEqualTo(Length);
            await Assert.That(seen).IsEqualTo(StartValue);
            await Assert.That(memory[WriteIndex]).IsEqualTo(WrittenValue);
        }
    }
}
