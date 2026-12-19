// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Checks the parts of a UI Automation element that hand Windows a COM object or a safe array, which only run on Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class UiaElementComTests
{
    /// <summary>The first number of a runtime id that tells UI Automation to append the element to its window's id.</summary>
    private const int AppendRuntimeId = 3;

    /// <summary>A pattern number the element offers nothing for.</summary>
    private const int UnknownPattern = 12_345;

    /// <summary>The first pattern id the sweep asks for, below UI Automation's first, Invoke.</summary>
    private const int FirstSweptPattern = 9_990;

    /// <summary>The last pattern id the sweep asks for, past the last the elements serve, Toggle.</summary>
    private const int LastSweptPattern = 10_030;

    /// <summary>The left edge of every element in the tree.</summary>
    private const double Left = 10;

    /// <summary>The top edge of every element in the tree.</summary>
    private const double Top = 20;

    /// <summary>The width of every element in the tree.</summary>
    private const double Width = 300;

    /// <summary>The height of every element in the tree.</summary>
    private const double Height = 40;

    /// <summary>The caret offset used.</summary>
    private const int Caret = 5;

    /// <summary>The first selected offset used.</summary>
    private const int SelectionStart = 2;

    /// <summary>The last selected offset used.</summary>
    private const int SelectionEnd = 7;

    /// <summary>Verifies that each pattern is handed out as a COM object for the element that offers it, and as nothing for any other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PatternProviders_AreHandedOutWhenOffered()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        var invoke = elements.Get(ScriptedUiaTree.ButtonId).GetPatternProvider((int)UiaPatternId.Invoke);
        var toggle = elements.Get(ScriptedUiaTree.CheckBoxId).GetPatternProvider((int)UiaPatternId.Toggle);
        var expand = elements.Get(ScriptedUiaTree.ExpandId).GetPatternProvider((int)UiaPatternId.ExpandCollapse);
        var select = elements.Get(ScriptedUiaTree.ListItemId).GetPatternProvider((int)UiaPatternId.SelectionItem);
        var value = elements.Get(ScriptedUiaTree.EditId).GetPatternProvider((int)UiaPatternId.Value);
        var text = elements.Get(ScriptedUiaTree.EditId).GetPatternProvider((int)UiaPatternId.Text);
        var missing = elements.Get(ScriptedUiaTree.ButtonId).GetPatternProvider((int)UiaPatternId.Toggle);
        var unknown = elements.Get(ScriptedUiaTree.ButtonId).GetPatternProvider(UnknownPattern);
        var noProvider = elements.Get(ScriptedUiaTree.ButtonId).ProviderOf(UnknownPattern);

        await Assert.That(invoke).IsNotEqualTo((nint)0);
        await Assert.That(toggle).IsNotEqualTo((nint)0);
        await Assert.That(expand).IsNotEqualTo((nint)0);
        await Assert.That(select).IsNotEqualTo((nint)0);
        await Assert.That(value).IsNotEqualTo((nint)0);
        await Assert.That(text).IsNotEqualTo((nint)0);
        await Assert.That(missing).IsEqualTo((nint)0);
        await Assert.That(unknown).IsEqualTo((nint)0);
        await Assert.That(noProvider).IsEqualTo((nint)0);

        foreach (var pointer in new[] { invoke, toggle, expand, select, value, text })
        {
            _ = Marshal.Release(pointer);
        }
    }

    /// <summary>Verifies that an element hands out the label that names it as a COM object, and nothing when no label does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LabeledBy_IsTheLabelsProvider()
    {
        using var tree = new ScriptedUiaTree();
        tree.Nodes[ScriptedUiaTree.EditId] = tree.Nodes[ScriptedUiaTree.EditId] with { LabelledBy = ScriptedUiaTree.ButtonId };
        var elements = new UiaElements(tree);
        var label = elements.Get(ScriptedUiaTree.EditId).GetPropertyValue((int)UiaPropertyId.LabeledBy);
        var none = elements.Get(ScriptedUiaTree.ButtonId).GetPropertyValue((int)UiaPropertyId.LabeledBy);
        var pointer = (nint)ComVariantReader.DataOf(label);

        await Assert.That(pointer).IsNotEqualTo((nint)0);
        await Assert.That(none).IsEqualTo(default(ComVariant));

        _ = Marshal.Release(pointer);
    }

    /// <summary>
    /// Verifies that only UI Automation's six pattern ids the elements serve get a COM object, for every id from below the first to
    /// past the last, gaps between them included, and the smallest id there is.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProviderOf_ServesOnlyTheKnownPatterns()
    {
        using var tree = new ScriptedUiaTree();
        var element = new UiaElements(tree).Get(ScriptedUiaTree.ButtonId);
        var wrong = new List<int>();
        for (var id = FirstSweptPattern; id <= LastSweptPattern; id++)
        {
            CheckProvider(element, id, wrong);
        }

        CheckProvider(element, int.MinValue, wrong);

        await Assert.That(wrong).IsEmpty();
    }

    /// <summary>Verifies that an element is told apart by a runtime id made of the append marker and its number.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RuntimeId_IsTheAppendMarkerAndTheNumber()
    {
        using var tree = new ScriptedUiaTree();
        var id = SafeArrayReader.TakeInt32s(new UiaElements(tree).Get(ScriptedUiaTree.ButtonId).GetRuntimeId());

        await Assert.That(id).IsEquivalentTo([AppendRuntimeId, ScriptedUiaTree.ButtonId]);
    }

    /// <summary>Verifies that the selection is nothing without a caret, the selected range when there is one, and the caret otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Selection_IsTheSelectedRangeOrTheCaret()
    {
        using var tree = new ScriptedUiaTree();
        var edit = new UiaElements(tree).Get(ScriptedUiaTree.EditId);
        var caretOnly = SafeArrayReader.CountOf(edit.GetSelection());

        tree.Nodes[ScriptedUiaTree.EditId] = tree.Nodes[ScriptedUiaTree.EditId] with { Text = new(ScriptedUiaTree.EditText, Caret, SelectionStart, SelectionEnd) };
        var selected = SafeArrayReader.CountOf(edit.GetSelection());

        tree.Nodes[ScriptedUiaTree.EditId] = tree.Nodes[ScriptedUiaTree.EditId] with { Text = AccessibleText.Plain(ScriptedUiaTree.EditText) };
        var none = SafeArrayReader.CountOf(edit.GetSelection());
        var visible = SafeArrayReader.CountOf(edit.GetVisibleRanges());

        await Assert.That(caretOnly).IsEqualTo(1);
        await Assert.That(selected).IsEqualTo(1);
        await Assert.That(none).IsEqualTo(0);
        await Assert.That(visible).IsEqualTo(1);
    }

    /// <summary>Verifies the text range answers that hand Windows a safe array: its rectangles, its children and its attribute value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextRange_AnswersWithSafeArrays()
    {
        using var tree = new ScriptedUiaTree();
        var edit = new UiaElements(tree).Get(ScriptedUiaTree.EditId);
        var range = new UiaTextRange(edit, 0, Caret);
        var rectangles = SafeArrayReader.TakeDoubles(range.GetBoundingRectangles());
        var empty = SafeArrayReader.TakeDoubles(new UiaTextRange(edit, Caret, Caret).GetBoundingRectangles());
        var children = SafeArrayReader.CountOf(range.GetChildren());
        var attribute = range.GetAttributeValue(0);
        tree.Nodes[ScriptedUiaTree.EditId] = tree.Nodes[ScriptedUiaTree.EditId] with { Text = new(ScriptedUiaTree.EditText, Caret, Caret, Caret) };
        tree.CaretBox = new(Caret, Caret, 1, Caret);
        var atCaret = SafeArrayReader.TakeDoubles(new UiaTextRange(edit, Caret, Caret).GetBoundingRectangles());

        await Assert.That(atCaret).IsEquivalentTo([(double)Caret, Caret, 1, Caret]);
        await Assert.That(rectangles).IsEquivalentTo([Left, Top, Width, Height]);
        await Assert.That(empty.Length).IsEqualTo(0);
        await Assert.That(children).IsEqualTo(0);
        await Assert.That(ComVariantReader.TypeOf(attribute)).IsNotEqualTo((ushort)0);
    }

    /// <summary>Verifies that safe arrays are made from integers, doubles and interface pointers, including empty ones.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SafeArrays_HoldWhatTheyAreGiven()
    {
        var integers = SafeArrayReader.TakeInt32s(SafeArrays.FromInt32([1, AppendRuntimeId]));
        var emptyIntegers = SafeArrayReader.TakeInt32s(SafeArrays.FromInt32([]));
        var doubles = SafeArrayReader.TakeDoubles(SafeArrays.FromDouble([Left, Top]));
        var unknowns = SafeArrayReader.CountOf(SafeArrays.FromUnknowns([0]));

        await Assert.That(integers).IsEquivalentTo([1, AppendRuntimeId]);
        await Assert.That(emptyIntegers.Length).IsEqualTo(0);
        await Assert.That(doubles).IsEquivalentTo([Left, Top]);
        await Assert.That(unknowns).IsEqualTo(1);
    }

    /// <summary>Verifies that the host provider of an element without a window is nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostProvider_NeedsAWindow()
    {
        using var tree = new ScriptedUiaTree();

        await Assert.That(new UiaElements(tree).Get(ScriptedUiaTree.ButtonId).GetHostRawElementProvider()).IsEqualTo((nint)0);
    }

    /// <summary>Asks an element for one pattern, notes the id when a COM object comes back for an unknown pattern or none for a known one, and releases what came back.</summary>
    /// <param name="element">The element.</param>
    /// <param name="id">The pattern id.</param>
    /// <param name="wrong">The ids answered wrongly so far.</param>
    private static void CheckProvider(UiaElement element, int id, List<int> wrong)
    {
        var provider = element.ProviderOf(id);
        if ((provider != 0) != Enum.IsDefined((UiaPatternId)id))
        {
            wrong.Add(id);
        }

        if (provider != 0)
        {
            _ = Marshal.Release(provider);
        }
    }
}
