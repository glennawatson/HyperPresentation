// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using HyperPresentation.Controls.Generator.Pooling;
using HyperPresentation.Icons;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes the element members of one marked class as ordinary, documented source that the project's analyzers check like any other
/// file, so rules such as "dispose every disposable field" see the generated <c>Dispose</c>.
/// </summary>
internal static class ElementWriter
{
    /// <summary>The shape of a panel of children.</summary>
    internal const int ChildrenShape = 1;

    /// <summary>The shape of a scrolled view of rows.</summary>
    internal const int RowsShape = 2;

    /// <summary>The file header every source file in the repository carries.</summary>
    private const string Header = """
        // Copyright (c) Glenn Watson and Contributors. All rights reserved.
        // Glenn Watson and Contributors licenses this file to you under the MIT license.
        // See the LICENSE file in the project root for full license information.

        """;

    /// <summary>The members every element has.</summary>
    private const string Common = """
            /// <summary>The settings every element keeps.</summary>
            private readonly ElementState _elementState = new();

            /// <inheritdoc/>
            public ElementState ElementState => _elementState;

            /// <inheritdoc/>
            public string Name
            {
                get => _elementState.Name;
                init => _elementState.Name = ElementChanges.OrEmpty(value);
            }

            /// <inheritdoc/>
            public bool IsEnabled
            {
                get => _elementState.IsEnabled;
                set => _elementState.IsEnabled = ElementChanges.Paint(this, _elementState.IsEnabled, value);
            }

            /// <inheritdoc/>
            public bool IsVisible
            {
                get => _elementState.IsVisible;
                set => _elementState.IsVisible = ElementChanges.Visibility(this, _elementState.IsVisible, value);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0.0, double.PositiveInfinity)]
            public double Width
            {
                get => _elementState.Width;
                set => _elementState.Width = ElementChanges.Layout(this, _elementState.Width, value);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0.0, double.PositiveInfinity)]
            public double Height
            {
                get => _elementState.Height;
                set => _elementState.Height = ElementChanges.Layout(this, _elementState.Height, value);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0.0, double.PositiveInfinity)]
            public double Grow
            {
                get => _elementState.Grow;
                set => _elementState.Grow = ElementChanges.Layout(this, _elementState.Grow, double.IsFinite(value) ? Math.Max(0, value) : 0);
            }

            /// <inheritdoc/>
            public DockSide Dock
            {
                get => _elementState.Dock;
                set => _elementState.Dock = ElementChanges.Layout(this, _elementState.Dock, value);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0.0, 1.0)]
            public double Opacity
            {
                get => _elementState.Opacity;
                set => _elementState.Opacity = ElementChanges.Paint(this, _elementState.Opacity, ElementChanges.Share(value));
            }

            /// <inheritdoc/>
            public double OffsetX
            {
                get => _elementState.OffsetX;
                set => _elementState.OffsetX = ElementChanges.Layout(this, _elementState.OffsetX, double.IsFinite(value) ? value : 0);
            }

            /// <inheritdoc/>
            public double OffsetY
            {
                get => _elementState.OffsetY;
                set => _elementState.OffsetY = ElementChanges.Layout(this, _elementState.OffsetY, double.IsFinite(value) ? value : 0);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.Localizable(true)]
            public string ToolTip
            {
                get => _elementState.ToolTip;
                set => _elementState.ToolTip = ElementChanges.Paint(this, _elementState.ToolTip, ElementChanges.OrEmpty(value));
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.Localizable(true)]
            public string AccessibleName
            {
                get => _elementState.Hints.Name;
                set => _elementState.Hints = ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { Name = ElementChanges.OrEmpty(value) });
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.Localizable(true)]
            public string AccessibleDescription
            {
                get => _elementState.Hints.Description;
                set => _elementState.Hints = ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { Description = ElementChanges.OrEmpty(value) });
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.Localizable(true)]
            public string AccessibleHint
            {
                get => _elementState.Hints.Hint;
                set => _elementState.Hints = ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { Hint = ElementChanges.OrEmpty(value) });
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0, 6)]
            public int AccessibleHeadingLevel
            {
                get => _elementState.Hints.HeadingLevel;
                set => _elementState.Hints = ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { HeadingLevel = Math.Clamp(value, 0, 6) });
            }

            /// <inheritdoc/>
            public AccessibleLandmark AccessibleLandmark
            {
                get => _elementState.Hints.Landmark;
                set => _elementState.Hints = ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { Landmark = value });
            }

            /// <inheritdoc/>
            public bool IsDecorative
            {
                get => _elementState.Hints.IsDecorative;
                set => _elementState.Hints = ElementChanges.Layout(this, _elementState.Hints, _elementState.Hints with { IsDecorative = value });
            }

            /// <inheritdoc/>
            public bool AnnouncesChanges
            {
                get => _elementState.Hints.AnnouncesChanges;
                set => _elementState.Hints = ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { AnnouncesChanges = value });
            }

            /// <inheritdoc/>
            public string Style
            {
                get => _elementState.Style;
                set => _elementState.Style = ElementChanges.Paint(this, _elementState.Style, ElementChanges.OrEmpty(value));
            }

            /// <inheritdoc/>
            public Menu? ContextMenu
            {
                get => _elementState.ContextMenu;
                set => _elementState.ContextMenu = value;
            }

            /// <inheritdoc/>
            public IElement? Parent => _elementState.Parent;

            /// <inheritdoc/>
            public LayoutRect Bounds => _elementState.Bounds;

        """;

