// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>Thrown when a D-Bus call is answered with an error. Derives from <see cref="Exception"/> because .NET exceptions must.</summary>
[DebuggerDisplay("DBusErrorException: {ErrorName}")]
public sealed class DBusErrorException : Exception
{
    /// <summary>The name of the error for a call that failed without saying how.</summary>
    private const string FailedError = "org.freedesktop.DBus.Error.Failed";

    /// <summary>Initializes a new instance of the <see cref="DBusErrorException"/> class.</summary>
    public DBusErrorException()
        : this(FailedError, FailedError)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DBusErrorException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    public DBusErrorException(string message)
        : this(FailedError, message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DBusErrorException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">The failure that caused it.</param>
    public DBusErrorException(string message, Exception innerException)
        : base(message, innerException) => ErrorName = FailedError;

    /// <summary>Initializes a new instance of the <see cref="DBusErrorException"/> class.</summary>
    /// <param name="errorName">The name of the D-Bus error, such as <c>org.freedesktop.DBus.Error.UnknownMethod</c>.</param>
    /// <param name="message">What went wrong, as the error's sender wrote it.</param>
    public DBusErrorException(string errorName, string message)
        : base(message) => ErrorName = errorName;

    /// <summary>Gets the name of the D-Bus error.</summary>
    public string ErrorName { get; }

    /// <summary>Reads the error a failed call was answered with: its name, and its text when the body starts with one.</summary>
    /// <param name="reply">The error reply.</param>
    /// <returns>The exception.</returns>
    /// <exception cref="InvalidDataException">The reply's text runs past its end.</exception>
    internal static DBusErrorException From(DBusMessage reply)
    {
        ArgumentNullException.ThrowIfNull(reply);
        var name = reply.ErrorName ?? FailedError;
        if (!reply.Signature.StartsWith('s'))
        {
            return new(name, name);
        }

        var reader = reply.GetBodyReader();
        return new(name, reader.ReadString());
    }
}
