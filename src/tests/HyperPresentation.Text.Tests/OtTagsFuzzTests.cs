// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks every named OpenType tag against the four letters the specification gives it.</summary>
public sealed class OtTagsFuzzTests
{
    /// <summary>Verifies each named tag is its four letters read as one big-endian number, and the tags are all different.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNamedTag_IsItsFourLettersAsOneNumber()
    {
        var cases = new CaseCount();
        NamedTag[] tags =
        [
            new("DFLT", OtTags.DefaultScript), new("latn", OtTags.Latin), new("ccmp", OtTags.Ccmp), new("locl", OtTags.Locl),
            new("rtlm", OtTags.Rtlm), new("rlig", OtTags.Rlig), new("calt", OtTags.Calt), new("rclt", OtTags.Rclt),
            new("liga", OtTags.Liga), new("clig", OtTags.Clig), new("isol", OtTags.Isol), new("fina", OtTags.Fina),
            new("fin2", OtTags.Fin2), new("fin3", OtTags.Fin3), new("medi", OtTags.Medi), new("med2", OtTags.Med2),
            new("init", OtTags.Init), new("vert", OtTags.Vert), new("vrt2", OtTags.Vrt2), new("kern", OtTags.Kern),
            new("mark", OtTags.Mark), new("mkmk", OtTags.Mkmk), new("curs", OtTags.Curs), new("dist", OtTags.Dist),
            new("abvm", OtTags.Abvm), new("blwm", OtTags.Blwm), new("nukt", OtTags.Nukt), new("akhn", OtTags.Akhn),
            new("rphf", OtTags.Rphf), new("rkrf", OtTags.Rkrf), new("pref", OtTags.Pref), new("blwf", OtTags.Blwf),
            new("abvf", OtTags.Abvf), new("half", OtTags.Half), new("pstf", OtTags.Pstf), new("cfar", OtTags.Cfar),
            new("vatu", OtTags.Vatu), new("cjct", OtTags.Cjct), new("pres", OtTags.Pres), new("abvs", OtTags.Abvs),
            new("blws", OtTags.Blws), new("psts", OtTags.Psts), new("haln", OtTags.Haln),
        ];
        var distinct = tags.Select(static tag => tag.Value).Distinct().Count() == tags.Length;
        Gen.Int[0, tags.Length - 1].Sample(
            pick =>
            {
                _ = cases.Add();
                var tag = tags[pick];
                return distinct && tag.Value == BinaryPrimitives.ReadUInt32BigEndian(Encoding.ASCII.GetBytes(tag.Text)) && tag.Value == OtTag.Of(tag.Text);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>A tag and the four letters it is made of.</summary>
    /// <param name="Text">The four letters.</param>
    /// <param name="Value">The tag.</param>
    private sealed record NamedTag(string Text, uint Value);
}
