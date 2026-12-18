// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that <see cref="ManagedMediaPlatform"/> gives the managed decoders and nothing from the system.</summary>
public sealed class ManagedMediaPlatformTests
{
    /// <summary>Verifies that the default decoder is a managed one and is not called hardware.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateDecoder_GivesAManagedDecoder()
    {
        using var decoder = new ManagedMediaPlatform().CreateDecoder(MediaFiles.MotionJpegTrack(0), out var hardware);

        await Assert.That(decoder).IsNotNull();
        await Assert.That(hardware).IsFalse();
    }

    /// <summary>Verifies that no hardware decoder is given, and the reason is in plain words.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateHardwareDecoder_GivesNoneAndSaysWhy()
    {
        var decoder = new ManagedMediaPlatform().CreateHardwareDecoder(MediaFiles.MotionJpegTrack(0), out var reason);

        await Assert.That(decoder).IsNull();
        await Assert.That(reason).IsNotEmpty();
        await Assert.That(static () => new ManagedMediaPlatform().CreateHardwareDecoder(null!, out _)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that there is no sound output.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateAudioOutput_GivesNone() => await Assert.That(new ManagedMediaPlatform().CreateAudioOutput()).IsNull();
}
