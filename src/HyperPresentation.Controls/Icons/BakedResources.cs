// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Icons;

/// <summary>
/// Reads baked icons from the manifest resources of the assembly the build embedded them in. A baked icon is one resource, named by its
/// identity, so an assembly holds each once however many screens use it. The resource is read in place: the runtime maps the assembly's
/// image, a resource is a range of it, and nothing is copied, so a screen holds no memory for its pixels. Native AOT keeps embedded
/// resources in the image the same way.
/// </summary>
public static class BakedResources
{
    /// <summary>The start of the name of every baked icon's resource.</summary>
    private const string NamePrefix = "HyperPresentation.Icons.";

    /// <summary>The end of the name of every baked icon's resource.</summary>
    private const string NameSuffix = ".hpic";

    /// <summary>Gets the name of the resource that holds a baked icon.</summary>
    /// <param name="id">The icon's identity as the build writes it, sixteen hexadecimal digits.</param>
    /// <returns>The resource's name.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string NameOf(string id) => string.Concat(NamePrefix, id, NameSuffix);

    /// <summary>Opens the resources of a screen's icons and returns the source that reads them.</summary>
    /// <param name="assembly">The assembly the build embedded the icons in.</param>
    /// <param name="ids">The identities of the screen's icons, in the order of the screen's names.</param>
    /// <returns>The source; each read is a view over the resource and holds nothing.</returns>
    /// <exception cref="InvalidDataException">The assembly has no resource for an icon, which means the build did not embed what it registered.</exception>
    public static BakedSource Source(Assembly assembly, IReadOnlyList<string> ids)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(ids);
        var starts = new nint[ids.Count];
        var lengths = new int[ids.Count];
        for (var i = 0; i < starts.Length; i++)
        {
            var name = NameOf(ids[i]);
            using var stream = (UnmanagedMemoryStream?)assembly.GetManifestResourceStream(name)
                ?? throw new InvalidDataException($"The assembly {assembly.GetName().Name} has no baked icon {name}.");

            starts[i] = BakedResourceMemory.StartOf(stream);
            lengths[i] = checked((int)stream.Length);
        }

        return index => BakedResourceMemory.View(starts[index], lengths[index]);
    }
}
