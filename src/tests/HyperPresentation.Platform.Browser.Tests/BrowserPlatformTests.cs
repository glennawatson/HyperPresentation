// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks how a browser window is opened: the backend chosen, the fall back logged, the folders an app gets and the bridge to assistive technology.</summary>
public sealed class BrowserPlatformTests
{
    /// <summary>The app's id.</summary>
    private const string App = "com.example.reader";

    /// <summary>The home folder given.</summary>
    private const string Home = "/home/web_user";

    /// <summary>The id of the event logged when the window falls back to the CPU.</summary>
    private const int FellBackEvent = 7401;

    /// <summary>Verifies that the GPU is chosen when the canvas has one, the CPU when asked for, and the CPU as a fall back when it has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Backends_ChooseTheGpuThenTheCpu()
    {
        var gpu = BrowserBackends.Choose(new FakeCanvas { Device = new() }, RenderBackendPreference.Gpu);
        var asked = BrowserBackends.Choose(new FakeCanvas { Device = new() }, RenderBackendPreference.Cpu);
        var fell = BrowserBackends.Choose(new FakeCanvas(), RenderBackendPreference.WebGl);
        using var first = gpu.Backend;
        using var second = asked.Backend;
        using var third = fell.Backend;

        await Assert.That(gpu.Backend).IsTypeOf<WebQuadBackend>();
        await Assert.That(asked.Backend).IsTypeOf<CpuRenderBackend>();
        await Assert.That(fell.Backend).IsTypeOf<CpuRenderBackend>();
        await Assert.That(gpu.FellBack || asked.FellBack).IsFalse();
        await Assert.That(fell.FellBack).IsTrue();
        await Assert.That(static () => BrowserBackends.Choose(null!, RenderBackendPreference.Gpu)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that WebGPU draws a canvas only when asked for by name, and that a browser without it falls back to WebGL 2.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Backends_ChooseWebGpuOnlyWhenAsked()
    {
        var both = new FakeCanvas { Device = new(), ModernDevice = new() { Kind = RenderBackendKind.WebGpu } };
        var asked = BrowserBackends.Choose(both, RenderBackendPreference.WebGpu);
        var unasked = BrowserBackends.Choose(both, RenderBackendPreference.Gpu);
        var without = BrowserBackends.Choose(new FakeCanvas { Device = new() }, RenderBackendPreference.WebGpu);
        using var first = asked.Backend;
        using var second = unasked.Backend;
        using var third = without.Backend;

        await Assert.That(asked.Backend.Kind).IsEqualTo(RenderBackendKind.WebGpu);
        await Assert.That(unasked.Backend.Kind).IsEqualTo(RenderBackendKind.WebGl);
        await Assert.That(without.Backend.Kind).IsEqualTo(RenderBackendKind.WebGl);
        await Assert.That(asked.FellBack || unasked.FellBack || without.FellBack).IsFalse();
    }

    /// <summary>Verifies that opening a window on a canvas gives the window and its bridge, and logs nothing when the GPU draws it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_GivesTheWindowAndItsBridge()
    {
        var logger = new RecordingLogger();
        var canvas = new FakeCanvas { Device = new() };
        var opened = BrowserPlatform.Open(canvas, RenderBackendPreference.WebGl, logger);
        using var window = opened.Window;
        using var bridge = opened.Accessibility;

        await Assert.That(window).IsTypeOf<BrowserWindow>();
        await Assert.That(window.Backend).IsTypeOf<WebQuadBackend>();
        await Assert.That(window.Accessibility).IsSameReferenceAs(bridge);
        await Assert.That(logger.Entries).IsEmpty();
    }

    /// <summary>Verifies that a window that falls back to the CPU says so once, as a warning.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_LogsTheFallBack()
    {
        var logger = new RecordingLogger();
        var opened = BrowserPlatform.Open(new FakeCanvas(), RenderBackendPreference.Gpu, logger);
        using var window = opened.Window;
        using var bridge = opened.Accessibility;
        var entries = logger.Entries;

        await Assert.That(window.Backend).IsTypeOf<CpuRenderBackend>();
        await Assert.That(entries.Length).IsEqualTo(1);
        await Assert.That(entries[0].Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(entries[0].EventId).IsEqualTo(FellBackEvent);
    }

    /// <summary>Verifies that a canvas that fails while the window opens is let go, and that a missing canvas or logger is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_LetsGoOfACanvasThatFails()
    {
        var canvas = new FakeCanvas { FailsToListen = true };

        await Assert.That(() => BrowserPlatform.Open(canvas, RenderBackendPreference.Cpu, NullLogger.Instance)).Throws<InvalidOperationException>();
        await Assert.That(canvas.IsDisposed).IsTrue();
        await Assert.That(canvas.Aria.IsDisposed).IsTrue();
        await Assert.That(static () => BrowserPlatform.Open((IBrowserCanvas)null!, RenderBackendPreference.Cpu, NullLogger.Instance)).Throws<ArgumentNullException>();
        await Assert.That(static () => BrowserPlatform.Open(new FakeCanvas(), RenderBackendPreference.Cpu, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that an app's folders sit under the home folder by its id, and that an id that is no folder name is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Folders_SitUnderHomeByTheAppsId()
    {
        var folders = BrowserFolders.For(App, Home);
        var hosted = PlatformHost.FoldersFor(App);

        await Assert.That(folders.Settings).IsEqualTo(Path.Combine(Home, ".config", App));
        await Assert.That(folders.State).IsEqualTo(Path.Combine(Home, ".local", "state", App));
        await Assert.That(hosted.Settings).EndsWith(Path.Combine(".config", App));
        await Assert.That(static () => BrowserFolders.For("../escape", Home)).Throws<ArgumentException>();
        await Assert.That(static () => BrowserFolders.For(App, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the host compares paths by ordinal and gives the managed media platform.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Host_GivesWhatAHeadNeeds()
    {
        await Assert.That(PlatformHost.PathComparison).IsEqualTo(StringComparison.Ordinal);
        await Assert.That(PlatformHost.CreateMedia()).IsNotNull();
    }
}
