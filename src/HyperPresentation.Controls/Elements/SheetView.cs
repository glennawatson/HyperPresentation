// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A scrolling, zooming view of an app's sheets, such as the pages of a document. The view lays the sheets out, scrolls them by the
/// wheel, the keys, the scroll bars and a drag, zooms them by Control with the wheel or the keys around the point held still, and
/// asks the shared <see cref="SheetRenderer"/> for the tiles in view and around it, showing a preview and then the last sharp scale
/// until they arrive. The app only renders sheet regions through its <see cref="ISheetSource"/>, and draws over sheets through an
/// <see cref="ISheetOverlay"/>.
/// </summary>
[DebuggerDisplay("SheetView {Name}: sheet {CurrentSheet} at {Zoom}")]
public sealed partial class SheetView : IAccessibleParts, IGenerated
{
    /// <summary>The least zoom.</summary>
    private const double LeastZoom = 0.05;

    /// <summary>The most zoom.</summary>
    private const double MostZoom = 64;

    /// <summary>Signals each zoom the user makes.</summary>
    private readonly Signal<double> _zoomChanged = new();

    /// <summary>Signals each sheet the user scrolls to.</summary>
    private readonly Signal<int> _sheetChanged = new();

    /// <summary>Signals each place at the top of the view.</summary>
    private readonly Signal<SheetSpot> _spotChanged = new();

    /// <summary>Signals each point on a sheet the user clicks.</summary>
    private readonly Signal<SheetPoint> _clicked = new();

    /// <summary>Signals each point a context menu is asked for, before it opens.</summary>
    private readonly Signal<SheetPoint> _contextRequested = new();

    /// <summary>Signals each span the user drags over the sheets while choosing.</summary>
    private readonly Signal<SheetSpan> _spanChosen = new();

    /// <summary>Signals each point the pointer moves over while nothing is dragged.</summary>
    private readonly Signal<SheetPoint> _hovered = new();

    /// <summary>Signals the scroll speed when the view stops scrolling by itself.</summary>
    private readonly Signal<double> _scrollSpeedChanged = new();

    /// <summary>Follows the renderer's finished tiles and what it is told to forget.</summary>
    private MultipleDisposable? _arrivals;

    /// <summary>The zoom.</summary>
    private double _zoom = 1;

    /// <summary>The sheet in the middle of the view.</summary>
    private int _sheet;

    /// <summary>Gets the least zoom, a twentieth.</summary>
    public static double MinZoom => LeastZoom;

    /// <summary>Gets the most zoom, sixty-four times.</summary>
    public static double MaxZoom => MostZoom;

