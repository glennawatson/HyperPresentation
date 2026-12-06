// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using ComVariant = HyperPresentation.Platform.Windows.Accessibility.Uia.ComVariant;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Checks the managed half of the text ranges a screen reader reads by: comparing, expanding, finding and moving ranges over an element's
/// text. These calls do not reach Windows, so they run on every system; the class carries the Windows annotation only because the
/// assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed partial class UiaTextRangeTests
{
    /// <summary>The length of the text the tests ask for at most.</summary>
    private const int ThreeCharacters = 3;

    /// <summary>The length of "Hello".</summary>
    private const int HelloLength = 5;

    /// <summary>The end of a range that reaches past the text.</summary>
    private const int FarPastTheEnd = 500;

    /// <summary>The start of a range whose end comes before it.</summary>
    private const int LateStart = 8;

    /// <summary>The end of a range that comes before its start.</summary>
    private const int EarlyEnd = 2;

    /// <summary>The offset of the second word.</summary>
    private const int SecondWord = 6;

    /// <summary>The NotSupported HRESULT.</summary>
    private const uint NotSupportedCode = 0x80040204;

    /// <summary>Verifies that ranges over the same text and place are equal and that ranges over different elements are not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Compare_NeedsTheSameElementAndPlace()
    {
        using var tree = new ScriptedUiaTree();
        var edit = new UiaElements(tree).Get(ScriptedUiaTree.EditId);
        tree.Nodes[ScriptedUiaTree.ButtonId] = tree.Nodes[ScriptedUiaTree.ButtonId] with { Text = AccessibleText.Plain(ScriptedUiaTree.EditText) };
        var other = new UiaElements(tree).Get(ScriptedUiaTree.ButtonId);

        await Assert.That(new UiaTextRange(edit, 0, HelloLength).Compare(new UiaTextRange(edit, 0, HelloLength))).IsTrue();
        await Assert.That(new UiaTextRange(edit, 0, HelloLength).Compare(new UiaTextRange(edit, 1, HelloLength))).IsFalse();
        await Assert.That(new UiaTextRange(edit, 0, HelloLength).Compare(new UiaTextRange(other, 0, HelloLength))).IsFalse();
    }

    /// <summary>Verifies that a range that is not one of this application's is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForeignRange_IsRefused()
    {
        using var tree = new ScriptedUiaTree();
        var range = new UiaTextRange(new UiaElements(tree).Get(ScriptedUiaTree.EditId), 0, HelloLength);
        var foreign = new ForeignRange();

        await Assert.That(Capture(() => range.Compare(foreign))).IsTypeOf<ArgumentException>();
        await Assert.That(Capture(() => range.CompareEndpoints(TextPatternRangeEndpoint.Start, foreign, TextPatternRangeEndpoint.Start, out _))).IsTypeOf<ArgumentException>();
        await Assert.That(Capture(() => range.MoveEndpointByRange(TextPatternRangeEndpoint.Start, foreign, TextPatternRangeEndpoint.Start))).IsTypeOf<ArgumentException>();
    }

    /// <summary>Verifies that endpoints compare by offset, whichever endpoints are named.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CompareEndpoints_OrdersByOffset()
    {
        using var tree = new ScriptedUiaTree();
        var edit = new UiaElements(tree).Get(ScriptedUiaTree.EditId);
        var first = new UiaTextRange(edit, 0, HelloLength);
        var second = new UiaTextRange(edit, SecondWord, ScriptedUiaTree.EditText.Length);
        first.CompareEndpoints(TextPatternRangeEndpoint.End, second, TextPatternRangeEndpoint.Start, out var before);
        second.CompareEndpoints(TextPatternRangeEndpoint.Start, first, TextPatternRangeEndpoint.End, out var after);
        first.CompareEndpoints(TextPatternRangeEndpoint.Start, first, TextPatternRangeEndpoint.Start, out var same);

        await Assert.That(before).IsLessThan(0);
        await Assert.That(after).IsGreaterThan(0);
        await Assert.That(same).IsEqualTo(0);
    }

    /// <summary>Verifies that a range with text grows to cover every word it touches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExpandToEnclosingUnit_CoversEveryWordTouched()
    {
        using var tree = new ScriptedUiaTree();
        var edit = new UiaElements(tree).Get(ScriptedUiaTree.EditId);
        var range = new UiaTextRange(edit, ThreeCharacters, SecondWord + 1);

        range.ExpandToEnclosingUnit(TextRangeUnit.Word);

        await Assert.That(range.GetText(-1)).IsEqualTo(ScriptedUiaTree.EditText);
    }

    /// <summary>Verifies that attributes are not supported and the enclosing element is the element.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attributes_AreNotSupported()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        var edit = elements.Get(ScriptedUiaTree.EditId);
        var range = new UiaTextRange(edit, 0, HelloLength);

        await Assert.That(range.FindAttribute(0, default, false)).IsNull();
        await Assert.That(range.GetEnclosingElement()).IsSameReferenceAs(edit);
    }

    /// <summary>Verifies that find honours the case and direction and stays inside the range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindText_StaysInsideTheRange()
    {
        using var tree = new ScriptedUiaTree();
        var edit = new UiaElements(tree).Get(ScriptedUiaTree.EditId);
        var range = new UiaTextRange(edit, 0, HelloLength);

        await Assert.That(range.FindText("hello", false, false)).IsNull();
        await Assert.That(range.FindText("hello", false, true)?.GetText(-1)).IsEqualTo("Hello");
        await Assert.That(range.FindText("l", true, false)?.GetText(-1)).IsEqualTo("l");
        await Assert.That(range.FindText("world", false, true)).IsNull();
    }

    /// <summary>Verifies that text is cut to the length asked for and that a range reaching past the text is clipped to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetText_IsClippedToTheTextAndTheLength()
    {
        using var tree = new ScriptedUiaTree();
        var edit = new UiaElements(tree).Get(ScriptedUiaTree.EditId);

        await Assert.That(new UiaTextRange(edit, 0, HelloLength).GetText(ThreeCharacters)).IsEqualTo("Hel");
        await Assert.That(new UiaTextRange(edit, 0, FarPastTheEnd).GetText(-1)).IsEqualTo(ScriptedUiaTree.EditText);
        await Assert.That(new UiaTextRange(edit, LateStart, EarlyEnd).GetText(-1)).IsEqualTo(string.Empty);
        await Assert.That(new UiaTextRange(edit, -1, HelloLength).GetText(-1)).IsEqualTo("Hello");
    }

    /// <summary>Verifies that moving the start endpoint by a word moves only the start, and that moving an endpoint onto another range's endpoint takes its offset.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Endpoints_MoveByUnitAndByRange()
    {
        using var tree = new ScriptedUiaTree();
        var edit = new UiaElements(tree).Get(ScriptedUiaTree.EditId);
        var range = new UiaTextRange(edit, 0, ScriptedUiaTree.EditText.Length);

        range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextRangeUnit.Word, 1, out var moved);

        await Assert.That(moved).IsEqualTo(1);
        await Assert.That(range.GetText(-1)).IsEqualTo("world");

        range.MoveEndpointByRange(TextPatternRangeEndpoint.Start, new UiaTextRange(edit, 0, HelloLength), TextPatternRangeEndpoint.Start);

        await Assert.That(range.GetText(-1)).IsEqualTo(ScriptedUiaTree.EditText);

        range.MoveEndpointByRange(TextPatternRangeEndpoint.Start, new UiaTextRange(edit, 0, HelloLength), TextPatternRangeEndpoint.End);

        await Assert.That(range.GetText(-1)).IsEqualTo(" world");
    }

    /// <summary>Verifies that selecting a range puts the caret at its start, and that the selection edits are not supported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Selection_PutsTheCaretAtTheStart()
    {
        using var tree = new ScriptedUiaTree();
        var edit = new UiaElements(tree).Get(ScriptedUiaTree.EditId);
        var range = new UiaTextRange(edit, ThreeCharacters, HelloLength);

        range.Select();
        range.ScrollIntoView(true);

        await Assert.That(tree.LastCaret).IsEqualTo(ThreeCharacters);
        await Assert.That((uint)Capture(range.AddToSelection)!.HResult).IsEqualTo(NotSupportedCode);
        await Assert.That((uint)Capture(range.RemoveFromSelection)!.HResult).IsEqualTo(NotSupportedCode);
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

    /// <summary>A range that is not one of this application's.</summary>
    [GeneratedComClass]
    private sealed partial class ForeignRange : ITextRangeProvider
    {
        /// <inheritdoc/>
        public ITextRangeProvider Clone() => this;

        /// <inheritdoc/>
        public bool Compare(ITextRangeProvider range) => false;

        /// <inheritdoc/>
        public void CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint, out int order) => order = 0;

        /// <inheritdoc/>
        public void ExpandToEnclosingUnit(TextRangeUnit unit)
        {
            // A foreign range has no text to grow over.
        }

        /// <inheritdoc/>
        public ITextRangeProvider? FindAttribute(int attribute, ComVariant value, bool backward) => null;

        /// <inheritdoc/>
        public ITextRangeProvider? FindText(string text, bool backward, bool ignoreCase) => null;

        /// <inheritdoc/>
        public ComVariant GetAttributeValue(int attribute) => default;

        /// <inheritdoc/>
        public nint GetBoundingRectangles() => 0;

        /// <inheritdoc/>
        public IRawElementProviderSimple? GetEnclosingElement() => null;

        /// <inheritdoc/>
        public string GetText(int maxLength) => string.Empty;

        /// <inheritdoc/>
        public void Move(TextRangeUnit unit, int count, out int moved) => moved = 0;

        /// <inheritdoc/>
        public void MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextRangeUnit unit, int count, out int moved) => moved = 0;

        /// <inheritdoc/>
        public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
        {
            // A foreign range has no endpoints to move.
        }

        /// <inheritdoc/>
        public void Select()
        {
            // A foreign range has nothing to select.
        }

        /// <inheritdoc/>
        public void AddToSelection()
        {
            // A foreign range has nothing to select.
        }

        /// <inheritdoc/>
        public void RemoveFromSelection()
        {
            // A foreign range has nothing to select.
        }

        /// <inheritdoc/>
        public void ScrollIntoView(bool alignToTop)
        {
            // A foreign range has no place to scroll to.
        }

        /// <inheritdoc/>
        public nint GetChildren() => 0;
    }
}
