// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;

namespace HyperPresentation.Testing;

/// <summary>
/// Checks that every public type of a library that only works against a native window system, GPU or screen reader service has a
/// written reason it is not fuzzed, and that no reason is left over from a type since removed.
/// </summary>
internal static class NativeApiLedger
{
    /// <summary>Lists the public types with code that have no reason given.</summary>
    /// <param name="library">The library.</param>
    /// <param name="reasons">The reason each type is not fuzzed, naming the tests that drive it instead.</param>
    /// <returns>The types left, by full name.</returns>
    internal static string[] Unlisted(Assembly library, IReadOnlyDictionary<Type, string> reasons)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(reasons);
        return [.. library.GetExportedTypes()
            .Where(type => !type.Name.StartsWith('<') && !type.IsEnum && !type.IsInterface && !type.IsSubclassOf(typeof(Delegate))
                && !type.IsSubclassOf(typeof(Attribute)) && !reasons.ContainsKey(type))
            .Select(static type => type.FullName!)
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>Lists the reasons given for types the library no longer exports.</summary>
    /// <param name="library">The library.</param>
    /// <param name="reasons">The reason each type is not fuzzed.</param>
    /// <returns>The stale types, by full name.</returns>
    internal static string[] Stale(Assembly library, IReadOnlyDictionary<Type, string> reasons)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(reasons);
        var exported = library.GetExportedTypes();
        return [.. reasons.Keys.Where(type => !exported.Contains(type)).Select(static type => type.FullName!)];
    }
}
