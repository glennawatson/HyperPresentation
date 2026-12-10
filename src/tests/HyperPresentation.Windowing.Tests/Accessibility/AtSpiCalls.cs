// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Tmds.DBus.Protocol;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Makes method calls to an AT-SPI handler over a test bus, as a screen reader would.</summary>
internal static class AtSpiCalls
{
    /// <summary>Calls a method on a handler and reads its result.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="target">The connection that makes the call and the handler's bus name.</param>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The method.</param>
    /// <param name="signature">The signature of the arguments, or <see langword="null"/> for none.</param>
    /// <param name="arguments">Writes the arguments, or <see langword="null"/> for none.</param>
    /// <param name="reader">Reads the result.</param>
    /// <returns>The result.</returns>
    internal static async Task<T> CallAsync<T>(AtSpiCallTarget target, string path, string interfaceName, string member, string? signature, WriteCallArguments? arguments, MessageValueReader<T> reader)
    {
        var client = target.Client;
        var writer = client.GetMessageWriter();
        MessageBuffer message;
        try
        {
            writer.WriteMethodCallHeader(target.ServerName, path, interfaceName, member, signature);
            arguments?.Invoke(ref writer);
            message = writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }

        return await client.CallMethodAsync(message, reader).ConfigureAwait(false);
    }
}
