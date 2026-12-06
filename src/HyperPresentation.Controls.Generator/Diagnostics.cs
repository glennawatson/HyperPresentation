// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>The problems the layout generator and the view analyzer report.</summary>
internal static class Diagnostics
{
    /// <summary>The category of every rule.</summary>
    private const string Category = "HyperPresentation.Layout";

    /// <summary>Gets HUI001: layout is not json.</summary>
    internal static DiagnosticDescriptor InvalidJson { get; } = new(
        "HUI001",
        "Layout is not JSON",
        "The layout '{0}' is not JSON: {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A layout file must be one JSON object; C# comments are allowed.");

    /// <summary>Gets HUI002: layout class is missing or not a class name.</summary>
    internal static DiagnosticDescriptor InvalidClass { get; } = new(
        "HUI002",
        "Layout class is missing or not a class name",
        "The layout's \"class\" must be a namespace-qualified class name such as \"MyApp.Views.SettingsView\", not '{0}'",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Each layout names the partial class the generator writes.");

    /// <summary>Gets HUI003: unknown element type.</summary>
    internal static DiagnosticDescriptor UnknownElement { get; } = new(
        "HUI003",
        "Unknown element type",
        "'{0}' is not an element type: use a type from HyperPresentation.Controls.Elements, such as Button or Column, or the full name of a class that derives from Element",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "An element's \"type\" names the class it is built from.");

    /// <summary>Gets HUI004: unknown or read-only property.</summary>
    internal static DiagnosticDescriptor UnknownProperty { get; } = new(
        "HUI004",
        "Unknown or read-only property",
        "'{0}' is not a settable property or a signal of {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "An element's members name its settable properties, in camel case, or the signals it raises.");

    /// <summary>Gets HUI005: value does not fit.</summary>
    internal static DiagnosticDescriptor WrongValue { get; } = new(
        "HUI005",
        "Value does not fit",
        "{0}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A literal value must be of the property's type; enums are written as the member's name and lists of text as arrays of strings.");

    /// <summary>Gets HUI006: element name is used twice.</summary>
    internal static DiagnosticDescriptor DuplicateName { get; } = new(
        "HUI006",
        "Element name is used twice",
        "The name '{0}' is already given to another element of this layout",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Each named element becomes a property of the generated class, so names must be unique.");

    /// <summary>Gets HUI007: element name is not an identifier.</summary>
    internal static DiagnosticDescriptor InvalidName { get; } = new(
        "HUI007",
        "Element name is not an identifier",
        "The name '{0}' cannot be a property of the generated class: it is not a C# identifier, or the class already uses it",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A named element becomes a property of the generated class.");

    /// <summary>Gets HUI008: view model type not found.</summary>
    internal static DiagnosticDescriptor ViewModelNotFound { get; } = new(
        "HUI008",
        "View model type not found",
        "The view model type '{0}' was not found in this compilation or its references",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "\"viewModel\" is the full metadata name of the type the layout binds to.");

    /// <summary>Gets HUI009: view model member not found.</summary>
    internal static DiagnosticDescriptor MemberNotFound { get; } = new(
        "HUI009",
        "View model member not found",
        "{1} has no accessible property, field or method named '{0}'",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A binding names a member of the layout's view model.");

    /// <summary>Gets HUI010: binding does not fit the property.</summary>
    internal static DiagnosticDescriptor BindingMismatch { get; } = new(
        "HUI010",
        "Binding does not fit the property",
        "{0}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A bound member must be an IObservable<T> or a value whose type converts to the property's type.");

    /// <summary>Gets HUI011: binding cannot be two-way.</summary>
    internal static DiagnosticDescriptor NotTwoWay { get; } = new(
        "HUI011",
        "Binding cannot be two-way",
        "{0}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A two-way binding needs an element property marked [UserChanges], and a view model member that is both IObservable<T> and IObserver<T>, or settable.");

    /// <summary>Gets HUI012: signal cannot reach the member.</summary>
    internal static DiagnosticDescriptor BadEventTarget { get; } = new(
        "HUI012",
        "Signal cannot reach the member",
        "{0}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A signal binds to a method with no parameters or one that takes the signal's value, or to a member that is an IObserver<T>.");

    /// <summary>Gets HUI013: element cannot hold children.</summary>
    internal static DiagnosticDescriptor ChildrenNotAllowed { get; } = new(
        "HUI013",
        "Element cannot hold children",
        "{0} is not a panel, so it cannot hold \"children\"",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Only types that derive from Panel, such as Column, Row and Group, hold children.");

    /// <summary>Gets HUI014: binding without a view model.</summary>
    internal static DiagnosticDescriptor NoViewModel { get; } = new(
        "HUI014",
        "Binding without a view model",
        "'{0}' binds to the view model, but the layout names no \"viewModel\"",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Add \"viewModel\" with the full name of the type the layout binds to.");

    /// <summary>Gets HUI015: bound member is not observable.</summary>
    internal static DiagnosticDescriptor ReadOnce { get; } = new(
        "HUI015",
        "Bound member is not observable",
        "{0}.{1} is not an IObservable<T>, so it is read once when bound and later changes are missed; expose an observable or write \"mode\": \"oneTime\"",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Bindings follow observables. A plain member is read once.");

    /// <summary>Gets HUI016: unknown enum member.</summary>
    internal static DiagnosticDescriptor UnknownEnumMember { get; } = new(
        "HUI016",
        "Unknown enum member",
        "'{0}' is not a member of {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "An enum value is written as the member's name.");

    /// <summary>Gets HUI017: element type cannot be built.</summary>
    internal static DiagnosticDescriptor NotConstructible { get; } = new(
        "HUI017",
        "Element type cannot be built",
        "{0} is abstract or has no accessible constructor without parameters",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The generator builds each element with new T().");

    /// <summary>Gets HUI018: layout has no root element.</summary>
    internal static DiagnosticDescriptor MissingRoot { get; } = new(
        "HUI018",
        "Layout has no root element",
        "The layout has no \"root\" element object",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "\"root\" is the element at the top of the tree.");

    /// <summary>Gets HUI019: two layouts build the same class.</summary>
    internal static DiagnosticDescriptor DuplicateClass { get; } = new(
        "HUI019",
        "Two layouts build the same class",
        "The class '{0}' is also built from another layout",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Each layout builds its own class.");

    /// <summary>Gets HUI020: hyperpresentation.controls is not referenced.</summary>
    internal static DiagnosticDescriptor NoControls { get; } = new(
        "HUI020",
        "HyperPresentation.Controls is not referenced",
        "The layout '{0}' needs a reference to HyperPresentation.Controls",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The generated code builds elements from HyperPresentation.Controls.");

    /// <summary>Gets HUI021: unknown layout member.</summary>
    internal static DiagnosticDescriptor UnknownMember { get; } = new(
        "HUI021",
        "Unknown layout member",
        "'{0}' is not a member a layout or binding knows; it is ignored",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A layout has \"class\", \"viewModel\" and \"root\"; a binding has \"bind\", \"mode\" and \"invert\".");

    /// <summary>Gets HUI100: bindings are never disposed.</summary>
    internal static DiagnosticDescriptor BindDiscarded { get; } = new(
        "HUI100",
        "Bindings are never disposed",
        "The bindings {0}.Bind returns are dropped, so they are never disposed and the view model keeps the view alive; keep and dispose them",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Bind returns the subscriptions that link the view to the view model.");
}
