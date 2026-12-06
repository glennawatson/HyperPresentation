// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A multi-line field in a driven window.</summary>
/// <param name="Area">The field.</param>
/// <param name="Driver">The driver of its window, which the test disposes.</param>
[DebuggerDisplay("AreaWindow")]
internal sealed record AreaWindow(TextField Area, ElementDriver Driver);
