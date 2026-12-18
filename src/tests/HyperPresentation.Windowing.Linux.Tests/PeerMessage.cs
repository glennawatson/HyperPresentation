// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>A client message of five 32-bit values, sent to a window by the test's second X connection.</summary>
/// <param name="Type">The name of the message type atom.</param>
/// <param name="First">The first value.</param>
/// <param name="Second">The second value.</param>
/// <param name="Third">The third value.</param>
/// <param name="Fourth">The fourth value.</param>
/// <param name="Fifth">The fifth value.</param>
internal readonly record struct PeerMessage(string Type, long First, long Second, long Third, long Fourth, long Fifth);
