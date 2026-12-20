// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.KeyBindings;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that the element helpers anyone can call refuse a missing argument and an unknown action.</summary>
public sealed class OpenedElementHelpersTests
{
    /// <summary>The widest grid.</summary>
    private const int WidestGrid = 16;

    /// <summary>The width of the box a picture is fitted in.</summary>
    private const int BoxWidth = 200;

    /// <summary>The height of the box a picture is fitted in.</summary>
    private const int BoxHeight = 100;

    /// <summary>The width of the picture's pixels, which is twice the box.</summary>
    private const int PictureWidth = 400;

    /// <summary>The height of the picture's pixels.</summary>
    private const int PictureHeight = 100;

    /// <summary>The height of the fitted picture.</summary>
    private const int FittedHeight = 50;

    /// <summary>The gap above and below the fitted picture.</summary>
    private const int FittedGap = 25;

    /// <summary>Verifies the colour editor helpers refuse a missing editor or part.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ColorEditorHelpers_MissingArguments_AreRefused()
    {
        await Assert.That(static () => ElementColorEditors.Describe(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementColorEditors.Draw(null!, null!, default)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementColorEditors.PointerDown(null!, default, default)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the date and input helpers refuse a missing host or calendar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DateAndInputHelpers_MissingArguments_AreRefused()
    {
        using var rig = new ToastRig();

        await Assert.That(static () => ElementDates.Choose(null!, new(), default)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementDates.Choose(rig.Host, null!, default)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementInput.LeaveHovered(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the media player helpers refuse a missing player or frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MediaPlayerHelpers_MissingArguments_AreRefused()
    {
        await Assert.That(static () => ElementMediaPlayers.MeasurePicture(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementMediaPlayers.Paint(null!, null!, default)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementMediaPlayers.PointerDown(null!, default)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the toast helpers refuse a missing host, toast, action or text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToastHelpers_MissingArguments_AreRefused()
    {
        using var rig = new ToastRig();

        await Assert.That(static () => ElementToasts.Make(null!, "Saved", InfoKind.Information, TimeSpan.Zero, null)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementToasts.Make(rig.Host, null!, InfoKind.Information, TimeSpan.Zero, null)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementToasts.Close(null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementToasts.Close(rig.Host, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementToasts.IsHeld(null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementToasts.IsHeld(rig.Host, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementToasts.Press(null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementToasts.Press(rig.Host, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementToasts.IsAction(null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementToasts.Draw(null!, null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementToasts.KeyDown(null!, default)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the key binding editor helpers refuse a missing state, editor, panel, id or message.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyBindingEditorHelpers_MissingArguments_AreRefused()
    {
        using var rig = new EditorRig();
        using var state = StateOf(rig);

        await Assert.That(static () => KeyBindingEditorActions.Wire(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorActions.Reset(null!, "x")).Throws<ArgumentNullException>();
        await Assert.That(() => KeyBindingEditorActions.Reset(state, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorActions.Say(null!, "x")).Throws<ArgumentNullException>();
        await Assert.That(() => KeyBindingEditorActions.Say(state, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorActions.Announce(null!, "x")).Throws<ArgumentNullException>();
        await Assert.That(() => KeyBindingEditorActions.Announce(state, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorBuilder.ConventionsOf(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorBuilder.BuildParts(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorBuilder.BuildRows(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorBuilder.Clear(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorRecording.Start(null!, "x")).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorRecording.Record(null!, default)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorRecording.Cancel(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorRecording.UseConflicting(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorRecording.KeepConflicting(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorView.Refresh(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorView.ApplySearch(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorView.BindingOf(null!, "x")).Throws<ArgumentNullException>();
        await Assert.That(() => KeyBindingEditorView.BindingOf(state, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies an action the registry does not have is refused rather than read past the end of the list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyBindingEditorHelpers_UnknownAction_IsRefused()
    {
        using var rig = new EditorRig();
        using var state = StateOf(rig);

        await Assert.That(() => KeyBindingEditorView.BindingOf(state, "no.such.action")).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => KeyBindingEditorRecording.Start(state, "no.such.action")).Throws<ArgumentOutOfRangeException>();
        await Assert.That(state.RecordingId).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies the editor's state refuses a missing editor, registry, controls or id.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyBindingEditorState_MissingArguments_AreRefused()
    {
        using var rig = new EditorRig();
        var parts = KeyBindingEditorBuilder.BuildParts(new());
        using var state = new KeyBindingEditorState(rig.Editor, rig.Registry, parts, null);

        await Assert.That(() => new KeyBindingEditorState(null!, rig.Registry, parts, null)).Throws<ArgumentNullException>();
        await Assert.That(() => new KeyBindingEditorState(rig.Editor, null!, parts, null)).Throws<ArgumentNullException>();
        await Assert.That(() => new KeyBindingEditorState(rig.Editor, rig.Registry, null!, null)).Throws<ArgumentNullException>();
        await Assert.That(() => state.RecordingId = null!).Throws<ArgumentNullException>();
        await Assert.That(() => state.ConflictId = null!).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the id setters keep a value that is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyBindingEditorState_Ids_KeepTheValueGiven()
    {
        using var rig = new EditorRig();
        using var state = StateOf(rig);

        state.RecordingId = "a";
        state.ConflictId = "b";

        await Assert.That(state.RecordingId).IsEqualTo("a");
        await Assert.That(state.ConflictId).IsEqualTo("b");
    }

    /// <summary>Verifies the grid reports the most columns it takes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Grid_MostColumns_IsSixteen() => await Assert.That(Grid.MostColumns).IsEqualTo(WidestGrid);

    /// <summary>Verifies the fit of a picture keeps its shape.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fit_PixelSize_KeepsTheShapeAndCentres()
    {
        var box = new LayoutRect(0, 0, BoxWidth, BoxHeight);
        var place = ElementImages.Fit(box, PictureWidth, PictureHeight);

        await Assert.That(place.Width).IsEqualTo(BoxWidth);
        await Assert.That(place.Height).IsEqualTo(FittedHeight);
        await Assert.That(place.Y).IsEqualTo(FittedGap);
    }

    /// <summary>Builds the working state of a rig's editor from its public parts.</summary>
    /// <param name="rig">The rig.</param>
    /// <returns>The state.</returns>
    private static KeyBindingEditorState StateOf(EditorRig rig) =>
        new(rig.Editor, rig.Registry, KeyBindingEditorBuilder.BuildParts(new()), null);
}
