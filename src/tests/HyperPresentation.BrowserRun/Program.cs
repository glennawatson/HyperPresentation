// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices.JavaScript;
using HyperPresentation.BrowserRun;
using HyperPresentation.Platform;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

var report = new BrowserRunReport { Starting = PageMethods.Progress };

using var module = await JSHost.ImportAsync(PageMethods.Module, "/run.js");

await PlatformHost.PrepareAsync(CancellationToken.None);

await report.RunAsync(BrowserRunChecks.Runtime, RuntimeChecks.RunsOnTheChosenRuntimeWithOneThreadAsync);

await DeviceChecks.RunAllAsync(report, RenderBackendKind.WebGl);

await DeviceChecks.RunAllAsync(report, RenderBackendKind.WebGpu);

await report.RunAsync(BrowserRunChecks.CpuPresents, CpuChecks.PresentsAsync);

await report.RunAsync(BrowserRunChecks.PageServesAppFiles, BakedAppChecks.ServesAppFilesAsync);

await report.RunAsync(BrowserRunChecks.ProgramLoadsBakedIcons, BakedAppChecks.LoadsBakedIconsAsync);

await report.RunAsync(BrowserRunChecks.PageKeepsFiles, StorageChecks.KeepsFilesAsync);

await report.RunAsync(BrowserRunChecks.PageSavesFiles, StorageChecks.SavesFilesAsync);

await report.RunAsync(BrowserRunChecks.PageWorksWithoutNetwork, BakedAppChecks.WorksWithoutNetworkAsync);

await report.RunAsync(BrowserRunChecks.PageFillsOutlines, OutlineChecks.FillsOutlinesAsync);

await MediaChecks.RunAllAsync(report);

await VideoDecodeChecks.RunAllAsync(report);

await WindowChecks.RunAllAsync(report);

await PageMethods.ReportAsync(report.ToString());
