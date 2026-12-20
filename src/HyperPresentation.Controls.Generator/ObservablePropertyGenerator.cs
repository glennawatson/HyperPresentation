// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Generator.CodeGeneration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes each observable a class declares as <c>public partial IObservable&lt;T&gt; Name { get; }</c>: the ReactiveUI.Primitives signal
/// the class publishes to, the body that gives it, and one method that completes them all.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ObservablePropertyGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var classes = context.SyntaxProvider
            .CreateSyntaxProvider(static (node, _) => ObservablePropertyReader.IsCandidate(node), ObservablePropertyReader.Read)
            .Where(static info => info is not null)
            .Select(static (info, _) => info!)
            .WithTrackingName("ObservableProperties");

        context.RegisterSourceOutput(classes, static (output, info) => output.AddSource(info.HintName, SourceText.From(ObservablePropertyCodeGenerator.Generate(info), Encoding.UTF8)));
    }
}
