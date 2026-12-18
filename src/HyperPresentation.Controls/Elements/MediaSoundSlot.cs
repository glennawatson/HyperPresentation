// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Numerics;

namespace HyperPresentation.Controls.Elements;

/// <summary>One packet of decoded sound waiting to be played: interleaved 32-bit float samples in a buffer that is used again.</summary>
[DebuggerDisplay("MediaSoundSlot: {Count} samples at {Time} s")]
public sealed class MediaSoundSlot
{
    /// <summary>How many times bigger the buffer becomes when the samples do not fit.</summary>
    private const int GrowthFactor = 2;

    /// <summary>The samples, which can be longer than the sound held.</summary>
    private float[] _samples = [];

    /// <summary>Gets the number of samples held, counting every channel.</summary>
    public int Count { get; private set; }

    /// <summary>Gets when the sound starts, in seconds from the start of the media.</summary>
    public double Time { get; private set; }

    /// <summary>Gets the samples held.</summary>
    public ReadOnlySpan<float> Samples => _samples.AsSpan(0, Count);

    /// <summary>Copies decoded samples into this slot.</summary>
    /// <param name="samples">The samples.</param>
    /// <param name="time">When the sound starts, in seconds.</param>
    public void Fill(ReadOnlySpan<float> samples, double time)
    {
        if (_samples.Length < samples.Length)
        {
            _samples = new float[Math.Max(samples.Length, _samples.Length * GrowthFactor)];
        }

        samples.CopyTo(_samples);
        Count = samples.Length;
        Time = time;
    }

    /// <summary>Scales the samples by a gain, which is 1 for the sound as it was decoded.</summary>
    /// <param name="gain">The gain from 0 for silence to 1.</param>
    public void Scale(float gain)
    {
        if (gain >= 1)
        {
            return;
        }

        var span = _samples.AsSpan(0, Count);
        if (gain <= 0)
        {
            span.Clear();
            return;
        }

        var width = Vector<float>.Count;
        var index = 0;
        for (; index <= span.Length - width; index += width)
        {
            (new Vector<float>(span.Slice(index, width)) * gain).CopyTo(span.Slice(index, width));
        }

        for (; index < span.Length; index++)
        {
            span[index] *= gain;
        }
    }
}
