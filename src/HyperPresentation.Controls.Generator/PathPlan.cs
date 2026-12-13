// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// How the generated code follows a binding path from the view model. It is made and used inside the read of one layout, where
/// the types are checked; only the C# it writes leaves the read.
/// </summary>
/// <param name="Observable">C# for an observable of the path's values.</param>
/// <param name="ValueType">The type of the path's values, for checking what they fit.</param>
/// <param name="Last">The path's last member, for checking whether it can be written.</param>
/// <param name="Owners">C# for an observable of the objects that own the last member, or empty when the view model owns it.</param>
/// <param name="OwnerType">The C# type of the objects that own the last member.</param>
/// <param name="ReadOnce">Whether the path is one member that neither is observable nor reports changes, so it is read once.</param>
[DebuggerDisplay("PathPlan: {Last.Name}")]
internal sealed record PathPlan(string Observable, ITypeSymbol ValueType, ISymbol Last, string Owners, string OwnerType, bool ReadOnce)
{
    /// <summary>Gets a value indicating whether the path is one member of the view model.</summary>
    internal bool IsSingle => Owners.Length == 0;

    /// <summary>Gets the last member's own type, an observable's included.</summary>
    internal ITypeSymbol LastType => ViewModelMembers.TypeOf(Last);

    /// <summary>Gets the type of the path's values as C#.</summary>
    internal string ValueTypeName => Names.Type(ValueType);

    /// <summary>Gets the C# that names what a one-step path reads from: the view model, or a static member's declaring type.</summary>
    internal string Root => Last.IsStatic ? Names.Type(Last.ContainingType) : "viewModel";
}
