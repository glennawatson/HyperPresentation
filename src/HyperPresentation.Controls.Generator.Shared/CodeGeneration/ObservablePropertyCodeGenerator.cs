// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Models;

namespace HyperPresentation.Controls.Generator.CodeGeneration;

/// <summary>Writes the ReactiveUI.Primitives signals behind the observables a class declares.</summary>
internal static class ObservablePropertyCodeGenerator
{
    /// <summary>The method that completes every signal of a class.</summary>
    internal const string CompleteMethod = "CompleteObservables";

    /// <summary>The type of a signal, before its type argument.</summary>
    private const string SignalType = "global::ReactiveUI.Primitives.Signals.Signal<";

    /// <summary>Writes the other half of a class: a signal and a body for each observable, and the method that completes them.</summary>
    /// <param name="info">The class.</param>
    /// <returns>The source.</returns>
    internal static string Generate(ObservableClassInfo info)
    {
        using var writer = new SourceWriter();
        _ = writer.FileHeader().OpenPartialType(info.Declaration);
        foreach (var property in info.Properties)
        {
            Property(writer, property);
        }

        Completion(writer, info.Properties);
        return writer.ClosePartialType(info.Declaration).ToString();
    }

    /// <summary>Writes one observable and its signal.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="property">The observable.</param>
    private static void Property(SourceWriter writer, ObservablePropertyInfo property) =>
        _ = writer.Append("/// <summary>Publishes to <see cref=\"").Append(property.Name).Line("\"/>.</summary>")
            .GeneratedField()
            .Append("private readonly ").Append(SignalType).Append(property.ValueType).Append("> ").Append(Field(property)).Line(" = new();")
            .BlankLine()
            .GeneratedMember()
            .Append(property.Modifiers).Append(" global::System.IObservable<").Append(property.ValueType).Append("> ").Append(property.Name).Append(" => ").Statement(Field(property))
            .BlankLine();

    /// <summary>Writes the method that completes the signals.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="properties">The observables.</param>
    private static void Completion(SourceWriter writer, ObservablePropertyInfo[] properties)
    {
        _ = writer.Summary("Completes every observable and lets go of those who follow them. Call it as the object is disposed; a second call does nothing.")
            .GeneratedMember()
            .Append("private void ").Append(CompleteMethod).Append("()").OpenBody()
            .If($"{Field(properties[0])}.IsDisposed")
            .Line("return;")
            .CloseBlock()
            .BlankLine();
        foreach (var property in properties)
        {
            // Disposing a signal lets its followers go without telling them, so it is completed first.
            _ = writer.Append(Field(property)).Line(".OnCompleted();")
                .Append(Field(property)).Line(".Dispose();");
        }

        _ = writer.CloseBlock();
    }

    /// <summary>Names the signal of an observable.</summary>
    /// <param name="property">The observable.</param>
    /// <returns>The field, such as <c>_keyDown</c> for <c>KeyDown</c>.</returns>
    private static string Field(ObservablePropertyInfo property) => $"_{Names.Camel(property.Name)}";
}
