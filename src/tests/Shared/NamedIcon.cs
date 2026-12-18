// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>A baked icon with the name a screen gives it.</summary>
/// <param name="Name">The name.</param>
/// <param name="Bytes">The baked bytes.</param>
internal sealed record NamedIcon(string Name, byte[] Bytes);
