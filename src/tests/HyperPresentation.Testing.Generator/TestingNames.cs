// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Generator;

/// <summary>The metadata names of the shared test attributes and types the generated code reads or writes.</summary>
internal static class TestingNames
{
    /// <summary>The namespace the shared test code lives in.</summary>
    internal const string Space = "HyperPresentation.Testing";

    /// <summary>The attribute that asks for a library's fuzz calls.</summary>
    internal const string FuzzPublicApi = $"{Space}.FuzzPublicApiAttribute";

    /// <summary>The attribute that asks for a library's element catalogue.</summary>
    internal const string ElementCatalogue = $"{Space}.ElementCatalogueAttribute";

    /// <summary>The attribute that asks for a library's list of public types with code.</summary>
    internal const string NativeApiLedger = $"{Space}.NativeApiLedgerAttribute";

    /// <summary>The attribute that names another assembly whose types may be built from their constructors.</summary>
    internal const string BuildFrom = $"{Space}.FuzzBuildFromAttribute";

    /// <summary>The attribute that names a class whose generators supply values.</summary>
    internal const string ValuesFrom = $"{Space}.FuzzValuesFromAttribute";

    /// <summary>The attribute that names what each call opens and disposes.</summary>
    internal const string Scope = $"{Space}.FuzzScopeAttribute";

    /// <summary>The attribute that leaves a member to a test of its own.</summary>
    internal const string Explained = $"{Space}.FuzzExplainedAttribute";

    /// <summary>The attribute that leaves a type to a test of its own.</summary>
    internal const string FuzzedElsewhere = $"{Space}.FuzzedElsewhereAttribute";

    /// <summary>The attribute that leaves every type assignable to one to a test of its own.</summary>
    internal const string OwnedElsewhere = $"{Space}.FuzzOwnedElsewhereAttribute";

    /// <summary>The attribute that names a parameter type only another test supplies.</summary>
    internal const string SuppliedElsewhere = $"{Space}.FuzzSuppliedElsewhereAttribute";

    /// <summary>The attribute that names a parameter type no generator is expected to make.</summary>
    internal const string NotGenerated = $"{Space}.FuzzNotGeneratedAttribute";

    /// <summary>The attribute that marks a method giving a type's edge values.</summary>
    internal const string EdgeValues = $"{Space}.EdgeValuesAttribute";

    /// <summary>The class of the shared generators of plain .NET values.</summary>
    internal const string FuzzValues = $"{Space}.FuzzValues";

    /// <summary>The fully qualified class of the shared generators of plain .NET values.</summary>
    internal const string FuzzValuesClass = $"global::{FuzzValues}";

    /// <summary>The fully qualified record of one generated call.</summary>
    internal const string FuzzCall = $"global::{Space}.FuzzCall";

    /// <summary>The fully qualified record of one generated call on an element.</summary>
    internal const string ElementCall = $"global::{Space}.ElementCall";

    /// <summary>The fully qualified record of one kind of element.</summary>
    internal const string ElementKind = $"global::{Space}.ElementKind";

    /// <summary>The fully qualified record of one null check on an element's property.</summary>
    internal const string ElementNullCheck = $"global::{Space}.ElementNullCheck";

    /// <summary>The fully qualified record of one member a layout can set.</summary>
    internal const string LayoutMember = $"global::{Space}.LayoutMember";

    /// <summary>The metadata name of a CsCheck generator.</summary>
    internal const string Gen = "CsCheck.Gen`1";

    /// <summary>The fully qualified generator type, without its type argument.</summary>
    internal const string GenClass = "global::CsCheck.Gen";

    /// <summary>The fully qualified generator interface, without its type argument.</summary>
    internal const string GenInterface = "global::CsCheck.IGen";

    /// <summary>The metadata name of a function of one argument.</summary>
    internal const string Func = "System.Func`2";
}
