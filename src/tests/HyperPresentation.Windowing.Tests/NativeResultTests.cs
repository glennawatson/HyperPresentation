// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the file descriptors system calls give back.</summary>
public sealed class NativeResultTests
{
    /// <summary>The text of the failure.</summary>
    private const string Failure = "The file could not be made.";

    /// <summary>Verifies that a descriptor the call made is handed back.</summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(7)]
    public async Task Descriptor_Made_IsHandedBack(int descriptor) =>
        await Assert.That(NativeResult.Descriptor(descriptor, Failure)).IsEqualTo(descriptor);

    /// <summary>Verifies that a failed call throws with the text it was given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Descriptor_Failed_Throws() =>
        await Assert.That(static () => NativeResult.Descriptor(-1, Failure)).Throws<IOException>().WithMessage(Failure);
}
