// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>The CHOOSECOLORW settings of the system's colour chooser, which it writes the chosen colour back into.</summary>
/// <remarks>Internal: it only mirrors the operating system structure's layout for one native call.</remarks>
[StructLayout(LayoutKind.Sequential)]
[SupportedOSPlatform("windows")]
internal record struct ColorChoice
{
    /// <summary>Initializes a new instance of the <see cref="ColorChoice"/> struct.</summary>
    /// <param name="owner">The owner window.</param>
    /// <param name="start">The colour the chooser starts on, as 0x00BBGGRR.</param>
    /// <param name="customColors">The sixteen custom colours the chooser keeps.</param>
    /// <param name="flags">The chooser's options.</param>
    internal ColorChoice(nint owner, uint start, nint customColors, uint flags)
    {
        Size = (uint)Unsafe.SizeOf<ColorChoice>();
        Owner = owner;
        Result = start;
        CustomColors = customColors;
        Flags = flags;
    }

    /// <summary>Gets the structure's size in bytes.</summary>
    internal uint Size { get; }

    /// <summary>Gets the owner window.</summary>
    internal nint Owner { get; }

    /// <summary>Gets a dialog template's module; unused.</summary>
    internal nint Instance { get; }

    /// <summary>Gets or sets the colour the chooser starts on and the one chosen, as 0x00BBGGRR.</summary>
    internal uint Result { get; set; }

    /// <summary>Gets the sixteen custom colours the chooser keeps.</summary>
    internal nint CustomColors { get; }

    /// <summary>Gets the chooser's options.</summary>
    internal uint Flags { get; }

    /// <summary>Gets data for a hook; unused.</summary>
    internal nint Data { get; }

    /// <summary>Gets a hook procedure; unused.</summary>
    internal nint Hook { get; }

    /// <summary>Gets a dialog template's name; unused.</summary>
    internal nint Template { get; }
}
