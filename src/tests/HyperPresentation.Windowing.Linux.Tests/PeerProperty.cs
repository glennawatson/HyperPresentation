// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>A window property read by the test's second X connection.</summary>
/// <param name="Format">The bits in each element: 8, 16 or 32.</param>
/// <param name="Bytes">The elements as bytes.</param>
internal sealed record PeerProperty(int Format, byte[] Bytes);
