// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Listens to everything an element tells of, as a view model does.</summary>
internal static class Listening
{
    /// <summary>Listens to an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="heard">Told each time the element says something.</param>
    /// <returns>Stops listening.</returns>
    internal static MultipleDisposable To(IElement element, Action heard)
    {
        var listening = new MultipleDisposable();
        Buttons(element, heard, listening);
        Choices(element, heard, listening);
        Values(element, heard, listening);
        Lists(element, heard, listening);
        return listening;
    }

    /// <summary>Follows one signal.</summary>
    /// <typeparam name="T">What it carries.</typeparam>
    /// <param name="signal">The signal.</param>
    /// <param name="heard">Told each time.</param>
    /// <param name="listening">Holds the subscription.</param>
    private static void Follow<T>(IObservable<T> signal, Action heard, MultipleDisposable listening) => listening.Add(signal.SubscribeSafe(_ => heard()));

    /// <summary>Listens to what can be clicked and closed.</summary>
    /// <param name="element">The element.</param>
    /// <param name="heard">Told each time.</param>
    /// <param name="listening">Holds the subscriptions.</param>
    private static void Buttons(IElement element, Action heard, MultipleDisposable listening)
    {
        switch (element)
        {
            case Link link:
            {
                Follow(link.Clicked, heard, listening);
                break;
            }

            case MenuButton menu:
            {
                Follow(menu.Clicked, heard, listening);
                break;
            }

            case ToolButton tool:
            {
                Follow(tool.Clicked, heard, listening);
                Follow(tool.IsCheckedChanged, heard, listening);
                break;
            }

            case InfoBar bar:
            {
                Follow(bar.Closed, heard, listening);
                break;
            }

            case Popover popover:
            {
                Follow(popover.Closed, heard, listening);
                break;
            }

            case Tag tag:
            {
                Follow(tag.IsCheckedChanged, heard, listening);
                Follow(tag.Removed, heard, listening);
                break;
            }

            case RichLabel rich:
            {
                Follow(rich.LinkActivated, heard, listening);
                break;
            }

            case Menu opened:
            {
                Follow(opened.Opened, heard, listening);
                break;
            }
        }
    }

    /// <summary>Listens to what is ticked or picked.</summary>
    /// <param name="element">The element.</param>
    /// <param name="heard">Told each time.</param>
    /// <param name="listening">Holds the subscriptions.</param>
    private static void Choices(IElement element, Action heard, MultipleDisposable listening)
    {
        switch (element)
        {
            case CheckBox box:
            {
                Follow(box.IsCheckedChanged, heard, listening);
                break;
            }

            case RadioButton radio:
            {
                Follow(radio.IsCheckedChanged, heard, listening);
                break;
            }

            case RadioGroup group:
            {
                Follow(group.SelectedIndexChanged, heard, listening);
                break;
            }

            case SegmentedControl segments:
            {
                Follow(segments.SelectedIndexChanged, heard, listening);
                break;
            }

            case NavigationView navigation:
            {
                Follow(navigation.SelectedIndexChanged, heard, listening);
                break;
            }

            case MenuItem item:
            {
                Follow(item.ItemClicked, heard, listening);
                Follow(item.IsCheckedChanged, heard, listening);
                break;
            }

            case Expander expander:
            {
                Follow(expander.IsExpandedChanged, heard, listening);
                break;
            }

            case Breadcrumb trail:
            {
                Follow(trail.Activated, heard, listening);
                break;
            }
        }
    }

    /// <summary>Listens to values.</summary>
    /// <param name="element">The element.</param>
    /// <param name="heard">Told each time.</param>
    /// <param name="listening">Holds the subscriptions.</param>
    private static void Values(IElement element, Action heard, MultipleDisposable listening)
    {
        switch (element)
        {
            case CalendarView calendar:
            {
                Follow(calendar.SelectedDateChanged, heard, listening);
                break;
            }

            case DatePicker date:
            {
                Follow(date.DateChanged, heard, listening);
                break;
            }

            case ColorPicker color:
            {
                Follow(color.SelectedColorChanged, heard, listening);
                break;
            }

            case ColorEditor editor:
            {
                Follow(editor.ColorChanged, heard, listening);
                break;
            }

            case Rating rating:
            {
                Follow(rating.ValueChanged, heard, listening);
                break;
            }

            case ScrollBar bar:
            {
                Follow(bar.ValueChanged, heard, listening);
                break;
            }

            case Slider slider:
            {
                Follow(slider.ValueChanged, heard, listening);
                break;
            }

            case RangeSlider range:
            {
                Follow(range.LowerChanged, heard, listening);
                Follow(range.UpperChanged, heard, listening);
                break;
            }

            case ShortcutField shortcut:
            {
                Follow(shortcut.ShortcutChanged, heard, listening);
                break;
            }
        }
    }

    /// <summary>Listens to lists, trees, tabs and pages.</summary>
    /// <param name="element">The element.</param>
    /// <param name="heard">Told each time.</param>
    /// <param name="listening">Holds the subscriptions.</param>
    private static void Lists(IElement element, Action heard, MultipleDisposable listening)
    {
        switch (element)
        {
            case TreeView tree:
            {
                Follow(tree.SelectedNodeChanged, heard, listening);
                Follow(tree.Activated, heard, listening);
                break;
            }

            case TabView tabs:
            {
                Follow(tabs.SelectedIndexChanged, heard, listening);
                Follow(tabs.ContextRequested, heard, listening);
                break;
            }

            case Table table:
            {
                Follow(table.SelectedIndexChanged, heard, listening);
                Follow(table.Activated, heard, listening);
                Follow(table.Sorted, heard, listening);
                break;
            }

            case Pager pager:
            {
                Follow(pager.PageChanged, heard, listening);
                break;
            }

            case PropertyGrid grid:
            {
                Follow(grid.Edited, heard, listening);
                break;
            }
        }
    }
}
