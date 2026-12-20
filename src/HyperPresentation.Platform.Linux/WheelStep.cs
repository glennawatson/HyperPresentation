// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux;

/// <summary>One turn of the wheel, in notches.</summary>
/// <param name="Sideways">The sideways amount, positive to the left.</param>
/// <param name="Upward">The up and down amount, positive upward.</param>
[DebuggerDisplay("WheelStep ({Sideways}, {Upward})")]
public readonly record struct WheelStep(int Sideways, int Upward);
