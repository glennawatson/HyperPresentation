// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Generator;

/// <summary>A generator a test class supplies for one type.</summary>
/// <param name="Expression">The generator, as a fully qualified member access.</param>
/// <param name="Scoped">Whether it gives makers that take the call's scope rather than values.</param>
internal readonly record struct Supply(string Expression, bool Scoped);
