// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>Says once, for each length of an element's content, that the person is near its end. The element that has it ends it.</summary>
[DebuggerDisplay("EndWatch: told at {ToldAt}")]
public sealed class EndWatch : IDisposable
{
    /// <summary>The length that stands for not having told.</summary>
    private const double Untold = -1;

    /// <summary>Signals how many items there are each time the end is near, made when something first listens.</summary>
    private Signal<int>? _neared;

    /// <summary>Gets a signal of how many items there are, each time the person nears the end of them.</summary>
    public IObservable<int> Neared => _neared ??= new();

    /// <summary>Gets the content's length when it was last told, or -1 when the end is not near.</summary>
    internal double ToldAt { get; private set; } = Untold;

    /// <summary>Gets how many items there were when it was last told.</summary>
    internal int Items { get; private set; }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _neared?.CompleteAndDispose();

    /// <summary>Forgets what was told, as the content is now another.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Forget() => ToldAt = Untold;

    /// <summary>Looks at how much is left, and gets whether to tell.</summary>
    /// <param name="left">How much of the content comes after what is in view.</param>
    /// <param name="ahead">How much may be left for the end to be near.</param>
    /// <param name="length">The content's length.</param>
    /// <param name="items">How many items there are.</param>
    /// <returns><see langword="true"/> the first time the end of content this long is near.</returns>
    internal bool IsDue(double left, double ahead, double length, int items)
    {
        // Nothing is told before something listens, so a listener that comes late still hears of an end that is near already.
        if (_neared is null || left > ahead)
        {
            ToldAt = Untold;
            return false;
        }

        if (Math.Abs(ToldAt - length) <= double.Epsilon)
        {
            return false;
        }

        ToldAt = length;
        Items = items;
        return true;
    }

    /// <summary>Tells that the end is near.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Tell() => _neared?.OnNext(Items);
}
