// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One change a fuzz test makes to a bound collection.</summary>
/// <param name="Kind">The change.</param>
/// <param name="First">The first place it uses, wrapped to the collection.</param>
/// <param name="Second">The second place it uses, wrapped to the collection.</param>
public sealed record CollectionStep(CollectionChange Kind, int First, int Second);
