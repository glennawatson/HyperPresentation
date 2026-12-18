// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>A request the fake Wayland compositor took from the window.</summary>
/// <param name="Name">The interface and the request, such as <c>xdg_toplevel.set_title</c>.</param>
/// <param name="Text">The string argument of the request, or <see langword="null"/> when it has none.</param>
/// <param name="Values">The numeric arguments in order.</param>
internal sealed record WaylandRequest(string Name, string? Text, uint[] Values);
