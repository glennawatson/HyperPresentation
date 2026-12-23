// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;
using HyperPresentation.Platform;
using HyperPresentation.Platform.Windows;

namespace HyperPresentation.App.Windows.Tests;

/// <summary>Checks what the platform project gives an app. Opening a window needs a desktop, so the window tests cover it.</summary>
public sealed class PlatformHostTests
{
    /// <summary>The app's id.</summary>
    private const string Id = "org.example.app";

    /// <summary>The home folder of the tests.</summary>
    private const string Home = "/home/a";

    /// <summary>The Windows folder of application data.</summary>
    private const string AppData = "AppData";

    /// <summary>Verifies the system's usual folders without any variable set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task For_WithoutVariables_IsTheUsualPlace()
    {
        var folders = WindowsFolders.For(Id, static _ => null, Home);

        await Assert.That(folders).IsEqualTo(new(Path.Combine(Home, AppData, "Roaming", Id), Path.Combine(Home, AppData, "Local", Id)));
    }

    /// <summary>Verifies an empty variable is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task For_AnEmptyVariable_IsIgnored()
    {
        var folders = WindowsFolders.For(Id, static _ => string.Empty, Home);

        await Assert.That(folders.State).IsEqualTo(Path.Combine(Home, AppData, "Local", Id));
    }

    /// <summary>Verifies the media platform an app builds over Windows's own factories asks them for each decoder and sound output.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateMedia_OverTheSystemsFactories_AsksThem()
    {
        var decoders = 0;
        var outputs = 0;
        var platform = PlatformHost.CreateMedia(
            _ =>
            {
                decoders++;
                return null;
            },
            () =>
            {
                outputs++;
                return null;
            });

        var output = platform.CreateAudioOutput();
        var decoder = platform.CreateHardwareDecoder(new(0, MediaTrackKind.Video, MediaCodec.H264, 0, 0, 0, 1, 1, default), out var reason);

        using (Assert.Multiple())
        {
            await Assert.That(output).IsNull();
            await Assert.That(decoder).IsNull();
            await Assert.That(reason).IsNotEmpty();
            await Assert.That(outputs).IsEqualTo(1);
            await Assert.That(decoders).IsEqualTo(1);
        }
    }

    /// <summary>Verifies the host's folders are the app's own, its names compare as the system's do and it makes media.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlatformHost_GivesTheSystemsParts()
    {
        using (Assert.Multiple())
        {
            await Assert.That(PlatformHost.FoldersFor(Id).Settings).EndsWith(Id);
            await Assert.That(PlatformHost.PathComparison).IsEqualTo(StringComparison.OrdinalIgnoreCase);
            await Assert.That(PlatformHost.CreateMedia()).IsNotNull();
            await Assert.That(PlatformHost.PrepareAsync(CancellationToken.None).IsCompletedSuccessfully).IsTrue();
            await Assert.That(PlatformHost.PrepareAsync(new(canceled: true)).IsCanceled).IsTrue();
        }
    }
}
