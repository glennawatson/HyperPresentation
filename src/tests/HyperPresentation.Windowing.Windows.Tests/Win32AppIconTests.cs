// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Icons;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Loads the icon the build put in the tests' executable with Windows' own loader.</summary>
public sealed class Win32AppIconTests
{
    /// <summary>The resource id the compiler gives an application's icon.</summary>
    private const nint ApplicationResource = 32_512;

    /// <summary>The IMAGE_ICON type.</summary>
    private const uint IconImage = 1;

    /// <summary>The LR_SHARED flag.</summary>
    private const uint Shared = 0x8000;

    /// <summary>The GCLP_HICON index.</summary>
    private const int LargeClassIcon = -14;

    /// <summary>The GCLP_HICONSM index.</summary>
    private const int SmallClassIcon = -34;

    /// <summary>Verifies that LoadImageW takes the executable's icon at every size written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExecutableIcon_LoadsAtEverySize()
    {
        var module = Module();

        foreach (var size in IcoFile.Sizes())
        {
            await Assert.That(NativeMethods.LoadImage(module, ApplicationResource, IconImage, size, size, Shared)).IsNotEqualTo((nint)0);
        }
    }

    /// <summary>Verifies that a window's class carries the executable's large and small icons.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_HasTheExecutablesIcons()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.WindowHandle;
        var large = NativeMethods.GetClassLongPtr(handle, LargeClassIcon);
        var small = NativeMethods.GetClassLongPtr(handle, SmallClassIcon);

        await Assert.That(large).IsNotEqualTo((nint)0);
        await Assert.That(large).IsEqualTo(Win32AppIcon.Load(Module(), Win32AppIcon.Large));
        await Assert.That(small).IsEqualTo(Win32AppIcon.Load(Module(), Win32AppIcon.Small));
    }

    /// <summary>Gets the handle of the tests' executable.</summary>
    /// <returns>The module.</returns>
    private static nint Module()
    {
        using var process = Process.GetCurrentProcess();
        return process.MainModule!.BaseAddress;
    }
}
