// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Points at, drags, wheels and types into tab strips of any pages.</summary>
public sealed class TabStripFuzzTests
{
    /// <summary>The most pages.</summary>
    private const int MostPages = 9;

    /// <summary>The longest header.</summary>
    private const int LongestHeader = 36;

    /// <summary>The narrowest window.</summary>
    private const int Narrowest = 40;

    /// <summary>The widest window.</summary>
    private const int Widest = 700;

    /// <summary>The height of the window.</summary>
    private const int Height = 200;

    /// <summary>The most steps.</summary>
    private const int MostSteps = 24;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 1000;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 9;

    /// <summary>How far past the strip a point may land.</summary>
    private const int Past = 8;

    /// <summary>The bit of a page that can be closed.</summary>
    private const int Closable = 1;

    /// <summary>The bit of a page that is off.</summary>
    private const int Off = 2;

    /// <summary>The bit of a child that is not a page.</summary>
    private const int Stray = 4;

    /// <summary>The text headers are cut from.</summary>
    private const string Wide = "A header long enough to be cut anywhere";

    /// <summary>The keys that mean something to tabs.</summary>
    private static readonly Key[] Keys = [Key.Tab, Key.PageUp, Key.PageDown, Key.Left, Key.Right, Key.Up, Key.Home, Key.End, Key.Delete, Key.Menu, Key.Enter, Key.A];

    /// <summary>The buttons.</summary>
    private static readonly PointerButtons[] Buttons = [PointerButtons.Left, PointerButtons.Left, PointerButtons.Middle, PointerButtons.Right];

