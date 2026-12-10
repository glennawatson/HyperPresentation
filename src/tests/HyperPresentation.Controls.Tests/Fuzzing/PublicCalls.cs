// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Finds and calls the public members of a type that take only generated values: property setters and ordinary methods.</summary>
internal static class PublicCalls
{
    /// <summary>Gets the methods no fuzz case calls: disposal ends the case, and the rest belong to <see cref="object"/>.</summary>
    private static HashSet<string> Skipped { get; } = [nameof(IDisposable.Dispose)];

    /// <summary>Gets the public instance methods and property setters of a type whose parameters can all be generated.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The members, ordered by name so a seed replays the same calls.</returns>
    internal static MethodInfo[] Of(Type type) => [.. Candidates(type)
        .Where(static method => method.GetParameters().All(static parameter => PropertyValues.For(parameter.ParameterType) is not null))
        .OrderBy(static method => method.ToString(), StringComparer.Ordinal)];

    /// <summary>Gets the parameter types of a type's public members that no generator makes.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The parameter types.</returns>
    internal static IEnumerable<Type> Ungenerated(Type type) => Candidates(type)
        .SelectMany(static method => method.GetParameters())
        .Select(static parameter => parameter.ParameterType)
        .Where(static parameterType => PropertyValues.For(parameterType) is null);

    /// <summary>Makes a generator of calls to a type's members.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The generator; a call to nothing when the type has no callable member.</returns>
    internal static Gen<PublicCall> Calls(Type type)
    {
        var methods = Of(type);
        return methods.Length == 0
            ? Gen.Const(new PublicCall(null, [], false))
            : Gen.OneOf(methods).SelectMany(static method => Gen.Select(Arguments(method), Gen.Bool, (arguments, late) => new PublicCall(method, arguments, late)));
    }

    /// <summary>Makes the calls that put each argument of a member through its edge values, with the other arguments at their typical value.</summary>
    /// <param name="method">The member.</param>
    /// <returns>The calls.</returns>
    internal static IEnumerable<PublicCall> EdgeCalls(MethodInfo method)
    {
        var parameters = method.GetParameters();
        if (parameters.Length == 0)
        {
            yield return new(method, [], false);
            yield break;
        }

        // The last edge of each type is its most typical value, so the other arguments stay usable.
        var typical = parameters.Select(static parameter => PropertyValues.Edges(parameter.ParameterType)[^1]).ToArray();
        for (var position = 0; position < parameters.Length; position++)
        {
            foreach (var edge in PropertyValues.Edges(parameters[position].ParameterType))
            {
                var arguments = (object?[])typical.Clone();
                arguments[position] = edge;
                yield return new(method, arguments, false);
            }
        }
    }

    /// <summary>Calls a member, letting it refuse arguments outside its contract with an argument or state exception.</summary>
    /// <param name="target">The object to call.</param>
    /// <param name="call">The call.</param>
    internal static void Invoke(object target, PublicCall call)
    {
        if (call.Method is { } method)
        {
            Refusals.Allow(() => method.Invoke(target, call.Arguments));
        }
    }

    /// <summary>Gets the public instance methods and setters of a type, without getters, event accessors and object's members.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The candidates.</returns>
    private static IEnumerable<MethodInfo> Candidates(Type type) => type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
        .Where(static method => method.DeclaringType != typeof(object)
            && !Skipped.Contains(method.Name)
            && !method.IsGenericMethodDefinition
            && (!method.IsSpecialName || method.Name.StartsWith("set_", StringComparison.Ordinal))
            && method.GetParameters().All(static parameter => !parameter.ParameterType.IsByRef));

    /// <summary>Makes a generator of a member's arguments.</summary>
    /// <param name="method">The member.</param>
    /// <returns>The generator.</returns>
    private static Gen<object?[]> Arguments(MethodInfo method) => method.GetParameters().Aggregate(
        Gen.Const(Array.Empty<object?>()),
        static (sofar, parameter) => sofar.SelectMany(arguments => PropertyValues.For(parameter.ParameterType)!.Select(value => (object?[])[.. arguments, value])));
}
