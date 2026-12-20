// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads which kind of element a class asks the generator to complete. A class lists <c>IGenerated</c> to ask, and the generic interface
/// it lists beside it gives the shape: <c>IRowView</c> for a view of rows, <c>IHorizontal</c> or <c>IPanel</c> for a panel that runs
/// across or down, and none of them for a plain element.
/// </summary>
internal static class GeneratedShapes
{
    /// <summary>The code of a class that asks for no members.</summary>
    internal const int None = -1;

    /// <summary>The code of a plain element.</summary>
    internal const int Plain = 0;

    /// <summary>The code of a panel of children that runs down.</summary>
    internal const int Column = 1;

    /// <summary>The code of a panel of children that runs across.</summary>
    internal const int Row = 2;

    /// <summary>The code of a scrolled view of rows.</summary>
    internal const int RowView = 3;

    /// <summary>The number the element writer gives a plain element.</summary>
    private const int PlainShape = 0;

    /// <summary>The number the element writer gives a panel of children.</summary>
    private const int ChildrenShape = 1;

    /// <summary>The number the element writer gives a scrolled view of rows.</summary>
    private const int RowsShape = 2;

    /// <summary>The namespace of the interfaces.</summary>
    private const string Namespace = "HyperPresentation.Controls.Elements";

    /// <summary>The name of the interface a class lists to ask for members.</summary>
    private const string HookName = "IGenerated";

    /// <summary>Gets whether an interface is the hook a class lists to ask for members.</summary>
    /// <param name="face">The interface.</param>
    /// <returns><see langword="true"/> for <c>IGenerated</c>.</returns>
    internal static bool IsHook(ITypeSymbol face) => face.Name == HookName && face.ContainingNamespace.ToDisplayString() == Namespace;

    /// <summary>Gets the shape code of a type that implements the hook.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The code, or <see cref="None"/> when the type does not implement <c>IGenerated</c>.</returns>
    internal static int Of(ITypeSymbol type)
    {
        var hooked = false;
        var panel = false;
        var across = false;
        var rows = false;
        foreach (var face in type.AllInterfaces)
        {
            if (face.ContainingNamespace.ToDisplayString() != Namespace)
            {
                continue;
            }

            hooked |= face.Name == HookName;
            panel |= face.Name == "IPanel";
            across |= face.Name == "IHorizontal";
            rows |= face.Name == "IRowView";
        }

        if (!hooked)
        {
            return None;
        }

        if (rows)
        {
            return RowView;
        }

        if (across)
        {
            return Row;
        }

        return panel ? Column : Plain;
    }

    /// <summary>Gets the shape code of a class whose own declaration lists the hook.</summary>
    /// <param name="declaration">The class declaration.</param>
    /// <param name="symbol">The class.</param>
    /// <param name="model">The semantic model of its tree.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The code, or <see cref="None"/> when this part of the class does not list the hook.</returns>
    internal static int Declared(ClassDeclarationSyntax declaration, ITypeSymbol symbol, SemanticModel model, CancellationToken token)
    {
        if (declaration.BaseList is not { } list)
        {
            return None;
        }

        foreach (var entry in list.Types)
        {
            if (model.GetTypeInfo(entry.Type, token).Type is { TypeKind: TypeKind.Interface } face && IsHook(face))
            {
                return Of(symbol);
            }
        }

        return None;
    }

    /// <summary>Gets the number the element writer uses for a shape code: 0 plain, 1 a panel of children, 2 a view of rows.</summary>
    /// <param name="code">The shape code.</param>
    /// <returns>The shape number.</returns>
    internal static int ElementShapeOf(int code) => code switch
    {
        Column or Row => ChildrenShape,
        RowView => RowsShape,
        _ => PlainShape,
    };

    /// <summary>Gets the number the element writer uses for a panel's direction: 0 vertical, 1 horizontal.</summary>
    /// <param name="code">The shape code.</param>
    /// <returns>1 for a panel that runs across, else 0.</returns>
    internal static int OrientationOf(int code) => code == Row ? 1 : 0;
}
