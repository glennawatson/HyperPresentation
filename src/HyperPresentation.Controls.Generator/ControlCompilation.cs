// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Threading;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Adds the declarations of the controls the layouts declare to a compilation, so a layout can be read against them. A generator
/// does not see what generators write, so without this a control could only be used from another project.
/// </summary>
internal static class ControlCompilation
{
    /// <summary>Adds each control's declaration and element members, unless the compilation has them already.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="controls">The controls.</param>
    /// <param name="token">Cancels the work.</param>
    /// <returns>The compilation with every control in it.</returns>
    internal static Compilation With(Compilation compilation, IReadOnlyList<ControlDeclaration> controls, CancellationToken token)
    {
        if (controls.Count == 0 || compilation is not CSharpCompilation csharp)
        {
            return compilation;
        }

        var options = csharp.SyntaxTrees.IsEmpty ? null : (CSharpParseOptions)csharp.SyntaxTrees[0].Options;
        var trees = new List<SyntaxTree>();
        foreach (var control in controls)
        {
            var hint = ControlWriter.HintName(control);
            if (Has(compilation, hint))
            {
                continue;
            }

            trees.Add(CSharpSyntaxTree.ParseText(ControlWriter.Write(control, compilation), options, hint, cancellationToken: token));
            trees.Add(CSharpSyntaxTree.ParseText(ElementWriter.Write(ControlWriter.Element(control)), options, $"{control.FullName}.Element.cs", cancellationToken: token));
            trees.Add(CSharpSyntaxTree.ParseText(Parts(control), options, $"{control.FullName}.Parts.cs", cancellationToken: token));
        }

        return trees.Count == 0 ? compilation : compilation.AddSyntaxTrees(trees);
    }

    /// <summary>Declares the properties the control's named elements become, so a layout can put elements in the panels among them.</summary>
    /// <param name="control">The control.</param>
    /// <returns>The source.</returns>
    private static string Parts(ControlDeclaration control)
    {
        using var code = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        _ = code.Append("namespace ").Append(control.Namespace).AppendLine(";").Append("partial class ").AppendLine(control.ClassName).AppendLine("{");
        foreach (var part in control.Parts)
        {
            if (Names.IsIdentifier(part.Name) && part.TypeName.Length > 0)
            {
                _ = code.Append("    public global::").Append(part.TypeName.IndexOf('.') < 0 ? KnownSymbols.ElementsNamespace : string.Empty).Append(part.TypeName)
                    .Append(' ').Append(part.Name).AppendLine(" => null!;");
            }
        }

        return code.AppendLine("}").ToString();
    }

    /// <summary>Gets whether a compilation holds a file the generator writes, as an analyzer's compilation does.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="hint">The file's name.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Has(Compilation compilation, string hint)
    {
        foreach (var tree in compilation.SyntaxTrees)
        {
            if (tree.FilePath.EndsWith(hint, System.StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
