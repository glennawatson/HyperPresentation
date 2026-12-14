// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Fuzzes the UI Automation providers over generated trees, as a screen reader calls them. Calls that reach into Windows are made
/// only there; everything else runs on every system.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UiaFuzzTests
{
    /// <summary>The most changes made to the scripted tree before the calls.</summary>
    private const int MostEdits = 12;

    /// <summary>The most calls made on one tree.</summary>
    private const int MostSteps = 40;

    /// <summary>The longest generated text.</summary>
    private const int LongestText = 16;

    /// <summary>The bound of the numbers a step carries.</summary>
    private const int Numbers = 1024;

    /// <summary>The kinds of change made to a node.</summary>
    private const int EditKinds = 9;

    /// <summary>The kinds of call made.</summary>
    private const int CallKinds = 8;

    /// <summary>Gets the ids a tree knows and one it does not.</summary>
    private static Gen<int> Ids { get; } = Gen.OneOf(Gen.Int[ScriptedUiaTree.ApplicationId, ScriptedUiaTree.OtherButtonId], Gen.Const(ScriptedUiaTree.MissingId));

    /// <summary>Gets one change to a node.</summary>
    private static Gen<Edit> Edits { get; } = Gen.Select(
        Gen.Int[ScriptedUiaTree.ApplicationId, ScriptedUiaTree.OtherButtonId],
        Gen.Int[0, EditKinds - 1],
        Gen.Int[0, int.MaxValue],
        Gen.String[0, LongestText],
        static (id, kind, number, text) => new Edit(id, kind, number, text));

    /// <summary>Gets one call.</summary>
    private static Gen<Call> Calls { get; } = Gen.Select(
        Gen.Int[0, CallKinds - 1],
        Ids,
        Ids,
        Gen.Int[-1, Numbers],
        Gen.Int[-1, Numbers],
        Gen.String[Gen.Char["He lowrd."], 0, 1 + 1 + 1],
        static (kind, id, other, first, second, text) => new Call(kind, id, other, first, second, text));

    /// <summary>Verifies that any calls on any tree answer, or refuse with UI Automation's own errors.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCallsOnAnyTree_AnswerOrRefuse()
    {
        var checkedCases = 0;
        Gen.Select(Edits.Array[0, MostEdits], Calls.Array[1, MostSteps]).Sample(
            (edits, calls) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var tree = new ScriptedUiaTree();
                foreach (var edit in edits)
                {
                    Apply(tree, edit);
                }

                var elements = new UiaElements(tree);
                using var events = UiaEvents.Start(elements);
                foreach (var call in calls)
                {
                    if (!Make(tree, elements, events, call))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that siblings listed but not in the tree are passed over, whichever way the walk goes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMissingSibling_IsPassedOver()
    {
        var checkedCases = 0;
        Gen.Int[0, MostEdits].Sample(
            place =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var tree = new ScriptedUiaTree();
                var parent = tree.Nodes[ScriptedUiaTree.WindowId];
                var children = parent.Children.ToArray();
                var at = place % (children.Length + 1);
                tree.Nodes[ScriptedUiaTree.WindowId] = parent with { Children = [.. children[..at], ScriptedUiaTree.MissingId, .. children[at..]] };
                return Array.TrueForAll(children, child => Passes(tree, child, NavigateDirection.NextSibling) && Passes(tree, child, NavigateDirection.PreviousSibling));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Walks from an element and checks it arrives at one in the tree, or nowhere.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="id">The element.</param>
    /// <param name="direction">The way.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Passes(ScriptedUiaTree tree, int id, NavigateDirection direction)
    {
        var found = UiaNavigation.Find(tree, tree.Nodes[id], direction);
        return found == -1 || tree.Get(found) is not null;
    }

    /// <summary>Changes one node of a tree.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="edit">The change.</param>
    private static void Apply(ScriptedUiaTree tree, Edit edit)
    {
        var number = edit.Number;
        if (!tree.Nodes.TryGetValue(edit.Id, out var node))
        {
            return;
        }

        string[] actions = [AccessibleActions.Click, AccessibleActions.Toggle, AccessibleActions.Expand, AccessibleActions.Collapse, AccessibleActions.Select];
        tree.Nodes[edit.Id] = edit.Kind switch
        {
            0 => node with { Role = (AccessibleRole)(number % (int)AccessibleRole.ToolTip), States = (AccessibleStates)number },
            1 => node with { Actions = [.. actions.Where((_, index) => (number & (1 << index)) != 0)] },
            1 + 1 => node with
            {
                Text = number % (1 + 1 + 1) == 0
                    ? null
                    : new(edit.Text, (number % (edit.Text.Length + 1 + 1)) - 1, (number / LongestText % (edit.Text.Length + 1 + 1)) - 1, (number / Numbers % (edit.Text.Length + 1 + 1)) - 1),
            },
            1 + 1 + 1 => node with { Description = edit.Text, LandmarkType = number % (1 + 1) == 0 ? "main" : edit.Text, HeadingLevel = number % EditKinds },
            1 + 1 + 1 + 1 => node with { PositionInSet = number % (1 + 1), SetSize = number % (1 + 1 + 1), WindowNumber = number % (1 + 1) == 0 ? 0 : ScriptedUiaTree.WindowNumber },
            1 + 1 + 1 + 1 + 1 => node with { ParentId = ParentFor(number) },
            1 + 1 + 1 + 1 + 1 + 1 => node with { Children = [.. node.Children.Where((_, index) => (number & (1 << index)) != 0), ScriptedUiaTree.MissingId] },
            _ => node,
        };
        if (edit.Kind == EditKinds - (1 + 1))
        {
            _ = tree.FailingIds.Add(edit.Id);
        }
        else if (edit.Kind == EditKinds - 1)
        {
            // A tree can be asked for before its application is there.
            _ = tree.Nodes.Remove(ScriptedUiaTree.ApplicationId);
        }
    }

    /// <summary>Picks a parent: a window, an element, the root, none or one that is gone.</summary>
    /// <param name="number">The number.</param>
    /// <returns>The parent's id.</returns>
    private static int ParentFor(int number) => (number % (ScriptedUiaTree.OtherButtonId + 1 + 1)) switch
    {
        var id when id <= ScriptedUiaTree.OtherButtonId => id,
        _ => -(number % (1 + 1)),
    };

    /// <summary>Makes one call, allowing UI Automation's errors.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="elements">The providers.</param>
    /// <param name="events">The events.</param>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when the answer holds.</returns>
    private static bool Make(ScriptedUiaTree tree, UiaElements elements, UiaEvents events, Call call)
    {
        tree.HitResult = call.Other;
        tree.FocusedId = call.Other;
        tree.ActionSucceeds = call.First % (1 + 1 + 1) != 0;
        tree.FocusSucceeds = call.Second % (1 + 1 + 1) != 0;
        try
        {
            var element = elements.Get(call.Id);
            return call.Kind switch
            {
                0 => Describes(element, call),
                1 => Moves(element, call),
                1 + 1 => Acts(element, call),
                1 + 1 + 1 => Reads(element),
                1 + 1 + 1 + 1 => Ranges(element, elements.Get(call.Other), call),
                1 + 1 + 1 + 1 + 1 => Raises(tree, events, call),
                1 + 1 + 1 + 1 + 1 + 1 => Finds(elements, call),
                _ => Reaches(element, tree, call),
            };
        }
        catch (COMException)
        {
            // The element is gone or does not offer what was asked for.
            return true;
        }
        catch (ArgumentException) when (call.Kind == 1 + 1 + 1 + 1)
        {
            // A range of another application.
            return true;
        }
    }

    /// <summary>Reads every property and asks for every pattern, and one of each that does not exist.</summary>
    /// <param name="element">The element.</param>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when a pattern is given exactly when the element offers it.</returns>
    private static bool Describes(UiaElement element, Call call)
    {
        foreach (var property in Enum.GetValues<UiaPropertyId>())
        {
            element.GetPropertyValue((int)property).Free();
        }

        var unknown = element.GetPropertyValue(call.First);
        element.GetProviderOptions(out var options);
        var matched = options == ProviderOptions.ServerSideProvider && !unknown.Equals((object)call.Text);
        unknown.Free();
        foreach (var pattern in Enum.GetValues<UiaPatternId>().Select(static known => (int)known).Append(call.Second).Append((int)UiaPatternId.Invoke + (call.First % Numbers)))
        {
            var offered = UiaPatterns.Offers(pattern, element.Node);
            var provider = element.GetPatternProvider(pattern);
            if (provider != 0)
            {
                _ = Marshal.Release(provider);
            }

            matched &= offered == (provider != 0);

            // Asked straight, without the check that the element offers it, a pattern that does not exist gives nothing.
            var asked = element.ProviderOf(pattern);
            if (asked != 0)
            {
                _ = Marshal.Release(asked);
            }

            matched &= asked != 0 || !offered;
        }

        return matched;
    }

    /// <summary>Walks from an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when the walk answered.</returns>
    private static bool Moves(UiaElement element, Call call)
    {
        var directions = Enum.GetValues<NavigateDirection>();

        // One number past the last direction stands for a direction that does not exist.
        _ = element.Navigate((NavigateDirection)(Math.Abs(call.First) % (directions.Length + 1)));
        _ = element.GetFragmentRoot();
        _ = element.ElementProviderFromPoint(call.First, call.Second);
        _ = element.GetFocus();
        var bounds = element.GetBoundingRectangle();
        _ = element.GetSelectionContainer();

        // A runtime id and a host provider are made by Windows, but the elements that need neither answer anywhere.
        var none = element.Node.WindowNumber != 0 ? element.GetRuntimeId() == 0 : element.GetHostRawElementProvider() == 0;
        return none && element.GetEmbeddedFragmentRoots() == 0 && bounds.Width >= 0;
    }

    /// <summary>Asks an element to do something.</summary>
    /// <param name="element">The element.</param>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    private static bool Acts(UiaElement element, Call call)
    {
        Action<UiaElement>[] actions =
        [
            static target => target.Invoke(),
            static target => target.Toggle(),
            static target => target.Expand(),
            static target => target.Collapse(),
            static target => target.Select(),
            static target => target.AddToSelection(),
            static target => target.RemoveFromSelection(),
            static target => target.SetValue(string.Empty),
            static target => target.SetFocus(),
        ];
        actions[Math.Abs(call.First + call.Second) % actions.Length](element);
        return true;
    }

    /// <summary>Reads an element's states and text.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the answers match the node.</returns>
    private static bool Reads(UiaElement element)
    {
        element.GetToggleState(out var toggle);
        element.GetExpandCollapseState(out var expand);
        var states = element.Node.States;
        var held = toggle == UiaProperties.ToggleOf(element.Node) && expand == UiaProperties.ExpandOf(element.Node)
            && element.GetIsSelected() == ((states & AccessibleStates.Selected) != 0)
            && element.GetIsReadOnly() == ((states & AccessibleStates.Editable) == 0);
        element.GetSupportedTextSelection(out var selection);
        return held && element.GetValue() == element.Node.Text!.Value && Enum.IsDefined(selection);
    }

    /// <summary>Works a text range as a screen reader reads and moves through it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="other">Another element, whose range is compared with.</param>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when the range stayed within the text.</returns>
    private static bool Ranges(UiaElement element, UiaElement other, Call call)
    {
        var range = call.First % (1 + 1) == 0
            ? element.GetDocumentRange()
            : new UiaTextRange(element, call.First % LongestText, call.Second % LongestText);
        var target = call.Second % (1 + 1) == 0 ? other.RangeFromPoint(0, 0) : other.RangeFromChild(other);
        Shift(range, target, call);
        var held = Holds(element, range, call);
        Select(range, call);
        return held;
    }

    /// <summary>Moves a range and its ends.</summary>
    /// <param name="range">The range.</param>
    /// <param name="target">The range moved and compared against.</param>
    /// <param name="call">The call.</param>
    private static void Shift(ITextRangeProvider range, ITextRangeProvider target, Call call)
    {
        var units = Enum.GetValues<TextRangeUnit>();
        var unit = units[Math.Abs(call.First) % units.Length];
        var from = (TextPatternRangeEndpoint)(Math.Abs(call.First) % (1 + 1));
        var to = (TextPatternRangeEndpoint)(Math.Abs(call.Second) % (1 + 1));
        range.MoveEndpointByUnit(from, unit, call.First % LongestText, out _);
        range.MoveEndpointByRange(to, target, from);
        range.CompareEndpoints(from, target, to, out _);
        _ = range.Compare(target);
        range.ExpandToEnclosingUnit(unit);
        range.Move(unit, call.Second % LongestText, out _);
    }

    /// <summary>Reads a range.</summary>
    /// <param name="element">The element whose text it covers.</param>
    /// <param name="range">The range.</param>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when what it reads is part of the element's text.</returns>
    private static bool Holds(UiaElement element, ITextRangeProvider range, Call call)
    {
        var found = range.FindText(call.Text, call.First % (1 + 1) == 0, call.Second % (1 + 1) == 0);
        range.ScrollIntoView(true);
        _ = range.FindAttribute(call.First, default, false);
        var whole = element.GetValue();
        var text = range.GetText(call.Second);
        return ReferenceEquals(range.GetEnclosingElement(), element) && whole.Contains(text, StringComparison.Ordinal)
            && (call.Second < 0 || text.Length <= call.Second) && range.Compare(range.Clone())
            && (found is null || whole.Contains(found.GetText(-1), StringComparison.Ordinal));
    }

    /// <summary>Selects a range, or asks for what is refused.</summary>
    /// <param name="range">The range.</param>
    /// <param name="call">The call.</param>
    private static void Select(ITextRangeProvider range, Call call)
    {
        range.Select();
        if (call.First % (1 + 1 + 1) == 0)
        {
            range.AddToSelection();
        }
        else if (call.Second % (1 + 1 + 1) == 0)
        {
            range.RemoveFromSelection();
        }
        else if (call.First % (1 + 1 + 1 + 1 + 1) == 0)
        {
            _ = range.Compare(new ForeignTextRange());
        }
    }

    /// <summary>Tells the events of a change, as far as it can go without Windows.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="events">The events.</param>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when the change was taken.</returns>
    private static bool Raises(ScriptedUiaTree tree, UiaEvents events, Call call)
    {
        events.Apply(Change(tree, call), call.First % (1 + 1 + 1) != 0);
        if (call.First % (1 + 1) == 0)
        {
            // The timer hands the flush the events it was made with; anything else is ignored.
            UiaEvents.Flush(call.Second % (1 + 1) == 0 ? events : null);
        }

        return true;
    }

    /// <summary>Makes up a change.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="call">The call.</param>
    /// <returns>The change.</returns>
    private static AccessibleChange Change(ScriptedUiaTree tree, Call call)
    {
        var kinds = Enum.GetValues<AccessibleChangeKind>();

        // One number past the last kind stands for a change nothing is known about.
        var kind = (AccessibleChangeKind)(Math.Abs(call.First) % (kinds.Length + 1));

        // Raising an event for an element that exists calls into Windows, so elsewhere the element named is gone or broken.
        var id = Reachable(tree, call.Id, ScriptedUiaTree.MissingId);
        var parent = Reachable(tree, call.Other, (call.Second % (1 + 1)) * ScriptedUiaTree.MissingId);
        var node = tree.Nodes[ScriptedUiaTree.ButtonId];
        var before = call.Second % (1 + 1 + 1) == 0 ? null : node with { States = (AccessibleStates)call.First, ParentId = parent, Name = call.Text };
        var after = call.Second % (1 + 1 + 1 + 1 + 1) == 0 ? null : node with { States = (AccessibleStates)call.Second, ParentId = parent, Description = call.Text };
        return new(kind, id, before, after) { Message = call.Second % (1 + 1) == 0 ? call.Text : null };
    }

    /// <summary>Picks an element an event may name: any on Windows, and elsewhere only a broken one or one that is gone.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="wanted">The element wanted.</param>
    /// <param name="otherwise">The element named where the wanted one cannot be.</param>
    /// <returns>The element&apos;s id.</returns>
    private static int Reachable(ScriptedUiaTree tree, int wanted, int otherwise) => OperatingSystem.IsWindows() || tree.FailingIds.Contains(wanted) ? wanted : otherwise;

    /// <summary>Makes the calls that answer with memory Windows makes, and a raise that an older Windows does not have.</summary>
    /// <param name="element">The element.</param>
    /// <param name="tree">The tree.</param>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when the answers held.</returns>
    private static bool Reaches(UiaElement element, ScriptedUiaTree tree, Call call)
    {
        var missing = call.First % (1 + 1) == 0;
        var raised = UiaEvents.RaiseIfSupported(
            missing,
            static absent =>
            {
                if (absent)
                {
                    throw new EntryPointNotFoundException();
                }
            });
        if (!OperatingSystem.IsWindows())
        {
            return raised != missing;
        }

        tree.Published.OnNext(Change(tree, call));
        var range = element.GetDocumentRange();
        range.GetAttributeValue(call.First).Free();
        Destroy(element.GetRuntimeId());
        Destroy(element.GetSelection());
        Destroy(element.GetVisibleRanges());
        Destroy(range.GetBoundingRectangles());
        Destroy(new UiaTextRange(element, call.Second, call.Second).GetBoundingRectangles());
        Destroy(range.GetChildren());
        var host = element.GetHostRawElementProvider();
        if (host != 0)
        {
            _ = Marshal.Release(host);
        }

        return raised != missing;
    }

    /// <summary>Frees an array Windows made, when one was.</summary>
    /// <param name="array">The array, or 0.</param>
    private static void Destroy(nint array)
    {
        if (array != 0)
        {
            _ = NativeMethods.SafeArrayDestroy(array);
        }
    }

    /// <summary>Finds and forgets providers.</summary>
    /// <param name="elements">The providers.</param>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when a window's provider is one of the root's children.</returns>
    private static bool Finds(UiaElements elements, Call call)
    {
        var window = call.First % (1 + 1) == 0 ? ScriptedUiaTree.WindowNumber : call.Second;
        var root = elements.RootOfWindow(window);
        if (call.Second % (1 + 1) == 0)
        {
            elements.Forget(call.Id);
        }

        return root is null || root.Node.WindowNumber == window;
    }

    /// <summary>One change to a node.</summary>
    /// <param name="Id">The node.</param>
    /// <param name="Kind">What changes.</param>
    /// <param name="Number">A number the change is made from.</param>
    /// <param name="Text">A text the change is made from.</param>
    private sealed record Edit(int Id, int Kind, int Number, string Text);

    /// <summary>One call.</summary>
    /// <param name="Kind">What is called.</param>
    /// <param name="Id">The element called.</param>
    /// <param name="Other">Another element.</param>
    /// <param name="First">A number.</param>
    /// <param name="Second">Another number.</param>
    /// <param name="Text">A text.</param>
    private sealed record Call(int Kind, int Id, int Other, int First, int Second, string Text);
}