    /// <summary>The members of a panel of children.</summary>
    private const string Children = """
            /// <inheritdoc/>
            public PanelState PanelState => _panelState;

            /// <inheritdoc/>
            public Orientation Orientation => _panelState.Orientation;

            /// <inheritdoc/>
            public IReadOnlyList<IElement> Children => _panelState.Children;

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0.0, double.PositiveInfinity)]
            public double Spacing
            {
                get => _panelState.Spacing;
                set => _panelState.Spacing = ElementChanges.Layout(this, _panelState.Spacing, value);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0.0, double.PositiveInfinity)]
            public double Padding
            {
                get => _panelState.Padding;
                set => _panelState.Padding = ElementChanges.Layout(this, _panelState.Padding, value);
            }

        """;

    /// <summary>The members of a scrolled view of rows.</summary>
    private const string Rows = """
            /// <inheritdoc/>
            public RowViewState RowViewState => _rowViewState;

            /// <inheritdoc/>
            public int VisibleRows
            {
                get => _rowViewState.VisibleRows;
                set => _rowViewState.VisibleRows = ElementChanges.Layout(this, _rowViewState.VisibleRows, Math.Max(1, value));
            }

            /// <inheritdoc/>
            public ScrollBarVisibility BarVisibility
            {
                get => _rowViewState.BarVisibility;
                set => _rowViewState.BarVisibility = ElementChanges.Layout(this, _rowViewState.BarVisibility, value);
            }

            /// <inheritdoc/>
            public double ScrollStep
            {
                get => _rowViewState.ScrollStep;
                set => _rowViewState.ScrollStep = double.IsFinite(value) ? Math.Max(0, value) : 0;
            }

            /// <inheritdoc/>
            public double ThumbSize
            {
                get => _rowViewState.ThumbSize;
                set => _rowViewState.ThumbSize = ElementChanges.Layout(this, _rowViewState.ThumbSize, double.IsFinite(value) ? Math.Max(0, value) : 0);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DefaultValue(true)]
            public bool FollowsSelection
            {
                get => _rowViewState.FollowsSelection;
                set => _rowViewState.FollowsSelection = value;
            }

        """;

    /// <summary>The methods of a panel of children.</summary>
    private const string ChildMethods = """

            /// <inheritdoc/>
            public void Add(IElement child) => Panels.Add(this, child);

            /// <inheritdoc/>
            public bool Remove(IElement child) => Panels.Remove(this, child);

        """;

    /// <summary>The forward of a paint-only field change.</summary>
    private const string SetPaint = """

            /// <summary>Sets a field and asks for a new frame when it changed.</summary>
            /// <typeparam name="T">The field's type.</typeparam>
            /// <param name="field">The field.</param>
            /// <param name="value">The new value.</param>
            /// <returns><see langword="true"/> when the value changed.</returns>
            private bool SetPaint<T>(ref T field, T value) => ElementChanges.SetPaint(this, ref field, value);

        """;

    /// <summary>The forward of a field change that can move elements.</summary>
    private const string SetLayout = """

            /// <summary>Sets a field and asks for new layout when it changed.</summary>
            /// <typeparam name="T">The field's type.</typeparam>
            /// <param name="field">The field.</param>
            /// <param name="value">The new value.</param>
            /// <returns><see langword="true"/> when the value changed.</returns>
            private bool SetLayout<T>(ref T field, T value) => ElementChanges.SetLayout(this, ref field, value);

        """;

    /// <summary>
    /// Writes the generated-code attribute, and the exclusion from code coverage, before each member in a block of members. The class is
    /// partial and has hand-written parts, so the attributes go on each generated member and never on the class, which would hide the
    /// hand-written code from coverage. A field takes only the generated-code attribute, as the exclusion does not apply to a field.
    /// </summary>
    /// <param name="block">Members, each after its documentation, indented four spaces.</param>
    /// <returns>The block with the attributes before each member.</returns>
    internal static string Mark(string block)
    {
        var lines = block.Split('\n');
        using var marked = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        var documented = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var isDocumentation = line.StartsWith("    ///", StringComparison.Ordinal);
            if (documented && !isDocumentation)
            {
                _ = marked.Append(line.StartsWith("    private readonly ", StringComparison.Ordinal) ? GeneratedMarks.FieldLines("    ") : GeneratedMarks.MemberLines("    "));
            }

            documented = isDocumentation;
            _ = marked.Append(line);
            if (i < lines.Length - 1)
            {
                _ = marked.Append('\n');
            }
        }

