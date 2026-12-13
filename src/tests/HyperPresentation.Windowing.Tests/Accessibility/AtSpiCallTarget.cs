// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Where a test call to an AT-SPI handler goes: the connection that makes it and the handler's bus name.</summary>
/// <param name="Client">The connection that makes the call.</param>
/// <param name="ServerName">The unique name of the connection the handler is on.</param>
[DebuggerDisplay("AtSpiCallTarget: {ServerName}")]
internal readonly record struct AtSpiCallTarget(DBusConnection Client, string ServerName);
