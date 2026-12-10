// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.CompilerServices;
using CsCheck;

namespace HyperPresentation.Testing;

/// <summary>
/// Fuzzes a library's public API through reflection: every public static method of its static classes, and every public member of
/// the values that can be built from their constructors, called with generated arguments. It also lists what it cannot reach, so
/// each test project can show that every public member and type is fuzzed, here or by a test it names.
/// </summary>
internal static class PublicApiFuzz
{
    /// <summary>How deep a value is built from the values of its constructor.</summary>
    private const int MostDepth = 3;

    /// <summary>Finds what a library offers to fuzz and what of it this engine can call.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <returns>The catalogue.</returns>
    internal static PublicApiCatalogue Catalogue(PublicApiSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var exported = setup.Library.GetExportedTypes().Where(static type => !type.Name.StartsWith('<')).ToArray();
        Type[] helpers = [.. exported.Where(static type => type is { IsAbstract: true, IsSealed: true }).OrderBy(static type => type.FullName, StringComparer.Ordinal)];
        Type[] values = [.. exported
            .Where(type => !type.IsAbstract && !type.IsEnum && !type.IsInterface && !type.IsGenericTypeDefinition && !HasNoCode(type)
                && !setup.OwnedElsewhere(type) && !type.IsAssignableTo(typeof(IDisposable)) && !type.IsSubclassOf(typeof(Exception)) && For(setup, type, MostDepth) is not null)
            .OrderBy(static type => type.FullName, StringComparer.Ordinal)];
        var statics = helpers
            .SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(static method => !method.IsSpecialName);
        var members = values
            .SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(static method => !method.IsDefined(typeof(CompilerGeneratedAttribute))
                && (!method.IsSpecialName || method.Name.StartsWith("get_", StringComparison.Ordinal))
                && method.Name is not (nameof(Equals) or nameof(GetHashCode) or nameof(ToString)));
        MethodInfo[] all = [.. statics.Concat(members).OrderBy(Name, StringComparer.Ordinal).ThenBy(static method => method.ToString(), StringComparer.Ordinal)];
        MethodInfo[] fuzzed = [.. all.Where(method => !TakesSupplied(setup, method) && !setup.Explained.ContainsKey(Name(method)) && Arguments(setup, method) is not null)];
        return new(exported, helpers, values, all, fuzzed);
    }

    /// <summary>Gets calls of the catalogue's callable members, each on a generated value with generated arguments.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="catalogue">The catalogue.</param>
    /// <returns>The generator.</returns>
    internal static Gen<PublicApiCall> Calls(PublicApiSetup setup, PublicApiCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        return Gen.OneOf(catalogue.Fuzzed).SelectMany(method => Gen.Select(
            method.IsStatic ? Gen.Const((object?)null) : For(setup, method.DeclaringType!, MostDepth)!,
            Arguments(setup, method)!,
            (receiver, arguments) => new PublicApiCall(method, receiver, arguments)));
    }

    /// <summary>Makes one call, letting only a documented refusal of the arguments pass.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="call">The call.</param>
    internal static void Run(PublicApiSetup setup, PublicApiCall call)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(call);
        using var scope = setup.Open();
        var receiver = scope.Resolve(call.Receiver);
        var arguments = call.Arguments.Select(scope.Resolve).ToArray();

