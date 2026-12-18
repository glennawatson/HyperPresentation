// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.KeyBindings;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>A registry whose equality is what a person's changes are, so a parallel check can compare final states.</summary>
internal sealed class RegistryProbe : IEquatable<RegistryProbe>, IDisposable
{
    /// <summary>Gets the registry.</summary>
    internal KeyBindingRegistry Registry { get; } = new();

    /// <inheritdoc/>
    public bool Equals(RegistryProbe? other)
    {
        if (other is null)
        {
            return false;
        }

        var mine = Registry.ExportOverrides().Entries;
        var theirs = other.Registry.ExportOverrides().Entries;
        if (mine.Length != theirs.Length)
        {
            return false;
        }

        for (var i = 0; i < mine.Length; i++)
        {
            if (mine[i].Action != theirs[i].Action || !mine[i].Chords!.Value.AsSpan().SequenceEqual(theirs[i].Chords!.Value.AsSpan()))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is RegistryProbe other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => Registry.ExportOverrides().Entries.Length;

    /// <inheritdoc/>
    public void Dispose() => Registry.Dispose();
}
