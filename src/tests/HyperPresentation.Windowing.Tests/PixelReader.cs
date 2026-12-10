// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>Reads a backend's last frame back as BGRA bytes.</summary>
/// <param name="destination">Where the pixels go.</param>
internal delegate void PixelReader(Span<byte> destination);
