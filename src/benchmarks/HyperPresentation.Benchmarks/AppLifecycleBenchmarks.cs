// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.App.Lifecycle;
using ReactiveUI.Primitives;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures what an app does with a launch and with a request from the system to end.</summary>
public class AppLifecycleBenchmarks
{
    /// <summary>The folder relative paths are from.</summary>
    private const string Folder = "/home/a";

    /// <summary>The arguments of a launch: an option, two paths, a file link and a link the app claims.</summary>
    private static readonly string[] Arguments = ["--new-window", "one.pdf", "/home/b/two.pdf", "file:///home/c/three.pdf", "hyperpdf:open?page=3"];

    /// <summary>The schemes the app claims.</summary>
    private static readonly string[] Schemes = ["hyperpdf"];

    /// <summary>Takes the system's requests to end.</summary>
    private Termination _termination = null!;

    /// <summary>What has been heard.</summary>
    private int _heard;

    /// <summary>Follows the requests to end.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _termination = new();
        _ = _termination.Requested.SubscribeSafe(_ => _heard++);
    }

    /// <summary>Stops watching for the system's signals.</summary>
    [GlobalCleanup]
    public void Cleanup() => _termination.Dispose();

    /// <summary>A launch's arguments are read for the files and links to open.</summary>
    /// <returns>The activation.</returns>
    [Benchmark]
    public Activation ParseLaunch() => Activation.Parse(Arguments, Schemes, Folder, false);

    /// <summary>The system sends a signal asking the process to end, and the app hears of it.</summary>
    /// <returns>What has been heard.</returns>
    [Benchmark]
    public int RequestToEnd()
    {
        _ = _termination.Ask();
        return _heard;
    }
}
