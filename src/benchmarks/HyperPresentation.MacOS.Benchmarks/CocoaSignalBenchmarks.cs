// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures what a Cocoa window checks on every pump of its events, and reading the preferences again.</summary>
public class CocoaSignalBenchmarks
{
    /// <summary>The monitor.</summary>
    private CocoaSystemMonitor _monitor = null!;

    /// <summary>Makes a monitor of the shared application, on the main thread the benchmarks run on.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var application = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSApplication"u8).AsObject, CocoaSelectors.SharedApplication);
        _monitor = new(application, static () => { });
    }

    /// <summary>Releases the monitor.</summary>
    [GlobalCleanup]
    public void Cleanup() => _monitor.Dispose();

    /// <summary>The check each pump makes, with the appearance unchanged.</summary>
    [Benchmark]
    public void Pump() => _monitor.Follow();

    /// <summary>The preferences are read again after a notification, and are the same.</summary>
    [Benchmark]
    public void UnchangedPreferences() => _monitor.Refresh();
}