        return marked.ToString();
    }

    /// <summary>Writes the members of one element.</summary>
    /// <param name="model">The element.</param>
    /// <returns>The source.</returns>
    internal static string Write(ElementModel model)
    {
        using var text = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        _ = text.Append("// <auto-generated/>\n").Append(Header)
            .AppendLine("#nullable enable")
            .AppendLine()
            .AppendLine("using System;")
            .Append(model.Shape == ChildrenShape ? "using System.Collections.Generic;\n" : string.Empty)
            .AppendLine("using HyperPresentation.Controls.Elements;")
            .AppendLine("using HyperPresentation.Core.Layout;")
            .AppendLine();
        if (!string.IsNullOrEmpty(model.Namespace))
        {
            _ = text.Append("namespace ").Append(model.Namespace).AppendLine(";").AppendLine();
        }

        _ = text.Append("/// <content>The element members of <see cref=\"").Append(model.Name).AppendLine("\"/>, written by the build.</content>")
            .Append("public partial class ").Append(model.Name).Append(" : ").AppendLine(Interface(model.Shape))
            .AppendLine("{");
        AppendFields(text, model);
        _ = text.Append(Mark(Common)).AppendLine().Append(model.Shape switch
        {
            ChildrenShape => Mark(Children),
            RowsShape => Mark(Rows),
            _ => string.Empty,
        });
        if (model.Shape is ChildrenShape or RowsShape)
        {
            _ = text.AppendLine();
        }

        AppendMethods(text, model);
        return text.AppendLine("}").ToString();
    }

    /// <summary>Names the interface of an element shape.</summary>
    /// <param name="shape">The shape.</param>
    /// <returns>The interface.</returns>
    private static string Interface(int shape) => shape switch
    {
        ChildrenShape => "IPanel",
        RowsShape => "IRowView",
        _ => "IElement",
    };

    /// <summary>Writes the state fields of a panel or a row view; the element's own field comes with the common members.</summary>
    /// <param name="text">The source so far.</param>
    /// <param name="model">The element.</param>
    private static void AppendFields(PooledStringBuilder text, ElementModel model)
    {
        if (model.Shape == ChildrenShape)
        {
            _ = text.AppendLine("    /// <summary>The panel's direction, children and spacing.</summary>")
                .Append(GeneratedMarks.FieldLines("    "))
                .Append("    private readonly PanelState _panelState = new(Orientation.").Append(model.Orientation == 1 ? "Horizontal" : "Vertical").AppendLine(");")
                .AppendLine();
        }
        else if (model.Shape == RowsShape)
        {
            _ = text.AppendLine("    /// <summary>The view's rows, scroll and pointer.</summary>")
                .Append(GeneratedMarks.FieldLines("    "))
                .AppendLine("    private readonly RowViewState _rowViewState = new();")
                .AppendLine();
        }
    }

    /// <summary>Writes the methods: invalidating, disposing, a panel's children, and the private forwards the class uses.</summary>
    /// <param name="text">The source so far.</param>
    /// <param name="model">The element.</param>
    private static void AppendMethods(PooledStringBuilder text, ElementModel model)
    {
        _ = text.AppendLine("    /// <inheritdoc/>")
            .Append(GeneratedMarks.MemberLines("    "))
            .AppendLine("    public void Invalidate(bool layout) => ElementChanges.Invalidate(this, layout);")
            .AppendLine()
            .AppendLine("    /// <inheritdoc/>")
            .Append(GeneratedMarks.MemberLines("    "))
            .AppendLine("    public void Dispose()")
            .AppendLine("    {");
        var panel = model.Shape == ChildrenShape;
        _ = text.AppendLine("        if (_elementState.Retire())")
            .AppendLine("        {")
            .AppendLine("            _elementState.ContextMenu?.Dispose();")
            .Append(panel ? "            Panels.DisposeChildren(this);\n" : string.Empty)
            .Append(model.Uses.Release ? "            Release();\n" : string.Empty)
            .AppendLine("        }");

        // A sealed class has no finalizer to skip, and the analyzers flag the call there.
        _ = text.Append(model.Uses.Sealed ? string.Empty : "\n        GC.SuppressFinalize(this);\n")
            .AppendLine("    }")
            .Append(panel ? Mark(ChildMethods) : string.Empty)
            .Append(model.Uses.SetPaint ? Mark(SetPaint) : string.Empty)
            .Append(model.Uses.SetLayout ? Mark(SetLayout) : string.Empty);
    }
}
