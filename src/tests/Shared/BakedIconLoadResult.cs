// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Testing;

/// <summary>What drawing baked icons through a backend found.</summary>
/// <param name="SizesDrawn">The number of baked sizes drawn and read back.</param>
/// <param name="Wrong">The sizes that were not drawn exactly as baked.</param>
[DebuggerDisplay("BakedIconLoadResult: {SizesDrawn} sizes, {Wrong.Count} wrong")]
internal sealed record BakedIconLoadResult(int SizesDrawn, IReadOnlyList<string> Wrong);
