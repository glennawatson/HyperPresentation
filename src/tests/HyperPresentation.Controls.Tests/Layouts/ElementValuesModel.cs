// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Controls.PropertyEditing;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>Holds the values a layout can only bind, for the layouts that set every element property.</summary>
public sealed class ElementValuesModel : IDisposable
{
    /// <summary>The blocks in the block list.</summary>
    private const int BlockCount = 3;

    /// <summary>The bytes in one pixel.</summary>
    private const int BytesPerPixel = sizeof(uint);

    /// <summary>The sheets of the sheet view.</summary>
    private readonly ScriptedSource _sheets = new(BlockCount);

    /// <summary>Gets the blocks.</summary>
    public IBlockSource Blocks { get; } = new GateBlockSource([new("a"), new("b"), new("c")], BlockCount);

    /// <summary>Gets the canvas's picture.</summary>
    public ICanvasContent CanvasContent { get; } = new RecordingCanvasContent();

    /// <summary>Gets the canvas's accessible elements.</summary>
    public IAccessibleTree AccessibleTree { get; } = new RecordingAccessibleCanvas();

    /// <summary>Gets the image view's frames.</summary>
    public IFrameSource Frames { get; } = new StillFrames();

    /// <summary>Gets the icon of the tool button and menu item.</summary>
    public IToolIcon Icon { get; } = new PaintedIcon();

    /// <summary>Gets the key binding editor's registry.</summary>
    public KeyBindingRegistry Registry { get; } = new();

    /// <summary>Gets the object the property grid shows.</summary>
    public LayoutSettings Settings { get; } = new();

    /// <summary>Gets the editors of the property grid.</summary>
    public PropertyEditorSet Editors { get; } = new();

    /// <summary>Gets the media player's clock.</summary>
    public TimeProvider Time { get; } = new HandClock();

    /// <summary>Gets the media player's thread.</summary>
    public ISequencer Sequencer { get; } = new ContextSequencer(new());

    /// <summary>Gets the text field's edit handler.</summary>
    public TextEditHandler EditHandler { get; } = static (in _) => TextEditVerdict.Accept;

    /// <summary>Gets the sheets.</summary>
    public ISheetSource Sheets => _sheets;

    /// <summary>Gets the sheet view's renderer.</summary>
    public SheetRenderer Renderer { get; } = new(new FakeSurfaceFactory(static (width, height) => new FakeSurface((long)width * height * BytesPerPixel)));

    /// <summary>Gets the sheet view's overlay.</summary>
    public ISheetOverlay Overlay { get; } = new RecordingOverlay();

    /// <inheritdoc/>
    public void Dispose()
    {
        Renderer.Dispose();
        Registry.Dispose();
        _sheets.Dispose();
    }

    /// <summary>A frame source with one blank pixel.</summary>
    private sealed class StillFrames : IFrameSource
    {
        /// <inheritdoc/>
        public int FrameWidth => 1;

        /// <inheritdoc/>
        public int FrameHeight => 1;

        /// <inheritdoc/>
        public bool TryCopyFrame(Span<byte> destination) => false;
    }
}
