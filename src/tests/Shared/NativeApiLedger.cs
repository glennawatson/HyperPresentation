// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace HyperPresentation.Testing;

/// <summary>
/// Checks that every public type of a library that only works against a native window system, GPU or screen reader service has a
/// written reason it is not fuzzed, and that no reason is left over from a type since removed. The public types are read from the
/// library's metadata, not through reflection, so the check also runs in a macOS test app, whose SDK reports reflection over an
/// assembly's types as unsafe to trim.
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
        HashSet<string> given = [.. reasons.Keys.Select(static type => type.FullName!)];
        return [.. ExportedTypes(library)
            .Where(static type => type.HasCode)
            .Select(static type => type.FullName)
            .Where(name => !given.Contains(name))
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
        HashSet<string> exported = [.. ExportedTypes(library).Select(static type => type.FullName)];
        return [.. reasons.Keys.Select(static type => type.FullName!).Where(name => !exported.Contains(name))];
    }

    /// <summary>Reads the types a library exports from its metadata.</summary>
    /// <param name="library">The library, loaded from a file.</param>
    /// <returns>Each exported type, named as <see cref="Type.FullName"/> names it.</returns>
    private static List<ExportedType> ExportedTypes(Assembly library)
    {
        using var stream = File.OpenRead(library.Location);
        using var file = new PEReader(stream);
        var metadata = file.GetMetadataReader();
        List<ExportedType> types = [];
        foreach (var handle in metadata.TypeDefinitions)
        {
            var type = metadata.GetTypeDefinition(handle);
            if (FullNameIfExported(metadata, type) is { } fullName)
            {
                types.Add(new(fullName, HasCode(metadata, type)));
            }
        }

        return types;
    }

    /// <summary>Gets a type's full name when it and every type around it are public.</summary>
    /// <param name="metadata">The library's metadata.</param>
    /// <param name="type">The type.</param>
    /// <returns>The full name, with <c>+</c> before a nested type's name, or <see langword="null"/> when the type is not exported.</returns>
    private static string? FullNameIfExported(MetadataReader metadata, TypeDefinition type)
    {
        var name = metadata.GetString(type.Name);
        var visibility = type.Attributes & TypeAttributes.VisibilityMask;
        if (visibility == TypeAttributes.Public)
        {
            var space = metadata.GetString(type.Namespace);
            return space.Length == 0 ? name : $"{space}.{name}";
        }

        return visibility == TypeAttributes.NestedPublic && FullNameIfExported(metadata, metadata.GetTypeDefinition(type.GetDeclaringType())) is { } outer
            ? $"{outer}+{name}"
            : null;
    }

    /// <summary>
    /// Tells whether a type has code to drive: it is not made by the compiler or the SDK, an interface, an enum, a delegate or an
    /// attribute. The .NET 10 macOS SDK adds a public <c>ObjCRuntime.__Registrar__</c> to each library it builds.
    /// </summary>
    /// <param name="metadata">The library's metadata.</param>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when the type needs a reason.</returns>
    private static bool HasCode(MetadataReader metadata, TypeDefinition type)
    {
        var name = metadata.GetString(type.Name);
        if (name.StartsWith('<') || name.StartsWith("__", StringComparison.Ordinal) || (type.Attributes & TypeAttributes.Interface) != 0)
        {
            return false;
        }

        if (type.BaseType.IsNil || type.BaseType.Kind != HandleKind.TypeReference)
        {
            return true;
        }

        var baseType = metadata.GetTypeReference((TypeReferenceHandle)type.BaseType);
        var baseName = metadata.GetString(baseType.Name);
        return !metadata.GetString(baseType.Namespace).Equals("System", StringComparison.Ordinal)
            || baseName is not ("Enum" or "MulticastDelegate" or "Attribute");
    }

    /// <summary>A type a library exports.</summary>
    /// <param name="FullName">The type's full name.</param>
    /// <param name="HasCode">Whether it has code to drive.</param>
    private sealed record ExportedType(string FullName, bool HasCode);
}
