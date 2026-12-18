// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Tests;

/// <summary>A generated flow of blocks and a share of its height to look up.</summary>
/// <param name="Count">The number of blocks.</param>
/// <param name="Share">The share of the flow's height, from 0 to 1.</param>
[DebuggerDisplay("BlockFlowSample: {Count} blocks at {Share}")]
internal readonly record struct BlockFlowSample(int Count, double Share);
