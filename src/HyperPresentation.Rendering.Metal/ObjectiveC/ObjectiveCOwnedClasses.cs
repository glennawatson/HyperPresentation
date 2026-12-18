// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>
/// Makes, once per process, a class derived from a framework class whose instances each hold a pointer to a managed owner, with methods
/// whose bodies are <c>UnmanagedCallersOnly</c> functions. This is how a .NET library without the macOS bindings' registrar gives
/// Objective-C a target, a delegate or a window that reports back: the runtime keeps the class, so a second call finds it by name.
/// </summary>
public static class ObjectiveCOwnedClasses
{
    /// <summary>Gets the name of the field that holds the owner.</summary>
    private static ReadOnlySpan<byte> OwnerFieldName => "hyperPresentationOwner"u8;

    /// <summary>Finds the class of a name, or makes it when no class has that name.</summary>
    /// <param name="superclass">The class it derives from.</param>
    /// <param name="name">The class's name in UTF-8 without a terminator, which must be unique in the process.</param>
    /// <param name="methods">The methods to add when the class is made.</param>
    /// <returns>The class and its owner field.</returns>
    /// <exception cref="InvalidOperationException">The runtime refused the class, a method or the field, or a class of that name has no owner field.</exception>
    public static ObjectiveCOwnedClass Define(ObjectiveCClass superclass, ReadOnlySpan<byte> name, ReadOnlySpan<ObjectiveCMethod> methods)
    {
        var type = ObjectiveCClass.Lookup(name);
        if (type.IsNone)
        {
            type = Make(superclass, name, methods);
        }

        var offset = type.FieldOffset(OwnerFieldName);
        return offset < 0
            ? throw new InvalidOperationException($"The Objective-C class {Encoding.UTF8.GetString(name)} has no owner field.")
            : new(type, new(offset));
    }

    /// <summary>Makes and registers the class.</summary>
    /// <param name="superclass">The class it derives from.</param>
    /// <param name="name">The class's name.</param>
    /// <param name="methods">The methods to add.</param>
    /// <returns>The class.</returns>
    /// <exception cref="InvalidOperationException">The runtime refused the class, a method or the field.</exception>
    private static ObjectiveCClass Make(ObjectiveCClass superclass, ReadOnlySpan<byte> name, ReadOnlySpan<ObjectiveCMethod> methods)
    {
        var type = ObjectiveCClass.Allocate(superclass, name);
        if (type.IsNone || !type.AddPointerField(OwnerFieldName))
        {
            throw new InvalidOperationException($"The Objective-C runtime refused the class {Encoding.UTF8.GetString(name)}.");
        }

        Span<byte> types = stackalloc byte[ObjectiveCNames.MostBytes];
        foreach (var method in methods)
        {
            var written = Encoding.ASCII.GetBytes(method.Types, types);
            if (!type.AddMethod(method.Selector, method.ToImplementationPointer(), types[..written]))
            {
                throw new InvalidOperationException($"The Objective-C runtime refused the method {method.Types} of {Encoding.UTF8.GetString(name)}.");
            }
        }

        type.Register();
        return type;
    }
}
