// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;

namespace HyperPresentation.App.Tests;

/// <summary>Why each public type of the app library is left to tests that open real windows.</summary>
[NativeApiLedger(typeof(UiApp))]
[FuzzedElsewhere(typeof(UiApp), $"{OpensWindow}; UiAppFuzzTests covers refusals, attaching and running over a window in memory, and UiAppWaylandTests opens real ones on a fake compositor.")]
[FuzzedElsewhere(typeof(PlatformWindows), $"{OpensWindow}; UiAppFuzzTests checks macOS is refused on a plain target, and UiAppWaylandTests opens the Linux windows through it.")]
internal static partial class AppLedger
{
    /// <summary>Why a type that opens a native window is not fuzzed.</summary>
    private const string OpensWindow = "Opens a native window for an element tree";
}
