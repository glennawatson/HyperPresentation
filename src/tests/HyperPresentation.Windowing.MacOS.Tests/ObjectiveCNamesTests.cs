// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>How a UTF-8 class, selector or field name gets the terminating zero the runtime's C functions read up to.</summary>
public sealed class ObjectiveCNamesTests
{
    /// <summary>Verifies that a name is copied with one zero after it and that the result is exactly the name and the zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Terminate_AddsOneZero()
    {
        byte[] terminated = [.. ObjectiveCNames.Terminate("alloc"u8, stackalloc byte[ObjectiveCNames.MostBytes])];

        await Assert.That(terminated).IsEquivalentTo("alloc\0"u8.ToArray());
    }

    /// <summary>Verifies that an empty name, a name with a zero inside and a name with no room for its zero are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Terminate_RefusesNamesTheRuntimeWouldMisread()
    {
        using (Assert.Multiple())
        {
            await Assert.That(static () => Terminate([], ObjectiveCNames.MostBytes)).Throws<ArgumentException>();
            await Assert.That(static () => Terminate([.. "in\0side"u8], ObjectiveCNames.MostBytes)).Throws<ArgumentException>();
            await Assert.That(static () => Terminate([.. "full"u8], "full"u8.Length)).Throws<ArgumentException>();
            await Assert.That(Terminate([.. "fits"u8], "fits"u8.Length + 1)).IsEqualTo("fits"u8.Length + 1);
        }
    }

    /// <summary>Verifies that any name of non-zero bytes that fits is terminated, and any name holding a zero is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyName_IsTerminatedOrRefused()
    {
        var checkedCases = 0;
        Gen.Byte.Array[1, ObjectiveCNames.MostBytes + 1].Sample(
            name =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var fits = name.Length < ObjectiveCNames.MostBytes && Array.IndexOf(name, (byte)0) < 0;
                try
                {
                    var terminated = ObjectiveCNames.Terminate(name, stackalloc byte[ObjectiveCNames.MostBytes]);
                    return fits && terminated.Length == name.Length + 1 && terminated[..^1].SequenceEqual(name) && terminated[^1] == 0;
                }
                catch (ArgumentException)
                {
                    return !fits;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Terminates a name into a buffer of a given size.</summary>
    /// <param name="name">The name.</param>
    /// <param name="room">The buffer size.</param>
    /// <returns>The length of the terminated name.</returns>
    private static int Terminate(byte[] name, int room) => ObjectiveCNames.Terminate(name, new byte[room]).Length;
}
