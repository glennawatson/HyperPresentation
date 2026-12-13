// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One edge sweep: the kind of element swept, and whether its window publishes to screen readers.</summary>
/// <param name="Kind">The element kind's name.</param>
/// <param name="Bridge">Whether the window publishes the tree to screen readers.</param>
public sealed record ElementSweep(string Kind, bool Bridge);