    /// <summary>Gets a page: its header's length and settings.</summary>
    private static Gen<Page> Pages { get; } = Gen.Select(Gen.Int[0, LongestHeader], Gen.Int[0, Stray + Off + Closable], static (header, settings) => new Page(header, settings));

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));

    /// <summary>Verifies any run of input over any tabs keeps the open page one of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsAPageOpen()
    {
        var checkedCases = 0;
        Gen.Select(Pages.Array[0, MostPages], Steps.Array[1, MostSteps], Gen.Int[Narrowest, Widest], Gen.Bool, Gen.Int[0, Narrowest]).Sample(
            (pages, steps, width, reorders, trailing) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(Build(pages, reorders, trailing), steps, width);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Makes a tab view.</summary>
    /// <param name="pages">Its pages.</param>
    /// <param name="reorders">Whether tabs can be dragged into another order.</param>
    /// <param name="trailing">The space kept after the tabs.</param>
    /// <returns>The view.</returns>
    private static TabView Build(Page[] pages, bool reorders, int trailing)
    {
        var view = new TabView { CanReorderTabs = reorders, TabStripTrailingSpace = trailing };
        foreach (var page in pages)
        {
            if ((page.Settings & Stray) != 0 && (page.Settings & Off) != 0)
            {
                view.Add(new Label());
                continue;
            }

            TabPage added = new() { Header = Wide[..page.Header], IsClosable = (page.Settings & Closable) != 0, IsEnabled = (page.Settings & Off) == 0 };
            added.Add(new TextField());
            view.Add(added);
        }

        return view;
    }

    /// <summary>Takes steps against a window of tabs.</summary>
    /// <param name="view">The view.</param>
    /// <param name="steps">The steps.</param>
    /// <param name="width">The window's width.</param>
    /// <returns><see langword="true"/> when the open page stayed one of the pages.</returns>
    private static bool Run(TabView view, Step[] steps, int width)
    {
        var column = new Column();
        column.Add(view);
        using var driver = new ElementDriver(column, width, Height);
        using var closing = view.CloseRequested.SubscribeSafe(page => _ = view.Remove(page));
        using var reordering = view.ReorderRequested.SubscribeSafe(request => _ = view.MoveTab(request.Page, request.ToIndex));
        var open = true;
        driver.Paint();
        foreach (var step in steps)
        {
            Take(driver, view, step);
            driver.Paint();
            open &= view.Children.Count == 0 || (view.SelectedIndex >= 0 && view.SelectedIndex < view.Children.Count);
        }

        return open;
    }

    /// <summary>Takes one step.</summary>
    /// <param name="driver">The window.</param>
    /// <param name="view">The view.</param>
    /// <param name="step">The step.</param>
    private static void Take(ElementDriver driver, TabView view, Step step)
    {
        var button = (uint)Buttons[step.Second % Buttons.Length];
        var x = (step.First % ((int)view.Bounds.Width + Past + Past)) - Past;
        var y = (int)view.Bounds.Y + (step.Second % Past);
        if (view.Children.Count > 0 && step.First % Stray == 0)
        {
            var tab = Elements.TabStrip.TabBounds(driver.Host.Look, view, step.Second % view.Children.Count);
            var close = TabPainter.CloseBounds(driver.Host.Look, tab);
            x = step.Second % Off == 0 ? (int)(close.X + (close.Width / Off)) : (int)(tab.Right - (step.Second % Past));
            y = (int)(tab.Y + (tab.Height / Off));
        }

        switch (step.Kind)
        {
            case 0:
            {
                _ = driver.Send(WindowEventKind.PointerDown, x, y, button, KeyModifiers.None);
                break;
            }

            case 1:
            {
                _ = driver.Send(WindowEventKind.PointerMoved, x, y, button, KeyModifiers.None);
                break;
            }

            case 1 + 1:
            {
                _ = driver.Send(WindowEventKind.PointerUp, x, y, button, KeyModifiers.None);
                break;
            }

            case 1 + 1 + 1:
            {
                _ = driver.Send(WindowEventKind.Scrolled, x, y, unchecked((uint)(((step.Second % (Off + Off + 1)) - Off) * WindowEvent.ScrollNotch)), KeyModifiers.None);
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                driver.Host.Focus(step.First % Off == 0 ? view : null);
                _ = driver.Key(Keys[step.Second % Keys.Length], (KeyModifiers)(step.First % Stray));
                break;
            }

            case 1 + 1 + 1 + 1 + 1:
            {
                view.IsEnabled = step.First % Stray != 0;
                break;
            }

            case 1 + 1 + 1 + 1 + 1 + 1:
            {
                Ask(driver, view, step);
                break;
            }

            default:
            {
                _ = driver.Key(Key.Tab, step.First % Off == 0 ? KeyModifiers.Control : KeyModifiers.Control | KeyModifiers.Shift);
                break;
            }
        }
    }

    /// <summary>Asks the strip about places, keys and the view around or below any element.</summary>
    /// <param name="driver">The window.</param>
    /// <param name="view">The view.</param>
    /// <param name="step">The step.</param>
    private static void Ask(ElementDriver driver, TabView view, Step step)
    {
        var look = driver.Host.Look;
        _ = Elements.TabStrip.TabAt(look, view, step.First - (Choices / Off));
        _ = Elements.TabStrip.Key(view, Keys[step.Second % Keys.Length]);
        var from = step.First % Stray == 0 || view.SelectedPage is not { } page ? driver.Host.Content : page;
        _ = Elements.TabStrip.Cycle(from, step.Second % Off == 0);
        using var bare = new Column();
        bare.Add(new Label());
        _ = Elements.TabStrip.Cycle(bare, false);
        using var pass = driver.Frame.Backend.BeginFrame();
        using var unplaced = new TabView();
        Elements.TabStrip.Draw(pass, look, unplaced, ControlState.None);
        if (view.Children.Count > 0)
        {
            _ = Elements.TabStrip.VisibleTabBounds(look, view, step.First % view.Children.Count);
        }
    }

    /// <summary>One page.</summary>
    /// <param name="Header">The length of its header.</param>
    /// <param name="Settings">What it is.</param>
    private sealed record Page(int Header, int Settings);

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses a place.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);
}
