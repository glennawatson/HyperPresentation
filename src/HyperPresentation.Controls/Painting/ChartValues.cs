// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Reads a series' values as a span, so loops over a long series run without a call for each value. An array or a list is read in place;
/// any other list is copied into a rented buffer that is given back when the lease ends.
/// </summary>
[DebuggerDisplay("ChartValues: {Span.Length} values")]
public readonly ref struct ChartValues
{
    /// <summary>The buffer rented for a list that is neither an array nor a <see cref="List{T}"/>, or <see langword="null"/>.</summary>
    private readonly double[]? _rented;

    /// <summary>Initializes a new instance of the <see cref="ChartValues"/> struct.</summary>
    /// <param name="values">The values.</param>
    public ChartValues(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        switch (values)
        {
            case double[] array:
            {
                Span = array;
                break;
            }

            case List<double> list:
            {
                Span = CollectionsMarshal.AsSpan(list);
                break;
            }

            default:
            {
                var count = values.Count;
                _rented = ArrayPool<double>.Shared.Rent(count);
                for (var i = 0; i < count; i++)
                {
                    _rented[i] = values[i];
                }

                Span = _rented.AsSpan(0, count);
                break;
            }
        }
    }

    /// <summary>Gets the values.</summary>
    public ReadOnlySpan<double> Span { get; }

    /// <summary>Gives back the rented buffer, when there is one.</summary>
    public void Dispose()
    {
        if (_rented is not null)
        {
            ArrayPool<double>.Shared.Return(_rented);
        }
    }
}
