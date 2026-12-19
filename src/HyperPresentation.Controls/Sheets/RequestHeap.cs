// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>Keeps the most wanted request first.</summary>
internal static class RequestHeap
{
    /// <summary>Places a request at the root and moves it down to its position.</summary>
    /// <param name="items">The heap.</param>
    /// <param name="count">The number of requests in the heap.</param>
    /// <param name="moved">The request to place.</param>
    internal static void SiftDown(QueuedRequest[] items, int count, in QueuedRequest moved)
    {
        var index = 0;
        var child = 1;
        while (child < count)
        {
            if (child + 1 < count && items[child + 1].Stamp < items[child].Stamp)
            {
                child++;
            }

            if (moved.Stamp <= items[child].Stamp)
            {
                break;
            }

            items[index] = items[child];
            index = child;
            child = (index << RequestQueue.ChildShift) + 1;
        }

        items[index] = moved;
    }
}