        // A value whose constructor refused its arguments has nothing to call.
        if (call.Method.IsStatic || receiver is not null)
        {
            Refusals.Allow(() => call.Method.Invoke(receiver, arguments));
        }
    }

    /// <summary>Makes a library's generated calls, each in its own fuzz scope, and counts them.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="catalogue">What it offers to fuzz.</param>
    /// <returns>The calls made, which a test checks reached the iterations asked for.</returns>
    internal static int SampleCalls(PublicApiSetup setup, PublicApiCatalogue catalogue)
    {
        var checkedCases = 0;
        Calls(setup, catalogue).Sample(
            call =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                Run(setup, call);
            },
            iter: FuzzCounts.Iterations);
        return checkedCases;
    }

    /// <summary>Lists the members neither called here, nor taking a value another test supplies, nor explained.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="catalogue">The catalogue.</param>
    /// <returns>The members left, by name.</returns>
    internal static string[] Unfuzzed(PublicApiSetup setup, PublicApiCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(catalogue);
        return [.. catalogue.Members
            .Where(method => !TakesSupplied(setup, method) && !catalogue.Fuzzed.Contains(method) && !setup.Explained.ContainsKey(Name(method)))
            .Select(static method => $"{method.DeclaringType!.Name}.{method}")];
    }

    /// <summary>Lists the explanations that name no member, left over from members since removed or renamed.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="catalogue">The catalogue.</param>
    /// <returns>The stale names.</returns>
    internal static string[] Stale(PublicApiSetup setup, PublicApiCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(catalogue);
        return [.. setup.Explained.Keys.Where(name => !Array.Exists(catalogue.Members, method => Name(method) == name))];
    }

    /// <summary>
    /// Lists the public types with code that are fuzzed neither here, as a static class or a value, nor by another test: a type with
    /// no code of its own, an enumeration, an interface, a delegate or an attribute, has nothing to fuzz.
    /// </summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="catalogue">The catalogue.</param>
    /// <returns>The types left, by full name.</returns>
    internal static string[] UnfuzzedTypes(PublicApiSetup setup, PublicApiCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(catalogue);
        return [.. catalogue.Exported
            .Where(type => !type.IsEnum && !type.IsInterface && !HasNoCode(type) && !setup.OwnedElsewhere(type)
                && !catalogue.Helpers.Contains(type) && !catalogue.Values.Contains(type) && !setup.FuzzedElsewhere.ContainsKey(type))
            .Select(static type => type.FullName!)
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>Lists the types named as fuzzed elsewhere that this engine fuzzes itself, or that the library no longer exports.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="catalogue">The catalogue.</param>
    /// <returns>The stale types, by full name.</returns>
    internal static string[] StaleTypes(PublicApiSetup setup, PublicApiCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(catalogue);
        return [.. setup.FuzzedElsewhere.Keys
            .Where(type => !catalogue.Exported.Contains(type) || catalogue.Helpers.Contains(type) || catalogue.Values.Contains(type))
            .Select(static type => type.FullName!)];
    }

    /// <summary>Gets the name a member's explanation is filed under: its type's name and its own.</summary>
    /// <param name="method">The member.</param>
    /// <returns>The name.</returns>
    internal static string Name(MethodInfo method) => $"{method.DeclaringType!.Name}.{method.Name}";

    /// <summary>Gets values of a type built from its widest public constructor, for a project that also offers values of its own.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="type">The type.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The generator, or <see langword="null"/> when no constructor can be called.</returns>
    internal static Gen<object?>? Build(PublicApiSetup setup, Type type, int depth) => Constructed(setup, type, depth);

    /// <summary>Tells whether a type is a delegate, or an attribute that only marks code, neither of which has code to fuzz.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it has none.</returns>
    private static bool HasNoCode(Type type) => type.IsSubclassOf(typeof(Delegate)) || type.IsSubclassOf(typeof(Attribute));

    /// <summary>Tells whether a method takes a value only another test supplies.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool TakesSupplied(PublicApiSetup setup, MethodInfo method) => method.GetParameters()
        .Select(static parameter => Plain(parameter.ParameterType))
        .Any(type => setup.SuppliedElsewhere.Any(type.IsAssignableTo));

    /// <summary>Gets a generator of a method's arguments.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="method">The method.</param>
    /// <returns>The generator, or <see langword="null"/> when an argument cannot be generated.</returns>
    private static Gen<object?[]>? Arguments(PublicApiSetup setup, MethodInfo method)
    {
        if (method.IsGenericMethodDefinition)
        {
            return null;
        }

        var arguments = Gen.Const(Array.Empty<object?>());
        foreach (var parameter in method.GetParameters())
        {
            // An out argument is only written to, so it starts empty.
            var value = parameter.IsOut ? Gen.Const((object?)null) : For(setup, Plain(parameter.ParameterType), MostDepth);
            if (value is null)
            {
                return null;
            }

            arguments = arguments.SelectMany(sofar => value.Select(next => (object?[])[.. sofar, next]));
        }

        return arguments;
    }

    /// <summary>Gets a generator of a type's values: the project's own, a plain .NET value, or one built from its constructor.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="type">The type.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The generator, or <see langword="null"/> when the type cannot be generated.</returns>
    private static Gen<object?>? For(PublicApiSetup setup, Type type, int depth) =>
        setup.Values(type, depth) ?? FuzzValues.For(type) ?? Underlying(setup, type, depth) ?? Constructed(setup, type, depth);

    /// <summary>Gets a nullable value type's values from its underlying library type, with no value now and then.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="type">The type.</param>
    /// <param name="depth">How many more levels of constructor arguments may be made.</param>
    /// <returns>The generator, or <see langword="null"/> when the type is not nullable or its underlying type cannot be made.</returns>
    private static Gen<object?>? Underlying(PublicApiSetup setup, Type type, int depth) =>
        Nullable.GetUnderlyingType(type) is { } underlying ? FuzzValues.OrNone(For(setup, underlying, depth)) : null;

    /// <summary>Gets values of a type built from its widest public constructor, whose every parameter can be generated.</summary>
    /// <param name="setup">The library and how to fuzz it.</param>
    /// <param name="type">The type.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The generator, or <see langword="null"/> when no constructor can be called.</returns>
    private static Gen<object?>? Constructed(PublicApiSetup setup, Type type, int depth)
    {
        if (depth == 0 || type.IsInterface || type.IsAbstract || type.IsGenericTypeDefinition || !setup.Buildable.Contains(type.Assembly))
        {
            return null;
        }

        var constructor = type.GetConstructors().MaxBy(static candidate => candidate.GetParameters().Length);
        if (constructor is null)
        {
            // A value type with no declared constructor is still made whole by its default.
            return type.IsValueType ? Gen.Const(() => Activator.CreateInstance(type)) : null;
        }

        var arguments = Gen.Const(Array.Empty<object?>());
        foreach (var parameter in constructor.GetParameters())
        {
            if (For(setup, Plain(parameter.ParameterType), depth - 1) is not { } value)
            {
                return null;
            }

            arguments = arguments.SelectMany(sofar => value.Select(next => (object?[])[.. sofar, next]));
        }

        return arguments.Select(values => Construct(constructor, values));
    }

    /// <summary>Calls a constructor, giving <see langword="null"/> where it refuses the values.</summary>
    /// <param name="constructor">The constructor.</param>
    /// <param name="values">Its arguments.</param>
    /// <returns>The value, or <see langword="null"/> when the constructor refused them.</returns>
    private static object? Construct(ConstructorInfo constructor, object?[] values)
    {
        object? made = null;
        Refusals.Allow(() => made = constructor.Invoke(values));
        return made;
    }

    /// <summary>Gives the type a by-reference parameter refers to.</summary>
    /// <param name="type">The parameter type.</param>
    /// <returns>The type itself, or the type it refers to.</returns>
    private static Type Plain(Type type) => type.IsByRef ? type.GetElementType()! : type;
}
