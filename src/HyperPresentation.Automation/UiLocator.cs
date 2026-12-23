// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Automation;

/// <summary>
/// A way to find elements on a page, looked up afresh each time it is used, so it never goes stale. A step that uses an element waits
/// until exactly one element matches and a person could use it, then gives the window real input; more than one match fails at once.
/// Every step ends once the window has come to rest, or fails with a <see cref="TimeoutException"/> after the page's timeout.
/// </summary>
[DebuggerDisplay("UiLocator: {Describe()}")]
public sealed class UiLocator : IUiScope
{
    /// <summary>The <see cref="Index"/> of a locator that names every match.</summary>
    /// <remarks>Internal: a public constant is copied into callers, who read <see cref="IsEveryMatch"/> and <see cref="IsLastMatch"/> instead.</remarks>
    internal const int EveryMatch = -1;

    /// <summary>The <see cref="Index"/> of a locator that names the last match.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const int LastMatch = -2;

    /// <summary>Initializes a new instance of the <see cref="UiLocator"/> class.</summary>
    /// <param name="page">The page.</param>
    /// <param name="scope">The locator whose elements this one looks below, or <see langword="null"/> to look in the whole page.</param>
    /// <param name="query">What to look for.</param>
    /// <param name="index">Which match is meant from 0, <see cref="EveryMatch"/> or <see cref="LastMatch"/>.</param>
    /// <param name="timeout">The longest the locator's steps wait.</param>
    internal UiLocator(UiPage page, UiLocator? scope, UiQuery query, int index, TimeSpan timeout)
    {
        Page = page;
        Scope = scope;
        Query = query;
        Index = index;
        Timeout = timeout;
    }

    /// <summary>Gets the page.</summary>
    public UiPage Page { get; }

    /// <summary>Gets the locator whose elements this one looks below, or <see langword="null"/> when it looks in the whole page.</summary>
    public UiLocator? Scope { get; }

    /// <summary>Gets what the locator looks for.</summary>
    public UiQuery Query { get; }

    /// <summary>Gets which match is meant from 0, or a negative number when <see cref="IsEveryMatch"/> or <see cref="IsLastMatch"/> says which.</summary>
    public int Index { get; }

    /// <summary>Gets a value indicating whether the locator names every match, so a step that uses one element needs exactly one.</summary>
    public bool IsEveryMatch => Index == EveryMatch;

    /// <summary>Gets a value indicating whether the locator names the last match.</summary>
    public bool IsLastMatch => Index == LastMatch;

    /// <summary>Gets the longest the locator's steps wait for the window to be ready before they fail, which starts as the page's timeout.</summary>
    public TimeSpan Timeout { get; }

    /// <summary>Gets a locator for the first match.</summary>
    public UiLocator First => Nth(0);

    /// <summary>Gets a locator for the last match.</summary>
    public UiLocator Last => new(Page, Scope, Query, LastMatch, Timeout);

    /// <summary>Makes a locator for one of the matches.</summary>
    /// <param name="index">Which match, from 0.</param>
    /// <returns>The locator.</returns>
    public UiLocator Nth(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        return new(Page, Scope, Query, index, Timeout);
    }

