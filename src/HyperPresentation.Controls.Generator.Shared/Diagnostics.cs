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
        "'{0}' is not a settable property or a signal of {1}; it has: {2}",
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
        description: "A two-way binding needs an element property that has a signal of the user's changes named after it, such as IsCheckedChanged for IsChecked,"
            + "and a view model member that is both IObservable<T> and IObserver<T>, or settable.");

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
        description: "A layout has \"class\", \"viewModel\", \"root\" and \"interactions\"; a binding has \"bind\", \"mode\" and \"invert\".");

    /// <summary>Gets HUI022: no layout shows a view model.</summary>
    internal static DiagnosticDescriptor NoView { get; } = new(
        "HUI022",
        "No layout shows the view model",
        "No layout shows {0}: {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Item, content and dialog bindings show each view model with the layout whose \"viewModel\" takes it, or the layout \"view\" names.");

    /// <summary>Gets HUI027: two layouts show the same view model.</summary>
    internal static DiagnosticDescriptor AmbiguousView { get; } = new(
        "HUI027",
        "Several layouts show the view model",
        "More than one layout shows {0}, {1} among them: name the one to use with \"view\"",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "When several layouts bind the same view model, an item, content or dialog binding names the one it shows.");

    /// <summary>Gets HUI023: a command binding names no command.</summary>
    internal static DiagnosticDescriptor NotCommand { get; } = new(
        "HUI023",
        "Not a command",
        "'{0}' gives {1}, which is not an ICommand",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A signal's \"command\" names a view model path that gives a System.Windows.Input.ICommand.");

    /// <summary>Gets HUI024: an item binding names no collection.</summary>
    internal static DiagnosticDescriptor NotItems { get; } = new(
        "HUI024",
        "Not a collection of items",
        "'{0}' gives {1}, which is not an IEnumerable<T>, IAsyncEnumerable<T> or IObservable<T> of items",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "\"itemViews\" binds a view model path that gives an IEnumerable<T>, such as an ObservableCollection<T>, or an IAsyncEnumerable<T> or IObservable<T> of items.");

    /// <summary>Gets HUI025: an interaction binding names no interaction.</summary>
    internal static DiagnosticDescriptor NotInteraction { get; } = new(
        "HUI025",
        "Not an interaction",
        "'{0}' cannot be answered with a dialog: {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "An interaction is a view model member with a RegisterHandler method that takes a handler of a context, with an Input and a SetOutput, "
            + "returning an IObservable<T>, as ReactiveUI's Interaction<TInput, TOutput> has.");

    /// <summary>Gets HUI026: views bound into an element that cannot hold them.</summary>
    internal static DiagnosticDescriptor NotViewHolder { get; } = new(
        "HUI026",
        "Element cannot hold bound views",
        "{0} cannot hold bound views: \"{1}\" needs a panel with no \"children\" of its own",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "\"itemViews\" and \"contentView\" fill a panel, such as a Column or a TabView, with views, so the panel takes no other children.");

    /// <summary>Gets HUI028: a member comes after one that needs it.</summary>
    internal static DiagnosticDescriptor MemberOrder { get; } = new(
        "HUI028",
        "Member out of order",
        "\"{0}\" must come before \"{1}\"",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A layout is read once, from start to end: its \"class\", \"viewModel\" and \"translate\" come before \"root\", "
            + "an element's \"type\" is its first member, and \"itemViews\" comes before the element's signals.");

    /// <summary>Gets HUI029: a value is outside the property's limits.</summary>
    internal static DiagnosticDescriptor OutOfRange { get; } = new(
        "HUI029",
        "Value is outside the property's limits",
        "'{0}' cannot be kept by {1}, which takes {2}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A property marked Range or StringLength changes or refuses a value outside it, so the element would not show what the layout says.");

    /// <summary>Gets HUI033: a value could not be checked against its pattern.</summary>
    internal static DiagnosticDescriptor PatternUnchecked { get; } = new(
        "HUI033",
        "Value was not checked against its pattern",
        "'{0}' was not checked against the pattern of {1}: {2}",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "The build checks a RegularExpression pattern with its own bounded matcher; this one is outside what it supports or its limits.");

    /// <summary>Gets HUI030: a member is written twice.</summary>
    internal static DiagnosticDescriptor WrittenTwice { get; } = new(
        "HUI030",
        "Member is written twice",
        "\"{0}\" is written twice; write it once",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "An object's members are each written once; a second one would silently replace the first.");

    /// <summary>Gets HUI031: values contradict each other.</summary>
    internal static DiagnosticDescriptor Contradiction { get; } = new(
        "HUI031",
        "Values contradict each other",
        "These values cannot both hold: {0}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "One of the values is changed or ignored when the view is built.");

    /// <summary>Gets HUI032: a property marked required is not written.</summary>
    internal static DiagnosticDescriptor RequiredMissing { get; } = new(
        "HUI032",
        "Required member is not written",
        "\"{0}\" is required on {1}; set it or bind it",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A property marked Required asks to be given a value.");

    /// <summary>Gets HUI034: a ReactiveUI command is given a value it never takes.</summary>
    internal static DiagnosticDescriptor WrongCommandValue { get; } = new(
        "HUI034",
        "Wrong value for a command",
        "'{0}' takes {1}, and is given {2}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A ReactiveUI command throws when it is run with a value of another type. The value is not converted, so a command of double does not take an int.");

    /// <summary>Gets HUI035: a ReactiveUI command that needs a value is given none.</summary>
    internal static DiagnosticDescriptor CommandWithoutValue { get; } = new(
        "HUI035",
        "Command is given no value",
        "'{0}' takes {1}, and is given nothing, so it runs with the type's default; write a \"parameter\"",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A ReactiveUI command run without a value gets the default of its type: zero, or null. Make the type nullable when that is meant.");

    /// <summary>Gets HUI107: C# gives a ReactiveUI command a value it never takes.</summary>
    internal static DiagnosticDescriptor WrongCommandArgument { get; } = new(
        "HUI107",
        "Wrong value for a command",
        "'{0}' takes {1}, and each {2} gives it {3}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A ReactiveUI command throws when it is run with a value of another type. The value is not converted, so a command of double does not take an int.");

    /// <summary>Gets HUI108: C# runs a ReactiveUI command that needs a value from a signal that has none.</summary>
    internal static DiagnosticDescriptor CommandArgumentMissing { get; } = new(
        "HUI108",
        "Command is given no value",
        "'{0}' takes {1}, and {2} gives it nothing, so it runs with the type's default",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A ReactiveUI command run without a value gets the default of its type: zero, or null. Make the type nullable when that is meant.");

    /// <summary>Gets HUI101: a constant is outside the limits of what takes it.</summary>
    internal static DiagnosticDescriptor ArgumentOutOfLimits { get; } = new(
        "HUI101",
        "Value is outside the allowed limits",
        "'{0}' cannot be kept by {1}, which takes {2}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A property or parameter marked Range or StringLength changes or refuses a value outside it at run time.");

    /// <summary>Gets HUI102: an element is added to a second place in a tree.</summary>
    internal static DiagnosticDescriptor AddedTwice { get; } = new(
        "HUI102",
        "Element is added twice",
        "'{0}' is already in a tree here, so this Add throws; remove it first or make a second element",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "An element has one place in a tree, and no panel takes itself.");

    /// <summary>Gets HUI103: a constant could not be checked against its pattern.</summary>
    internal static DiagnosticDescriptor ArgumentUnchecked { get; } = new(
        "HUI103",
        "Value was not checked against its pattern",
        "'{0}' was not checked against the pattern of {1}: {2}",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "The build checks a RegularExpression pattern with its own bounded matcher; this one is outside what it supports or its limits.");

    /// <summary>Gets HUI104: a pattern to be compiled ahead is not supported.</summary>
    internal static DiagnosticDescriptor PatternUnsupported { get; } = new(
        "HUI104",
        "Pattern is not supported",
        "{0} never judges a value: the pattern {1}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The matcher does not support this pattern, so every match of it says the value was not checked.");

    /// <summary>Gets HUI105: a control's declaration is wrong.</summary>
    internal static DiagnosticDescriptor InvalidControl { get; } = new(
        "HUI105",
        "Control declaration is wrong",
        "{0}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The control member of a layout declares a reusable control's properties, services, signals and content part.");

    /// <summary>Gets HUI106: a control holds itself.</summary>
    internal static DiagnosticDescriptor ControlCycle { get; } = new(
        "HUI106",
        "Control holds itself",
        "A control cannot hold itself, which would build without end: {0}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A control's layout uses the control, directly or through other controls.");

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
