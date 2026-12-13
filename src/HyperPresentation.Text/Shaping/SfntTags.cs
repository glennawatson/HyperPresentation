// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Shaping;

/// <summary>The tags of the sfnt tables and versions that embedding reads or writes.</summary>
public static class SfntTags
{
    /// <summary>The TrueType outline version.</summary>
    public static readonly uint VersionOne = 0x00010000;

    /// <summary>The Apple TrueType version, spelled "true".</summary>
    public static readonly uint VersionTrue = 0x74727565;

    /// <summary>The OpenType CFF version, spelled "OTTO".</summary>
    public static readonly uint VersionOtto = 0x4F54544F;

    /// <summary>The font collection tag, spelled "ttcf".</summary>
    public static readonly uint Collection = 0x74746366;

    /// <summary>The font header table, "head".</summary>
    public static readonly uint Head = 0x68656164;

    /// <summary>The horizontal header table, "hhea".</summary>
    public static readonly uint Hhea = 0x68686561;

    /// <summary>The horizontal metrics table, "hmtx".</summary>
    public static readonly uint Hmtx = 0x686D7478;

    /// <summary>The maximum profile table, "maxp".</summary>
    public static readonly uint Maxp = 0x6D617870;

    /// <summary>The glyph location table, "loca".</summary>
    public static readonly uint Loca = 0x6C6F6361;

    /// <summary>The glyph data table, "glyf".</summary>
    public static readonly uint Glyf = 0x676C7966;

    /// <summary>The character map table, "cmap".</summary>
    public static readonly uint Cmap = 0x636D6170;

    /// <summary>The OS/2 table.</summary>
    public static readonly uint Os2 = 0x4F532F32;

    /// <summary>The PostScript table, "post".</summary>
    public static readonly uint Post = 0x706F7374;

    /// <summary>The naming table, "name".</summary>
    public static readonly uint Name = 0x6E616D65;

    /// <summary>The glyph substitution table, "GSUB".</summary>
    public static readonly uint Gsub = 0x47535542;

    /// <summary>The glyph positioning table, "GPOS".</summary>
    public static readonly uint Gpos = 0x47504F53;

    /// <summary>The glyph definition table, "GDEF".</summary>
    public static readonly uint Gdef = 0x47444546;

    /// <summary>The legacy kerning table, "kern".</summary>
    public static readonly uint Kern = 0x6B65726E;

    /// <summary>The compact font format table, "CFF ".</summary>
    public static readonly uint Cff = 0x43464620;

    /// <summary>The compact font format 2 table, "CFF2".</summary>
    public static readonly uint Cff2 = 0x43464632;

    /// <summary>The font variations table, "fvar".</summary>
    public static readonly uint Fvar = 0x66766172;

    /// <summary>The control value table, "cvt ".</summary>
    public static readonly uint Cvt = 0x63767420;

    /// <summary>The font program table, "fpgm".</summary>
    public static readonly uint Fpgm = 0x6670676D;

    /// <summary>The control value program table, "prep".</summary>
    public static readonly uint Prep = 0x70726570;

    /// <summary>The vertical header table, "vhea".</summary>
    public static readonly uint Vhea = 0x76686561;

    /// <summary>The vertical metrics table, "vmtx".</summary>
    public static readonly uint Vmtx = 0x766D7478;

    /// <summary>The vertical origin table, "VORG".</summary>
    public static readonly uint Vorg = 0x564F5247;

    /// <summary>The embedded bitmap data table, "EBDT".</summary>
    public static readonly uint Ebdt = 0x45424454;

    /// <summary>The colour bitmap data table, "CBDT".</summary>
    public static readonly uint Cbdt = 0x43424454;

    /// <summary>The offset of the checksum adjustment in the font header.</summary>
    public static readonly int HeadChecksumAdjustment = 8;

    /// <summary>The value the checksum of a whole font adds up to.</summary>
    public static readonly uint ChecksumMagic = 0xB1B0AFBA;
}
