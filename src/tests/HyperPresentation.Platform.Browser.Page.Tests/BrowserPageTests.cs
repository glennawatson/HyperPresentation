// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>
/// Checks the browser platform layer inside a real page, in headless Chromium and Firefox: the runtime, the WebGL 2 device, the CPU
/// frame on a 2D canvas, and a window given a person's presses and keys. A fuzz test is not feasible here, because each run starts
/// a browser; the logic behind the page is fuzzed in the <c>Platform.Browser.Tests</c> project.
/// </summary>
/// <param name="runs">The runs of the page, shared by the session.</param>
[ClassDataSource<PageRuns>(Shared = SharedType.PerTestSession)]
public sealed class BrowserPageTests(PageRuns runs)
{
    /// <summary>
    /// Verifies that one check the page ran in one browser passed. A browser that is not installed skips its checks, with the names
    /// looked for, and a browser with no WebGPU skips the WebGPU checks, with what the page said it lacks.
    /// </summary>
    /// <param name="browser">The browser the page is opened in.</param>
    /// <param name="check">The name of the check the page ran.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MatrixDataSource]
    public async Task Page_Check_Passes(
        [Matrix(PageBrowser.Chromium, PageBrowser.Firefox, PageBrowser.ChromiumWindow)] PageBrowser browser,
        [Matrix(
            BrowserRunChecks.Runtime,
            BrowserRunChecks.DeviceDraws,
            BrowserRunChecks.DeviceClips,
            BrowserRunChecks.DeviceFades,
            BrowserRunChecks.DeviceRetires,
            BrowserRunChecks.WebGpuDraws,
            BrowserRunChecks.WebGpuClips,
            BrowserRunChecks.WebGpuFades,
            BrowserRunChecks.WebGpuRetires,
            BrowserRunChecks.WindowDrawsOnWebGpu,
            BrowserRunChecks.CpuPresents,
            BrowserRunChecks.PageServesAppFiles,
            BrowserRunChecks.ProgramLoadsBakedIcons,
            BrowserRunChecks.PageKeepsFiles,
            BrowserRunChecks.PageSavesFiles,
            BrowserRunChecks.PageWorksWithoutNetwork,
            BrowserRunChecks.PageFillsOutlines,
            BrowserRunChecks.PagePlaysVideo,
            BrowserRunChecks.PageWaitsForSound,
            BrowserRunChecks.PagePlaysSoundInTime,
            BrowserRunChecks.PageSchedulesSound,
            BrowserRunChecks.PageDecodesVideoWithBrowser,
            BrowserRunChecks.WindowDraws,
            BrowserRunChecks.WindowClicks,
            BrowserRunChecks.WindowMirrorsAria,
            BrowserRunChecks.WindowComposesText,
            BrowserRunChecks.WindowWarnsBeforeLeaving,
            BrowserRunChecks.WindowTakesDroppedFiles,
            BrowserRunChecks.WindowFollowsAddress,
            BrowserRunChecks.WindowRecoversWebGl,
            BrowserRunChecks.WindowKeys,
            BrowserRunChecks.WindowScrollsAndPastes,
            BrowserRunChecks.WindowReadsTwoFingers,
            BrowserRunChecks.RealPressClicks,
            BrowserRunChecks.RealKeyTypes,
            BrowserRunChecks.RealInputMethodComposes,
            BrowserRunChecks.RealFingersZoom,
            BrowserRunChecks.RealPressOpensFileChooser,
            BrowserRunChecks.ScreenReaderTreeNamesButton,
            BrowserRunChecks.WindowDrawsOnCpu,
            BrowserRunChecks.WindowCloses)] string check)
    {
        var run = await runs.ReportOfAsync(browser);
        Skip.When(run.Report is null, run.Missing ?? string.Empty);
        var lacking = BrowserRunReport.MissingOf(run.Report!, check);
        Skip.When(lacking is not null, $"{browser}: {lacking}");

        await Assert.That(BrowserRunReport.FailureOf(run.Report!, check)).IsEqualTo(string.Empty);
    }
}
