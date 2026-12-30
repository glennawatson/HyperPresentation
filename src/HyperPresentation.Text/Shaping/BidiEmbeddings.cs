// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Shaping;

/// <summary>
/// The embeddings, overrides and isolates open at one place in a line, as rules X1 to X8 of Unicode Standard Annex #9 keep them:
/// a stack of levels, each with the direction it forces on its letters and whether an isolate opened it.
/// </summary>
/// <remarks>It lives for one pass over a line, on the stack, and is internal because it is only half of that pass.</remarks>
internal ref struct BidiEmbeddings
{
    /// <summary>The deepest level the standard allows.</summary>
    internal const int DeepestLevel = 125;

    /// <summary>The most entries the stack can hold: one for the paragraph and one for each level.</summary>
    internal const int Capacity = DeepestLevel + 2;

    /// <summary>The distance between one level and the next that reads the same way.</summary>
    private const int LevelPair = 2;

    /// <summary>The bits of an entry that hold its level.</summary>
    private const int LevelMask = 0xFF;

    /// <summary>The bit of an entry that says its letters are forced left to right.</summary>
    private const int ForcedLeft = 1 << 8;

    /// <summary>The bit of an entry that says its letters are forced right to left.</summary>
    private const int ForcedRight = 1 << 9;

    /// <summary>The bit of an entry that says an isolate opened it.</summary>
    private const int Isolated = 1 << 10;

    /// <summary>The entries, the paragraph's first.</summary>
    private readonly Span<int> _entries;

    /// <summary>The entries in use.</summary>
    private int _count;

    /// <summary>The isolates opened too deep to take a level, which their ends close without popping.</summary>
    private int _overflowIsolates;

    /// <summary>The embeddings opened too deep to take a level.</summary>
    private int _overflowEmbeddings;

    /// <summary>The isolates open that took a level.</summary>
    private int _validIsolates;

    /// <summary>Initializes a new instance of the <see cref="BidiEmbeddings"/> struct, holding only the paragraph.</summary>
    /// <param name="entries">Room for <see cref="Capacity"/> entries.</param>
    /// <param name="baseLevel">The paragraph level.</param>
    internal BidiEmbeddings(Span<int> entries, byte baseLevel)
    {
        _entries = entries;
        _entries[0] = baseLevel;
        _count = 1;
    }

    /// <summary>Gets the level text at this place is set at.</summary>
    internal readonly byte Level => (byte)(_entries[_count - 1] & LevelMask);

    /// <summary>Gets the direction letters at this place are forced to, or <see cref="BidiClass.ON"/> when they keep their own.</summary>
    internal readonly BidiClass Forced => (_entries[_count - 1] & (ForcedLeft | ForcedRight)) switch
    {
        ForcedLeft => BidiClass.L,
        ForcedRight => BidiClass.R,
        _ => BidiClass.ON,
    };

    /// <summary>Opens an embedding or an override (rules X2 to X5).</summary>
    /// <param name="type">The control that opens it.</param>
    internal void Embed(BidiClass type)
    {
        var level = Deeper(type is BidiClass.RLE or BidiClass.RLO);
        if (level > DeepestLevel || _overflowIsolates != 0 || _overflowEmbeddings != 0)
        {
            _overflowEmbeddings += _overflowIsolates == 0 ? 1 : 0;
            return;
        }

        var forced = type switch
        {
            BidiClass.LRO => ForcedLeft,
            BidiClass.RLO => ForcedRight,
            _ => 0,
        };
        Push(level | forced);
    }

    /// <summary>Opens an isolate (rules X5a to X5c).</summary>
    /// <param name="rightToLeft">Whether the isolate reads right to left.</param>
    internal void Isolate(bool rightToLeft)
    {
        var level = Deeper(rightToLeft);
        if (level > DeepestLevel || _overflowIsolates != 0 || _overflowEmbeddings != 0)
        {
            _overflowIsolates++;
            return;
        }

        _validIsolates++;
        Push(level | Isolated);
    }

    /// <summary>Closes the last isolate, and with it every embedding opened inside it (rule X6a).</summary>
    internal void EndIsolate()
    {
        if (_overflowIsolates > 0)
        {
            _overflowIsolates--;
            return;
        }

        if (_validIsolates == 0)
        {
            return;
        }

        _overflowEmbeddings = 0;
        while ((_entries[_count - 1] & Isolated) == 0)
        {
            _count--;
        }

        _count--;
        _validIsolates--;
    }

    /// <summary>Closes the last embedding or override, unless an isolate was opened after it (rule X7).</summary>
    internal void EndEmbedding()
    {
        if (_overflowIsolates > 0)
        {
            return;
        }

        if (_overflowEmbeddings > 0)
        {
            _overflowEmbeddings--;
            return;
        }

        if (_count > 1 && (_entries[_count - 1] & Isolated) == 0)
        {
            _count--;
        }
    }

    /// <summary>Gets the next level deeper that reads a given way: the next odd level for right to left, the next even for left to right.</summary>
    /// <param name="rightToLeft">Whether the level reads right to left.</param>
    /// <returns>The level, which may be deeper than the standard allows.</returns>
    private readonly int Deeper(bool rightToLeft)
    {
        // One past the level, made odd, is the next odd level. Two levels of one parity are a pair apart.
        int level = Level;
        return rightToLeft ? (level + 1) | 1 : (level + LevelPair) & ~1;
    }

    /// <summary>Adds an entry.</summary>
    /// <param name="entry">The entry.</param>
    private void Push(int entry)
    {
        _entries[_count] = entry;
        _count++;
    }
}
