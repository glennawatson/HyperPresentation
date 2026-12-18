// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>What a window's replacement backend is made from.</summary>
/// <param name="Window">The native window handle.</param>
/// <param name="Preference">What to ask for, so that the lost kind is tried first.</param>
/// <param name="Owner">The window, which shows the CPU backend's frames.</param>
[DebuggerDisplay("Win32BackendRestart: {Preference}")]
[SupportedOSPlatform("windows")]
internal sealed record Win32BackendRestart(long Window, RenderBackendPreference Preference, Win32Window Owner);
