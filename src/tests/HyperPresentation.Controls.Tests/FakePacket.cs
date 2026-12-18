// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Tests;

/// <summary>One packet of a <see cref="FakeMediaContainer"/>.</summary>
/// <param name="Track">The track the packet belongs to.</param>
/// <param name="Time">When its content starts, in seconds.</param>
/// <param name="Duration">How long it lasts, in seconds.</param>
/// <param name="Data">Its bytes.</param>
[DebuggerDisplay("FakePacket: track {Track} at {Time} s")]
internal sealed record FakePacket(int Track, double Time, double Duration, byte[] Data);
