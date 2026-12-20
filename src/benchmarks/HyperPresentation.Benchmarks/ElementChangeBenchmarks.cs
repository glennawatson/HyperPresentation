// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures a control reporting that a property changed: with nothing following it, as most controls are, and with an observable of the property.</summary>
public class ElementChangeBenchmarks
{
    /// <summary>A slider nothing follows.</summary>
    private readonly Slider _unfollowed = new();

    /// <summary>A slider whose value is followed.</summary>
    private readonly Slider _followed = new();

    /// <summary>What follows it.</summary>
    private IDisposable? _link;

    /// <summary>The last value heard.</summary>
    private double _heard;

    /// <summary>Follows the value.</summary>
    [GlobalSetup]
    public void Setup() => _link = _followed.WhenValueChanged.SubscribeSafe(value => _heard = value);

    /// <summary>Stops following it.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _link?.Dispose();
        _followed.Dispose();
        _unfollowed.Dispose();
    }

    /// <summary>Changes the value of a slider nothing follows.</summary>
    /// <returns>The value.</returns>
    [Benchmark]
    public double ChangeUnfollowed() => _unfollowed.Value = 1 - _unfollowed.Value;

    /// <summary>Changes the value of a slider that is followed.</summary>
    /// <returns>The value heard.</returns>
    [Benchmark]
    public double ChangeFollowed()
    {
        _followed.Value = 1 - _followed.Value;
        return _heard;
    }

    /// <summary>Starts and stops following a value.</summary>
    [Benchmark]
    public void FollowAndStop() => _unfollowed.WhenValueChanged.SubscribeSafe(value => _heard = value).Dispose();
}
