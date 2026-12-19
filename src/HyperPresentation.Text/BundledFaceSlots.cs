// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text;

/// <summary>Makes the places the bundled faces are kept in.</summary>
internal static class BundledFaceSlots
{
    /// <summary>The prefix of the faces' file names.</summary>
    private const string ResourcePrefix = "HyperPresentation.Text.Faces.";

    /// <summary>Makes the lazy slot of every family and style.</summary>
    /// <returns>The slots.</returns>
    internal static Lazy<FontFace?>[] CreateSlots()
    {
        var slots = new Lazy<FontFace?>[BundledFaces.Families.Length * BundledFaces.Styles];
        for (var i = 0; i < slots.Length; i++)
        {
            var name = $"{ResourcePrefix}{BundledFaces.Families[i / BundledFaces.Styles]}-{BundledFaces.Suffixes[i % BundledFaces.Styles]}.ttf.z";
            slots[i] = new(() => BundledFaces.OpenResource(name), LazyThreadSafetyMode.ExecutionAndPublication);
        }

        return slots;
    }
}
