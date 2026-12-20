// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.CodeGeneration;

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
            public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged
            {
                add => _elementState.PropertyChanged += value;
                remove => _elementState.PropertyChanged -= value;
            }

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
                set => ElementChanges.Paint(this, _elementState.IsEnabled, value, static (e, v) => e._elementState.IsEnabled = v);
            }

            /// <inheritdoc/>
            public bool IsVisible
            {
                get => _elementState.IsVisible;
                set => ElementChanges.Visibility(this, value);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0.0, double.PositiveInfinity)]
            public double Width
            {
                get => _elementState.Width;
                set => ElementChanges.Layout(this, _elementState.Width, value, static (e, v) => e._elementState.Width = v);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0.0, double.PositiveInfinity)]
            public double Height
            {
                get => _elementState.Height;
                set => ElementChanges.Layout(this, _elementState.Height, value, static (e, v) => e._elementState.Height = v);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0.0, double.PositiveInfinity)]
            public double Grow
            {
                get => _elementState.Grow;
                set => ElementChanges.Layout(this, _elementState.Grow, double.IsFinite(value) ? Math.Max(0, value) : 0, static (e, v) => e._elementState.Grow = v);
            }

            /// <inheritdoc/>
            public DockSide Dock
            {
                get => _elementState.Dock;
                set => ElementChanges.Layout(this, _elementState.Dock, value, static (e, v) => e._elementState.Dock = v);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0.0, 1.0)]
            public double Opacity
            {
                get => _elementState.Opacity;
                set => ElementChanges.Paint(this, _elementState.Opacity, ElementChanges.Share(value), static (e, v) => e._elementState.Opacity = v);
            }

            /// <inheritdoc/>
            public double OffsetX
            {
                get => _elementState.OffsetX;
                set => ElementChanges.Layout(this, _elementState.OffsetX, double.IsFinite(value) ? value : 0, static (e, v) => e._elementState.OffsetX = v);
            }

            /// <inheritdoc/>
            public double OffsetY
            {
                get => _elementState.OffsetY;
                set => ElementChanges.Layout(this, _elementState.OffsetY, double.IsFinite(value) ? value : 0, static (e, v) => e._elementState.OffsetY = v);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.Localizable(true)]
            public string ToolTip
            {
                get => _elementState.ToolTip;
                set => ElementChanges.Paint(this, _elementState.ToolTip, ElementChanges.OrEmpty(value), static (e, v) => e._elementState.ToolTip = v);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.Localizable(true)]
            public string AccessibleName
            {
                get => _elementState.Hints.Name;
                set => ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { Name = ElementChanges.OrEmpty(value) }, static (e, v) => e._elementState.Hints = v);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.Localizable(true)]
            public string AccessibleDescription
            {
                get => _elementState.Hints.Description;
                set => ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { Description = ElementChanges.OrEmpty(value) }, static (e, v) => e._elementState.Hints = v);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.Localizable(true)]
            public string AccessibleHint
            {
                get => _elementState.Hints.Hint;
                set => ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { Hint = ElementChanges.OrEmpty(value) }, static (e, v) => e._elementState.Hints = v);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0, 6)]
            public int AccessibleHeadingLevel
            {
                get => _elementState.Hints.HeadingLevel;
                set => ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { HeadingLevel = Math.Clamp(value, 0, 6) }, static (e, v) => e._elementState.Hints = v);
            }

            /// <inheritdoc/>
            public AccessibleLandmark AccessibleLandmark
            {
                get => _elementState.Hints.Landmark;
                set => ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { Landmark = value }, static (e, v) => e._elementState.Hints = v);
            }

            /// <inheritdoc/>
            public bool IsDecorative
            {
                get => _elementState.Hints.IsDecorative;
                set => ElementChanges.Layout(this, _elementState.Hints, _elementState.Hints with { IsDecorative = value }, static (e, v) => e._elementState.Hints = v);
            }

            /// <inheritdoc/>
            public bool AnnouncesChanges
            {
                get => _elementState.Hints.AnnouncesChanges;
                set => ElementChanges.Paint(this, _elementState.Hints, _elementState.Hints with { AnnouncesChanges = value }, static (e, v) => e._elementState.Hints = v);
            }

            /// <inheritdoc/>
            public string Style
            {
                get => _elementState.Style;
                set => ElementChanges.Paint(this, _elementState.Style, ElementChanges.OrEmpty(value), static (e, v) => e._elementState.Style = v);
            }

            /// <inheritdoc/>
            public Menu? ContextMenu
            {
                get => _elementState.ContextMenu;
                set => ElementChanges.Value(this, _elementState.ContextMenu, value, static (e, v) => e._elementState.ContextMenu = v);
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
                set => ElementChanges.Layout(this, _panelState.Spacing, value, static (e, v) => e._panelState.Spacing = v);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DataAnnotations.Range(0.0, double.PositiveInfinity)]
            public double Padding
            {
                get => _panelState.Padding;
                set => ElementChanges.Layout(this, _panelState.Padding, value, static (e, v) => e._panelState.Padding = v);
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
                set => ElementChanges.Layout(this, _rowViewState.VisibleRows, Math.Max(1, value), static (e, v) => e._rowViewState.VisibleRows = v);
            }

            /// <inheritdoc/>
            public ScrollBarVisibility BarVisibility
            {
                get => _rowViewState.BarVisibility;
                set => ElementChanges.Layout(this, _rowViewState.BarVisibility, value, static (e, v) => e._rowViewState.BarVisibility = v);
            }

            /// <inheritdoc/>
            public double ScrollStep
            {
                get => _rowViewState.ScrollStep;
                set => ElementChanges.Value(this, _rowViewState.ScrollStep, double.IsFinite(value) ? Math.Max(0, value) : 0, static (e, v) => e._rowViewState.ScrollStep = v);
            }

            /// <inheritdoc/>
            public double ThumbSize
            {
                get => _rowViewState.ThumbSize;
                set => ElementChanges.Layout(this, _rowViewState.ThumbSize, double.IsFinite(value) ? Math.Max(0, value) : 0, static (e, v) => e._rowViewState.ThumbSize = v);
            }

            /// <inheritdoc/>
            [global::System.ComponentModel.DefaultValue(true)]
            public bool FollowsSelection
            {
                get => _rowViewState.FollowsSelection;
                set => ElementChanges.Value(this, _rowViewState.FollowsSelection, value, static (e, v) => e._rowViewState.FollowsSelection = v);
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

            /// <summary>Sets a field. When it changed, asks for a new frame and raises <see cref="PropertyChanged"/>.</summary>
            /// <typeparam name="T">The field's type.</typeparam>
            /// <param name="field">The field.</param>
            /// <param name="value">The new value.</param>
            /// <param name="propertyName">The name of the property that shows the field, which the compiler fills in inside its setter.</param>
            /// <returns><see langword="true"/> when the value changed.</returns>
            private bool SetPaint<T>(ref T field, T value, [global::System.Runtime.CompilerServices.CallerMemberName] string propertyName = "") =>
                ElementChanges.SetPaint(this, ref field, value, propertyName);

            """;

    /// <summary>The forward of a field change that can move elements.</summary>
    private const string SetLayout = """

            /// <summary>Sets a field. When it changed, asks for new layout and raises <see cref="PropertyChanged"/>.</summary>
            /// <typeparam name="T">The field's type.</typeparam>
            /// <param name="field">The field.</param>
            /// <param name="value">The new value.</param>
            /// <param name="propertyName">The name of the property that shows the field, which the compiler fills in inside its setter.</param>
            /// <returns><see langword="true"/> when the value changed.</returns>
            private bool SetLayout<T>(ref T field, T value, [global::System.Runtime.CompilerServices.CallerMemberName] string propertyName = "") =>
                ElementChanges.SetLayout(this, ref field, value, propertyName);

            """;

    /// <summary>The forward of a field change that needs no new frame.</summary>
    private const string SetValue = """

            /// <summary>Sets a field that changes neither how the element looks nor where it is, and raises <see cref="PropertyChanged"/> when it changed.</summary>
            /// <typeparam name="T">The field's type.</typeparam>
            /// <param name="field">The field.</param>
            /// <param name="value">The new value.</param>
            /// <param name="propertyName">The name of the property that shows the field, which the compiler fills in inside its setter.</param>
            /// <returns><see langword="true"/> when the value changed.</returns>
            private bool SetValue<T>(ref T field, T value, [global::System.Runtime.CompilerServices.CallerMemberName] string propertyName = "") =>
                ElementChanges.SetValue(this, ref field, value, propertyName);

            """;

    /// <summary>Writes the members of one element.</summary>
    /// <param name="model">The element.</param>
    /// <returns>The source.</returns>
    internal static string Write(ElementModel model)
    {
        using var writer = new SourceWriter();
        _ = writer.Line("// <auto-generated/>").Lines(Header).Line("#nullable enable").BlankLine()
            .Using("System");
        if (model.Shape == ChildrenShape)
        {
            _ = writer.Using("System.Collections.Generic");
        }

        _ = writer.Using("HyperPresentation.Controls.Elements")
            .Using("HyperPresentation.Core.Layout")
            .BlankLine()
            .FileNamespace(model.Namespace)
            .Append("/// <content>The element members of <see cref=\"").Append(model.Name).Line("\"/>, written by the build.</content>")
            .OpenType($"public partial class {model.Name} : {Interface(model.Shape)}");
        Fields(writer, model);
        _ = writer.GeneratedMembers(Common).BlankLine();
        if (model.Shape is ChildrenShape or RowsShape)
        {
            _ = writer.GeneratedMembers(model.Shape == ChildrenShape ? Children : Rows).BlankLine();
        }

        Methods(writer, model);
        _ = writer.CloseBlock();
        ObservableWriter.Append(writer, model.Name, model.Observables);
        return writer.ToString();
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
    /// <param name="writer">The writer.</param>
    /// <param name="model">The element.</param>
    private static void Fields(SourceWriter writer, ElementModel model)
    {
        if (model.Shape == ChildrenShape)
        {
            _ = writer.Summary("The panel's direction, children and spacing.")
                .GeneratedField()
                .Append("private readonly PanelState _panelState = new(Orientation.").Append(model.Orientation == 1 ? "Horizontal" : "Vertical").Line(");")
                .BlankLine();
        }
        else if (model.Shape == RowsShape)
        {
            _ = writer.Summary("The view's rows, scroll and pointer.")
                .GeneratedField()
                .Line("private readonly RowViewState _rowViewState = new();")
                .BlankLine();
        }
    }

    /// <summary>Writes the methods: invalidating, disposing, a panel's children, and the private forwards the class uses.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="model">The element.</param>
    private static void Methods(SourceWriter writer, ElementModel model)
    {
        _ = writer.InheritDoc()
            .GeneratedMember()
            .Line("public void Invalidate(bool layout) => ElementChanges.Invalidate(this, layout);")
            .BlankLine()
            .InheritDoc()
            .GeneratedMember()
            .Append("public void Dispose()").OpenBody();
        Disposal(writer, model);
        _ = writer.CloseBlock()
            .GeneratedMembers(model.Shape == ChildrenShape ? ChildMethods : string.Empty)
            .GeneratedMembers(model.Uses.SetPaint ? SetPaint : string.Empty)
            .GeneratedMembers(model.Uses.SetLayout ? SetLayout : string.Empty)
            .GeneratedMembers(model.Uses.SetValue ? SetValue : string.Empty);
    }

    /// <summary>Writes what disposing an element does.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="model">The element.</param>
    private static void Disposal(SourceWriter writer, ElementModel model)
    {
        _ = writer.If("_elementState.Retire()");
        if (model.Shape == ChildrenShape)
        {
            _ = writer.Statement("Panels.DisposeChildren(this)");
        }

        if (model.Uses.Release)
        {
            _ = writer.Statement("Release()");
        }

        if (model.Uses.Observes)
        {
            _ = writer.Append(ObservablePropertyCodeGenerator.CompleteMethod).Line("();");
        }

        _ = writer.Statement("_elementState.ContextMenu?.Dispose()").CloseBlock();

        // A sealed class has no finalizer to skip, and the analyzers flag the call there.
        if (!model.Uses.Sealed)
        {
            _ = writer.BlankLine().Statement("GC.SuppressFinalize(this)");
        }
    }
}
