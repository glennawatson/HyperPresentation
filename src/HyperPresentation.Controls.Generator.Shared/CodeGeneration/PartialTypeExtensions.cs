// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using HyperPresentation.Controls.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace HyperPresentation.Controls.Generator.CodeGeneration;

/// <summary>Reads and writes the partial declarations that reach a type.</summary>
internal static class PartialTypeExtensions
{
    /// <summary>Writes partial declarations.</summary>
    /// <param name="writer">The writer.</param>
    extension(SourceWriter writer)
    {
        /// <summary>Opens the declarations that reach a type.</summary>
        /// <param name="declaration">The declarations.</param>
        /// <returns>The writer, inside the type.</returns>
        internal SourceWriter OpenPartialType(PartialTypeDeclaration declaration)
        {
            _ = writer.FileNamespace(declaration.Namespace);
            foreach (var header in declaration.TypeHeaders)
            {
                _ = writer.OpenType(header);
            }

            return writer;
        }

        /// <summary>Closes the declarations that reach a type.</summary>
        /// <param name="declaration">The declarations.</param>
        /// <returns>The writer.</returns>
        internal SourceWriter ClosePartialType(PartialTypeDeclaration declaration)
        {
            for (var i = 0; i < declaration.TypeHeaders.Length; i++)
            {
                _ = writer.CloseBlock();
            }

            return writer;
        }
    }

    /// <summary>Reads the partial declarations that reach a type.</summary>
    /// <param name="declaration">One of the type's declarations.</param>
    extension(TypeDeclarationSyntax declaration)
    {
        /// <summary>Describes the declarations, outermost first.</summary>
        /// <param name="symbol">The type, or a member of it.</param>
        /// <returns>The declarations.</returns>
        internal PartialTypeDeclaration DescribePartial(ISymbol symbol)
        {
            var headers = new Stack<string>();
            for (var current = declaration; current is not null; current = current.Parent as TypeDeclarationSyntax)
            {
                var kind = current is RecordDeclarationSyntax record ? $"record {record.ClassOrStructKeyword.Text}".TrimEnd() : current.Keyword.Text;
                headers.Push($"partial {kind} {current.Identifier.Text}{current.TypeParameterList}");
            }

            var space = symbol.ContainingNamespace;
            return new(space.IsGlobalNamespace ? string.Empty : space.ToDisplayString(), headers.ToArray());
        }
    }
}
