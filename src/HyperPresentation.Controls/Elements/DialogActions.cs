// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Carries out a button's <see cref="DialogAction"/> on the dialog that holds it.</summary>
public static class DialogActions
{
    /// <summary>Finds the dialog an element is in.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The nearest dialog that holds it, or <see langword="null"/>.</returns>
    public static Dialog? DialogOf(IElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        for (var at = element.Parent; at is not null; at = at.Parent)
        {
            if (at is Dialog dialog)
            {
                return dialog;
            }
        }

        return null;
    }

    /// <summary>Accepts or closes the dialog an element is in.</summary>
    /// <param name="element">The element clicked.</param>
    /// <param name="action">What to do.</param>
    public static void Apply(IElement element, DialogAction action)
    {
        if (action == DialogAction.None || DialogOf(element) is not { } dialog)
        {
            return;
        }

        if (action == DialogAction.Accept)
        {
            dialog.Accept();
            return;
        }

        dialog.Close();
    }
}
