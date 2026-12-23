// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>The names of the checks that run inside a browser page, which the page's program writes and the tests look up.</summary>
internal static class BrowserRunChecks
{
    /// <summary>The program runs on CoreCLR with one thread, and render loops take turns.</summary>
    internal const string Runtime = "runtime";

    /// <summary>The WebGL 2 device clears, fills and draws a tile, and the frame reads back.</summary>
    internal const string DeviceDraws = "device draws";

    /// <summary>The WebGL 2 device keeps drawing inside a clip.</summary>
    internal const string DeviceClips = "device clips";

    /// <summary>The WebGL 2 device fades a layer as one.</summary>
    internal const string DeviceFades = "device fades";

    /// <summary>The WebGL 2 device releases the texture of a disposed tile and draws on.</summary>
    internal const string DeviceRetires = "device retires";

    /// <summary>The WebGPU device clears, fills and draws a tile, and the frame reads back.</summary>
    internal const string WebGpuDraws = "webgpu draws";

    /// <summary>The WebGPU device keeps drawing inside a clip.</summary>
    internal const string WebGpuClips = "webgpu clips";

    /// <summary>The WebGPU device fades a layer as one.</summary>
    internal const string WebGpuFades = "webgpu fades";

    /// <summary>The WebGPU device releases the texture of a disposed tile and draws on.</summary>
    internal const string WebGpuRetires = "webgpu retires";

    /// <summary>A window that asks for WebGPU draws its tree with it.</summary>
    internal const string WindowDrawsOnWebGpu = "window draws on webgpu";

    /// <summary>A frame the CPU drew reaches a 2D canvas.</summary>
    internal const string CpuPresents = "cpu presents";

    /// <summary>A window draws its tree on the GPU when the page calls it.</summary>
    internal const string WindowDraws = "window draws";

    /// <summary>A press on a button reaches the button.</summary>
    internal const string WindowClicks = "window clicks";

    /// <summary>A screen reader is shown the window's elements as ARIA, and using one there uses the control.</summary>
    internal const string WindowMirrorsAria = "window mirrors aria";

    /// <summary>Text an input method builds and settles in the page's text box reaches the window.</summary>
    internal const string WindowComposesText = "window composes text";

    /// <summary>A window whose WebGL context the browser took away and gave back draws again on a new device.</summary>
    internal const string WindowRecoversWebGl = "window recovers webgl";

    /// <summary>A key reaches the window as a key and as a typed character.</summary>
    internal const string WindowKeys = "window keys";

    /// <summary>A turn of the wheel and a paste reach the window.</summary>
    internal const string WindowScrollsAndPastes = "window scrolls and pastes";

    /// <summary>A window on the CPU backend draws its tree.</summary>
    internal const string WindowDrawsOnCpu = "window draws on cpu";

    /// <summary>Cancelling the run closes the window and completes the task.</summary>
    internal const string WindowCloses = "window closes";
}
