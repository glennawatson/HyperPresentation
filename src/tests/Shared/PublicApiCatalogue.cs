// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;

namespace HyperPresentation.Testing;

/// <summary>What a library offers to fuzz, and what of it <see cref="PublicApiFuzz"/> can call.</summary>
/// <param name="Exported">Every public type.</param>
/// <param name="Helpers">The public static classes.</param>
/// <param name="Values">The public values that can be built from their constructors and hold no resources.</param>
/// <param name="Members">The public static methods of the helpers and the public members of the values.</param>
/// <param name="Fuzzed">The members called with generated arguments.</param>
internal sealed record PublicApiCatalogue(Type[] Exported, Type[] Helpers, Type[] Values, MethodInfo[] Members, MethodInfo[] Fuzzed);
