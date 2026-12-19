// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Animation;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>Starts and stops a storyboard from a view model, as a layout's <c>startsWhen</c> asks.</summary>
public static class StoryboardStarts
{
    /// <summary>Starts a storyboard each time a value becomes true, and stops one that repeats without end once it is false.</summary>
    /// <param name="storyboard">The storyboard.</param>
    /// <param name="values">The values.</param>
    /// <param name="onError">Takes a failure of the values.</param>
    /// <returns>The subscription; dispose it to stop following.</returns>
    public static IDisposable Follow(Storyboard storyboard, IObservable<bool> values, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(storyboard);
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(onError);
        var was = false;
        return values.SubscribeSafe(
            value =>
            {
                if (value && !was)
                {
                    storyboard.Start();
                }
                else if (!value && storyboard.Repeats == 0)
                {
                    storyboard.Stop();
                }

                was = value;
            },
            onError);
    }
}
