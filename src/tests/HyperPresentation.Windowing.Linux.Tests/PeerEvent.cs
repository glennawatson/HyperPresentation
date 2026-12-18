// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>An event the test's second X connection received.</summary>
/// <param name="Type">The X event type.</param>
/// <param name="MessageType">The atom of a client message, or 0 for any other event.</param>
/// <param name="Flags">The second value of a client message, or 0.</param>
/// <param name="Action">The fifth value of a client message, or 0.</param>
/// <param name="Property">The property of a selection notify event, or 0.</param>
/// <param name="First">The first value of a client message, or 0.</param>
internal readonly record struct PeerEvent(int Type, long MessageType, long Flags, long Action, long Property, long First);
