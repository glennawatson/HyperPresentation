// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Fonts;

/// <summary>Reads the font dictionaries of a CFF font.</summary>
internal static class CffFontDictReading
{
    /// <summary>The largest number of Font DICTs read from an FDArray.</summary>
    private const int MaxFontDicts = 256;

    /// <summary>Reads the Font DICTs of a CID-keyed font.</summary>
    /// <param name="data">The CFF data.</param>
    /// <param name="fontDictArray">The offset of the FDArray INDEX.</param>
    /// <returns>The Private DICT of each Font DICT, and the first Font DICT's matrix.</returns>
    internal static CffFontDicts ReadFontDicts(ReadOnlySpan<byte> data, int fontDictArray)
    {
        var index = fontDictArray > 0 ? CffIndex.Read(data, fontDictArray, out _) : default;
        var count = Math.Clamp(index.Count, 1, MaxFontDicts);
        var privates = new CffPrivate[count];
        FontMatrix? matrix = null;
        for (var i = 0; i < count; i++)
        {
            var fontDict = CffTopDict.Read(index.Get(data, i));
            privates[i] = CffPrivate.Read(data, fontDict.PrivateSize, fontDict.PrivateOffset);
            matrix ??= fontDict.Matrix;
        }

        return new(privates, matrix);
    }
}
