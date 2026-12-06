// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>A key, button or motion event sent to a window by the test's second X connection.</summary>
/// <param name="Type">The X event type.</param>
/// <param name="X">The pointer's x in the window.</param>
/// <param name="Y">The pointer's y in the window.</param>
/// <param name="State">The modifier and button state bits.</param>
/// <param name="Detail">The key code or button number.</param>
internal readonly record struct PeerInput(int Type, int X, int Y, uint State, uint Detail);
