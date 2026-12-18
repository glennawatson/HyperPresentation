// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Icons;
using HyperPresentation.Testing;

namespace HyperPresentation.Benchmarks;

/// <summary>A source to bake and what the layout declares for it.</summary>
/// <param name="Bytes">The source's bytes.</param>
/// <param name="Declaration">The declaration.</param>
[DebuggerDisplay("IconSource: {Declaration.Name}")]
internal sealed record IconSource(ReadOnlyMemory<byte> Bytes, IconDeclaration Declaration)
{
    /// <summary>Makes the source of a kind of content, baked at the usual sizes.</summary>
    /// <param name="content">The kind of content.</param>
    /// <returns>The source.</returns>
    internal static async Task<IconSource> CreateAsync(IconContent content)
    {
        var bytes = content switch
        {
            IconContent.SvgMask => BakedIconSources.MaskSvg,
            IconContent.SvgPicture => BakedIconSources.ColourSvg,
            _ => await BakedIconSources.PngAsync(CancellationToken.None).ConfigureAwait(false),
        };
        return new(bytes, BakedIconSources.Declaration("icon", content == IconContent.SvgMask));
    }
}
