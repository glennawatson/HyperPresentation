// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using HyperPresentation.Controls.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Analyzers;

/// <summary>Finds what is wrong with a control's declaration: its own shape, the types it names, and a control that holds itself.</summary>
internal static class ControlAnalysis
{
    /// <summary>Reports the problems of the control a layout declares, when it declares one.</summary>
    /// <param name="file">The layout.</param>
    /// <param name="compilation">The compilation its types are in.</param>
    /// <param name="controls">Every control the project's layouts declare.</param>
    /// <param name="report">Takes each problem.</param>
    internal static void Check(LayoutFile file, Compilation compilation, IReadOnlyList<ControlDeclaration> controls, Action<Diagnostic> report)
    {
        var problems = new List<ControlProblem>();
        var control = ControlReader.Read(file, problems);
        var text = SourceText.From(file.Text);
        foreach (var problem in problems)
        {
            report(Diagnostic.Create(Diagnostics.InvalidControl, Place(file, text, problem.Span), problem.Message));
        }

        if (control is null)
        {
            return;
        }

        foreach (var member in control.Members)
        {
            var wrong = TypeProblem(compilation, member);
            if (wrong.Length > 0)
            {
                report(Diagnostic.Create(Diagnostics.InvalidControl, Place(file, text, member.Span), wrong));
            }
        }

        var cycle = Cycle(control, controls);
        if (cycle.Length > 0)
        {
            report(Diagnostic.Create(Diagnostics.ControlCycle, Place(file, text, default), cycle));
        }
    }

    /// <summary>Says what is wrong with a member's type or default.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="member">The member.</param>
    /// <returns>The problem, or empty.</returns>
    private static string TypeProblem(Compilation compilation, ControlMember member)
    {
        if (member.Type.Length == 0)
        {
            return string.Empty;
        }

        var type = ControlWriter.Resolve(compilation, member.Type);
        if (type is null)
        {
            return $"There is no type {member.Type}; write a C# keyword, \"command\" or a type's full name";
        }

        return ControlWriter.Default(type, member) is null ? $"The default of {member.Name} is not a {member.Type}" : string.Empty;
    }

    /// <summary>Finds a way from a control back to itself through the controls its tree holds.</summary>
    /// <param name="control">The control.</param>
    /// <param name="controls">Every control.</param>
    /// <returns>The way, or empty when there is none.</returns>
    private static string Cycle(ControlDeclaration control, IReadOnlyList<ControlDeclaration> controls)
    {
        var named = new Dictionary<string, ControlDeclaration>(StringComparer.Ordinal);
        foreach (var other in controls)
        {
            named[other.FullName] = other;
        }

        var way = new List<string> { control.FullName };
        return Walk(control, control.FullName, named, [], way) ? string.Join(" holds ", way) : string.Empty;
    }

    /// <summary>Follows the controls a control holds, looking for the one the walk began at.</summary>
    /// <param name="from">The control walked from.</param>
    /// <param name="start">The control the walk began at.</param>
    /// <param name="named">The controls by name.</param>
    /// <param name="seen">The controls already walked.</param>
    /// <param name="way">The names walked so far.</param>
    /// <returns><see langword="true"/> when the start is reached again.</returns>
    private static bool Walk(ControlDeclaration from, string start, Dictionary<string, ControlDeclaration> named, HashSet<string> seen, List<string> way)
    {
        foreach (var use in from.Uses)
        {
            if (use == start)
            {
                way.Add(use);
                return true;
            }

            if (!named.TryGetValue(use, out var next) || !seen.Add(use))
            {
                continue;
            }

            way.Add(use);
            if (Walk(next, start, named, seen, way))
            {
                return true;
            }

            way.RemoveAt(way.Count - 1);
        }

        return false;
    }

    /// <summary>Makes a place in a layout.</summary>
    /// <param name="file">The layout.</param>
    /// <param name="text">Its text.</param>
    /// <param name="span">The place in the text.</param>
    /// <returns>The location.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static Location Place(LayoutFile file, SourceText text, TextSpan span) => Location.Create(file.Path, span, text.Lines.GetLinePositionSpan(span));
}
