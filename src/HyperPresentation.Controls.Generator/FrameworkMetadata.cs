// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads the framework attribute a control's properties carry for layouts, through their symbols: <c>Localizable(true)</c> marks
/// text people read, so a layout's translation reaches it.
/// </summary>
internal static class FrameworkMetadata
{
    /// <summary>The namespace of the attribute.</summary>
    private const string Namespace = "System.ComponentModel";

    /// <summary>The name of the attribute that marks text people read.</summary>
    private const string LocalizableName = "LocalizableAttribute";

    /// <summary>Gets whether a property holds text people read, which a layout's translation reaches.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it is marked <c>Localizable(true)</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsLocalizable(IPropertySymbol property) => Flag(property, LocalizableName, true);

    /// <summary>Gets whether a property, or the property it overrides, carries an attribute with a given flag.</summary>
    /// <param name="property">The property.</param>
    /// <param name="name">The attribute's name.</param>
    /// <param name="wanted">The flag the attribute's one argument must have.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Flag(IPropertySymbol property, string name, bool wanted)
    {
        for (var at = property; at is not null; at = at.OverriddenProperty)
        {
            foreach (var attribute in at.GetAttributes())
            {
                if (attribute.AttributeClass is { } type
                    && type.Name == name
                    && type.ContainingNamespace.ToDisplayString() == Namespace
                    && attribute.ConstructorArguments.Length == 1
                    && attribute.ConstructorArguments[0].Value is bool flag
                    && flag == wanted)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
