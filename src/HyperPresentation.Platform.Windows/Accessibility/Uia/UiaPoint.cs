// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>A point as UI Automation passes it, in screen pixels.</summary>
/// <param name="X">Pixels from the left of the screen.</param>
/// <param name="Y">Pixels from the top of the screen.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("UiaPoint: {X}, {Y}")]
[SupportedOSPlatform("windows")]
public readonly record struct UiaPoint(double X, double Y);
