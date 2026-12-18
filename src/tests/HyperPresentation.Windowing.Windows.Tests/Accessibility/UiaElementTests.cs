// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Checks the managed half of a UI Automation element: how it answers focus, hit tests, actions, selection and text questions from the
/// tree. These calls do not reach Windows, so they run on every system; the class carries the Windows annotation only because the
/// assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UiaElementTests
{
    /// <summary>The HRESULT that tells UI Automation a call is not supported.</summary>
    private const uint NotSupportedCode = 0x80040204;

    /// <summary>The number of an element that has no parent.</summary>
    private const int DetachedId = 97;

    /// <summary>The HRESULT that tells UI Automation an element has gone.</summary>
    private const uint ElementGoneCode = 0x80040201;

    /// <summary>The left edge of every element in the tree.</summary>
    private const int Left = 10;

    /// <summary>The top edge of every element in the tree.</summary>
    private const int Top = 20;

    /// <summary>The width of every element in the tree.</summary>
    private const int Width = 300;

    /// <summary>The height of every element in the tree.</summary>
    private const int Height = 40;

    /// <summary>The probe position handed to hit tests.</summary>
    private const int Probe = 15;

    /// <summary>Verifies that a number a screen reader sets is taken where the tree takes it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RangeValue_IsTakenByATreeThatTakesIt()
    {
        using var tree = new ScriptedUiaTree { TakesNumbers = true };
        IRangeValueProvider range = new UiaElements(tree).Get(ScriptedUiaTree.ButtonId);

        await Assert.That(() => range.SetValue(1)).ThrowsNothing();
    }

    /// <summary>Verifies the element reports that a server provides it and has no embedded roots.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Element_IsAServerSideProviderWithNoEmbeddedRoots()
    {
        using var tree = new ScriptedUiaTree();
        var button = new UiaElements(tree).Get(ScriptedUiaTree.ButtonId);
        button.GetProviderOptions(out var options);

        await Assert.That(options).IsEqualTo(ProviderOptions.ServerSideProvider);
        await Assert.That(button.GetEmbeddedFragmentRoots()).IsEqualTo((nint)0);
        await Assert.That(button.GetHostRawElementProvider()).IsEqualTo((nint)0);
        UiaRect bounds = new(Left, Top, Width, Height);
        await Assert.That(button.GetBoundingRectangle()).IsEqualTo(bounds);
    }

    /// <summary>Verifies that a window is identified by the system and has no runtime id of its own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_HasNoRuntimeId()
    {
        using var tree = new ScriptedUiaTree();

        await Assert.That(new UiaElements(tree).Get(ScriptedUiaTree.WindowId).GetRuntimeId()).IsEqualTo((nint)0);
    }

    /// <summary>Verifies that a property is read from the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Property_IsReadFromTheTree()
    {
        using var tree = new ScriptedUiaTree();
        var value = new UiaElements(tree).Get(ScriptedUiaTree.ButtonId).GetPropertyValue((int)UiaPropertyId.Name);
        try
        {
            await Assert.That(ComVariantReader.StringOf(value)).IsEqualTo("Save");
        }
        finally
        {
            value.Free();
        }
    }

    /// <summary>Verifies that moving the focus is passed to the tree and that a refusal is reported as not supported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetFocus_AsksTheTree()
    {
        using var tree = new ScriptedUiaTree();
        var button = new UiaElements(tree).Get(ScriptedUiaTree.ButtonId);

        button.SetFocus();
        tree.FocusSucceeds = false;
        var error = Capture(button.SetFocus);

        await Assert.That(tree.LastFocus).IsEqualTo(ScriptedUiaTree.ButtonId);
        await Assert.That((uint)error!.HResult).IsEqualTo(NotSupportedCode);
    }

    /// <summary>Verifies that navigation gives the element the tree finds, or nothing, and that the fragment root is the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Navigate_GivesTheNeighbouringElement()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        var window = elements.Get(ScriptedUiaTree.WindowId);

        await Assert.That(window.Navigate(NavigateDirection.FirstChild)).IsSameReferenceAs(elements.Get(ScriptedUiaTree.ButtonId));
        await Assert.That(window.Navigate(NavigateDirection.Parent)).IsNull();
        await Assert.That(elements.Get(ScriptedUiaTree.ButtonId).GetFragmentRoot()).IsSameReferenceAs(window);
    }

    /// <summary>Verifies that a hit test finds an element of the same window and ignores nothing found or another window's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HitTest_StaysInTheWindow()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        var window = elements.Get(ScriptedUiaTree.WindowId);

        tree.HitResult = ScriptedUiaTree.EditId;

        await Assert.That(window.ElementProviderFromPoint(Probe, Probe)).IsSameReferenceAs(elements.Get(ScriptedUiaTree.EditId));

        tree.HitResult = ScriptedUiaTree.OtherButtonId;

        await Assert.That(window.ElementProviderFromPoint(Probe, Probe)).IsNull();

        tree.HitResult = -1;

        await Assert.That(window.ElementProviderFromPoint(Probe, Probe)).IsNull();

        tree.HitResult = ScriptedUiaTree.MissingId;

        await Assert.That(window.ElementProviderFromPoint(Probe, Probe)).IsNull();

        // An element with no parent belongs to no window, whether it is the one found or the one asking.
        tree.Nodes[DetachedId] = tree.Nodes[ScriptedUiaTree.ButtonId] with { Id = DetachedId, ParentId = -1 };
        tree.HitResult = DetachedId;

        await Assert.That(window.ElementProviderFromPoint(Probe, Probe)).IsNull();

        tree.HitResult = ScriptedUiaTree.ButtonId;

        await Assert.That(elements.Get(DetachedId).ElementProviderFromPoint(Probe, Probe)).IsNull();
    }

    /// <summary>Verifies that the focused element is found when it is in the window and not when it is elsewhere or nowhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Focus_StaysInTheWindow()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        var window = elements.Get(ScriptedUiaTree.WindowId);

        await Assert.That(window.GetFocus()).IsNull();

        tree.FocusedId = ScriptedUiaTree.CheckBoxId;

        await Assert.That(window.GetFocus()).IsSameReferenceAs(elements.Get(ScriptedUiaTree.CheckBoxId));

        tree.FocusedId = ScriptedUiaTree.OtherButtonId;

        await Assert.That(window.GetFocus()).IsNull();
    }

    /// <summary>Verifies that each action is carried out through its place in the element's actions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Actions_AreCarriedOutByPlace()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);

        elements.Get(ScriptedUiaTree.ButtonId).Invoke();
        await Assert.That(tree.LastAction).IsEqualTo(0);

        elements.Get(ScriptedUiaTree.CheckBoxId).Toggle();
        await Assert.That(tree.LastAction).IsEqualTo(0);

        elements.Get(ScriptedUiaTree.ExpandId).Expand();
        await Assert.That(tree.LastAction).IsEqualTo(0);

        elements.Get(ScriptedUiaTree.ExpandId).Collapse();
        await Assert.That(tree.LastAction).IsEqualTo(1);

        elements.Get(ScriptedUiaTree.ListItemId).Select();
        await Assert.That(tree.LastAction).IsEqualTo(0);

        elements.Get(ScriptedUiaTree.ListItemId).AddToSelection();
        await Assert.That(tree.LastAction).IsEqualTo(0);
    }

    /// <summary>Verifies that an action the element lacks, or one the tree refuses, is reported as not supported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Actions_ThatFailAreNotSupported()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        var button = elements.Get(ScriptedUiaTree.ButtonId);

        var missing = Capture(button.Toggle);
        tree.ActionSucceeds = false;
        var refused = Capture(button.Invoke);

        await Assert.That((uint)missing!.HResult).IsEqualTo(NotSupportedCode);
        await Assert.That((uint)refused!.HResult).IsEqualTo(NotSupportedCode);
    }

    /// <summary>Verifies that the toggle, expand and selected states are read from the element.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task States_AreReadFromTheElement()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        elements.Get(ScriptedUiaTree.CheckBoxId).GetToggleState(out var toggle);
        elements.Get(ScriptedUiaTree.ExpandId).GetExpandCollapseState(out var expand);

        await Assert.That(toggle).IsEqualTo(ToggleState.On);
        await Assert.That(expand).IsEqualTo(ExpandCollapseState.Collapsed);
        await Assert.That(elements.Get(ScriptedUiaTree.ListItemId).GetIsSelected()).IsTrue();
        await Assert.That(elements.Get(ScriptedUiaTree.ButtonId).GetIsSelected()).IsFalse();
    }

    /// <summary>Verifies that an item's selection container is its parent unless the parent is the application, and that nothing can be deselected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectionContainer_IsTheParent()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);

        await Assert.That(elements.Get(ScriptedUiaTree.ListItemId).GetSelectionContainer()).IsSameReferenceAs(elements.Get(ScriptedUiaTree.WindowId));
        await Assert.That(elements.Get(ScriptedUiaTree.WindowId).GetSelectionContainer()).IsNull();

        tree.Nodes[ScriptedUiaTree.ButtonId] = tree.Nodes[ScriptedUiaTree.ButtonId] with { ParentId = -1 };

        await Assert.That(elements.Get(ScriptedUiaTree.ButtonId).GetSelectionContainer()).IsNull();
        await Assert.That((uint)Capture(elements.Get(ScriptedUiaTree.ListItemId).RemoveFromSelection)!.HResult).IsEqualTo(NotSupportedCode);
    }

    /// <summary>Verifies that the value is the text, that it cannot be set, and that an element with no text is not supported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Value_IsTheTextAndReadOnlyToClients()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        var edit = elements.Get(ScriptedUiaTree.EditId);

        await Assert.That(edit.GetValue()).IsEqualTo(ScriptedUiaTree.EditText);
        await Assert.That(edit.GetIsReadOnly()).IsFalse();
        await Assert.That(elements.Get(ScriptedUiaTree.ButtonId).GetIsReadOnly()).IsTrue();
        await Assert.That((uint)Capture(() => edit.SetValue("other"))!.HResult).IsEqualTo(NotSupportedCode);
        await Assert.That((uint)Capture(() => elements.Get(ScriptedUiaTree.ButtonId).GetValue())!.HResult).IsEqualTo(NotSupportedCode);
    }

    /// <summary>Verifies that a range gives its numbers and asks the tree to set one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Range_GivesItsNumbersAndSetsThem()
    {
        using var tree = new ScriptedUiaTree();
        const double level = 4;
        const double highest = 10;
        var button = tree.Nodes[ScriptedUiaTree.ButtonId];
        tree.Nodes[ScriptedUiaTree.ButtonId] = button with { Value = new(string.Empty, level, 0, highest, 1), States = AccessibleStates.Enabled };
        var elements = new UiaElements(tree);
        IRangeValueProvider range = elements.Get(ScriptedUiaTree.ButtonId);

        await Assert.That(range.GetValue()).IsEqualTo(level);
        await Assert.That(range.GetMinimum()).IsEqualTo(0);
        await Assert.That(range.GetMaximum()).IsEqualTo(highest);
        await Assert.That(range.GetSmallChange()).IsEqualTo(1);
        await Assert.That(range.GetLargeChange()).IsEqualTo(1);
        await Assert.That(range.GetIsReadOnly()).IsFalse();
        await Assert.That((uint)Capture(() => range.SetValue(1))!.HResult).IsEqualTo(NotSupportedCode);
        IRangeValueProvider missing = elements.Get(ScriptedUiaTree.EditId);
        await Assert.That((uint)Capture(() => missing.GetValue())!.HResult).IsEqualTo(NotSupportedCode);
    }

    /// <summary>Verifies that a read-only, secret or wrong field says so, and that a caret at the end still reads its line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Field_SaysItsStateAndReadsTheLineAtTheEnd()
    {
        using var tree = new ScriptedUiaTree();
        var edit = tree.Nodes[ScriptedUiaTree.EditId];
        var states = edit.States | AccessibleStates.ReadOnly | AccessibleStates.Protected | AccessibleStates.Invalid;
        tree.Nodes[ScriptedUiaTree.EditId] = edit with { States = states, Text = new("one", "one".Length, 0, 0) };
        var element = new UiaElements(tree).Get(ScriptedUiaTree.EditId);
        var range = element.GetDocumentRange();
        range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextRangeUnit.Document, 1, out _);

        range.ExpandToEnclosingUnit(TextRangeUnit.Line);

        await Assert.That(range.GetText(-1)).IsEqualTo("one");
        await Assert.That(element.GetIsReadOnly()).IsTrue();
        await Assert.That(UiaProperties.Read((int)UiaPropertyId.IsPassword, tree.Nodes[ScriptedUiaTree.EditId])).IsEqualTo(ComVariant.FromBoolean(true));
        await Assert.That(UiaProperties.Read((int)UiaPropertyId.IsDataValidForForm, tree.Nodes[ScriptedUiaTree.EditId])).IsEqualTo(ComVariant.FromBoolean(false));
    }

    /// <summary>Verifies the text pattern gives ranges over the whole text and reports whether a selection is supported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_GivesRangesOverTheWholeText()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        var edit = elements.Get(ScriptedUiaTree.EditId);
        edit.GetSupportedTextSelection(out var selection);

        await Assert.That(selection).IsEqualTo(SupportedTextSelection.Single);
        await Assert.That(edit.GetDocumentRange().GetText(-1)).IsEqualTo(ScriptedUiaTree.EditText);
        await Assert.That(edit.RangeFromChild(edit).GetText(-1)).IsEqualTo(ScriptedUiaTree.EditText);
        await Assert.That(edit.RangeFromPoint(new(Probe, Probe)).GetText(-1)).IsEqualTo(string.Empty);

        tree.Nodes[ScriptedUiaTree.EditId] = tree.Nodes[ScriptedUiaTree.EditId] with { Text = AccessibleText.Plain("x") };
        edit.GetSupportedTextSelection(out var none);

        await Assert.That(none).IsEqualTo(SupportedTextSelection.None);
    }

    /// <summary>Verifies that a call on an element that has gone fails with the element not available error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GoneElement_FailsEveryCall()
    {
        using var tree = new ScriptedUiaTree();
        var gone = new UiaElements(tree).Get(ScriptedUiaTree.MissingId);

        await Assert.That((uint)Capture(() => gone.GetBoundingRectangle())!.HResult).IsEqualTo(ElementGoneCode);
        await Assert.That((uint)Capture(() => gone.Navigate(NavigateDirection.Parent))!.HResult).IsEqualTo(ElementGoneCode);
    }

    /// <summary>Runs a call and returns the error it threw.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The error, or <see langword="null"/> when the call did not fail.</returns>
    private static Exception? Capture(Action call)
    {
        try
        {
            call();
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }
}