    /// <summary>Makes a locator whose steps wait another length of time, as for something known to be slow or expected not to come.</summary>
    /// <param name="timeout">The longest its steps wait.</param>
    /// <returns>The locator.</returns>
    public UiLocator WithTimeout(TimeSpan timeout)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(timeout, TimeSpan.Zero);
        return new(Page, Scope, Query, Index, timeout);
    }

    /// <summary>Makes a locator for the elements a query finds below this one's, whose steps wait as long as this one's.</summary>
    /// <param name="query">What to look for.</param>
    /// <returns>The locator.</returns>
    public UiLocator Locate(UiQuery query) => new(Page, this, query, EveryMatch, Timeout);

    /// <summary>Says what the locator looks for, for a message.</summary>
    /// <returns>The words, such as <c>Dialog "Rename" > Button "OK"</c>.</returns>
    public string Describe()
    {
        var own = Index switch
        {
            EveryMatch => Query.Describe(),
            LastMatch => $"{Query.Describe()} [last]",
            _ => $"{Query.Describe()} [{Index}]",
        };
        return Scope is null ? own : $"{Scope.Describe()} > {own}";
    }

    /// <summary>Clicks the middle of the element with the left button.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the click.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ClickAsync(CancellationToken cancellationToken) => ClickAsync(PointerButtons.Left, KeyModifiers.None, cancellationToken);

    /// <summary>Clicks the middle of the element.</summary>
    /// <param name="button">The button, such as the right one to open a context menu.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the click.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ClickAsync(PointerButtons button, KeyModifiers held, CancellationToken cancellationToken) => ClickAsync(new(button, held, 1), cancellationToken);

    /// <summary>Clicks the middle of the element one or more times, with no pause between.</summary>
    /// <param name="clicks">The button, the modifier keys held and how many times.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the clicks.</returns>
    public Task ClickAsync(UiClicks clicks, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clicks.Count);
        return Page.RunAsync($"click {Describe()}", memo => UiActions.Click(this, memo, clicks), Timeout, cancellationToken);
    }

    /// <summary>Clicks the middle of the element twice with the left button, with no pause between, as a double click.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the clicks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task DoubleClickAsync(CancellationToken cancellationToken) => ClickAsync(new(PointerButtons.Left, KeyModifiers.None, 1 + 1), cancellationToken);

    /// <summary>Moves the pointer to the middle of the element, as to show its tool tip.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the move.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task HoverAsync(CancellationToken cancellationToken) =>
        Page.RunAsync($"hover over {Describe()}", memo => UiActions.Hover(this, memo), Timeout, cancellationToken);

    /// <summary>Turns the wheel with the pointer over the middle of the element.</summary>
    /// <param name="left">Notches to the left; a scroll to the right is negative.</param>
    /// <param name="up">Notches up; a scroll down is negative.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the scroll.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ScrollAsync(double left, double up, CancellationToken cancellationToken) =>
        Page.RunAsync($"scroll {Describe()}", memo => UiActions.Scroll(this, memo, left, up), Timeout, cancellationToken);

    /// <summary>Gives the element the keyboard.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest with the keyboard on the element.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task FocusAsync(CancellationToken cancellationToken) =>
        Page.RunAsync($"focus {Describe()}", memo => UiActions.Focus(this, memo), Timeout, cancellationToken);

    /// <summary>Gives the element the keyboard and presses a key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the key.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PressAsync(Key key, CancellationToken cancellationToken) => PressAsync(key, KeyModifiers.None, cancellationToken);

    /// <summary>Gives the element the keyboard and presses a key with modifier keys held.</summary>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the key.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PressAsync(Key key, KeyModifiers held, CancellationToken cancellationToken) =>
        Page.RunAsync($"press {key} on {Describe()}", memo => UiActions.Press(this, memo, key, held), Timeout, cancellationToken);

    /// <summary>Gives the element the keyboard and types text at its cursor, a character at a time.</summary>
    /// <param name="text">The text.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the text.</returns>
    public Task TypeAsync(string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Page.RunAsync($"type into {Describe()}", memo => UiActions.Type(this, memo, text), Timeout, cancellationToken);
    }

    /// <summary>
    /// Replaces the text of anything a person can type text into, such as a text field, a number box or an editor the app draws
    /// itself, by typing over all of it, so the control's own rules shape the text.
    /// </summary>
    /// <param name="text">The text the element is to hold; empty clears it.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest after the text. It fails with <see cref="InvalidOperationException"/> when the element takes no text.</returns>
    public Task FillAsync(string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Page.RunAsync($"fill {Describe()}", memo => UiActions.Fill(this, memo, text), Timeout, cancellationToken);
    }

    /// <summary>Marks a check box, switch or radio button by clicking it, unless it is marked already.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the element is marked.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task CheckAsync(CancellationToken cancellationToken) => SetCheckedAsync(true, cancellationToken);

    /// <summary>Clears the mark of a check box or switch by clicking it, unless it is clear already.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the element is not marked.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task UncheckAsync(CancellationToken cancellationToken) => SetCheckedAsync(false, cancellationToken);

    /// <summary>Marks a check box, switch or radio button, or clears its mark, by clicking it unless it is so already.</summary>
    /// <param name="on">Whether it is to be marked.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the element's mark is as asked.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task SetCheckedAsync(bool on, CancellationToken cancellationToken) =>
        Page.RunAsync($"{(on ? "check" : "uncheck")} {Describe()}", memo => UiActions.SetChecked(this, memo, on), Timeout, cancellationToken);

    /// <summary>
    /// Chooses an item of a drop-down list by its words, as a person does: opens the list with a click, turns the wheel until the
    /// item shows, and clicks it. An item that loads later is waited for, and an item already chosen is left alone.
    /// </summary>
    /// <param name="item">The item's words, whole and in the same capitals.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest with the item chosen.</returns>
    /// <exception cref="InvalidOperationException">The element is not a drop-down list.</exception>
    public Task SelectAsync(string item, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(item);
        return Page.RunAsync($"choose \"{item}\" in {Describe()}", memo => UiActions.Select(this, memo, item), Timeout, cancellationToken);
    }

    /// <summary>Sets the number of an element whose value is a range, such as a slider or a number box.</summary>
    /// <param name="value">The number, which the element keeps within its range.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when the window has come to rest with the value set.</returns>
    /// <exception cref="InvalidOperationException">The element's value is not a range.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task SetValueAsync(double value, CancellationToken cancellationToken) =>
        Page.RunAsync($"set the value of {Describe()}", memo => UiActions.SetValue(this, memo, value), Timeout, cancellationToken);

    /// <summary>Counts the elements that match now, without waiting for any.</summary>
    /// <param name="cancellationToken">Cancels the wait for the window to come to rest.</param>
    /// <returns>The number of matches.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<int> CountAsync(CancellationToken cancellationToken) => Page.RunAsync(
        $"count {Describe()}",
        (UiStepMemo _, out int count) =>
        {
            count = Page.Find(this).Count;
            return UiOutcome.Done;
        },
        Timeout,
        cancellationToken);

    /// <summary>Reads every element that matches now, without waiting for any.</summary>
    /// <param name="cancellationToken">Cancels the wait for the window to come to rest.</param>
    /// <returns>The elements as they are now, in the order a reader meets them.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<AccessibleNode[]> AllAsync(CancellationToken cancellationToken) => Page.RunAsync(
        $"read {Describe()}",
        (UiStepMemo _, out AccessibleNode[] nodes) =>
        {
            nodes = [.. Page.Find(this)];
            return UiOutcome.Done;
        },
        Timeout,
        cancellationToken);

    /// <summary>Reads the element as a screen reader is told of it: its role, name, states, value and place.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The element as it is once exactly one matches.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<AccessibleNode> NodeAsync(CancellationToken cancellationToken) => WaitForAsync(static _ => true, "be there", cancellationToken);

    /// <summary>Reads the words the element shows: the text of a field, else its value in words, else its name.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The words, once exactly one element matches.</returns>
    public async Task<string> TextAsync(CancellationToken cancellationToken) =>
        UiTreeOutline.TextOf(await NodeAsync(cancellationToken).ConfigureAwait(false));

    /// <summary>Waits until the element shows some words exactly.</summary>
    /// <param name="text">The words, as <see cref="TextAsync"/> reads them.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The element as it is once it shows the words.</returns>
    public Task<AccessibleNode> WaitForTextAsync(string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);
        return WaitForAsync(node => string.Equals(UiTreeOutline.TextOf(node), text, StringComparison.Ordinal), $"show \"{text}\"", cancellationToken);
    }

    /// <summary>Waits until the element has every one of some states, such as being checked or having the keyboard.</summary>
    /// <param name="states">The states it must have.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The element as it is once it has the states.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task<AccessibleNode> WaitForStatesAsync(AccessibleStates states, CancellationToken cancellationToken) =>
        WaitForAsync(node => (node.States & states) == states, $"be {states}", cancellationToken);

    /// <summary>Waits until exactly one element matches and something is true of it.</summary>
    /// <param name="condition">What must be true of the element. It runs on the window's thread and must only read the element it is given.</param>
    /// <param name="expectation">What is waited for, in words that follow "to", such as <c>be enabled</c>; a timeout reports it.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The element as it is once the condition holds.</returns>
    public Task<AccessibleNode> WaitForAsync(Func<AccessibleNode, bool> condition, string expectation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(expectation);
        return Page.RunAsync(
            $"see {Describe()} {expectation}",
            (UiStepMemo memo, out AccessibleNode node) =>
            {
                node = UiActions.One(this, memo)!;
                if (node is null)
                {
                    return UiOutcome.Retry;
                }

                if (condition(node))
                {
                    return UiOutcome.Done;
                }

                memo.Reason = $"it is {UiTreeOutline.DescribeState(node)}";
                return UiOutcome.Retry;
            },
            Timeout,
            cancellationToken);
    }

    /// <summary>Waits until no element matches, as when a dialog has closed.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when nothing matches.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task WaitForGoneAsync(CancellationToken cancellationToken) => WaitForCountAsync(0, cancellationToken);

    /// <summary>Waits until a number of elements match.</summary>
    /// <param name="count">The number of matches waited for.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that ends when that many elements match.</returns>
    public Task WaitForCountAsync(int count, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return Page.RunAsync(
            $"see {count} of {Describe()}",
            memo =>
            {
                var found = Page.Find(this).Count;
                if (found == count)
                {
                    return UiOutcome.Done;
                }

                memo.Reason = $"{found} match";
                return UiOutcome.Retry;
            },
            Timeout,
            cancellationToken);
    }
}