    /// <summary>Gets or sets the sheets shown, or <see langword="null"/> for none. A new source starts at its first sheet.</summary>
    public ISheetSource? Source
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            ScrollX = 0;
            ScrollY = 0;
            _ = SetValue(ref _sheet, 0, nameof(CurrentSheet));
            PendingSheet = IsRightToLeft ? 0 : PendingSheet;
            Layout.Forget();
            _ = Client.Advance();
            Invalidate(true);
            ElementState.RaisePropertyChanged(this, nameof(Source));
        }
    }

    /// <summary>Gets or sets the renderer whose threads and cache the view's tiles come from. The app owns it and disposes it after the view.</summary>
    public SheetRenderer? Renderer
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            _arrivals?.Dispose();
            field = value;
            _arrivals = value is null ? null : Follow(value);
            Invalidate(false);
            ElementState.RaisePropertyChanged(this, nameof(Renderer));
        }
    }

    /// <summary>Gets or sets what the app draws over the sheets and how it takes the pointer on them, or <see langword="null"/>.</summary>
    public ISheetOverlay? Overlay
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets what tells a screen reader what is on the sheets, or <see langword="null"/> when they only have pictures.</summary>
    public ISheetReader? Reader
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>
    /// Gets or sets a number the app changes when <see cref="Reader"/> would read the sheet shown differently: its text was found, the
    /// caret or the selection moved, or a field was filled in. A screen reader is then told what differs.
    /// </summary>
    public long ReadingVersion
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets the areas drawn over the sheets, such as the matches of a search, in any order.</summary>
    public IReadOnlyList<SheetMark> Marks
    {
        get;
        set
        {
            if (SetPaint(ref field, value ?? []))
            {
                SheetPictures.Trim(Pictures, field);
            }
        }
    } = [];

    /// <summary>Gets or sets the paper and ink the sheets are rendered in.</summary>
    public SheetTone Tone
    {
        get;
        set
        {
            if (SetPaint(ref field, value ?? SheetTone.None))
            {
                _ = Client.Advance();
            }
        }
    } = SheetTone.None;

    /// <summary>
    /// Gets or sets an area the view zooms and scrolls to fill itself with, as a zoom to area tool asks; the view lets go of a fit and
    /// signals the zoom as the user's. An area on no sheet or with no room does nothing.
    /// </summary>
    public SheetArea ShownArea
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            PendingArea = value.IsUsable ? value : null;
            Invalidate(false);
            ElementState.RaisePropertyChanged(this, nameof(ShownArea));
        }
    }

    /// <summary>
    /// Gets or sets a place to go to, such as a search match or where someone stopped reading. Setting a new one scrolls there and
    /// leaves the zoom alone; a goal with another <see cref="SheetGoal.Version"/> goes to the same place again.
    /// </summary>
    public SheetGoal Goal
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            PendingGoal = value;
            Invalidate(false);
            ElementState.RaisePropertyChanged(this, nameof(Goal));
        }
    }

    /// <summary>Gets or sets what a drag with the main button does: move the sheets, or choose a span over them.</summary>
    public SheetPointerMode PointerMode
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>
    /// Gets or sets the pointer's shape over the sheets, which the app changes for what is under the pointer, such as a text beam over
    /// text or a hand over a link. Over the scroll bars, and while the sheets are moved, the view shows its own.
    /// </summary>
    public Core.Input.PointerCursor Cursor
    {
        get;
        set => SetPaint(ref field, value);
    } = Core.Input.PointerCursor.Arrow;

    /// <summary>
    /// Gets or sets a value indicating whether one row shows at a time, as slides do: the wheel and the keys move within a row taller than
    /// the view and then turn to the next, the way <see cref="Turn"/> says.
    /// </summary>
    public bool IsPaged
    {
        get;
        set
        {
            if (!SetPaint(ref field, value))
            {
                return;
            }

            // The view goes with the sheet it shows, whichever way the rows are set out now.
            PendingSheet = Math.Max(PendingSheet, _sheet);
            Layout.Forget();
        }
    }

    /// <summary>Gets or sets how the view turns from one row to the next while one shows at a time. The default turns at once.</summary>
    public SheetTurn Turn
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>
    /// Gets or sets how fast the view scrolls down by itself, in pixels a second at a display scale of one; 0 stands still. While motion is
    /// reduced it steps a line at a time at the same speed. At the end of the sheets the view sets it to 0 and signals that.
    /// </summary>
    [Range(0, double.MaxValue)]
    public double ScrollSpeed
    {
        get;
        set => SetPaint(ref field, double.IsFinite(value) ? Math.Max(0, value) : 0);
    }

    /// <summary>Gets or sets the rulers along the top and left edges, or <see langword="null"/> for none.</summary>
    public SheetRuler? Ruler
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets the sheet units between the lines of a grid drawn over the sheets, or 0 for none.</summary>
    [Range(0, double.MaxValue)]
    public double GridSpacing
    {
        get;
        set => SetPaint(ref field, double.IsFinite(value) ? Math.Max(0, value) : 0);
    }

    /// <summary>Gets or sets how the sheets are set out.</summary>
    public SheetArrangement Arrangement
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                Layout.Forget();
            }
        }
    }

    /// <summary>
    /// Gets or sets how far round the sheets are shown. Points, marks and areas stay in the units of the sheet the way up its source has it,
    /// so an app does not turn anything itself; the source draws what <see cref="SheetRender.Rotation"/> asks for.
    /// </summary>
    public SheetRotation Rotation
    {
        get;
        set
        {
            if (!SetPaint(ref field, value))
            {
                return;
            }

            // The sheets change shape, so the view goes with the one it shows.
            PendingSheet = Math.Max(PendingSheet, _sheet);
            Layout.Forget();
        }
    }

    /// <summary>Gets or sets a value indicating whether the sheets of a row run from right to left, as books in Arabic, Hebrew and Japanese do.</summary>
    public bool IsRightToLeft
    {
        get;
        set
        {
            if (!SetPaint(ref field, value) || Arrangement != SheetArrangement.Row)
            {
                return;
            }

            // The sheets change ends, so the view goes with the one it shows.
            PendingSheet = Math.Max(PendingSheet, _sheet);
        }
    }

    /// <summary>Gets or sets what the zoom follows as the view changes size. Zooming by hand lets go of a fit.</summary>
    public SheetFit Fit
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets the zoom, where 1 shows sheet units at 96 to the inch, from a twentieth to 64 times. Setting it from code holds the middle of the view and signals nothing.</summary>
    [Range(LeastZoom, MostZoom)]
    public double Zoom
    {
        get => _zoom;
        set => SetPaint(ref _zoom, Math.Clamp(double.IsFinite(value) ? value : 1, LeastZoom, MostZoom));
    }

    /// <summary>Gets or sets the sheet in the middle of the view. Setting it from code scrolls to the sheet and signals nothing.</summary>
    [Range(0, int.MaxValue)]
    public int CurrentSheet
    {
        get => _sheet;
        set
        {
            if (value == _sheet && PendingSheet < 0)
            {
                return;
            }

            PendingSheet = Math.Max(0, value);
            Invalidate(false);
            _ = SetValue(ref _sheet, PendingSheet);
        }
    }

    /// <summary>Gets or sets what screen readers call the view, such as the document's title.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Label
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the zooms the user makes.</summary>
    public IObservable<double> ZoomChanged => _zoomChanged;

    /// <summary>Gets the sheets the user scrolls to.</summary>
    public IObservable<int> CurrentSheetChanged => _sheetChanged;

    /// <summary>Gets the places at the top of the view as it scrolls, however it got there, so the app can keep the reader's place.</summary>
    public IObservable<SheetSpot> SpotChanged => _spotChanged;

    /// <summary>Gets the points on sheets the user clicks without dragging, in sheet units from the sheet's top left corner.</summary>
    public IObservable<SheetPoint> SheetClicked => _clicked;

    /// <summary>
    /// Gets the points a context menu is asked for, by a right click or from the keyboard at the middle of the view, signalled before
    /// the menu opens so a view model can fill the menu for what is under the point. A point beside the sheets is on no sheet.
    /// </summary>
    public IObservable<SheetPoint> ContextRequested => _contextRequested;

    /// <summary>
    /// Gets the spans the user drags while <see cref="PointerMode"/> chooses: one as the pointer moves, then a finished one when the
    /// button is let go. A press and release in one place is a click instead.
    /// </summary>
    public IObservable<SheetSpan> SpanChosen => _spanChosen;

    /// <summary>
    /// Gets the points the pointer moves over while nothing is dragged and the overlay does not take the move, so the app can show what a
    /// click there would do. A point beside the sheets is on no sheet.
    /// </summary>
    public IObservable<SheetPoint> Hovered => _hovered;

    /// <summary>Gets the scroll speeds the view sets itself: 0 at the end of the sheets.</summary>
    public IObservable<double> ScrollSpeedChanged => _scrollSpeedChanged;

    /// <summary>Gets the layout of the sheets, made again in place as the zoom, the arrangement or the width changes.</summary>
    public SheetLayout Layout { get; } = new();

    /// <summary>Gets the generation the view's render requests carry, so requests for a view no longer shown are dropped.</summary>
    public RenderClient Client { get; } = new();

    /// <summary>Gets or sets how far the layout is scrolled across, in device pixels.</summary>
    [System.ComponentModel.Browsable(false)]
    public double ScrollX
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Gets or sets how far the layout is scrolled down, in device pixels.</summary>
    [System.ComponentModel.Browsable(false)]
    public double ScrollY
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Gets or sets the point across the view held still when the layout changes, or NaN for the middle.</summary>
    [System.ComponentModel.Browsable(false)]
    public double AnchorX { get; set; } = double.NaN;

    /// <summary>Gets or sets the point down the view held still when the layout changes, or NaN for the middle.</summary>
    [System.ComponentModel.Browsable(false)]
    public double AnchorY { get; set; } = double.NaN;

    /// <summary>Gets or sets the sheet code asked to scroll to, or -1.</summary>
    [System.ComponentModel.Browsable(false)]
    public int PendingSheet { get; set; } = -1;

    /// <summary>Gets or sets the zoom easing now, or the last one.</summary>
    [System.ComponentModel.Browsable(false)]
    public SheetZoomEase Ease { get; set; }

    /// <summary>Gets or sets what the last frame's render requests were made for.</summary>
    [System.ComponentModel.Browsable(false)]
    public SheetViewStamp Requested { get; set; }

    /// <summary>Gets or sets what the last frame's look-ahead depended on.</summary>
    [System.ComponentModel.Browsable(false)]
    public SheetFrameStamp LastLookAhead { get; set; }

    /// <summary>Gets or sets a value indicating whether the last frame asked for nothing ahead.</summary>
    [System.ComponentModel.Browsable(false)]
    public bool LookAheadSettled { get; set; }

    /// <summary>Gets or sets a value indicating whether this frame skips the look-ahead.</summary>
    [System.ComponentModel.Browsable(false)]
    public bool SkipLookAhead { get; set; }

    /// <summary>Gets or sets the render requests made in the frame.</summary>
    [System.ComponentModel.Browsable(false)]
    public int Requests { get; set; }

    /// <summary>Gets or sets the scale of the last frame whose sheets in view were all sharp, drawn while newer tiles render.</summary>
    [System.ComponentModel.Browsable(false)]
    public float FallbackScale { get; set; }

    /// <summary>Gets or sets a value indicating whether every sheet in view had its sharp tiles in the frame being drawn.</summary>
    [System.ComponentModel.Browsable(false)]
    public bool FrameComplete { get; set; }

    /// <summary>Gets or sets the top of the view at the last frame, to tell which way the reader scrolls.</summary>
    [System.ComponentModel.Browsable(false)]
    public double LastTop { get; set; }

    /// <summary>Gets or sets a value indicating whether the reader last scrolled towards the end.</summary>
    [System.ComponentModel.Browsable(false)]
    public bool ScrollingDown { get; set; } = true;

    /// <summary>Gets or sets what a drag on the view moves.</summary>
    [System.ComponentModel.Browsable(false)]
    public SheetDrag Dragging { get; set; }

    /// <summary>Gets or sets where the drag started, across.</summary>
    [System.ComponentModel.Browsable(false)]
    public double DragX { get; set; }

    /// <summary>Gets or sets where the drag started, down.</summary>
    [System.ComponentModel.Browsable(false)]
    public double DragY { get; set; }

    /// <summary>Gets or sets the scroll across when the drag started.</summary>
    [System.ComponentModel.Browsable(false)]
    public double DragScrollX { get; set; }

    /// <summary>Gets or sets the scroll down when the drag started.</summary>
    [System.ComponentModel.Browsable(false)]
    public double DragScrollY { get; set; }

    /// <summary>Gets or sets the area the next settle fills the view with, or <see langword="null"/>.</summary>
    [System.ComponentModel.Browsable(false)]
    public SheetArea? PendingArea { get; set; }

    /// <summary>Gets or sets the point a drag that chooses started on.</summary>
    [System.ComponentModel.Browsable(false)]
    public SheetPoint ChooseStart { get; set; }

    /// <summary>Gets or sets the row the last frame showed alone.</summary>
    internal SheetShown Shown { get; set; }

    /// <summary>Gets or sets a place to go to once the sheets are laid out, or <see langword="null"/> for none.</summary>
    internal SheetGoal? PendingGoal { get; set; }

    /// <summary>Gets the place at the top of the view.</summary>
    internal SheetSpot Spot { get; private set; } = new(-1, 0);

    /// <inheritdoc/>
    int IAccessibleParts.PartCount => SheetReadings.Kept(this)?.Parts.Count ?? 0;

    /// <inheritdoc/>
    AccessibleRole IAccessibleParts.PartRole => AccessibleRole.Paragraph;

    /// <inheritdoc/>
    int IAccessibleParts.FocusedPart => SheetReadings.Kept(this)?.FocusedPart ?? -1;

    /// <summary>Gets or sets the last sheet read for a screen reader.</summary>
    internal KeptSheetReading? LastReading { get; set; }

    /// <summary>Gets the pictures of the marks that the render backend holds.</summary>
    internal List<SheetPicture> Pictures { get; } = [];

    /// <summary>Gets or sets the turn playing between two rows.</summary>
    internal SheetTurnRun Turning { get; set; }

    /// <summary>Gets or sets where scrolling by itself has got to.</summary>
    internal SheetTravel Travel { get; set; }

    /// <summary>Gets or sets the last press of the main button on the sheets.</summary>
    internal SheetPress LastPress { get; set; }

    /// <summary>Gets or sets a value indicating whether Space is held, so a drag moves the sheets.</summary>
    internal bool IsSpaceHeld { get; set; }

    /// <summary>Gets or sets a value indicating whether the sheets were moved while Space was held, so letting it go scrolls nothing.</summary>
    internal bool IsSpaceUsed { get; set; }

    /// <summary>Zooms as the user would, holding the middle of the view still, lets go of a fit, and signals.</summary>
    /// <param name="zoom">The new zoom.</param>
    public void ZoomTo(double zoom)
    {
        if (!IsEnabled)
        {
            return;
        }

        Fit = SheetFit.None;
        var before = _zoom;
        Zoom = zoom;
        if (Math.Abs(_zoom - before) > double.Epsilon)
        {
            _zoomChanged.OnNext(_zoom);
        }
    }

    /// <summary>Forgets the layout and every tile of the source, as when its sheets change.</summary>
    public void Refresh()
    {
        if (Source is { } source && Renderer is { } renderer)
        {
            // The renderer tells every view showing the source, this one included.
            renderer.Forget(source.Id);
            return;
        }

        DrawAgain(true);
    }

    /// <summary>Records the sheet a jump from code ended on, which signals nothing, as the jump itself does not.</summary>
    /// <param name="sheet">The sheet.</param>
    public void Arrived(int sheet) => _ = SetValue(ref _sheet, sheet, nameof(CurrentSheet));

    /// <summary>Records the sheet in the middle of the view as the user reached it, and signals.</summary>
    /// <param name="sheet">The sheet.</param>
    public void Reached(int sheet)
    {
        if (sheet == _sheet || sheet < 0)
        {
            return;
        }

        _ = SetValue(ref _sheet, sheet, nameof(CurrentSheet));
        _sheetChanged.OnNext(sheet);
    }

    /// <summary>Signals a click on a sheet, as a press and release in one place does; a point on no sheet signals nothing.</summary>
    /// <param name="point">The point on the sheet.</param>
    public void Clicked(SheetPoint point)
    {
        if (!point.IsOnSheet || !IsEnabled)
        {
            return;
        }

        _clicked.OnNext(point);
    }

    /// <summary>Signals a span the user drags over the sheets.</summary>
    /// <param name="span">The span.</param>
    public void Chose(SheetSpan span)
    {
        if (!IsEnabled)
        {
            return;
        }

        _spanChosen.OnNext(span);
    }

    /// <summary>Signals that a context menu is asked for at a point, before it opens.</summary>
    /// <param name="point">The point, on a sheet or beside them.</param>
    public void AskContextAt(SheetPoint point)
    {
        if (!IsEnabled)
        {
            return;
        }

        _contextRequested.OnNext(point);
    }

    /// <summary>Signals a point the pointer moves over.</summary>
    /// <param name="point">The point, on a sheet or beside them.</param>
    public void HoverOver(SheetPoint point)
    {
        if (!IsEnabled)
        {
            return;
        }

        _hovered.OnNext(point);
    }

    /// <summary>Stops the view scrolling by itself, as at the end of the sheets, and signals.</summary>
    public void StopScrolling()
    {
        if (ScrollSpeed <= 0)
        {
            return;
        }

        ScrollSpeed = 0;
        _scrollSpeedChanged.OnNext(0);
    }

    /// <summary>Records a zoom the user reached by easing or a fit they let go of, and signals.</summary>
    /// <param name="zoom">The zoom.</param>
    public void Zoomed(double zoom)
    {
        Zoom = zoom;
        _zoomChanged.OnNext(_zoom);
    }

    /// <summary>Sets the zoom the layout follows, as a fit or an easing step does, without signalling.</summary>
    /// <param name="zoom">The zoom.</param>
    public void Follow(double zoom) => _zoom = Math.Clamp(zoom, LeastZoom, MostZoom);

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    AccessiblePart IAccessibleParts.DescribePart(ControlLook look, int index) => SheetReadings.Describe(this, index);

    /// <inheritdoc/>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    int IAccessibleParts.PartAt(ControlLook look, double x, double y) => SheetReadings.At(this, x, y);

    /// <inheritdoc/>
    bool IAccessibleParts.ChoosePart(ElementHost host, int index) => Reader is { } reader && reader.Press(CurrentSheet, index);

    /// <inheritdoc/>
    bool IAccessibleParts.FocusPart(int index) => Reader is { } reader && reader.Focus(CurrentSheet, index);

    /// <summary>Records the place at the top of the view, and signals it when it is another; a view with no sheets is at no place.</summary>
    /// <param name="spot">The place.</param>
    internal void At(in SheetSpot spot)
    {
        if (spot == Spot || spot.Sheet < 0)
        {
            return;
        }

        Spot = spot;
        _spotChanged.OnNext(spot);
    }

    /// <summary>Follows a renderer: its finished tiles are drawn, and what it forgets of the source shown is asked for again.</summary>
    /// <param name="renderer">The renderer.</param>
    /// <returns>What ends it.</returns>
    private MultipleDisposable Follow(SheetRenderer renderer) =>
        new()
        {
            renderer.Scheduler.Completed.SubscribeSafe(_ => Invalidate(false), LogMessages.SignalFailures(renderer.Logger)),
            renderer.Forgotten
                .Where(forgotten => forgotten.SourceId == Source?.Id)
                .SubscribeSafe(forgotten => DrawAgain(forgotten.Sheet == ForgottenSheets.AllSheets), LogMessages.SignalFailures(renderer.Logger)),
        };

    /// <summary>Asks for the tiles in view again.</summary>
    /// <param name="isResized">Whether the sheets' number or sizes may differ, so they are laid out again.</param>
    private void DrawAgain(bool isResized)
    {
        if (isResized)
        {
            Layout.Forget();
        }

        _ = Client.Advance();
        Invalidate(false);
    }

    /// <summary>Completes the element's change signals and lets go of its pictures once it is disposed.</summary>
    private void Release()
    {
        SheetPictures.Trim(Pictures, []);
        _arrivals?.Dispose();
        _arrivals = null;
        _zoomChanged.CompleteAndDispose();
        _sheetChanged.CompleteAndDispose();
        _spotChanged.CompleteAndDispose();
        _clicked.CompleteAndDispose();
        _contextRequested.CompleteAndDispose();
        _spanChosen.CompleteAndDispose();
        _hovered.CompleteAndDispose();
        _scrollSpeedChanged.CompleteAndDispose();
    }
}
