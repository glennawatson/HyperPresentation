// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>The kinds of D-Bus message, with the numbers the second byte of a header gives them.</summary>
internal enum DBusMessageType
{
    /// <summary>Not a kind the specification defines; such a message is ignored.</summary>
    Invalid = 0,

    /// <summary>A call of a method.</summary>
    MethodCall = 1,

    /// <summary>The reply to a call that succeeded.</summary>
    MethodReturn = 2,

    /// <summary>The reply to a call that failed.</summary>
    Error = 3,

    /// <summary>A signal.</summary>
    Signal = 4,
}
