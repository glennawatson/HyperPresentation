// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>The names of the checks that run inside a browser page, which the page's program writes and the tests look up.</summary>
internal static class BrowserRunChecks
{
    /// <summary>The program runs on the runtime it was built for, with one thread, and render loops take turns.</summary>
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

    /// <summary>An app that keeps its window open has the browser ask its person whether to leave the page.</summary>
    internal const string WindowWarnsBeforeLeaving = "window warns before leaving";

    /// <summary>A file dropped on the canvas reaches the app as a file it can open, with where it landed.</summary>
    internal const string WindowTakesDroppedFiles = "window takes dropped files";

    /// <summary>The window follows the page's address: a link's place, the app's own moves, and the browser's Back.</summary>
    internal const string WindowFollowsAddress = "window follows address";

    /// <summary>A window whose WebGL context the browser took away and gave back draws again on a new device.</summary>
    internal const string WindowRecoversWebGl = "window recovers webgl";

    /// <summary>A key reaches the window as a key and as a typed character.</summary>
    internal const string WindowKeys = "window keys";

    /// <summary>The page is served the web app manifest and the icons the build baked from the app's description.</summary>
    internal const string PageServesAppFiles = "page serves app files";

    /// <summary>The program reads the layout icons the build baked into it.</summary>
    internal const string ProgramLoadsBakedIcons = "program loads baked icons";

    /// <summary>A file the program writes is kept by the browser and is there when its storage is opened again.</summary>
    internal const string PageKeepsFiles = "page keeps files";

    /// <summary>A file the program saves is handed to the person as a download, as it was written.</summary>
    internal const string PageSavesFiles = "page saves files";

    /// <summary>The worker the build writes gives a file the page loaded back when the network is down.</summary>
    internal const string PageWorksWithoutNetwork = "page works without network";

    /// <summary>The page fills glyph outlines as the program's own fill does, and a label drawn with it has the same ink.</summary>
    internal const string PageFillsOutlines = "page fills outlines";

    /// <summary>The media session plays a video in the page with the managed decoders and shows its pictures.</summary>
    internal const string PagePlaysVideo = "page plays video";

    /// <summary>A change of state while the sound device is still suspended does not release the first write.</summary>
    internal const string PageWaitsForSound = "page waits for sound";

    /// <summary>The media session plays a sound file in the page in the time the sound is long.</summary>
    internal const string PagePlaysSoundInTime = "page plays sound in time";

    /// <summary>Every frame of the sound is scheduled on the browser's sound, never far ahead of what is heard.</summary>
    internal const string PageSchedulesSound = "page schedules sound";

    /// <summary>A video the browser encodes is decoded by the browser's own decoder, and every picture comes back in its colour.</summary>
    internal const string PageDecodesVideoWithBrowser = "page decodes video with the browser";

    /// <summary>A press the browser makes as a person's clicks the button.</summary>
    internal const string RealPressClicks = "real press clicks";

    /// <summary>A key the browser makes as a person's arrives as a key and as text.</summary>
    internal const string RealKeyTypes = "real key types";

    /// <summary>Text built and settled by the browser's input method reaches the window.</summary>
    internal const string RealInputMethodComposes = "real input method composes";

    /// <summary>Fingers the browser makes as a person's zoom the window.</summary>
    internal const string RealFingersZoom = "real fingers zoom";

    /// <summary>A press the browser makes as a person's opens the file chooser, and the chosen file reaches the window.</summary>
    internal const string RealPressOpensFileChooser = "real press opens file chooser";

    /// <summary>The tree the browser gives a screen reader names the button.</summary>
    internal const string ScreenReaderTreeNamesButton = "screen reader tree names button";

    /// <summary>Two fingers scroll and zoom the window, and are not a press.</summary>
    internal const string WindowReadsTwoFingers = "window reads two fingers";

    /// <summary>A turn of the wheel and a paste reach the window.</summary>
    internal const string WindowScrollsAndPastes = "window scrolls and pastes";

    /// <summary>A window on the CPU backend draws its tree.</summary>
    internal const string WindowDrawsOnCpu = "window draws on cpu";

    /// <summary>Cancelling the run closes the window and completes the task.</summary>
    internal const string WindowCloses = "window closes";
}
