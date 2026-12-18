// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>The app's dialogs, popups and notes, opened and closed in any order.</summary>
internal sealed class HostSteps : IDisposable
{
    /// <summary>The operations there are.</summary>
    private const int Operations = 14;

    /// <summary>The longest a note is shown for, in seconds.</summary>
    private const int LongestNote = 20;

    /// <summary>The dialogs.</summary>
    private readonly Dialog[] _dialogs = [new() { Title = "One" }, new() { Title = "Two" }, new() { Title = string.Empty }];

    /// <summary>The text notes are cut from.</summary>
    private readonly string _text = "A note that is long enough to be cut at any length below this one.";

    /// <summary>The popover.</summary>
    private readonly Popover _popover = new();

    /// <summary>A plain popup.</summary>
    private readonly Column _popup = new();

    /// <summary>A menu.</summary>
    private readonly Menu _menu = new();

    /// <summary>The clock notes expire by.</summary>
    private readonly HandClock _clock = new();

    /// <summary>Initializes a new instance of the <see cref="HostSteps"/> class.</summary>
    internal HostSteps()
    {
        foreach (var dialog in _dialogs)
        {
            dialog.Add(new Button { Text = "OK" });
        }

        _popover.Add(new Button { Text = "In popover" });
        _popup.Add(new TextField());
        _menu.Add(new MenuItem { Text = "_Item" });
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var dialog in _dialogs)
        {
            dialog.Dispose();
        }

        _popover.Dispose();
        _popup.Dispose();
        _menu.Dispose();
    }

    /// <summary>Takes one of the things an app does with its window's layers.</summary>
    /// <param name="host">The host.</param>
    /// <param name="elements">The elements generated.</param>
    /// <param name="step">The step.</param>
    internal void Take(ElementHost host, IElement[] elements, SessionStep step)
    {
        host.Time = _clock;
        var dialog = _dialogs[step.Pick % _dialogs.Length];
        var element = elements[step.Other % elements.Length];
        Refusals.Allow(() =>
        {
            if (step.Pick % Operations < Operations / (1 + 1))
            {
                Layer(host, dialog, element, step);
            }
            else
            {
                Note(host, dialog, element, step);
            }
        });
    }

    /// <summary>Opens or closes a layer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="dialog">The dialog chosen.</param>
    /// <param name="element">The element chosen.</param>
    /// <param name="step">The step.</param>
    private void Layer(ElementHost host, Dialog dialog, IElement element, SessionStep step)
    {
        switch (step.Pick % Operations)
        {
            case 0:
            {
                host.ShowDialog(dialog);
                break;
            }

            case 1:
            {
                host.PushDialog(dialog);
                break;
            }

            case 1 + 1:
            {
                host.ShowMenu(_menu, step.Other % LongestNote, step.Way);
                break;
            }

            case 1 + 1 + 1:
            {
                host.ShowPopover(_popover, element);
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                LayoutRect place = new(step.Way, step.Way, 1, 1);
                host.ShowPopover(_popover, place);
                break;
            }

            case 1 + 1 + 1 + 1 + 1:
            {
                host.OpenPopup(_popup, step.Odd);
                break;
            }

            default:
            {
                host.CloseMenus();
                host.ClosePopup();
                break;
            }
        }
    }

    /// <summary>Shows a note, with an action when the step is odd.</summary>
    /// <param name="host">The host.</param>
    /// <param name="step">The step.</param>
    private void ShowNote(ElementHost host, SessionStep step)
    {
        var words = _text[..(step.Other % _text.Length)];
        if (step.Odd)
        {
            _ = host.ShowToast(words, InfoKind.Information, "Undo");
            return;
        }

        host.ShowToast(words, InfoKind.Information);
    }

    /// <summary>Shows and expires notes, closes layers and changes the window.</summary>
    /// <param name="host">The host.</param>
    /// <param name="dialog">The dialog chosen.</param>
    /// <param name="element">The element chosen.</param>
    /// <param name="step">The step.</param>
    private void Note(ElementHost host, Dialog dialog, IElement element, SessionStep step)
    {
        switch (step.Pick % Operations)
        {
            case Operations - 1:
            {
                ShowNote(host, step);
                _clock.Advance(TimeSpan.FromSeconds(step.Way * LongestNote));
                _ = host.ExpireToast();
                break;
            }

            case Operations - (1 + 1):
            {
                host.ShowToast("note", InfoKind.Warning, TimeSpan.FromSeconds(step.Way));
                _clock.Advance(TimeSpan.FromSeconds(1));
                _ = host.ExpireToast();
                if (step.Odd)
                {
                    host.DismissToast();
                }

                break;
            }

            case Operations - (1 + 1 + 1):
            {
                _ = host.CloseDialog(dialog);
                break;
            }

            case Operations - (1 + 1 + 1 + 1):
            {
                host.CloseDialog();
                host.ClosePopover();
                break;
            }

            case Operations - (1 + 1 + 1 + 1 + 1):
            {
                host.Title = step.Odd ? null! : "Titled by a step";
                host.Focus(step.Way > 1 ? element : null);
                break;
            }

            case Operations - (1 + 1 + 1 + 1 + 1 + 1):
            {
                host.OpenMenusOnHover = step.Odd;
                host.ToolTipShown = step.Way > 1;
                break;
            }

            default:
            {
                host.CloseAllPopups();
                host.DismissToast();
                break;
            }
        }
    }
}
