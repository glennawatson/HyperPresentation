// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Reflection.Emit;
using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using Microsoft.Extensions.Logging.Abstractions;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that the app id the build records reaches a window's app id on Wayland and its class on X11.</summary>
public sealed class ApplicationIdTests
{
    /// <summary>The app id the test project names in its <c>app.ui.json</c>.</summary>
    private const string BuildId = "org.hyperpresentation.LinuxTests";

    /// <summary>The name of the Wayland display variable.</summary>
    private const string WaylandDisplay = "WAYLAND_DISPLAY";

    /// <summary>The name of the X display variable.</summary>
    private const string XDisplay = "DISPLAY";

    /// <summary>The metadata name the build records the id under.</summary>
    private const string MetadataName = "HyperPresentation.AppId";

    /// <summary>The window property that holds an X11 window's class.</summary>
    private const string ClassProperty = "WM_CLASS";

    /// <summary>The longest generated id.</summary>
    private const int LongestId = 40;

    /// <summary>Verifies the build records the project's app id in its program.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadApplicationId_ReadsWhatTheBuildRecorded() =>
        await Assert.That(LinuxPlatform.ReadApplicationId(typeof(ApplicationIdTests).Assembly)).IsEqualTo(BuildId);

    /// <summary>Verifies an assembly the build recorded no id in goes by its own name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadApplicationId_WithoutARecord_IsTheAssemblyName() =>
        await Assert.That(LinuxPlatform.ReadApplicationId(typeof(LinuxPlatform).Assembly)).IsEqualTo("HyperPresentation.Platform.Linux");

    /// <summary>Verifies a program with no managed entry point goes by its program name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadApplicationId_WithoutAnAssembly_IsTheProgramName() =>
        await Assert.That(LinuxPlatform.ReadApplicationId(null)).IsEqualTo(AppDomain.CurrentDomain.FriendlyName);

    /// <summary>Fuzzes the record: any id recorded in an assembly is read back.</summary>
    [Test]
    [Category("Fuzz")]
    public void ReadApplicationId_AnyRecordedId_IsReadBack() =>
        Gen.String[1, LongestId].Sample(
            static id =>
            {
                var assembly = AssemblyBuilder.DefineDynamicAssembly(new("recorded"), AssemblyBuilderAccess.RunAndCollect);
                var constructor = typeof(AssemblyMetadataAttribute).GetConstructor([typeof(string), typeof(string)])!;
                assembly.SetCustomAttribute(new(constructor, [MetadataName, id]));
                return LinuxPlatform.ReadApplicationId(assembly) == id;
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Verifies a window opened without naming the app takes the build's id as its Wayland app id.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_OnWayland_SendsTheBuildsId()
    {
        using var compositor = new FakeWaylandCompositor(new());
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);

        // The tests' entry program is this assembly, as an app's is its own.
        var expected = LinuxPlatform.ReadApplicationId(System.Reflection.Assembly.GetEntryAssembly());
        using var opened = LinuxPlatform.Open(RenderBackendPreference.Cpu);
        opened.Window.PumpEvents(0);

        await Assert.That(expected).IsEqualTo(BuildId);
        await Assert.That(compositor.Last("xdg_toplevel.set_app_id")?.Text).IsEqualTo(BuildId);
    }

    /// <summary>Verifies a window opened without naming the app takes the build's id as its X11 class.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_OnX11_NamesTheClassAfterTheBuildsId()
    {
        using var harness = await X11WindowHarness.StartAsync();
        using var wayland = new EnvironmentVariableScope(WaylandDisplay, null);
        using var x11 = new EnvironmentVariableScope(XDisplay, harness.Name);

        using var opened = LinuxPlatform.Open(RenderBackendPreference.Cpu);

        await Assert.That(harness.Peer.ReadText((nint)opened.Window.NativeHandle, ClassProperty)).IsEqualTo($"{BuildId}\0{BuildId}\0");
    }

    /// <summary>Verifies an id the app passes itself names the X11 class.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_OnX11_NamesTheClassAfterAPassedId()
    {
        const string Passed = "org.hyperpresentation.Passed";
        using var harness = await X11WindowHarness.StartAsync();
        using var x11 = new EnvironmentVariableScope(XDisplay, harness.Name);

        using var opened = LinuxPlatform.Open(Passed, RenderBackendPreference.Cpu, NullLogger.Instance, LinuxWindowSystem.X11);

        await Assert.That(harness.Peer.ReadText((nint)opened.Window.NativeHandle, ClassProperty)).IsEqualTo($"{Passed}\0{Passed}\0");
    }

    /// <summary>Verifies a window made directly takes the build's id as its class.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task X11Window_NamesTheClassAfterTheBuildsId()
    {
        using var harness = await X11WindowHarness.StartAsync();

        await Assert.That(harness.Peer.ReadText((nint)harness.Window.NativeHandle, ClassProperty)).IsEqualTo($"{BuildId}\0{BuildId}\0");
    }

    /// <summary>Fuzzes the class: the X server holds both names of any id.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task X11WindowClass_AnyId_IsHeldTwice()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var window = (nint)harness.Window.NativeHandle;
        var display = harness.Window.Session.Display;

        Gen.Char["abcxyzABC019.-_"].Array[1, LongestId].Sample(
            characters =>
            {
                var id = new string(characters);
                X11WindowClass.Apply(display, window, id);

                // The request waits in this connection's buffer until the server is asked to answer, and the peer reads on another.
                _ = LinuxNative.XSync(display, 0);
                return harness.Peer.ReadText(window, ClassProperty) == $"{id}\0{id}\0";
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }
}
