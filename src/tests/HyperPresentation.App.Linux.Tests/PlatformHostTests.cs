// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform;
using HyperPresentation.Platform.Linux;

namespace HyperPresentation.App.Linux.Tests;

/// <summary>Checks what the platform project gives an app. Opening a window needs a desktop, so the window tests cover it.</summary>
public sealed class PlatformHostTests
{
    /// <summary>The app's id.</summary>
    private const string Id = "org.example.app";

    /// <summary>The home folder of the tests.</summary>
    private const string Home = "/home/a";

    /// <summary>Verifies the system's usual folders without any variable set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task For_WithoutVariables_IsTheUsualPlace()
    {
        var folders = LinuxFolders.For(Id, static _ => null, Home);

        await Assert.That(folders).IsEqualTo(new(Path.Combine(Home, ".config", Id), Path.Combine(Home, ".local", "state", Id)));
    }

    /// <summary>Verifies a variable that holds a full path is used and one that does not is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task For_WithVariables_TakesFullPathsAlone()
    {
        var set = Path.GetFullPath("set");
        var full = LinuxFolders.For(Id, _ => set, Home);
        var relative = LinuxFolders.For(Id, static _ => "relative", Home);

        await Assert.That(full.State).IsEqualTo(Path.Combine(set, Id));
        await Assert.That(relative.Settings).IsEqualTo(Path.Combine(Home, ".config", Id));
    }

    /// <summary>Verifies the host's folders are the app's own, its names compare as the system's do and it makes media.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlatformHost_GivesTheSystemsParts()
    {
        using (Assert.Multiple())
        {
            await Assert.That(PlatformHost.FoldersFor(Id).Settings).EndsWith(Id);
            await Assert.That(PlatformHost.PathComparison).IsEqualTo(StringComparison.Ordinal);
            await Assert.That(PlatformHost.CreateMedia()).IsNotNull();
            await Assert.That(PlatformHost.PrepareAsync(CancellationToken.None).IsCompletedSuccessfully).IsTrue();
            await Assert.That(PlatformHost.PrepareAsync(new(canceled: true)).IsCanceled).IsTrue();
        }
    }
}
