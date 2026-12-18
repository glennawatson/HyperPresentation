// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.DBus;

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
    internal static Task<T> CallAsync<T>(AtSpiCallTarget target, string path, string interfaceName, string member, string? signature, WriteCallArguments? arguments, Func<DBusMessage, T> reader) =>
        target.Client.CallAsync(Call(target.ServerName, path, interfaceName, member, signature, arguments), reader, CancellationToken.None);

    /// <summary>Writes a method call.</summary>
    /// <param name="destination">The handler's bus name.</param>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The method.</param>
    /// <param name="signature">The signature of the arguments, or <see langword="null"/> for none.</param>
    /// <param name="arguments">Writes the arguments, or <see langword="null"/> for none.</param>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage Call(string destination, string path, string interfaceName, string member, string? signature, WriteCallArguments? arguments)
    {
        var writer = DBusMessageWriter.MethodCall(destination, path, interfaceName, member, signature);
        try
        {
            arguments?.Invoke(ref writer);
            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }
}
