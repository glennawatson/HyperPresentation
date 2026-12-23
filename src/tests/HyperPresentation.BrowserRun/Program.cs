// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices.JavaScript;
using HyperPresentation.BrowserRun;
using HyperPresentation.Platform;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

var report = new BrowserRunReport();

using var module = await JSHost.ImportAsync(PageMethods.Module, "/run.js");

await PlatformHost.PrepareAsync(CancellationToken.None);

await report.RunAsync(BrowserRunChecks.Runtime, RuntimeChecks.RunsOnOneCoreClrThreadAsync);

await DeviceChecks.RunAllAsync(report, RenderBackendKind.WebGl);

await DeviceChecks.RunAllAsync(report, RenderBackendKind.WebGpu);

await report.RunAsync(BrowserRunChecks.CpuPresents, CpuChecks.PresentsAsync);

await WindowChecks.RunAllAsync(report);

await PageMethods.ReportAsync(report.ToString());
