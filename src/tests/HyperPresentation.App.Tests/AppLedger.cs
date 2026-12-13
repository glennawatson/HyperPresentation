// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;

namespace HyperPresentation.App.Tests;

/// <summary>Why each public type of the app library is left to tests that open real windows.</summary>
[NativeApiLedger(typeof(UiApp))]
[FuzzedElsewhere(typeof(UiApp), $"{OpensWindow}; UiAppTests opens one on Windows runners and checks an empty id is refused and a tree runs.")]
[FuzzedElsewhere(typeof(PlatformWindows), $"{OpensWindow}; UiAppTests checks macOS is refused on a plain target, and UiApp opens the other platforms' windows through it.")]
internal static partial class AppLedger
{
    /// <summary>Why a type that opens a native window is not fuzzed.</summary>
    private const string OpensWindow = "Opens a native window for an element tree";
}
