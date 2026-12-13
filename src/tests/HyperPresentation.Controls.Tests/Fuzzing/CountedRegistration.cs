// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One handler on a <see cref="CountedInteraction"/>, removed once when disposed.</summary>
/// <param name="interaction">The interaction.</param>
internal sealed class CountedRegistration(CountedInteraction interaction) : IDisposable
{
    /// <summary>One once the handler is removed.</summary>
    private int _removed;

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _removed, 1) == 0)
        {
            interaction.Remove();
        }
    }
}
