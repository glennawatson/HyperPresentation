// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>One thing that happens to a dmabuf pool.</summary>
/// <param name="Kind">What happens.</param>
/// <param name="Pick">Chooses the details.</param>
internal sealed record PoolAct(PoolStep Kind, int Pick);
