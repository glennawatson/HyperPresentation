// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.PropertyEditing;
using HyperPresentation.Controls.Tests.PropertySamples;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Makes values a property can be set to, so a test can change any property of any control.</summary>
internal static class SampleValues
{
    /// <summary>How many values a list has.</summary>
    private const int ListLength = 3;

    /// <summary>How deep a value made from other values goes.</summary>
    private const int Deepest = 4;

    /// <summary>The values of the plain types, enough that one differs from whatever a property starts as.</summary>
    private static readonly Dictionary<Type, object[]> Plain = new()
    {
        [typeof(bool)] = [true, false],
        [typeof(int)] = [1, 2, 0],
        [typeof(long)] = [1L, 0L],
        [typeof(uint)] = [0xFF112233U, 0xFF445566U],
        [typeof(double)] = [0.5, 0.25, 2.0, 12.0],
        [typeof(float)] = [0.5F, 0.25F],
        [typeof(string)] = ["first", "second"],
        [typeof(TimeSpan)] = [TimeSpan.FromSeconds(1), TimeSpan.Zero],
        [typeof(DateOnly)] = [new DateOnly(2026, 2, 1), new DateOnly(2026, 3, 1)],
        [typeof(TimeOnly)] = [new TimeOnly(1, 30), new TimeOnly(2, 30)],
        [typeof(KeyChord)] = [new KeyChord(Key.S, KeyModifiers.Control)],
        [typeof(ImagePixels)] = [new ImagePixels(1, 1, new byte[4])],
        [typeof(IPropertyItem)] = [SampleProperties.Make("General", "Title", SampleProperties.Text, "Guide", [], false)],
        [typeof(TextEditHandler)] = [(TextEditHandler)(static (in _) => TextEditVerdict.Accept)],
    };

    /// <summary>Gets values of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The values, or none for a type none can be made of.</returns>
    internal static object[] Of(Type type) => Of(type, Deepest);

    /// <summary>Gets values of a type.</summary>
    /// <param name="type">The type.</param>
    /// <param name="depth">How much deeper a value made from others may go.</param>
    /// <returns>The values, or none for a type none can be made of.</returns>
    private static object[] Of(Type type, int depth)
    {
        var plain = Nullable.GetUnderlyingType(type) ?? type;
        if (Plain.TryGetValue(plain, out var values))
        {
            return values;
        }

        if (plain.IsEnum)
        {
            return [.. Enum.GetValuesAsUnderlyingType(plain).Cast<object>().Select(value => Enum.ToObject(plain, value))];
        }

        // A delegate can be made from any number taken as an address, which crashes when it is called.
        if (depth == 0 || plain.IsPrimitive || typeof(Delegate).IsAssignableFrom(plain))
        {
            return [];
        }

        return ItemOf(plain) is { } item ? List(item, depth - 1) : Made(plain, depth - 1);
    }

    /// <summary>Gets the type of the items of a list or array.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The item's type, or <see langword="null"/> when it is no list.</returns>
    private static Type? ItemOf(Type type)
    {
        if (type.IsArray)
        {
            return type.GetElementType();
        }

        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>) ? type.GetGenericArguments()[0] : null;
    }

    /// <summary>Makes a list of sample values.</summary>
    /// <param name="item">The type of the items.</param>
    /// <param name="depth">How much deeper a value made from others may go.</param>
    /// <returns>One list, or none when no item can be made.</returns>
    private static object[] List(Type item, int depth)
    {
        var samples = Of(item, depth);
        if (samples.Length == 0)
        {
            return [];
        }

        var list = Array.CreateInstance(item, ListLength);
        for (var i = 0; i < ListLength; i++)
        {
            list.SetValue(samples[i % samples.Length], i);
        }

        return [list];
    }

    /// <summary>Makes a value of a class or record from its public constructors, or of an interface from one of the tests' own classes.</summary>
    /// <param name="type">The type.</param>
    /// <param name="depth">How much deeper a value made from others may go.</param>
    /// <returns>One value, or none.</returns>
    private static object[] Made(Type type, int depth)
    {
        foreach (var candidate in type.IsInterface || type.IsAbstract ? typeof(SampleValues).Assembly.GetTypes() : [type])
        {
            if (candidate.IsAbstract || candidate.IsInterface || candidate.ContainsGenericParameters || !type.IsAssignableFrom(candidate))
            {
                continue;
            }

            foreach (var constructor in candidate.GetConstructors(BindingFlags.Public | BindingFlags.Instance).OrderByDescending(static each => each.GetParameters().Length))
            {
                var arguments = constructor.GetParameters().Select(parameter => Of(parameter.ParameterType, depth).FirstOrDefault()).ToArray();
                if (Array.IndexOf(arguments, null) < 0)
                {
                    return [constructor.Invoke(arguments)];
                }
            }
        }

        return [];
    }
}
