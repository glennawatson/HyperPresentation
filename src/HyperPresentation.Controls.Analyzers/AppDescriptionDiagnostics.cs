// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.App.Description;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Analyzers;

/// <summary>The problems <c>app.ui.json</c> is reported for.</summary>
internal static class AppDescriptionDiagnostics
{
    /// <summary>The category of every problem.</summary>
    private const string Category = "HyperPresentation.App";

    /// <summary>Gets HUI200: the file is not JSON.</summary>
    internal static DiagnosticDescriptor NotJson { get; } = Error("HUI200", "app.ui.json is not JSON");

    /// <summary>Gets HUI201: a member nothing reads.</summary>
    internal static DiagnosticDescriptor UnknownMember { get; } = Error("HUI201", "app.ui.json member is unknown");

    /// <summary>Gets HUI202: a value of the wrong kind.</summary>
    internal static DiagnosticDescriptor WrongShape { get; } = Error("HUI202", "app.ui.json value is of the wrong kind");

    /// <summary>Gets HUI203: a required member is missing.</summary>
    internal static DiagnosticDescriptor Missing { get; } = Error("HUI203", "app.ui.json member is missing");

    /// <summary>Gets HUI204: a value no system accepts.</summary>
    internal static DiagnosticDescriptor BadValue { get; } = Error("HUI204", "app.ui.json value is not accepted");

    /// <summary>Gets HUI205: something is named twice.</summary>
    internal static DiagnosticDescriptor Duplicate { get; } = Error("HUI205", "app.ui.json names something twice");

    /// <summary>Gets HUI206: two settings cannot both hold.</summary>
    internal static DiagnosticDescriptor Contradiction { get; } = Error("HUI206", "app.ui.json settings contradict each other");

    /// <summary>Gets HUI207: a setting does nothing.</summary>
    internal static DiagnosticDescriptor NoEffect { get; } =
        new("HUI207", "app.ui.json setting has no effect", "{0}", Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

    /// <summary>Gets HUI208: the main layout is not in the project.</summary>
    internal static DiagnosticDescriptor NoLayout { get; } = Error("HUI208", "app.ui.json names a layout that is not there");

    /// <summary>Gets the descriptor of a kind of problem.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The descriptor.</returns>
    internal static DiagnosticDescriptor For(AppProblemKind kind) => kind switch
    {
        AppProblemKind.NotJson => NotJson,
        AppProblemKind.UnknownMember => UnknownMember,
        AppProblemKind.WrongShape => WrongShape,
        AppProblemKind.Missing => Missing,
        AppProblemKind.BadValue => BadValue,
        AppProblemKind.Duplicate => Duplicate,
        AppProblemKind.Contradiction => Contradiction,
        _ => NoEffect,
    };

    /// <summary>Makes an error.</summary>
    /// <param name="id">Its id.</param>
    /// <param name="title">Its title.</param>
    /// <returns>The descriptor.</returns>
    private static DiagnosticDescriptor Error(string id, string title) =>
        new(id, title, "{0}", Category, DiagnosticSeverity.Error, isEnabledByDefault: true);
}
