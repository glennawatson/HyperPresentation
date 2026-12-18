// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>A class made at run time whose instances each point at a managed owner, as <see cref="ObjectiveCOwnedClasses"/> makes it.</summary>
/// <param name="Class">The class.</param>
/// <param name="Owner">The field that points an instance at its owner.</param>
[DebuggerDisplay("ObjectiveCOwnedClass: {Class}")]
public sealed record ObjectiveCOwnedClass(ObjectiveCClass Class, ObjectiveCOwnerField Owner)
{
    /// <summary>Tells whether an object is an instance of the class or of one derived from it, so its owner field can be read.</summary>
    /// <param name="instance">The object, or none.</param>
    /// <param name="isKindOfClass">The <c>isKindOfClass:</c> selector.</param>
    /// <returns><see langword="true"/> for an instance.</returns>
    public bool Holds(ObjectiveCObject instance, ObjectiveCSelector isKindOfClass) =>
        !instance.IsNone && ObjectiveCMessages.SendBoolean(instance, isKindOfClass, Class.AsObject);

    /// <summary>Finds the owner of an object, which may be of any class.</summary>
    /// <param name="instance">The object, or none.</param>
    /// <param name="isKindOfClass">The <c>isKindOfClass:</c> selector.</param>
    /// <returns>The owner, or <see langword="null"/> for an object of another class or one with no owner.</returns>
    public object? OwnerOf(ObjectiveCObject instance, ObjectiveCSelector isKindOfClass) =>
        Holds(instance, isKindOfClass) ? Owner.OwnerOf(instance) : null;
}
