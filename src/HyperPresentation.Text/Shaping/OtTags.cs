// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Shaping;

/// <summary>The script, language and feature tags the shaper selects (OpenType, "Registered features" and "Script tags").</summary>
public static class OtTags
{
    /// <summary>The default script, DFLT.</summary>
    public static readonly uint DefaultScript = OtTag.Of("DFLT");

    /// <summary>The Latin script, which fonts commonly use for any script they have no entry for.</summary>
    public static readonly uint Latin = OtTag.Of("latn");

    /// <summary>The ccmp feature: glyph composition and decomposition.</summary>
    public static readonly uint Ccmp = OtTag.Of("ccmp");

    /// <summary>The locl feature: localized forms.</summary>
    public static readonly uint Locl = OtTag.Of("locl");

    /// <summary>The rtlm feature: right-to-left mirrored forms.</summary>
    public static readonly uint Rtlm = OtTag.Of("rtlm");

    /// <summary>The rlig feature: required ligatures.</summary>
    public static readonly uint Rlig = OtTag.Of("rlig");

    /// <summary>The calt feature: contextual alternates.</summary>
    public static readonly uint Calt = OtTag.Of("calt");

    /// <summary>The rclt feature: required contextual alternates.</summary>
    public static readonly uint Rclt = OtTag.Of("rclt");

    /// <summary>The liga feature: standard ligatures.</summary>
    public static readonly uint Liga = OtTag.Of("liga");

    /// <summary>The clig feature: contextual ligatures.</summary>
    public static readonly uint Clig = OtTag.Of("clig");

    /// <summary>The isol feature: isolated forms.</summary>
    public static readonly uint Isol = OtTag.Of("isol");

    /// <summary>The fina feature: terminal forms.</summary>
    public static readonly uint Fina = OtTag.Of("fina");

    /// <summary>The fin2 feature: terminal forms 2.</summary>
    public static readonly uint Fin2 = OtTag.Of("fin2");

    /// <summary>The fin3 feature: terminal forms 3.</summary>
    public static readonly uint Fin3 = OtTag.Of("fin3");

    /// <summary>The medi feature: medial forms.</summary>
    public static readonly uint Medi = OtTag.Of("medi");

    /// <summary>The med2 feature: medial forms 2.</summary>
    public static readonly uint Med2 = OtTag.Of("med2");

    /// <summary>The init feature: initial forms.</summary>
    public static readonly uint Init = OtTag.Of("init");

    /// <summary>The vert feature: vertical alternates.</summary>
    public static readonly uint Vert = OtTag.Of("vert");

    /// <summary>The vrt2 feature: vertical alternates and rotation.</summary>
    public static readonly uint Vrt2 = OtTag.Of("vrt2");

    /// <summary>The kern feature: kerning.</summary>
    public static readonly uint Kern = OtTag.Of("kern");

    /// <summary>The mark feature: mark positioning.</summary>
    public static readonly uint Mark = OtTag.Of("mark");

    /// <summary>The mkmk feature: mark-to-mark positioning.</summary>
    public static readonly uint Mkmk = OtTag.Of("mkmk");

    /// <summary>The curs feature: cursive positioning.</summary>
    public static readonly uint Curs = OtTag.Of("curs");

    /// <summary>The dist feature: distances.</summary>
    public static readonly uint Dist = OtTag.Of("dist");

    /// <summary>The abvm feature: above-base mark positioning.</summary>
    public static readonly uint Abvm = OtTag.Of("abvm");

    /// <summary>The blwm feature: below-base mark positioning.</summary>
    public static readonly uint Blwm = OtTag.Of("blwm");

    /// <summary>The nukt feature: nukta forms.</summary>
    public static readonly uint Nukt = OtTag.Of("nukt");

    /// <summary>The akhn feature: akhand ligatures.</summary>
    public static readonly uint Akhn = OtTag.Of("akhn");

    /// <summary>The rphf feature: reph forms.</summary>
    public static readonly uint Rphf = OtTag.Of("rphf");

    /// <summary>The rkrf feature: rakaar forms.</summary>
    public static readonly uint Rkrf = OtTag.Of("rkrf");

    /// <summary>The pref feature: pre-base forms.</summary>
    public static readonly uint Pref = OtTag.Of("pref");

    /// <summary>The blwf feature: below-base forms.</summary>
    public static readonly uint Blwf = OtTag.Of("blwf");

    /// <summary>The abvf feature: above-base forms.</summary>
    public static readonly uint Abvf = OtTag.Of("abvf");

    /// <summary>The half feature: half forms.</summary>
    public static readonly uint Half = OtTag.Of("half");

    /// <summary>The pstf feature: post-base forms.</summary>
    public static readonly uint Pstf = OtTag.Of("pstf");

    /// <summary>The cfar feature: conjunct form after ro, used by Khmer.</summary>
    public static readonly uint Cfar = OtTag.Of("cfar");

    /// <summary>The vatu feature: vattu variants.</summary>
    public static readonly uint Vatu = OtTag.Of("vatu");

    /// <summary>The cjct feature: conjunct forms.</summary>
    public static readonly uint Cjct = OtTag.Of("cjct");

    /// <summary>The pres feature: pre-base substitutions.</summary>
    public static readonly uint Pres = OtTag.Of("pres");

    /// <summary>The abvs feature: above-base substitutions.</summary>
    public static readonly uint Abvs = OtTag.Of("abvs");

    /// <summary>The blws feature: below-base substitutions.</summary>
    public static readonly uint Blws = OtTag.Of("blws");

    /// <summary>The psts feature: post-base substitutions.</summary>
    public static readonly uint Psts = OtTag.Of("psts");

    /// <summary>The haln feature: halant forms.</summary>
    public static readonly uint Haln = OtTag.Of("haln");
}
