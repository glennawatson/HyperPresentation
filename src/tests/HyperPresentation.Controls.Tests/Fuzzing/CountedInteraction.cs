// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>An interaction that counts the handlers registered on it and not yet removed.</summary>
internal sealed class CountedInteraction
{
    /// <summary>Gets the handlers registered and not yet removed.</summary>
    internal int Handlers { get; private set; }

    /// <summary>Registers a handler.</summary>
    /// <returns>The registration; dispose it to remove the handler.</returns>
    internal IDisposable RegisterHandler()
    {
        Handlers++;
        return new CountedRegistration(this);
    }

    /// <summary>Removes a handler.</summary>
    internal void Remove() => Handlers--;
}
