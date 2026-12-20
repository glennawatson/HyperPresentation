// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using HyperPresentation.Controls.Generator.CodeGeneration;
using HyperPresentation.Core.Patterns;

namespace HyperPresentation.Controls.Generator;

/// <summary>Writes the C# of one pattern compiled ahead.</summary>
internal static class PatternWriter
{
    /// <summary>The namespace of the types named.</summary>
    private const string Patterns = "global::HyperPresentation.Core.Patterns.";

    /// <summary>Writes a property's body. A pattern with no finished table is compiled by the program as usual.</summary>
    /// <param name="model">The property.</param>
    /// <param name="token">Cancels the work.</param>
    /// <returns>The source.</returns>
    internal static string Write(PatternModel model, CancellationToken token)
    {
        var compiled = PatternCompiler.Compile(model.Pattern, token);
        var made = compiled.Problem.Length == 0 ? PatternTable.Create(compiled)?.Complete(token) : null;
        var holder = $"{model.Name}Prebuilt";
        using var writer = new SourceWriter();
        _ = writer.FileHeader()
            .OpenPartialType(model.Declaration)
            .Append(model.Modifiers).Append(' ').Append(Patterns).Append("TextPattern ").Append(model.Name).Append(" => ").Append(holder).Line(".Value;")
            .BlankLine()
            .OpenType($"private static class {holder}")
            .Append("internal static readonly ").Append(Patterns).Append("TextPattern Value = ");
        if (made is null)
        {
            _ = writer.Append(Patterns).Append("PatternCompiler.Compile(").Append(Names.Literal(model.Pattern)).Line(", global::System.Threading.CancellationToken.None);");
        }
        else
        {
            Made(writer, made);
        }

        return writer.CloseBlock().ClosePartialType(model.Declaration).ToString();
    }

    /// <summary>Writes the call that takes up a finished table.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="made">The table.</param>
    private static void Made(SourceWriter writer, PrebuiltPattern made)
    {
        _ = writer.Append(Patterns).Append("TextPattern.FromPrebuilt(new(").Indent().EndLine();
        _ = Array(writer, $"{Patterns}PatternStep", made.Steps, static step =>
            $"new(({Patterns}PatternOp){Number((int)step.Op)}, {Number(step.Value)}, {Number(step.First)}, {Number(step.Second)})").Line(",");
        _ = Array(writer, $"{Patterns}PatternSet", made.Sets, Set).Line(",");
        _ = Array(writer, "byte", made.Kinds, static kind => kind.ToString(CultureInfo.InvariantCulture)).Line(",");
        _ = Array(writer, "ulong", made.Masks, static mask => mask.ToString(CultureInfo.InvariantCulture)).Line(",");
        _ = Array(writer, "int", made.Next, Number).Line(",");
        _ = Array(writer, "bool", made.Accepts, static accepts => accepts ? "true" : "false").Line("));").Outdent();
    }

    /// <summary>Writes one set.</summary>
    /// <param name="set">The set.</param>
    /// <returns>The expression.</returns>
    private static string Set(PatternSet set)
    {
        using var writer = new SourceWriter();
        _ = writer.Append("new(").Append(set.Negated ? "true, " : "false, ");
        _ = Array(writer, $"{Patterns}PatternRange", set.Ranges, static range => $"new((char){Number(range.First)}, (char){Number(range.Last)})").Append(", ");
        return Array(writer, $"{Patterns}PatternCategory", set.Categories, static category => $"new({Number(category.Mask)}, {(category.Negated ? "true" : "false")})")
            .Append(')').ToString();
    }

    /// <summary>Writes an array.</summary>
    /// <typeparam name="T">The type of an item.</typeparam>
    /// <param name="writer">The writer.</param>
    /// <param name="type">The type as written.</param>
    /// <param name="items">The items.</param>
    /// <param name="written">Writes one.</param>
    /// <returns>The same writer, with the line still open.</returns>
    private static SourceWriter Array<T>(SourceWriter writer, string type, IReadOnlyList<T> items, Func<T, string> written)
    {
        _ = writer.Append("new ").Append(type).Append("[] {");
        for (var i = 0; i < items.Count; i++)
        {
            _ = writer.Append(' ').Append(written(items[i])).Append(',');
        }

        return writer.Append(" }");
    }

    /// <summary>Writes a whole number.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Its text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
