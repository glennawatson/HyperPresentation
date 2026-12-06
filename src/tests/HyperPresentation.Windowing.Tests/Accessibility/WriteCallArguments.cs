// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Tmds.DBus.Protocol;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Writes the arguments of a call, after the header.</summary>
/// <param name="writer">The writer.</param>
internal delegate void WriteCallArguments(ref MessageWriter writer);
