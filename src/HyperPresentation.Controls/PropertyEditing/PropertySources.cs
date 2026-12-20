// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>
/// Knows the properties of the types of object a <see cref="PropertyGrid"/> shows, so nothing is looked up while the app runs. The build
/// registers each type it sees given to <see cref="PropertyGrid.Target"/>, in code or in a layout. Register a type here when the build
/// cannot see it, such as one from another library held as an <see cref="object"/>.
/// </summary>
public static class PropertySources
{
    /// <summary>Makes the properties of an object, by its type.</summary>
    private static readonly ConcurrentDictionary<Type, Func<object, IReadOnlyList<IPropertyItem>>> Known = new();

    /// <summary>Registers what makes the properties of a type of object. The last one registered for a type is used.</summary>
    /// <typeparam name="TTarget">The type of object; it also serves types derived from it that have none of their own.</typeparam>
    /// <param name="describe">Makes the properties of one object, in the order they are shown.</param>
    public static void Register<TTarget>(Func<TTarget, IReadOnlyList<IPropertyItem>> describe)
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(describe);
        Known[typeof(TTarget)] = target => describe((TTarget)target);
    }

    /// <summary>Makes the properties of an object.</summary>
    /// <param name="target">The object.</param>
    /// <returns>The properties, or <see langword="null"/> when nothing is registered for the object's type or a type it derives from.</returns>
    public static IReadOnlyList<IPropertyItem>? Of(object target)
    {
        ArgumentNullException.ThrowIfNull(target);
        for (var type = target.GetType(); type is not null; type = type.BaseType)
        {
            if (Known.TryGetValue(type, out var describe))
            {
                return describe(target);
            }
        }

        return null;
    }
}
